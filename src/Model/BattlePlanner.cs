using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    public sealed class BattlePlannerOptions
    {
        public int MaxNodes { get; }
        public int MaxTurns { get; }
        public int BeamWidth { get; }
        public int MaxActionsPerTurn { get; }
        public int PreferredDeploymentRoom { get; }
        public bool UseTacticalSeed { get; }
        public bool AllowShorterHorizon { get; }
        public bool SearchToBattleEnd { get; }
        public int MaxSteps { get; }
        public TimeSpan TimeLimit { get; }
        public bool StopAtBestPyreHealth { get; }

        public BattlePlannerOptions(int maxNodes = 2048, int maxTurns = 3, int beamWidth = 16,
            int maxActionsPerTurn = 12, TimeSpan? timeLimit = null, int preferredDeploymentRoom = 2, bool useTacticalSeed = false,
            bool allowShorterHorizon = false, bool searchToBattleEnd = false, int maxSteps = 256, bool stopAtBestPyreHealth = false)
        {
            if (maxNodes < 1 || maxTurns < 1 || beamWidth < 1 || maxActionsPerTurn < 1 || preferredDeploymentRoom < 0 || maxSteps < 1 || maxSteps == int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(maxNodes));
            TimeLimit = timeLimit ?? TimeSpan.FromSeconds(2);
            if (TimeLimit <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeLimit));
            MaxNodes = maxNodes; MaxTurns = maxTurns; BeamWidth = beamWidth; MaxActionsPerTurn = maxActionsPerTurn;
            PreferredDeploymentRoom = preferredDeploymentRoom;
            UseTacticalSeed = useTacticalSeed;
            AllowShorterHorizon = allowShorterHorizon;
            SearchToBattleEnd = searchToBattleEnd; MaxSteps = maxSteps;
            StopAtBestPyreHealth = stopAtBestPyreHealth;
        }
    }

    // A bounded recommendation, never a proof of global optimality. The key must
    // include the complete branch-owned state, including histories and every RNG.
    public sealed class BattlePlanResult
    {
        public BattleTurnState State { get; }
        public RoomOutcome Outcome { get; }
        public IReadOnlyList<BattleSearchStep> Steps { get; }
        public double Score { get; }
        public int TurnsCompleted { get; }
        public int ExpandedNodes { get; }
        public int DuplicateStates { get; }
        public int BeamPruned { get; }
        // Frontier states expanded by the beam loop. Rollouts and extra
        // Relentless choice nodes contribute only to ExpandedNodes.
        public int BeamExpandedNodes { get; }
        public TimeSpan Elapsed { get; }
        public bool TimedOut { get; }
        public bool Cancelled { get; }
        public bool ReachedNodeLimit { get; }
        public bool ReachedActionLimit { get; }
        public bool CompletedHorizon { get; }
        public int RequestedTurns { get; }
        public bool UsedShorterHorizon { get; }
        public bool SearchedToBattleEnd { get; }
        public bool ReachedStepLimit { get; }
        public int MaxSteps { get; }
        public IReadOnlyList<int> WorkerThreadIds { get; }
        public int SearchWorkers => WorkerThreadIds.Count;
        public double? PolicyBaselineScore { get; }
        public IReadOnlyList<UnsupportedActionAttempt> UnsupportedAttempts { get; }
        public BattleSearchMetrics SearchMetrics { get; }
        public bool StoppedEarly { get; }
        public int? PyreHealthUpperBound { get; }
        // Explored terminal paths that ended in defeat during this search.
        public int DefeatedWitnesses { get; }

        internal BattlePlanResult(BattleTurnState state, RoomOutcome outcome, IReadOnlyList<BattleSearchStep> steps,
            double score, int turns, int nodes, int duplicates, int beamPruned, TimeSpan elapsed,
            bool timedOut, bool cancelled, bool nodeLimit, bool actionLimit, bool completed,
            IReadOnlyList<UnsupportedActionAttempt> unsupported, double? policyBaselineScore,
            int requestedTurns = 0, bool usedShorterHorizon = false, bool searchedToBattleEnd = false,
            bool stepLimit = false, int maxSteps = 256, IReadOnlyList<int>? workerThreadIds = null,
            BattleSearchMetrics? searchMetrics = null, bool stoppedEarly = false, int? pyreHealthUpperBound = null,
            int beamExpandedNodes = 0, int defeatedWitnesses = 0)
        {
            State = state; Outcome = outcome; Steps = Array.AsReadOnly(steps.ToArray()); Score = score;
            TurnsCompleted = turns; ExpandedNodes = nodes; DuplicateStates = duplicates; BeamPruned = beamPruned;
            BeamExpandedNodes = beamExpandedNodes;
            Elapsed = elapsed; TimedOut = timedOut; Cancelled = cancelled; ReachedNodeLimit = nodeLimit;
            ReachedActionLimit = actionLimit; CompletedHorizon = completed;
            UnsupportedAttempts = Array.AsReadOnly(unsupported.ToArray());
            PolicyBaselineScore = policyBaselineScore;
            RequestedTurns = requestedTurns; UsedShorterHorizon = usedShorterHorizon;
            SearchedToBattleEnd = searchedToBattleEnd; ReachedStepLimit = stepLimit; MaxSteps = maxSteps;
            WorkerThreadIds = Array.AsReadOnly((workerThreadIds ?? new[] { Thread.CurrentThread.ManagedThreadId }).ToArray());
            SearchMetrics = searchMetrics ?? new BattleSearchMetrics();
            StoppedEarly = stoppedEarly; PyreHealthUpperBound = pyreHealthUpperBound; DefeatedWitnesses = defeatedWitnesses;
        }
    }

    public static class BattlePlanner
    {
        // Win first, then surviving Pyre health. The small positional term orders
        // nonterminal branches; it does not promise future combat outcomes.
        public static double Evaluate(BattleTurnState state, RoomOutcome outcome)
        {
            CombatUnit[] units = state.Spawn.Train.Rooms.SelectMany(room => room.Units).ToArray();
            int hp = units.Where(unit => unit.IsPyre).Select(unit => unit.Health).DefaultIfEmpty(0).First();
            if (outcome == RoomOutcome.BattleWon) return -1e12 - hp;
            if (outcome == RoomOutcome.PlayerDefeated) return 1e12;
            if (outcome == RoomOutcome.Stalemate) return 5e11;
            double enemy = units.Where(unit => unit.Team == CombatTeam.Enemy && unit.Health > 0).Sum(unit => (double)unit.Health);
            double allies = units.Where(unit => unit.Team == CombatTeam.Player && !unit.IsPyre && unit.Health > 0)
                .Sum(unit => Math.Max(0d, unit.Attack) + Math.Max(0d, unit.Health) * .1);
            // Bound the ordering term so a single Pyre HP always dominates it.
            return -hp * 1000d + Math.Max(-499d, Math.Min(499d, enemy - allies));
        }

        // Keep capped public scores comparable across workers as well as within
        // one search. This is a tie-breaker, never a substitute for win/Pyre HP.
        internal static double PositionCost(BattleTurnState state, RoomOutcome outcome = RoomOutcome.Exchanged)
        {
            double material = state.Spawn.Train.Rooms.SelectMany(room => room.Units).Where(unit => unit.Health > 0)
                .Sum(unit => unit.IsPyre ? 0d : unit.Team == CombatTeam.Enemy ?
                    unit.Health + (double)(unit.Status("armor")?.Stacks ?? 0) :
                    -(Math.Max(0d, unit.Attack) * (1d + Math.Max(0, unit.Status("multistrike")?.Stacks ?? 0)) +
                        unit.Health * .1 + Math.Max(0, unit.Status("armor")?.Stacks ?? 0) * .1));
            if (outcome != RoomOutcome.PlayerDefeated) return material;
            // Equal-loss rollouts must not treat an unspawned boss as defeated.
            // This only orders the public loss-score plateau; wins and Pyre HP
            // keep their existing primary scores, as do nonterminal branches.
            double bosses = state.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .Where(unit => unit.Team == CombatTeam.Enemy && unit.IsBoss == true && unit.Health > 0)
                .Sum(unit => unit.Health / (double)Math.Max(1, unit.MaxHealth));
            bosses += state.Spawn.Waves.Skip(state.Spawn.Phase).Sum(wave => wave.Candidates
                .Select(group => group.Units.Count(unit => unit.Unit.IsBoss == true)).DefaultIfEmpty(0).Max());
            if (state.Spawn.QueuedOuterBoss != null || state.Spawn.QueuedTrueFinalBoss != null) bosses++;
            // A full-health boss must also contribute its material while still
            // pending. Otherwise equal boss fractions reward dying just before
            // its spawn: the very same uninjured boss is cheaper off the train.
            double PendingMaterial(EnemyDefinition definition) =>
                Math.Max(0d, definition.Unit.Health + (double)(definition.BirthStats?.Health ?? 0)) +
                Math.Max(0, definition.Unit.Status("armor")?.Stacks ?? 0);
            double pending = state.Spawn.Waves.Skip(state.Spawn.Phase).Sum(wave => wave.Candidates
                .Select(group => group.Units.Where(unit => unit.Unit.IsBoss == true).Sum(PendingMaterial)).DefaultIfEmpty(0).Max());
            if (state.Spawn.QueuedOuterBoss != null) pending += PendingMaterial(state.Spawn.QueuedOuterBoss.Actor);
            if (state.Spawn.QueuedTrueFinalBoss is { } final)
                pending += final.QueuedBosses.Sum(index => PendingMaterial(final.Definitions[index]));
            return bosses * 1000000d + material + pending;
        }

        public static BattlePlanResult Plan(BattleTurnState source, Func<BattleTurnState, string> stateKey,
            BattlePlannerOptions? options = null, Func<BattleTurnState, RoomOutcome, double>? evaluate = null,
            CancellationToken cancellationToken = default)
            => PlanCore(source, stateKey, options, evaluate, cancellationToken, true);

        internal static BattlePlanResult PlanCore(BattleTurnState source, Func<BattleTurnState, string> stateKey,
            BattlePlannerOptions? options, Func<BattleTurnState, RoomOutcome, double>? evaluate,
            CancellationToken cancellationToken, bool optimizeTransitions, BattleEarlyStop? earlyStop = null,
            bool cacheTrainValidation = true, Func<bool>? timeLimitReached = null, bool tryBossTargetAlternate = false,
            IReadOnlyList<int>? secondaryDeploymentRooms = null, bool includeSharedBaselines = true,
            IReadOnlyList<int>? nonChampionDeploymentRooms = null, bool primaryPrioritizeChampion = true,
            int beamPartitionIndex = 0, int beamPartitionStride = 1, bool skipPrimarySeed = false,
            Action<BattlePlanResult>? onWinningIncumbent = null,
            bool allowSuffixRepair = true, Func<string, bool>? claimSuffixRepair = null,
            Func<int>? sharedBestWinPyre = null, Action<int>? reportWinPyre = null, int? explorationRoom = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (stateKey == null) throw new ArgumentNullException(nameof(stateKey));
            options ??= new BattlePlannerOptions();
            var watch = Stopwatch.StartNew();
            timeLimitReached ??= () => watch.Elapsed >= options.TimeLimit;
            bool customEvaluate = evaluate != null;
            if (options.StopAtBestPyreHealth && !customEvaluate) earlyStop ??= BattleEarlyStop.Create(source, cancellationToken);
            else earlyStop = null;
            evaluate ??= Evaluate;
            var workspace = new BattleSearchWorkspace(optimizeTransitions, cacheTrainValidation);
            int maxTurns = options.SearchToBattleEnd ? options.MaxSteps + 1 : options.MaxTurns;
            int nodes = 0, duplicates = 0, pruned = 0, beamNodes = 0, defeatedWitnesses = 0;
            bool timedOut = false, cancelled = false, nodeLimit = false, actionLimit = false, stepLimit = false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var seedStates = new HashSet<string>(StringComparer.Ordinal);
            var seedTurn0States = new List<BattleTurnState>();
            var repairAnchors = new List<(Node Anchor, int Priority, int Pyre)>();
            var repairSeen = new HashSet<string>(StringComparer.Ordinal);
            var repairMetrics = new List<BattleSearchMetrics>();
            int repairAttempts = 0;
            int repairNodesUsedTotal = 0;
            TimeSpan repairTimeUsedTotal = TimeSpan.Zero;
            const int maxRepairAttemptsPerWorker = 2;
            int maxWorkerRepairNodes = Math.Min(256, Math.Max(48, options.MaxNodes / 3));
            TimeSpan maxWorkerRepairTime = TimeSpan.FromMilliseconds(
                Math.Min(2200, Math.Max(300, options.TimeLimit.TotalMilliseconds * 0.30)));
            bool canSuffixRepair = allowSuffixRepair && options.SearchToBattleEnd && !customEvaluate &&
                !source.Spawn.Looping && options.MaxSteps > 1 && options.MaxNodes >= 64;
            int sourcePyre = PyreHealth(source);
            var unsupported = new List<UnsupportedActionAttempt>();
            var unsupportedKeys = new HashSet<string>(StringComparer.Ordinal);
            var root = new Node(source, RoomOutcome.Exchanged, Array.Empty<BattleSearchStep>(), 0, 0, Score(source, RoomOutcome.Exchanged));
            Node fallback = root;
            Node? completedPrefix = null;
            Node? best = null;
            double? policyBaselineScore = null;

            static int PyreHealth(BattleTurnState state) => state.Spawn.Train.Rooms.SelectMany(room => room.Units)
                .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault();
            static bool IsTerminalEndgame(BattleTurnState state) => !state.Spawn.Looping &&
                state.Spawn.Phase >= state.Spawn.Waves.Count && state.Spawn.QueuedOuterBoss == null &&
                state.Spawn.QueuedTrueFinalBoss == null;
            static bool IsNearEndgame(BattleTurnState state) => !state.Spawn.Looping &&
                state.Spawn.Phase + 1 >= state.Spawn.Waves.Count && state.Spawn.QueuedTrueFinalBoss == null;
            int BestWinPyre()
            {
                int local = best?.Outcome == RoomOutcome.BattleWon ? PyreHealth(best.State) : 0;
                return sharedBestWinPyre != null ? Math.Max(local, sharedBestWinPyre()) : local;
            }

            bool Stop()
            {
                cancelled |= cancellationToken.IsCancellationRequested;
                timedOut |= timeLimitReached();
                nodeLimit |= nodes >= options.MaxNodes;
                return cancelled || timedOut || nodeLimit || earlyStop?.Reached == true;
            }
            bool StopTransitions() => cancellationToken.IsCancellationRequested || timeLimitReached() || earlyStop?.Reached == true;
            bool StopFirstTurnFallback() => cancellationToken.IsCancellationRequested || earlyStop?.Reached == true;
            double Score(BattleTurnState state, RoomOutcome outcome)
            {
                double value = evaluate(state, outcome);
                if (double.IsNaN(value) || double.IsInfinity(value)) throw new InvalidOperationException("Planner scores must be finite.");
                return value;
            }
            void Unsupported(UnsupportedActionAttempt attempt)
            {
                // Keep every reason visible; repeated identical diagnostics need
                // not grow with every branch in a bounded planning run.
                string key = attempt.Reason ?? "";
                if (unsupportedKeys.Add(key)) unsupported.Add(attempt);
            }
            bool Terminal(Node node) => node.Outcome is RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate;
            bool CanExpand(Node node)
            {
                if (node.Steps.Count < options.MaxSteps) return true;
                stepLimit = true; return false;
            }
            void Consider(Node node)
            {
                if (node.Turns > fallback.Turns || node.Turns == fallback.Turns && Better(node, fallback)) fallback = node;
                bool improvedBest = (Terminal(node) || node.Turns >= maxTurns) && (best == null || Better(node, best));
                if (improvedBest) best = node;
                if (improvedBest && node.Outcome == RoomOutcome.BattleWon) reportWinPyre?.Invoke(PyreHealth(node.State));
                if (node.Outcome == RoomOutcome.PlayerDefeated) defeatedWitnesses++;
                earlyStop?.Consider(node.State, node.Outcome);
                if (improvedBest && node.Outcome == RoomOutcome.BattleWon && onWinningIncumbent != null &&
                    !cancellationToken.IsCancellationRequested && earlyStop?.Reached != true)
                {
                    BattleSearchMetrics incumbentMetrics = repairMetrics.Count == 0
                        ? workspace.Metrics
                        : BattleSearchMetrics.Sum(repairMetrics.Prepend(workspace.Metrics));
                    onWinningIncumbent(new BattlePlanResult(node.State, node.Outcome, node.Steps, node.Score, node.Turns,
                        nodes, duplicates, pruned, watch.Elapsed, timedOut: false, cancelled: false, nodeLimit: false,
                        actionLimit: actionLimit, completed: true, unsupported, policyBaselineScore: null,
                        requestedTurns: maxTurns, usedShorterHorizon: false, searchedToBattleEnd: options.SearchToBattleEnd,
                        stepLimit: stepLimit, maxSteps: options.MaxSteps, searchMetrics: incumbentMetrics,
                        stoppedEarly: false, pyreHealthUpperBound: earlyStop?.PyreHealthUpperBound,
                        beamExpandedNodes: beamNodes, defeatedWitnesses: defeatedWitnesses));
                }
                // A usable shorter window ends after a complete EndTurn. Do
                // not publish an arbitrary truncated action sequence.
                if (!Terminal(node) && node.Turns > 0 && node.Actions == 0 && node.Steps[node.Steps.Count - 1].IsEndTurn &&
                    (completedPrefix == null || node.Turns > completedPrefix.Turns ||
                        node.Turns == completedPrefix.Turns && Better(node, completedPrefix))) completedPrefix = node;
            }
            bool Better(Node left, Node right) => left.Score < right.Score ||
                left.Score == right.Score && left.PositionCost < right.PositionCost;
            Node Child(Node parent, BattleTurnState state, RoomOutcome outcome, BattleSearchStep step, bool rememberPrefix = false)
            {
                var steps = parent.Steps.Concat(new[] { step }).ToArray();
                return new Node(state, outcome, steps, parent.Turns + (step.IsEndTurn ? 1 : 0),
                    step.IsEndTurn ? 0 : parent.Actions + 1, Score(state, outcome), rememberPrefix && options.SearchToBattleEnd ? parent : null);
            }
            IReadOnlyList<BattleEndTurnCandidate> EndTurns(BattleTurnState state, bool finishFirstTurn = false)
            {
                BattleEndTurnFrontier ends = BattleEndTurnModel.Enumerate(state, Math.Max(0, options.MaxNodes - nodes),
                    StopTransitions, choices => workspace.EndTurn(state, choices),
                    finishFirstTurn ? StopFirstTurnFallback : null);
                nodes += ends.ChoiceNodes; nodeLimit |= ends.ReachedNodeLimit;
                foreach (UnsupportedActionAttempt attempt in ends.UnsupportedAttempts) Unsupported(attempt);
                return ends.Candidates;
            }
            BattleEndTurnCandidate? BestEndTurn(BattleTurnState state, bool finishFirstTurn = false) => EndTurns(state, finishFirstTurn)
                .OrderBy(end => Score(end.Result.State!, end.Result.Outcome))
                .ThenBy(end => PositionCost(end.Result.State!, end.Result.Outcome)).FirstOrDefault();

            // An individually supported play can leave an unsupported combat.
            // Retry shorter prefixes of this turn only, charging each EndTurn
            // to the same search budget. Never rewind a resolved defeat.
            BattleEndTurnCandidate? FinishSeedTurn(ref Node node)
            {
                var ended = BestEndTurn(node.State);
                while (ended == null && node.Prefix is { } previous && !Stop())
                {
                    nodes++;
                    node = previous;
                    ended = BestEndTurn(node.State);
                }
                return ended;
            }

            // Every rollout shares the node/time budget. With the optional
            // tactical seed, spend it on deployment first: completing an empty
            // tower's defeat can otherwise displace a useful partial deployment
            // when the game runtime reaches its time limit.
            Node Rollout(Node baseline, int? stopAfterTurns = null, bool finishFirstTurn = false)
            {
                while (baseline.Turns < (stopAfterTurns ?? maxTurns) && !Terminal(baseline) && CanExpand(baseline) &&
                    (!Stop() || finishFirstTurn && baseline.Turns == 0 && !cancelled && !nodeLimit && earlyStop?.Reached != true))
                {
                    nodes++;
                    BattleEndTurnCandidate? ended = BestEndTurn(baseline.State, finishFirstTurn && baseline.Turns == 0);
                    if (ended == null) break;
                    baseline = Child(baseline, ended.Result.State!, ended.Result.Outcome, ended.Step);
                    Consider(baseline);
                }
                return baseline;
            }
            void RecordRolloutAnchors(IReadOnlyList<Node> turnTrail, Node finalNode)
            {
                if (!canSuffixRepair || turnTrail.Count == 0 || earlyStop?.Reached == true || cancellationToken.IsCancellationRequested)
                    return;
                void AddAnchor(Node anchor, int priority)
                {
                    if (Terminal(anchor) || anchor.Actions != 0 || anchor.Turns <= 0 || anchor.Steps.Count >= options.MaxSteps) return;
                    if (!IsNearEndgame(anchor.State)) return;
                    int hp = PyreHealth(anchor.State);
                    if (hp <= 0) return;
                    repairAnchors.Add((anchor, priority, hp));
                }
                if (finalNode.Outcome is RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate ||
                    (!Terminal(finalNode) && IsTerminalEndgame(turnTrail[turnTrail.Count - 1].State)))
                {
                    AddAnchor(turnTrail[turnTrail.Count - 1], 0);
                    if (turnTrail.Count >= 2) AddAnchor(turnTrail[turnTrail.Count - 2], 1);
                }
                else if (finalNode.Outcome == RoomOutcome.BattleWon)
                {
                    int finalPyre = PyreHealth(finalNode.State);
                    if (finalPyre >= sourcePyre) return;
                    for (int offset = 1; offset <= 2 && offset <= turnTrail.Count; offset++)
                    {
                        Node boundary = turnTrail[turnTrail.Count - offset];
                        if (PyreHealth(boundary.State) > finalPyre)
                        {
                            AddAnchor(boundary, 1 + offset);
                            break;
                        }
                    }
                }
            }
            void TryRepairPendingAnchors()
            {
                if (!canSuffixRepair || repairAnchors.Count == 0 || repairAttempts >= maxRepairAttemptsPerWorker || Stop())
                {
                    repairAnchors.Clear();
                    return;
                }
                var candidates = repairAnchors
                    .OrderBy(item => item.Priority)
                    .ThenByDescending(item => item.Pyre)
                    .ThenByDescending(item => item.Anchor.Turns)
                    .ToArray();
                repairAnchors.Clear();

                foreach (var (anchor, _, _) in candidates)
                {
                    if (Stop() || repairAttempts >= maxRepairAttemptsPerWorker) break;
                    int remainingSteps = options.MaxSteps - anchor.Steps.Count;
                    if (remainingSteps <= 0) continue;
                    int remainingNodes = options.MaxNodes - nodes;
                    int workerNodesLeft = maxWorkerRepairNodes - repairNodesUsedTotal;
                    if (remainingNodes < 24 || workerNodesLeft < 24) break;
                    TimeSpan remainingTime = options.TimeLimit - watch.Elapsed;
                    TimeSpan workerTimeLeft = maxWorkerRepairTime - repairTimeUsedTotal;
                    if (remainingTime < TimeSpan.FromMilliseconds(150) || workerTimeLeft < TimeSpan.FromMilliseconds(120)) break;

                    BattleEarlyStop? boundCheck = BattleEarlyStop.Create(anchor.State, cancellationToken);
                    int currentWinPyre = BestWinPyre();
                    if (boundCheck != null && boundCheck.PyreHealthUpperBound <= currentWinPyre) continue;

                    string anchorKey = stateKey(anchor.State);
                    if (!repairSeen.Add(anchorKey)) continue;
                    if (claimSuffixRepair != null && !claimSuffixRepair(anchorKey)) continue;

                    repairAttempts++;
                    bool needWin = currentWinPyre <= 0;
                    int maxSliceNodes = needWin ? workerNodesLeft : Math.Min(workerNodesLeft, 128);
                    int repairNodes = Math.Min(maxSliceNodes, Math.Max(24, remainingNodes - 12));
                    TimeSpan maxSliceTime = needWin ? workerTimeLeft : TimeSpan.FromTicks(Math.Min(workerTimeLeft.Ticks, TimeSpan.FromMilliseconds(1200).Ticks));
                    TimeSpan repairTime = TimeSpan.FromTicks(Math.Min(maxSliceTime.Ticks, remainingTime.Ticks / 2));
                    if (repairTime < TimeSpan.FromMilliseconds(120)) break;

                    BattleEarlyStop? anchorEarlyStop = options.StopAtBestPyreHealth ? boundCheck : null;
                    bool trueEndgame = IsTerminalEndgame(anchor.State);
                    var repairWatch = Stopwatch.StartNew();
                    bool RepairDeadline() => StopTransitions() || repairWatch.Elapsed >= repairTime;

                    void AdoptSuffix(BattleTurnState suffixState, RoomOutcome suffixOutcome, IReadOnlyList<BattleSearchStep> suffixSteps)
                    {
                        if (suffixSteps.Count == 0 || anchor.Steps.Count + suffixSteps.Count > options.MaxSteps) return;
                        int addedTurns = suffixSteps.Count(step => step.IsEndTurn);
                        int combinedActions = 0;
                        for (int i = suffixSteps.Count - 1; i >= 0 && !suffixSteps[i].IsEndTurn; i--) combinedActions++;
                        var combined = new Node(suffixState, suffixOutcome,
                            anchor.Steps.Concat(suffixSteps).ToArray(),
                            anchor.Turns + addedTurns, combinedActions, Score(suffixState, suffixOutcome));
                        Consider(combined);
                    }

                    bool wonAnchor = false;
                    int nodesUsed = 0;
                    if (trueEndgame)
                    {
                        ExactBattleResult exact = ExactBattleSolver.MinimizeCore(anchor.State, null,
                            new ExactBattleOptions(repairNodes, repairTime), cancellationToken,
                            deadlineReached: RepairDeadline, maxSteps: remainingSteps,
                            maxActionsPerTurn: options.MaxActionsPerTurn, earlyStop: anchorEarlyStop,
                            useAdvisorOrdering: true, preferCompletedPrefixOnCutoff: false);
                        nodesUsed += exact.ExpandedNodes;
                        nodes += exact.ExpandedNodes;
                        duplicates += exact.DuplicateStates;
                        foreach (UnsupportedActionAttempt attempt in exact.UnsupportedAttempts) Unsupported(attempt);
                        repairMetrics.Add(exact.SearchMetrics);
                        if (exact.Outcome == RoomOutcome.BattleWon)
                        {
                            AdoptSuffix(exact.State, exact.Outcome, exact.Steps);
                            wonAnchor = true;
                        }
                    }

                    if (!wonAnchor && !Stop() && !RepairDeadline())
                    {
                        int beamRepairNodes = repairNodes - nodesUsed;
                        TimeSpan beamRepairTime = repairTime - repairWatch.Elapsed;
                        if (beamRepairNodes >= 24 && beamRepairTime >= TimeSpan.FromMilliseconds(120))
                        {
                            var miniOptions = new BattlePlannerOptions(beamRepairNodes, options.MaxTurns,
                                Math.Min(options.BeamWidth, 6), options.MaxActionsPerTurn, beamRepairTime,
                                options.PreferredDeploymentRoom, useTacticalSeed: true,
                                allowShorterHorizon: true, searchToBattleEnd: true,
                                maxSteps: remainingSteps, stopAtBestPyreHealth: options.StopAtBestPyreHealth);
                            BattlePlanResult mini = PlanCore(anchor.State, stateKey, miniOptions, null,
                                cancellationToken, optimizeTransitions, earlyStop: anchorEarlyStop,
                                cacheTrainValidation: cacheTrainValidation, timeLimitReached: RepairDeadline,
                                includeSharedBaselines: false, primaryPrioritizeChampion: primaryPrioritizeChampion,
                                allowSuffixRepair: false);
                            nodesUsed += mini.ExpandedNodes;
                            nodes += mini.ExpandedNodes;
                            duplicates += mini.DuplicateStates;
                            pruned += mini.BeamPruned;
                            beamNodes += mini.BeamExpandedNodes;
                            foreach (UnsupportedActionAttempt attempt in mini.UnsupportedAttempts) Unsupported(attempt);
                            repairMetrics.Add(mini.SearchMetrics);
                            if (mini.Outcome == RoomOutcome.BattleWon ||
                                (mini.Outcome == RoomOutcome.Exchanged && mini.TurnsCompleted > 0 &&
                                 mini.Steps.Count > 0 && mini.Steps[mini.Steps.Count - 1].IsEndTurn))
                                AdoptSuffix(mini.State, mini.Outcome, mini.Steps);
                        }
                    }
                    repairNodesUsedTotal += nodesUsed;
                    repairTimeUsedTotal += repairWatch.Elapsed;
                }
            }

            Node TacticalRollout(Node current, int room, bool prioritizeChampion = true, Random? exploration = null,
                int[]? turnSeeds = null, List<Node>? checkpoints = null)
            {
                int sampledTurn = -1;
                List<Node>? trail = canSuffixRepair ? new List<Node>() : null;
                if (trail != null && !Terminal(current) && current.Actions == 0 && current.Turns > 0)
                    trail.Add(current);
                while (!Stop() && current.Turns < maxTurns && !Terminal(current) && CanExpand(current))
                {
                    nodes++;
                    SupportedActionCandidate? chosen = null;
                    if (current.Actions < options.MaxActionsPerTurn)
                    {
                        if (turnSeeds != null && sampledTurn != current.Turns)
                        {
                            sampledTurn = current.Turns;
                            exploration = sampledTurn < turnSeeds.Length && turnSeeds[sampledTurn] >= 0
                                ? new Random(turnSeeds[sampledTurn]) : null;
                        }
                        // Sampled choices cannot use the deterministic policy cache. The
                        // transition cache remains valid for the selected actions.
                        chosen = exploration == null
                            ? workspace.Choose(current.State, out var omitted, room, StopTransitions, prioritizeChampion)
                            : BattleTacticalPolicy.Choose(current.State, out omitted, room, workspace,
                                StopTransitions, prioritizeChampion, exploration);
                        foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                    }
                    else actionLimit = true;
                    if (chosen != null)
                        current = Child(current, chosen.Result.State!, chosen.Result.Outcome, new BattleSearchStep(chosen.Action, false), rememberPrefix: true);
                    else
                    {
                        if (cancellationToken.IsCancellationRequested || earlyStop?.Reached == true) break;
                        BattleEndTurnCandidate? ended = FinishSeedTurn(ref current);
                        if (ended == null) break;
                        current = Child(current, ended.Result.State!, ended.Result.Outcome, ended.Step);
                        if (checkpoints != null && !Terminal(current)) checkpoints.Add(current);
                        if (trail != null && !Terminal(current)) trail.Add(current);
                    }
                    if (exploration == null && current.Turns == 0) seedStates.Add(current.Turns + "|" + stateKey(current.State));
                    Consider(current);
                }
                if (trail != null) RecordRolloutAnchors(trail, current);
                return current;
            }

            // Build a useful current-turn route before the no-card forecast.
            // Native cold-start EndTurns can consume the whole soft budget;
            // an empty-tower defeat must not prevent trying a legal deployment.
            // With only one available expansion/step, a card cannot reach a
            // publishable turn boundary. Preserve the bounded EndTurn fallback.
            if (options.SearchToBattleEnd && (options.MaxSteps == 1 || options.MaxNodes == 1)) Rollout(root);
            bool usedBossTargetAlternate = false;
            if (!skipPrimarySeed && options.UseTacticalSeed)
            {
                Node tactical = root;
                List<Node>? tacticalTrail = canSuffixRepair ? new List<Node>() : null;
                while (!Stop() && tactical.Turns < maxTurns && !Terminal(tactical) && CanExpand(tactical))
                {
                    nodes++;
                    SupportedActionCandidate? chosen = null;
                    if (tactical.Actions < options.MaxActionsPerTurn)
                    {
                        chosen = workspace.Choose(tactical.State, out IReadOnlyList<UnsupportedActionAttempt> omitted,
                            options.PreferredDeploymentRoom, StopTransitions, primaryPrioritizeChampion);
                        foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                        if (tryBossTargetAlternate && ReferenceEquals(tactical, root) && chosen != null && !Stop())
                        {
                            SupportedActionCandidate? alternate = BossTargetAlternate(chosen);
                            if (alternate != null) { chosen = alternate; usedBossTargetAlternate = true; }
                        }
                    }
                    else actionLimit = true;
                    if (chosen != null)
                        tactical = Child(tactical, chosen.Result.State!, chosen.Result.Outcome, new BattleSearchStep(chosen.Action, false), rememberPrefix: true);
                    else
                    {
                        if (cancellationToken.IsCancellationRequested || earlyStop?.Reached == true) break;
                        BattleEndTurnCandidate? ended = FinishSeedTurn(ref tactical);
                        if (ended == null) break;
                        tactical = Child(tactical, ended.Result.State!, ended.Result.Outcome, ended.Step);
                        if (tacticalTrail != null && !Terminal(tactical)) tacticalTrail.Add(tactical);
                    }
                    Consider(tactical);
                    // Keep a complete forecast whose first action deploys the
                    // chosen unit. A truncated seed alone cannot be published
                    // by the advice verifier, and an empty-tower loss would
                    // discard that useful deployment under the same budget.
                    // A complete one-turn fallback is sufficient when shorter
                    // windows are allowed. Preserve the remaining budget for
                    // the seed's full card sequence instead of an empty tower.
                    // One atomic candidate can consume the soft time budget.
                    // Finish its first turn before publishing a shorter window;
                    // cancellation and the hard node limit still take priority.
                    if (tactical.Turns == 0) seedTurn0States.Add(tactical.State);
                    if (tactical.Steps.Count == 1)
                        Rollout(tactical, options.AllowShorterHorizon ? 1 : maxTurns,
                            finishFirstTurn: options.AllowShorterHorizon);
                }
                if (tacticalTrail != null) RecordRolloutAnchors(tacticalTrail, tactical);
                // A winning seed remains an incumbent; use the remaining budget
                // to seek a win that preserves more Pyre health.
            }

            // Explore different spending, placement and ability choices across entire
            // battles. Each worker takes a disjoint subsequence of policy seeds.
            if (explorationRoom.HasValue && options.MaxNodes >= 512 && !Stop() && BestWinPyre() == 0)
            {
                int limit = nodes + options.MaxNodes / 3;
                // Preserve successful stretches of play. Mutating a turn must not
                // shift the random stream for all subsequent turns.
                // Keep the first half of workers on independent full rollouts.
                if (source.Spawn.Turn == 0 && beamPartitionStride >= 3 && beamPartitionIndex >= (beamPartitionStride + 1) / 2)
                {
                    int room = explorationRoom.Value;
                    var opening = new List<Node> { root };
                    var baseline = TacticalRollout(root, room, checkpoints: opening);
                    if (baseline.Outcome == RoomOutcome.PlayerDefeated && baseline.Turns > 1 &&
                        baseline.State.Spawn.Train.Rooms.Any(r => r.Units.Any(u => u.IsBoss == true && u.Health > 0)))
                    {
                        var random = new Random(beamPartitionIndex);
                        // Keep boss damage specialists alongside workers that prioritize surviving waves.
                        bool defend = beamPartitionIndex == beamPartitionStride - 1;
                        var pool = new List<(int Turns, long Health, int[] Seeds, List<Node> Starts)>();
                        var initial = Enumerable.Repeat(-1, baseline.Turns - 1).ToArray();
                        for (int i = 0; i < 16 && nodes < limit && !Stop() && BestWinPyre() == 0; i++)
                        {
                            var parent = pool.Count == 0 ? (Turns: baseline.Turns, Health: 0L, Seeds: initial, Starts: opening)
                                : pool[random.Next(pool.Count)];
                            var seeds = (int[])parent.Seeds.Clone();
                            if (defend && parent.Starts.Count > seeds.Length)
                            {
                                int previous = seeds.Length;
                                Array.Resize(ref seeds, parent.Starts.Count);
                                for (int t = previous; t < seeds.Length; t++) seeds[t] = -1;
                            }
                            for (int j = 0; j <= i % 4; j++)
                                seeds[random.Next(seeds.Length)] = random.Next(5) == 0 ? -1 : random.Next();
                            int first = 0;
                            while (first < seeds.Length && seeds[first] == (first < parent.Seeds.Length ? parent.Seeds[first] : -1))
                                first++;
                            if (first >= seeds.Length || first >= parent.Starts.Count) continue;
                            // Checkpoints belong to this worker and this exact parent. Each turn
                            // resets its policy RNG, so the unchanged prefix is reusable.
                            var starts = parent.Starts.GetRange(0, first + 1);
                            var trial = TacticalRollout(starts[first], room, turnSeeds: seeds, checkpoints: starts);
                            if (trial.Outcome != RoomOutcome.PlayerDefeated) continue;
                            long health = trial.State.Spawn.Train.Rooms.SelectMany(r => r.Units)
                                .Where(u => u.IsBoss == true).Sum(u => (long)u.Health);
                            if (health <= 0 || pool.Any(p => p.Health == health && (!defend || p.Turns == trial.Turns))) continue;
                            pool.Add((trial.Turns, health, seeds, starts));
                            pool.Sort((a, b) => defend && a.Turns != b.Turns
                                ? b.Turns.CompareTo(a.Turns) : a.Health.CompareTo(b.Health));
                            if (pool.Count > 5) pool.RemoveAt(5);
                        }
                    }
                }
                for (int seed = beamPartitionIndex; nodes < limit && !Stop() && BestWinPyre() == 0;
                    seed += beamPartitionStride)
                {
                    int before = nodes;
                    TacticalRollout(root, explorationRoom.Value, exploration: new Random(seed));
                    if (nodes == before) break;
                }
            }

            SupportedActionCandidate? BossTargetAlternate(SupportedActionCandidate chosen)
            {
                PlayCardAction action = chosen.Action;
                if (action is not { TargetUnitId: > 0, ActivatorUnitId: 0, ActivatorRoomIndex: null, Operation: null,
                        RecursionSelections.Count: 0, MixSelections.Count: 0, SummonSelections.Count: 0 } ||
                    source.Spawn.Train.Context?.FindCard(action.CardInstanceId) is not { } card ||
                    source.PlayRules?.Cards.FirstOrDefault(rule => rule.DataId == card.DataId) is not
                        { CardType: "Spell", IsAnyAbility: not true, OnCastEffects.Count: 0,
                            Effects: [{ Type: "Damage", Target: "DropTargetCharacter", AllowEnemy: true, Value: > 0, Range: null }] } ||
                    !source.Spawn.Train.Rooms.Any(room => room.RoomIndex == action.RoomIndex &&
                        room.Units.Any(unit => unit.Id == action.TargetUnitId && unit.Team == CombatTeam.Enemy && unit.IsBoss != true)))
                    return null;
                RoomCombatState? bossRoom = source.Spawn.Train.Rooms.FirstOrDefault(room => room.Units.Any(IsLivingBoss));
                CombatUnit? boss = bossRoom?.Units.FirstOrDefault(IsLivingBoss);
                if (boss == null || boss.Id == action.TargetUnitId || bossRoom!.RoomIndex == action.RoomIndex) return null;
                var alternate = new PlayCardAction(action.CardInstanceId, bossRoom.RoomIndex, targetUnitId: boss.Id);
                nodes++;
                BattleActionResult played = workspace.Play(source, alternate);
                return played.Supported ? new SupportedActionCandidate(alternate, played) : null;
            }

            static bool IsLivingBoss(CombatUnit unit) => unit is { Team: CombatTeam.Enemy, IsBoss: true, Health: > 0 };

            // With too few nodes for the requested horizon, retain complete
            // turn boundaries instead of spending the only node on a card
            // that cannot be published. Initial deployment still needs a unit.
            if (!options.SearchToBattleEnd && source.Spawn.Turn > 0 && options.MaxNodes <= maxTurns) Rollout(root);

            // Spend the interactive budget on useful card choices before the
            // no-card baseline. Equipment replacement, tank placement and
            // ability ownership matter even with a short planning horizon;
            // the optional seed above still adds the long-horizon rollout.
            // Every candidate shares the same legality, evaluator and budget.
            // When UseTacticalSeed already walked the same preferred floor without
            // diverging on a boss-target override, avoid burning shared nodes
            // re-walking identical cached choices on that same floor.
            bool runStrengthSeed = !skipPrimarySeed && (!options.UseTacticalSeed || usedBossTargetAlternate);
            Node strength = root;
            List<Node>? strengthTrail = runStrengthSeed && canSuffixRepair ? new List<Node>() : null;
            bool adaptDeployment = !options.UseTacticalSeed && options.AllowShorterHorizon && options.PreferredDeploymentRoom == 2;
            // The interactive default can improve its opening preference.
            // Explicit other-floor and strict-horizon seeds retain theirs.
            int strengthRoom = adaptDeployment && source.Spawn.Turn > 0
                ? source.Spawn.Train.Rooms.FirstOrDefault(room => room.Units.Any(unit =>
                    unit.Team == CombatTeam.Player && unit.Health > 0 && unit.Modifiers?.IsChampion == true))?.RoomIndex ?? options.PreferredDeploymentRoom
                : options.PreferredDeploymentRoom;
            while (runStrengthSeed && !Stop() && strength.Turns < maxTurns && !Terminal(strength) && CanExpand(strength))
            {
                nodes++;
                SupportedActionCandidate? chosen = null;
                if (strength.Actions < options.MaxActionsPerTurn)
                {
                    chosen = workspace.Choose(strength.State, out IReadOnlyList<UnsupportedActionAttempt> omitted,
                        strengthRoom, StopTransitions, primaryPrioritizeChampion);
                    foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                }
                else actionLimit = true;
                if (chosen != null)
                {
                    strength = Child(strength, chosen.Result.State!, chosen.Result.Outcome, new BattleSearchStep(chosen.Action, false), rememberPrefix: true);
                    Consider(strength);
                    // Deployment needs a cheap partial fallback while placing
                    // several units. Later turns first finish their card sequence:
                    // forecasting immediately after a free ability/draw can spend
                    // the budget before the seed reaches its damaging or X card.
                    if (strength.Turns == 0) seedTurn0States.Add(strength.State);
                    if (source.Spawn.Turn == 0 && strength.Steps.Count == 1)
                        Rollout(strength, options.AllowShorterHorizon ? 1 : maxTurns,
                            finishFirstTurn: options.AllowShorterHorizon);
                }
                else
                {
                    if (cancellationToken.IsCancellationRequested || earlyStop?.Reached == true) break;
                    BattleEndTurnCandidate? ended = FinishSeedTurn(ref strength);
                    if (ended == null) break;
                    strength = Child(strength, ended.Result.State!, ended.Result.Outcome, ended.Step);
                    if (strengthTrail != null && !Terminal(strength)) strengthTrail.Add(strength);
                    Consider(strength);
                    // Retain the seed's complete current-turn card sequence
                    // even if its later card choices exhaust the shared budget.
                    if (strength.Turns == 1)
                    {
                        // Reach the first combat before committing the whole
                        // budget to later empty turns. A verified two-turn
                        // prefix can still be published as a shorter window.
                        Node forecast = Rollout(strength, options.SearchToBattleEnd || adaptDeployment && source.Spawn.Turn == 0
                            ? Math.Min(2, maxTurns) : maxTurns);
                        // Compare other deployments only when the ordinary
                        // opening forecast loses a unit already deployed by
                        // this seed. Each alternative uses real legal actions
                        // and the same complete horizon and shared budgets.
                        // Unthreatened openings keep their existing preference.
                        if (adaptDeployment && source.Spawn.Turn == 0 && forecast.Turns > 1 && !Terminal(forecast) &&
                            strength.State.Spawn.Train.Rooms.SelectMany(room => room.Units).Any(unit =>
                                unit.Team == CombatTeam.Player && !unit.IsPyre && unit.Health > 0 && unit.SpawnerCardId > 0 &&
                                !forecast.State.Spawn.Train.Rooms.SelectMany(room => room.Units)
                                    .Any(survivor => survivor.Id == unit.Id && survivor.Health > 0)))
                        {
                            foreach (int room in source.PlayRules?.Rooms.Select(room => room.RoomIndex)
                                .Where(room => room != options.PreferredDeploymentRoom).OrderBy(room => room) ?? Enumerable.Empty<int>())
                            {
                                if (Stop()) break;
                                Node alternate = root;
                                while (!Stop() && alternate.Turns == 0 && !Terminal(alternate) && CanExpand(alternate))
                                {
                                    nodes++;
                                    SupportedActionCandidate? move = null;
                                    if (alternate.Actions < options.MaxActionsPerTurn)
                                    {
                                        move = workspace.Choose(alternate.State, out IReadOnlyList<UnsupportedActionAttempt> omitted,
                                            room, StopTransitions);
                                        foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                                    }
                                    else actionLimit = true;
                                    if (move != null)
                                        alternate = Child(alternate, move.Result.State!, move.Result.Outcome, new BattleSearchStep(move.Action, false), rememberPrefix: true);
                                    else
                                    {
                                        if (StopTransitions()) break;
                                        BattleEndTurnCandidate? nextTurn = FinishSeedTurn(ref alternate);
                                        if (nextTurn == null) break;
                                        alternate = Child(alternate, nextTurn.Result.State!, nextTurn.Result.Outcome, nextTurn.Step);
                                    }
                                    Consider(alternate);
                                }
                                if (alternate.Turns != 1) continue;
                                Node alternateForecast = Rollout(alternate, forecast.Turns);
                                if (alternateForecast.Turns == forecast.Turns && Better(alternateForecast, forecast))
                                {
                                    strength = alternate; strengthRoom = room; forecast = alternateForecast;
                                    if (strengthTrail != null) { strengthTrail.Clear(); if (!Terminal(strength)) strengthTrail.Add(strength); }
                                    // Keep the first complete improvement and
                                    // spend the rest on its requested horizon.
                                    break;
                                }
                            }
                        }
                        // A whole-battle route needs the later turns' card
                        // choices before an empty-hand terminal forecast spends
                        // the remaining interactive budget. Keep its complete
                        // short fallback and continue the same legal policy.
                        if (!options.SearchToBattleEnd) Rollout(forecast);
                    }
                }
            }
            if (strengthTrail != null) RecordRolloutAnchors(strengthTrail, strength);

            // A later turn can spend its entire soft budget choosing cards.
            // If no complete forecast exists yet, finish that chosen prefix
            // with one EndTurn. Keep strict callers, cancellation and the hard
            // node cap binding, as for the initial tactical fallback above.
            if (options.AllowShorterHorizon && best == null && completedPrefix == null &&
                strength.Turns == 0 && strength.Actions > 0 && timedOut)
                Rollout(strength, 1, finishFirstTurn: true);

            // Cover remaining deployable opening floors (e.g. the middle floor
            // when a two-worker portfolio already assigned top and bottom) and
            // optional carry-first (non-Champion-biased) opening formations
            // using the same legal policy, evaluator, early-stop and budgets.
            void SeedOpeningRoom(int room, bool prioritizeChampion)
            {
                Node alternate = root;
                List<Node>? seedTrail = canSuffixRepair ? new List<Node>() : null;
                while (!Stop() && alternate.Turns < maxTurns && !Terminal(alternate) && CanExpand(alternate))
                {
                    nodes++;
                    SupportedActionCandidate? chosen = null;
                    if (alternate.Actions < options.MaxActionsPerTurn)
                    {
                        chosen = workspace.Choose(alternate.State, out IReadOnlyList<UnsupportedActionAttempt> omitted,
                            room, StopTransitions, prioritizeChampion);
                        foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                    }
                    else actionLimit = true;
                    if (chosen != null)
                        alternate = Child(alternate, chosen.Result.State!, chosen.Result.Outcome, new BattleSearchStep(chosen.Action, false), rememberPrefix: true);
                    else
                    {
                        if (cancellationToken.IsCancellationRequested || earlyStop?.Reached == true) break;
                        BattleEndTurnCandidate? ended = FinishSeedTurn(ref alternate);
                        if (ended == null) break;
                        alternate = Child(alternate, ended.Result.State!, ended.Result.Outcome, ended.Step);
                        if (seedTrail != null && !Terminal(alternate)) seedTrail.Add(alternate);
                    }
                    if (alternate.Turns == 0) seedTurn0States.Add(alternate.State);
                    Consider(alternate);
                }
                if (seedTrail != null) RecordRolloutAnchors(seedTrail, alternate);
            }
            if (secondaryDeploymentRooms != null)
                foreach (int room in secondaryDeploymentRooms)
                    if (room != options.PreferredDeploymentRoom && room != strengthRoom)
                        SeedOpeningRoom(room, prioritizeChampion: true);
            if (nonChampionDeploymentRooms != null)
                foreach (int room in nonChampionDeploymentRooms)
                    SeedOpeningRoom(room, prioritizeChampion: false);

            if (includeSharedBaselines)
            {
                Rollout(root);

                // Seed the existing fixed play policy as well as the no-card path.
                // Reuse its cached successors rather than applying a selected card
                // twice. Forecast the first play once, then spend the budget on
                // completing the seed instead of re-ending the same future turns
                // after every card. The no-card horizon remains an executable
                // fallback if either seed cannot finish in time.
                Node policy = root;
                while (!Stop() && policy.Turns < maxTurns && !Terminal(policy) && CanExpand(policy))
                {
                    nodes++;
                    SupportedActionCandidate? chosen = null;
                    if (policy.Actions < options.MaxActionsPerTurn)
                    {
                        chosen = workspace.ChoosePolicy(policy.State, out IReadOnlyList<UnsupportedActionAttempt> omitted, StopTransitions);
                        foreach (UnsupportedActionAttempt attempt in omitted) Unsupported(attempt);
                    }
                    else actionLimit = true;
                    if (chosen != null)
                    {
                        policy = Child(policy, chosen.Result.State!, chosen.Result.Outcome, new BattleSearchStep(chosen.Action, false), rememberPrefix: true);
                        Consider(policy);
                        if (policy.Steps.Count == 1) Rollout(policy);
                    }
                    else
                    {
                        if (StopTransitions()) break;
                        BattleEndTurnCandidate? ended = FinishSeedTurn(ref policy);
                        if (ended == null) break;
                        policy = Child(policy, ended.Result.State!, ended.Result.Outcome, ended.Step);
                        Consider(policy);
                    }
                }
                if (policy.Turns >= maxTurns || Terminal(policy)) policyBaselineScore = policy.Score;
            }

            // Repair promising late-battle/endgame seed turn boundaries before
            // committing the remaining budget to shallow root Beam expansion.
            TryRepairPendingAnchors();

            var frontier = new List<Node> { root };
            // All workers must cross forced EndTurns before partitioning the
            // first genuine choice. Otherwise only worker zero sees the draw.
            bool partitionPending = beamPartitionStride > 1;
            if (!Stop())
            {
                seen.Add("0|" + stateKey(source));
                for (int i = 0; i < seedTurn0States.Count; i++)
                    seedStates.Add("0|" + stateKey(seedTurn0States[i]));
            }
            while (frontier.Count > 0 && !Stop())
            {
                var next = new List<Node>();
                foreach (Node node in frontier)
                {
                    if (Stop()) break;
                    if (!CanExpand(node)) continue;
                    nodes++;
                    beamNodes++;
                    bool partitionHere = partitionPending;
                    if (node.Actions < options.MaxActionsPerTurn)
                    {
                        BattleActionEnumeration actions = workspace.Enumerate(node.State, shouldStop: StopTransitions);
                        foreach (UnsupportedActionAttempt attempt in actions.UnsupportedAttempts) Unsupported(attempt);
                        bool splitRoot = partitionPending && actions.SupportedCandidates.Count > 0;
                        if (splitRoot) partitionPending = false;
                        int candidateIndex = 0;
                        var children = new List<(Node Child, string? Key)>();
                        foreach (SupportedActionCandidate candidate in actions.SupportedCandidates)
                        {
                            // The enumeration already owns these simulated successors.
                            // A soft deadline stops new transitions, but their scores
                            // can still affect the best complete forecast.
                            if (cancellationToken.IsCancellationRequested || earlyStop?.Reached == true) break;
                            int currentCandidate = candidateIndex++;
                            Node child = Child(node, candidate.Result.State!, candidate.Result.Outcome, new BattleSearchStep(candidate.Action, false));
                            if (splitRoot && currentCandidate % beamPartitionStride != beamPartitionIndex)
                            {
                                Consider(child);
                                continue;
                            }
                            string? key = Add(child);
                            children.Add((child, key));
                        }
                        // Empty-hand EndTurn rollouts from a partial hand discard
                        // remaining playable cards and can mislead bounded lookahead.
                        // Continue the best divergent branch with the tactical policy
                        // so remaining budget evaluates complete alternative lines.
                        int rolloutRoom = runStrengthSeed ? strengthRoom : options.PreferredDeploymentRoom;
                        foreach (var entry in children.OrderBy(item => item.Child.Score).ThenBy(item => item.Child.PositionCost))
                        {
                            Node child = entry.Child;
                            if (Stop()) break;
                            if (Terminal(child) || child.Turns >= maxTurns || !CanExpand(child)) continue;
                            string childKey = entry.Key ?? (child.Turns + "|" + stateKey(child.State));
                            if (!seedStates.Add(childKey)) continue;
                            int childRoom = child.Turns == 0 && child.Steps.Count == 1 && child.Steps[0].Action is { } first &&
                                child.State.Spawn.Train.Rooms.Any(room => room.RoomIndex == first.RoomIndex &&
                                    room.Units.Any(unit => unit.Team == CombatTeam.Player && !unit.IsPyre && unit.Health > 0))
                                ? first.RoomIndex : rolloutRoom;
                            TacticalRollout(child, childRoom, primaryPrioritizeChampion);
                            TryRepairPendingAnchors();
                            break;
                        }
                    }
                    else actionLimit = true;
                    if (StopTransitions()) break;
                    if (!partitionHere || partitionPending || beamPartitionIndex == 0)
                    {
                        var endings = EndTurns(node.State);
                        bool splitEndings = partitionPending && endings.Count > 1;
                        if (splitEndings) partitionPending = false;
                        for (int i = 0; i < endings.Count; i++)
                        {
                            if (splitEndings && i % beamPartitionStride != beamPartitionIndex) continue;
                            var end = endings[i];
                            Add(Child(node, end.Result.State!, end.Result.Outcome, end.Step));
                        }
                    }
                }
                next = next.OrderBy(node => node.Score).ThenBy(node => node.PositionCost)
                    .ThenByDescending(node => node.Turns).ThenBy(node => node.Steps.Count).ToList();
                pruned += Math.Max(0, next.Count - options.BeamWidth);
                frontier = next.Take(options.BeamWidth).ToList();

                string? Add(Node child)
                {
                    Consider(child);
                    if (Terminal(child) || child.Turns >= maxTurns || !CanExpand(child)) return null;
                    string key = child.Turns + "|" + stateKey(child.State);
                    if (!seen.Add(key)) { duplicates++; return key; }
                    next.Add(child);
                    return key;
                }
            }
            // Cancellation/time can occur inside one atomic model expansion.
            cancelled |= cancellationToken.IsCancellationRequested;
            timedOut |= timeLimitReached();
            bool shorter = options.AllowShorterHorizon && completedPrefix != null && !cancelled &&
                (timedOut || nodeLimit || stepLimit) && (best == null || options.SearchToBattleEnd &&
                    best.Outcome is RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate);
            Node selected = shorter ? completedPrefix! : best ?? fallback;
            BattleSearchMetrics finalMetrics = repairMetrics.Count == 0
                ? workspace.Metrics
                : BattleSearchMetrics.Sum(repairMetrics.Prepend(workspace.Metrics));
            return new BattlePlanResult(selected.State, selected.Outcome, selected.Steps, selected.Score, selected.Turns,
                nodes, duplicates, pruned, watch.Elapsed, timedOut, cancelled, nodeLimit, actionLimit, best != null && !shorter,
                unsupported, shorter ? null : policyBaselineScore,
                maxTurns, shorter, options.SearchToBattleEnd, stepLimit, options.MaxSteps, searchMetrics: finalMetrics,
                stoppedEarly: earlyStop?.Reached == true, pyreHealthUpperBound: earlyStop?.PyreHealthUpperBound,
                beamExpandedNodes: beamNodes, defeatedWitnesses: defeatedWitnesses);
        }

        private sealed class Node
        {
            public BattleTurnState State { get; }
            public RoomOutcome Outcome { get; }
            public IReadOnlyList<BattleSearchStep> Steps { get; }
            public int Turns { get; }
            public int Actions { get; }
            public double Score { get; }
            public double PositionCost { get; }
            public Node? Prefix { get; }
            public Node(BattleTurnState state, RoomOutcome outcome, IReadOnlyList<BattleSearchStep> steps, int turns, int actions, double score, Node? prefix = null)
            {
                Prefix = prefix;
                State = state; Outcome = outcome; Steps = steps; Turns = turns; Actions = actions; Score = score;
                // The public score caps positional value below a single Pyre
                // HP. Keep useful actions distinguishable on that plateau,
                // without changing archived scores or the survival ordering.
                PositionCost = BattlePlanner.PositionCost(state, outcome);
            }
        }
    }
}
