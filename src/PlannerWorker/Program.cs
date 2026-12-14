using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Probe;

namespace MonsterTrain2Poju.PlannerWorker
{
    internal static class Program
    {
        private sealed class CachedAdvice
        {
            public required BattleTurnState Root { get; init; }
            public required string RootKey { get; init; }
            public required string RouteKey { get; init; }
            public required BattlePlanResult Plan { get; init; }
            public required VerifiedAdviceContinuation Continuation { get; init; }
        }

        private const int MaxCachedAdvices = 8;
        private static readonly object writeGate = new object();
        private static readonly object stateGate = new object();
        private static readonly object cacheGate = new object();
        private static readonly List<CachedAdvice> adviceCache = new List<CachedAdvice>(MaxCachedAdvices);
        private static Stream stdout = null!;
        private static long activeRequestId;
        private static CancellationTokenSource? activeCts;
        private static Task? activeTask;

        public static int Main(string[] args)
        {
            // Reserve standard output exclusively for binary length-prefixed IPC frames.
            Stream stdin = Console.OpenStandardInput();
            stdout = Console.OpenStandardOutput();
            Console.SetOut(Console.Error);

            int parentPid = ParseParentPid(args);
            if (parentPid > 0) StartParentWatchdog(parentPid);

            try
            {
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "ready",
                    Runtime = RuntimeInformation.FrameworkDescription,
                    Pid = Environment.ProcessId
                });

                while (true)
                {
                    PlannerWorkerProtocol.RequestMessage? request;
                    try { request = PlannerWorkerProtocol.ReadFrame<PlannerWorkerProtocol.RequestMessage>(stdin); }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine("POJU-WORKER read error: " + error.Message);
                        break;
                    }
                    if (request == null) break;

                    if (request.Type == "shutdown")
                    {
                        CancelActive(0);
                        break;
                    }
                    if (request.Type == "cancel")
                    {
                        CancelActive(request.RequestId);
                        continue;
                    }
                    if (request.Type == "plan")
                    {
                        StartWork(request, RunPlan);
                        continue;
                    }
                    if (request.Type == "reuse")
                    {
                        StartWork(request, RunReuse);
                        continue;
                    }
                    Send(new PlannerWorkerProtocol.ResponseMessage
                    {
                        Type = "error",
                        RequestId = request.RequestId,
                        Error = "Unknown worker request type: " + request.Type
                    });
                }
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("POJU-WORKER fatal: " + error);
                return 1;
            }
            finally
            {
                CancelActive(0);
            }
            return 0;
        }

        private static void StartWork(PlannerWorkerProtocol.RequestMessage request,
            Action<PlannerWorkerProtocol.RequestMessage, Task?, CancellationTokenSource> runner)
        {
            CancellationTokenSource? previousCts;
            Task? previousTask;
            var cts = new CancellationTokenSource();
            lock (stateGate)
            {
                previousCts = activeCts;
                previousTask = activeTask;
                activeRequestId = request.RequestId;
                activeCts = cts;
                activeTask = Task.Run(() => runner(request, previousTask, cts));
            }
            try { previousCts?.Cancel(); } catch { }
        }

        private static void CacheAdvice(BattleTurnState root, string rootKey, BattlePlanResult plan,
            VerifiedAdviceContinuation? continuation, string? targetCoreLib)
        {
            if (continuation == null || string.IsNullOrEmpty(rootKey)) return;
            using var routeKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
            string routeKey = routeKeys.SnapshotKey(plan.Steps.ToArray());
            lock (cacheGate)
            {
                for (int i = adviceCache.Count - 1; i >= 0; i--)
                {
                    CachedAdvice existing = adviceCache[i];
                    if (existing.RootKey == rootKey && existing.Plan.Steps.Count == plan.Steps.Count &&
                        existing.Plan.Score == plan.Score && existing.RouteKey == routeKey)
                        adviceCache.RemoveAt(i);
                }
                if (adviceCache.Count >= MaxCachedAdvices)
                    adviceCache.RemoveAt(0);
                adviceCache.Add(new CachedAdvice
                {
                    Root = root,
                    RootKey = rootKey,
                    RouteKey = routeKey,
                    Plan = plan,
                    Continuation = continuation
                });
            }
        }

        private static BattleAdvice? TryLookupCachedAdvice(string candidateRootKey, int candidateSteps,
            double? candidateScore, string? candidateRouteKey, string? targetCoreLib, CancellationToken token)
        {
            CachedAdvice[] snapshot;
            lock (cacheGate)
            {
                for (int i = adviceCache.Count - 1; i >= 0; i--)
                {
                    CachedAdvice hit = adviceCache[i];
                    if (hit.RootKey != candidateRootKey) continue;
                    bool stepsMatch = candidateSteps <= 0 || hit.Plan.Steps.Count == candidateSteps;
                    bool scoreMatch = !candidateScore.HasValue || hit.Plan.Score == candidateScore.Value;
                    if (stepsMatch && scoreMatch && (candidateRouteKey == null || candidateRouteKey == hit.RouteKey))
                        return new BattleAdvice(hit.Root, hit.RootKey, hit.Plan,
                            TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0, hit.Continuation);
                }
                // A fresh search at this root can lose to a retained suffix.
                // Never substitute its plan for the one Unity actually displayed.
                // Look for a shifted proof, then allow local verification on a miss.
                snapshot = adviceCache.ToArray();
            }

            // If Unity took an O(1) exact full-root continuation hit without an RPC,
            // derive the shifted root by replaying just the skipped exact prefix steps.
            for (int i = snapshot.Length - 1; i >= 0; i--)
            {
                CachedAdvice entry = snapshot[i];
                int delta = entry.Continuation.FindExactFullRootIndex(candidateRootKey);
                if (delta <= 0 || delta >= entry.Plan.Steps.Count) continue;
                if (candidateSteps > 0 && entry.Plan.Steps.Count - delta != candidateSteps) continue;
                if (candidateScore.HasValue && entry.Plan.Score != candidateScore.Value) continue;

                if (candidateRouteKey != null)
                {
                    using var routeKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                    if (routeKeys.SnapshotKey(entry.Plan.Steps.Skip(delta).ToArray()) != candidateRouteKey) continue;
                }

                BattleTurnState state = entry.Root;
                bool ok = true;
                for (int s = 0; s < delta; s++)
                {
                    token.ThrowIfCancellationRequested();
                    BattleSearchStep step = entry.Plan.Steps[s];
                    if (step.IsEndTurn)
                    {
                        BattleTurnResult next = BattleTurnModel.EndTurn(state, step.RelentlessDecisions);
                        if (!next.Supported) { ok = false; break; }
                        state = next.State!;
                    }
                    else
                    {
                        if (step.Action == null) { ok = false; break; }
                        BattleActionResult next = BattleActionModel.PlayCard(state, step.Action);
                        if (!next.Supported) { ok = false; break; }
                        state = next.State!;
                    }
                }
                if (!ok) continue;
                using (var checkKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib))
                {
                    if (checkKeys.Key(state) != candidateRootKey) continue;
                }
                BattlePlanResult remaining = VerifiedAdviceContinuation.Remaining(entry.Plan, delta);
                VerifiedAdviceContinuation shifted = entry.Continuation.AdvanceBy(delta);
                CacheAdvice(state, candidateRootKey, remaining, shifted, targetCoreLib);
                return new BattleAdvice(state, candidateRootKey, remaining,
                    TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0, shifted);
            }
            return null;
        }

        private static void RunReuse(PlannerWorkerProtocol.RequestMessage request, Task? previousTask, CancellationTokenSource cts)
        {
            if (previousTask != null)
            {
                try { previousTask.Wait(TimeSpan.FromSeconds(5)); } catch { }
            }
            CancellationToken token = cts.Token;
            bool rootVerified = false;
            try
            {
                token.ThrowIfCancellationRequested();
                if (request.Root == null || string.IsNullOrEmpty(request.RootKey) || string.IsNullOrEmpty(request.CandidateRootKey))
                    throw new InvalidOperationException("Reuse request requires Root, RootKey, and CandidateRootKey.");

                string? targetCoreLib = request.CoreLibAssemblyName;
                BattleAdvice? cached = TryLookupCachedAdvice(request.CandidateRootKey, request.CandidateSteps,
                    request.CandidateScore, request.CandidateRouteKey, targetCoreLib, token);
                if (cached == null)
                {
                    Send(new PlannerWorkerProtocol.ResponseMessage
                    {
                        Type = "cache-miss",
                        RequestId = request.RequestId
                    });
                    return;
                }

                var verifyWatch = Stopwatch.StartNew();
                BattleTurnState actual = request.Root;
                string actualKey = request.RootKey;
                using (var rootKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib))
                {
                    if (rootKeys.Key(actual) != actualKey)
                        throw new InvalidOperationException("Deserialized reuse root key mismatch across IPC boundary.");
                }
                rootVerified = true;

                SelectionAdviceReuse.Observation[] observations = (request.Observations ?? Array.Empty<PlannerWorkerProtocol.WireObservation>())
                    .Select(obs => obs.IsActualRoot ? new SelectionAdviceReuse.Observation(actual)
                        : obs.Root != null ? new SelectionAdviceReuse.Observation(obs.Root)
                        : new SelectionAdviceReuse.Observation(obs.Room))
                    .ToArray();

                VerifiedAdviceContinuation? retained = cached.Continuation;
                VerifiedAdviceContinuation? matched = retained?.MatchObserved(actual, observations, targetCoreLib);
                string? finalStateKey = null;
                bool reusedSelection = false;
                bool samePosition = false;
                BattlePlanResult? plan = null;
                VerifiedAdviceContinuation? proof = null;

                if (matched != null)
                {
                    samePosition = retained != null && matched.SamePosition(retained);
                    if (!matched.MatchesFullRoot(actualKey))
                    {
                        matched = SelectionAdviceReuse.ReplayMatched(matched, actual, token, targetCoreLib,
                            verifiedRootKey: actualKey, onFinalStateKey: key => finalStateKey = key);
                    }
                    if (matched != null)
                    {
                        plan = matched.Remaining();
                        proof = matched;
                    }
                }

                if (proof == null)
                {
                    bool sameBattle = SelectionAdviceReuse.SameBattle(cached.Root, actual);
                    if (!sameBattle)
                    {
                        matched = SelectionAdviceReuse.MatchAfterObservations(cached, observations, actual, token,
                            targetCoreLib, verifiedRootKey: actualKey, onFinalStateKey: key => finalStateKey = key);
                        if (matched != null)
                        {
                            samePosition = retained != null && matched.SamePosition(retained);
                            plan = matched.Remaining();
                            proof = matched;
                        }
                    }
                    else
                    {
                        if (SelectionAdviceReuse.TryRebase(cached, actual, retainPlans: true, token,
                                out BattlePlanResult rebasedPlan, out VerifiedAdviceContinuation? rebasedProof,
                                verifiedRootKey: actualKey, targetCoreLib: targetCoreLib, assumedSameBattle: true,
                                onFinalStateKey: key => finalStateKey = key))
                        {
                            plan = rebasedPlan;
                            proof = rebasedProof;
                            reusedSelection = true;
                        }
                    }
                }

                string? missReason = null;
                if (proof == null && !reusedSelection)
                {
                    matched = PreviewContinuationReuse.TryMatchAndReplay(cached, observations, actual, actualKey, token,
                        out missReason, targetCoreLib, onFinalStateKey: key => finalStateKey = key);
                    if (matched != null)
                    {
                        samePosition = false;
                        plan = matched.Remaining();
                        proof = matched;
                        missReason = null;
                    }
                }

                token.ThrowIfCancellationRequested();
                if (plan == null || proof == null)
                {
                    Send(new PlannerWorkerProtocol.ResponseMessage
                    {
                        Type = reusedSelection ? "cache-miss" : "miss",
                        RequestId = request.RequestId,
                        ReuseMissReason = missReason
                    });
                    return;
                }

                if (string.IsNullOrEmpty(finalStateKey))
                {
                    using var fk = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                    finalStateKey = fk.Key(plan.State);
                }
                verifyWatch.Stop();
                token.ThrowIfCancellationRequested();

                CacheAdvice(actual, actualKey, plan, proof, targetCoreLib);
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "result",
                    RequestId = request.RequestId,
                    Verified = true,
                    VerifyElapsedMs = verifyWatch.Elapsed.TotalMilliseconds,
                    FinalStateKey = finalStateKey,
                    ReusedSelection = reusedSelection,
                    SamePosition = samePosition,
                    Plan = PlannerWorkerProtocol.ToWire(plan),
                    Continuation = PlannerWorkerProtocol.ToWire(proof)
                });
            }
            catch (OperationCanceledException)
            {
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "cancelled",
                    RequestId = request.RequestId
                });
            }
            catch (Exception error)
            {
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "error",
                    RequestId = request.RequestId,
                    Error = error.Message,
                    PlannerFault = rootVerified
                });
            }
            finally
            {
                lock (stateGate)
                {
                    if (ReferenceEquals(activeCts, cts))
                    {
                        activeCts = null;
                        activeTask = null;
                    }
                }
                cts.Dispose();
            }
        }

        private static void CancelActive(long requestId)
        {
            CancellationTokenSource? toCancel = null;
            lock (stateGate)
            {
                if (requestId == 0 || activeRequestId == requestId)
                    toCancel = activeCts;
            }
            try { toCancel?.Cancel(); } catch { }
        }

        private static void RunPlan(PlannerWorkerProtocol.RequestMessage request, Task? previousTask, CancellationTokenSource cts)
        {
            if (previousTask != null)
            {
                try { previousTask.Wait(TimeSpan.FromSeconds(5)); } catch { }
            }
            CancellationToken token = cts.Token;
            bool rootVerified = false;
            try
            {
                token.ThrowIfCancellationRequested();
                if (request.Root == null || string.IsNullOrEmpty(request.RootKey))
                    throw new InvalidOperationException("Plan request requires both Root and RootKey.");

                string? targetCoreLib = request.CoreLibAssemblyName;
                using (var rootKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib))
                {
                    string actualKey = rootKeys.Key(request.Root);
                    if (actualKey != request.RootKey)
                        throw new InvalidOperationException("Deserialized root key mismatch across IPC boundary.");
                }
                rootVerified = true;

                var options = new BattlePlannerOptions(
                    maxNodes: request.MaxNodes,
                    maxTurns: request.MaxTurns,
                    beamWidth: request.BeamWidth,
                    maxActionsPerTurn: request.MaxActionsPerTurn > 0 ? request.MaxActionsPerTurn : 12,
                    timeLimit: TimeSpan.FromMilliseconds(request.TimeLimitMs),
                    preferredDeploymentRoom: request.PreferredDeploymentRoom,
                    useTacticalSeed: request.UseTacticalSeed,
                    allowShorterHorizon: request.AllowShorterHorizon,
                    searchToBattleEnd: request.SearchToBattleEnd,
                    maxSteps: request.MaxSteps,
                    stopAtBestPyreHealth: request.StopAtBestPyreHealth);

                BattlePlanResult plan;
                if (request.StreamProgressive && request.RetainPlans)
                {
                    using var progressiveCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                    CancellationToken pToken = progressiveCts.Token;
                    object pLock = new object();
                    BattlePlanResult? pendingWin = null;
                    Task? verifierTask = null;

                    void QueueProgressiveWin(BattlePlanResult candidateWin)
                    {
                        if (pToken.IsCancellationRequested) return;
                        lock (pLock)
                        {
                            if (pToken.IsCancellationRequested) return;
                            if (pendingWin != null && candidateWin.Score > pendingWin.Score) return;
                            pendingWin = candidateWin;
                            if (verifierTask != null && !verifierTask.IsCompleted) return;
                            verifierTask = Task.Run(() =>
                            {
                                while (true)
                                {
                                    BattlePlanResult? next;
                                    lock (pLock)
                                    {
                                        next = pendingWin;
                                        pendingWin = null;
                                        if (next == null || pToken.IsCancellationRequested) return;
                                    }
                                    try
                                    {
                                        var pv = Stopwatch.StartNew();
                                        string? finalKey = null;
                                        VerifiedAdviceContinuation? pProof = BattleAdviceSession.VerifyAndRetain(
                                            request.Root, next, true, pToken, verifiedRootKey: request.RootKey,
                                            targetCoreLib: targetCoreLib, onFinalStateKey: key => finalKey = key);
                                        if (string.IsNullOrEmpty(finalKey))
                                        {
                                            using var fk = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                                            finalKey = fk.Key(next.State);
                                        }
                                        pv.Stop();
                                        if (pToken.IsCancellationRequested || pProof == null) continue;
                                        CacheAdvice(request.Root, request.RootKey, next, pProof, targetCoreLib);
                                        Send(new PlannerWorkerProtocol.ResponseMessage
                                        {
                                            Type = "progressive",
                                            RequestId = request.RequestId,
                                            Verified = true,
                                            VerifyElapsedMs = pv.Elapsed.TotalMilliseconds,
                                            FinalStateKey = finalKey,
                                            Plan = PlannerWorkerProtocol.ToWire(next),
                                            Continuation = PlannerWorkerProtocol.ToWire(pProof)
                                        });
                                    }
                                    catch { /* Obsolete or cancelled progressive verification. */ }
                                }
                            });
                        }
                    }

                    try
                    {
                        plan = ParallelBattlePlanner.Plan(request.Root, options, request.SearchWorkers, token, QueueProgressiveWin);
                    }
                    finally
                    {
                        Task? activeVerifier;
                        lock (pLock)
                        {
                            pendingWin = null;
                            progressiveCts.Cancel();
                            activeVerifier = verifierTask;
                        }
                        if (activeVerifier != null && !activeVerifier.IsCompleted)
                            try { activeVerifier.Wait(TimeSpan.FromSeconds(2)); } catch { }
                    }
                }
                else
                {
                    plan = ParallelBattlePlanner.Plan(request.Root, options, request.SearchWorkers, token);
                }

                token.ThrowIfCancellationRequested();

                bool verified = false;
                VerifiedAdviceContinuation? proof = null;
                string? finalStateKey = null;
                var verifyWatch = Stopwatch.StartNew();
                if (!plan.Cancelled && (plan.CompletedHorizon || plan.UsedShorterHorizon) && plan.Steps.Count > 0)
                {
                    proof = BattleAdviceSession.VerifyAndRetain(request.Root, plan, request.RetainPlans, token,
                        verifiedRootKey: request.RootKey, targetCoreLib: targetCoreLib,
                        onFinalStateKey: key => finalStateKey = key);
                    if (string.IsNullOrEmpty(finalStateKey))
                    {
                        using var fk = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
                        finalStateKey = fk.Key(plan.State);
                    }
                    verified = true;
                    CacheAdvice(request.Root, request.RootKey, plan, proof, targetCoreLib);
                }
                verifyWatch.Stop();
                token.ThrowIfCancellationRequested();

                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "result",
                    RequestId = request.RequestId,
                    Verified = verified,
                    VerifyElapsedMs = verifyWatch.Elapsed.TotalMilliseconds,
                    FinalStateKey = finalStateKey,
                    Plan = PlannerWorkerProtocol.ToWire(plan),
                    Continuation = PlannerWorkerProtocol.ToWire(proof)
                });
            }
            catch (OperationCanceledException)
            {
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "cancelled",
                    RequestId = request.RequestId
                });
            }
            catch (Exception error)
            {
                Send(new PlannerWorkerProtocol.ResponseMessage
                {
                    Type = "error",
                    RequestId = request.RequestId,
                    Error = error.Message,
                    PlannerFault = rootVerified
                });
            }
            finally
            {
                lock (stateGate)
                {
                    if (ReferenceEquals(activeCts, cts))
                    {
                        activeCts = null;
                        activeTask = null;
                    }
                }
                cts.Dispose();
            }
        }

        private static void Send(PlannerWorkerProtocol.ResponseMessage message)
        {
            lock (writeGate)
            {
                PlannerWorkerProtocol.WriteFrame(stdout, message);
            }
        }

        private static int ParseParentPid(string[] args)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "--parent-pid" && int.TryParse(args[i + 1], out int pid) && pid > 0)
                    return pid;
            return 0;
        }

        private static void StartParentWatchdog(int parentPid)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    using Process parent = Process.GetProcessById(parentPid);
                    parent.WaitForExit();
                }
                catch { /* Parent already exited or inaccessible. */ }
                Environment.Exit(0);
            })
            { IsBackground = true, Name = "PojuParentWatchdog" };
            thread.Start();
        }
    }
}
