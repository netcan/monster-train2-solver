using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    // A portfolio of independent, diversified searches. No Unity APIs,
    // mutable branch caches, transposition tables or RNG instances are shared.
    public static class ParallelBattlePlanner
    {
        public static BattlePlanResult Plan(BattleTurnState source, BattlePlannerOptions options,
            int maxWorkers = 2, CancellationToken cancellationToken = default)
            => Plan(source, options, maxWorkers, cancellationToken, null);

        internal static BattlePlanResult Plan(BattleTurnState source, BattlePlannerOptions options,
            int maxWorkers, CancellationToken cancellationToken, Action<BattlePlanResult>? onWinningIncumbent)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (maxWorkers < 1 || maxWorkers > 8) throw new ArgumentOutOfRangeException(nameof(maxWorkers));
            int count = Math.Min(maxWorkers, Math.Min(options.MaxNodes, Math.Max(1, Environment.ProcessorCount - 1)));
            if (cancellationToken.IsCancellationRequested) count = 1;
            var watch = Stopwatch.StartNew();
            BattleEarlyStop? earlyStop = options.StopAtBestPyreHealth ? BattleEarlyStop.Create(source, cancellationToken) : null;
            var results = new BattlePlanResult[count];
            var errors = new Exception?[count];
            int[] deployableAlternates = source.PlayRules?.Rooms
                .Where(room => room.Enabled && !room.IsPyre && !room.SummonBlocked && room.RoomIndex != options.PreferredDeploymentRoom)
                .Select(room => room.RoomIndex).OrderBy(room => room).ToArray() ?? Array.Empty<int>();
            int[] rooms = deployableAlternates.Length > 0 ? deployableAlternates :
                source.PlayRules?.Rooms.Select(room => room.RoomIndex)
                    .Where(room => room != options.PreferredDeploymentRoom).OrderBy(room => room).ToArray() ?? Array.Empty<int>();
            int[] allOpeningFloors = new[] { options.PreferredDeploymentRoom }.Concat(deployableAlternates).Distinct().ToArray();
            bool openingDeployment = options.SearchToBattleEnd && options.AllowShorterHorizon && source.Spawn.Turn == 0 &&
                !source.Spawn.Train.Rooms.SelectMany(room => room.Units)
                    .Any(unit => unit.Team == CombatTeam.Player && !unit.IsPyre && unit.Health > 0);
            bool tryNonChampionOpening = openingDeployment && BattleTacticalPolicy.HasStrongerNonChampionFormation(source);
            // Give each opening worker a fixed floor. The adaptive ordinary
            // seed can otherwise duplicate the tactical worker's top floor,
            // or both can abandon it after the same short lower-floor forecast.
            // Both fixed policies retain all legal alternatives in their search.
            bool splitOpeningFloors = count > 1 && openingDeployment &&
                !options.UseTacticalSeed && options.PreferredDeploymentRoom == 2;
            // Once scheduled arrivals are exhausted, use worker 1 to reach
            // terminal states via exact search before beam ranks intermediates.
            bool exploreTerminalRoutes = count > 1 && options.SearchToBattleEnd && source.Spawn.Turn > 0 &&
                !source.Spawn.Looping && source.Spawn.Phase >= source.Spawn.Waves.Count && source.Spawn.QueuedOuterBoss == null &&
                source.Spawn.QueuedTrueFinalBoss == null;
            int beamWorkerCount = count <= 2 ? 1 : (exploreTerminalRoutes ? count - 1 : count);

            object incumbentGate = new object();
            double bestIncumbentScore = double.PositiveInfinity;
            double bestIncumbentPos = double.PositiveInfinity;
            object repairGate = new object();
            var claimedRepairs = count > 1 ? new HashSet<string>(StringComparer.Ordinal) : null;
            int sharedBestWinPyre = 0;
            bool ClaimRepair(string key) { lock (repairGate) return claimedRepairs!.Add(key); }
            int GetBestWinPyre() => Volatile.Read(ref sharedBestWinPyre);
            void ReportWinPyre(int pyre)
            {
                if (pyre <= 0) return;
                int current;
                while (pyre > (current = Volatile.Read(ref sharedBestWinPyre)))
                    if (Interlocked.CompareExchange(ref sharedBestWinPyre, pyre, current) == current) break;
            }
            Action<BattlePlanResult>? reportWin = onWinningIncumbent == null ? null : candidate =>
            {
                if (candidate.Outcome != RoomOutcome.BattleWon || cancellationToken.IsCancellationRequested || earlyStop?.Reached == true)
                    return;
                ReportWinPyre(candidate.State.Spawn.Train.Rooms.SelectMany(room => room.Units)
                    .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault());
                double pos = BattlePlanner.PositionCost(candidate.State, candidate.Outcome);
                lock (incumbentGate)
                {
                    if (candidate.Score > bestIncumbentScore ||
                        candidate.Score == bestIncumbentScore && pos >= bestIncumbentPos) return;
                    bestIncumbentScore = candidate.Score;
                    bestIncumbentPos = pos;
                }
                onWinningIncumbent(candidate);
            };

            int formationNodes = 0;
            bool midBattle = options.SearchToBattleEnd && options.AllowShorterHorizon && source.Spawn.Turn > 0 &&
                !source.Spawn.Looping && source.Spawn.Phase < source.Spawn.Waves.Count;
            var formation = (openingDeployment || midBattle) && count >= 3
                ? SweepFormationSearch.TryPlan(source, options, count, watch, cancellationToken, out formationNodes) : null;
            if (formation != null) reportWin?.Invoke(formation);
            int remainingNodes = options.MaxNodes - formationNodes;
            void Run(int index)
            {
                Thread thread = Thread.CurrentThread;
                ThreadPriority priority = thread.Priority;
                try
                {
                    thread.Priority = ThreadPriority.BelowNormal;
                    TimeSpan remaining = options.TimeLimit - watch.Elapsed;
                    int workerNodes = remainingNodes / count + (index < remainingNodes % count ? 1 : 0);

                    if (index == 1 && exploreTerminalRoutes)
                    {
                        var exactOptions = new BattlePlannerOptions(workerNodes, options.MaxTurns, options.BeamWidth,
                            options.MaxActionsPerTurn, remaining > TimeSpan.Zero ? remaining : TimeSpan.FromTicks(1),
                            rooms.Length == 0 ? options.PreferredDeploymentRoom : rooms[0],
                            !options.UseTacticalSeed, options.AllowShorterHorizon, options.SearchToBattleEnd,
                            options.MaxSteps, earlyStop != null);
                        results[index] = ExploreTerminalRoutes(source, exactOptions, earlyStop, cancellationToken);
                        if (results[index].Outcome == RoomOutcome.BattleWon)
                        {
                            ReportWinPyre(results[index].State.Spawn.Train.Rooms.SelectMany(room => room.Units)
                                .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault());
                            reportWin?.Invoke(results[index]);
                        }
                        return;
                    }

                    int branchRoom;
                    bool branchTactical;
                    bool primaryPrioritizeChampion = true;
                    bool skipPrimarySeed = false;
                    int[]? secondaryRooms = null;
                    int[]? nonChampionRooms = null;
                    bool tryBossTargetAlternate = false;
                    int beamPartIdx = 0;
                    int beamPartStride = 1;

                    if (count <= 2)
                    {
                        // Preserve exact 1- and 2-worker portfolio assignments.
                        branchRoom = index == 0 || rooms.Length == 0 ? options.PreferredDeploymentRoom : rooms[0];
                        branchTactical = splitOpeningFloors || (index == 0 ? options.UseTacticalSeed : !options.UseTacticalSeed);
                        tryBossTargetAlternate = index == 1 && !options.UseTacticalSeed &&
                            options.SearchToBattleEnd && options.AllowShorterHorizon && source.Spawn.Turn > 0 &&
                            !source.Spawn.Looping && source.Spawn.Waves.Count - source.Spawn.Phase is 1 or 2;
                        secondaryRooms = openingDeployment
                            ? (count == 1 ? deployableAlternates : index == 1 && deployableAlternates.Length > 1 ? deployableAlternates.Skip(1).ToArray() : null)
                            : null;
                        nonChampionRooms = !tryNonChampionOpening ? null : count == 1
                            ? deployableAlternates.Skip(1).Append(options.PreferredDeploymentRoom).Concat(deployableAlternates.Take(1)).ToArray()
                            : index == 0
                                ? deployableAlternates.Skip(1).Append(options.PreferredDeploymentRoom).ToArray()
                                : deployableAlternates.Take(1).ToArray();
                    }
                    else if (openingDeployment)
                    {
                        // 3..8 workers on Turn 0: fan out all floor x formation
                        // seeds concurrently, then partition root Beam branches
                        // disjointly across all workers with zero overlap.
                        beamPartIdx = index;
                        beamPartStride = count;
                        int[] carryOrder = deployableAlternates.Skip(1)
                            .Append(options.PreferredDeploymentRoom)
                            .Concat(deployableAlternates.Take(1)).Distinct().ToArray();
                        if (index < allOpeningFloors.Length)
                        {
                            branchRoom = allOpeningFloors[index];
                            branchTactical = splitOpeningFloors || index > 0 || options.UseTacticalSeed;
                            if (index == 0 && count == 3 && tryNonChampionOpening)
                                nonChampionRooms = carryOrder.Take(2).ToArray();
                            else if (index == 2 && count == 3 && tryNonChampionOpening)
                                nonChampionRooms = carryOrder.Skip(2).ToArray();
                        }
                        else if (tryNonChampionOpening && index - allOpeningFloors.Length < carryOrder.Length)
                        {
                            int carryIdx = index - allOpeningFloors.Length;
                            branchRoom = carryOrder[carryIdx];
                            branchTactical = true;
                            primaryPrioritizeChampion = false;
                            if (index == count - 1 && carryIdx + 1 < carryOrder.Length)
                                nonChampionRooms = carryOrder.Skip(carryIdx + 1).ToArray();
                        }
                        else
                        {
                            branchRoom = allOpeningFloors[index % allOpeningFloors.Length];
                            branchTactical = true;
                            primaryPrioritizeChampion = !tryNonChampionOpening || index % 2 == 0;
                            skipPrimarySeed = true;
                        }
                    }
                    else
                    {
                        // 3..8 workers mid-battle: diversify seeds across floor,
                        // boss-target, and carry-focused priorities, and partition
                        // root Beam branches disjointly across all Beam workers.
                        beamPartIdx = exploreTerminalRoutes && index > 1 ? index - 1 : index;
                        beamPartStride = beamWorkerCount;
                        if (index == 0)
                        {
                            branchRoom = options.PreferredDeploymentRoom;
                            branchTactical = options.UseTacticalSeed;
                        }
                        else if (index == 1)
                        {
                            branchRoom = rooms.Length == 0 ? options.PreferredDeploymentRoom : rooms[0];
                            branchTactical = !options.UseTacticalSeed;
                            tryBossTargetAlternate = !options.UseTacticalSeed &&
                                options.SearchToBattleEnd && options.AllowShorterHorizon && source.Spawn.Turn > 0 &&
                                !source.Spawn.Looping && source.Spawn.Waves.Count - source.Spawn.Phase is 1 or 2;
                        }
                        else if (index == 2)
                        {
                            branchRoom = options.PreferredDeploymentRoom;
                            branchTactical = true;
                            primaryPrioritizeChampion = false;
                        }
                        else if (index == 3)
                        {
                            branchRoom = rooms.Length > 1 ? rooms[1] : rooms.Length > 0 ? rooms[0] : options.PreferredDeploymentRoom;
                            branchTactical = true;
                        }
                        else
                        {
                            branchRoom = index % 2 == 0 ? options.PreferredDeploymentRoom :
                                (rooms.Length > 0 ? rooms[(index / 2) % rooms.Length] : options.PreferredDeploymentRoom);
                            branchTactical = true;
                            primaryPrioritizeChampion = index % 2 == 0;
                            skipPrimarySeed = true;
                        }
                    }

                    var branchOptions = new BattlePlannerOptions(
                        workerNodes, options.MaxTurns, options.BeamWidth, options.MaxActionsPerTurn,
                        remaining > TimeSpan.Zero ? remaining : TimeSpan.FromTicks(1),
                        branchRoom, branchTactical, options.AllowShorterHorizon, options.SearchToBattleEnd,
                        options.MaxSteps, earlyStop != null);
                    using var keys = new BattleStateKeys();
                    results[index] = BattlePlanner.PlanCore(source, keys.Key, branchOptions, null, cancellationToken, true, earlyStop,
                        tryBossTargetAlternate: tryBossTargetAlternate, secondaryDeploymentRooms: secondaryRooms,
                        includeSharedBaselines: index == 0, nonChampionDeploymentRooms: nonChampionRooms,
                        primaryPrioritizeChampion: primaryPrioritizeChampion,
                        beamPartitionIndex: beamPartIdx, beamPartitionStride: beamPartStride,
                        skipPrimarySeed: skipPrimarySeed, onWinningIncumbent: reportWin,
                        allowSuffixRepair: true,
                        claimSuffixRepair: count > 1 ? ClaimRepair : null,
                        sharedBestWinPyre: count > 1 ? GetBestWinPyre : null,
                        reportWinPyre: count > 1 ? ReportWinPyre : null,
                        explorationRoom: openingDeployment && count >= 3 ?
                            (source.Spawn.Train.Context?.Relics?.Any(RelicRandomSpellTargetsModel.IsOriginal) == true
                                ? branchRoom : options.PreferredDeploymentRoom) :
                            skipPrimarySeed && !exploreTerminalRoutes && options.SearchToBattleEnd &&
                            options.AllowShorterHorizon && source.Spawn.Turn > 0 ? branchRoom : (int?)null);
                }
                catch (Exception error) { errors[index] = error; }
                finally { thread.Priority = priority; }
            }

            // Only the background coordinator joins. The UI session polls its
            // task, cancels stale generations and never waits for these threads.
            Thread[]? helpers = count > 1 ? new Thread[count - 1] : null;
            if (helpers != null)
            {
                for (int i = 1; i < count; i++)
                {
                    int workerIndex = i;
                    var helper = new Thread(() => Run(workerIndex))
                    {
                        IsBackground = true,
                        Name = "Poju search worker " + workerIndex
                    };
                    helpers[i - 1] = helper;
                    helper.Start();
                }
            }
            try { Run(0); }
            finally
            {
                if (helpers != null)
                    for (int i = 0; i < helpers.Length; i++)
                        helpers[i].Join();
            }
            Exception[] failures = errors.Where(error => error != null).Cast<Exception>().ToArray();
            if (failures.Length > 0) throw new AggregateException("Background battle search failed.", failures);
            BattlePlanResult best = SelectBest(formation == null ? results : results.Append(formation).ToArray());
            double? policyBaseline = best.UsedShorterHorizon ? null :
                best.PolicyBaselineScore ?? results
                    .Where(result => result.PolicyBaselineScore.HasValue && best.Score <= result.PolicyBaselineScore.Value)
                    .Select(result => result.PolicyBaselineScore).Min();
            return new BattlePlanResult(best.State, best.Outcome, best.Steps, best.Score, best.TurnsCompleted,
                formationNodes + results.Sum(result => result.ExpandedNodes), results.Sum(result => result.DuplicateStates),
                results.Sum(result => result.BeamPruned), watch.Elapsed,
                results.Any(result => result.TimedOut), cancellationToken.IsCancellationRequested || results.Any(result => result.Cancelled),
                results.Any(result => result.ReachedNodeLimit), results.Any(result => result.ReachedActionLimit),
                best.CompletedHorizon, results.SelectMany(result => result.UnsupportedAttempts)
                    .GroupBy(attempt => attempt.Reason, StringComparer.Ordinal).Select(group => group.First()).ToArray(),
                policyBaseline, best.RequestedTurns, best.UsedShorterHorizon, best.SearchedToBattleEnd,
                results.Any(result => result.ReachedStepLimit), best.MaxSteps,
                results.SelectMany(result => result.WorkerThreadIds).Distinct().ToArray(),
                BattleSearchMetrics.Sum(results.Select(result => result.SearchMetrics)),
                results.Any(result => result.StoppedEarly), earlyStop?.PyreHealthUpperBound,
                results.Sum(result => result.BeamExpandedNodes), results.Sum(result => result.DefeatedWitnesses));
        }

        internal static BattlePlanResult ExploreTerminalRoutes(BattleTurnState source, BattlePlannerOptions options,
            BattleEarlyStop? earlyStop, CancellationToken cancellationToken)
        {
            ExactBattleResult exact = ExactBattleSolver.MinimizeCore(source, null,
                new ExactBattleOptions(options.MaxNodes, options.TimeLimit), cancellationToken,
                maxSteps: options.MaxSteps, maxActionsPerTurn: options.MaxActionsPerTurn, earlyStop: earlyStop,
                useAdvisorOrdering: true, preferCompletedPrefixOnCutoff: options.AllowShorterHorizon);
            bool complete = exact.Outcome is RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate;
            // The exact search retains the last completed turn at a cutoff.
            bool shorter = options.AllowShorterHorizon && !exact.Cancelled && exact.Outcome == RoomOutcome.Exchanged &&
                (exact.TimedOut || exact.ReachedNodeLimit || exact.ReachedStepLimit) && exact.Steps.LastOrDefault()?.IsEndTurn == true;
            bool hasForecast = complete || shorter;
            return new BattlePlanResult(hasForecast ? exact.State : source, hasForecast ? exact.Outcome : RoomOutcome.Exchanged,
                hasForecast ? exact.Steps : Array.Empty<BattleSearchStep>(),
                hasForecast ? exact.Score : BattlePlanner.Evaluate(source, RoomOutcome.Exchanged),
                hasForecast ? exact.Steps.Count(step => step.IsEndTurn) : 0, exact.ExpandedNodes, exact.DuplicateStates,
                0, exact.Elapsed, exact.TimedOut, exact.Cancelled, exact.ReachedNodeLimit, exact.ReachedActionLimit, complete,
                exact.UnsupportedAttempts, null, requestedTurns: options.MaxSteps + 1, usedShorterHorizon: shorter, searchedToBattleEnd: true,
                stepLimit: exact.ReachedStepLimit, maxSteps: options.MaxSteps, searchMetrics: exact.SearchMetrics,
                stoppedEarly: exact.StoppedEarly, pyreHealthUpperBound: earlyStop?.PyreHealthUpperBound);
        }

        internal static BattlePlanResult SelectBest(IEnumerable<BattlePlanResult> results) =>
            results.OrderByDescending(result => result.CompletedHorizon || result.UsedShorterHorizon)
                // A terminal win is comparable by Pyre health. Partial whole-
                // battle forecasts must first see equally far: an earlier state
                // has not paid damage from later waves yet. Match PlanCore's
                // completed-prefix ordering without favoring a known defeat.
                .ThenBy(result => result.Outcome == RoomOutcome.BattleWon ? 0 :
                    result.Outcome is RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate or RoomOutcome.Unsupported ? 2 : 1)
                .ThenByDescending(result => result.SearchedToBattleEnd &&
                    result.Outcome is not (RoomOutcome.BattleWon or RoomOutcome.PlayerDefeated or RoomOutcome.Stalemate or RoomOutcome.Unsupported)
                        ? result.TurnsCompleted : 0)
                .ThenBy(result => result.Score).ThenBy(result => BattlePlanner.PositionCost(result.State, result.Outcome))
                .ThenByDescending(result => result.TurnsCompleted).ThenBy(result => result.Steps.Count).First();
    }
}
