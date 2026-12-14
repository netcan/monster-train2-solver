using MonsterTrain2Poju.Fixtures;
using MonsterTrain2Poju.Model;

internal static class CorrupterTacticalChecks
{
    internal static void Run(FixtureValue fixture, BattleTurnState deployment)
    {
        // A recorded witness tests replay and two local decisions, not automatic discovery.
        int checkedChoices = 0;
        foreach (string name in new[] { "Victory", "Entry", "Exit" })
        {
            var state = deployment;
            var outcome = RoomOutcome.Exchanged;
            foreach (var step in fixture.GetProperty(name).Deserialize<BattleSearchStep[]>()!)
            {
                if (step.IsEndTurn)
                {
                    var end = BattleTurnModel.EndTurn(state, step.RelentlessDecisions);
                    state = end.State ?? throw new InvalidOperationException(end.UnsupportedReason);
                    outcome = end.Outcome;
                    continue;
                }
                if (name == "Victory" && (state.Spawn.Turn == 7 && step.Action!.CardInstanceId == 32 ||
                    state.Spawn.Turn == 8 && step.Action!.CardInstanceId == 27))
                {
                    var pick = BattleTacticalPolicy.Choose(state, out _)?.Action;
                    if (pick == null || pick.CardInstanceId != step.Action.CardInstanceId ||
                        pick.TargetUnitId != step.Action.TargetUnitId || pick.ActivatorUnitId != step.Action.ActivatorUnitId)
                        throw new InvalidOperationException($"Unexpected reform or burnout target on turn {state.Spawn.Turn}.");
                    checkedChoices++;
                }
                var play = BattleActionModel.PlayCard(state, step.Action!);
                state = play.State ?? throw new InvalidOperationException(play.Reason);
                outcome = play.Outcome;
            }
            if (name == "Victory")
            {
                var pyre = state.Spawn.Train.Rooms.SelectMany(r => r.Units).Single(u => u.IsPyre);
                if (checkedChoices != 2 || outcome != RoomOutcome.BattleWon || state.Spawn.Turn != 11 || pyre.Health != 24)
                    throw new InvalidOperationException($"Corrupter replay changed: {outcome} T{state.Spawn.Turn} Pyre {pyre.Health}.");
            }
            else
            {
                var movement = BattleTurnModel.EndTurn(state);
                if (!movement.Supported || movement.Outcome != RoomOutcome.Exchanged || movement.State!.Spawn.Turn != (name == "Entry" ? 7 : 8))
                    throw new InvalidOperationException($"Zone of Silence {name} failed: {movement.UnsupportedReason}");
            }
        }
        Console.WriteLine("CORRUPTER-TACTICS PASS: reform, burnout host, Zone of Silence entry/exit, T11 Pyre 24.");
    }
}
