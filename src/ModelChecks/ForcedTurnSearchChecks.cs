using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;
using MonsterTrain2Poju.Probe;

internal static class ForcedTurnSearchChecks
{
    internal static void Run(FixtureValue fixture)
    {
        var root = fixture.GetProperty("Root").Deserialize<BattleTurnState>()!;
        var steps = fixture.GetProperty("Steps").Deserialize<BattleSearchStep[]>()!;
        using var keys = new BattleStateKeys();
        string original = keys.Key(root);
        if (BattleActionModel.EnumerateActions(root).SupportedActions.Count != 0)
            throw new InvalidOperationException("Expected a forced EndTurn.");
        var opts = new BattlePlannerOptions(40, 3, 8, timeLimit: TimeSpan.FromSeconds(60),
            searchToBattleEnd: true, allowShorterHorizon: true);
        for (int i = 0; i < 3; i++)
        {
            var result = BattlePlanner.PlanCore(root, keys.Key, opts, null, default, true,
                includeSharedBaselines: false, beamPartitionIndex: i, beamPartitionStride: 3,
                skipPrimarySeed: true, allowSuffixRepair: false);
            if (result.BeamExpandedNodes < 2 || result.ExpandedNodes > opts.MaxNodes ||
                result.TurnsCompleted < 2 || !result.Steps[0].IsEndTurn)
                throw new InvalidOperationException($"Worker {i} did not explore beyond the forced turn.");
            BattleAdviceSession.Verify(root, result);
        }
        var prefix = steps.Take(Array.FindLastIndex(steps[..^1], step => step.IsEndTurn) + 1).ToArray();
        var before = BattlePlannerChecks.Replay(root, prefix, out var outcome);
        string text = AdvisorForecastPresentation.Describe(outcome, before.Spawn.Turn - root.Spawn.Turn,
            43, before.Spawn.Train.Rooms.SelectMany(r => r.Units).Single(u => u.IsPyre).Health, before);
        var end = BattlePlannerChecks.Replay(before, steps.Skip(prefix.Length).ToArray(), out var final);
        if (!text.Contains("Boss 剩 914 血") || !text.Contains("整场战损尚未确定") ||
            final != RoomOutcome.PlayerDefeated || keys.Key(root) != original ||
            AdvisorForecastPresentation.Describe(final, 5, 43, 0, end).Contains("未结束"))
            throw new InvalidOperationException("The pre-boss forecast must remain distinct from the terminal loss.");
        Console.WriteLine("FORCED-TURN PASS three partitions, verified continuations and boss forecast boundary.");
    }
}
