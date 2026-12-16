using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    internal static class UndoAdviceReplay
    {
        // Undo can rebuild the entire instance registry. Old steps are only proposals:
        // resolve them against the new state and construct a fresh proof of victory.
        internal static VerifiedAdviceContinuation? TryRestore(BattleAdvice saved, BattleTurnState root,
            string key, CancellationToken token)
        {
            var expected = saved.Root;
            if (saved.Continuation?.IsWinning != true || expected.Spawn.Turn != root.Spawn.Turn ||
                expected.Energy != root.Energy || expected.Spawn.Train.Context == null ||
                root.Spawn.Train.Context == null || !expected.Spawn.Train.Context.Cards.Hand.Select(c => c.DataId)
                    .SequenceEqual(root.Spawn.Train.Context.Cards.Hand.Select(c => c.DataId))) return null;
            var actual = root;
            var steps = new List<BattleSearchStep>();
            var outcome = RoomOutcome.Exchanged;
            foreach (var step in saved.Plan.Steps)
            {
                token.ThrowIfCancellationRequested();
                if (outcome != RoomOutcome.Exchanged) return null;
                if (step.IsEndTurn)
                {
                    var oldEnd = BattleTurnModel.EndTurn(expected, step.RelentlessDecisions);
                    var end = BattleTurnModel.EndTurn(actual, step.RelentlessDecisions);
                    if (!oldEnd.Supported || !end.Supported) return null;
                    expected = oldEnd.State!;
                    actual = end.State!;
                    outcome = end.Outcome;
                    steps.Add(step);
                    continue;
                }
                if (step.Action is not { ActivatorUnitId: 0, Operation: null, RecursionSelections.Count: 0,
                    SummonSelections.Count: 0 } action) return null;
                var oldHand = expected.Spawn.Train.Context!.Cards.Hand;
                var hand = actual.Spawn.Train.Context!.Cards.Hand;
                int index = 0;
                while (index < oldHand.Count && oldHand[index].InstanceId != action.CardInstanceId) index++;
                if (index >= oldHand.Count || index >= hand.Count || oldHand[index].DataId != hand[index].DataId) return null;
                int target = action.TargetUnitId;
                if (target > 0)
                {
                    var room = expected.Spawn.Train.Rooms.FirstOrDefault(r => r.Units.Any(u => u.Id == target));
                    var current = actual.Spawn.Train.Rooms.FirstOrDefault(r => r.RoomIndex == room?.RoomIndex);
                    if (room == null || current == null) return null;
                    var unit = room.Units.First(u => u.Id == target);
                    int slot = room.Units.TakeWhile(u => u.Id != target).Count(u => u.Team == unit.Team);
                    var mapped = current.Units.Where(u => u.Team == unit.Team).ElementAtOrDefault(slot);
                    if (mapped == null || mapped.AssetKey != unit.AssetKey) return null;
                    target = mapped.Id;
                }
                var play = new PlayCardAction(hand[index].InstanceId, action.RoomIndex, action.PlayerPosition,
                    target, targetSpawnPointIndex: action.TargetSpawnPointIndex, mixSelections: action.MixSelections);
                var oldNext = BattleActionModel.PlayCard(expected, action);
                var next = BattleActionModel.PlayCard(actual, play);
                if (!oldNext.Supported || !next.Supported) return null;
                expected = oldNext.State!;
                actual = next.State!;
                outcome = next.Outcome;
                steps.Add(new BattleSearchStep(play, false, step.RelentlessDecisions));
            }
            if (outcome != RoomOutcome.BattleWon) return null;
            var plan = new BattlePlanResult(actual, outcome, steps, BattlePlanner.Evaluate(actual, outcome),
                steps.Count(s => s.IsEndTurn), 0, 0, 0, TimeSpan.Zero, false, false, false, false, true,
                Array.Empty<UnsupportedActionAttempt>(), null, requestedTurns: saved.Plan.RequestedTurns,
                searchedToBattleEnd: true, maxSteps: saved.Plan.MaxSteps);
            return BattleAdviceSession.VerifyAndRetain(root, plan, true, token, key);
        }
    }
}
