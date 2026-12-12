using System.Text.Json;
using MonsterTrain2Poju.Model;

internal static class SearchPruningChecks
{
    internal static void Run(string[] paths, bool comparePlans = true)
    {
        BattleTurnState? opening = null;
        foreach (string path in paths)
        {
            using var fixture = ModelJson.ReadFixture(path);
            BattleTurnState root = fixture.RootElement.GetProperty("Root").Deserialize<BattleTurnState>()!;
            if (root.Spawn.Turn == 0) opening = root;
            using var keys = new BattleStateKeys();
            string parent = keys.Key(root);
            string serializedParent = JsonSerializer.Serialize(root);
            var workspace = new BattleSearchWorkspace();
            var expected = BattleActionModel.EnumerateActions(root);
            var actual = workspace.Enumerate(root);
            Require(expected.SupportedCandidates.Count == actual.SupportedCandidates.Count &&
                JsonSerializer.Serialize(expected.UnsupportedAttempts) == JsonSerializer.Serialize(actual.UnsupportedAttempts),
                "Filtering changed the legal frontier or unsupported diagnostics: " + path);
            for (int index = 0; index < expected.SupportedCandidates.Count; index++)
            {
                var left = expected.SupportedCandidates[index]; var right = actual.SupportedCandidates[index];
                Require(JsonSerializer.Serialize(left.Action) == JsonSerializer.Serialize(right.Action) &&
                    left.Result.Outcome == right.Result.Outcome && keys.Key(left.Result.State!) == keys.Key(right.Result.State!),
                    "Filtering changed candidate order, full state or RNG: " + path);
            }
            Require(ReferenceEquals(actual, workspace.Enumerate(root)), "Repeated enumeration was simulated again.");
            if (actual.SupportedCandidates.Count > 0)
            {
                var action = actual.SupportedCandidates[0].Action;
                int before = workspace.Metrics.SimulatedCandidates;
                Require(ReferenceEquals(workspace.Play(root, action), actual.SupportedCandidates[0].Result) &&
                    workspace.Metrics.SimulatedCandidates == before, "Tactical/frontier action was simulated twice.");
                var clone = JsonSerializer.Deserialize<BattleTurnState>(JsonSerializer.Serialize(root), ModelJson.Options)!;
                workspace.Play(clone, action);
                Require(workspace.Metrics.SimulatedCandidates == before + 1, "Distinct state references shared an unchecked transition.");
                // Complex choice payloads cannot alias an otherwise equal simple input.
                var complex = new PlayCardAction(action.CardInstanceId, action.RoomIndex, action.PlayerPosition, action.TargetUnitId,
                    recursionSelections: new[] { new CardRecursionSelection(99, new[] { 1 }) });
                workspace.Play(root, complex); workspace.Play(root, complex);
                Require(workspace.Metrics.SimulatedCandidates == before + 3, "Complex choices entered the incomplete simple-input cache.");
                foreach (var changed in new[] {
                    new PlayCardAction(action.CardInstanceId, action.RoomIndex, action.PlayerPosition, action.TargetUnitId, targetSpawnPointIndex: 0),
                    new PlayCardAction(action.CardInstanceId, action.RoomIndex, action.PlayerPosition, action.TargetUnitId, activatorRoomIndex: 0) })
                {
                    var plain = BattleActionModel.PlayCard(root, changed); var cached = workspace.Play(root, changed);
                    Require(plain.Rejection == cached.Rejection && plain.Reason == cached.Reason &&
                        (plain.State == null ? cached.State == null : keys.Key(plain.State) == keys.Key(cached.State!)),
                        "Activator-room or spawn-point inputs collided.");
                }
            }
            var ended = workspace.EndTurn(root);
            Require(ReferenceEquals(ended, workspace.EndTurn(root)) && workspace.Metrics.CachedEndTurns == 1 &&
                keys.Key(root) == parent && JsonSerializer.Serialize(root) == serializedParent,
                "EndTurn cache missed or changed native parent/RNG.");
            int beforePolicies = workspace.Metrics.CachedPolicies;
            var tacticalFirst = workspace.Choose(root, out _, 2);
            var tacticalSecond = workspace.Choose(root, out _, 2);
            var fixedFirst = workspace.ChoosePolicy(root, out _);
            var fixedSecond = workspace.ChoosePolicy(root, out _);
            Require(ReferenceEquals(tacticalFirst, tacticalSecond) && ReferenceEquals(fixedFirst, fixedSecond) &&
                workspace.Metrics.CachedPolicies == beforePolicies + 2,
                "Policy cache missed on repeated queries for the same immutable state.");
            var metrics = workspace.Metrics;
            Require(metrics.CandidateRequests == metrics.SimulatedCandidates + metrics.CachedCandidates + metrics.PrefilteredCandidates,
                "Candidate metrics do not account for all requested transitions.");
            Console.WriteLine($"SEARCH-FRONTIER PASS {Path.GetFileName(path)} legal={actual.SupportedCandidates.Count} simulated={metrics.SimulatedCandidates} cached={metrics.CachedCandidates} filtered={metrics.PrefilteredCandidates} fullStateRngEqual=true");
        }
        if (!comparePlans) return;
        Require(opening != null, "Missing real playable opening for controlled search comparison.");
        string openingJson = JsonSerializer.Serialize(opening);
        using var searchKeys = new BattleStateKeys();
        var options = new BattlePlannerOptions(128, beamWidth: 8, timeLimit: TimeSpan.FromSeconds(60),
            useTacticalSeed: true, allowShorterHorizon: true, searchToBattleEnd: true);
        // Fixed logical node budget and alternating order separate saved work
        // from merely exploring fewer branches or warming up the runtime.
        var results = new List<(bool Optimized, BattlePlanResult Plan)>();
        foreach (bool optimized in new[] { false, true, true, false })
        {
            var plan = BattlePlanner.PlanCore(opening!, searchKeys.Key, options, null, default, optimized);
            Require(!plan.TimedOut && plan.ExpandedNodes == options.MaxNodes, "Comparison did not finish its fixed node budget.");
            BattleAdviceSession.Verify(opening!, plan);
            if (results.Count > 0)
                Require(plan.Score == results[0].Plan.Score && plan.Outcome == results[0].Plan.Outcome &&
                    searchKeys.Key(plan.State) == searchKeys.Key(results[0].Plan.State) &&
                    JsonSerializer.Serialize(plan.Steps) == JsonSerializer.Serialize(results[0].Plan.Steps),
                    "Memoization changed the fixed-budget recommendation, state or RNG.");
            results.Add((optimized, plan));
            var m = plan.SearchMetrics;
            Console.WriteLine($"SEARCH-AB optimized={optimized} elapsedMs={plan.Elapsed.TotalMilliseconds:F0} nodes={plan.ExpandedNodes} simulated={m.SimulatedCandidates} cached={m.CachedCandidates} filtered={m.PrefilteredCandidates} endTurns={m.SimulatedEndTurns} cachedEndTurns={m.CachedEndTurns} cachedPolicies={m.CachedPolicies} duplicates={plan.DuplicateStates} beamPruned={plan.BeamPruned}");
        }
        var baseline = results.First(x => !x.Optimized).Plan.SearchMetrics;
        var improved = results.First(x => x.Optimized).Plan.SearchMetrics;
        Require(JsonSerializer.Serialize(opening) == openingJson, "Controlled search comparison mutated the parent.");
        Require(improved.SimulatedCandidates < baseline.SimulatedCandidates && improved.SimulatedEndTurns < baseline.SimulatedEndTurns &&
            improved.PrefilteredCandidates > 0 && (improved.CachedCandidates > 0 || improved.CachedPolicies > 0),
            "Optimization did not eliminate real repeated/illegal work.");
        double oldMs = results.Where(x => !x.Optimized).Average(x => x.Plan.Elapsed.TotalMilliseconds);
        double newMs = results.Where(x => x.Optimized).Average(x => x.Plan.Elapsed.TotalMilliseconds);
        Console.WriteLine($"SEARCH-PRUNING PASS baselineMs={oldMs:F0} optimizedMs={newMs:F0} savedCandidates={baseline.SimulatedCandidates-improved.SimulatedCandidates} savedEndTurns={baseline.SimulatedEndTurns-improved.SimulatedEndTurns} identicalPlanStateRng=true");
    }

    internal static void TrainValidation(string path, int[] decisionIndexes)
    {
        using var fixture = ModelJson.ReadFixture(path);
        var decisions = fixture.RootElement.GetProperty("RollingDecisions");
        var options = new BattlePlannerOptions(32, beamWidth: 8, timeLimit: TimeSpan.FromSeconds(60),
            allowShorterHorizon: true, searchToBattleEnd: true);

        foreach (int index in decisionIndexes)
        {
            BattleTurnState root = decisions[index].GetProperty("Root").Deserialize<BattleTurnState>()!;
            CheckTrainValidationRejections(root);
            using var comparisonKeys = new BattleStateKeys();
            string rootKey = comparisonKeys.Key(root);
            var baseline = new List<(double Milliseconds, long Bytes, int Validations)>();
            var optimized = new List<(double Milliseconds, long Bytes, int Validations)>();
            BattlePlanResult? expected = null;

            // Warm the same paths, then alternate which variant runs first.
            bool[] cacheOrder = [false, true, false, true, true, false, false, true, true, false];
            for (int sample = 0; sample < cacheOrder.Length; sample++)
            {
                bool cache = cacheOrder[sample];
                using var keys = new BattleStateKeys();
                long before = GC.GetAllocatedBytesForCurrentThread();
                BattlePlanResult plan = BattlePlanner.PlanCore(root, keys.Key, options, null, default,
                    optimizeTransitions: true, cacheTrainValidation: cache);
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Require(!plan.TimedOut && plan.ExpandedNodes == options.MaxNodes,
                    "Train validation comparison did not finish its fixed node budget.");
                BattleAdviceSession.Verify(root, plan);
                if (expected != null)
                    Require(plan.Score == expected.Score && plan.Outcome == expected.Outcome &&
                        comparisonKeys.Key(plan.State) == comparisonKeys.Key(expected.State) &&
                        JsonSerializer.Serialize(plan.Steps) == JsonSerializer.Serialize(expected.Steps) &&
                        JsonSerializer.Serialize(plan.SearchMetrics) == JsonSerializer.Serialize(expected.SearchMetrics) &&
                        JsonSerializer.Serialize(plan.UnsupportedAttempts) == JsonSerializer.Serialize(expected.UnsupportedAttempts),
                        "Train validation caching changed plan, state, RNG, rejection or work counts.");
                expected ??= plan;

                if (sample >= 2)
                    (cache ? optimized : baseline).Add((plan.Elapsed.TotalMilliseconds, allocated, plan.SearchMetrics.TrainValidations));
            }

            using var finalKeys = new BattleStateKeys();
            Require(finalKeys.Key(root) == rootKey, "Train validation comparison mutated the root.");
            int baselineValidations = baseline.Select(item => item.Validations).Distinct().Single();
            int optimizedValidations = optimized.Select(item => item.Validations).Distinct().Single();
            Require(optimizedValidations > 0 && optimizedValidations < baselineValidations,
                "The original root did not exercise repeated train validation.");
            double Median(IEnumerable<double> values) => values.Order().Skip(1).Take(2).Average();
            Console.WriteLine($"SEARCH-TRAIN-VALIDATION PASS index={index} nodes={options.MaxNodes} " +
                $"validations={baselineValidations}->{optimizedValidations} " +
                $"medianMs={Median(baseline.Select(item => item.Milliseconds)):F1}->{Median(optimized.Select(item => item.Milliseconds)):F1} " +
                $"medianAllocatedBytes={Median(baseline.Select(item => (double)item.Bytes)):F0}->{Median(optimized.Select(item => (double)item.Bytes)):F0} " +
                "identicalPlanStateRng=true");
        }
    }

    private static void CheckTrainValidationRejections(BattleTurnState root)
    {
        EnemySpawnState spawn = root.Spawn;
        var train = new TrainCombatState([], [], spawn.Train.EnemySlotsPerRoom, spawn.Train.Context);
        var invalidSpawn = new EnemySpawnState(train, spawn.Waves, spawn.SelectedGroups, spawn.Phase, spawn.Looping,
            spawn.Rng, spawn.NextUnitId, spawn.Treasures, spawn.TreasuresRemaining, spawn.TreasureEnabled,
            spawn.FirstTreasureTurn, spawn.FirstTreasureRoom, spawn.Turn, spawn.ExternalInteractions);
        var invalid = new BattleTurnState(invalidSpawn, root.Energy, root.EnergyPerTurn, root.DrawPerTurn,
            root.ForgePoints, root.DragonsHoard, root.MoonPhase, root.RngStreams, root.OtherPiles,
            root.ExternalInteractions, root.PlayRules);

        var workspace = new BattleSearchWorkspace();
        var badDestination = new PlayCardAction(-1, 0, targetSpawnPointIndex: 0);
        BattleActionResult illegal = workspace.Play(invalid, badDestination);
        Require(illegal.Rejection == ActionRejection.Illegal && workspace.Metrics.TrainValidations == 0,
            "Train validation ran before the destination guard.");

        foreach (int cardId in new[] { -1, -2 })
        {
            var action = new PlayCardAction(cardId, 0);
            BattleActionResult expected = BattleActionModel.PlayCard(invalid, action);
            BattleActionResult actual = workspace.Play(invalid, action);
            Require(expected.Rejection == ActionRejection.Unsupported && expected.Reason == actual.Reason &&
                actual.Rejection == expected.Rejection && workspace.Metrics.TrainValidations == 1,
                "A cached train failure changed rejection order or repeated validation.");
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
