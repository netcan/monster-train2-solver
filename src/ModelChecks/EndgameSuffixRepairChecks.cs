using System.Text.Json;
using System.Text.Json.Nodes;
using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;

internal static class EndgameSuffixRepairChecks
{
    internal static void Run(FixtureValue bossFixture, FixtureValue lossFixture)
    {
        BattleTurnState bossRoot = bossFixture.GetProperty("PlannerRuns").EnumerateArray().Single()
            .GetProperty("Root").Deserialize<BattleTurnState>()!;
        BattleTurnState lossRoot = lossFixture.GetProperty("RollingDecisions").EnumerateArray().ToArray()[^3]
            .GetProperty("Root").Deserialize<BattleTurnState>()!;
        using var keys = new BattleStateKeys();
        string originalBossKey = keys.Key(bossRoot);
        string originalLossKey = keys.Key(lossRoot);

        // 1. Direct non-negative Pyre damage (e.g. Covenant 5+ Vengeful Shards) must keep
        // BattleEarlyStop active, while negative damage and unknown direct Pyre operations
        // must still conservatively decline the upper bound.
        BattleTurnState withVengefulShard = AddCardEffect(bossRoot,
            new CardActionEffect("Damage", "Pyre", 1, false, true, []));
        BattleEarlyStop? c5Bound = BattleEarlyStop.Create(withVengefulShard, CancellationToken.None);
        Require(c5Bound != null && c5Bound.PyreHealthUpperBound == Health(withVengefulShard),
            "Non-negative direct Pyre damage unexpectedly disabled BattleEarlyStop.");

        BattleTurnState withNegativeDamage = AddCardEffect(bossRoot,
            new CardActionEffect("Damage", "Pyre", -1, false, true, []));
        Require(BattleEarlyStop.Create(withNegativeDamage, CancellationToken.None) == null,
            "Negative Pyre damage must conservatively decline BattleEarlyStop.");

        BattleTurnState withUnknownPyreAction = AddCardEffect(bossRoot,
            new CardActionEffect("AddStatus", "Pyre", 1, false, true, []));
        Require(BattleEarlyStop.Create(withUnknownPyreAction, CancellationToken.None) == null,
            "Unknown direct Pyre operation must conservatively decline BattleEarlyStop.");

        // 2. Verify suffix repair executes cleanly when a whole-battle rollout takes late Pyre
        // damage (lossRoot), respects node/step limits, and passes independent verification/replay.
        int repairClaims = 0;
        var seenClaims = new HashSet<string>(StringComparer.Ordinal);
        var lossOptions = new BattlePlannerOptions(192, 3, 8, timeLimit: TimeSpan.FromSeconds(10),
            preferredDeploymentRoom: 2, allowShorterHorizon: true, searchToBattleEnd: true,
            maxSteps: 128, stopAtBestPyreHealth: true);
        BattlePlanResult repairedLoss = BattlePlanner.PlanCore(lossRoot, keys.Key, lossOptions, null,
            CancellationToken.None, optimizeTransitions: true,
            allowSuffixRepair: true,
            claimSuffixRepair: key =>
            {
                if (!seenClaims.Add(key)) return false;
                repairClaims++;
                return true;
            });
        Require(repairedLoss.Outcome == RoomOutcome.BattleWon &&
            repairedLoss.ExpandedNodes <= lossOptions.MaxNodes &&
            repairedLoss.Steps.Count <= lossOptions.MaxSteps &&
            repairClaims > 0,
            $"Endgame suffix repair did not execute cleanly on late-damage fixture: outcome={repairedLoss.Outcome} nodes={repairedLoss.ExpandedNodes}/{lossOptions.MaxNodes} claims={repairClaims}");
        BattleAdviceSession.Verify(lossRoot, repairedLoss);
        BattleTurnState lossReplay = BattlePlannerChecks.Replay(lossRoot, repairedLoss.Steps, out RoomOutcome lossOutcome);
        Require(lossOutcome == repairedLoss.Outcome && keys.Key(lossReplay) == keys.Key(repairedLoss.State) &&
            keys.Key(lossRoot) == originalLossKey,
            "Repaired late-damage plan failed exact full-state/RNG replay.");

        // 3. Guard checks: suffix repair must stay disabled for tiny node budgets (<64),
        // fixed-horizon searches (SearchToBattleEnd=false), custom evaluators, and cancellation.
        int guardedClaims = 0;
        BattlePlanner.PlanCore(lossRoot, keys.Key,
            new BattlePlannerOptions(32, 3, 8, timeLimit: TimeSpan.FromSeconds(5), searchToBattleEnd: true),
            null, CancellationToken.None, true, allowSuffixRepair: true,
            claimSuffixRepair: _ => { guardedClaims++; return true; });
        BattlePlanner.PlanCore(lossRoot, keys.Key,
            new BattlePlannerOptions(128, 2, 8, timeLimit: TimeSpan.FromSeconds(5), searchToBattleEnd: false),
            null, CancellationToken.None, true, allowSuffixRepair: true,
            claimSuffixRepair: _ => { guardedClaims++; return true; });
        BattlePlanner.PlanCore(lossRoot, keys.Key,
            new BattlePlannerOptions(128, 3, 8, timeLimit: TimeSpan.FromSeconds(5), searchToBattleEnd: true),
            (_, _) => 0, CancellationToken.None, true, allowSuffixRepair: true,
            claimSuffixRepair: _ => { guardedClaims++; return true; });
        BattlePlanResult cancelled = BattlePlanner.PlanCore(lossRoot, keys.Key, lossOptions, null,
            new CancellationToken(true), true, allowSuffixRepair: true,
            claimSuffixRepair: _ => { guardedClaims++; return true; });
        Require(guardedClaims == 0 && cancelled.Cancelled && cancelled.ExpandedNodes == 0,
            $"Suffix repair bypassed a safety guard: guardedClaims={guardedClaims} cancelled={cancelled.Cancelled}");

        // 4. Multi-worker (6w) whole-battle search with cross-worker repair dedup + C5+ EarlyStop
        // finds a verified winning plan and preserves exact replay parity.
        var multiOptions = new BattlePlannerOptions(1536, 3, 8, timeLimit: TimeSpan.FromSeconds(8),
            preferredDeploymentRoom: 2, allowShorterHorizon: true, searchToBattleEnd: true,
            maxSteps: 256, stopAtBestPyreHealth: true);
        BattlePlanResult parallel = ParallelBattlePlanner.Plan(withVengefulShard, multiOptions, maxWorkers: 6);
        Require(parallel.Outcome == RoomOutcome.BattleWon &&
            parallel.ExpandedNodes <= multiOptions.MaxNodes &&
            parallel.Steps.Count <= multiOptions.MaxSteps &&
            parallel.PyreHealthUpperBound == Health(withVengefulShard),
            $"6-worker C5+ search failed: outcome={parallel.Outcome} nodes={parallel.ExpandedNodes} bound={parallel.PyreHealthUpperBound}");
        BattleAdviceSession.Verify(withVengefulShard, parallel);
        BattleTurnState parallelReplay = BattlePlannerChecks.Replay(withVengefulShard, parallel.Steps, out RoomOutcome parallelOutcome);
        Require(parallelOutcome == parallel.Outcome && keys.Key(parallelReplay) == keys.Key(parallel.State) &&
            keys.Key(bossRoot) == originalBossKey,
            "6-worker C5+ plan failed exact replay or mutated source.");

        Console.WriteLine($"SUFFIX-REPAIR PASS claims={repairClaims} lossPyre={Health(lossRoot)}->{Health(repairedLoss.State)} " +
            $"c5Bound={c5Bound!.PyreHealthUpperBound} parallelWorkers={parallel.SearchWorkers} " +
            $"parallelPyre={Health(withVengefulShard)}->{Health(parallel.State)} steps={parallel.Steps.Count} early={parallel.StoppedEarly}");
    }

    private static BattleTurnState AddCardEffect(BattleTurnState source, CardActionEffect effect)
    {
        JsonNode root = JsonSerializer.SerializeToNode(source, ModelJson.Options)!;
        root["PlayRules"]!["Cards"]!.AsArray().Add(JsonSerializer.SerializeToNode(
            new CardPlayRule("suffix-repair-pyre-control", "control", 1, "Spell", "Discard",
                null, [], effects: [effect]), ModelJson.Options));
        return root.Deserialize<BattleTurnState>(ModelJson.Options)!;
    }

    private static int Health(BattleTurnState state) => state.Spawn.Train.Rooms.SelectMany(room => room.Units)
        .Where(unit => unit.IsPyre).Select(unit => unit.Health).FirstOrDefault();
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
