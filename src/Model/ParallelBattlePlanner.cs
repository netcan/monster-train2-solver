using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    // A small portfolio of independent, diversified searches. No Unity APIs,
    // mutable branch caches, transposition tables or RNG instances are shared.
    public static class ParallelBattlePlanner
    {
        public static BattlePlanResult Plan(BattleTurnState source, BattlePlannerOptions options,
            int maxWorkers = 2, CancellationToken cancellationToken = default)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (maxWorkers < 1 || maxWorkers > 2) throw new ArgumentOutOfRangeException(nameof(maxWorkers));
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
            // Once scheduled arrivals are exhausted, use the alternate worker to
            // reach terminal states before the beam ranks intermediate positions.
            bool exploreTerminalRoutes = count > 1 && options.SearchToBattleEnd && source.Spawn.Turn > 0 &&
                !source.Spawn.Looping && source.Spawn.Phase >= source.Spawn.Waves.Count && source.Spawn.QueuedOuterBoss == null &&
                source.Spawn.QueuedTrueFinalBoss == null;
            void Run(int index)
            {
                Thread thread = Thread.CurrentThread;
                ThreadPriority priority = thread.Priority;
                try
                {
                    thread.Priority = ThreadPriority.BelowNormal;
                    TimeSpan remaining = options.TimeLimit - watch.Elapsed;
                    var branchOptions = new BattlePlannerOptions(
                        options.MaxNodes / count + (index < options.MaxNodes % count ? 1 : 0),
                        options.MaxTurns, options.BeamWidth, options.MaxActionsPerTurn,
                        remaining > TimeSpan.Zero ? remaining : TimeSpan.FromTicks(1),
                        index == 0 || rooms.Length == 0 ? options.PreferredDeploymentRoom : rooms[0],
                        splitOpeningFloors || (index == 0 ? options.UseTacticalSeed : !options.UseTacticalSeed),
                        options.AllowShorterHorizon, options.SearchToBattleEnd, options.MaxSteps, earlyStop != null);
                    if (index == 1 && exploreTerminalRoutes)
                    {
                        results[index] = ExploreTerminalRoutes(source, branchOptions, earlyStop, cancellationToken);
                    }
                    else
                    {
                        using var keys = new BattleStateKeys();
                        bool tryBossTargetAlternate = index == 1 && !options.UseTacticalSeed &&
                            options.SearchToBattleEnd && options.AllowShorterHorizon && source.Spawn.Turn > 0 &&
                            !source.Spawn.Looping && source.Spawn.Waves.Count - source.Spawn.Phase is 1 or 2;
                        int[]? secondaryRooms = openingDeployment
                            ? (count == 1 ? deployableAlternates : index == 1 && deployableAlternates.Length > 1 ? deployableAlternates.Skip(1).ToArray() : null)
                            : null;
                        int[]? nonChampionRooms = !tryNonChampionOpening ? null : count == 1
                            ? deployableAlternates.Skip(1).Append(options.PreferredDeploymentRoom).Concat(deployableAlternates.Take(1)).ToArray()
                            : index == 0
                                ? deployableAlternates.Skip(1).Append(options.PreferredDeploymentRoom).ToArray()
                                : deployableAlternates.Take(1).ToArray();
                        results[index] = BattlePlanner.PlanCore(source, keys.Key, branchOptions, null, cancellationToken, true, earlyStop,
                            tryBossTargetAlternate: tryBossTargetAlternate, secondaryDeploymentRooms: secondaryRooms,
                            includeSharedBaselines: index == 0, nonChampionDeploymentRooms: nonChampionRooms);
                    }
                }
                catch (Exception error) { errors[index] = error; }
                finally { thread.Priority = priority; }
            }
            // Only the background coordinator joins. The UI session polls its
            // task, cancels stale generations and never waits for these threads.
            Thread? helper = null;
            if (count > 1)
            {
                helper = new Thread(() => Run(1)) { IsBackground = true, Name = "Poju search alternative" };
                helper.Start();
            }
            try { Run(0); }
            finally { helper?.Join(); }
            Exception[] failures = errors.Where(error => error != null).Cast<Exception>().ToArray();
            if (failures.Length > 0) throw new AggregateException("Background battle search failed.", failures);
            BattlePlanResult best = SelectBest(results);
            double? policyBaseline = best.UsedShorterHorizon ? null :
                best.PolicyBaselineScore ?? results
                    .Where(result => result.PolicyBaselineScore.HasValue && best.Score <= result.PolicyBaselineScore.Value)
                    .Select(result => result.PolicyBaselineScore).Min();
            return new BattlePlanResult(best.State, best.Outcome, best.Steps, best.Score, best.TurnsCompleted,
                results.Sum(result => result.ExpandedNodes), results.Sum(result => result.DuplicateStates),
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
                results.Sum(result => result.BeamExpandedNodes));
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

        internal static BattlePlanResult SelectBest(System.Collections.Generic.IEnumerable<BattlePlanResult> results) =>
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
