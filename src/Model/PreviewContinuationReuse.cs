using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonsterTrain2Poju.Model
{
    // Human card hover/drag runs native CombatManager.PreviewCardPlay before a card
    // is released (or cancelled), which can advance BattleTest RNG, preview copy
    // allocators, and leave destroyed SpawnedInPreview ghost units that shift
    // subsequent real unit IDs while leaving gameplay state and Battle RNG identical.
    // Match the observed prefix under canonical non-ghost unit identities, then
    // independently replay and verify the entire remaining suffix from the live root.
    internal static class PreviewContinuationReuse
    {
        private static readonly bool IsMonoRuntime = Type.GetType("Mono.Runtime") != null;

        internal static VerifiedAdviceContinuation? TryMatchAndReplay(BattleAdvice advice,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations, BattleTurnState actual,
            string verifiedRootKey, CancellationToken token, string? targetCoreLib = null,
            Action<string>? onFinalStateKey = null)
            => TryMatchAndReplay(advice, observations, actual, verifiedRootKey, token, out _, targetCoreLib, onFinalStateKey);

        internal static VerifiedAdviceContinuation? TryMatchAndReplay(BattleAdvice advice,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations, BattleTurnState actual,
            string verifiedRootKey, CancellationToken token, out string? missReason, string? targetCoreLib = null,
            Action<string>? onFinalStateKey = null)
        {
            missReason = null;
            if (advice.Plan.Steps.Count == 0 || !VerifiedAdviceContinuation.CanRetain(advice.Plan))
            { missReason = "unretainable"; return null; }
            VerifiedAdviceContinuation? hit = TryMatchAndReplay(advice, observations, actual, verifiedRootKey, token,
                refreshPreview: true, targetCoreLib, onFinalStateKey, out missReason);
            if (hit != null) { missReason = null; return hit; }
            if (observations.Any(observation => observation.Root == null))
            {
                hit = TryMatchAndReplay(advice, observations, actual, verifiedRootKey, token,
                    refreshPreview: false, targetCoreLib, onFinalStateKey, out string? altReason);
                if (hit != null) { missReason = null; return hit; }
                missReason ??= altReason;
            }
            return null;
        }

        private static VerifiedAdviceContinuation? TryMatchAndReplay(BattleAdvice advice,
            IReadOnlyList<SelectionAdviceReuse.Observation> observations, BattleTurnState actual,
            string verifiedRootKey, CancellationToken token, bool refreshPreview, string? targetCoreLib,
            Action<string>? onFinalStateKey, out string? missReason)
        {
            missReason = null;
            BattleTurnState projected = advice.Root;
            int index = 0;
            BattleTurnState? lastMatched = null;
            foreach (SelectionAdviceReuse.Observation observation in observations)
            {
                token.ThrowIfCancellationRequested();
                if (observation.Root != null)
                {
                    if (ReferenceEquals(observation.Root, lastMatched)) continue;
                    if (!AdvanceTo(observation.Root, out missReason)) return null;
                    lastMatched = observation.Root;
                }
                else
                {
                    BattleTurnResult selected = BattleTurnModel.SelectRoom(projected, observation.Room, refreshPreview);
                    if (!selected.Supported) { missReason = "obs-select-room"; return null; }
                    projected = selected.State!;
                    lastMatched = null;
                }
            }
            if (!ReferenceEquals(actual, lastMatched) && !AdvanceTo(actual, out missReason)) return null;
            VerifiedAdviceContinuation? replayed = ReplayFromActual(advice.Plan, advice.Continuation, index, projected, actual, verifiedRootKey, token, targetCoreLib, onFinalStateKey);
            if (replayed == null) missReason = "replay-diverge@" + index;
            return replayed;

            bool AdvanceTo(BattleTurnState checkpoint, out string? reason)
            {
                reason = null;
                bool sawCompatible = false;
                while (index < advice.Plan.Steps.Count)
                {
                    token.ThrowIfCancellationRequested();
                    if (projected.Spawn.Turn > checkpoint.Spawn.Turn)
                    { reason = sawCompatible ? "normalized-hash-diff" : "turn-behind"; return false; }
                    if (FastGameplayCompatible(projected, checkpoint))
                    {
                        sawCompatible = true;
                        if (TryMatchState(projected, checkpoint, out BattleTurnState aligned))
                        {
                            projected = aligned;
                            return true;
                        }
                    }
                    BattleSearchStep step = advice.Plan.Steps[index++];
                    if (step.IsEndTurn)
                    {
                        if (projected.Spawn.Turn == checkpoint.Spawn.Turn)
                        { reason = sawCompatible ? "normalized-hash-diff" : DescribeGameplayMismatch(projected, checkpoint); return false; }
                        BattleTurnResult next = BattleTurnModel.EndTurn(projected, step.RelentlessDecisions);
                        if (!next.Supported) { reason = "step-endturn-unsupported"; return false; }
                        projected = next.State!;
                    }
                    else
                    {
                        if (step.Action == null) { reason = "step-action-null"; return false; }
                        BattleActionResult next = BattleActionModel.PlayCard(projected, step.Action);
                        if (!next.Supported) { reason = "step-play-unsupported"; return false; }
                        projected = next.State!;
                    }
                }
                reason = sawCompatible ? "normalized-hash-diff" : "plan-exhausted";
                return false;
            }
        }

        internal static bool HasPreviewOnlyDeltaCandidate(BattleTurnState left, BattleTurnState right)
        {
            if (!FastGameplayCompatible(left, right)) return false;
            if (left.Spawn.NextUnitId != right.Spawn.NextUnitId || left.SelectedRoom != right.SelectedRoom) return true;
            if (left.Spawn.Train.Context?.SpawnPoints?.NextPreviewCopyId != right.Spawn.Train.Context?.SpawnPoints?.NextPreviewCopyId)
                return true;
            if (left.RngStreams.Count == right.RngStreams.Count)
            {
                for (int i = 0; i < left.RngStreams.Count; i++)
                {
                    if (left.RngStreams[i].Name == "BattleTest" &&
                        !left.RngStreams[i].State.Equals(right.RngStreams[i].State))
                        return true;
                }
            }
            return false;
        }

        private static string DescribeGameplayMismatch(BattleTurnState left, BattleTurnState right)
        {
            if (left.Spawn.Turn != right.Spawn.Turn) return $"turn({left.Spawn.Turn}!={right.Spawn.Turn})";
            if (left.Energy != right.Energy) return $"energy({left.Energy}!={right.Energy})";
            CombatContext? lc = left.Spawn.Train.Context, rc = right.Spawn.Train.Context;
            if (lc != null && rc != null)
            {
                if (lc.Cards.Hand.Count != rc.Cards.Hand.Count) return $"hand({lc.Cards.Hand.Count}!={rc.Cards.Hand.Count})";
                if (lc.Cards.Discard.Count != rc.Cards.Discard.Count) return $"discard({lc.Cards.Discard.Count}!={rc.Cards.Discard.Count})";
                if (lc.Cards.Draw.Count != rc.Cards.Draw.Count) return $"draw({lc.Cards.Draw.Count}!={rc.Cards.Draw.Count})";
            }
            for (int r = 0; r < left.Spawn.Train.Rooms.Count && r < right.Spawn.Train.Rooms.Count; r++)
            {
                if (left.Spawn.Train.Rooms[r].Units.Count != right.Spawn.Train.Rooms[r].Units.Count)
                    return $"units-r{r}({left.Spawn.Train.Rooms[r].Units.Count}!={right.Spawn.Train.Rooms[r].Units.Count})";
            }
            return "gameplay-diff";
        }

        internal static bool MatchesPreviewNormalized(BattleTurnState left, BattleTurnState right,
            bool ignoreRoomSelection = false)
        {
            if (!FastGameplayCompatible(left, right)) return false;
            if (!TryBuildCanonicalNormalizations(left, right, out var leftNorm, out var rightNorm)) return false;
            if (!IsMonoRuntime)
            {
                Task<string> rightTask = Task.Run(() =>
                {
                    using var rightKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: ignoreRoomSelection, preview: rightNorm);
                    return rightKeys.Key(right);
                });
                string leftKey;
                using (var leftKeys = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: ignoreRoomSelection, preview: leftNorm))
                    leftKey = leftKeys.Key(left);
                return leftKey == rightTask.GetAwaiter().GetResult();
            }
            using var leftSeq = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: ignoreRoomSelection, preview: leftNorm);
            using var rightSeq = new BattleStateKeys(ignorePreviewCopyAllocator: true, ignoreRoomSelection: ignoreRoomSelection, preview: rightNorm);
            return leftSeq.Key(left) == rightSeq.Key(right);
        }

        private static bool TryMatchState(BattleTurnState projected, BattleTurnState checkpoint, out BattleTurnState aligned)
        {
            aligned = projected;
            if (MatchesPreviewNormalized(projected, checkpoint)) return true;
            if (AbilityCacheAdviceReuse.TryWarm(projected, checkpoint, out BattleTurnState warmed) &&
                MatchesPreviewNormalized(warmed, checkpoint))
            { aligned = warmed; return true; }
            if (projected.SelectedRoom >= 0 && checkpoint.SelectedRoom >= 0 && projected.SelectedRoom != checkpoint.SelectedRoom)
            {
                foreach (bool refresh in new[] { true, false })
                {
                    BattleTurnResult selected = BattleTurnModel.SelectRoom(projected, checkpoint.SelectedRoom, refresh);
                    if (!selected.Supported) continue;
                    BattleTurnState candidate = selected.State!;
                    if (MatchesPreviewNormalized(candidate, checkpoint))
                    { aligned = candidate; return true; }
                    if (AbilityCacheAdviceReuse.TryWarm(candidate, checkpoint, out BattleTurnState warmedSelected) &&
                        MatchesPreviewNormalized(warmedSelected, checkpoint))
                    { aligned = warmedSelected; return true; }
                }
                if (MatchesPreviewNormalized(projected, checkpoint, ignoreRoomSelection: true))
                { aligned = projected; return true; }
            }
            return false;
        }

        private static bool FastGameplayCompatible(BattleTurnState left, BattleTurnState right)
        {
            if (left.Spawn.Turn != right.Spawn.Turn || left.Energy != right.Energy ||
                left.ForgePoints != right.ForgePoints || left.DragonsHoard != right.DragonsHoard ||
                left.MoonPhase != right.MoonPhase || left.Spawn.Train.Rooms.Count != right.Spawn.Train.Rooms.Count)
                return false;
            CombatContext? leftContext = left.Spawn.Train.Context, rightContext = right.Spawn.Train.Context;
            if ((leftContext == null) != (rightContext == null)) return false;
            if (leftContext != null)
            {
                if (leftContext.Cards.Hand.Count != rightContext!.Cards.Hand.Count ||
                    leftContext.Cards.Draw.Count != rightContext.Cards.Draw.Count ||
                    leftContext.Cards.Discard.Count != rightContext.Cards.Discard.Count ||
                    leftContext.Gold != rightContext.Gold)
                    return false;
            }
            var leftRooms = left.Spawn.Train.Rooms;
            var rightRooms = right.Spawn.Train.Rooms;
            for (int r = 0; r < leftRooms.Count; r++)
            {
                var lu = leftRooms[r].Units;
                var ru = rightRooms[r].Units;
                if (leftRooms[r].RoomIndex != rightRooms[r].RoomIndex || lu.Count != ru.Count) return false;
                for (int u = 0; u < lu.Count; u++)
                {
                    if (lu[u].Team != ru[u].Team || lu[u].AssetKey != ru[u].AssetKey ||
                        lu[u].SpawnerCardId != ru[u].SpawnerCardId || lu[u].Health != ru[u].Health)
                        return false;
                }
            }
            return true;
        }

        private static bool TryBuildCanonicalNormalizations(BattleTurnState left, BattleTurnState right,
            out BattleStateKeys.PreviewNormalization leftNorm, out BattleStateKeys.PreviewNormalization rightNorm)
        {
            leftNorm = null!;
            rightNorm = null!;
            HashSet<int> leftGhosts = CollectPreviewGhosts(left);
            HashSet<int> rightGhosts = CollectPreviewGhosts(right);
            int leftNext = left.Spawn.NextUnitId;
            int rightNext = right.Spawn.NextUnitId;
            int leftNonGhostCount = leftNext - 1 - leftGhosts.Count;
            int rightNonGhostCount = rightNext - 1 - rightGhosts.Count;
            if (leftNonGhostCount < 0 || leftNonGhostCount != rightNonGhostCount) return false;

            var leftMap = new Dictionary<int, int>(leftNonGhostCount);
            var rightMap = new Dictionary<int, int>(rightNonGhostCount);
            int canonical = 0;
            for (int id = 1; id < leftNext; id++)
                if (!leftGhosts.Contains(id)) leftMap[id] = ++canonical;
            canonical = 0;
            for (int id = 1; id < rightNext; id++)
                if (!rightGhosts.Contains(id)) rightMap[id] = ++canonical;

            // Every live unit in matching room/slot order must map to the exact same canonical identity.
            var leftRooms = left.Spawn.Train.Rooms;
            var rightRooms = right.Spawn.Train.Rooms;
            for (int r = 0; r < leftRooms.Count; r++)
            {
                var lu = leftRooms[r].Units;
                var ru = rightRooms[r].Units;
                for (int u = 0; u < lu.Count; u++)
                {
                    if (!leftMap.TryGetValue(lu[u].Id, out int lc) || !rightMap.TryGetValue(ru[u].Id, out int rc) || lc != rc)
                        return false;
                }
            }
            leftNorm = new BattleStateKeys.PreviewNormalization(leftGhosts, leftMap);
            rightNorm = new BattleStateKeys.PreviewNormalization(rightGhosts, rightMap);
            return true;
        }

        internal static HashSet<int> CollectPreviewGhosts(BattleTurnState state)
        {
            var ghosts = new HashSet<int>();
            CombatContext? context = state.Spawn.Train.Context;
            BattleSpawnPoints? points = context?.SpawnPoints;
            if (context == null || points == null || points.Units.Count == 0) return ghosts;
            int nextUnitId = state.Spawn.NextUnitId;
            foreach (UnitSpawnPointState entry in points.Units)
            {
                if (entry.SpawnedInPreview && entry.Current == null && entry.LastKnown == null &&
                    !entry.OuterBoss && entry.UnitId > 0 && entry.UnitId < nextUnitId)
                    ghosts.Add(entry.UnitId);
            }
            if (ghosts.Count == 0) return ghosts;

            var referenced = new HashSet<int>();
            void Mark(int id) { if (id > 0) referenced.Add(id); }
            void MarkNullable(int? id) { if (id.HasValue && id.Value > 0) referenced.Add(id.Value); }
            void MarkMany(IReadOnlyList<int>? ids) { if (ids != null) foreach (int id in ids) Mark(id); }
            void MarkUnit(CombatUnit unit)
            {
                Mark(unit.Id);
                MarkNullable(unit.LastAttackerId);
                MarkNullable(unit.LastFeederId);
                if (unit.BumpRules != null) Mark(unit.BumpRules.PairedBossUnitId);
                if (unit.Modifiers?.TroopAura != null) MarkMany(unit.Modifiers.TroopAura.Targets);
                foreach (CombatTrigger trigger in unit.Triggers)
                    foreach (CombatEffect effect in trigger.Effects)
                        if (effect.Enchantment != null)
                        {
                            foreach (EnchantmentTarget t in effect.Enchantment.State.PrimaryTargets) Mark(t.UnitId);
                            foreach (EnchantmentTarget t in effect.Enchantment.State.PreviewTargets) Mark(t.UnitId);
                        }
            }

            foreach (RoomCombatState room in state.Spawn.Train.Rooms)
            {
                MarkMany(room.ActiveCompanionBossIds);
                foreach (CombatUnit unit in room.Units) MarkUnit(unit);
            }
            foreach (SpawnPointGroupState group in points.Groups) MarkMany(group.Occupants);
            MarkMany(state.Spawn.PendingDestroyedUnitIds);
            if (state.Spawn.OuterBoss != null) Mark(state.Spawn.OuterBoss.UnitId);
            foreach (EnemyMovement move in state.Spawn.Train.Movement) Mark(move.UnitId);
            MarkNullable(context.LastSpawnedUnitId);
            MarkNullable(context.LastAbilityActivatorUnitId);
            if (context.MagicPower != null)
                foreach (RoomMagicPower power in context.MagicPower)
                    if (power.Conduit != null)
                        foreach (ConduitUnitState conduit in power.Conduit.Units) Mark(conduit.UnitId);
            if (context.ConduitRetained != null)
                foreach (RetainedConduitState retained in context.ConduitRetained) Mark(retained.Contributor.UnitId);
            if (context.LifeLinks != null)
            {
                MarkMany(context.LifeLinks.TemporaryPreviewIds);
                foreach (LifeLinkActor actor in context.LifeLinks.Actors) { Mark(actor.Id); Mark(actor.LinkedId); }
            }
            void MarkCards(IReadOnlyList<CardInstanceState>? cards)
            {
                if (cards == null) return;
                foreach (CardInstanceState card in cards)
                {
                    MarkNullable(card.EquippedUnitId);
                    MarkMany(card.PlayedRoomUnitIds);
                    MarkMany(card.RawPlayedRoomUnitIds);
                }
            }
            MarkCards(context.CardInstances);
            MarkCards(context.CardRegistry);
            void MarkPiles(IReadOnlyList<CardPileState>? piles)
            {
                if (piles == null) return;
                foreach (CardPileState pile in piles)
                    if (pile.UnitConditions != null)
                        foreach (UnitStandbyCondition cond in pile.UnitConditions) Mark(cond.HostUnitId);
            }
            MarkPiles(context.OtherPiles);
            MarkPiles(state.OtherPiles);
            if (context.Relics != null)
                foreach (CombatRelicState relic in context.Relics)
                    if (relic.SoloUnitUpgrades != null)
                        foreach (RelicSoloUnitUpgrade solo in relic.SoloUnitUpgrades) MarkMany(solo.TrackedUnitIds);

            if (context.Enchantments is EnchantmentWorld world)
            {
                MarkMany(world.EnchanterIds);
                MarkMany(world.TemporaryPreviewUnitIds);
                foreach (EnchantmentRetainedUnit retained in world.RetainedUnits)
                {
                    // Preview-only births (both destroyed player monster hovers and
                    // preview-combat summons such as Fleshweaver mini-spawns) leave
                    // off-board RetainedUnits without statistics listeners or aura effects
                    // while SpawnPoints marks them SpawnedInPreview with no Current/LastKnown.
                    bool hasEnchantmentEffect = retained.Unit.Triggers.Any(trigger =>
                        trigger.Effects.Any(effect => effect.Enchantment != null));
                    bool deadPreviewGhost = retained.RoomIndex == -1 &&
                        retained.Unit.DeathState?.HasStatisticsListener != true &&
                        !hasEnchantmentEffect &&
                        ((retained.Preview && retained.Unit.DeathState?.IsDestroyed == true) ||
                         ghosts.Contains(retained.Unit.Id));
                    if (!deadPreviewGhost) MarkUnit(retained.Unit);
                }
            }

            ghosts.ExceptWith(referenced);
            return ghosts;
        }

        private static VerifiedAdviceContinuation? ReplayFromActual(BattlePlanResult original,
            VerifiedAdviceContinuation? previous, int offset, BattleTurnState expectedStart,
            BattleTurnState actualRoot, string verifiedRootKey, CancellationToken token,
            string? targetCoreLib, Action<string>? onFinalStateKey)
        {
            int count = original.Steps.Count - offset;
            if (count <= 0) return null;
            if (TryBuildExpectedToActualMap(expectedStart, actualRoot, out var expectedToActual, out int expectedNextUnitId, out int delta))
            {
                VerifiedAdviceContinuation? fast = ReplaySingle(original, previous, offset, actualRoot, verifiedRootKey,
                    expectedToActual, expectedNextUnitId, delta, token, targetCoreLib, onFinalStateKey);
                if (fast != null) return fast;
            }
            return ReplayLockstep(original, offset, expectedStart, actualRoot, verifiedRootKey, token, targetCoreLib, onFinalStateKey);
        }

        private static bool TryBuildExpectedToActualMap(BattleTurnState expected, BattleTurnState actual,
            out Dictionary<int, int> expectedToActual, out int expectedNextUnitId, out int delta)
        {
            expectedToActual = null!;
            expectedNextUnitId = expected.Spawn.NextUnitId;
            delta = actual.Spawn.NextUnitId - expected.Spawn.NextUnitId;
            if (!TryBuildCanonicalNormalizations(expected, actual, out var leftNorm, out var rightNorm)) return false;
            var canonicalToActual = new Dictionary<int, int>(rightNorm.UnitIdMap.Count);
            foreach (var pair in rightNorm.UnitIdMap) canonicalToActual[pair.Value] = pair.Key;
            expectedToActual = new Dictionary<int, int>(leftNorm.UnitIdMap.Count);
            foreach (var pair in leftNorm.UnitIdMap)
            {
                if (!canonicalToActual.TryGetValue(pair.Value, out int actualId)) return false;
                expectedToActual[pair.Key] = actualId;
            }
            return true;
        }

        private static VerifiedAdviceContinuation? ReplaySingle(BattlePlanResult original,
            VerifiedAdviceContinuation? previous, int offset, BattleTurnState actualRoot, string verifiedRootKey,
            Dictionary<int, int> expectedToActual, int expectedNextUnitId, int delta, CancellationToken token,
            string? targetCoreLib, Action<string>? onFinalStateKey)
        {
            int count = original.Steps.Count - offset;
            var remappedSteps = new BattleSearchStep[count];
            var unitKeys = new (string? Actor, string? Target)[count];
            using var hasher = new PipelinedKeyHasher(count, targetCoreLib, token);

            BattleTurnState state = actualRoot;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            for (int i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                BattleSearchStep step = original.Steps[offset + i];
                BattleSearchStep mappedStep = step;
                if (!step.IsEndTurn)
                {
                    PlayCardAction? action = step.Action;
                    if (action == null) return null;
                    int mappedTarget = MapProjectedId(action.TargetUnitId);
                    int mappedActor = MapProjectedId(action.ActivatorUnitId);
                    if (action.TargetUnitId > 0 && mappedTarget <= 0 || action.ActivatorUnitId > 0 && mappedActor <= 0)
                        return null;
                    if (mappedTarget != action.TargetUnitId || mappedActor != action.ActivatorUnitId)
                    {
                        var mappedAction = new PlayCardAction(action.CardInstanceId, action.RoomIndex,
                            action.PlayerPosition, mappedTarget, mappedActor, action.TargetSpawnPointIndex,
                            action.RecursionSelections, action.MixSelections, action.ActivatorRoomIndex,
                            action.Operation, action.SummonSelections);
                        mappedStep = new BattleSearchStep(mappedAction, false, step.RelentlessDecisions);
                    }
                    if (previous != null && (mappedTarget > 0 || mappedActor > 0))
                    {
                        var expectedKeys = previous.UnitKeys(offset + i);
                        var actualKeys = VerifiedAdviceContinuation.CaptureUnitKeys(state, mappedStep);
                        if (expectedKeys.Actor != actualKeys.Actor || expectedKeys.Target != actualKeys.Target)
                            return null;
                    }
                }
                remappedSteps[i] = mappedStep;
                hasher.Enqueue(i, state, i == 0 ? verifiedRootKey : null);
                unitKeys[i] = VerifiedAdviceContinuation.CaptureUnitKeys(state, mappedStep);

                if (step.IsEndTurn)
                {
                    BattleTurnResult aNext = BattleTurnModel.EndTurn(state, mappedStep.RelentlessDecisions);
                    if (!aNext.Supported) return null;
                    state = aNext.State!;
                    outcome = aNext.Outcome;
                }
                else
                {
                    BattleActionResult aNext = BattleActionModel.PlayCard(state, mappedStep.Action!);
                    if (!aNext.Supported) return null;
                    state = aNext.State!;
                    outcome = aNext.Outcome;
                }
            }

            if (outcome != original.Outcome) return null;
            if (BattlePlanner.Evaluate(state, outcome) != original.Score) return null;
            if (!TryMatchState(original.State, state, out _)) return null;
            hasher.Complete();
            onFinalStateKey?.Invoke(hasher.HashFull(state));
            return BuildContinuation(original, offset, state, outcome, remappedSteps, hasher.Roots, hasher.FullRoots, unitKeys);

            int MapProjectedId(int id)
            {
                if (id <= 0) return id;
                if (id < expectedNextUnitId)
                    return expectedToActual.TryGetValue(id, out int mapped) ? mapped : 0;
                return id + delta;
            }
        }

        private static VerifiedAdviceContinuation? ReplayLockstep(BattlePlanResult original, int offset,
            BattleTurnState expectedStart, BattleTurnState actualRoot, string verifiedRootKey, CancellationToken token,
            string? targetCoreLib, Action<string>? onFinalStateKey)
        {
            int count = original.Steps.Count - offset;
            var remappedSteps = new BattleSearchStep[count];
            var unitKeys = new (string? Actor, string? Target)[count];
            using var hasher = new PipelinedKeyHasher(count, targetCoreLib, token);

            BattleTurnState expected = expectedStart;
            BattleTurnState state = actualRoot;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            for (int i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                BattleSearchStep step = original.Steps[offset + i];
                BattleSearchStep mappedStep = step;
                if (!step.IsEndTurn)
                {
                    PlayCardAction? action = step.Action;
                    if (action == null) return null;
                    int mappedTarget = action.TargetUnitId;
                    int mappedActor = action.ActivatorUnitId;
                    if (mappedTarget > 0 && !TryRemapLiveUnitId(expected, state, mappedTarget, out mappedTarget))
                        return null;
                    if (mappedActor > 0 && !TryRemapLiveUnitId(expected, state, mappedActor, out mappedActor))
                        return null;
                    if (mappedTarget != action.TargetUnitId || mappedActor != action.ActivatorUnitId)
                    {
                        var mappedAction = new PlayCardAction(action.CardInstanceId, action.RoomIndex,
                            action.PlayerPosition, mappedTarget, mappedActor, action.TargetSpawnPointIndex,
                            action.RecursionSelections, action.MixSelections, action.ActivatorRoomIndex,
                            action.Operation, action.SummonSelections);
                        mappedStep = new BattleSearchStep(mappedAction, false, step.RelentlessDecisions);
                    }
                }
                remappedSteps[i] = mappedStep;
                hasher.Enqueue(i, state, i == 0 ? verifiedRootKey : null);
                unitKeys[i] = VerifiedAdviceContinuation.CaptureUnitKeys(state, mappedStep);

                if (step.IsEndTurn)
                {
                    BattleTurnResult eNext = BattleTurnModel.EndTurn(expected, step.RelentlessDecisions);
                    BattleTurnResult aNext = BattleTurnModel.EndTurn(state, mappedStep.RelentlessDecisions);
                    if (!eNext.Supported || !aNext.Supported) return null;
                    expected = eNext.State!;
                    state = aNext.State!;
                    outcome = aNext.Outcome;
                }
                else
                {
                    BattleActionResult eNext = BattleActionModel.PlayCard(expected, step.Action!);
                    BattleActionResult aNext = BattleActionModel.PlayCard(state, mappedStep.Action!);
                    if (!eNext.Supported || !aNext.Supported) return null;
                    expected = eNext.State!;
                    state = aNext.State!;
                    outcome = aNext.Outcome;
                }
            }

            if (outcome != original.Outcome) return null;
            if (BattlePlanner.Evaluate(state, outcome) != original.Score) return null;
            if (!TryMatchState(expected, state, out _) || !TryMatchState(original.State, state, out _))
                return null;
            hasher.Complete();
            onFinalStateKey?.Invoke(hasher.HashFull(state));
            return BuildContinuation(original, offset, state, outcome, remappedSteps, hasher.Roots, hasher.FullRoots, unitKeys);
        }

        private static VerifiedAdviceContinuation BuildContinuation(BattlePlanResult original, int offset,
            BattleTurnState state, RoomOutcome outcome, BattleSearchStep[] remappedSteps, string[] roots,
            string[] fullRoots, (string? Actor, string? Target)[] unitKeys)
        {
            int consumedTurns = original.Steps.Take(offset).Count(step => step.IsEndTurn);
            var replayedPlan = new BattlePlanResult(state, outcome, remappedSteps, original.Score,
                remappedSteps.Count(step => step.IsEndTurn), 0, 0, 0, TimeSpan.Zero,
                original.TimedOut, false, original.ReachedNodeLimit, original.ReachedActionLimit,
                original.CompletedHorizon,
                outcome == RoomOutcome.BattleWon ? Array.Empty<UnsupportedActionAttempt>() : original.UnsupportedAttempts,
                null, Math.Max(0, original.RequestedTurns - consumedTurns),
                original.UsedShorterHorizon, original.SearchedToBattleEnd, original.ReachedStepLimit,
                original.MaxSteps, original.WorkerThreadIds, stoppedEarly: original.StoppedEarly,
                pyreHealthUpperBound: original.PyreHealthUpperBound);
            return new VerifiedAdviceContinuation(replayedPlan, roots, fullRoots, unitKeys);
        }

        private static bool TryRemapLiveUnitId(BattleTurnState expected, BattleTurnState actual, int expectedId, out int actualId)
        {
            actualId = 0;
            foreach (RoomCombatState eRoom in expected.Spawn.Train.Rooms)
            {
                int teamSlot = -1;
                CombatUnit? found = null;
                foreach (CombatUnit unit in eRoom.Units)
                {
                    if (unit.Id == expectedId) { found = unit; break; }
                }
                if (found == null) continue;
                int slot = 0;
                foreach (CombatUnit unit in eRoom.Units)
                {
                    if (unit.Team != found.Team) continue;
                    if (unit.Id == expectedId) { teamSlot = slot; break; }
                    slot++;
                }
                if (teamSlot < 0) return false;
                RoomCombatState? aRoom = actual.Spawn.Train.Rooms.FirstOrDefault(r => r.RoomIndex == eRoom.RoomIndex);
                if (aRoom == null) return false;
                slot = 0;
                foreach (CombatUnit unit in aRoom.Units)
                {
                    if (unit.Team != found.Team) continue;
                    if (slot == teamSlot)
                    {
                        if (unit.AssetKey != found.AssetKey || unit.SpawnerCardId != found.SpawnerCardId) return false;
                        actualId = unit.Id;
                        return true;
                    }
                    slot++;
                }
                return false;
            }
            return false;
        }
    }
}
