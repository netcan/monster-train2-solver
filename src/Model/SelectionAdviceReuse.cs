using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    // Browsing a floor is not a gameplay input. Keep costs, histories, existing
    // preview identities and RNG keyed; prove any captured selection callbacks
    // through the model. A retained line must still reproduce its complete
    // outcome from the newly captured live root.
    internal static class SelectionAdviceReuse
    {
        // UI-owned ordered history since the last accepted publication. Roots
        // are detached immutable checkpoints; a worker receives its own array.
        internal sealed class Observation
        {
            internal readonly int Room;
            internal readonly BattleTurnState? Root;
            internal Observation(int room) { Room = room; }
            internal Observation(BattleTurnState root) { Room = -1; Root = root; }
        }

        // One cache belongs to one verified suffix and is only accessed by its
        // session worker. Every root field, including the allocator, is keyed:
        // a different allocator may change the strict replayed final snapshot.
        internal sealed class Result
        {
            internal readonly BattlePlanResult Plan;
            internal readonly VerifiedAdviceContinuation? Proof;
            internal Result(BattlePlanResult plan, VerifiedAdviceContinuation? proof)
            { Plan = plan; Proof = proof; }
        }

        internal static bool SameBattle(BattleTurnState left, BattleTurnState right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (!FastSameBattleEligible(left, right)) return false;
            using var keys = new BattleStateKeys(true, ignoreRoomSelection: true);
            if (keys.Key(left) == keys.Key(right)) return true;
            if (AbilityCacheAdviceReuse.Matches(left, right, keys)) return true;
            if (left.SelectedRoom < 0 || right.SelectedRoom < 0 || left.SelectedRoom == right.SelectedRoom)
                return false;
            // Native selection callbacks update Conduit/room spell upgrades and
            // their private trackers. Prove that complete transition instead of
            // ignoring these gameplay fields or treating them as a new input.
            BattleTurnResult selected = BattleTurnModel.SelectRoom(left, right.SelectedRoom);
            if (!selected.Supported) return false;
            using var selectedKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            return selectedKeys.Key(selected.State!) == selectedKeys.Key(right);
        }

        private static bool FastSameBattleEligible(BattleTurnState left, BattleTurnState right)
        {
            if (left.Spawn.Turn != right.Spawn.Turn || left.Energy != right.Energy ||
                left.ForgePoints != right.ForgePoints || left.DragonsHoard != right.DragonsHoard ||
                left.MoonPhase != right.MoonPhase || left.Spawn.Train.Rooms.Count != right.Spawn.Train.Rooms.Count)
                return false;
            CombatContext? lc = left.Spawn.Train.Context, rc = right.Spawn.Train.Context;
            if ((lc == null) != (rc == null)) return false;
            if (lc != null && (lc.Cards.Hand.Count != rc!.Cards.Hand.Count ||
                lc.Cards.Draw.Count != rc.Cards.Draw.Count ||
                lc.Cards.Discard.Count != rc.Cards.Discard.Count ||
                lc.Gold != rc.Gold))
                return false;
            var lr = left.Spawn.Train.Rooms;
            var rr = right.Spawn.Train.Rooms;
            for (int r = 0; r < lr.Count; r++)
            {
                var lu = lr[r].Units;
                var ru = rr[r].Units;
                if (lr[r].RoomIndex != rr[r].RoomIndex || lu.Count != ru.Count) return false;
                for (int u = 0; u < lu.Count; u++)
                    if (lu[u].Id != ru[u].Id || lu[u].Health != ru[u].Health) return false;
            }
            return true;
        }

        internal static bool TryRebase(BattleAdvice advice, BattleTurnState root, bool retainPlans,
            CancellationToken token, out BattlePlanResult plan, out VerifiedAdviceContinuation? proof,
            string? verifiedRootKey = null, string? targetCoreLib = null, bool assumedSameBattle = false,
            Action<string>? onFinalStateKey = null)
        {
            plan = advice.Plan; proof = null;
            // The session verifies the captured root key and publishes the
            // candidate with its verified key. Other callers hash both roots here.
            using var selectionKeys = verifiedRootKey == null ? new BattleStateKeys(false, false, targetCoreLib: targetCoreLib) : null;
            string key = verifiedRootKey ?? selectionKeys!.Key(root);
            if (advice.SelectionCache.TryGetValue(key, out Result? cached))
            { plan = Reused(cached.Plan, cached.Plan.State); proof = cached.Proof; return true; }
            string originalKey = selectionKeys == null ? advice.RootKey : selectionKeys.Key(advice.Root);
            advice.SelectionCache[originalKey] = new Result(advice.Plan, advice.Continuation);
            if (key == originalKey)
            { plan = Reused(advice.Plan, advice.Plan.State); proof = advice.Continuation; return true; }
            if (!assumedSameBattle && !SameBattle(advice.Root, root)) return false;
            return Replay(advice.Plan, root, retainPlans, token, out plan, out proof,
                advice.Continuation, advice.SelectionCache, key, targetCoreLib, key, onFinalStateKey);
        }

        internal static BattlePlanResult CloneReused(BattlePlanResult plan) => Reused(plan, plan.State);

        // A normalized prefix can identify the same gameplay after extra native
        // previews. Replay from the observed allocator to publish an exact state.
        internal static VerifiedAdviceContinuation? ReplayMatched(VerifiedAdviceContinuation matched, BattleTurnState root,
            CancellationToken token, string? targetCoreLib = null, string? verifiedRootKey = null,
            Action<string>? onFinalStateKey = null) =>
            Replay(matched.Remaining(), root, true, token, out _, out var proof, matched,
                targetCoreLib: targetCoreLib, verifiedRootKey: verifiedRootKey, onFinalStateKey: onFinalStateKey) ? proof : null;

        // Called after an actual input, never by a floor-view event. Reproduce
        // every recorded native selection callback before matching the next
        // complete decision/RNG against the original line's prefixes.
        internal static VerifiedAdviceContinuation? MatchAfterObservations(BattleAdvice advice, IReadOnlyList<Observation> observations,
            BattleTurnState actual, CancellationToken token, string? targetCoreLib = null, string? verifiedRootKey = null,
            Action<string>? onFinalStateKey = null)
        {
            // Native automatic focus can omit the preview refresh. Try that
            // alternate transition only when a recorded view change could
            // have run the refresh.
            return MatchAfterObservations(advice, observations, actual, token, refreshPreview: true, targetCoreLib, verifiedRootKey, onFinalStateKey) ??
                (observations.Any(observation => observation.Root == null)
                    ? MatchAfterObservations(advice, observations, actual, token, refreshPreview: false, targetCoreLib, verifiedRootKey, onFinalStateKey) : null);
        }

        private static VerifiedAdviceContinuation? MatchAfterObservations(BattleAdvice advice, IReadOnlyList<Observation> observations,
            BattleTurnState actual, CancellationToken token, bool refreshPreview, string? targetCoreLib,
            string? verifiedRootKey, Action<string>? onFinalStateKey)
        {
            BattleTurnState projected = advice.Root;
            int index = 0;
            using var keys = new BattleStateKeys(ignorePreviewCopyAllocator: true);
            foreach (Observation observation in observations)
            {
                token.ThrowIfCancellationRequested();
                if (observation.Root != null)
                {
                    if (!AdvanceTo(observation.Root)) return null;
                    // Continue from the exact observed allocator, rather than
                    // from the normalized model prefix used for matching.
                    projected = observation.Root;
                }
                else
                {
                    BattleTurnResult selected = BattleTurnModel.SelectRoom(projected, observation.Room, refreshPreview);
                    if (!selected.Supported) return null;
                    projected = selected.State!;
                }
            }
            if (!AdvanceTo(actual)) return null;
            BattlePlanResult remaining = VerifiedAdviceContinuation.Remaining(advice.Plan, index);
            return Replay(remaining, actual, true, token, out _, out VerifiedAdviceContinuation? proof,
                advice.Continuation, targetCoreLib: targetCoreLib, verifiedRootKey: verifiedRootKey,
                onFinalStateKey: onFinalStateKey) ? proof : null;

            bool AdvanceTo(BattleTurnState checkpoint)
            {
                string? actualKey = null;
                while (index < advice.Plan.Steps.Count)
                {
                    token.ThrowIfCancellationRequested();
                    if (projected.Spawn.Turn > checkpoint.Spawn.Turn) return false;
                    if (FastSameBattleEligible(projected, checkpoint))
                    {
                        actualKey ??= keys.Key(checkpoint);
                        if (keys.Key(projected) == actualKey) return true;
                        // Automatic turn focus can settle while capture preparation
                        // is pending, before a view callback can be recorded. Match
                        // its full gameplay state and modeled selection effects;
                        // the complete remaining line is replayed from the native
                        // checkpoint before it can be published.
                        if ((projected.SelectedRoom != checkpoint.SelectedRoom ||
                            projected.Spawn.Train.Context?.AbilityCardCache?.Count != checkpoint.Spawn.Train.Context?.AbilityCardCache?.Count) &&
                            SameBattle(projected, checkpoint))
                            return true;
                    }
                    BattleSearchStep step = advice.Plan.Steps[index++];
                    if (step.IsEndTurn)
                    {
                        // An exchanged EndTurn advances the turn. A terminal
                        // result cannot supply another prefix in this turn.
                        if (projected.Spawn.Turn == checkpoint.Spawn.Turn) return false;
                        BattleTurnResult next = BattleTurnModel.EndTurn(projected, step.RelentlessDecisions);
                        if (!next.Supported) return false;
                        projected = next.State!;
                    }
                    else
                    {
                        if (step.Action == null) return false;
                        BattleActionResult next = BattleActionModel.PlayCard(projected, step.Action);
                        if (!next.Supported) return false;
                        projected = next.State!;
                    }
                }
                return false;
            }
        }

        private static bool Replay(BattlePlanResult original, BattleTurnState root, bool retainPlans,
            CancellationToken token, out BattlePlanResult plan, out VerifiedAdviceContinuation? proof,
            VerifiedAdviceContinuation? previous = null, Dictionary<string, Result>? cache = null, string? key = null,
            string? targetCoreLib = null, string? verifiedRootKey = null, Action<string>? onFinalStateKey = null)
        {
            plan = original; proof = null;
            BattleTurnState state = root;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            using var continuationKeys = new BattleStateKeys(true, false, targetCoreLib: targetCoreLib);
            var roots = retainPlans && VerifiedAdviceContinuation.CanRetain(plan) ? new List<string>() : null;
            using var fullKeys = new BattleStateKeys(false, false, targetCoreLib: targetCoreLib);
            var fullRoots = roots == null ? null : new List<string>();
            var unitKeys = roots == null ? null : new List<(string? Actor, string? Target)>();
            VerifiedAdviceContinuation? suffix = roots == null ? null : previous?.ForReplay(plan);
            int stepIndex = 0;
            foreach (BattleSearchStep step in plan.Steps)
            {
                token.ThrowIfCancellationRequested();
                if (roots != null)
                {
                    string fullKey = stepIndex == 0 && verifiedRootKey != null ? verifiedRootKey : fullKeys.Key(state);
                    proof = suffix?.JoinAt(plan, fullKey, roots, fullRoots!, unitKeys!);
                    if (proof != null) { state = plan.State; break; }
                    roots.Add(continuationKeys.Key(state));
                    fullRoots!.Add(fullKey);
                    unitKeys!.Add(VerifiedAdviceContinuation.CaptureUnitKeys(state, step));
                }
                stepIndex++;
                if (step.IsEndTurn)
                {
                    BattleTurnResult next = BattleTurnModel.EndTurn(state, step.RelentlessDecisions);
                    if (!next.Supported) return false;
                    state = next.State!; outcome = next.Outcome;
                }
                else
                {
                    if (step.Action == null) return false;
                    BattleActionResult next = BattleActionModel.PlayCard(state, step.Action);
                    if (!next.Supported) return false;
                    state = next.State!; outcome = next.Outcome;
                }
            }
            if (proof == null && (outcome != plan.Outcome || !SameBattle(state, plan.State))) return false;
            plan = Reused(plan, state);
            if (roots != null && proof == null)
                proof = new VerifiedAdviceContinuation(plan, roots.ToArray(), fullRoots!.ToArray(), unitKeys!.ToArray());
            onFinalStateKey?.Invoke(fullKeys.Key(state));
            // Preview allocators can advance on every browse. Bound retained
            // calibration graphs even if none of those exact roots repeat.
            if (cache != null && key != null)
            {
                if (cache.Count >= 8) cache.Clear();
                cache[key] = new Result(plan, proof);
            }
            return true;
        }

        private static BattlePlanResult Reused(BattlePlanResult plan, BattleTurnState state) =>
            new BattlePlanResult(state, plan.Outcome, plan.Steps, plan.Score, plan.TurnsCompleted,
                0, 0, 0, TimeSpan.Zero, plan.TimedOut, false, plan.ReachedNodeLimit, plan.ReachedActionLimit,
                plan.CompletedHorizon, plan.UnsupportedAttempts, null, plan.RequestedTurns, plan.UsedShorterHorizon,
                plan.SearchedToBattleEnd, plan.ReachedStepLimit, plan.MaxSteps, plan.WorkerThreadIds,
                stoppedEarly: plan.StoppedEarly, pyreHealthUpperBound: plan.PyreHealthUpperBound);
    }
}
