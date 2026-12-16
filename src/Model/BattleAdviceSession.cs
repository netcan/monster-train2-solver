using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonsterTrain2Poju.Model
{
    public enum BattleAdviceStatus { Idle, Planning, Ready, Unavailable, Disposed }

    public sealed class BattleAdvice
    {
        public BattleTurnState Root { get; }
        public string RootKey { get; }
        public BattlePlanResult Plan { get; }
        public TimeSpan CaptureElapsed { get; }
        public TimeSpan PreparationElapsed { get; }
        public TimeSpan QueueElapsed { get; }
        public TimeSpan VerificationElapsed { get; }
        public TimeSpan ReuseCheckElapsed { get; }
        public TimeSpan PlanVerificationElapsed => VerificationElapsed - ReuseCheckElapsed;
        public bool ReusedWinningContinuation { get; }
        public bool ReusedContinuation { get; }
        public bool ReusedSelection { get; }
        public bool CurrentActionOnly { get; }
        public bool IsProgressive { get; }
        public string? ReuseMissReason { get; }
        internal VerifiedAdviceContinuation? Continuation { get; }
        internal Dictionary<string, SelectionAdviceReuse.Result> SelectionCache { get; }
        private readonly long requestedAt;
        internal long RequestedAt => requestedAt;
        internal BattleAdvice AsProgressive() => new BattleAdvice(Root, RootKey, Plan, CaptureElapsed,
            QueueElapsed, VerificationElapsed, requestedAt, Continuation, ReusedWinningContinuation,
            ReusedSelection, ReusedContinuation, PreparationElapsed, SelectionCache, ReuseCheckElapsed,
            isProgressive: true);
        public TimeSpan ResponseElapsed => CaptureElapsed + PreparationElapsed + Since(requestedAt);
        internal static TimeSpan Since(long timestamp) => TimeSpan.FromSeconds(
            (Stopwatch.GetTimestamp() - timestamp) / (double)Stopwatch.Frequency);
        internal BattleAdvice(BattleTurnState root, string key, BattlePlanResult plan,
            TimeSpan captureElapsed, TimeSpan queueElapsed, TimeSpan verificationElapsed, long requestedAt,
            VerifiedAdviceContinuation? continuation = null, bool reusedWinningContinuation = false, bool reusedSelection = false,
            bool reusedContinuation = false, TimeSpan preparationElapsed = default,
            Dictionary<string, SelectionAdviceReuse.Result>? selectionCache = null, TimeSpan reuseCheckElapsed = default,
            bool currentActionOnly = false, bool isProgressive = false, string? reuseMissReason = null)
        {
            Root = root; RootKey = key; Plan = plan; CaptureElapsed = captureElapsed;
            PreparationElapsed = preparationElapsed;
            QueueElapsed = queueElapsed; VerificationElapsed = verificationElapsed; this.requestedAt = requestedAt;
            ReuseCheckElapsed = reuseCheckElapsed;
            Continuation = continuation; ReusedWinningContinuation = reusedWinningContinuation;
            ReusedContinuation = reusedContinuation;
            ReusedSelection = reusedSelection;
            CurrentActionOnly = currentActionOnly;
            IsProgressive = isProgressive;
            ReuseMissReason = reuseMissReason;
            SelectionCache = selectionCache ?? new Dictionary<string, SelectionAdviceReuse.Result>(StringComparer.Ordinal);
        }
    }

    internal sealed class VerifiedSearchOutput
    {
        internal BattlePlanResult Plan { get; }
        internal VerifiedAdviceContinuation? Continuation { get; }
        internal TimeSpan VerificationElapsed { get; }
        internal bool AlreadyVerified { get; }
        internal VerifiedSearchOutput(BattlePlanResult plan, VerifiedAdviceContinuation? continuation,
            TimeSpan verificationElapsed, bool alreadyVerified = true)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
            Continuation = continuation;
            VerificationElapsed = verificationElapsed;
            AlreadyVerified = alreadyVerified;
        }
    }

    internal enum DaemonReuseStatus { Unavailable, Miss, Matched }

    internal sealed class DaemonReuseResult
    {
        internal static readonly DaemonReuseResult Unavailable = new DaemonReuseResult(DaemonReuseStatus.Unavailable);
        internal static readonly DaemonReuseResult Miss = new DaemonReuseResult(DaemonReuseStatus.Miss);

        internal DaemonReuseStatus Status { get; }
        internal BattlePlanResult? Plan { get; }
        internal VerifiedAdviceContinuation? Continuation { get; }
        internal bool ReusedSelection { get; }
        internal bool SamePosition { get; }
        internal string? MissReason { get; }

        private DaemonReuseResult(DaemonReuseStatus status, BattlePlanResult? plan = null,
            VerifiedAdviceContinuation? continuation = null, bool reusedSelection = false, bool samePosition = false,
            string? missReason = null)
        {
            Status = status;
            Plan = plan;
            Continuation = continuation;
            ReusedSelection = reusedSelection;
            SamePosition = samePosition;
            MissReason = missReason;
        }

        internal static DaemonReuseResult Missed(string? reason) =>
            string.IsNullOrEmpty(reason) ? Miss : new DaemonReuseResult(DaemonReuseStatus.Miss, missReason: reason);

        internal static DaemonReuseResult Matched(BattlePlanResult plan, VerifiedAdviceContinuation continuation,
            bool reusedSelection, bool samePosition) =>
            new DaemonReuseResult(DaemonReuseStatus.Matched, plan, continuation, reusedSelection, samePosition);
    }

    // Owned by the UI thread. Only immutable model snapshots enter the single
    // worker; cancellation never waits on the UI and obsolete work cannot publish.
    public sealed class BattleAdviceSession : IDisposable
    {
        private readonly Func<BattleTurnState, CancellationToken, BattlePlanResult> search;
        private readonly Func<BattleTurnState, CancellationToken, Action<BattlePlanResult>?, BattlePlanResult>? progressiveSearch;
        private readonly Func<BattleTurnState, string, CancellationToken, Action<VerifiedSearchOutput>?, VerifiedSearchOutput>? verifiedSearch;
        private readonly Func<BattleAdvice, IReadOnlyList<SelectionAdviceReuse.Observation>, BattleTurnState, string, CancellationToken, DaemonReuseResult>? daemonReuse;
        private readonly Action<BattleTurnState, BattlePlanResult> verify;
        private readonly bool retainPlans;
        private readonly int? endlessActionFloor;
        private readonly object preparationOwner = new object();
        private VerifiedAdviceContinuation? continuation;
        public BattleAdvice? WinningTurnStart { get; private set; }
        private BattleAdvice? pendingUndo;

        private void RememberWin(BattleAdvice advice)
        {
            if (advice.CurrentActionOnly || advice.Continuation?.IsWinning != true) return;
            if (WinningTurnStart == null || WinningTurnStart.Root.Spawn.Turn != advice.Root.Spawn.Turn ||
                WinningTurnStart.RootKey == advice.RootKey && Pyre(advice.Plan.State) > Pyre(WinningTurnStart.Plan.State))
                WinningTurnStart = advice;
        }
        private Task<BattleAdvice>? worker;
        private BattleAdvice? workerProgressive;
        private readonly bool refineWholeBattleTurns;
        private CancellationTokenSource? cancellation;
        private BattleTurnState? pending;
        private BattleTurnState? observed;
        private bool observedKeyPrepared;
        private BattleAdvice? reusable;
        private readonly List<SelectionAdviceReuse.Observation> reuseObservations = new List<SelectionAdviceReuse.Observation>();
        private int workerObservationCount;
        private string? pendingKey, currentKey, workerRootKey;
        private long generation, workerGeneration;
        private long observationVersion;
        private long searchCount;
        private long pendingRequestedAt;
        private TimeSpan pendingCaptureElapsed;
        private TimeSpan pendingPreparationElapsed;
        private bool disposed;
        public BattleAdviceStatus Status { get; private set; }
        public BattleAdvice? Current { get; private set; }
        public BattleAdvice? Progressive { get; private set; }
        public string? Error { get; private set; }
        public long Generation => generation;
        public long SearchCount => Interlocked.Read(ref searchCount);

        // A view change records only its order. No hashing, model traversal,
        // worker cancellation or publication happens until a gameplay capture.
        public void BrowseRoom(int roomIndex) => BrowseRoom(roomIndex, false);

        internal void BrowseRoom(int roomIndex, bool force)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleAdviceSession));
            if (roomIndex < 0) throw new ArgumentOutOfRangeException(nameof(roomIndex));
            var previous = reuseObservations.Count > 0 ? reuseObservations[reuseObservations.Count - 1] : null;
            int previousRoom = previous?.Root?.SelectedRoom ?? previous?.Room ?? observed?.SelectedRoom ?? -1;
            if (force || previousRoom != roomIndex) reuseObservations.Add(new SelectionAdviceReuse.Observation(roomIndex));
        }

        // Used only by isolated native acceptance, which supplies a fresh full
        // capture. The player does not call this while browsing or idling.
        internal bool MatchesCurrentRoot(BattleTurnState root)
        {
            if (Current == null) return false;
            if (Current.CurrentActionOnly)
            {
                using var keys = new BattleStateKeys();
                return reuseObservations.Count == 0 && keys.Key(root) == Current.RootKey;
            }
            if (reuseObservations.Count == 0)
            { using var keys = new BattleStateKeys(); return keys.Key(root) == Current.RootKey ||
                    AbilityCacheAdviceReuse.Matches(Current.Root, root, keys); }
            // Automatic native focus may update only the selection frame,
            // without the preview refresh performed by a user floor click.
            // Accept this only against the latest recorded view and the full
            // captured battle; all allocator, callback and RNG fields remain keyed.
            if (reuseObservations.All(item => item.Root == null) &&
                reuseObservations[reuseObservations.Count - 1].Room == root.SelectedRoom)
            {
                using var viewKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: true);
                if (viewKeys.Key(Current.Root) == viewKeys.Key(root)) return true;
            }
            BattleTurnState projected = Current.Root;
            foreach (var observation in reuseObservations)
            {
                if (observation.Root != null) return false;
                BattleTurnResult selected = BattleTurnModel.SelectRoom(projected, observation.Room);
                if (!selected.Supported) return false;
                projected = selected.State!;
            }
            using var selectionKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            return selectionKeys.Key(projected) == selectionKeys.Key(root) ||
                AbilityCacheAdviceReuse.Matches(projected, root, selectionKeys);
        }

        public BattleAdviceSession(BattlePlannerOptions? options = null, int maxSearchWorkers = 1)
            : this((root, token) =>
            {
                return ParallelBattlePlanner.Plan(root, options ?? new BattlePlannerOptions(
                    256, 3, 8, timeLimit: TimeSpan.FromSeconds(3)), maxSearchWorkers, token);
            }) { }

        internal BattleAdviceSession(Func<BattleTurnState, CancellationToken, BattlePlanResult> search, int? endlessActionFloor = null)
            : this(search, Verify) { retainPlans = true; this.endlessActionFloor = endlessActionFloor; }

        internal BattleAdviceSession(Func<BattleTurnState, CancellationToken, Action<BattlePlanResult>?, BattlePlanResult> progressiveSearch,
            int? endlessActionFloor = null)
            : this((root, token) => progressiveSearch(root, token, null), Verify)
        {
            this.progressiveSearch = progressiveSearch ?? throw new ArgumentNullException(nameof(progressiveSearch));
            retainPlans = true;
            this.endlessActionFloor = endlessActionFloor;
        }

        internal BattleAdviceSession(Func<BattleTurnState, string, CancellationToken, Action<VerifiedSearchOutput>?, VerifiedSearchOutput> verifiedSearch,
            int? endlessActionFloor = null,
            Func<BattleAdvice, IReadOnlyList<SelectionAdviceReuse.Observation>, BattleTurnState, string, CancellationToken, DaemonReuseResult>? daemonReuse = null,
            bool refineWholeBattleTurns = false)
            : this((root, token) => verifiedSearch(root, string.Empty, token, null).Plan, Verify)
        {
            this.verifiedSearch = verifiedSearch ?? throw new ArgumentNullException(nameof(verifiedSearch));
            this.daemonReuse = daemonReuse;
            this.refineWholeBattleTurns = refineWholeBattleTurns;
            retainPlans = true;
            this.endlessActionFloor = endlessActionFloor;
        }

        internal BattleAdviceSession(Func<BattleTurnState, CancellationToken, BattlePlanResult> search,
            Action<BattleTurnState, BattlePlanResult> verify)
        {
            this.search = search ?? throw new ArgumentNullException(nameof(search));
            this.verify = verify ?? throw new ArgumentNullException(nameof(verify));
        }

        public void Observe(BattleTurnState state, string fullStateKey, TimeSpan captureElapsed = default)
            => Observe(state, fullStateKey, captureElapsed, null);

        // Start from the UI thread, hashing only the detached immutable snapshot
        // on a worker. The prior root is captured here, never read by that worker.
        public Task<PreparedBattleObservation> PrepareObservationAsync(BattleTurnState state)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleAdviceSession));
            if (state == null) throw new ArgumentNullException(nameof(state));
            BattleTurnState? previous = observed;
            string? previousKey = currentKey;
            long version = observationVersion;
            long requestedAt = Stopwatch.GetTimestamp();
            object owner = preparationOwner;
            return Task.Run(() => new PreparedBattleObservation(state, previous, previousKey, owner, version, requestedAt));
        }

        public void Observe(PreparedBattleObservation observation, TimeSpan captureElapsed = default, BattleAdvice? undo = null)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            if (!ReferenceEquals(observation.Owner, preparationOwner))
                throw new InvalidOperationException("Prepared observation belongs to another advice session.");
            if (observationVersion != observation.Version || !ReferenceEquals(observed, observation.Previous))
                throw new InvalidOperationException("Prepared observation belongs to an obsolete root.");
            if (undo != null && undo.Root.Spawn.Turn == observation.Root.Spawn.Turn) pendingUndo = undo;
            Observe(observation.Root, observation.RootKey, captureElapsed, observation.SameBattle, observation.ResponseElapsed, keyPrepared: true);
        }

        private void Observe(BattleTurnState state, string fullStateKey, TimeSpan captureElapsed, bool? sameBattle,
            TimeSpan preparationElapsed = default, bool keyPrepared = false)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleAdviceSession));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (string.IsNullOrEmpty(fullStateKey)) throw new ArgumentException("A full-state key is required.", nameof(fullStateKey));
            if (fullStateKey != currentKey)
            {
                observationVersion++;
                bool browsing = sameBattle ?? (observed != null && (SelectionAdviceReuse.SameBattle(observed, state) ||
                    (PreviewContinuationReuse.HasPreviewOnlyDeltaCandidate(observed, state) &&
                     PreviewContinuationReuse.MatchesPreviewNormalized(observed, state, ignoreRoomSelection: true))));
                if (Current is { CurrentActionOnly: false }) reusable = Current;
                else RetainProgressive();
                if (!browsing) { generation++; cancellation?.Cancel(); }
                if (reusable != null) reuseObservations.Add(new SelectionAdviceReuse.Observation(state));
                currentKey = fullStateKey; observed = state;
                observedKeyPrepared = keyPrepared;
                Current = null; Progressive = null; Error = null;
                // A floor change must not cancel an in-flight search. Rebase
                // that verified result onto the latest settled root afterward.
                if (!browsing || worker == null || pending != null)
                { pending = state; pendingKey = fullStateKey; }
                pendingRequestedAt = Stopwatch.GetTimestamp(); pendingCaptureElapsed = captureElapsed;
                pendingPreparationElapsed = preparationElapsed;
                Status = BattleAdviceStatus.Planning;
            }
            Poll();
        }

        private void RetainProgressive()
        {
            if (Progressive is not { CurrentActionOnly: false } advice) return;
            reusable = advice;
            continuation = advice.Continuation;
            // The verified progressive root already accounts for the worker's
            // input prefix. Keep only callbacks that arrived after capture.
            reuseObservations.RemoveRange(0, workerObservationCount);
            workerObservationCount = 0;
        }

        public void Invalidate() => Invalidate(false);

        // Input/animation boundaries hide the old publication immediately, but
        // may retain an immutable proof until the next settled state is known.
        public void InvalidateForInput() => Invalidate(true);

        private void Invalidate(bool preserveContinuation)
        {
            if (disposed) return;
            observationVersion++;
            pendingUndo = null;
            if (!preserveContinuation) { continuation = null; reusable = null; WinningTurnStart = null; reuseObservations.Clear(); }
            else if (Current is { CurrentActionOnly: false }) reusable = Current;
            else RetainProgressive();
            if (reusable == null && continuation == null) reuseObservations.Clear();
            if (currentKey != null) generation++;
            currentKey = pendingKey = null; pending = null;
            observed = null; observedKeyPrepared = false;
            Current = null; Progressive = null; Volatile.Write(ref workerProgressive, null); Error = null; Status = BattleAdviceStatus.Idle;
            cancellation?.Cancel();
        }

        public void Poll()
        {
            if (disposed) return;
            if (worker != null && !worker.IsCompleted)
            {
                if (workerGeneration == generation && currentKey != null && workerRootKey == currentKey)
                {
                    BattleAdvice? live = Volatile.Read(ref workerProgressive);
                    if (live != null && live.RootKey == currentKey) { Progressive = live; RememberWin(live); }
                }
            }
            if (worker != null && worker.IsCompleted)
            {
                try
                {
                    BattleAdvice advice = worker.GetAwaiter().GetResult();
                    if (workerGeneration == generation && currentKey != null)
                    {
                        if (advice.RootKey == currentKey)
                        {
                            Current = advice;
                            RememberWin(advice);
                            Progressive = null;
                            reusable = advice.CurrentActionOnly ? null : advice;
                            continuation = advice.Continuation;
                            // Starting or cancelling verification must not consume
                            // the anchor/history. Commit only this accepted prefix;
                            // later view callbacks still belong to the new root.
                            reuseObservations.RemoveRange(0, workerObservationCount);
                            Status = BattleAdviceStatus.Ready;
                        }
                        else
                        {
                            Progressive = null;
                            reusable = advice.CurrentActionOnly ? null : advice;
                            continuation = advice.CurrentActionOnly ? null : advice.Continuation;
                            reuseObservations.RemoveRange(0, workerObservationCount);
                            pending = observed; pendingKey = currentKey;
                        }
                    }
                }
                catch (Exception error)
                {
                    if (workerGeneration == generation && currentKey != null)
                    {
                        if (workerRootKey == currentKey)
                        { continuation = null; Progressive = null; Error = error.Message; Status = BattleAdviceStatus.Unavailable; }
                        else
                        {
                            Progressive = null;
                            pending = observed;
                            pendingKey = currentKey;
                        }
                    }
                }
                finally
                { worker = null; workerRootKey = null; Volatile.Write(ref workerProgressive, null); cancellation!.Dispose(); cancellation = null; }
            }
            if (worker == null && pending != null)
            {
                BattleTurnState root = pending;
                string key = pendingKey!;
                bool keyPrepared = observedKeyPrepared && ReferenceEquals(root, observed) && key == currentKey;
                long requestedAt = pendingRequestedAt;
                TimeSpan captureElapsed = pendingCaptureElapsed;
                TimeSpan preparationElapsed = pendingPreparationElapsed;
                VerifiedAdviceContinuation? retained = continuation;
                var undo = pendingUndo;
                pendingUndo = null;
                BattleAdvice? candidate = reusable;
                var observations = candidate == null ? Array.Empty<SelectionAdviceReuse.Observation>() : reuseObservations.ToArray();
                workerObservationCount = observations.Length;
                pending = null; pendingKey = null;
                workerGeneration = generation;
                workerRootKey = key;
                Volatile.Write(ref workerProgressive, null);
                cancellation = new CancellationTokenSource();
                CancellationToken token = cancellation.Token;
                worker = Task.Run(() =>
                {
                    TimeSpan queued = BattleAdvice.Since(requestedAt);
                    token.ThrowIfCancellationRequested();
                    BattlePlanResult plan = null!;
                    bool currentActionOnly = false;
                    VerifiedAdviceContinuation? proof = null;
                    var verification = new Stopwatch();
                    verification.Start();
                    // The same-session prepared observation already hashed this immutable root.
                    if (!keyPrepared)
                    {
                        using var fullKeys = new BattleStateKeys();
                        if (fullKeys.Key(root) != key)
                            throw new InvalidOperationException(retained == null ? "Captured state differs from its full-state key." :
                                "Captured state differs from the retained continuation.");
                    }
                    VerifiedAdviceContinuation? matched = undo != null && retainPlans
                        ? UndoAdviceReplay.TryRestore(undo, root, key, token) : null;
                    bool reusedSelection = false;
                    bool keepSelectionCache = false;
                    bool exhaustedTurn = candidate != null && ConsumedFinalTurn(candidate, root);

                    // 1. O(1) exact full-root and cached-selection checks (zero hashing, zero IPC).
                    if (matched == null && retained != null)
                        matched = retained.TryMatchExactFullRoot(root, key, observations);
                    if (matched == null && candidate != null && !exhaustedTurn)
                    {
                        if (candidate.SelectionCache.TryGetValue(key, out SelectionAdviceReuse.Result? cachedSel))
                        {
                            plan = SelectionAdviceReuse.CloneReused(cachedSel.Plan);
                            proof = cachedSel.Proof;
                            reusedSelection = true;
                        }
                        else if (key == candidate.RootKey)
                        {
                            candidate.SelectionCache[candidate.RootKey] = new SelectionAdviceReuse.Result(candidate.Plan, candidate.Continuation);
                            plan = SelectionAdviceReuse.CloneReused(candidate.Plan);
                            proof = candidate.Continuation;
                            reusedSelection = true;
                        }
                    }

                    // 2. Offload full continuation/selection/preview verification and replay
                    // to the warm .NET 8 daemon when available and consistent with retained.
                    bool resolvedByDaemon = false;
                    string? reuseMissReason = candidate == null ? null : exhaustedTurn ? "exhausted-turn" : null;
                    if (matched == null && !reusedSelection && candidate != null && !exhaustedTurn &&
                        retainPlans && daemonReuse != null &&
                        (retained == null || ReferenceEquals(retained, candidate.Continuation)))
                    {
                        DaemonReuseResult daemonResult = daemonReuse(candidate, observations, root, key, token);
                        if (daemonResult.Status == DaemonReuseStatus.Matched)
                        {
                            resolvedByDaemon = true;
                            if (daemonResult.ReusedSelection)
                            {
                                plan = daemonResult.Plan!;
                                proof = daemonResult.Continuation;
                                reusedSelection = true;
                                if (candidate.SelectionCache.Count >= 8) candidate.SelectionCache.Clear();
                                candidate.SelectionCache[key] = new SelectionAdviceReuse.Result(plan, proof);
                            }
                            else
                            {
                                matched = daemonResult.Continuation;
                                keepSelectionCache = daemonResult.SamePosition;
                            }
                        }
                        else if (daemonResult.Status == DaemonReuseStatus.Miss)
                        {
                            resolvedByDaemon = true;
                            reuseMissReason = daemonResult.MissReason ?? "daemon-miss";
                        }
                    }

                    // 3. In-process fallback (no daemon, daemon cache-miss, or mismatched retained).
                    if (matched == null && !reusedSelection && !resolvedByDaemon)
                    {
                        matched = retained?.MatchObserved(root, observations);
                        if (matched != null && !matched.MatchesFullRoot(key))
                            matched = SelectionAdviceReuse.ReplayMatched(matched, root, token, verifiedRootKey: key);
                        bool sameBattle = matched == null && candidate != null && !exhaustedTurn &&
                            SelectionAdviceReuse.SameBattle(candidate.Root, root);
                        if (matched == null && candidate != null && !exhaustedTurn && !sameBattle)
                            matched = SelectionAdviceReuse.MatchAfterObservations(candidate, observations, root, token, verifiedRootKey: key);
                        reusedSelection = matched == null && candidate != null && !exhaustedTurn && sameBattle &&
                            SelectionAdviceReuse.TryRebase(candidate, root, retainPlans, token, out plan, out proof,
                                verifiedRootKey: key, assumedSameBattle: true);
                        if (matched == null && !reusedSelection && candidate != null && !exhaustedTurn && retainPlans)
                            matched = PreviewContinuationReuse.TryMatchAndReplay(candidate, observations, root, key, token, out reuseMissReason);
                    }
                    verification.Stop();
                    TimeSpan reuseCheckElapsed = verification.Elapsed;
                    if (reusedSelection)
                    {
                        verification.Start();
                        if (!retainPlans) verify(root, plan!);
                    }
                    else if (matched != null)
                    {
                        verification.Start();
                        plan = matched.Remaining(); proof = matched;
                    }
                    else
                    {
                        Interlocked.Increment(ref searchCount);
                        TimeSpan externalVerifyElapsed = TimeSpan.Zero;
                        if (verifiedSearch != null && retainPlans)
                        {
                            VerifiedSearchOutput output = verifiedSearch(root, key, token, verifiedWin =>
                            {
                                if (token.IsCancellationRequested || !verifiedWin.AlreadyVerified || verifiedWin.Continuation == null) return;
                                var verified = new BattleAdvice(root, key, verifiedWin.Plan, captureElapsed, queued,
                                    verifiedWin.VerificationElapsed, requestedAt, verifiedWin.Continuation,
                                    preparationElapsed: preparationElapsed, reuseCheckElapsed: reuseCheckElapsed,
                                    isProgressive: true);
                                if (!token.IsCancellationRequested)
                                    Volatile.Write(ref workerProgressive, verified);
                            });
                            plan = output.Plan;
                            token.ThrowIfCancellationRequested();
                            if (output.AlreadyVerified)
                            {
                                proof = output.Continuation;
                                externalVerifyElapsed = output.VerificationElapsed;
                            }
                            else
                            {
                                verification.Start();
                                if (endlessActionFloor is int floor && TryEndlessAction(root, plan, floor, token) is { } fallback)
                                {
                                    plan = fallback;
                                    currentActionOnly = true;
                                    VerifyAndRetain(root, plan, false, token, currentActionOnly: true);
                                }
                                else proof = VerifyAndRetain(root, plan, true, token, verifiedRootKey: key);
                            }
                        }
                        else
                        {
                            if (progressiveSearch != null && retainPlans)
                            {
                                // Verify winning incumbents asynchronously on a single
                                // coalesced background verifier so search workers never
                                // stall and every displayed progressive win is full-state/RNG verified.
                                var progressiveCts = CancellationTokenSource.CreateLinkedTokenSource(token);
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
                                                    VerifiedAdviceContinuation? pProof = VerifyAndRetain(root, next, true, pToken, verifiedRootKey: key);
                                                    pv.Stop();
                                                    if (pToken.IsCancellationRequested || pProof == null) continue;
                                                    var verified = new BattleAdvice(root, key, next, captureElapsed, queued, pv.Elapsed, requestedAt,
                                                        pProof, preparationElapsed: preparationElapsed, reuseCheckElapsed: reuseCheckElapsed,
                                                        isProgressive: true);
                                                    if (!pToken.IsCancellationRequested)
                                                        Volatile.Write(ref workerProgressive, verified);
                                                }
                                                catch { /* Never fail the main search over an obsolete progressive check. */ }
                                            }
                                        });
                                    }
                                }
                                try { plan = progressiveSearch(root, token, QueueProgressiveWin); }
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
                                        _ = activeVerifier.ContinueWith(_ => progressiveCts.Dispose(), TaskScheduler.Default);
                                    else progressiveCts.Dispose();
                                }
                            }
                            else plan = search(root, token);
                            token.ThrowIfCancellationRequested();
                            verification.Start();
                            if (endlessActionFloor is int floor && TryEndlessAction(root, plan, floor, token) is { } fallback)
                            {
                                plan = fallback;
                                currentActionOnly = true;
                                VerifyAndRetain(root, plan, false, token, currentActionOnly: true);
                            }
                            else if (retainPlans) proof = VerifyAndRetain(root, plan, true, token, verifiedRootKey: key);
                            else { verify(root, plan); proof = null; }
                        }
                        verification.Stop();
                        token.ThrowIfCancellationRequested();
                        return new BattleAdvice(root, key, plan, captureElapsed, queued, verification.Elapsed + externalVerifyElapsed, requestedAt,
                            proof, reusedWinningContinuation: false, reusedSelection: false,
                            reusedContinuation: false, preparationElapsed: preparationElapsed,
                            selectionCache: null, reuseCheckElapsed: reuseCheckElapsed,
                            currentActionOnly: currentActionOnly, reuseMissReason: reuseMissReason);
                    }
                    verification.Stop();
                    token.ThrowIfCancellationRequested();
                    var reused = new BattleAdvice(root, key, plan, captureElapsed, queued, verification.Elapsed, requestedAt,
                        proof, reusedWinningContinuation: matched?.IsWinning == true, reusedSelection: reusedSelection,
                        reusedContinuation: matched != null, preparationElapsed: preparationElapsed,
                        selectionCache: reusedSelection || keepSelectionCache || matched != null && retained != null && matched.SamePosition(retained)
                            ? candidate?.SelectionCache : null, reuseCheckElapsed: reuseCheckElapsed,
                        currentActionOnly: currentActionOnly);
                    // Refresh only across a turn boundary. A card play or a floor
                    // change should keep using the verified suffix without a new search.
                    if (refineWholeBattleTurns && matched != null && candidate != null &&
                        root.Spawn.Turn > candidate.Root.Spawn.Turn &&
                        (matched.IsWinning && Pyre(root) > Pyre(plan.State) ||
                         plan.SearchedToBattleEnd && plan.UsedShorterHorizon))
                        return RefineTurn(reused, token);
                    return reused;
                });
            }
        }

        private static int Pyre(BattleTurnState state) => state.Spawn.Train.Rooms
            .SelectMany(room => room.Units).FirstOrDefault(unit => unit.IsPyre)?.Health ?? 0;

        private BattleAdvice RefineTurn(BattleAdvice reused, CancellationToken token)
        {
            var best = reused;
            var gate = new object();
            Volatile.Write(ref workerProgressive, reused.AsProgressive());
            Interlocked.Increment(ref searchCount);
            void Consider(VerifiedSearchOutput output)
            {
                if (token.IsCancellationRequested) return;
                lock (gate)
                {
                    // Health at an earlier horizon is not comparable to terminal
                    // health. A verified win outranks every incomplete forecast.
                    var next = output.Plan;
                    if (next.Outcome == RoomOutcome.BattleWon)
                    {
                        if (best.Plan.Outcome == RoomOutcome.BattleWon &&
                            Pyre(next.State) <= Pyre(best.Plan.State)) return;
                    }
                    else if (!best.Plan.UsedShorterHorizon || next.Outcome != RoomOutcome.Exchanged ||
                        !next.SearchedToBattleEnd || !next.UsedShorterHorizon ||
                        next.TurnsCompleted <= best.Plan.TurnsCompleted) return;
                    var proof = output.AlreadyVerified ? output.Continuation :
                        VerifyAndRetain(reused.Root, output.Plan, true, token, verifiedRootKey: reused.RootKey);
                    if (proof == null || token.IsCancellationRequested) return;
                    best = new BattleAdvice(reused.Root, reused.RootKey, output.Plan, reused.CaptureElapsed,
                        reused.QueueElapsed, reused.ReuseCheckElapsed + output.VerificationElapsed, reused.RequestedAt, proof,
                        preparationElapsed: reused.PreparationElapsed, reuseCheckElapsed: reused.ReuseCheckElapsed);
                    Volatile.Write(ref workerProgressive, best.AsProgressive());
                }
            }
            try { Consider(verifiedSearch!(reused.Root, reused.RootKey, token, Consider)); }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                // Optional refinement must never discard the already verified continuation.
                Trace.TraceWarning("Whole-battle turn refinement failed: " + error.Message);
            }
            token.ThrowIfCancellationRequested();
            return best;
        }

        internal static void Verify(BattleTurnState root, BattlePlanResult plan) => VerifyAndRetain(root, plan, false);

        internal static bool ConsumedFinalTurn(BattleAdvice candidate, BattleTurnState root) =>
            candidate.Plan.Steps.Count == 1 && candidate.Plan.Steps[0].IsEndTurn &&
            root.Spawn.Turn > candidate.Root.Spawn.Turn;

        private static BattlePlanResult? TryEndlessAction(BattleTurnState root, BattlePlanResult blocked, int floor, CancellationToken token)
        {
            if (blocked.Cancelled || blocked.CompletedHorizon || blocked.UsedShorterHorizon ||
                !blocked.UnsupportedAttempts.Any(attempt => attempt.Action == null &&
                    attempt.Reason == RelicSpawnStatusModel.UnsupportedEndlessEnemyBirth) ||
                root.Spawn.Train.Context?.Relics?.Count(RelicModel.IsOriginalEndlessEnemyBirth) != 1) return null;

            SupportedActionCandidate? candidate = BattleTacticalPolicy.Choose(root, out _, floor,
                new BattleSearchWorkspace(), () => token.IsCancellationRequested);
            if (candidate == null || !DirectCurrentAction(candidate.Action) || candidate.Result.Outcome != RoomOutcome.Exchanged)
                return null;
            token.ThrowIfCancellationRequested();
            BattleTurnResult nextTurn = BattleTurnModel.EndTurn(candidate.Result.State!);
            if (nextTurn.Supported || nextTurn.UnsupportedReason != RelicSpawnStatusModel.UnsupportedEndlessEnemyBirth)
                return null;
            return new BattlePlanResult(candidate.Result.State!, RoomOutcome.Exchanged,
                [new BattleSearchStep(candidate.Action, false)], BattlePlanner.Evaluate(candidate.Result.State!, RoomOutcome.Exchanged),
                0, blocked.ExpandedNodes, blocked.DuplicateStates, blocked.BeamPruned, blocked.Elapsed,
                blocked.TimedOut, false, blocked.ReachedNodeLimit, blocked.ReachedActionLimit, false,
                blocked.UnsupportedAttempts, null, maxSteps: 1, workerThreadIds: blocked.WorkerThreadIds,
                searchMetrics: blocked.SearchMetrics, beamExpandedNodes: blocked.BeamExpandedNodes, defeatedWitnesses: blocked.DefeatedWitnesses);
        }

        private static bool DirectCurrentAction(PlayCardAction? action) => action is
            { CardInstanceId: > 0, Operation: null, RecursionSelections.Count: 0, MixSelections.Count: 0, SummonSelections.Count: 0 };

        internal static VerifiedAdviceContinuation? VerifyAndRetain(BattleTurnState root, BattlePlanResult plan,
            bool retain, CancellationToken token = default, string? verifiedRootKey = null, bool currentActionOnly = false,
            string? targetCoreLib = null, Action<string>? onFinalStateKey = null)
        {
            if (currentActionOnly && (plan.Steps.Count != 1 || plan.Steps[0].IsEndTurn ||
                !DirectCurrentAction(plan.Steps[0].Action) || plan.Outcome != RoomOutcome.Exchanged))
                throw new InvalidOperationException("Current-action advice requires one supported direct action.");
            if (plan.Cancelled || (!currentActionOnly && !plan.CompletedHorizon && !plan.UsedShorterHorizon) || plan.Steps.Count == 0)
                throw new InvalidOperationException("No complete verified continuation within the planning budget. turns=" +
                    plan.TurnsCompleted + " nodes=" + plan.ExpandedNodes + " elapsedMs=" + plan.Elapsed.TotalMilliseconds +
                    " reasons=" + string.Join("; ", plan.UnsupportedAttempts.Select(attempt => attempt.Reason)));
            if (!double.IsFinite(plan.Score) ||
                (plan.PolicyBaselineScore is double baseline && !double.IsFinite(baseline)))
                throw new InvalidOperationException("Advice scores must be finite.");
            if (plan.TurnsCompleted != plan.Steps.Count(step => step.IsEndTurn))
                throw new InvalidOperationException("Advice turn count differs from its EndTurn steps.");
            bool terminal = plan.Outcome is RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate;
            if (plan.CompletedHorizon && !plan.SearchedToBattleEnd)
            {
                if (plan.RequestedTurns > 0 && (plan.TurnsCompleted > plan.RequestedTurns ||
                    plan.TurnsCompleted == plan.RequestedTurns && !plan.Steps[plan.Steps.Count - 1].IsEndTurn))
                    throw new InvalidOperationException("Ordinary advice exceeds the requested turns.");
                if (!terminal && plan.TurnsCompleted != plan.RequestedTurns)
                    throw new InvalidOperationException("Completed ordinary advice must reach the requested turns.");
            }
            if (plan.UsedShorterHorizon && (plan.CompletedHorizon || plan.TurnsCompleted < 1 ||
                plan.TurnsCompleted >= plan.RequestedTurns || (!plan.TimedOut && !plan.ReachedNodeLimit && !plan.ReachedStepLimit) ||
                plan.PolicyBaselineScore.HasValue || !plan.Steps[plan.Steps.Count - 1].IsEndTurn || terminal))
                throw new InvalidOperationException("Invalid shorter planning window.");
            if (plan.Steps.Count > plan.MaxSteps || plan.SearchedToBattleEnd && plan.CompletedHorizon && !terminal)
                throw new InvalidOperationException("Whole-battle advice must reach a terminal outcome within its step limit.");
            BattleTurnState replayed = root;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            bool retainProof = retain && VerifiedAdviceContinuation.CanRetain(plan);
            using var hasher = retainProof ? new PipelinedKeyHasher(plan.Steps.Count, targetCoreLib, token) : null;
            using var keys = retainProof ? null : new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
            var unitKeys = retainProof ? new (string? Actor, string? Target)[plan.Steps.Count] : null;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                BattleSearchStep step = plan.Steps[i];
                token.ThrowIfCancellationRequested();
                if (step.IsEndTurn != (step.Action == null))
                    throw new InvalidOperationException("An advice step must contain exactly one input.");
                if (hasher != null)
                {
                    hasher.Enqueue(i, replayed, i == 0 ? verifiedRootKey : null);
                    unitKeys![i] = VerifiedAdviceContinuation.CaptureUnitKeys(replayed, step);
                }
                if (step.IsEndTurn)
                {
                    BattleTurnResult next = BattleTurnModel.EndTurn(replayed, step.RelentlessDecisions);
                    if (!next.Supported) throw new InvalidOperationException(next.UnsupportedReason);
                    replayed = next.State!; outcome = next.Outcome;
                }
                else
                {
                    BattleActionResult next = BattleActionModel.PlayCard(replayed, step.Action!);
                    if (!next.Supported) throw new InvalidOperationException(next.Reason);
                    replayed = next.State!; outcome = next.Outcome;
                }
            }
            if (plan.Outcome != outcome)
                throw new InvalidOperationException("Advice does not reproduce the full planned state.");
            if (plan.Score != BattlePlanner.Evaluate(replayed, outcome))
                throw new InvalidOperationException("Advice score differs from the replayed state.");
            if (plan.PolicyBaselineScore.HasValue && plan.Score > plan.PolicyBaselineScore.Value)
                throw new InvalidOperationException("Advice lost its completed policy baseline.");
            string plannedKey, replayedKey;
            if (hasher != null)
            {
                hasher.Complete();
                replayedKey = hasher.HashFull(replayed);
                plannedKey = hasher.HashFull(plan.State);
            }
            else
            {
                replayedKey = keys!.Key(replayed);
                plannedKey = keys.Key(plan.State);
            }
            if (plannedKey != replayedKey)
                throw new InvalidOperationException("Advice does not reproduce the full planned state.");
            onFinalStateKey?.Invoke(plannedKey);
            return hasher == null ? null : new VerifiedAdviceContinuation(plan, hasher.Roots, hasher.FullRoots, unitKeys!);
        }

        public void Dispose()
        {
            if (disposed) return;
            Invalidate(); disposed = true; Status = BattleAdviceStatus.Disposed;
            // Observe exceptions and release the token source after atomic work
            // finishes, without waiting on Unity's thread or publishing a result.
            Task<BattleAdvice>? running = worker;
            CancellationTokenSource? source = cancellation;
            if (running != null) _ = running.ContinueWith(task =>
            { _ = task.Exception; source!.Dispose(); }, TaskScheduler.Default);
            worker = null; cancellation = null;
        }
    }
}
