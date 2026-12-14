using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;

internal static class SavageryBirthChecks
{
    internal static void Run(FixtureValue fixture)
    {
        var root = fixture.GetProperty("Root").Deserialize<BattleTurnState>()!;
        using var keys = new BattleStateKeys();
        string original = keys.Key(root);
        static BattleTurnState Advance(BattleTurnState state)
        {
            var result = BattleTurnModel.EndTurn(state);
            return result.State ?? throw new InvalidOperationException(result.UnsupportedReason);
        }
        var born = Advance(root);
        var train = born.Spawn.Train;
        var context = train.Context!;
        var actors = train.Rooms.SelectMany(r => r.Units).Where(u => !u.IsPyre).ToArray();
        if (actors.Length != 5 || actors.Any(u => u.Status("muted")?.Stacks != 1) ||
            context.LifeLinks?.Actors.Count != 5 || !TrueFinalBossSpawningModel.SupportsRelics(context) ||
            context.Relics!.Count(r => r.IsCovenant == false) != 10 ||
            context.Relics.Single(r => r.AssetKey == "ChanceRetreatEnemiesOnSpawn")
                .AfterSpawnChanceRules![0].TriggeredInRooms!.Any(x => x))
            throw new InvalidOperationException("Wrong birth roster, silence or retreat state.");
        if (keys.Key(Advance(root)) != keys.Key(born) || Advance(Advance(born)).Spawn.Turn != 3)
            throw new InvalidOperationException("Non-deterministic birth or blocked frozen discard.");
        foreach (var effect in new[] { "UnknownSpawn", RelicSpawnSilenceModel.Effect, RelicAfterSpawnChanceStatusModel.Effect })
            if (!TrueFinalBossSpawningModel.UnsupportedRelic(new CombatRelicState("unknown", "unknown", [effect])))
                throw new InvalidOperationException("Unverified spawn payload accepted.");
        var deployments = BattleActionModel.EnumerateActions(root).SupportedCandidates
            .Select(c => c.Result.State!).Where(s => s.Spawn.Train.Rooms[0].Units.Any(u => !u.IsPyre))
            .DistinctBy(s => s.Spawn.Train.Rooms[0].Units.First(u => !u.IsPyre).AssetKey).ToArray();
        if (deployments.Length != 5) throw new InvalidOperationException("Missing starting deployment.");
        foreach (var deployed in deployments)
        {
            var first = Advance(deployed);
            if (Advance(first).Spawn.Turn != 2) throw new InvalidOperationException("Blocked first combat.");
        }
        // The greedy deployment adds unsupported equipment after five legal
        // summons. Losing the whole turn here used to publish four empty turns.
        foreach (var (budget, floor, minimumTurns) in new[] { (13, 2, 1), (44, 1, 6) })
        {
            var options = new BattlePlannerOptions(budget, 3, 8, timeLimit: TimeSpan.FromSeconds(60),
                preferredDeploymentRoom: floor, useTacticalSeed: true, allowShorterHorizon: true,
                searchToBattleEnd: true);
            var plan = BattlePlanner.Plan(root, keys.Key, options);
            if (plan.ExpandedNodes > budget || plan.TurnsCompleted < minimumTurns ||
                plan.Steps.TakeWhile(s => !s.IsEndTurn).Count() < 5 ||
                !plan.Steps.Last().IsEndTurn || plan.Outcome == RoomOutcome.PlayerDefeated)
                throw new InvalidOperationException($"Lost playable deployment under {budget} nodes.");
            BattleAdviceSession.Verify(root, plan);
        }
        if (keys.Key(root) != original) throw new InvalidOperationException("Mutated original snapshot.");
        Console.WriteLine("SAVAGERY-BIRTH PASS five linked bodies, five allied deployments and frozen discard.");
    }
}
