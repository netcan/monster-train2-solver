using System;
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
        private static readonly object writeGate = new object();
        private static readonly object stateGate = new object();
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
                        StartPlan(request);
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

        private static void StartPlan(PlannerWorkerProtocol.RequestMessage request)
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
                activeTask = Task.Run(() => RunPlan(request, previousTask, cts));
            }
            try { previousCts?.Cancel(); } catch { }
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
                                        VerifiedAdviceContinuation? pProof = BattleAdviceSession.VerifyAndRetain(
                                            request.Root, next, true, pToken, verifiedRootKey: request.RootKey,
                                            targetCoreLib: targetCoreLib);
                                        string finalKey;
                                        using (var fk = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib)) finalKey = fk.Key(next.State);
                                        pv.Stop();
                                        if (pToken.IsCancellationRequested || pProof == null) continue;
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
                        verifiedRootKey: request.RootKey, targetCoreLib: targetCoreLib);
                    using (var fk = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib)) finalStateKey = fk.Key(plan.State);
                    verified = true;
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
