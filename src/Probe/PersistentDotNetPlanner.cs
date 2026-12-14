using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using MonsterTrain2Poju.Model;

namespace MonsterTrain2Poju.Probe
{
    // Maintains a single warm out-of-process .NET 8 PojuPlannerWorker daemon so
    // search and verification run on RyuJIT + generational concurrent GC across
    // 1-8 cores without Unity Mono Boehm GC contention. Automatically falls back
    // to in-process Mono execution if the worker binary or .NET 8 runtime is absent.
    internal sealed class PersistentDotNetPlanner : IDisposable
    {
        private readonly Action<string>? logInfo;
        private readonly Action<string>? logWarn;
        private readonly string fileName;
        private readonly string baseArguments;
        private readonly string workerDisplayPath;
        private readonly object lifecycleGate = new object();
        private readonly object writeGate = new object();
        private Process? process;
        private Stream? stdin;
        private Stream? stdout;
        private long nextRequestId;
        private int consecutiveFailures;
        private bool permanentlyDisabled;
        private bool disposed;

        internal bool IsAvailable => !disposed && !permanentlyDisabled;
        internal int WorkerPid { get { lock (lifecycleGate) return process != null && !process.HasExited ? process.Id : 0; } }
        internal string? WorkerRuntime { get; private set; }

        internal void WarmUpAsync()
        {
            if (!IsAvailable) return;
            System.Threading.Tasks.Task.Run(() =>
            {
                try { EnsureStarted(); }
                catch (Exception error)
                {
                    logWarn?.Invoke("POJU-DOTNET-WORKER warmup failed (will retry or fallback): " + error.Message);
                }
            });
        }

        private PersistentDotNetPlanner(Action<string>? logInfo, Action<string>? logWarn,
            string fileName, string baseArguments, string workerDisplayPath)
        {
            this.logInfo = logInfo;
            this.logWarn = logWarn;
            this.fileName = fileName;
            this.baseArguments = baseArguments;
            this.workerDisplayPath = workerDisplayPath;
        }

        internal static PersistentDotNetPlanner? TryCreate(Action<string>? logInfo = null, Action<string>? logWarn = null,
            string? defaultBepInExRoot = null, string? explicitWorkerPath = null)
        {
            if (Environment.GetEnvironmentVariable("MT2_POJU_DISABLE_DOTNET_WORKER") == "1") return null;
            if (!TryResolveLaunch(defaultBepInExRoot, explicitWorkerPath, out string fileName, out string baseArgs, out string displayPath))
                return null;
            return new PersistentDotNetPlanner(logInfo, logWarn, fileName, baseArgs, displayPath);
        }

        internal static bool TryResolveLaunch(string? defaultBepInExRoot, string? explicitWorkerPath,
            out string fileName, out string baseArguments, out string displayPath)
        {
            fileName = "";
            baseArguments = "";
            displayPath = "";

            string? candidate = explicitWorkerPath;
            if (string.IsNullOrEmpty(candidate))
                candidate = Environment.GetEnvironmentVariable("MT2_POJU_WORKER_DLL");
            if (string.IsNullOrEmpty(candidate))
            {
                string? bepInExRoot = Environment.GetEnvironmentVariable("MT2_PROBE_DATA_DIR");
                if (string.IsNullOrEmpty(bepInExRoot)) bepInExRoot = defaultBepInExRoot;
                if (!string.IsNullOrEmpty(bepInExRoot))
                {
                    string standard = Path.Combine(bepInExRoot, "PojuAdvisor", "worker", "PojuPlannerWorker.dll");
                    if (File.Exists(standard)) candidate = standard;
                }
            }
            if (string.IsNullOrEmpty(candidate))
            {
                string? assemblyDir = Path.GetDirectoryName(typeof(PersistentDotNetPlanner).Assembly.Location);
                if (!string.IsNullOrEmpty(assemblyDir))
                {
                    string sibling = Path.Combine(assemblyDir, "worker", "PojuPlannerWorker.dll");
                    if (File.Exists(sibling)) candidate = sibling;
                }
            }
            if (string.IsNullOrEmpty(candidate) || !File.Exists(candidate)) return false;

            string fullPath = Path.GetFullPath(candidate);
            displayPath = fullPath;
            int parentPid = Process.GetCurrentProcess().Id;

            if (fullPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                fileName = fullPath;
                baseArguments = "--parent-pid " + parentPid;
                return true;
            }

            string apphost = Path.ChangeExtension(fullPath, ".exe");
            if (Environment.OSVersion.Platform == PlatformID.Win32NT && File.Exists(apphost))
            {
                fileName = apphost;
                baseArguments = "--parent-pid " + parentPid;
                displayPath = apphost;
                return true;
            }

            string? dotnet = ResolveDotNetExecutable();
            if (string.IsNullOrEmpty(dotnet)) return false;
            fileName = dotnet!;
            baseArguments = Quote(fullPath) + " --parent-pid " + parentPid;
            return true;
        }

        private static string? ResolveDotNetExecutable()
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                string programFiles = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "dotnet.exe");
                if (File.Exists(programFiles)) return programFiles;
            }
            else
            {
                foreach (string path in new[] { "/usr/local/share/dotnet/dotnet", "/usr/bin/dotnet", "/opt/homebrew/bin/dotnet" })
                    if (File.Exists(path)) return path;
            }
            return "dotnet";
        }

        internal bool TrySearch(BattleTurnState root, string rootKey, BattlePlannerOptions options,
            int maxSearchWorkers, bool streamProgressive, bool retainPlans, CancellationToken token,
            Action<VerifiedSearchOutput>? onVerifiedWin, out VerifiedSearchOutput? output)
        {
            output = null;
            if (!IsAvailable) return false;
            token.ThrowIfCancellationRequested();

            long requestId = Interlocked.Increment(ref nextRequestId);
            try
            {
                EnsureStarted();
                var request = new PlannerWorkerProtocol.RequestMessage
                {
                    Type = "plan",
                    RequestId = requestId,
                    RootKey = rootKey,
                    CoreLibAssemblyName = typeof(int).Assembly.FullName,
                    Root = root,
                    MaxNodes = options.MaxNodes,
                    MaxTurns = options.MaxTurns,
                    BeamWidth = options.BeamWidth,
                    MaxActionsPerTurn = options.MaxActionsPerTurn,
                    TimeLimitMs = (int)Math.Max(100, Math.Round(options.TimeLimit.TotalMilliseconds)),
                    PreferredDeploymentRoom = options.PreferredDeploymentRoom,
                    UseTacticalSeed = options.UseTacticalSeed,
                    AllowShorterHorizon = options.AllowShorterHorizon,
                    SearchToBattleEnd = options.SearchToBattleEnd,
                    MaxSteps = options.MaxSteps,
                    StopAtBestPyreHealth = options.StopAtBestPyreHealth,
                    SearchWorkers = maxSearchWorkers,
                    StreamProgressive = streamProgressive,
                    RetainPlans = retainPlans
                };

                SendFrame(request);

                int hardTimeoutMs = Math.Max(30000, request.TimeLimitMs * 2 + 25000);
                int timedOutFlag = 0;
                using var watchdog = new Timer(_ =>
                {
                    Interlocked.Exchange(ref timedOutFlag, 1);
                    TrySendCancel(requestId);
                    ResetProcess(forceKill: true);
                }, null, hardTimeoutMs, Timeout.Infinite);

                using var cancelReg = token.Register(() => TrySendCancel(requestId));

                Stream? reader = stdout;
                if (reader == null) throw new IOException("Worker stdout closed.");

                while (true)
                {
                    PlannerWorkerProtocol.ResponseMessage? resp = PlannerWorkerProtocol.ReadFrame<PlannerWorkerProtocol.ResponseMessage>(reader);
                    if (resp == null)
                    {
                        if (token.IsCancellationRequested) token.ThrowIfCancellationRequested();
                        throw new IOException(Volatile.Read(ref timedOutFlag) == 1
                            ? "Worker exceeded hard deadline." : "Worker exited unexpectedly.");
                    }
                    if (resp.RequestId != requestId) continue;

                    if (resp.Type == "progressive")
                    {
                        if (!token.IsCancellationRequested && resp.Verified &&
                            TryDecodeVerified(resp, rootKey, out VerifiedSearchOutput? win) && win != null)
                        {
                            onVerifiedWin?.Invoke(win);
                        }
                        continue;
                    }
                    if (resp.Type == "cancelled")
                    {
                        token.ThrowIfCancellationRequested();
                        throw new OperationCanceledException();
                    }
                    if (resp.Type == "error")
                    {
                        if (resp.PlannerFault)
                        {
                            // IPC transport and deserialization succeeded; keep the
                            // warm .NET 8 daemon alive instead of penalizing it for a
                            // deterministic model/planner fault on one snapshot.
                            logWarn?.Invoke("POJU-DOTNET-WORKER planner fault (daemon kept warm): " + (resp.Error ?? "unknown"));
                            output = null;
                            return false;
                        }
                        throw new InvalidOperationException("Worker error: " + (resp.Error ?? "unknown"));
                    }
                    if (resp.Type == "result")
                    {
                        if (resp.Plan == null) throw new InvalidOperationException("Worker returned empty plan.");
                        token.ThrowIfCancellationRequested();
                        consecutiveFailures = 0;
                        if (resp.Verified && TryDecodeVerified(resp, rootKey, out VerifiedSearchOutput? verified) && verified != null)
                        {
                            output = verified;
                            return true;
                        }
                        BattlePlanResult rawPlan = PlannerWorkerProtocol.FromWire(resp.Plan);
                        output = new VerifiedSearchOutput(rawPlan, null, TimeSpan.Zero, alreadyVerified: false);
                        return true;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception error)
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException(token);
                int failures = Interlocked.Increment(ref consecutiveFailures);
                logWarn?.Invoke("POJU-DOTNET-WORKER fallback (" + failures + "/2): " + error.Message);
                ResetProcess(forceKill: true);
                if (failures >= 2)
                {
                    permanentlyDisabled = true;
                    logWarn?.Invoke("POJU-DOTNET-WORKER disabled for this session; using in-process planner.");
                }
                output = null;
                return false;
            }
        }

        internal DaemonReuseResult TryReuse(BattleAdvice candidate,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations, BattleTurnState actualRoot,
            string actualRootKey, CancellationToken token)
        {
            if (!IsAvailable) return DaemonReuseResult.Unavailable;
            token.ThrowIfCancellationRequested();

            long requestId = Interlocked.Increment(ref nextRequestId);
            try
            {
                EnsureStarted();
                var wireObservations = new PlannerWorkerProtocol.WireObservation[observations.Count];
                for (int i = 0; i < observations.Count; i++)
                {
                    SelectionAdviceReuse.Observation obs = observations[i];
                    if (obs.Root == null)
                        wireObservations[i] = new PlannerWorkerProtocol.WireObservation { Room = obs.Room };
                    else if (ReferenceEquals(obs.Root, actualRoot))
                        wireObservations[i] = new PlannerWorkerProtocol.WireObservation { Room = -1, IsActualRoot = true };
                    else
                        wireObservations[i] = new PlannerWorkerProtocol.WireObservation { Room = -1, Root = obs.Root };
                }

                using var routeKeys = new BattleStateKeys();
                var request = new PlannerWorkerProtocol.RequestMessage
                {
                    Type = "reuse",
                    RequestId = requestId,
                    RootKey = actualRootKey,
                    CandidateRootKey = candidate.RootKey,
                    CandidateSteps = candidate.Plan.Steps.Count,
                    CandidateScore = candidate.Plan.Score,
                    CandidateRouteKey = routeKeys.SnapshotKey(candidate.Plan.Steps.ToArray()),
                    CoreLibAssemblyName = typeof(int).Assembly.FullName,
                    Root = actualRoot,
                    Observations = wireObservations
                };

                SendFrame(request);

                const int hardTimeoutMs = 15000;
                int timedOutFlag = 0;
                using var watchdog = new Timer(_ =>
                {
                    Interlocked.Exchange(ref timedOutFlag, 1);
                    TrySendCancel(requestId);
                    ResetProcess(forceKill: true);
                }, null, hardTimeoutMs, Timeout.Infinite);

                using var cancelReg = token.Register(() => TrySendCancel(requestId));

                Stream? reader = stdout;
                if (reader == null) throw new IOException("Worker stdout closed.");

                while (true)
                {
                    PlannerWorkerProtocol.ResponseMessage? resp = PlannerWorkerProtocol.ReadFrame<PlannerWorkerProtocol.ResponseMessage>(reader);
                    if (resp == null)
                    {
                        if (token.IsCancellationRequested) token.ThrowIfCancellationRequested();
                        throw new IOException(Volatile.Read(ref timedOutFlag) == 1
                            ? "Worker reuse exceeded hard deadline." : "Worker exited unexpectedly during reuse.");
                    }
                    if (resp.RequestId != requestId) continue;

                    if (resp.Type == "cancelled")
                    {
                        token.ThrowIfCancellationRequested();
                        throw new OperationCanceledException();
                    }
                    if (resp.Type == "cache-miss")
                    {
                        consecutiveFailures = 0;
                        return DaemonReuseResult.Unavailable;
                    }
                    if (resp.Type == "miss")
                    {
                        consecutiveFailures = 0;
                        return DaemonReuseResult.Missed(resp.ReuseMissReason);
                    }
                    if (resp.Type == "error")
                    {
                        if (resp.PlannerFault)
                        {
                            logWarn?.Invoke("POJU-DOTNET-WORKER reuse planner fault (daemon kept warm): " + (resp.Error ?? "unknown"));
                            return DaemonReuseResult.Unavailable;
                        }
                        throw new InvalidOperationException("Worker reuse error: " + (resp.Error ?? "unknown"));
                    }
                    if (resp.Type == "result")
                    {
                        token.ThrowIfCancellationRequested();
                        consecutiveFailures = 0;
                        if (resp.Verified && TryDecodeVerified(resp, actualRootKey, out VerifiedSearchOutput? verified) &&
                            verified?.Continuation != null)
                        {
                            return DaemonReuseResult.Matched(verified.Plan, verified.Continuation,
                                resp.ReusedSelection, resp.SamePosition);
                        }
                        logWarn?.Invoke("POJU-DOTNET-WORKER reuse failed integrity check; falling back locally.");
                        return DaemonReuseResult.Unavailable;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception error)
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException(token);
                int failures = Interlocked.Increment(ref consecutiveFailures);
                logWarn?.Invoke("POJU-DOTNET-WORKER reuse fallback (" + failures + "/2): " + error.Message);
                ResetProcess(forceKill: true);
                if (failures >= 2)
                {
                    permanentlyDisabled = true;
                    logWarn?.Invoke("POJU-DOTNET-WORKER disabled for this session; using in-process planner.");
                }
                return DaemonReuseResult.Unavailable;
            }
        }

        private static bool TryDecodeVerified(PlannerWorkerProtocol.ResponseMessage response, string expectedRootKey,
            out VerifiedSearchOutput? output)
        {
            output = null;
            if (response.Plan == null || string.IsNullOrEmpty(response.FinalStateKey)) return false;
            var checkWatch = Stopwatch.StartNew();
            BattlePlanResult plan = PlannerWorkerProtocol.FromWire(response.Plan);
            VerifiedAdviceContinuation? continuation = PlannerWorkerProtocol.FromWire(plan, response.Continuation);
            if (continuation == null || !continuation.MatchesFullRoot(expectedRootKey)) return false;
            if (plan.Steps.Count == 0 || plan.TurnsCompleted != plan.Steps.Count(step => step.IsEndTurn)) return false;
            if (BattlePlanner.Evaluate(plan.State, plan.Outcome) != plan.Score) return false;
            using (var keys = new BattleStateKeys())
            {
                if (keys.Key(plan.State) != response.FinalStateKey) return false;
            }
            checkWatch.Stop();
            TimeSpan totalVerify = TimeSpan.FromMilliseconds(Math.Max(0, response.VerifyElapsedMs)) + checkWatch.Elapsed;
            output = new VerifiedSearchOutput(plan, continuation, totalVerify, alreadyVerified: true);
            return true;
        }

        private void EnsureStarted()
        {
            lock (lifecycleGate)
            {
                if (disposed) throw new ObjectDisposedException(nameof(PersistentDotNetPlanner));
                if (process != null && !process.HasExited && stdin != null && stdout != null) return;
                ResetProcessLocked(forceKill: true);

                var info = new ProcessStartInfo(fileName, baseArguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                Process started = Process.Start(info) ?? throw new InvalidOperationException("Failed to start PojuPlannerWorker.");
                started.ErrorDataReceived += (_, args) =>
                {
                    if (!string.IsNullOrEmpty(args.Data))
                        logWarn?.Invoke("POJU-DOTNET-WORKER stderr: " + args.Data);
                };
                started.BeginErrorReadLine();

                Stream outStream = started.StandardOutput.BaseStream;
                PlannerWorkerProtocol.ResponseMessage? ready = null;
                Exception? readError = null;
                var readyDone = new ManualResetEventSlim();
                var handshakeThread = new Thread(() =>
                {
                    try { ready = PlannerWorkerProtocol.ReadFrame<PlannerWorkerProtocol.ResponseMessage>(outStream); }
                    catch (Exception ex) { readError = ex; }
                    finally { readyDone.Set(); }
                })
                { IsBackground = true, Name = "PojuWorkerHandshake" };
                handshakeThread.Start();

                if (!readyDone.Wait(TimeSpan.FromSeconds(8)) || readError != null || ready?.Type != "ready")
                {
                    try { if (!started.HasExited) started.Kill(); } catch { }
                    started.Dispose();
                    throw new InvalidOperationException("PojuPlannerWorker handshake failed: " +
                        (readError?.Message ?? ready?.Type ?? "timeout"));
                }

                process = started;
                stdin = started.StandardInput.BaseStream;
                stdout = outStream;
                WorkerRuntime = ready.Runtime;
                logInfo?.Invoke("POJU-DOTNET-WORKER ready pid=" + started.Id + " runtime=" + ready.Runtime + " path=" + workerDisplayPath);
            }
        }

        private void SendFrame(PlannerWorkerProtocol.RequestMessage request)
        {
            lock (writeGate)
            {
                Stream? target = stdin;
                if (target == null) throw new IOException("Worker stdin unavailable.");
                PlannerWorkerProtocol.WriteFrame(target, request);
            }
        }

        private void TrySendCancel(long requestId)
        {
            try
            {
                lock (writeGate)
                {
                    if (stdin == null || process == null || process.HasExited) return;
                    PlannerWorkerProtocol.WriteFrame(stdin, new PlannerWorkerProtocol.RequestMessage
                    {
                        Type = "cancel",
                        RequestId = requestId
                    });
                }
            }
            catch { /* Best-effort cancel. */ }
        }

        private void ResetProcess(bool forceKill)
        {
            lock (lifecycleGate) ResetProcessLocked(forceKill);
        }

        private void ResetProcessLocked(bool forceKill)
        {
            Process? existing = process;
            Stream? existingIn = stdin;
            process = null;
            stdin = null;
            stdout = null;
            if (existingIn != null)
            {
                try
                {
                    lock (writeGate)
                    {
                        if (!forceKill && existing != null && !existing.HasExited)
                            PlannerWorkerProtocol.WriteFrame(existingIn, new PlannerWorkerProtocol.RequestMessage { Type = "shutdown" });
                        existingIn.Dispose();
                    }
                }
                catch { }
            }
            if (existing != null)
            {
                try
                {
                    if (!existing.HasExited)
                    {
                        if (forceKill || !existing.WaitForExit(500)) existing.Kill();
                    }
                }
                catch { }
                finally { existing.Dispose(); }
            }
        }

        public void Dispose()
        {
            lock (lifecycleGate)
            {
                if (disposed) return;
                disposed = true;
                ResetProcessLocked(forceKill: false);
            }
        }

        private static string Quote(string path) => "\"" + path + "\"";
    }
}
