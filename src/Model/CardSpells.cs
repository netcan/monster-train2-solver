using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    public sealed class SpellCastCheck
    {
        public bool CanPlay { get; }
        public string? UnsupportedReason { get; }
        public bool Supported => UnsupportedReason == null;
        public UnityRng? BattleRngAfterTests { get; }
        internal SpellCastCheck(bool canPlay, string? error = null, UnityRng? battleRngAfterTests = null)
        { CanPlay = canPlay; UnsupportedReason = error; BattleRngAfterTests = battleRngAfterTests; }
    }

    public sealed class SpellTargetCollection
    {
        public int EffectIndex { get; }
        public IReadOnlyList<int> UnitIds { get; }
        internal SpellTargetCollection(int effectIndex, IReadOnlyList<int> unitIds)
        { EffectIndex = effectIndex; UnitIds = Array.AsReadOnly(unitIds.ToArray()); }
    }

    public sealed class TrainSpellResult
    {
        public TrainCombatState? State { get; }
        public RoomOutcome Outcome { get; }
        public IReadOnlyList<CombatEvent> Events { get; }
        public string? UnsupportedReason { get; }
        public IReadOnlyList<SpellTargetCollection> TargetCollections { get; }
        public IReadOnlyList<CardPileState>? OtherPiles { get; }
        public IReadOnlyList<CombatUnit> RetainedUnits { get; }
        public BattlePlayRules? PlayRules { get; }
        internal IReadOnlyList<RoomCombatModel.QueuedCharacterTrigger> PendingCallbacks { get; }
        internal IReadOnlyList<NextDrawUpgradeRule>? DiscardDrawUpgrades { get; }
        internal bool IllegalChoice { get; }
        internal (int Index, CardActionEffect Effect)? DeferredChooseDiscard { get; }
        public bool Supported => State != null;
        internal TrainSpellResult(TrainCombatState? state, RoomOutcome outcome, IReadOnlyList<CombatEvent> events, string? error = null,
            IReadOnlyList<SpellTargetCollection>? collections = null, IReadOnlyList<CardPileState>? otherPiles = null,
            IReadOnlyList<RoomCombatModel.QueuedCharacterTrigger>? pendingCallbacks = null, IReadOnlyList<CombatUnit>? retainedUnits = null,
            BattlePlayRules? playRules = null, IReadOnlyList<NextDrawUpgradeRule>? discardDrawUpgrades = null, bool illegalChoice = false,
            (int Index, CardActionEffect Effect)? deferredChooseDiscard = null)
        { State = state; Outcome = outcome; Events = Array.AsReadOnly(events.ToArray()); UnsupportedReason = error; IllegalChoice = illegalChoice;
            TargetCollections = Array.AsReadOnly((collections ?? Array.Empty<SpellTargetCollection>()).ToArray());
            RetainedUnits = Array.AsReadOnly((retainedUnits ?? Array.Empty<CombatUnit>()).ToArray());
            OtherPiles = otherPiles == null ? null : Array.AsReadOnly(otherPiles.ToArray());
            PlayRules = playRules;
            DiscardDrawUpgrades = discardDrawUpgrades == null ? null : Array.AsReadOnly(discardDrawUpgrades.ToArray());
            PendingCallbacks = Array.AsReadOnly((pendingCallbacks ?? Array.Empty<RoomCombatModel.QueuedCharacterTrigger>()).ToArray());
            DeferredChooseDiscard = deferredChooseDiscard; }
    }

    public static class CardSpellModel
    {
        internal const string PyreStewardAbilityId = "4f26edf3-6b37-4103-861f-3cdd7c7cf129";
        internal const string PyreAttackDamage = "DamagePerPyreAttack";

        internal static string? UnisolatedUiRangeReason(BattleTurnState state) => !state.UiRngIsolated &&
            state.PlayRules?.Cards.Any(card => card.Effects.Concat(card.OnCastEffects).Concat(card.OnUnplayedNegativeEffects)
                .Any(effect => QuantityTest(effect) && effect.Range != null && effect.Tests?.ShouldTest != false)) == true
                ? "Vanilla UI quantity tests consume Battle RNG at uncaptured frame boundaries; isolate UI RNG before battle simulation." : null;
        public static bool RequiresUnitTarget(IReadOnlyList<CardActionEffect> effects) =>
            effects.Any(effect => effect.Type != "HandUpgrade" && effect.Target == "DropTargetCharacter");

        // Native casting tests all requested effects against the unchanged pre-cast state.
        // Any success permits the cast, unless an explicitly mandatory effect fails.
        public static SpellCastCheck TestPlay(RoomCombatState source, IReadOnlyList<CardActionEffect> effects, int targetId,
            int sourceCardId = 0)
            => TestPlayCore(SingleRoom(source), source.RoomIndex, effects, targetId, fullTrain: false, sourceCardId: sourceCardId);

        public static SpellCastCheck TestPlay(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects, int targetId,
            BattlePlayRules? definitions = null, int selfUnitId = 0, int targetSpawnPointIndex = -1, int sourceCardId = 0)
            => TestPlayCore(source, roomIndex, effects, targetId, fullTrain: true, definitions, selfUnitId, targetSpawnPointIndex, sourceCardId);

        private static SpellCastCheck TestPlayCore(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int targetId, bool fullTrain, BattlePlayRules? definitions = null, int selfUnitId = 0, int targetSpawnPointIndex = -1,
            int sourceCardId = 0)
        {
            string? error = Validate(source, roomIndex, effects, targetId, fullTrain, selfUnitId, targetSpawnPointIndex, sourceCardId);
            if (error != null) return new SpellCastCheck(false, error);
            int sourceAttackUnitId = selfUnitId > 0 ? selfUnitId : targetId;
            if (effects.Any(effect => effect.Type == "DamagePerSourceAttack") &&
                !effects.TakeWhile(effect => effect.Type != "DamagePerSourceAttack")
                    .Any(effect => effect.Type == "Null" && effect.NullForwardSelf) &&
                (sourceAttackUnitId <= 0 || source.Rooms.SelectMany(item => item.Units).All(unit => unit.Id != sourceAttackUnitId)))
                return new SpellCastCheck(false, "Source-attack damage requires a captured caster unit.");
            RoomCombatState room = source.Rooms.Single(item => item.RoomIndex == roomIndex);
            CombatUnit? initial = room.Units.FirstOrDefault(unit => unit.Id == targetId);
            int dropPosition = DropPosition(room, initial);
            IReadOnlyList<int> last = Array.Empty<int>();
            bool passed = false;
            UnityRng testingRng = source.Context!.BattleRng;
            for (int index = 0; index < effects.Count; index++)
            {
                CardActionEffect effect = effects[index];
                if (effect.Tests?.ShouldTest == false) continue;
                CardTargets targets = Collect(source, roomIndex, effect, last, initial, dropPosition, index, definitions,
                    isTesting: true, selfUnitId: selfUnitId, sourceCardId: sourceCardId);
                if (!targets.Supported) return new SpellCastCheck(false, targets.UnsupportedReason);
                if (!CardTargetModel.IsRandom(effect.Target))
                {
                    string? damageTargetError = DamagePerHpTargetError(source, effect, targets, selfUnitId);
                    if (damageTargetError != null) return new SpellCastCheck(false, damageTargetError);
                }
                Remember(effect, index, targets, ref last);
                string? targetError = AttackTestError(source, roomIndex, effect);
                if (targetError != null) return new SpellCastCheck(false, targetError);
                CardActionEffect tested = effect;
                if (QuantityTest(effect) && effect.Type != "DamagePerSourceAttack") tested = Sample(effect, ref testingRng);
                int testCount = TestCount(source, effect, targets);
                if (testCount < 0) return new SpellCastCheck(false, "All-status adjustment requires complete propagation metadata.");
                bool valid = effect.Type == "AbilityTeleport"
                    ? UnitTeleportModel.CanPlay(source, selfUnitId, roomIndex, targetSpawnPointIndex) && DevotionModel.MeetsRequirements(source.Context, effect.Tests)
                    : (effect.Type != "DamagePerSourceAttack" || sourceAttackUnitId > 0 &&
                        source.Rooms.SelectMany(item => item.Units).Any(unit => unit.Id == sourceAttackUnitId)) &&
                        PassesTest(tested, testCount, source.Context!.AllScenarioBossesDead == true, source.Context, room.Preview, room,
                            PyreAlive(source, fullTrain), sourceCardId) && PassesTargetSubtype(source, effect, targets) &&
                        (effect.Type != "SacrificeOrFeed" || targets.UnitIds.FirstOrDefault() != selfUnitId);
                if (!valid && (effect.Tests?.FailToCast == true || effect.Type is "Sacrifice" or "Recursion"))
                    return new SpellCastCheck(false, battleRngAfterTests: testingRng);
                passed |= valid;
            }
            return new SpellCastCheck(passed, battleRngAfterTests: testingRng);
        }

        public static RoomCombatResult Apply(RoomCombatState source, IReadOnlyList<CardActionEffect> effects, int targetId, int sourceCardId = 0,
            int? playerCapacity = null, int? enemyCapacity = null, BattlePlayRules? definitions = null,
            Func<CombatContext, bool, RelicPyreAttackRefreshResult>? refreshPyre = null)
        {
            TrainSpellResult result = ApplyCore(SingleRoom(source), source.RoomIndex, effects, targetId, sourceCardId,
                playerCapacity, enemyCapacity, definitions, fullTrain: false, refreshPyre: refreshPyre);
            return new RoomCombatResult(result.State?.Rooms.Single(), result.Outcome, 0, result.Events.ToList(), result.UnsupportedReason);
        }

        public static TrainSpellResult Apply(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int targetId, int sourceCardId = 0, BattlePlayRules? definitions = null, IReadOnlyList<CardPileState>? otherPiles = null, int selfUnitId = 0)
            => ApplyCore(source, roomIndex, effects, targetId, sourceCardId, null, null, definitions, fullTrain: true, otherPiles, selfUnitId);

        internal static TrainSpellResult ApplyCardHoverEffects(TrainCombatState source, int roomIndex,
            IReadOnlyList<CardActionEffect> effects, int targetId, int sourceCardId, bool dropOverride, int mainEffectCount,
            IReadOnlyList<int>? onCastEffectGroupSizes) =>
            ApplyCore(source, roomIndex, effects, targetId, sourceCardId, null, null, null, fullTrain: true,
                previewDropOverride: dropOverride, effectGroupEnds: new[] { mainEffectCount }.Concat(
                    CardTriggerGroupModel.Ends(onCastEffectGroupSizes ?? (effects.Count == mainEffectCount ? Array.Empty<int>() :
                        new[] { effects.Count - mainEffectCount }), mainEffectCount)).ToArray());

        internal static RoomCombatResult ApplyRelicSelf(RoomCombatState source, CardActionEffect effect, int actorId)
        {
            if (effect.Target != "Self") return new RoomCombatResult(null, RoomOutcome.Unsupported, 0,
                new List<CombatEvent>(), "A local relic action must target its captured actor.");
            TrainSpellResult result = ApplyCore(SingleRoom(source), source.RoomIndex, new[] { effect }, 0, 0,
                null, null, null, fullTrain: false, selfUnitId: actorId, deferFinalCallbacks: true);
            return new RoomCombatResult(result.State?.Rooms.Single(), result.Outcome, 0, result.Events.ToList(),
                result.UnsupportedReason, pendingCallbacks: result.PendingCallbacks, retainedUnits: result.RetainedUnits);
        }

        internal static RoomCombatResult ApplyRoomPreCombat(RoomCombatState source, IReadOnlyList<CardActionEffect> effects,
            Func<CombatContext, bool, RelicPyreAttackRefreshResult>? refreshPyre)
        {
            // Damage still targets this room. Its death queue can refresh auras
            // and invoke callbacks elsewhere, so keep their physical rooms.
            var train = source.Context?.Enchantments is { AutomaticLifecycle: true } world
                ? EnchantmentWorldModel.Rebase(new TrainCombatState(world.Rooms.Select(room =>
                    room.RoomIndex == source.RoomIndex ? source : room.WithContext(source.Context)).ToArray(),
                    world.Movement, world.EnemySlotsPerRoom, source.Context)) : SingleRoom(source);
            var result = ApplyCore(train, source.RoomIndex, effects, 0, 0, null, null, null,
                fullTrain: false, refreshPyre: refreshPyre, duringRoomPreCombat: true);
            return new RoomCombatResult(result.State?.Rooms.Single(room => room.RoomIndex == source.RoomIndex),
                result.Outcome, 0, result.Events.ToList(), result.UnsupportedReason,
                retainedUnits: result.RetainedUnits);
        }

        internal static TrainSpellResult ApplyForCardPlay(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int targetId, int sourceCardId, BattlePlayRules definitions, IReadOnlyList<CardPileState>? otherPiles, int selfUnitId = 0,
            int targetSpawnPointIndex = -1, IReadOnlyList<CardRecursionSelection>? recursionSelections = null, bool onCastEffects = false,
            bool onUnplayedNegativeEffects = false, IReadOnlyList<ElixirMixSelection>? mixSelections = null,
            IReadOnlyList<int>? priorTargets = null, int? abilityRoomIndex = null, bool resolveLiveEffects = true,
            CombatUnit? retainedDropTarget = null, IReadOnlyList<int>? onCastEffectGroupSizes = null,
            IReadOnlyList<SummonChoiceSelection>? summonSelections = null,
            Action<int, CardActionEffect, CombatContext>? observeCardChoice = null,
            bool deferAsyncChooseDiscard = false)
        {
            string? groupError = CardTriggerGroupModel.Validate(onCastEffectGroupSizes, effects.Count);
            if (groupError != null) return UnsupportedTrain(groupError);
            CardPlayRule? groupedRule = onCastEffectGroupSizes == null ? null : definitions.Cards.FirstOrDefault(rule =>
                rule.DataId == source.Context?.FindCard(sourceCardId)?.DataId);
            if (onCastEffectGroupSizes != null && groupedRule == null)
                return UnsupportedTrain("Grouped OnCast requires its captured card definition.");
            if (onUnplayedNegativeEffects && source.Context?.FindCard(sourceCardId) is { PlayedRoomUnitIds: not null } unplayed &&
                source.Rooms.FirstOrDefault(room => room.RoomIndex == roomIndex) is RoomCombatState unplayedRoom)
            {
                // ApplyEffects caches the room before testing whether the player
                // played the source card, including unplayed previews after draw.
                source = WithContext(source, source.Context.WithCard(unplayed.WithPlayedRoomUnits(unplayedRoom.Units
                    .Where(unit => unit.Health > 0 && unit.IsSpawning != true).Select(unit => unit.Id).ToArray())));
            }
            if (onCastEffects && retainedDropTarget?.Id == targetId && retainedDropTarget.Health <= 0 &&
                priorTargets?.Contains(targetId) == true && !source.Rooms.SelectMany(room => room.Units).Any(unit => unit.Id == targetId) &&
                CardMoonUpgradeModel.RetiredStarstruckTarget(source.Context?.FindCard(sourceCardId), effects))
            {
                // CheckTargetsOverride keeps the original drop-point object even
                // after damage removes it from the room. Apply the original Daze
                // to that private reference, including normal Juice/statistics.
                // It must never become a live room occupant again.
                RoomCombatState room = source.Rooms.Single(item => item.RoomIndex == roomIndex);
                var frame = room.WithUnits(room.Units.Concat(new[] { retainedDropTarget }).ToArray());
                RoomCombatResult applied = StatusApplicationModel.ApplyRetained(frame, targetId, effects[0].Statuses[0], sourceCardId);
                if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                CombatUnit updated = applied.State!.Units.Single(unit => unit.Id == targetId);
                return new TrainSpellResult(WithContext(source, applied.State.Context!.AfterCardEffects()), applied.Outcome, applied.Events,
                    collections: new[] { new SpellTargetCollection(0, new[] { targetId }) }, otherPiles: otherPiles,
                    retainedUnits: new[] { updated }, pendingCallbacks: applied.PendingCallbacks);
            }
            return ApplyCore(source, roomIndex, effects, targetId, sourceCardId, null, null, definitions, true, otherPiles,
                selfUnitId, deferFinalCallbacks: true, targetSpawnPointIndex: targetSpawnPointIndex,
                recursionSelections: recursionSelections, onCastEffects: onCastEffects,
                onUnplayedNegativeEffects: onUnplayedNegativeEffects, mixSelections: mixSelections, summonSelections: summonSelections,
                priorTargets: priorTargets, playerActionPhase: true, abilityRoomIndex: abilityRoomIndex,
                resolveLiveEffects: resolveLiveEffects, observeCardChoice: observeCardChoice,
                effectGroupEnds: onCastEffectGroupSizes == null ? null : CardTriggerGroupModel.Ends(onCastEffectGroupSizes),
                previewDropOverride: groupedRule == null ? null : groupedRule.Effects.Any(effect =>
                    effect.Target is "DropTargetCharacter" or "RoomExceptDropTarget" or "Self"),
                deferAsyncChooseDiscard: deferAsyncChooseDiscard);
        }

        internal static TrainSpellResult ApplyDeferredChooseDiscard(TrainCombatState source, int roomIndex,
            CardActionEffect effect, int effectIndex, int sourceCardId, BattlePlayRules? definitions,
            IReadOnlyList<CardPileState>? otherPiles, int? selectedCardId,
            Action<int, CardActionEffect, CombatContext>? observeCardChoice = null)
        {
            TrainCombatState state = source;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            var events = new List<CombatEvent>();
            HandRemovalResult Treasure(CombatContext context, int cardId)
            {
                if (definitions == null)
                    return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0,
                        "Treasure casting requires complete definitions.");
                TrainSpellResult cast = IndirectSpellModel.Apply(WithContext(state, context), cardId, definitions);
                if (!cast.Supported) return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0, cast.UnsupportedReason);
                state = cast.State!;
                events.AddRange(cast.Events);
                if (cast.Outcome != RoomOutcome.Exchanged) outcome = cast.Outcome;
                return new HandRemovalResult(state.Context, state.Context!.OtherPiles, Array.Empty<CardToken>(), 0);
            }
            CombatContext inputContext = otherPiles == null ? state.Context! : state.Context!.WithOtherPiles(otherPiles);
            observeCardChoice?.Invoke(effectIndex, effect, inputContext);
            CardChooseDiscardResult chosen = CardChooseDiscardModel.Apply(inputContext, effect, sourceCardId,
                effectIndex, definitions, roomIndex, selectedCardId, onTreasure: Treasure);
            if (!chosen.Supported) return UnsupportedTrain(chosen.UnsupportedReason!);
            state = WithContext(state, chosen.Context!);
            return new TrainSpellResult(state, outcome, events, otherPiles: chosen.OtherPiles ?? state.Context!.OtherPiles);
        }

        internal static TrainSpellResult ApplyCachedEffects(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int sourceCardId, int selfUnitId, BattlePlayRules? definitions) =>
            ApplyCore(source, roomIndex, effects, 0, sourceCardId, null, null, definitions, true,
                selfUnitId: selfUnitId, resolveLiveEffects: false);

        internal static TrainSpellResult ApplyBeforePlayCorruption(TrainCombatState source, int roomIndex,
            IReadOnlyList<CardActionEffect> effects, int sourceCardId, BattlePlayRules definitions) =>
            ApplyCore(source, roomIndex, effects, 0, sourceCardId, null, null, definitions, fullTrain: true,
                playerActionPhase: true, resolveLiveEffects: false);

        internal static TrainSpellResult ApplyAfterSpawn(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int sourceCardId, int selfUnitId, BattlePlayRules definitions) =>
            ApplyCore(source, roomIndex, effects, 0, sourceCardId, null, null, definitions, true,
                selfUnitId: selfUnitId, deferFinalCallbacks: true, playerActionPhase: true, resolveLiveEffects: false);

        internal static TrainSpellResult ApplyNativeDamageStep(TrainCombatState source, int roomIndex, int targetId, int damage,
            int sourceCardId, IReadOnlyList<RoomCombatModel.QueuedCharacterTrigger> pendingDeaths, int attackerUnitId = 0,
            Action<RoomCombatModel.QueuedCharacterTrigger>? enqueueCharacterTrigger = null,
            Func<TrainCombatState, TrainCombatState?>? drainQueuedTriggers = null,
            Func<int, CombatUnit?>? getRetainedUnit = null, bool centerPhysicalRemovals = true)
        {
            TrainCombatState state = source;
            RelicPyreAttackRefreshResult Refresh(CombatContext context, bool placement) => RefreshTrain(ref state, context, placement);
            RoomCombatState? initial = source.Rooms.FirstOrDefault(room => room.RoomIndex == roomIndex);
            RoomCombatState? attackerRoom = attackerUnitId > 0
                ? source.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == attackerUnitId)) : null;
            CombatUnit? attacker = attackerRoom?.Units.FirstOrDefault(unit => unit.Id == attackerUnitId);
            bool externalAttacker = attacker != null && attackerRoom!.RoomIndex != roomIndex;
            if (initial == null || source.Context?.SpawnPoints == null || !source.Context.NextUnitId.HasValue ||
                attackerUnitId > 0 && attacker == null ||
                pendingDeaths.Any(queued => !source.Rooms.Any(room => room.RoomIndex == queued.RoomIndex) ||
                queued.Kind != "OnDeath" || !queued.DeferUntilRemoval || queued.Unit.Health > 0 || queued.Unit.Id <= 0 ||
                queued.Unit.DeathState?.HasFinishedDying != true || queued.Unit.Id >= source.Context.NextUnitId ||
                source.Rooms.Any(room => room.Units.Any(unit => unit.Id == queued.Unit.Id))) ||
                pendingDeaths.Select(queued => queued.Unit.Id).Distinct().Count() != pendingDeaths.Count)
                return UnsupportedTrain("Invalid global spell damage phase.");
            (int RoomIndex, CombatUnit Unit)[] Targets(TrainCombatState frame, int localRoom, int excludedId = 0) =>
                frame.Rooms.Where(room => room.RoomIndex != localRoom).SelectMany(room => room.Units
                    .Where(unit => unit.Id != excludedId).Select(unit => (room.RoomIndex, unit))).ToArray();
            void MergeBorrowed(RoomCombatResult result, IReadOnlyList<(int RoomIndex, CombatUnit Unit)> borrowed)
            {
                foreach (var target in borrowed)
                {
                    CombatUnit changed = result.RetainedUnits.Single(unit => unit.Id == target.Unit.Id);
                    state = ReplaceExternalActor(state, target.RoomIndex, changed);
                }
            }
            var borrowedTargets = Targets(source, roomIndex, externalAttacker ? attackerUnitId : 0);
            var deferredDeaths = pendingDeaths.ToList();
            var settledActors = new Dictionary<int, CombatUnit>();
            void RetainSettled(RoomCombatResult result)
            {
                foreach (var unit in result.RetainedUnits)
                    if (ActorIsLive(unit)) settledActors.Remove(unit.Id);
                    else settledActors[unit.Id] = unit;
            }
            RoomCombatResult FinishQueue(RoomCombatResult checkpoint)
            {
                state = ReplaceRoom(state, checkpoint.State!);
                MergeBorrowed(checkpoint, borrowedTargets);
                if (externalAttacker)
                    state = ReplaceExternalActor(state, attackerRoom!.RoomIndex,
                        checkpoint.RetainedUnits.Single(unit => unit.Id == attackerUnitId));
                if (drainQueuedTriggers != null)
                {
                    TrainCombatState? drainedState = drainQueuedTriggers(state);
                    if (drainedState == null)
                        return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, [], "Queued spell callbacks failed before deferred deaths.");
                    state = drainedState;
                }
                var queue = deferredDeaths.ToList(); deferredDeaths.Clear();
                var events = new List<CombatEvent>();
                RoomOutcome outcome = RoomOutcome.Exchanged;
                string? error = null;
                RoomCombatState RestoreUnfinished(RoomCombatResult result) => new RoomCombatState(result.State!.RoomIndex,
                    result.State.Deployment, result.State.Units.Concat(result.RetainedUnits.Where(unit => unit.Health <= 0 &&
                        unit.DeathState?.HasFinishedDying == false)).ToArray(), result.State.ExternalInteractions, result.State.Context,
                    result.State.Preview, result.State.ActiveCompanionBossIds);
                bool drained = RoomCombatModel.DrainCharacterQueue(queue, queued =>
                {
                    RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == queued.RoomIndex);
                    var borrowed = Targets(state, room.RoomIndex);
                    var fired = RoomCombatModel.ApplyQueuedCharacterTrigger(room, queued, queue.Add, refreshPyre: Refresh,
                        externalTargets: borrowed);
                    if (!fired.Supported) { error = fired.UnsupportedReason; return false; }
                    RetainSettled(fired);
                    state = ReplaceRoom(state, RestoreUnfinished(fired)); events.AddRange(fired.Events);
                    MergeBorrowed(fired, borrowed);
                    if (fired.Outcome != RoomOutcome.Exchanged) outcome = fired.Outcome;
                    return true;
                }, queued =>
                {
                    RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == queued.RoomIndex);
                    bool lastInTeam = !queue.Any(item => item.Kind == "OnDeath" && item.Unit.Team == queued.Unit.Team &&
                        item.Unit.Id > queued.Unit.Id);
                    var returned = lastInTeam && centerPhysicalRemovals ? RoomCombatModel.SettleQueuedSpawnerAndCenter(room, queued.Unit, refreshPyre: Refresh) :
                        RoomCombatModel.SettleQueuedSpawner(room, queued.Unit, refreshPyre: Refresh);
                    if (!returned.Supported) { error = returned.UnsupportedReason; return false; }
                    RetainSettled(returned);
                    state = ReplaceRoom(state, RestoreUnfinished(returned)); events.AddRange(returned.Events);
                    return true;
                }, () =>
                {
                    TrainCombatResult updated = EnchantmentWorldModel.UpdateAll(state, queue.Add);
                    if (!updated.Supported) { error = updated.UnsupportedReason; return false; }
                    state = updated.State!; return true;
                }, () => state.Context, message => error = message);
                CombatUnit? updatedAttacker = externalAttacker
                    ? state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == attackerUnitId) ?? getRetainedUnit?.Invoke(attackerUnitId)
                    : null;
                if (externalAttacker && updatedAttacker == null)
                    error ??= "External spell attacker was lost while draining deferred deaths.";
                // Keep the outer damage engine's borrowed roster in sync with
                // cross-floor changes made while draining earlier deaths.
                var updatedTargets = new List<CombatUnit>();
                foreach (var target in borrowedTargets)
                {
                    CombatUnit? updated = state.Rooms.Single(room => room.RoomIndex == target.RoomIndex).Units
                        .FirstOrDefault(unit => unit.Id == target.Unit.Id);
                    if (updated == null) error ??= "External spell target was lost while draining deferred deaths.";
                    else updatedTargets.Add(updated);
                }
                if (updatedAttacker != null) updatedTargets.Add(updatedAttacker);
                return new RoomCombatResult(drained && error == null ? state.Rooms.Single(room => room.RoomIndex == roomIndex) : null,
                    drained && error == null ? outcome : RoomOutcome.Unsupported, 0, events, error,
                    retainedUnits: updatedTargets);
            }
            RoomCombatResult SettleDamageCallbacks(RoomCombatResult checkpoint)
            {
                RoomCombatResult settled = FinishQueue(checkpoint);
                if (!settled.Supported) return settled;
                var removed = new List<CombatUnit>();
                var unfinished = new List<CombatUnit>();
                foreach (CombatUnit previous in checkpoint.State!.Units.Where(unit => !settled.State!.Units.Any(current => current.Id == unit.Id)))
                {
                    CombatUnit? retained = getRetainedUnit?.Invoke(previous.Id);
                    var point = state.Context?.SpawnPoints?.Units.FirstOrDefault(item => item.UnitId == previous.Id)?.Current;
                    if (retained?.Health <= 0 && retained.DeathState?.HasFinishedDying == false && point?.RoomIndex == roomIndex)
                    { unfinished.Add(retained); continue; }
                    if (retained?.DeathState?.HasFinishedDying != true ||
                        point != null)
                        return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, [],
                            "External damage callback moved or removed a local actor without retained completed-death state: id=" + previous.Id +
                            "; hp=" + previous.Health + "; finished=" + previous.DeathState?.HasFinishedDying +
                            "; retained=" + (retained == null ? "null" : retained.Health + "/" + retained.DeathState?.HasFinishedDying) +
                            "; physical=" + state.Context?.SpawnPoints?.Units.FirstOrDefault(point => point.UnitId == previous.Id)?.Current?.RoomIndex);
                    removed.Add(retained);
                }
                RoomCombatState restored = settled.State!.WithUnits(settled.State.Units.Concat(unfinished).ToArray());
                state = ReplaceRoom(state, restored);
                return new RoomCombatResult(restored, settled.Outcome, settled.Rounds, settled.Events.ToList(),
                    pendingCallbacks: settled.PendingCallbacks, retainedUnits: settled.RetainedUnits.Concat(removed).ToArray(), dispatches: settled.Dispatches);
            }
            var applied = RoomCombatModel.ApplyNativeCardDamageAfterTraits(initial, targetId, damage, sourceCardId,
                attackerUnitId,
                pendingDeaths.Count == 0 ? null : FinishQueue, refreshPyre: Refresh,
                externalActor: externalAttacker ? attacker : null,
                externalActorRoomIndex: externalAttacker ? attackerRoom!.RoomIndex : -1,
                enqueueCharacterTrigger: externalAttacker ? enqueueCharacterTrigger : null, externalTargets: borrowedTargets,
                centerPhysicalRemovals: centerPhysicalRemovals,
                settleDamageCallbacks: externalAttacker && drainQueuedTriggers != null && source.Context?.Statistics?.MonsterDamage != null
                    ? SettleDamageCallbacks : null);
            if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
            state = ReplaceRoom(state, applied.State!);
            MergeBorrowed(applied, borrowedTargets);
            var retainedUnits = applied.RetainedUnits.ToList();
            // Earlier victims can finish their OnDeath/removal callbacks inside
            // this victim's damage queue. Preserve their final transient state.
            retainedUnits.RemoveAll(unit => settledActors.ContainsKey(unit.Id));
            retainedUnits.AddRange(settledActors.Values);
            var borrowedIds = borrowedTargets.Select(target => target.Unit.Id).ToHashSet();
            retainedUnits.RemoveAll(unit => borrowedIds.Contains(unit.Id) && ActorIsLive(unit));
            if (externalAttacker)
            {
                CombatUnit? updatedAttacker = retainedUnits.FirstOrDefault(unit => unit.Id == attackerUnitId);
                if (updatedAttacker == null)
                    return UnsupportedTrain("Native spell damage did not retain its remote source actor.");
                state = ReplaceExternalActor(state, attackerRoom!.RoomIndex, updatedAttacker);
                retainedUnits.RemoveAll(unit => unit.Id == attackerUnitId);
                if (!ActorIsLive(updatedAttacker)) retainedUnits.Add(updatedAttacker);
            }
            return new TrainSpellResult(state, applied.Outcome, applied.Events, otherPiles: state.Context!.OtherPiles,
                pendingCallbacks: applied.PendingCallbacks, retainedUnits: retainedUnits);
        }

        private static RelicPyreAttackRefreshResult RefreshTrain(ref TrainCombatState state, CombatContext context, bool placement)
        {
            TrainCombatResult changed = RelicResourceModel.RefreshPyreAttack(WithContext(state, context), placement);
            if (!changed.Supported) return new RelicPyreAttackRefreshResult(null, null, changed.UnsupportedReason);
            state = changed.State!;
            return new RelicPyreAttackRefreshResult(state.Context, state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.IsPyre));
        }

        private static TrainSpellResult ApplyCore(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int targetId, int sourceCardId, int? playerCapacity, int? enemyCapacity, BattlePlayRules? definitions, bool fullTrain,
            IReadOnlyList<CardPileState>? otherPiles = null, int selfUnitId = 0, bool deferFinalCallbacks = false,
            Func<CombatContext, bool, RelicPyreAttackRefreshResult>? refreshPyre = null, int targetSpawnPointIndex = -1,
            IReadOnlyList<CardRecursionSelection>? recursionSelections = null, bool onCastEffects = false,
            bool onUnplayedNegativeEffects = false, IReadOnlyList<ElixirMixSelection>? mixSelections = null,
            IReadOnlyList<int>? priorTargets = null, bool playerActionPhase = false, bool resolveLiveEffects = true,
            int? abilityRoomIndex = null, bool duringRoomPreCombat = false,
            bool? previewDropOverride = null, IReadOnlyList<int>? effectGroupEnds = null,
            IReadOnlyList<SummonChoiceSelection>? summonSelections = null,
            Action<int, CardActionEffect, CombatContext>? observeCardChoice = null,
            bool deferAsyncChooseDiscard = false)
        {
            if (summonSelections?.Any(selection => selection.EffectIndex < 0 || selection.EffectIndex >= effects.Count ||
                    effects[selection.EffectIndex].Type != "SummonChoice" || string.IsNullOrEmpty(selection.CardDataId)) == true ||
                summonSelections?.GroupBy(selection => selection.EffectIndex).Any(group => group.Count() != 1) == true)
                return IllegalSummon("Invalid or duplicate summon-choice input.");
            string? selectionError = CardRecursionModel.ValidateSelections(effects, recursionSelections);
            if (selectionError != null) return UnsupportedTrain(selectionError);
            if (mixSelections?.Any(selection => selection.MixNumber < 0 || selection.ChoiceIndex < 0 ||
                    selection.EffectIndex < 0 || selection.EffectIndex >= effects.Count ||
                    effects[selection.EffectIndex].Type is not ("Mix" or "CraftSpike")) == true ||
                mixSelections?.GroupBy(selection => (selection.EffectIndex, selection.MixNumber))
                    .Any(group => group.Count() != 1) == true)
                return UnsupportedTrain("Mix requires one captured draft choice per effect and repetition.");
            string? error = Validate(source, roomIndex, effects, targetId, fullTrain, selfUnitId, targetSpawnPointIndex, sourceCardId);
            if (error != null) return UnsupportedTrain(error);
            int sourceAttackUnitId = selfUnitId > 0 ? selfUnitId : targetId;
            if (effects.Any(effect => effect.Type == "DamagePerSourceAttack") &&
                !effects.TakeWhile(effect => effect.Type != "DamagePerSourceAttack")
                    .Any(effect => effect.Type == "Null" && effect.NullForwardSelf) &&
                (sourceAttackUnitId <= 0 || source.Rooms.SelectMany(item => item.Units).All(unit => unit.Id != sourceAttackUnitId)))
                return UnsupportedTrain("Source-attack damage requires a captured caster unit.");
            RoomCombatState selected = source.Rooms.Single(item => item.RoomIndex == roomIndex);
            CombatUnit? initial = selected.Units.FirstOrDefault(unit => unit.Id == targetId);
            int dropPosition = DropPosition(selected, initial);
            TrainCombatState state = WithContext(source, source.Context!);
            IReadOnlyList<int> last = priorTargets ?? Array.Empty<int>();
            var events = new List<CombatEvent>();
            var collections = new List<SpellTargetCollection>();
            var pendingDeadRooms = new Dictionary<int, int>();
            var positions = CardTargetModel.Positions(state);
            int? focusedRoom = roomIndex;
            bool separateMoonTriggerRooms = onCastEffects && source.Context?.FindCard(sourceCardId) is CardInstanceState moonSpell &&
                CardMoonUpgradeModel.SeparateCastRooms(moonSpell) &&
                definitions?.Cards.FirstOrDefault(rule => rule.DataId == moonSpell.DataId)?.OnCastEffects.Count == 0;
            RoomOutcome outcome = RoomOutcome.Exchanged;
            bool bossDead = source.Context!.AllScenarioBossesDead == true;
            CardInstanceState? resolvingCard = source.Context.FindCard(sourceCardId);
            CardPileState[]? piles = (otherPiles ?? source.Context.OtherPiles)?.ToArray();
            if (piles != null) state = WithContext(state, state.Context!.WithOtherPiles(piles));
            var deferredExhaustion = new HashSet<int>();
            var callbacks = new List<RoomCombatModel.QueuedCharacterTrigger>();
            var retained = new Dictionary<int, CombatUnit>();
            int lastSacrificedUnitId = 0;
            string? routingError = null;
            (int Index, CardActionEffect Effect)? deferredChooseDiscard = null;
            HandRemovalResult Treasure(CombatContext context, int cardId)
            {
                if (definitions == null || callbacks.Count > 0 || pendingDeadRooms.Count > 0)
                    return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0,
                        "Treasure casting requires complete definitions and a settled preceding effect queue.");
                TrainSpellResult cast = IndirectSpellModel.Apply(WithContext(state, context), cardId, definitions);
                if (!cast.Supported) return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0, cast.UnsupportedReason);
                state = cast.State!;
                events.AddRange(cast.Events);
                if (cast.Outcome != RoomOutcome.Exchanged) outcome = cast.Outcome;
                return new HandRemovalResult(state.Context, state.Context!.OtherPiles, Array.Empty<CardToken>(), 0);
            }
            RelicPyreAttackRefreshResult Refresh(CombatContext context, bool placement)
            {
                if (!fullTrain && refreshPyre != null)
                {
                    RelicPyreAttackRefreshResult outer = refreshPyre(context, placement);
                    if (outer.Supported) state = WithContext(state, outer.Context!);
                    return outer;
                }
                TrainCombatResult changed = RelicResourceModel.RefreshPyreAttack(WithContext(state, context), placement);
                if (!changed.Supported) return new RelicPyreAttackRefreshResult(null, null, changed.UnsupportedReason);
                state = changed.State!;
                return new RelicPyreAttackRefreshResult(state.Context, state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.IsPyre));
            }
            int applicationsLeft = 1, initializedEffect = -1;
            // Keep the source effect index while native damage applications repeat. Existing
            // continue paths finish one application; the next pass recollects the live front.
            for (int index = 0; index < effects.Count; index += --applicationsLeft <= 0 ? 1 : 0)
            {
                if (initializedEffect != index) applicationsLeft = 1;
                CardActionEffect effect = effects[index];
                // Each effect reads the card's live modifiers, including earlier hand upgrades.
                if (resolveLiveEffects && definitions != null && sourceCardId > 0 && state.Context!.CardInstances != null)
                {
                    CardInstanceState? card = state.Context.FindCard(sourceCardId) ?? resolvingCard;
                    CardPlayRule? rule = definitions.Cards.FirstOrDefault(item => item.DataId == card?.DataId);
                    CardPlayRule? resolvedRule = card == null || rule == null ? null : CardModifierModel.Resolve(rule, card);
                    IReadOnlyList<CardActionEffect>? sourceEffects = onUnplayedNegativeEffects ? rule?.OnUnplayedNegativeEffects :
                        onCastEffects ? rule?.OnCastEffects : rule?.Effects;
                    IReadOnlyList<CardActionEffect>? resolvedEffects = onUnplayedNegativeEffects ? resolvedRule?.OnUnplayedNegativeEffects :
                        onCastEffects ? resolvedRule?.OnCastEffects : resolvedRule?.Effects;
                    if (sourceEffects == null || resolvedEffects == null || resolvedEffects.Count != effects.Count)
                        return UnsupportedTrain("Missing live spell effect definition.");
                    // These native effects read GetUnmodifiedIntInRange, so card damage upgrades do not change their multipliers.
                    effect = index < sourceEffects.Count && (effect.Type == "DamagePerSourceAttack" || effect.Type == "DamagePerHp")
                        ? sourceEffects[index] : resolvedEffects[index];
                    resolvingCard = card;
                }
                if (effect.Type == "RoomAbilityBumpToCurrentRoom")
                {
                    if (!abilityRoomIndex.HasValue) return UnsupportedTrain("Pulley movement requires its activating room.");
                    effect = RoomAbilityModel.ResolveEffect(effect, abilityRoomIndex.Value, roomIndex);
                }
                if (effect.Type == "ReplayTrigger")
                {
                    TrainSpellResult replay = BattleTriggerReplayModel.Apply(state, roomIndex, effect.UnitTriggerKind!, selfUnitId, definitions);
                    if (!replay.Supported) return replay;
                    state = replay.State!; events.AddRange(replay.Events); piles = state.Context!.OtherPiles?.ToArray();
                    if (replay.Outcome != RoomOutcome.Exchanged) { outcome = replay.Outcome; break; }
                    continue;
                }
                if (effect.Type == "UpgradeDeckSpells")
                {
                    bool unplayedTitanCurse = onUnplayedNegativeEffects &&
                        state.Context!.FindCard(sourceCardId)?.DataId == "17fef621-2bb7-4847-b41d-52a89795c784";
                    DeckSpellUpgradeResult upgraded = DeckSpellUpgradeModel.Apply(state.Context!, effect, definitions, unplayedTitanCurse);
                    if (!upgraded.Supported) return UnsupportedTrain(upgraded.UnsupportedReason!);
                    state = WithContext(state, upgraded.Context!);
                    continue;
                }
                if (effect.Type == "MergeEquipment")
                {
                    if (selected.Preview) continue;
                    CardRecursionSelection? choice = recursionSelections?.FirstOrDefault(selection => selection.EffectIndex == index);
                    CardGenerationResult merged = EquipmentMergeModel.Apply(state.Context!, effect.EquipmentMerge!, choice?.CardInstanceIds,
                        definitions, effect.Upgrade);
                    if (!merged.Supported) return UnsupportedTrain(merged.UnsupportedReason!);
                    state = WithContext(state, merged.Context!); piles = state.Context!.OtherPiles?.ToArray();
                    continue;
                }
                if (effect.Type == "Unbox")
                {
                    if (selected.Preview) continue;
                    CardGenerationResult unboxed = SmallBoxModel.Apply(state.Context!, sourceCardId);
                    if (!unboxed.Supported) return UnsupportedTrain(unboxed.UnsupportedReason!);
                    state = WithContext(state, unboxed.Context!); piles = state.Context!.OtherPiles?.ToArray();
                    continue;
                }
                if (effect.Type == "MixRandom")
                {
                    if (selected.Preview) continue;
                    CardGenerationResult mixed = ElixirRandomMixModel.Apply(state.Context!, definitions?.Elixirs, effect.Value);
                    if (!mixed.Supported) return UnsupportedTrain(mixed.UnsupportedReason!);
                    state = WithContext(state, mixed.Context!); piles = state.Context!.OtherPiles?.ToArray();
                    continue;
                }
                if (effect.Type == "Mix")
                {
                    if (selected.Preview) continue;
                    ElixirMixPlan plan = ElixirMixModel.Plan(state.Context!, effect.Value);
                    if (!plan.Supported) return UnsupportedTrain(plan.UnsupportedReason!);
                    state = WithContext(state, plan.Context!);
                    for (int mixNumber = 0; mixNumber < plan.Amounts.Count; mixNumber++)
                    {
                        ElixirMixSelection? choice = mixSelections?.FirstOrDefault(selection =>
                            selection.EffectIndex == index && selection.MixNumber == mixNumber);
                        CardGenerationResult mixed = ElixirMixModel.Apply(state.Context!, definitions?.Elixirs,
                            plan.Amounts[mixNumber], choice?.ChoiceIndex ?? -1);
                        if (!mixed.Supported) return UnsupportedTrain(mixed.UnsupportedReason!);
                        state = WithContext(state, mixed.Context!);
                        piles = state.Context!.OtherPiles?.ToArray();
                    }
                    continue;
                }
                if (effect.Type == "CraftSpike")
                {
                    if (selected.Preview || bossDead) continue;
                    int choice = mixSelections?.FirstOrDefault(selection => selection.EffectIndex == index && selection.MixNumber == 0)?.ChoiceIndex ?? -1;
                    CardGenerationResult crafted = SpikeCraftModel.Apply(state.Context!, effect, choice);
                    if (!crafted.Supported) return UnsupportedTrain(crafted.UnsupportedReason!);
                    state = WithContext(state, crafted.Context!);
                    continue;
                }
                if (effect.Type == "CopyLastTurn")
                {
                    CardGenerationResult copied = CardLastTurnCopyModel.Apply(state.Context!, effect);
                    if (!copied.Supported) return UnsupportedTrain(copied.UnsupportedReason!);
                    state = WithContext(state, copied.Context!);
                    continue;
                }
                if (effect.Type == "GenerateUpgradedCopy")
                {
                    if (effect.Generation == null) return UnsupportedTrain("Missing upgraded-copy generation definition.");
                    CardGenerationResult copied = CardGenerationModel.Apply(state.Context!, effect.Generation, sourceCardId);
                    if (!copied.Supported) return UnsupportedTrain(copied.UnsupportedReason!);
                    state = WithContext(state, copied.Context!);
                    continue;
                }
                if (effect.Target == "FrontInRoomAndRoomAbove" && !focusedRoom.HasValue)
                    return UnsupportedTrain("Room-and-above selection requires uncaptured trigger focus rules.");
                if (separateMoonTriggerRooms && !focusedRoom.HasValue)
                    return UnsupportedTrain("Separate moon upgrade triggers require known native notification focus.");
                int collectionRoom = effect.Target == "FrontInRoomAndRoomAbove" || separateMoonTriggerRooms ? focusedRoom!.Value : roomIndex;
                if (separateMoonTriggerRooms && state.Context!.FindCard(sourceCardId) is CardInstanceState triggerCard &&
                    triggerCard.PlayedRoomUnitIds != null)
                    state = WithContext(state, state.Context.WithCard(triggerCard.WithPlayedRoomUnits(
                        state.Rooms.Single(room => room.RoomIndex == collectionRoom).Units
                            .Where(unit => unit.Health > 0 && unit.IsSpawning != true).Select(unit => unit.Id).ToArray())));
                CardTargets targets = Collect(state, collectionRoom, effect, last, initial, dropPosition, index, definitions, isTesting: true,
                    pendingDeadRooms: pendingDeadRooms, positions: positions, selfUnitId: selfUnitId, sourceCardId: sourceCardId,
                    lastSacrificedUnitId: lastSacrificedUnitId, hasPriorTargets: priorTargets != null,
                    retainedSelf: retained.GetValueOrDefault(selfUnitId), previewDropOverride: previewDropOverride,
                    retainedDropTarget: initial == null ? null : retained.GetValueOrDefault(initial.Id));
                if (!targets.Supported) return UnsupportedTrain(targets.UnsupportedReason!);
                string? damageTargetError = null;
                if (!CardTargetModel.IsRandom(effect.Target))
                {
                    damageTargetError = DamagePerHpTargetError(state, effect, targets, selfUnitId);
                    if (damageTargetError != null) return UnsupportedTrain(damageTargetError);
                }
                Remember(effect, index, targets, ref last, rememberFirst: !onCastEffects || effectGroupEnds == null,
                    dropOverride: previewDropOverride ?? true);
                // Runtime tests every effect, even if its initial casting test was disabled.
                string? targetError = AttackTestError(state, collectionRoom, effect);
                if (targetError != null) return UnsupportedTrain(targetError);
                CardActionEffect tested = effect;
                if (QuantityTest(effect) && effect.Type != "DamagePerSourceAttack")
                {
                    UnityRng testingRng = RuntimeRng(state);
                    tested = Sample(effect, ref testingRng);
                    state = WithRuntimeRng(state, testingRng);
                }
                int testCount = TestCount(state, effect, targets);
                if (testCount < 0) return UnsupportedTrain("All-status adjustment requires complete propagation metadata.");
                bool passes = effect.Type == "AbilityTeleport"
                    ? UnitTeleportModel.CanPlay(state, selfUnitId, roomIndex, targetSpawnPointIndex) && DevotionModel.MeetsRequirements(state.Context, effect.Tests)
                    : PassesTest(tested, testCount, bossDead, state.Context, selected.Preview,
                        state.Rooms.Single(room => room.RoomIndex == roomIndex), PyreAlive(state, fullTrain), sourceCardId) &&
                        PassesTargetSubtype(state, effect, targets) &&
                        (effect.Type != "SacrificeOrFeed" || targets.UnitIds.FirstOrDefault() != selfUnitId);
                if (!passes)
                {
                    if (index == 0 && CardTargetModel.IsRandom(effect.Target) && targets.UnitIds.Count > 0 && effect.Tests?.CancelSubsequent != true &&
                        effects.Skip(1).Any(next => next.Target.Contains("LastTargeted")))
                        return UnsupportedTrain("A skipped first random effect retains uncaptured test-stream target history.");
                    if (effect.Tests?.CancelSubsequent == true)
                    {
                        // Native cancellation stops this effect group; later
                        // OnCast groups still execute in their original order.
                        int end = effectGroupEnds?.FirstOrDefault(boundary => boundary > index) ?? effects.Count;
                        if (end > index && end < effects.Count)
                        { index = end - 1; applicationsLeft = 1; }
                        else break;
                    }
                    continue;
                }
                targets = Collect(state, collectionRoom, effect, last, initial, dropPosition, index, definitions,
                    pendingDeadRooms: pendingDeadRooms, positions: positions, selfUnitId: selfUnitId, sourceCardId: sourceCardId,
                    lastSacrificedUnitId: lastSacrificedUnitId, hasPriorTargets: priorTargets != null,
                    retainedSelf: retained.GetValueOrDefault(selfUnitId), previewDropOverride: previewDropOverride,
                    retainedDropTarget: initial == null ? null : retained.GetValueOrDefault(initial.Id));
                if (!targets.Supported) return UnsupportedTrain(targets.UnsupportedReason!);
                damageTargetError = DamagePerHpTargetError(state, effect, targets, selfUnitId);
                if (damageTargetError != null) return UnsupportedTrain(damageTargetError);
                collections.Add(new SpellTargetCollection(index, targets.UnitIds));
                Remember(effect, index, targets, ref last, rememberFirst: !onCastEffects || effectGroupEnds == null,
                    dropOverride: previewDropOverride ?? true);
                if (targets.BattleRng.HasValue)
                    state = WithContext(state, state.Context!.WithBattleRng(targets.BattleRng.Value));
                if (initializedEffect != index)
                {
                    initializedEffect = index;
                    StatisticQueryResult applications = CardEffectApplicationsModel.Count(state.Context!, sourceCardId, effect);
                    if (!applications.Supported) return UnsupportedTrain(applications.UnsupportedReason!);
                    state = WithContext(state, applications.Context!);
                    applicationsLeft = applications.Value;
                    if (applicationsLeft <= 0) continue;
                }
                if (effect.Type == "SummonChoice")
                {
                    if (selected.Preview) continue;
                    if (applicationsLeft > 1) return UnsupportedTrain("Repeated summon-choice applications require occurrence-specific native inputs.");
                    var choiceRule = effect.SummonChoice!;
                    var room = state.Rooms.Single(item => item.RoomIndex == roomIndex);
                    var draft = SummonChoiceModel.Plan(room, choiceRule, state.Context!.BattleRng);
                    if (!draft.Supported) return UnsupportedTrain(draft.UnsupportedReason!);
                    var selection = summonSelections?.SingleOrDefault(item => item.EffectIndex == index);
                    if (draft.Offers.Count == 0)
                    {
                        if (selection != null) return IllegalSummon("A skipped summon dialog does not accept a selection.");
                        continue;
                    }
                    if (selection == null || !draft.Offers.Contains(selection.CardDataId))
                        return IllegalSummon("Summon choice must select an offered original card definition.");
                    state = WithContext(state, state.Context.WithBattleRng(draft.Rng));
                    room = state.Rooms.Single(item => item.RoomIndex == roomIndex);
                    var candidate = choiceRule.Pool.First(item => item.CardDataId == selection.CardDataId);
                    if (candidate.Unit == null) return UnsupportedTrain("Selected summon has no captured unit definition.");
                    var group = state.Context!.SpawnPoints!.SelectedGroup(roomIndex, CombatTeam.Player)!;
                    int point = -1;
                    for (int slot = group.GroupCount - 1; slot >= 0; slot--) if (group.Occupants[slot] == 0) { point = slot; break; }
                    if (point < 0) continue;
                    var definition = new CardPlayRule(candidate.CardDataId, candidate.Unit.AssetKey, 0, "SpawnMonster", "Standby",
                        candidate.Unit, Array.Empty<string>(), costType: "NonPlayable");
                    var born = UnitBirthModel.SpawnChoice(room, definition, point, choiceRule.CardlessStatus!, (birthRoom, queue) =>
                    {
                        state = ReplaceRoom(state, birthRoom); callbacks.AddRange(queue); DrainDeaths();
                        return new RoomCombatResult(routingError == null ? state.Rooms.Single(item => item.RoomIndex == roomIndex) : null,
                            routingError == null ? outcome : RoomOutcome.Unsupported, 0, new List<CombatEvent>(), routingError);
                    });
                    if (!born.Supported) return UnsupportedTrain(born.Result.UnsupportedReason!);
                    state = ReplaceRoom(state, born.Result.State!); events.AddRange(born.Result.Events);
                    if (born.Result.Outcome != RoomOutcome.Exchanged) outcome = born.Result.Outcome;
                    bossDead |= outcome == RoomOutcome.BattleWon;
                    var centered = BattleSpawnPointModel.Apply(state.Context!.SpawnPoints!, state.Rooms.Single(item => item.RoomIndex == roomIndex),
                        "Compact", CombatTeam.Player);
                    if (!centered.Supported) return UnsupportedTrain(centered.Error!);
                    state = WithContext(state, state.Context.WithSpawnPoints(centered.State!));
                    positions = CardTargetModel.Positions(state);
                    if (state.Context.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "Null" || effect.Type == "StatusNull")
                {
                    if (effect.Type == "Null" && effect.NullForwardSelf)
                    {
                        if (targets.UnitIds.Count == 0)
                            return UnsupportedTrain("Null target forwarding requires a collected unit.");
                        selfUnitId = targets.UnitIds[0];
                    }
                    continue;
                }
                if (effect.Type == "FeederRules" || effect.Type == "SacrificeOrFeed" &&
                    state.Rooms.SelectMany(room => room.Units).Any(unit => targets.UnitIds.Contains(unit.Id) && RoomCombatModel.IsFood(unit)))
                {
                    if (targets.UnitIds.Count == 0) continue;
                    RoomCombatState feedingRoom = state.Rooms.Single(room => room.Units.Any(unit => unit.Id == targets.UnitIds[0]));
                    if (targets.UnitIds.Any(id => feedingRoom.Units.All(unit => unit.Id != id)))
                        return UnsupportedTrain("Forced feeding across multiple rooms requires native calibration.");
                    if (!feedingRoom.Units.Any(unit => targets.UnitIds.Contains(unit.Id) && RoomCombatModel.IsFood(unit)) ||
                        !feedingRoom.Units.Any(unit => unit.Team == CombatTeam.Player && !RoomCombatModel.IsFood(unit) && unit.Status("untouchable") == null))
                        continue;
                    CardInstanceState? feedingCard = state.Context!.FindCard(sourceCardId) ?? resolvingCard;
                    StatisticQueryResult repetitions = ForcedFeedingModel.TriggerCount(state.Context!, feedingCard);
                    if (!repetitions.Supported) return UnsupportedTrain(repetitions.UnsupportedReason!);
                    state = WithContext(state, repetitions.Context!);
                    feedingRoom = state.Rooms.Single(room => room.RoomIndex == feedingRoom.RoomIndex);
                    RoomCombatResult fed = RoomCombatModel.ApplyFeeding(feedingRoom, CombatTeam.Player, targets.UnitIds, repetitions.Value,
                        effect.Type == "SacrificeOrFeed" ? selfUnitId : 0);
                    if (!fed.Supported) return UnsupportedTrain(fed.UnsupportedReason!);
                    state = ReplaceRoom(state, fed.State!);
                    events.AddRange(fed.Events); callbacks.AddRange(fed.PendingCallbacks);
                    foreach (CombatUnit retainedUnit in fed.RetainedUnits) retained[retainedUnit.Id] = retainedUnit;
                    if (fed.Outcome != RoomOutcome.Exchanged) outcome = fed.Outcome;
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    DrainDeaths();
                    if (routingError != null) return UnsupportedTrain(routingError);
                    continue;
                }
                if (effect.Type is "HealTrain" or "HealTrainPerEmber")
                {
                    if (targets.UnitIds.Count != 1) return UnsupportedTrain("Train healing requires one live Pyre target.");
                    RoomCombatState? pyreRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == targets.UnitIds[0]));
                    CombatUnit? pyre = pyreRoom?.Units.FirstOrDefault(unit => unit.Id == targets.UnitIds[0] && unit.IsPyre);
                    if (pyre == null) return UnsupportedTrain("Train healing target is not the Pyre heart.");
                    RelicResourceResult maximum = RelicResourceModel.GetPyreMaxHealth(state.Context!);
                    if (!maximum.Supported) return UnsupportedTrain(maximum.UnsupportedReason!);
                    int amount = 0;
                    if (effect.UseCardTraits)
                    {
                        CardInstanceState? card = state.Context!.FindCard(sourceCardId) ?? resolvingCard;
                        if (card == null) return UnsupportedTrain("Train healing requires its source card traits.");
                        foreach (ScalingTrainHealTrait trait in card.TrainHealScalingTraits ?? Array.Empty<ScalingTrainHealTrait>())
                        {
                            StatisticQueryResult statistic = StatisticQueryModel.Evaluate(state.Context!, trait.Query, sourceCardId);
                            if (!statistic.Supported) return UnsupportedTrain(statistic.UnsupportedReason!);
                            state = WithContext(state, statistic.Context!);
                            float scaled = (float)unchecked(trait.HealPerStat * statistic.Value) * trait.Multiplier;
                            double floor = Math.Floor(scaled);
                            if (double.IsNaN(floor) || floor < int.MinValue || floor > int.MaxValue)
                                return UnsupportedTrain("Train healing scaling exceeds the modeled numeric domain.");
                            amount = (int)floor;
                        }
                    }
                    amount = unchecked(amount + effect.Value);
                    if (effect.Type == "HealTrainPerEmber")
                    {
                        CardInstanceState? played = state.Context!.FindCard(sourceCardId) ?? resolvingCard;
                        CardMaskDescriptor? descriptor = played?.MaskDescriptor;
                        if (descriptor == null) return UnsupportedTrain("Healing per ember requires the played card's raw cost and cost type.");
                        int multiplier = descriptor.BaseCost;
                        if (descriptor.Definition.XCost)
                        {
                            StatisticQueryResult paid = StatisticQueryModel.Evaluate(state.Context!,
                                new CardStatisticQuery("UnmodifiedPlayedCost", variableCost: true), sourceCardId);
                            if (!paid.Supported) return UnsupportedTrain(paid.UnsupportedReason!);
                            state = WithContext(state, paid.Context!);
                            multiplier = paid.Value;
                        }
                        amount = unchecked(amount * multiplier);
                        if (amount < 0) return UnsupportedTrain("Negative healing per ember requires native damage calibration.");
                    }
                    if (amount > 0 && state.Context!.Resources!.TowerHealingDisabled != true)
                    {
                        int healed = Math.Min(amount, maximum.Value - pyre.Health);
                        if (healed > 0)
                        {
                            RoomCombatState healedRoom = pyreRoom!.WithUnits(pyreRoom.Units.Select(unit => unit.Id == pyre.Id
                                ? unit.WithHealth(unchecked(unit.Health + healed)) : unit).ToArray());
                            // Later callbacks can reconstruct the train from its shared aura
                            // world. Publish the Pyre heal before that world is read again.
                            state = ReplaceRoom(state, EnchantmentWorldModel.Sync(healedRoom));
                        }
                    }
                    continue;
                }
                if (effect.Type == DragThemDownModel.Effect)
                {
                    int statusRoom = targets.UnitIds.Count == 0 ? collectionRoom :
                        state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == targets.UnitIds[0]))?.RoomIndex ?? collectionRoom;
                    var statusEffect = new CardActionEffect("AddStatus", "Room", 0, true, false, effect.Statuses,
                        ignoreDualism: effect.IgnoreDualism);
                    CardTargets enemies = Collect(state, statusRoom, statusEffect, Array.Empty<int>(), null, -1, index,
                        definitions, isTesting: state.Rooms.Any(room => room.Preview), selfUnitId: selfUnitId, sourceCardId: sourceCardId);
                    if (!enemies.Supported) return UnsupportedTrain(enemies.UnsupportedReason!);
                    if (enemies.UnitIds.Count > 0 && effect.Statuses.Count > 0)
                    {
                        if (effect.Statuses.Count > 1)
                        {
                            RngDraw choice = RuntimeRng(state).Range(0, effect.Statuses.Count);
                            state = WithRuntimeRng(state, choice.State);
                            statusEffect = new CardActionEffect("AddStatus", "Room", 0, true, false,
                                new[] { effect.Statuses[choice.Value] }, ignoreDualism: effect.IgnoreDualism);
                        }
                        // This native composite walks enemies forwards, unlike
                        // ordinary AddStatus, then drains the shared queue once.
                        foreach (int enemyId in enemies.UnitIds)
                        {
                            RoomCombatState? enemyRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == enemyId));
                            if (enemyRoom == null) return UnsupportedTrain("Drag Them Down enemy left its room before status application.");
                            RoomCombatResult added = ApplyOne(enemyRoom, statusEffect, enemyRoom.Units.Single(unit => unit.Id == enemyId),
                                sourceCardId, null, null, selfUnitId: selfUnitId, sourceHasDuality: selfUnitId > 0 &&
                                    state.Rooms.SelectMany(room => room.Units).Any(unit => unit.Id == selfUnitId && unit.Status("duality")?.Stacks > 0));
                            if (!added.Supported) return UnsupportedTrain(added.UnsupportedReason!);
                            state = ReplaceRoom(state, added.State!); events.AddRange(added.Events); callbacks.AddRange(added.PendingCallbacks);
                            foreach (CombatUnit unit in added.RetainedUnits) retained[unit.Id] = unit;
                            if (added.Outcome != RoomOutcome.Exchanged) outcome = added.Outcome;
                        }
                        DrainDeaths();
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        // Native GetDamageAmount runs after this queue. Its
                        // callbacks may have changed the source card's power.
                        if (resolveLiveEffects && definitions != null && sourceCardId > 0 && state.Context.CardInstances != null)
                        {
                            CardInstanceState? liveCard = state.Context.FindCard(sourceCardId) ?? resolvingCard;
                            CardPlayRule? liveRule = definitions.Cards.FirstOrDefault(rule => rule.DataId == liveCard?.DataId);
                            CardPlayRule? resolved = liveCard == null || liveRule == null ? null : CardModifierModel.Resolve(liveRule, liveCard);
                            IReadOnlyList<CardActionEffect>? liveEffects = onUnplayedNegativeEffects ? resolved?.OnUnplayedNegativeEffects :
                                onCastEffects ? resolved?.OnCastEffects : resolved?.Effects;
                            if (liveEffects == null || liveEffects.Count != effects.Count || liveEffects[index].Type != DragThemDownModel.Effect)
                                return UnsupportedTrain("Drag Them Down lost its live damage effect after status callbacks.");
                            effect = liveEffects[index]; resolvingCard = liveCard;
                        }
                    }
                }
                if (effect.Type == DiscardHandStatusModel.Effect)
                {
                    int[]? eligible = DiscardHandStatusModel.EligibleCards(state.Context!, sourceCardId, out string? discardError);
                    if (eligible == null) return UnsupportedTrain(discardError!);
                    bool preview = state.Rooms.Any(room => room.Preview);
                    if (!preview && eligible.Length > 0)
                    {
                        bool placement = state.Rooms.Single(room => room.RoomIndex == roomIndex).Deployment;
                        HandRemovalResult discarded = HandRemovalModel.Apply(state.Context!, 0, sourceCardId, index, definitions, piles,
                            selectedCardIds: eligible, effectCounterType: null, triggeredByCard: true, placement: placement,
                            preview: false, onTreasure: Treasure);
                        if (!discarded.Supported) return UnsupportedTrain(discarded.UnsupportedReason!);
                        state = WithContext(state, discarded.Context!); piles = discarded.OtherPiles?.ToArray() ?? piles;
                    }
                    if (eligible.Length == 0) continue;
                    effect = DevotionStatusModel.AsStatus(effect, eligible.Length);
                }
                if (effect.Type == DevotionStatusModel.Effect)
                    effect = DevotionStatusModel.AsStatus(effect, DevotionStatusModel.Grants(state.Context, effect));
                if ((effect.Type == "AddStatus" || effect.Type == "MultiplyStatus" || effect.Type == "SpawnOrStatus") && effect.Statuses.Count > 1)
                {
                    // Native chooses one status for the whole effect, including an empty collection.
                    RngDraw chosen = state.Context!.BattleRng.Range(0, effect.Statuses.Count);
                    state = WithContext(state, state.Context.WithBattleRng(chosen.State));
                    effect = new CardActionEffect(effect.Type, effect.Target, effect.Value, effect.AllowEnemy, effect.AllowPlayer,
                        new[] { effect.Statuses[chosen.Value] }, effect.Upgrade, effect.Lifetime, effect.Tests, effect.Range, effect.Filters,
                        effect.Generation, effect.OnlyIfNoEnemies, effect.CooldownParameter, effect.AbilityChange,
                        effect.CopyHeroStats, effect.ScaleUpgrade, effect.DoNotFullyRemove, effect.TargetSubtype, effect.TypedDraw, effect.NextDrawUpgrade, effect.RequiredGold, effect.GoldCostRequired,
                        effect.UseCardTraits, effect.RequireEquipment, effect.UseSelectedRoom, effect.CountStatusOnlyOnTargets,
                        effect.SpawnFallbackUnit, effect.DisallowStatusStackModifiers, effect.StatusAdjustmentFilter,
                        effect.DamagePerHpLastAttacker, effect.DamagePerHpIncludeArmor, effect.RoomAttachment, effect.Recursion,
                        effect.CardFilter, effect.UpgradeFilters, effect.RemoveHalfStatusEffects, effect.Overheal, effect.CorruptionAdd,
                        chooseDiscard: effect.ChooseDiscard, transferAttackMultiplier: effect.TransferAttackMultiplier,
                        statusTransfer: effect.StatusTransfer, unitTriggerKind: effect.UnitTriggerKind,
                        healDamageMultiplier: effect.HealDamageMultiplier, unitReturn: effect.UnitReturn, equipmentMerge: effect.EquipmentMerge,
                        sourceStatusMultiplier: effect.SourceStatusMultiplier, suppressPyreRoomFocus: effect.SuppressPyreRoomFocus, spikeRecipe: effect.SpikeRecipe,
                        ignoreDualism: effect.IgnoreDualism, devotionPerLevel: effect.DevotionPerLevel, devotionLevelsPerGrant: effect.DevotionLevelsPerGrant, exaltationHeal: effect.ExaltationHeal, friendlyMissingHealthAllFloors: effect.FriendlyMissingHealthAllFloors, summonChoice: effect.SummonChoice);
                }
                if (effect.Type == "DuplicateCard")
                {
                    IReadOnlyList<int>? selectedIds = recursionSelections?.FirstOrDefault(selection => selection.EffectIndex == index)?.CardInstanceIds;
                    if (selectedIds?.Count > 1) return UnsupportedTrain("Hand duplication requires a single card selection.");
                    observeCardChoice?.Invoke(index, effect, state.Context!);
                    CardGenerationResult copied = CardDuplicateModel.Apply(state.Context!, effect, sourceCardId,
                        selectedIds?.Count == 1 ? selectedIds[0] : null);
                    if (!copied.Supported) return UnsupportedTrain(copied.UnsupportedReason!);
                    state = WithContext(state, copied.Context!);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "FreezeAllCards")
                {
                    CardFreezeResult frozen = CardFreezeModel.ApplyAll(state.Context!, sourceCardId, effect.CardFilter);
                    if (!frozen.Supported) return UnsupportedTrain(frozen.UnsupportedReason!);
                    state = WithContext(state, frozen.Context!);
                    continue;
                }
                if (effect.Type == "FreezeCard")
                {
                    IReadOnlyList<int>? selectedIds = recursionSelections?.FirstOrDefault(selection => selection.EffectIndex == index)?.CardInstanceIds;
                    if (selectedIds?.Count > 1) return UnsupportedTrain("Chosen freeze requires a single card selection.");
                    CardFreezeResult frozen = CardFreezeModel.Apply(state.Context!, sourceCardId,
                        selectedIds?.Count == 1 ? selectedIds[0] : null);
                    if (!frozen.Supported) return UnsupportedTrain(frozen.UnsupportedReason!);
                    state = WithContext(state, frozen.Context!);
                    continue;
                }
                if (effect.Type == "ChooseDiscard")
                {
                    if (deferAsyncChooseDiscard && effect.Value == 0 && index == effects.Count - 1 &&
                        state.Context!.Cards.Hand.Count > 1 &&
                        outcome != RoomOutcome.BattleWon && outcome != RoomOutcome.PlayerDefeated)
                    {
                        IReadOnlyList<int> eligible = CardChooseDiscardModel.EligibleCards(state.Context!, effect, sourceCardId, out string? chooseError);
                        if (chooseError == null && eligible.Count > 0)
                        {
                            deferredChooseDiscard = (index, effect);
                            continue;
                        }
                    }
                    IReadOnlyList<int>? selectedIds = recursionSelections?.FirstOrDefault(selection =>
                        selection.EffectIndex == index)?.CardInstanceIds;
                    observeCardChoice?.Invoke(index, effect, state.Context!);
                    CardChooseDiscardResult chosen = CardChooseDiscardModel.Apply(state.Context!, effect, sourceCardId,
                        index, definitions, roomIndex, selectedIds?.Count == 1 ? selectedIds[0] : null, onTreasure: Treasure);
                    if (!chosen.Supported) return UnsupportedTrain(chosen.UnsupportedReason!);
                    state = WithContext(state, chosen.Context!);
                    piles = chosen.OtherPiles?.ToArray() ?? piles;
                    continue;
                }
                if (effect.Type == "Recursion")
                {
                    if (effect.Recursion?.SelectionMode == "RandomToRoomUntilCapacityFull")
                    {
                        if (!fullTrain || callbacks.Count > 0) return UnsupportedTrain("Room recursion requires the full train after pending death callbacks settle.");
                        TrainSpellResult restored = RoomRecursionModel.Apply(state, roomIndex, effect, definitions, sourceCardId);
                        if (!restored.Supported) return restored;
                        state = restored.State!; events.AddRange(restored.Events);
                        if (restored.Outcome != RoomOutcome.Exchanged) outcome = restored.Outcome;
                        piles = state.Context!.OtherPiles?.ToArray(); positions = CardTargetModel.Positions(state);
                        continue;
                    }
                    IReadOnlyList<int>? selectedCardIds = recursionSelections?.FirstOrDefault(selection =>
                        selection.EffectIndex == index)?.CardInstanceIds;
                    StatisticQueryResult drawCount = CardPileDrawModel.Adjust(state.Context!, sourceCardId, effect.Value, forRecursion: true);
                    if (!drawCount.Supported) return UnsupportedTrain(drawCount.UnsupportedReason!);
                    CardRecursionResult recursion = CardRecursionModel.Apply(state.Context!.Cards, piles,
                        state.Context.BattleRng, effect, definitions, sourceCardId, state.Context.MaxHandSize,
                        selectedCardIds, state.Context.CardRegistry, drawCount.Value,
                        OriginalAllSubtypesModel.Active(state.Context, deployment: state.Context.QueryFrame?.Turn == 0));
                    if (!recursion.Supported) return UnsupportedTrain(recursion.UnsupportedReason!);
                    BattleStatistics? statistics = state.Context.Statistics;
                    foreach (int cardId in recursion.RestoredCardIds.Where(id =>
                        recursion.Cards!.Hand.Any(card => card.InstanceId == id)))
                        statistics = statistics?.Increment(cardId, "TimesDrawn");
                    CombatContext changed = state.Context.WithCards(recursion.Cards!);
                    if (recursion.OtherPiles != null) changed = changed.WithOtherPiles(recursion.OtherPiles);
                    changed = changed.WithBattleRng(recursion.BattleRng!.Value).WithStatistics(statistics);
                    foreach (CardInstanceState changedCard in recursion.ChangedCards)
                        changed = changed.WithCard(changedCard);
                    foreach (int restoredCardId in recursion.RestoredCardIds)
                    {
                        // RestoreExhaustedOrEatenCard returns before resetting traits
                        // for cards that came from the ordinary discard pile.
                        CardInstanceState? restoredCard = changed.FindCard(restoredCardId);
                        if (effect.Target is "Exhaust" or "Eaten" && restoredCard != null &&
                            (restoredCard.ExhaustState != null || CardRetainModel.Present(restoredCard)))
                            changed = changed.WithCard(CardExhaustModel.ResetTraits(restoredCard));
                        if (recursion.Cards!.Hand.Any(card => card.InstanceId == restoredCardId))
                        {
                            // Recursion to hand uses native DrawSpecificCard after
                            // restore/upgrade, including Permafrost's draw callback.
                            changed = RelicExpensiveCardUpgradeModel.Drawn(changed, new[] { restoredCardId },
                                out string? restoredDrawError, definitions);
                            if (restoredDrawError != null) return UnsupportedTrain(restoredDrawError);
                            var handCallback = RelicHandCardModel.CardAdded(changed, restoredCardId);
                            if (!handCallback.Supported) return UnsupportedTrain(handCallback.UnsupportedReason!);
                            changed = handCallback.Context!;
                        }
                    }
                    state = WithContext(state, changed);
                    if (recursion.OtherPiles != null) piles = recursion.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "PlayUnitTrigger")
                {
                    // CombatManager.QueueTrigger rejects OnEaten during deployment.
                    if (effect.UnitTriggerKind == "OnEaten" && state.Rooms.Single(room => room.RoomIndex == collectionRoom).Deployment) continue;
                    var pending = targets.UnitIds.Select(id => {
                        RoomCombatState room = state.Rooms.Single(item => item.Units.Any(unit => unit.Id == id));
                        return new RoomCombatModel.QueuedCharacterTrigger(room.RoomIndex,
                            room.Units.Single(unit => unit.Id == id), effect.UnitTriggerKind!);
                    }).ToArray();
                    UnitCloneResult triggered = UnitCloneModel.Drain(new UnitCloneResult(state, 0, outcome, null,
                        Array.Empty<CombatEvent>(), Array.Empty<UnitCloneBoundary>(), pending));
                    if (!triggered.Supported) return UnsupportedTrain(triggered.UnsupportedReason!);
                    state = triggered.State!; events.AddRange(triggered.Events);
                    if (triggered.Outcome != RoomOutcome.Exchanged) outcome = triggered.Outcome;
                    positions = CardTargetModel.Positions(state);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "SpawnOrStatus")
                {
                    if (effect.SourceStatusMultiplier != null && selfUnitId != 0)
                        return UnsupportedTrain("Spawn-or-status source-actor status multiplication requires native calibration.");
                    // Native ignores this multiplier for ordinary spells, whose
                    // selfTarget is null. Preserve the flag for non-null sources.
                    RoomPlayRule? spawnRule = definitions?.Rooms.FirstOrDefault(item => item.RoomIndex == collectionRoom);
                    if (spawnRule == null) return UnsupportedTrain("Spawn-or-status requires the selected room rule.");
                    if (!spawnRule.Enabled || spawnRule.SummonBlocked || spawnRule.IsPyre) continue;
                    RelicResourceResult spawnCount = RelicUnitSpawnCountModel.Evaluate(state.Context!, CombatTeam.Player, selected.Preview);
                    if (!spawnCount.Supported) return UnsupportedTrain(spawnCount.UnsupportedReason!);
                    if (!ReferenceEquals(spawnCount.Context, state.Context))
                        state = WithContext(state, spawnCount.Context!);
                    if (spawnCount.Value > 0)
                        effect = effect.WithStatuses(new[] { RelicUnitSpawnCountModel.ScaleStatus(effect.Statuses[0], spawnCount.Value) });
                    if (targets.UnitIds.Count == 0)
                    {
                        if (!fullTrain || definitions == null || effect.SpawnFallbackUnit == null)
                            return UnsupportedTrain("Spawn-or-status fallback requires the complete birth catalog.");
                        CardInstanceState? sourceCard = state.Context!.FindCard(sourceCardId);
                        CardPlayRule? birthRule = sourceCardId == 0
                            ? new CardPlayRule("cardless-relic-spawn:" + effect.SpawnFallbackUnit.AssetKey,
                                "CardlessRelicSpawn", 0, "SpawnMonster", "Room", effect.SpawnFallbackUnit,
                                Array.Empty<string>(), cardType: "Monster")
                            : definitions.Cards.FirstOrDefault(item => item.DataId == sourceCard?.DataId);
                        if (birthRule == null) return UnsupportedTrain("Spawn-or-status requires its live source card definition.");
                        RoomCombatState birthRoom = state.Rooms.Single(item => item.RoomIndex == collectionRoom);
                        var additionalStatus = new SpawnStatusApplication(effect.Statuses[0], sourceCardId,
                            !effect.DisallowStatusStackModifiers, "CardEffectSpawnMonsterOrAddStatusEffect");
                        UnitBirthResult born = UnitBirthModel.SpawnWithStatus(birthRoom, birthRule.WithSpawn(effect.SpawnFallbackUnit),
                            0, 0, new CombatStatus("cardless", 1, triggerVfxEnemy: false, triggerVfxPlayer: false,
                                stackable: false, hidden: false, displayCategory: "Persistent",
                                // Legacy captures omitted these three status-definition fields together.
                                propagatable: effect.Statuses[0].Propagatable.HasValue ? false : (bool?)null,
                                excludeHeroPropagation: effect.Statuses[0].ExcludeHeroPropagation.HasValue ? false : (bool?)null,
                                excludeMonsterPropagation: effect.Statuses[0].ExcludeMonsterPropagation.HasValue ? false : (bool?)null), additionalStatus);
                        if (!born.Supported) return UnsupportedTrain(born.Result.UnsupportedReason!);
                        state = ReplaceRoom(state, born.Result.State!);
                        events.AddRange(born.Result.Events);
                        if (born.Result.Outcome != RoomOutcome.Exchanged) outcome = born.Result.Outcome;
                        bossDead |= outcome == RoomOutcome.BattleWon;
                        positions = CardTargetModel.Positions(state);
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        continue;
                    }
                }
                if (effect.Type == "AddStatusPerOtherEffect")
                {
                    IEnumerable<CombatUnit> countedUnits = effect.CountStatusOnlyOnTargets
                        ? state.Rooms.SelectMany(room => room.Units).Where(unit => targets.UnitIds.Contains(unit.Id))
                        : state.Rooms.Single(room => room.RoomIndex == collectionRoom).Units;
                    effect = new CardActionEffect("AddStatus", effect.Target, 0, effect.AllowEnemy, effect.AllowPlayer,
                        new[] { StatusScalingModel.CountOtherStatus(effect, countedUnits) }, effect.Upgrade, effect.Lifetime, effect.Tests,
                        effect.Range, effect.Filters, effect.Generation, effect.OnlyIfNoEnemies, effect.CooldownParameter,
                        effect.AbilityChange, effect.CopyHeroStats, effect.ScaleUpgrade, effect.DoNotFullyRemove,
                        effect.TargetSubtype, effect.TypedDraw, effect.NextDrawUpgrade, effect.RequiredGold,
                        effect.GoldCostRequired, effect.UseCardTraits, effect.RequireEquipment, effect.UseSelectedRoom);
                }
                if (effect.Type == "AddStatusPerCasterStatus")
                {
                    CombatUnit? actor = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == selfUnitId);
                    if (actor == null) return UnsupportedTrain("Scaled unit-skill status requires its activating unit.");
                    if (targets.UnitIds.Count == 0) continue;
                    int count = unchecked((actor.Status(effect.Statuses[1].Id)?.Stacks ?? 0) * effect.Value);
                    effect = new CardActionEffect("AddStatus", effect.Target, 0, effect.AllowEnemy, effect.AllowPlayer,
                        new[] { effect.Statuses[0].WithStacks(count) }, tests: effect.Tests, filters: effect.Filters);
                }
                if (effect.Type == "AddStatusPerMissingHp" && sourceCardId == 0) continue;
                if (effect.Type == MissingHealthStatusModel.FriendlyEffect)
                {
                    int total = MissingHealthStatusModel.FriendlyMissingHealth(state, selfUnitId, effect.FriendlyMissingHealthAllFloors!.Value);
                    if (total <= 0) continue;
                    int stacks = unchecked(total * effect.Statuses[0].Stacks) / (effect.Value == 0 ? 1 : effect.Value);
                    if (stacks <= 0) continue;
                    // The native derived iterator applies forwards, unlike the base AddStatus effect.
                    effect = new CardActionEffect(effect.Type, effect.Target, 0, effect.AllowEnemy, effect.AllowPlayer,
                        new[] { effect.Statuses[0].WithStacks(stacks) }, tests: effect.Tests, filters: effect.Filters,
                        ignoreDualism: effect.IgnoreDualism, friendlyMissingHealthAllFloors: effect.FriendlyMissingHealthAllFloors, summonChoice: effect.SummonChoice);
                }
                if ((effect.Type == ForgePointsModel.Effect || effect.Type == DevotionModel.Effect) && selected.Preview) continue;
                bool fireSpare = effect.Type == "Damage";
                if (effect.Type == ExaltationModel.Effect)
                {
                    if (targets.UnitIds.Count == 0) continue;
                    int[] healedIds = targets.UnitIds.ToArray();
                    foreach (int healingId in healedIds)
                    {
                        RoomCombatState? healingRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == healingId));
                        CombatUnit? healingTarget = healingRoom?.Units.FirstOrDefault(unit => unit.Id == healingId);
                        if (healingTarget == null) return UnsupportedTrain("Exaltation lost a retained healing target.");
                        RoomCombatResult healed = RoomCombatModel.ApplyCardHeal(healingRoom!, healingId, effect.ExaltationHeal!.Value, refreshPyre: Refresh);
                        if (!healed.Supported) return UnsupportedTrain(healed.UnsupportedReason!);
                        state = ReplaceRoom(state, healed.State!); events.AddRange(healed.Events); callbacks.AddRange(healed.PendingCallbacks);
                        foreach (CombatUnit unit in healed.RetainedUnits) retained[unit.Id] = unit;
                        if (healingTarget.Triggers.Any(trigger => trigger.Kind == "OnHeal" && (!trigger.Once || !trigger.HasTriggered) &&
                            (!healingRoom!.Deployment || trigger.SkipDuringDeployment != true) &&
                            (trigger.IgnoreSilence || healingTarget.Status("silenced") == null))) focusedRoom = null;
                        DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                    }
                    // GetDamageAmount follows every heal and its callbacks. Re-read
                    // the live spell before sampling, then collect the first healed
                    // actor's current room and exclude all original healed targets.
                    if (resolveLiveEffects && definitions != null && sourceCardId > 0 && state.Context!.CardInstances != null)
                    {
                        CardInstanceState? liveCard = state.Context.FindCard(sourceCardId) ?? resolvingCard;
                        CardPlayRule? liveRule = definitions.Cards.FirstOrDefault(rule => rule.DataId == liveCard?.DataId);
                        CardPlayRule? resolved = liveCard == null || liveRule == null ? null : CardModifierModel.Resolve(liveRule, liveCard);
                        IReadOnlyList<CardActionEffect>? liveEffects = onUnplayedNegativeEffects ? resolved?.OnUnplayedNegativeEffects :
                            onCastEffects ? resolved?.OnCastEffects : resolved?.Effects;
                        if (liveEffects == null || liveEffects.Count != effects.Count || liveEffects[index].Type != ExaltationModel.Effect)
                            return UnsupportedTrain("Exaltation lost its live damage effect after healing callbacks.");
                        effect = liveEffects[index]; resolvingCard = liveCard;
                    }
                    UnityRng damageRng = RuntimeRng(state);
                    effect = Sample(effect, ref damageRng); state = WithRuntimeRng(state, damageRng);
                    if (effect.Value <= 0) continue;
                    RoomCombatState? splashRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == healedIds[0]));
                    if (splashRoom == null) return UnsupportedTrain("Exaltation's first healed actor left the captured train.");
                    effect = new CardActionEffect("Damage", "Room", effect.Value, true, true, Array.Empty<CombatStatus>());
                    CardTargets splash = Collect(state, splashRoom.RoomIndex, effect, Array.Empty<int>(), null, -1, index, definitions,
                        pendingDeadRooms: pendingDeadRooms, positions: positions, selfUnitId: selfUnitId, sourceCardId: sourceCardId);
                    if (!splash.Supported) return UnsupportedTrain(splash.UnsupportedReason!);
                    targets = new CardTargets(splash.UnitIds.Where(id => !healedIds.Contains(id)).ToArray());
                }
                UnityRng effectRng = RuntimeRng(state);
                if (effect.Type != "CopyUnits" && effect.Type != "Bump" && effect.Type != "DiscardHand" && effect.Type != "Generate" && effect.Type != "AdjustCapacity" && effect.Type != "AttachRoomCapacity" && effect.Type != "ScheduleNextDrawUpgrade" && !AbilityCooldownModel.IsEffect(effect.Type) && !AbilityLifecycleModel.IsEffect(effect.Type)) effect = Sample(effect, ref effectRng);
                state = WithRuntimeRng(state, effectRng);
                int damageAttackerId = selfUnitId;
                int damageOwnerCardId = sourceCardId;
                int damageValue = effect.Value;
                if (effect.Type == PyreAttackDamage)
                {
                    RoomCombatState? pyreRoom = state.Rooms.SingleOrDefault(room => room.Units.Any(unit => unit.IsPyre));
                    CombatUnit? pyre = pyreRoom?.Units.Single(unit => unit.IsPyre);
                    if (pyre == null) return UnsupportedTrain("The Pyre left the train before its attack could be queried.");
                    damageValue = RelicResourceModel.AttackDamage(pyre, state.Context, pyreRoom);
                }
                if (effect.Type == MissingHealthStatusModel.CasterDamage)
                {
                    CombatUnit? caster = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == selfUnitId);
                    if (caster == null) return UnsupportedTrain("Status-scaled damage lost its activating caster.");
                    damageValue = unchecked(effect.Value * (caster.Status(effect.Statuses[0].Id)?.Stacks ?? 0));
                }
                if (effect.Type == "DamagePerSourceAttack")
                {
                    int casterId = selfUnitId > 0 ? selfUnitId : targetId;
                    CombatUnit? caster = state.Rooms.SelectMany(item => item.Units).FirstOrDefault(unit => unit.Id == casterId);
                    if (caster == null) return UnsupportedTrain("Source-attack caster left the captured train before damage resolution.");
                    damageValue = unchecked(effect.Value * RelicResourceModel.AttackDamage(caster, state.Context,
                        state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == caster.Id))));
                    if (effect.UseCardTraits) damageAttackerId = 0;
                    else damageOwnerCardId = caster.SpawnerCardId > 0 ? caster.SpawnerCardId : sourceCardId;
                }
                else if (effect.Type == "DamagePerHp")
                {
                    if (targets.UnitIds.Count == 0) continue;
                    int selectedId = targets.UnitIds[0];
                    RoomCombatState? selectedRoom = state.Rooms.FirstOrDefault(item => item.Units.Any(unit => unit.Id == selectedId));
                    CombatUnit? selectedUnit = selectedRoom?.Units.FirstOrDefault(unit => unit.Id == selectedId);
                    if (selectedRoom == null || selectedUnit == null)
                        return UnsupportedTrain("Damage-per-HP target left the captured train before damage resolution.");
                    int armor = effect.DamagePerHpIncludeArmor ? selectedUnit.Status("armor")?.Stacks ?? 0 : 0;
                    int multiplier = effect.Value;
                    int perHpDamage;
                    unchecked { perHpDamage = (selectedUnit.Health + armor) * multiplier; }
                    bool damagesEnemy = selectedUnit.Team == CombatTeam.Player;
                    if (perHpDamage <= 0) targets = new CardTargets(Array.Empty<int>());
                    else if (effect.DamagePerHpLastAttacker)
                    {
                        CombatUnit? sourceUnit = selfUnitId > 0
                            ? state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == selfUnitId)
                            : null;
                        if (selfUnitId <= 0) targets = new CardTargets(Array.Empty<int>());
                        else if (sourceUnit == null)
                            return UnsupportedTrain("Damage-per-HP last-attacker source left the captured train before damage resolution.");
                        else if (!sourceUnit.LastAttackerId.HasValue)
                            return UnsupportedTrain("Damage-per-HP last-attacker targeting requires a captured source attacker reference.");
                        else if (sourceUnit.LastAttackerId.Value == 0) targets = new CardTargets(Array.Empty<int>());
                        else
                        {
                            CombatUnit? attacker = state.Rooms.SelectMany(room => room.Units)
                                .FirstOrDefault(unit => unit.Id == sourceUnit.LastAttackerId.Value);
                            if (attacker == null)
                                return UnsupportedTrain("Damage-per-HP last attacker is missing from the captured train.");
                            damagesEnemy = attacker.Team == CombatTeam.Enemy;
                            targets = effect.Filters?.IgnoreBosses == true && attacker.IsBoss == true
                                ? new CardTargets(Array.Empty<int>()) : new CardTargets(new[] { attacker.Id });
                        }
                    }
                    else
                    {
                        var front = new CardActionEffect("Damage", "FrontInRoom", perHpDamage,
                            damagesEnemy, !damagesEnemy, [], filters: effect.Filters);
                        CardTargets damageTargets = Collect(state, selectedRoom.RoomIndex, front, Array.Empty<int>(), selectedUnit,
                            DropPosition(selectedRoom, selectedUnit), index: 0, definitions: definitions, positions: positions,
                            pendingDeadRooms: pendingDeadRooms, selfUnitId: selfUnitId);
                        if (!damageTargets.Supported) return UnsupportedTrain(damageTargets.UnsupportedReason!);
                        targets = damageTargets;
                    }
                    damageValue = perHpDamage;
                    effect = new CardActionEffect("Damage", "FrontInRoom", perHpDamage,
                        damagesEnemy, !damagesEnemy, [], range: null);
                }
                if (effect.Type == "RewardGold" || effect.Type == "RewardGoldPerDragonHoard")
                {
                    // Native previews test the effect but skip its iterator body.
                    if (!selected.Preview)
                    {
                        int amount = effect.Type == "RewardGoldPerDragonHoard"
                            ? unchecked(effect.Value * state.Context!.QueryFrame!.DragonsHoard!.Value)
                            : effect.Value;
                        TrainCombatResult gold = GoldModel.Adjust(state, amount, isReward: true);
                        if (!gold.Supported) return UnsupportedTrain(gold.UnsupportedReason!);
                        state = gold.State!;
                        if (amount != 0 && !fullTrain && refreshPyre != null &&
                            !state.Rooms.SelectMany(room => room.Units).Any(unit => unit.IsPyre))
                        {
                            RelicPyreAttackRefreshResult refreshed = Refresh(state.Context!, selected.Deployment);
                            if (!refreshed.Supported) return UnsupportedTrain(refreshed.UnsupportedReason!);
                            state = WithContext(state, refreshed.Context!);
                        }
                    }
                    continue;
                }
                if (effect.Type == "AdjustDragonsHoard")
                {
                    if (!selected.Preview)
                    {
                        CombatContext context = state.Context!;
                        StatisticQueryFrame frame = context.QueryFrame!;
                        int cap = context.Resources!.DragonsHoardCap!.Value;
                        int amount = Math.Clamp(unchecked(frame.DragonsHoard!.Value + effect.Value), 0, cap);
                        if (amount != frame.DragonsHoard.Value)
                            state = WithContext(state, context.WithQueryFrame(frame.With(dragonsHoard: amount)));
                    }
                    continue;
                }
                if (effect.Type == "CopyUnits")
                {
                    if (!fullTrain || definitions == null) return UnsupportedTrain("Paid copying requires the complete train and birth catalog.");
                    UnitCopyResult copied = UnitCopyModel.ApplyWithPending(state, roomIndex, targets.UnitIds, effect.Value, definitions.UnitCopyCatalog, callbacks,
                        heroBirth: effect.AllowEnemy && !effect.AllowPlayer, copyHeroStats: effect.CopyHeroStats == true);
                    if (!copied.Supported) return UnsupportedTrain(copied.UnsupportedReason!);
                    state = copied.State!; callbacks.Clear(); callbacks.AddRange(copied.PendingCallbacks); events.AddRange(copied.Events);
                    if (copied.Outcome != RoomOutcome.Exchanged) outcome = copied.Outcome;
                    positions = CardTargetModel.Positions(state);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "Bump")
                {
                    if (!fullTrain || definitions == null) return UnsupportedTrain("Bump requires the complete train and room rules.");
                    BumpResult bumped = BumpModel.Apply(state, targets.UnitIds, effect.Value, definitions.Rooms, sourceCardId, callbacks);
                    if (!bumped.Supported) return UnsupportedTrain(bumped.UnsupportedReason!);
                    state = bumped.State!; callbacks.Clear(); callbacks.AddRange(bumped.PendingCallbacks); events.AddRange(bumped.Events);
                    definitions = definitions.WithRooms(bumped.RoomRules);
                    foreach (CombatUnit unit in bumped.RetainedUnits) retained[unit.Id] = unit;
                    if (bumped.Outcome == RoomOutcome.BattleWon || bumped.Outcome == RoomOutcome.PlayerDefeated) outcome = bumped.Outcome;
                    positions = CardTargetModel.Positions(state);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "AbilityTeleport")
                {
                    if (!fullTrain || definitions == null || selfUnitId <= 0)
                        return UnsupportedTrain("Unit teleport requires one activating actor, the complete train and room rules.");
                    // Native uses selfTarget, irrespective of its authored Room target list.
                    targets = new CardTargets(new[] { selfUnitId });
                    int actorId = selfUnitId;
                    RoomCombatState? actorRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == actorId));
                    CombatUnit? actor = actorRoom?.Units.FirstOrDefault(unit => unit.Id == actorId);
                    if (actorRoom == null || actor == null)
                        return UnsupportedTrain("Unit teleport actor left the captured train before movement.");
                    if (actorRoom.RoomIndex != roomIndex)
                    {
                        var destination = new SpawnPointReference(roomIndex, actor.Team, targetSpawnPointIndex);
                        BumpResult teleported = BumpModel.Apply(state, [actorId], roomIndex - actorRoom.RoomIndex,
                            definitions.Rooms, sourceCardId, callbacks, destination);
                        if (!teleported.Supported) return UnsupportedTrain(teleported.UnsupportedReason!);
                        state = teleported.State!; callbacks.Clear(); callbacks.AddRange(teleported.PendingCallbacks);
                        events.AddRange(teleported.Events); definitions = definitions.WithRooms(teleported.RoomRules);
                        foreach (CombatUnit unit in teleported.RetainedUnits) retained[unit.Id] = unit;
                        if (teleported.Outcome == RoomOutcome.BattleWon || teleported.Outcome == RoomOutcome.PlayerDefeated)
                            outcome = teleported.Outcome;
                        positions = CardTargetModel.Positions(state);
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        continue;
                    }
                }
                if (effect.Type == "AdjustCapacity")
                {
                    RoomCapacityResult capacity = RoomCapacityModel.Apply(state.Context!, roomIndex, effect, sourceCardId);
                    if (!capacity.Supported) return UnsupportedTrain(capacity.UnsupportedReason!);
                    state = WithContext(state, capacity.Context!); continue;
                }
                if (effect.Type == "AttachRoomCapacity")
                {
                    if (effect.RoomAttachment?.CorruptionModifier != null &&
                        (state.Rooms.SelectMany(room => room.Units).Any(unit => unit.Triggers.Any(trigger => trigger.Kind == "CorruptionAdded")) ||
                         state.Context!.Relics?.Any(relic => relic.EffectTypes.Any(type => type.Contains("Corruption"))) == true))
                        return UnsupportedTrain("Room attachment corruption callbacks require an independent native witness.");
                    IReadOnlyList<RoomCapacityState>? before = state.Context!.RoomCapacities;
                    RoomCapacityResult attachment = RoomCapacityModel.Attach(state.Context!, roomIndex, effect.RoomAttachment!);
                    if (!attachment.Supported) return UnsupportedTrain(attachment.UnsupportedReason!);
                    TrainCombatState attached = WithContext(state, attachment.Context!);
                    RoomAttachmentUnitSyncResult characters = RoomAttachmentUnitModel.Synchronize(attached, before,
                        attachment.Context!.RoomCapacities);
                    if (!characters.Supported) return UnsupportedTrain(characters.UnsupportedReason!);
                    state = characters.State!; continue;
                }
                if (effect.Type == "DrawNextTurn")
                {
                    StatisticQueryResult drawCount = CardPileDrawModel.Adjust(state.Context!, sourceCardId, effect.Value);
                    if (!drawCount.Supported) return UnsupportedTrain(drawCount.UnsupportedReason!);
                    state = WithContext(state, drawCount.Context!.WithCards(BonusDrawModel.Schedule(drawCount.Context.Cards,
                        BonusDrawState.CardKey(sourceCardId, index), drawCount.Value, effect.Upgrade)));
                    continue;
                }
                if (effect.Type == "ScheduleNextDrawUpgrade")
                {
                    if (!fullTrain && refreshPyre != null && Math.Abs(effect.RequiredGold) > 0)
                    {
                        // SpendGold signals before the next-draw listener is registered.
                        CombatContext paid = state.Context!.WithGold(Math.Max(0, unchecked(state.Context.Gold - Math.Abs(effect.RequiredGold))));
                        RelicPyreAttackRefreshResult refreshed = Refresh(paid, selected.Deployment);
                        if (!refreshed.Supported) return UnsupportedTrain(refreshed.UnsupportedReason!);
                        state = WithContext(state, NextDrawUpgradeModel.Schedule(refreshed.Context!, effect.NextDrawUpgrade!, requiredGold: 0));
                    }
                    else
                    {
                        TrainCombatResult scheduled = NextDrawUpgradeModel.Schedule(state, effect.NextDrawUpgrade!, effect.RequiredGold);
                        if (!scheduled.Supported) return UnsupportedTrain(scheduled.UnsupportedReason!);
                        state = scheduled.State!;
                    }
                    continue;
                }
                if (effect.Type == "DrawType")
                {
                    TypedDrawResult draw = TypedDrawModel.Draw(state.Context!, effect.TypedDraw!, effect.Value, sourceCardId, definitions);
                    if (!draw.Supported) return UnsupportedTrain(draw.UnsupportedReason!);
                    state = WithContext(state, draw.Context!);
                    continue;
                }
                if (EnergyModel.IsEffect(effect.Type))
                {
                    state = WithContext(state, EnergyModel.Apply(state.Context!, effect.Type, effect.Value));
                    continue;
                }
                if (effect.Type == "RefreshMoonPhase")
                {
                    if (selected.Preview) continue;
                    MoonPhaseTransitionResult refreshed = RoomMoonPhaseModel.Refresh(state, effect.Value != 0);
                    if (!refreshed.Supported) return UnsupportedTrain(refreshed.UnsupportedReason!);
                    state = refreshed.State!; continue;
                }
                if (effect.Type == "SetMoonPhase" || effect.Type == "AdvanceMoonPhase")
                {
                    MoonPhaseTransitionResult shifted = MoonPhaseTransitionModel.Apply(state, effect, sourceCardId);
                    if (!shifted.Supported) return UnsupportedTrain(shifted.UnsupportedReason!);
                    state = shifted.State!;
                    continue;
                }
                if (effect.Type == DevotionModel.Effect)
                {
                    DevotionResult changed = DevotionModel.ApplyEffect(state.Context!, effect, selected.Preview);
                    if (!changed.Supported) return UnsupportedTrain(changed.UnsupportedReason!);
                    state = WithContext(state, changed.Context!);
                    continue;
                }
                if (effect.Type == ForgePointsModel.Effect)
                {
                    ForgePointsResult changed = ForgePointsModel.Apply(state.Context!, effect.Value, sourceCardId,
                        placement: selected.Deployment, preview: selected.Preview);
                    if (!changed.Supported) return UnsupportedTrain(changed.UnsupportedReason!);
                    state = WithContext(state, changed.Context!);
                    continue;
                }
                if (effect.Type == "AdjustMaxCorruption" || effect.Type == "AdjustCorruption" ||
                    effect.Type == "AddPermanentCorruption")
                {
                    string? corruptionError = RoomCorruptionModel.Validate(state.Context, effect);
                    if (corruptionError != null) return UnsupportedTrain(corruptionError);
                    if (effect.Target == "Tower" && state.Rooms.SelectMany(room => room.Units).SelectMany(unit => unit.Triggers)
                        .Any(trigger => trigger.Kind == "CorruptionAdded" && trigger.SuppressTriggerNotification == null))
                        return UnsupportedTrain("Tower corruption callbacks require captured notification/floor focus metadata.");
                    int[] corruptionRooms = effect.Target == "Tower"
                        ? state.Rooms.OrderBy(room => room.RoomIndex).Select(room => room.RoomIndex).ToArray()
                        : new[] { collectionRoom };
                    foreach (int corruptionRoom in corruptionRooms)
                    {
                        // Native commits each floor after that floor's callback queue.
                        // Later floors must observe the already committed earlier floors.
                        CardActionEffect localEffect = effect.Target == "Tower" ? new CardActionEffect(effect.Type, "Room", effect.Value,
                            effect.AllowEnemy, effect.AllowPlayer, effect.Statuses, corruptionAdd: effect.CorruptionAdd) : effect;
                        CombatContext beforeCorruption = state.Context!;
                        RoomCorruptionResult changed = RoomCorruptionModel.Apply(state, corruptionRoom, localEffect,
                            runUnitCallbacks: true);
                        if (!changed.Supported) return UnsupportedTrain(changed.UnsupportedReason!);
                        foreach (RoomCorruptionAddition addition in changed.Additions)
                        {
                            RoomCombatState triggerRoom = state.Rooms.Single(room => room.RoomIndex == addition.RoomIndex);
                            int[] actorIds = triggerRoom.Units.Where(unit => unit.Health > 0 &&
                                unit.Triggers.Any(trigger => trigger.Kind == "CorruptionAdded")).Select(unit => unit.Id).ToArray();
                            foreach (int actorId in actorIds)
                                for (int stack = 0; stack < addition.Count; stack++)
                                {
                                    RoomCombatState currentRoom = state.Rooms.Single(room => room.RoomIndex == addition.RoomIndex);
                                    CombatUnit? actor = currentRoom.Units.FirstOrDefault(unit => unit.Id == actorId && unit.Health > 0);
                                    if (actor == null) break;
                                    callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(addition.RoomIndex, actor,
                                        "CorruptionAdded"));
                                    DrainDeaths();
                                    if (routingError != null) return UnsupportedTrain(routingError);
                                }
                            if (state.Context!.Relics != null)
                                foreach (CombatRelicState relic in state.Context.Relics)
                                    foreach (RelicCorruptionStatus rule in relic.CorruptionStatuses ?? Array.Empty<RelicCorruptionStatus>())
                                    {
                                        RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == addition.RoomIndex);
                                        if (rule.OnlyDuringMonsterTurn && (!playerActionPhase || room.Deployment) ||
                                            room.Preview && !rule.CanApplyInPreview) continue;
                                        CardTargets relicTargets = RelicCorruptionStatusModel.Collect(room, rule);
                                        if (!relicTargets.Supported) return UnsupportedTrain(relicTargets.UnsupportedReason!);
                                        if (relicTargets.BattleRng.HasValue)
                                            state = WithContext(state, state.Context!.WithBattleRng(relicTargets.BattleRng.Value));
                                        foreach (int id in relicTargets.UnitIds)
                                            foreach (CombatStatus status in rule.Statuses)
                                            {
                                                room = state.Rooms.Single(item => item.RoomIndex == addition.RoomIndex);
                                                if (!room.Units.Any(unit => unit.Id == id && unit.Health > 0)) continue;
                                                RoomCombatResult applied = StatusApplicationModel.ApplyRetained(room, id,
                                                    status.WithStacks(Math.Max(1, status.Stacks)), 0);
                                                if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                                                state = ReplaceRoom(state, applied.State!);
                                                callbacks.AddRange(applied.PendingCallbacks);
                                                events.AddRange(applied.Events);
                                            }
                                        DrainDeaths();
                                        if (routingError != null) return UnsupportedTrain(routingError);
                                    }
                        }
                        if (changed.Additions.Count > 0 && state.Context!.RoomCapacities!.Any(room =>
                            (room.Corruption != beforeCorruption.RoomCapacities!.Single(before =>
                                before.RoomIndex == room.RoomIndex).Corruption ||
                             room.MaxCorruption != beforeCorruption.RoomCapacities!.Single(before =>
                                before.RoomIndex == room.RoomIndex).MaxCorruption ||
                             room.PermanentCorruption != beforeCorruption.RoomCapacities!.Single(before =>
                                before.RoomIndex == room.RoomIndex).PermanentCorruption)))
                            return UnsupportedTrain("Nested corruption callbacks require a fresh native ordering calibration.");
                        state = WithContext(state, state.Context!.WithRoomCapacities(changed.Context!.RoomCapacities!));
                    }
                    continue;
                }
                if (effect.Type == "Generate")
                {
                    CardGenerationRule generation = effect.Generation!;
                    CombatUnit[] recipients = state.Rooms.SelectMany(room => room.Units).Where(unit => targets.UnitIds.Contains(unit.Id)).ToArray();
                    if (generation.OnlyUnequippedTargets.HasValue && recipients.Length != targets.UnitIds.Count)
                        return UnsupportedTrain("Per-target generation includes a target outside the captured train.");
                    CardGenerationResult generated = generation.OnlyUnequippedTargets.HasValue
                        ? CardGenerationModel.ApplyForTargets(state.Context!, generation, recipients, sourceCardId)
                        : CardGenerationModel.Apply(state.Context!, generation, sourceCardId);
                    if (!generated.Supported) return UnsupportedTrain(generated.UnsupportedReason!);
                    state = WithContext(state, generated.Context!);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    continue;
                }
                if (effect.Type == "RandomDiscard")
                {
                    bool placement = state.Rooms.Single(room => room.RoomIndex == roomIndex).Deployment;
                    HandRemovalResult discarded = RandomDiscardModel.Apply(state.Context!, effect.Value, sourceCardId,
                        index, definitions, piles, placement, state.Context!.IsolatedBattlePreview == true, onTreasure: Treasure);
                    if (!discarded.Supported) return UnsupportedTrain(discarded.UnsupportedReason!);
                    state = WithContext(state, discarded.Context!);
                    piles = discarded.OtherPiles?.ToArray() ?? piles;
                    continue;
                }
                if (effect.Type == "DiscardHand")
                {
                    bool placement = state.Rooms.Single(room => room.RoomIndex == roomIndex).Deployment;
                    int[] pendingCards = source.Rooms.SelectMany(room => room.Units).Where(unit => pendingDeadRooms.ContainsKey(unit.Id) &&
                        unit.SpawnerCardId > 0 && piles?.Any(pile => pile.Name == "Standby" && pile.Cards.Any(card => card.InstanceId == unit.SpawnerCardId)) == true)
                        .Select(unit => unit.SpawnerCardId).ToArray();
                    bool runsQueue = state.Rooms.Single(room => room.RoomIndex == roomIndex).Units.Count > 0 || pendingDeadRooms.Values.Contains(roomIndex);
                    HandRemovalResult removed = HandRemovalModel.Apply(state.Context!, effect.Value, sourceCardId, index, definitions, piles,
                        pendingCards, runsQueue, triggeredByCard: true, placement: placement,
                        preview: state.Context!.IsolatedBattlePreview == true, onExhausted: exhaustedContext =>
                        {
                            state = WithContext(state, exhaustedContext);
                            if (callbacks.Count > 0 && state.Rooms.SelectMany(room => room.Units).Any(unit => unit.Triggers.Any(trigger => trigger.Kind == "CardExhausted")))
                                return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0,
                                    "Card exhaustion with preceding character callbacks requires native ordering calibration.");
                            TrainCombatResult fired = CardPlayedTriggerModel.Exhausted(state, roomIndex);
                            if (!fired.Supported) return new HandRemovalResult(null, null, Array.Empty<CardToken>(), 0, fired.UnsupportedReason);
                            state = fired.State!;
                            events.AddRange(fired.RoomResults.SelectMany(result => result.Events));
                            if (fired.Outcome != RoomOutcome.Exchanged) outcome = fired.Outcome;
                            return new HandRemovalResult(state.Context!, state.Context!.OtherPiles, Array.Empty<CardToken>(), 0);
                        }, onTreasure: Treasure);
                    if (!removed.Supported) return UnsupportedTrain(removed.UnsupportedReason!);
                    piles = removed.OtherPiles?.ToArray();
                    state = WithContext(state, removed.Context!);
                    foreach (int id in pendingCards.Where(id => piles?.Any(pile => pile.Name == "Exhausted" && pile.Cards.Any(card => card.InstanceId == id)) == true))
                        deferredExhaustion.Remove(id);
                    if (removed.RemovedCards.Count > 0 && (effect.Value == 1 || pendingCards.Length > 0 && runsQueue)) DrainDeaths();
                    continue;
                }
                if (effect.Type == "Draw")
                {
                    CombatContext context = state.Context!;
                    // The native -1 mode uses max hand size, despite its starting-hand description.
                    int count = effect.Value == -1 ? Math.Max(0, context.MaxHandSize - context.Cards.Hand.Count + 1) : effect.Value;
                    TypedDrawResult drawn = NextDrawUpgradeModel.DrawCards(context, count, sourceCardId, definitions);
                    if (!drawn.Supported) return UnsupportedTrain(drawn.UnsupportedReason!);
                    state = WithContext(state, drawn.Context!);
                    continue;
                }
                if (effect.Type == "DamageByUnitsKilled")
                {
                    bool allSubtypes = OriginalAllSubtypesModel.Active(state.Context, deployment: state.Rooms.Any(room => room.Deployment));
                    CombatUnit[] collected = state.Rooms.SelectMany(room => room.Units)
                        .Where(unit => targets.UnitIds.Contains(unit.Id)).ToArray();
                    int[] sacrificeIds = collected.Where(unit => IsDamageByUnitsKilledSource(unit, effect.TargetSubtype, allSubtypes))
                        .Select(unit => unit.Id).ToArray();
                    int[] heroIds = collected.Where(unit => unit.Team == CombatTeam.Enemy).Select(unit => unit.Id).ToArray();
                    int damage = unchecked(sacrificeIds.Length * effect.Value);
                    int damageSourceCardId = effect.UseCardTraits ? sourceCardId : 0;
                    foreach (int id in sacrificeIds)
                    {
                        RoomCombatState? deathRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                        CombatUnit? target = deathRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                        if (deathRoom == null || target == null) continue;
                        CombatUnit staged = Copy(target, 0, target.Statuses).WithSacrifice(0);
                        if (selfUnitId > 0)
                        {
                            RoomCombatState? actorRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == selfUnitId));
                            CombatUnit? actor = actorRoom?.Units.FirstOrDefault(unit => unit.Id == selfUnitId) ?? retained.GetValueOrDefault(selfUnitId);
                            if (actor != null)
                            {
                                callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(actorRoom?.RoomIndex ?? deathRoom.RoomIndex,
                                    actor, "OnKill", overrideTarget: staged));
                                DrainDeaths();
                                if (routingError != null) return UnsupportedTrain(routingError);
                                deathRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                                target = deathRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                                if (deathRoom == null || target == null) continue;
                            }
                        }
                        RoomCombatResult sacrificed = RoomCombatModel.QueueSacrifice(deathRoom, target, 0, callbacks.Add,
                            doNotFullyRemove: false, refreshPyre: Refresh);
                        if (!sacrificed.Supported) return UnsupportedTrain(sacrificed.UnsupportedReason!);
                        state = ReplaceRoom(state, sacrificed.State!);
                        retained[id] = target;
                        events.AddRange(sacrificed.Events);
                        if (sacrificed.Outcome != RoomOutcome.Exchanged) outcome = sacrificed.Outcome;
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                        focusedRoom = null;
                    }
                    foreach (int id in heroIds)
                    {
                        RoomCombatState? damageRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                        if (damageRoom == null) continue;
                        if (state.Context?.SpawnPoints != null && !damageRoom.Preview)
                        {
                            TrainSpellResult applied = ApplyNativeDamageStep(state, damageRoom.RoomIndex, id, Math.Max(0, damage),
                                damageSourceCardId, Array.Empty<RoomCombatModel.QueuedCharacterTrigger>(), selfUnitId);
                            if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                            state = applied.State!;
                            events.AddRange(applied.Events);
                            callbacks.AddRange(applied.PendingCallbacks);
                            foreach (CombatUnit unit in applied.RetainedUnits) retained[unit.Id] = unit;
                            if (applied.Outcome != RoomOutcome.Exchanged) outcome = applied.Outcome;
                        }
                        else
                        {
                            RoomCombatResult applied = RoomCombatModel.ApplyCardDamageAfterTraits(damageRoom, id,
                                Math.Max(0, damage), damageSourceCardId, deferSpawnerExhaustion: piles != null,
                                attackerUnitId: selfUnitId, refreshPyre: Refresh);
                            if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                            state = ReplaceRoom(state, applied.State!);
                            events.AddRange(applied.Events);
                            callbacks.AddRange(applied.PendingCallbacks);
                            foreach (CombatUnit unit in applied.RetainedUnits) retained[unit.Id] = unit;
                            if (applied.Outcome != RoomOutcome.Exchanged) outcome = applied.Outcome;
                        }
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                    }
                    continue;
                }
                if (effect.Type == "ReturnUnit")
                {
                    if (selected.Preview) continue;
                    int available = state.Context!.MaxHandSize - state.Context.Cards.Hand.Count;
                    foreach (int id in targets.UnitIds)
                    {
                        if (!effect.UnitReturn!.OverflowToDraw && available-- <= 0) break;
                        UnitReturnResult returned = UnitReturnModel.Apply(state, id, effect.UnitReturn);
                        if (!returned.Supported) return UnsupportedTrain(returned.UnsupportedReason!);
                        state = returned.State!;
                        if (returned.RetainedUnit != null) retained[id] = returned.RetainedUnit;
                    }
                    piles = state.Context!.OtherPiles?.ToArray(); positions = CardTargetModel.Positions(state);
                    continue;
                }
                if (effect.Type is "Sacrifice" or "Kill" or "SacrificeOrFeed")
                {
                    if (selfUnitId > 0 && targets.UnitIds.Contains(selfUnitId))
                    {
                        RoomCombatState? activatorRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == selfUnitId));
                        CombatUnit? activator = activatorRoom?.Units.FirstOrDefault(unit => unit.Id == selfUnitId) ?? retained.GetValueOrDefault(selfUnitId);
                        if (activator != null)
                        {
                            callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(activatorRoom?.RoomIndex ?? roomIndex,
                                activator, "OnOwnAbilityActivated"));
                            DrainDeaths();
                            if (routingError != null) return UnsupportedTrain(routingError);
                        }
                    }
                    foreach (int id in targets.UnitIds)
                    {
                        int targetRoomIndex = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id))?.RoomIndex ??
                            pendingDeadRooms.GetValueOrDefault(id, roomIndex);
                        CombatUnit? target = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == id) ??
                            retained.GetValueOrDefault(id);
                        if (target == null) continue;
                        CombatUnit staged = Copy(target, 0, target.Statuses).WithSacrifice(sourceCardId);
                        if (selfUnitId > 0)
                        {
                            RoomCombatState? actorRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == selfUnitId));
                            CombatUnit? activator = actorRoom?.Units.FirstOrDefault(unit => unit.Id == selfUnitId) ?? retained.GetValueOrDefault(selfUnitId);
                            if (activator != null)
                            {
                                callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(actorRoom?.RoomIndex ?? targetRoomIndex,
                                    activator, "OnKill", overrideTarget: staged));
                                DrainDeaths();
                                if (routingError != null) return UnsupportedTrain(routingError);
                                target = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == id) ??
                                    retained.GetValueOrDefault(id) ?? staged;
                            }
                        }
                        RoomCombatState deathRoom = state.Rooms.Single(room => room.RoomIndex == targetRoomIndex);
                        RoomCombatResult sacrificed = RoomCombatModel.QueueSacrifice(deathRoom, target, sourceCardId, callbacks.Add,
                            doNotFullyRemove: effect.DoNotFullyRemove == true, refreshPyre: Refresh);
                        if (!sacrificed.Supported) return UnsupportedTrain(sacrificed.UnsupportedReason!);
                        state = ReplaceRoom(state, sacrificed.State!);
                        retained[id] = target;
                        if (effect.Type is "Sacrifice" or "SacrificeOrFeed") lastSacrificedUnitId = id;
                        events.AddRange(sacrificed.Events);
                        if (sacrificed.Outcome == RoomOutcome.BattleWon || sacrificed.Outcome == RoomOutcome.PlayerDefeated)
                            outcome = sacrificed.Outcome;
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                        focusedRoom = null;
                    }
                    if (effect.Type == "SacrificeOrFeed")
                    {
                        RoomCombatState? actorRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == selfUnitId));
                        CombatUnit? actor = actorRoom?.Units.Single(unit => unit.Id == selfUnitId);
                        if (actor != null)
                        {
                            callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(actorRoom!.RoomIndex, actor, "OnFeed"));
                            DrainDeaths();
                            if (routingError != null) return UnsupportedTrain(routingError);
                        }
                    }
                    continue;
                }
                if (effect.Type == "HandUpgrade")
                {
                    RoomCombatResult upgraded = HandUpgradeModel.Apply(state.Rooms.Single(item => item.RoomIndex == roomIndex),
                        effect.Upgrade!, effect.Lifetime, definitions, effect.UpgradeFilters);
                    if (!upgraded.Supported) return UnsupportedTrain(upgraded.UnsupportedReason!);
                    state = ReplaceRoom(state, upgraded.State!);
                    events.AddRange(upgraded.Events);
                    continue;
                }
                if (effect.Type == "AttackWithUnit" || effect.Type == "AttackTargetsWithSelfUnit")
                {
                    bool selfAttack = effect.Type == "AttackTargetsWithSelfUnit";
                    CombatUnit? self = selfAttack ? state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == selfUnitId) : null;
                    if (selfAttack && self == null || targets.UnitIds.Count == 0 && self?.Status("sweep") == null) continue;
                    RoomCombatState? firstRoom = state.Rooms.FirstOrDefault(item => item.Units.Any(unit => unit.Id == (selfAttack ? selfUnitId : targets.UnitIds[0])));
                    if (!effect.UseSelectedRoom && firstRoom == null) continue;
                    int attackRoom = !selfAttack && effect.UseSelectedRoom ? roomIndex : firstRoom!.RoomIndex;
                    // GameEffectHelper focuses the Pyre's room before applying
                    // the iterator, while keeping its selectedRoom parameter.
                    if (!selfAttack && effect.UseSelectedRoom && effect.Target == "Pyre" && effect.SuppressPyreRoomFocus != true)
                        attackRoom = firstRoom!.RoomIndex;
                    foreach (int actorId in selfAttack ? new[] { selfUnitId } : targets.UnitIds)
                    {
                        CombatUnit? actor = state.Rooms.SelectMany(item => item.Units).FirstOrDefault(unit => unit.Id == actorId);
                        if (actor == null) continue;
                        if (effect.RequireEquipment)
                        {
                            if (actor.EquipmentCards == null)
                                return UnsupportedTrain("Equipment-gated unit attack requires captured equipment state.");
                            if (actor.EquipmentCards.Count == 0) continue;
                        }
                        TrainSpellResult turn = ApplyUnitAttackTurn(state, attackRoom, actorId, Refresh,
                            ignoreAttackPrevention: !selfAttack, overrideTargets: selfAttack && actor.Status("sweep") == null ? targets.UnitIds : null,
                            targetTeam: selfAttack ? null : CombatTeam.Enemy);
                        if (!turn.Supported) return UnsupportedTrain(turn.UnsupportedReason!);
                        state = turn.State!;
                        events.AddRange(turn.Events);
                        foreach (CombatUnit unit in turn.RetainedUnits) retained[unit.Id] = unit;
                        callbacks.AddRange(turn.PendingCallbacks);
                        if (turn.Outcome == RoomOutcome.BattleWon || turn.Outcome == RoomOutcome.PlayerDefeated)
                        {
                            if (outcome != RoomOutcome.Exchanged && outcome != turn.Outcome)
                                return UnsupportedTrain("Conflicting terminal results in one spell are not modeled.");
                            outcome = turn.Outcome;
                            bossDead |= outcome == RoomOutcome.BattleWon;
                        }
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        positions = CardTargetModel.Positions(state);
                        if (callbacks.Count > 0) DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                    }
                    continue;
                }
                if (effect.Type == "TransferAllStatuses")
                {
                    if (targets.UnitIds.Count != 1) continue;
                    RoomCombatState? transferRoom = state.Rooms.FirstOrDefault(room =>
                        room.Units.Any(unit => unit.Id == targets.UnitIds[0]));
                    if (transferRoom == null) continue;
                    string statusId = effect.Statuses[0].Id;
                    int total = 0;
                    foreach (int id in transferRoom.Units.Select(unit => unit.Id).ToArray())
                    {
                        RoomCombatState liveRoom = state.Rooms.Single(room => room.RoomIndex == transferRoom.RoomIndex);
                        CombatUnit? unit = liveRoom.Units.FirstOrDefault(item => item.Id == id);
                        int stacks = unit?.Status(statusId)?.Stacks ?? 0;
                        total = unchecked(total + stacks);
                        if (stacks <= 0) continue;
                        RoomCombatResult removed = StatusRemovalModel.Remove(liveRoom, id, statusId, stacks, sourceCardId,
                            "CardEffectTransferAllStatusEffects");
                        if (!removed.Supported) return UnsupportedTrain(removed.UnsupportedReason!);
                        state = ReplaceRoom(state, removed.State!);
                        events.AddRange(removed.Events); callbacks.AddRange(removed.PendingCallbacks);
                    }
                    transferRoom = state.Rooms.Single(room => room.RoomIndex == transferRoom.RoomIndex);
                    RoomCombatResult added = StatusApplicationModel.Apply(transferRoom, targets.UnitIds[0],
                        effect.Statuses[0].WithStacks(total), 0, allowModification: false,
                        fromEffectType: "CardEffectTransferAllStatusEffects");
                    if (!added.Supported) return UnsupportedTrain(added.UnsupportedReason!);
                    state = ReplaceRoom(state, added.State!);
                    events.AddRange(added.Events); callbacks.AddRange(added.PendingCallbacks);
                    if (callbacks.Count > 0) DrainDeaths();
                    if (routingError != null) return UnsupportedTrain(routingError);
                    continue;
                }
                if (effect.Type == "TransferAllStatusesFromUnit")
                {
                    if (targets.UnitIds.Count == 0) continue;
                    CombatUnit? sourceUnit = state.Rooms.SelectMany(room => room.Units)
                        .FirstOrDefault(unit => unit.Id == targets.UnitIds[0]) ?? retained.GetValueOrDefault(targets.UnitIds[0]);
                    if (sourceUnit == null) return UnsupportedTrain("Status transfer lost its sacrificed source unit.");
                    int sourceRoomIndex = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == sourceUnit.Id))?.RoomIndex ??
                        pendingDeadRooms.GetValueOrDefault(sourceUnit.Id, roomIndex);
                    RoomCombatState transferRoom = state.Rooms.Single(room => room.RoomIndex == sourceRoomIndex);
                    CombatUnit? recipient = transferRoom.Units.FirstOrDefault(unit => unit.Team == sourceUnit.Team &&
                        unit.Status("untouchable") == null);
                    if (recipient == null || recipient.Id == sourceUnit.Id) continue;
                    IReadOnlyList<CombatStatus> registry = sourceUnit.StatusRegistry ?? sourceUnit.Statuses;
                    IReadOnlyList<CombatStatus> transferOrder = sourceUnit.StatusDictionary?.Order(registry) ?? registry;
                    if (transferOrder.Any(status => status.Stacks > 0 && status.Id != "horde" &&
                        (!status.Hidden.HasValue || status.DisplayCategory == null)))
                        return UnsupportedTrain("Status transfer requires visible-category metadata on its source statuses.");
                    CombatStatus[] moved = transferOrder.Where(status => status.Stacks > 0 && status.Id != "horde" &&
                        status.Hidden == false && status.DisplayCategory is "Positive" or "Negative").ToArray();
                    foreach (CombatStatus status in moved)
                    {
                        RoomCombatState removalRoom = new(transferRoom.RoomIndex, transferRoom.Deployment,
                            transferRoom.Units.Any(unit => unit.Id == sourceUnit.Id) ? transferRoom.Units :
                                transferRoom.Units.Concat(new[] { sourceUnit }).ToArray(),
                            transferRoom.ExternalInteractions, transferRoom.Context, transferRoom.Preview,
                            transferRoom.ActiveCompanionBossIds);
                        RoomCombatResult removed = StatusRemovalModel.Remove(removalRoom, sourceUnit.Id, status.Id, -1, sourceCardId,
                            "CardEffectTransferAllStatusEffectsFromUnit");
                        if (!removed.Supported) return UnsupportedTrain(removed.UnsupportedReason!);
                        sourceUnit = removed.State!.Units.FirstOrDefault(unit => unit.Id == sourceUnit.Id) ?? sourceUnit;
                        retained[sourceUnit.Id] = sourceUnit;
                        state = ReplaceRoom(state, removed.State.WithUnits(removed.State.Units.Where(unit =>
                            unit.Id != sourceUnit.Id || transferRoom.Units.Any(live => live.Id == unit.Id)).ToArray()));
                        events.AddRange(removed.Events); callbacks.AddRange(removed.PendingCallbacks);
                        transferRoom = state.Rooms.Single(room => room.RoomIndex == sourceRoomIndex);
                        RoomCombatResult added = StatusApplicationModel.Apply(transferRoom, recipient.Id, status, sourceCardId,
                            allowModification: false, fromEffectType: "CardEffectTransferAllStatusEffectsFromUnit");
                        if (!added.Supported) return UnsupportedTrain(added.UnsupportedReason!);
                        state = ReplaceRoom(state, added.State!);
                        events.AddRange(added.Events); callbacks.AddRange(added.PendingCallbacks);
                        transferRoom = added.State!;
                        if (callbacks.Count > 0) DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                    }
                    continue;
                }
                if (effect.Type == "TransferAttackFromUnit")
                {
                    if (targets.UnitIds.Count == 0) continue;
                    CombatUnit? sourceUnit = state.Rooms.SelectMany(room => room.Units)
                        .FirstOrDefault(unit => unit.Id == targets.UnitIds[0]) ?? retained.GetValueOrDefault(targets.UnitIds[0]);
                    if (sourceUnit == null) continue;
                    RoomCombatState? sourceRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == sourceUnit.Id));
                    RoomCombatState? recipientRoom = sourceRoom ?? state.Rooms.FirstOrDefault(room => room.RoomIndex == roomIndex);
                    if (recipientRoom == null) continue;
                    CombatUnit? recipient = effect.Value == 0
                        ? recipientRoom.Units.FirstOrDefault(unit => unit.Team == sourceUnit.Team && unit.Status("untouchable") == null)
                        : state.Rooms.SelectMany(room => room.Units)
                            .FirstOrDefault(unit => unit.Id == state.Context!.LastAbilityActivatorUnitId);
                    if (recipient == null || effect.Value == 0 && recipient.Id == sourceUnit.Id ||
                        recipient.Status("equalizer") != null || recipient.Status("fixedattack") != null ||
                        recipient.Status("armorattack") != null) continue;
                    int amount = unchecked(RelicResourceModel.AttackDamage(sourceUnit, state.Context, sourceRoom) *
                        Math.Max(1, effect.TransferAttackMultiplier));
                    if (amount <= 0) continue;
                    var stats = new CardStatModifier(damage: amount);
                    var lifecycle = new CardLifecycleUpgrade(new CardMaskUpgrade("", stats,
                        Array.Empty<UpgradeMaskStatus>(), false, false, false, false), "", false, false,
                        Array.Empty<CardTraitValue>(), Array.Empty<string>(), false, Array.Empty<string>(),
                        Array.Empty<string>(), Array.Empty<CardLifecycleTrigger>());
                    var upgrade = new CardUpgradeModifier("", "", stats, Array.Empty<CombatStatus>(),
                        false, false, false, 0, 0, Array.Empty<string>(),
                        maskMetadata: new CardUpgradeMaskMetadata(Array.Empty<UpgradeMaskStatus>(), false, false, false, false),
                        lifecycle: lifecycle);
                    RoomCombatState targetRoom = state.Rooms.Single(room => room.Units.Any(unit => unit.Id == recipient.Id));
                    RoomCombatResult applied = UnitModifierModel.ApplyDirectDeferred(targetRoom, recipient.Id, upgrade, Refresh);
                    if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                    state = ReplaceRoom(state, applied.State!);
                    events.AddRange(applied.Events); callbacks.AddRange(applied.PendingCallbacks);
                    if (applied.Outcome != RoomOutcome.Exchanged) outcome = applied.Outcome;
                    if (!targetRoom.Preview && state.Context!.IsolatedBattlePreview != true &&
                        recipient.Status("cardless") == null && recipient.SpawnerCardId > 0)
                    {
                        CardInstanceState? spawner = state.Context.FindCard(recipient.SpawnerCardId);
                        if (spawner == null) return UnsupportedTrain("Transfer attack lost its recipient's spawner card.");
                        state = WithContext(state, state.Context.WithCard(spawner.WithModifiers(spawner.Permanent,
                            spawner.Temporary.WithPermanentUpgrade(upgrade, false))));
                    }
                    if (callbacks.Count > 0) DrainDeaths();
                    if (routingError != null) return UnsupportedTrain(routingError);
                    continue;
                }
                if (effect.Type == "UnitUpgradePerStatus")
                {
                    if (targets.UnitIds.Count != 1) return UnsupportedTrain("Status-scaled unit upgrades require one self target.");
                    int id = targets.UnitIds[0];
                    RoomCombatState? targetRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                    CombatUnit? target = targetRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                    if (target == null) return UnsupportedTrain("Status-scaled upgrade target left the train.");
                    long stackCount = effect.Statuses.Sum(filter => (long)(target.Status(filter.Id)?.Stacks ?? 0));
                    if (stackCount > int.MaxValue) return UnsupportedTrain("Status-scaled upgrade repeat count exceeds the modeled range.");
                    int repeats = (int)stackCount;
                    for (int repeat = 0; repeat < repeats; repeat++)
                    {
                        targetRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                        target = targetRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                        if (target == null) return UnsupportedTrain("Status-scaled upgrade target died before all native repeats.");
                        RoomPlayRule? capacity = definitions?.Rooms.FirstOrDefault(room => room.RoomIndex == targetRoom!.RoomIndex);
                        RoomCombatResult applied = UnitModifierModel.Apply(targetRoom!, id, effect.Upgrade!, effect.Lifetime,
                            roomCapacity: RoomCapacityModel.Maximum(state.Context, targetRoom!.RoomIndex, target.Team)
                                ?? (target.Team == CombatTeam.Player ? capacity?.PlayerCapacity ?? playerCapacity
                                    : capacity?.EnemyCapacity ?? enemyCapacity),
                            sourceCardId: sourceCardId, scaleUpgrade: effect.ScaleUpgrade, refreshPyre: Refresh);
                        if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                        state = ReplaceRoom(state, applied.State!);
                        events.AddRange(applied.Events);
                        callbacks.AddRange(applied.PendingCallbacks);
                        if (applied.Outcome != RoomOutcome.Exchanged) outcome = applied.Outcome;
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        if (applied.PendingCallbacks.Count > 0) DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                    }
                    continue;
                }
                if (effect.Type == "HealRelative")
                {
                    if (selected.Preview || selfUnitId > 0)
                        return UnsupportedTrain("Heal-relative preview or character-source damage requires native calibration.");
                    foreach (int healingId in targets.UnitIds)
                    {
                        RoomCombatState? healingRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == healingId));
                        CombatUnit? healingTarget = healingRoom?.Units.FirstOrDefault(unit => unit.Id == healingId);
                        if (healingTarget == null) continue;
                        RoomCombatResult healed = RoomCombatModel.ApplyCardHeal(healingRoom!, healingId, effect.Value, refreshPyre: Refresh);
                        if (!healed.Supported) return UnsupportedTrain(healed.UnsupportedReason!);
                        state = ReplaceRoom(state, healed.State!); events.AddRange(healed.Events); callbacks.AddRange(healed.PendingCallbacks);
                        foreach (CombatUnit unit in healed.RetainedUnits) retained[unit.Id] = unit;
                        if (healingTarget.Triggers.Any(trigger => trigger.Kind == "OnHeal" && (!trigger.Once || !trigger.HasTriggered) &&
                            (!healingRoom!.Deployment || trigger.SkipDuringDeployment != true) &&
                            (trigger.IgnoreSilence || healingTarget.Status("silenced") == null))) focusedRoom = null;
                        DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                        healingRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == healingId));
                        CombatUnit? restored = healingRoom?.Units.FirstOrDefault(unit => unit.Id == healingId);
                        if (restored == null) return UnsupportedTrain("Heal-relative target left the train during healing callbacks.");
                        float product = (float)unchecked(restored.Health - healingTarget.Health) * (float)effect.HealDamageMultiplier!.Value;
                        double rounded = Math.Round(product, MidpointRounding.ToEven);
                        if (double.IsNaN(rounded) || rounded < int.MinValue || rounded > int.MaxValue)
                            return UnsupportedTrain("Heal-relative damage exceeds the calibrated native integer range.");
                        int relativeDamage = Math.Max(0, (int)rounded);
                        if (relativeDamage == 0) continue;
                        var front = new CardActionEffect("Damage", "FrontInRoom", relativeDamage,
                            restored.Team == CombatTeam.Player, restored.Team == CombatTeam.Enemy, Array.Empty<CombatStatus>());
                        CardTargets victims = Collect(state, healingRoom!.RoomIndex, front, Array.Empty<int>(), null, -1, 0, definitions,
                            pendingDeadRooms: pendingDeadRooms, positions: positions, sourceCardId: sourceCardId);
                        if (!victims.Supported) return UnsupportedTrain(victims.UnsupportedReason!);
                        if (victims.UnitIds.Count == 0) continue;
                        int victimId = victims.UnitIds[0];
                        CombatUnit victim = state.Rooms.SelectMany(room => room.Units).Single(unit => unit.Id == victimId);
                        DamageScalingResult scaled = DamageScalingModel.Apply(state.Context, sourceCardId, sourceCardId, relativeDamage,
                            selectedRoom: state.Rooms.FirstOrDefault(room => room.RoomIndex == state.Context?.QueryFrame?.SelectedRoomIndex), targetStatuses: victim.Statuses);
                        if (!scaled.Supported) return UnsupportedTrain(scaled.UnsupportedReason!);
                        state = WithContext(state, scaled.Context!);
                        FocusDamageStatuses(victim, healingRoom, Math.Max(0, scaled.Damage));
                        var priorDeaths = callbacks.ToArray(); callbacks.Clear();
                        TrainSpellResult damaged = ApplyNativeDamageStep(state, healingRoom.RoomIndex, victimId,
                            Math.Max(0, scaled.Damage), sourceCardId, priorDeaths);
                        if (!damaged.Supported) return UnsupportedTrain(damaged.UnsupportedReason!);
                        state = damaged.State!; events.AddRange(damaged.Events); callbacks.AddRange(damaged.PendingCallbacks);
                        foreach (CombatUnit unit in damaged.RetainedUnits) retained[unit.Id] = unit;
                        foreach (var removed in priorDeaths)
                        {
                            pendingDeadRooms.Remove(removed.Unit.Id); deferredExhaustion.Remove(removed.Unit.SpawnerCardId);
                        }
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        if (!state.Rooms.SelectMany(room => room.Units).Any(unit => unit.Id == victimId)) pendingDeadRooms[victimId] = healingRoom.RoomIndex;
                        if (damaged.Outcome != RoomOutcome.Exchanged)
                        {
                            outcome = damaged.Outcome;
                            bossDead |= outcome == RoomOutcome.BattleWon;
                        }
                    }
                    continue;
                }
                // Keep this effect's collection fixed; triggers may kill a later target.
                // Native FloorRearrange.GetDropTarget uses only the first collected actor.
                int appliedTargetCount = effect.Type == "FloorRearrange" ? Math.Min(1, targets.UnitIds.Count) : targets.UnitIds.Count;
                IReadOnlyList<int> applicationTargets = targets.UnitIds;
                int sweepRoom = -1;
                if (effect.Type == FloorDamageModel.Effect)
                {
                    int[]? ordered = FloorDamageModel.Order(state, targets.UnitIds, out string? orderError);
                    if (ordered == null) return UnsupportedTrain(orderError!);
                    applicationTargets = ordered;
                }
                for (int targetIndex = 0; targetIndex < appliedTargetCount; targetIndex++)
                {
                    if (effect.Type == "AttachEquipment" && targetIndex > 0) break;
                    // Native status application runs backwards; damage/healing/upgrades run forwards.
                    int id = applicationTargets[(effect.Type == "AddStatus" || effect.Type == "MultiplyStatus" ||
                        effect.Type == "MultiplyAllPositiveStatusEffects" || effect.Type == "AdjustAllStatusEffects" || effect.Type == "SpawnOrStatus" ||
                        AbilityCooldownModel.IsEffect(effect.Type) || AbilityLifecycleModel.IsEffect(effect.Type))
                        ? targets.UnitIds.Count - 1 - targetIndex : targetIndex];
                    RoomCombatState? targetRoom = state.Rooms.FirstOrDefault(item => item.Units.Any(unit => unit.Id == id));
                    CombatUnit? target = targetRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                    if (target == null) continue;
                    if (effect.Type == FloorDamageModel.Effect)
                    {
                        if (target.Health <= 0 && target.Status("undying") == null) continue;
                        if (targetRoom!.RoomIndex != sweepRoom)
                        {
                            // Native removes dead characters before changing UI
                            // focus; damage traits on the next floor see those callbacks.
                            DrainDeaths();
                            if (routingError != null) return UnsupportedTrain(routingError);
                            sweepRoom = targetRoom.RoomIndex; focusedRoom = sweepRoom;
                            state = WithContext(state, state.Context!.WithQueryFrame(state.Context.QueryFrame?.With(selectedRoomIndex: sweepRoom)));
                            targetRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                            target = targetRoom?.Units.FirstOrDefault(unit => unit.Id == id);
                            if (target == null) return UnsupportedTrain("Floor damage lost its selected actor during boundary removal callbacks.");
                        }
                    }
                    if (effect.Type == "SwapStats")
                    {
                        RoomCombatResult swapped = UnitStatSwapModel.Apply(targetRoom!, id, deferCallbacks: true, refreshPyre: Refresh);
                        if (!swapped.Supported) return UnsupportedTrain(swapped.UnsupportedReason!);
                        state = ReplaceRoom(state, swapped.State!); events.AddRange(swapped.Events); callbacks.AddRange(swapped.PendingCallbacks);
                        foreach (CombatUnit retainedUnit in swapped.RetainedUnits) retained[retainedUnit.Id] = retainedUnit;
                        if (swapped.Outcome != RoomOutcome.Exchanged) outcome = swapped.Outcome;
                        if (callbacks.Count > 0) DrainDeaths();
                        if (routingError != null) return UnsupportedTrain(routingError);
                        continue;
                    }
                    if (effect.Type == "SetHealth")
                    {
                        if (effect.Value > target.MaxHealth) return UnsupportedTrain("SetHealth exceeds the target's maximum health.");
                        state = ReplaceRoom(state, targetRoom!.WithUnits(targetRoom.Units.Select(unit =>
                            unit.Id == id ? unit.WithHealth(effect.Value) : unit).ToArray()));
                        continue;
                    }
                    if (effect.Type == UnitHealthPercentModel.Effect)
                    {
                        RoomCombatResult changed = UnitHealthPercentModel.Apply(targetRoom!, id, effect.Value);
                        if (!changed.Supported) return UnsupportedTrain(changed.UnsupportedReason!);
                        state = ReplaceRoom(state, changed.State!);
                        continue;
                    }
                    if (effect.Type == "RemoveStatus" || effect.Type == "RemoveAllStatusEffects")
                    {
                        RoomCombatResult removed = StatusRemovalModel.Effect(targetRoom!, id, effect, sourceCardId);
                        if (!removed.Supported) return UnsupportedTrain(removed.UnsupportedReason!);
                        state = ReplaceRoom(state, removed.State!); callbacks.AddRange(removed.PendingCallbacks); events.AddRange(removed.Events);
                        if (target.Team == CombatTeam.Player && removed.PendingCallbacks.Any(item => item.Kind == "OnDeath" && item.Unit.Id == id))
                        {
                            pendingDeadRooms[id] = targetRoom!.RoomIndex;
                            if (target.SpawnerCardId > 0 && !targetRoom.Preview) deferredExhaustion.Add(target.SpawnerCardId);
                        }
                        if (removed.Outcome != RoomOutcome.Exchanged) outcome = removed.Outcome;
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        if (StatusRemovalModel.RequiresSacrifice(removed)) { DrainDeaths(); focusedRoom = null; }
                        continue;
                    }
                    if (AbilityLifecycleModel.IsEffect(effect.Type))
                    {
                        RoomCombatResult changed = AbilityLifecycleModel.Apply(targetRoom!, id, effect.AbilityChange!, effect.Type == "RemoveAbility", deferCallbacks: true);
                        if (!changed.Supported) return UnsupportedTrain(changed.UnsupportedReason!);
                        state = ReplaceRoom(state, changed.State!); callbacks.AddRange(changed.PendingCallbacks);
                        continue;
                    }
                    if (AbilityCooldownModel.IsEffect(effect.Type))
                    {
                        RoomCombatResult adjusted = AbilityCooldownModel.Apply(targetRoom!, id, effect, sourceCardId);
                        if (!adjusted.Supported) return UnsupportedTrain(adjusted.UnsupportedReason!);
                        state = ReplaceRoom(state, adjusted.State!); callbacks.AddRange(adjusted.PendingCallbacks);
                        continue;
                    }
                    if (effect.Type == "BuffEquipment")
                    {
                        string? equipmentError = BuffEquipmentCards(ref state, id, sourceCardId, effect, targetRoom!.Preview,
                            callbacks, events, ref outcome, Refresh);
                        if (equipmentError != null) return UnsupportedTrain(equipmentError);
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        if (outcome == RoomOutcome.BattleWon) bossDead = true;
                        continue;
                    }
                    if ((effect.Type == "FloorRearrange" || effect.Type == "AbilityTeleport") && pendingDeadRooms.Count > 0)
                        return UnsupportedTrain("Rearranging a floor with pending death positions is not modeled.");
                    // Both healing and equipment can trigger damage and another unit's tower-wide retaliation.
                    var borrowed = fullTrain && (effect.Type is "AttachEquipment" or "RemoveEquipment" ||
                        effect.Type is "Heal" or "HealOverheal" && effect.Value >= 0) && TrainCombatModel.NeedsTowerTargets(targetRoom!)
                        ? state.Rooms.Where(other => other.RoomIndex != targetRoom!.RoomIndex)
                            .SelectMany(other => other.Units.Select(unit => (other.RoomIndex, Unit: unit))).ToArray() : null;
                    void MergeRemoteUnits(RoomCombatResult result)
                    {
                        if (borrowed == null) return;
                        foreach (var remote in borrowed)
                            state = ReplaceExternalActor(state, remote.RoomIndex,
                                result.RetainedUnits.Single(unit => unit.Id == remote.Unit.Id));
                    }
                    if (effect.Type == "AttachEquipment" || effect.Type == "RemoveEquipment")
                    {
                        if (definitions == null) return UnsupportedTrain("Equipment requires play definitions.");
                        if (effect.Type == "AttachEquipment" && target.EquipmentCards?.Contains(sourceCardId) == true) continue;
                        RoomCombatResult equipment = RoomCombatModel.ApplyEquipment(targetRoom!, id, effect.Type == "AttachEquipment" ? sourceCardId : 0,
                            definitions, effect.Type == "RemoveEquipment", deferAbilityCallbacks: true, refreshPyre: Refresh, externalTargets: borrowed);
                        if (!equipment.Supported) return UnsupportedTrain(equipment.UnsupportedReason!);
                        state = ReplaceRoom(state, equipment.State!); events.AddRange(equipment.Events); callbacks.AddRange(equipment.PendingCallbacks);
                        MergeRemoteUnits(equipment);
                        if (equipment.Outcome == RoomOutcome.BattleWon || equipment.Outcome == RoomOutcome.PlayerDefeated) outcome = equipment.Outcome;
                        if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                        if (effect.Type == "AttachEquipment") DrainDeaths();
                        continue;
                    }
                    if (effect.Type == "HealOverheal" && target.Status("heal immunity")?.Stacks > 0) continue;
                    int? scaledDamage = null;
                    bool currentHealthPercent = effect.Type == "DamageCurrentHealthPercent";
                    int attributedCardId = currentHealthPercent ? 0 : sourceCardId;
                    bool nativeDamagePhase = IsDamage(effect) && targetRoom!.Context?.SpawnPoints != null &&
                        (!targetRoom.Preview || targetRoom.Context.Enchantments?.TemporaryPreviewUnitIds != null);
                    // Native calculates trait damage and defensive status focus before its trigger
                    // queue drains the previous victim's standby return. Preserve that value once.
                    if (IsDamage(effect))
                    {
                        if (currentHealthPercent)
                        {
                            if (!target.IsPyre || damageAttackerId != 0) return UnsupportedTrain("Remaining-health damage requires its native Pyre target and no character source.");
                            scaledDamage = (int)Math.Floor((float)effect.Value / 100f * (float)target.Health);
                        }
                        else
                        {
                            DamageScalingResult scaled = DamageScalingModel.Apply(state.Context, damageOwnerCardId, sourceCardId,
                                Math.Max(0, damageValue), selectedRoom: state.Rooms.FirstOrDefault(room => room.RoomIndex == state.Context?.QueryFrame?.SelectedRoomIndex), targetStatuses: target.Statuses, attackerUnitId: damageAttackerId);
                            if (!scaled.Supported) return UnsupportedTrain(scaled.UnsupportedReason!);
                            state = WithContext(state, scaled.Context!);
                            scaledDamage = Math.Max(0, scaled.Damage);
                        }
                        FocusDamageStatuses(target, targetRoom!, scaledDamage.Value);
                        if (!nativeDamagePhase || callbacks.Any(queued => queued.Kind != "OnDeath" || !queued.DeferUntilRemoval)) DrainDeaths();
                        // Draining a prior death updates shared statistics; the next target must read that new context.
                        targetRoom = state.Rooms.Single(room => room.RoomIndex == targetRoom!.RoomIndex);
                    }
                    RoomPlayRule? capacity = definitions?.Rooms.FirstOrDefault(item => item.RoomIndex == targetRoom!.RoomIndex);
                    RoomCombatState? damageActorRoom = damageAttackerId > 0
                        ? state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == damageAttackerId)) : null;
                    CombatUnit? damageActor = damageActorRoom?.Units.FirstOrDefault(unit => unit.Id == damageAttackerId);
                    // A self-targeted ability may kill its caster before later
                    // non-damage effects (such as room-wide Pyregel) resolve.
                    if (scaledDamage.HasValue && damageAttackerId > 0 && damageActor == null)
                        return UnsupportedTrain("Spell damage source left the captured train before damage resolution.");
                    CombatUnit? externalDamageActor = scaledDamage.HasValue && damageActorRoom?.RoomIndex != targetRoom!.RoomIndex ? damageActor : null;
                    var priorDeaths = nativeDamagePhase ? callbacks.ToArray() : Array.Empty<RoomCombatModel.QueuedCharacterTrigger>();
                    if (nativeDamagePhase) callbacks.Clear();
                    TrainSpellResult? nativeApplied = nativeDamagePhase ? ApplyNativeDamageStep(state, targetRoom!.RoomIndex, id,
                        scaledDamage!.Value, attributedCardId, priorDeaths, damageAttackerId,
                        enqueueCharacterTrigger: externalDamageActor == null ? null : callbacks.Add,
                        drainQueuedTriggers: externalDamageActor == null ? null : frame =>
                        {
                            state = frame;
                            DrainDeaths();
                            return routingError == null ? state : null;
                        },
                        getRetainedUnit: retained.GetValueOrDefault, centerPhysicalRemovals: !duringRoomPreCombat) : null;
                    if (nativeApplied != null && !nativeApplied.Supported) return UnsupportedTrain(nativeApplied.UnsupportedReason!);
                    RoomCombatResult applied = nativeApplied != null
                        ? new RoomCombatResult(nativeApplied.State!.Rooms.Single(room => room.RoomIndex == targetRoom!.RoomIndex),
                            nativeApplied.Outcome, 0, nativeApplied.Events.ToList(), pendingCallbacks: nativeApplied.PendingCallbacks,
                            retainedUnits: nativeApplied.RetainedUnits)
                        : ApplyOne(targetRoom!, effect, target, attributedCardId,
                        RoomCapacityModel.Maximum(state.Context, targetRoom!.RoomIndex, CombatTeam.Player) ?? capacity?.PlayerCapacity ?? playerCapacity,
                        RoomCapacityModel.Maximum(state.Context, targetRoom!.RoomIndex, CombatTeam.Enemy) ?? capacity?.EnemyCapacity ?? enemyCapacity,
                        deferSpawnerExhaustion: piles != null, scaledDamage: scaledDamage, selfUnitId: damageAttackerId,
                        sourceHasDuality: selfUnitId > 0 && state.Rooms.SelectMany(room => room.Units)
                            .Any(unit => unit.Id == selfUnitId && unit.Status("duality")?.Stacks > 0), refreshPyre: Refresh,
                        externalActor: externalDamageActor, externalActorRoomIndex: damageActorRoom?.RoomIndex ?? -1,
                        enqueueCharacterTrigger: externalDamageActor == null ? null : callbacks.Add, healTargets: borrowed);
                    if (!applied.Supported) return UnsupportedTrain(applied.UnsupportedReason!);
                    state = nativeApplied?.State ?? ReplaceRoom(state, applied.State!);
                    MergeRemoteUnits(applied);
                    if (externalDamageActor != null)
                    {
                        CombatUnit? updatedActor = applied.RetainedUnits.FirstOrDefault(unit => unit.Id == externalDamageActor.Id);
                        if (nativeApplied == null)
                        {
                            if (updatedActor == null)
                                return UnsupportedTrain("Spell damage did not retain its remote source actor.");
                            state = ReplaceExternalActor(state, damageActorRoom!.RoomIndex, updatedActor);
                            if (!ActorIsLive(updatedActor)) retained[updatedActor.Id] = updatedActor;
                        }
                    }
                    foreach (CombatUnit unit in applied.RetainedUnits.Where(unit =>
                        externalDamageActor == null || unit.Id != externalDamageActor.Id))
                        if (borrowed?.Any(remote => remote.Unit.Id == unit.Id) != true || !ActorIsLive(unit))
                            retained[unit.Id] = unit;
                    callbacks.AddRange(applied.PendingCallbacks);
                    foreach (var removed in priorDeaths)
                    {
                        pendingDeadRooms.Remove(removed.Unit.Id);
                        deferredExhaustion.Remove(removed.Unit.SpawnerCardId);
                    }
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                    events.AddRange(applied.Events);
                    if ((effect.Type == "FloorRearrange" || effect.Type == "AbilityTeleport") &&
                        target.Status("immobile") == null && state.Context!.SpawnPoints?.Units.SingleOrDefault(unit => unit.UnitId == target.Id)?.OuterBoss != true)
                    {
                        BattleSpawnPoints? physical = state.Context!.SpawnPoints;
                        RoomCombatState rearrangeRoom = targetRoom!;
                        BattleSpawnPoints? beforePhysical = rearrangeRoom.Context?.SpawnPoints;
                        CombatUnit[] orderedTeam = (beforePhysical == null ? rearrangeRoom.Units :
                            BattleSpawnPointModel.Order(beforePhysical, rearrangeRoom.RoomIndex, rearrangeRoom.Units)).ToArray();
                        CombatUnit[] beforeTeam = orderedTeam.Where(unit => unit.Team == target.Team && unit.Health > 0 &&
                            unit.DeathState?.IsDestroyed != true && beforePhysical?.Units.SingleOrDefault(point => point.UnitId == unit.Id)?.OuterBoss != true).ToArray();
                        int oldIndex = Array.FindIndex(beforeTeam, unit => unit.Id == target.Id);
                        int goal;
                        if (effect.Type == "AbilityTeleport")
                        {
                            if (physical == null || !UnitTeleportModel.TryGoalIndex(physical, target.Id, rearrangeRoom.RoomIndex,
                                targetSpawnPointIndex, out goal)) return UnsupportedTrain("Unit teleport lost its selected spawn-point destination.");
                        }
                        else goal = effect.Value == 0 ? 0 : beforeTeam.Length - 1;
                        int movementGoal = goal >= 0 && goal < beforeTeam.Length ? goal : oldIndex;
                        int direction = oldIndex < movementGoal ? 1 : -1;
                        if (effect.Type == "AbilityTeleport" && oldIndex >= 0 && physical != null)
                        {
                            for (int position = oldIndex; position != movementGoal; position += direction)
                            {
                                // The activating unit advances through each adjacent
                                // slot. Other units keep their original relative order.
                                int firstId = target.Id, secondId = beforeTeam[position + direction].Id;
                                SpawnPointReference? first = physical.Units.Single(unit => unit.UnitId == firstId).Current;
                                SpawnPointReference? second = physical.Units.Single(unit => unit.UnitId == secondId).Current;
                                if (first == null || second == null || first.RoomIndex != rearrangeRoom.RoomIndex ||
                                    second.RoomIndex != rearrangeRoom.RoomIndex || first.Team != target.Team || second.Team != target.Team)
                                    return UnsupportedTrain("Floor rearrangement requires the current physical points for every shifted unit.");
                                BattleSpawnPointResult swapped = BattleSpawnPointModel.Apply(physical, rearrangeRoom, "Swap", target.Team,
                                    index: first.Index, targetIndex: second.Index);
                                if (!swapped.Supported) return UnsupportedTrain(swapped.Error!);
                                physical = swapped.State!;
                            }
                            if (!ReferenceEquals(physical, state.Context!.SpawnPoints))
                            {
                                state = WithContext(state, state.Context.WithSpawnPoints(physical));
                                RoomCombatState currentRoom = state.Rooms.Single(room => room.RoomIndex == rearrangeRoom.RoomIndex);
                                state = ReplaceRoom(state, new RoomCombatState(currentRoom.RoomIndex, currentRoom.Deployment,
                                    BattleSpawnPointModel.Order(physical, currentRoom.RoomIndex, currentRoom.Units),
                                    currentRoom.ExternalInteractions, state.Context, currentRoom.Preview, currentRoom.ActiveCompanionBossIds));
                            }
                        }
                        int callbackGoal = movementGoal;
                        var shiftedIds = new List<int> { target.Id };
                        direction = oldIndex < callbackGoal ? 1 : -1;
                        for (int position = oldIndex; oldIndex >= 0 && position != callbackGoal; position += direction)
                            shiftedIds.Add(beforeTeam[position + direction].Id);
                        foreach (int shiftedId in shiftedIds)
                        {
                            CombatUnit shifted = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == shiftedId)
                                ?? retained.GetValueOrDefault(shiftedId) ?? beforeTeam.Single(unit => unit.Id == shiftedId);
                            if (shiftedId != target.Id || oldIndex != movementGoal)
                            {
                                callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(rearrangeRoom.RoomIndex, shifted, "OnShift"));
                                DrainDeaths();
                            }
                            shifted = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == shiftedId)
                                ?? retained.GetValueOrDefault(shiftedId) ?? shifted;
                            foreach (CombatUnit guard in state.Rooms.Single(room => room.RoomIndex == rearrangeRoom.RoomIndex).Units
                                .Where(unit => unit.Team != shifted.Team))
                                callbacks.Add(new RoomCombatModel.QueuedCharacterTrigger(rearrangeRoom.RoomIndex, guard, "OnSentry",
                                    overrideTarget: shifted, paramString: ""));
                            DrainDeaths();
                        }
                        DrainDeaths();
                        TrainCombatResult rearrangedOrder = EnchantmentWorldModel.UpdateAll(state);
                        if (!rearrangedOrder.Supported) return UnsupportedTrain(rearrangedOrder.UnsupportedReason!);
                        state = rearrangedOrder.State!;
                    }
                    if (((effect.Type == "Heal" || effect.Type == "HealOverheal") && effect.Value >= 0 || effect.Type == "UnitUpgrade" || effect.Type == "BuffEquipment") && target.Triggers.Any(trigger => trigger.Kind == "OnHeal" &&
                        (!trigger.Once || !trigger.HasTriggered) && (!targetRoom!.Deployment || trigger.SkipDuringDeployment != true) &&
                        (trigger.IgnoreSilence || target.Statuses.All(status => status.Id != "silenced"))))
                        focusedRoom = null; // Trigger notification suppression/focus is not captured yet.
                    if (IsDamage(effect) && !applied.State!.Units.Any(unit => unit.Id == id))
                    {
                        pendingDeadRooms[id] = targetRoom!.RoomIndex;
                        if (!nativeDamagePhase && piles != null && target.SpawnerCardId > 0) deferredExhaustion.Add(target.SpawnerCardId);
                    }
                    else if (piles != null && target.SpawnerCardId > 0 && !applied.State!.Units.Any(unit => unit.Id == id))
                        RouteDeadCard(target.SpawnerCardId);
                    CombatUnit? afterTarget = applied.State!.Units.FirstOrDefault(unit => unit.Id == id);
                    bool upgradeApplied = (effect.Type == "UnitUpgrade" || effect.Type == "BuffEquipment") && (afterTarget == null ||
                        afterTarget.Modifiers!.Upgrades.Count > target.Modifiers!.Upgrades.Count);
                    if ((effect.Type == "Heal" || effect.Type == "HealOverheal") && effect.Value >= 0 && target.Modifiers?.CanBeHealed == true || upgradeApplied) DrainDeaths();
                    if (effect.Type == "HealOverheal" && effect.Value >= 0)
                    {
                        int excess = Math.Max(0, unchecked(target.Health + effect.Value - target.MaxHealth));
                        if (excess > 0)
                        {
                            targetRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                            if (targetRoom == null) return UnsupportedTrain("Overheal target left the train during healing callbacks.");
                            RoomCombatResult attack = UnitAttackModel.Apply(targetRoom, id,
                                unchecked(excess * effect.Overheal!.AttackPerPoint));
                            if (!attack.Supported) return UnsupportedTrain(attack.UnsupportedReason!);
                            state = ReplaceRoom(state, attack.State!);
                            targetRoom = state.Rooms.Single(room => room.RoomIndex == targetRoom.RoomIndex);
                            RoomCombatResult health = UnitHealthModel.Apply(targetRoom, id,
                                unchecked(excess * effect.Overheal.MaxHealthPerPoint), refreshPyre: Refresh);
                            if (!health.Supported) return UnsupportedTrain(health.UnsupportedReason!);
                            state = ReplaceRoom(state, health.State!);
                            events.AddRange(health.Events); callbacks.AddRange(health.PendingCallbacks);
                            foreach (CombatStatus status in effect.Statuses)
                            {
                                targetRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == id));
                                if (targetRoom == null) return UnsupportedTrain("Overheal target left the train before status application.");
                                RoomCombatResult added = StatusApplicationModel.Apply(targetRoom, id,
                                    status.WithStacks(unchecked(excess * status.Stacks)));
                                if (!added.Supported) return UnsupportedTrain(added.UnsupportedReason!);
                                state = ReplaceRoom(state, added.State!);
                                events.AddRange(added.Events); callbacks.AddRange(added.PendingCallbacks);
                            }
                            DrainDeaths();
                        }
                    }
                    if (effect.Type == "BuffHealth" && effect.Value > 0 && target.Modifiers?.CanBeHealed == true &&
                        HealingModel.ModifiedAmount(effect.Value, target.Statuses, fromMaxHealthChange: true) >= 0) DrainDeaths();
                    if (effect.Type == "DebuffHealth" && afterTarget == null)
                    {
                        DrainDeaths();
                        focusedRoom = null; // Sacrifice/removal notification focus is not captured yet.
                    }
                    if (effect.Type == "FloorRearrange" || effect.Type == "AbilityTeleport")
                        positions = CardTargetModel.Positions(state);
                    if (applied.Outcome == RoomOutcome.BattleWon || applied.Outcome == RoomOutcome.PlayerDefeated)
                    {
                        if (outcome != RoomOutcome.Exchanged && outcome != applied.Outcome)
                            return UnsupportedTrain("Conflicting terminal results in one spell are not modeled.");
                        outcome = applied.Outcome;
                        bossDead |= outcome == RoomOutcome.BattleWon;
                    }
                    if (fireSpare && sourceCardId > 0 && state.Context!.FindCard(sourceCardId) is CardInstanceState sparedCard &&
                        sparedCard.MaskDescriptor?.SpareTriggers?.Count > 0)
                    {
                        CombatUnit? survivor = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == id);
                        if (survivor?.Health > 0)
                        {
                            DrainDeaths();
                            if (routingError != null) return UnsupportedTrain(routingError);
                            survivor = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == id);
                            if (survivor?.Health > 0)
                            {
                                CombatContext changed = CardSpareTriggerModel.Apply(state.Context!, sparedCard, survivor,
                                    selected.Preview, selected.Deployment, out string? spareError);
                                if (spareError != null) return UnsupportedTrain(spareError);
                                state = WithContext(state, changed);
                            }
                        }
                    }
                }
                if (effect.Type == FloorDamageModel.Effect && sweepRoom >= 0)
                {
                    DrainDeaths();
                    if (routingError != null) return UnsupportedTrain(routingError);
                }
                if (effect.Type == "SpawnOrStatus" && targets.UnitIds.Count > 0 &&
                    RoomSpawnCopyModel.Active(state.Rooms.Single(room => room.Units.Any(unit => unit.Id == targets.UnitIds[0]))))
                {
                    // Native also runs room duplication when this effect adds
                    // stacks to an existing target instead of creating a unit.
                    UnitCloneResult copied = RoomSpawnCopyModel.ExistingHorde(state, targets.UnitIds[0]);
                    if (!copied.Supported) return UnsupportedTrain(copied.UnsupportedReason!);
                    state = copied.State!; events.AddRange(copied.Events); callbacks.AddRange(copied.PendingCallbacks);
                    if (copied.Outcome != RoomOutcome.Exchanged) outcome = copied.Outcome;
                    positions = CardTargetModel.Positions(state);
                    if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                }
                if (effect.Type == "AddStatus" || effect.Type == "AddStatusPerMissingHp" || effect.Type == MissingHealthStatusModel.FriendlyEffect || effect.Type == "MultiplyStatus" ||
                    effect.Type == "MultiplyAllPositiveStatusEffects" || effect.Type == "AdjustAllStatusEffects" || effect.Type == "SpawnOrStatus") DrainDeaths();
            }
            // Natural play records TimesPlayed before OnCast/unit-play callbacks
            // drain the final queue. Direct effect callers request a settled result.
            // Settled deaths can still have outstanding spawner routing, even
            // when the callback list is empty. Finish that work at this boundary.
            if (!deferFinalCallbacks || callbacks.Count == 0) DrainDeaths();
            if (routingError != null) return UnsupportedTrain(routingError);
            CombatContext effectsContext = piles == null ? state.Context! : state.Context!.WithOtherPiles(piles);
            // Native temporarily hides this queue during OnCast, then restores it
            // for played-discard traits before the final card cleanup clears it.
            var discardDrawUpgrades = deferFinalCallbacks && !onCastEffects && !onUnplayedNegativeEffects &&
                CardDiscardDrawModel.Present(effectsContext.FindCard(sourceCardId)) ? effectsContext.Cards.NextDrawUpgrades : null;
            effectsContext = effectsContext.AfterCardEffects();
            state = WithContext(state, effectsContext);
            return new TrainSpellResult(state, outcome, events, collections: collections, otherPiles: piles,
                pendingCallbacks: deferFinalCallbacks ? callbacks : null, retainedUnits: retained.Values.ToArray(), playRules: definitions,
                discardDrawUpgrades: discardDrawUpgrades, deferredChooseDiscard: deferredChooseDiscard);

            void RouteDeadCard(int cardId)
            {
                // Native card-hover deaths only remove temporary actors; their
                // real source cards remain in Standby throughout the preview.
                if (source.Rooms.All(room => room.Preview)) return;
                CombatContext current = state.Context!;
                if (current.CardInstances != null && !current.CardInstances.Any(card => card.InstanceId == cardId) &&
                    (current.KillCamActivated == true || current.CardRegistry?.Any(card => card.InstanceId == cardId) == true))
                {
                    deferredExhaustion.Remove(cardId);
                    return;
                }
                CardPileState? standby = piles!.FirstOrDefault(pile => pile.Name == "Standby");
                CardPileState? exhausted = piles!.FirstOrDefault(pile => pile.Name == "Exhausted");
                CardToken? token = standby?.Cards.FirstOrDefault(card => card.InstanceId == cardId);
                if (token == null && exhausted?.Cards.Any(card => card.InstanceId == cardId) == true) return;
                // The settled character queue has already returned an Endless
                // carrier to Draw. Do not exhaust it again in the spell's
                // outer death cleanup or increment TimesExhausted.
                if (token == null && current.Cards.Draw.Any(card => card.InstanceId == cardId) &&
                    source.Rooms.SelectMany(room => room.Units).Any(unit => unit.SpawnerCardId == cardId &&
                        unit.Team == CombatTeam.Player && unit.Statuses.Any(status => status.Id == "endless" && status.Stacks > 0)))
                {
                    deferredExhaustion.Remove(cardId);
                    return;
                }
                if (standby == null || exhausted == null || token == null)
                {
                    routingError = "Missing dead spawner routing during the trigger queue.";
                    return;
                }
                piles = piles!.Select(pile => pile == standby ? CardPileModel.Remove(pile, cardId) :
                    pile == exhausted ? CardPileModel.Add(exhausted, token) : pile).ToArray();
                state = WithContext(state, state.Context!.WithOtherPiles(piles));
                if (deferredExhaustion.Remove(cardId)) state = WithContext(state, state.Context!.WithStatistics(
                    state.Context.LiveStatistics?.Increment(cardId, "TimesExhausted", requireTrackedCard: state.Context.CardInstances?.Count == 0)));
            }

            void DrainDeaths()
            {
                string? callbackError = null;
                bool drained = RoomCombatModel.DrainCharacterQueue(callbacks, queued =>
                {
                    RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == queued.RoomIndex);
                    var borrowed = fullTrain ? state.Rooms.Where(other => other.RoomIndex != room.RoomIndex)
                        .SelectMany(other => other.Units.Select(unit => (other.RoomIndex, Unit: unit))).ToArray() : null;
                    RoomCombatResult fired = RoomCombatModel.ApplyQueuedCharacterTrigger(room, queued, callbacks.Add, refreshPyre: Refresh,
                        externalTargets: borrowed);
                    if (!fired.Supported) { callbackError = fired.UnsupportedReason; return false; }
                    foreach (CombatUnit unit in fired.RetainedUnits)
                        if (borrowed?.Any(target => target.Unit.Id == unit.Id) != true || !ActorIsLive(unit)) retained[unit.Id] = unit;
                    state = ReplaceRoom(state, fired.State!); events.AddRange(fired.Events);
                    if (borrowed != null)
                        foreach (var target in borrowed)
                            state = ReplaceExternalActor(state, target.RoomIndex,
                                fired.RetainedUnits.Single(unit => unit.Id == target.Unit.Id));
                    if (fired.Outcome == RoomOutcome.BattleWon || fired.Outcome == RoomOutcome.PlayerDefeated) outcome = fired.Outcome;
                    return true;
                }, queued =>
                {
                    RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == queued.RoomIndex);
                    bool lastPhysicalDeath = queued.CompletePhysicalRemovalAfterQueue && !callbacks.Any(item =>
                        item.CompletePhysicalRemovalAfterQueue && item.Kind == "OnDeath" && item.Unit.Team == queued.Unit.Team && item.Unit.Id > queued.Unit.Id);
                    // A death-triggered relic can kill another unit before the
                    // outer dying actor releases its point. Centering needs both
                    // retained occupants, even after they leave the live room.
                    if (state.Context?.SpawnPoints != null)
                    {
                        var occupied = state.Context.SpawnPoints.Units.Where(point => point.Current?.RoomIndex == room.RoomIndex)
                            .Select(point => point.UnitId).ToHashSet();
                        var present = room.Units.Select(unit => unit.Id).ToHashSet();
                        room = new RoomCombatState(room.RoomIndex, room.Deployment, room.Units.Concat(retained.Values
                            .Where(unit => occupied.Contains(unit.Id) && !present.Contains(unit.Id))).ToArray(),
                            room.ExternalInteractions, room.Context, room.Preview, room.ActiveCompanionBossIds);
                    }
                    // Room modifiers run inside DoRoomCombat, where vacancies
                    // remain until the outer room completes. Card-play queues
                    // own the selection UI and center their final removal.
                    RoomCombatResult returned = lastPhysicalDeath && !duringRoomPreCombat ? RoomCombatModel.SettleQueuedSpawnerAndCenter(room, queued.Unit, refreshPyre: Refresh) :
                        RoomCombatModel.SettleQueuedSpawner(room, queued.Unit, queued.PreservePhysicalPoint, refreshPyre: Refresh);
                    if (!returned.Supported) { callbackError = returned.UnsupportedReason; return false; }
                    state = ReplaceRoom(state, returned.State!); return true;
                }, () =>
                {
                    TrainCombatResult updated = EnchantmentWorldModel.UpdateAll(state, callbacks.Add);
                    if (!updated.Supported) { callbackError = updated.UnsupportedReason; return false; }
                    state = updated.State!; return true;
                }, () => state.Context, message => callbackError = message);
                callbacks.Clear();
                if (!drained) routingError = callbackError ?? "Status callback queue failed.";
                if (state.Context!.OtherPiles != null) piles = state.Context.OtherPiles.ToArray();
                if (piles != null)
                    foreach (int id in pendingDeadRooms.Keys)
                    {
                        CombatUnit? dead = source.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == id);
                        if (dead?.SpawnerCardId > 0) RouteDeadCard(dead.SpawnerCardId);
                    }
                if (pendingDeadRooms.Count > 0) focusedRoom = pendingDeadRooms.Values.Last();
                pendingDeadRooms.Clear(); positions = CardTargetModel.Positions(state);
            }

            void FocusDamageStatuses(CombatUnit target, RoomCombatState room, int damage)
            {
                damage = Math.Max(0, damage);
                foreach (string id in new[] { "pyregel", "damage shield", "armor", "fragile" })
                {
                    CombatStatus? status = target.Statuses.FirstOrDefault(item => item.Id == id);
                    if (status == null || room.Deployment && status.SkipDuringDeployment) continue;
                    bool triggered = id == "pyregel" ? status.Stacks * status.ParamInt != 0 : damage > 0;
                    if (!triggered) continue;
                    bool? focus = status.RemoveWhenTriggered && (!room.Deployment || status.RemoveDuringDeployment) ? true :
                        target.Team == CombatTeam.Enemy ? status.TriggerVfxEnemy : status.TriggerVfxPlayer;
                    if (focus != false) focusedRoom = focus == true ? room.RoomIndex : (int?)null;
                    damage = id == "pyregel" ? checked(damage + status.Stacks * status.ParamInt) :
                        id == "damage shield" ? 0 : id == "armor" ? Math.Max(0, damage - status.Stacks * status.ParamInt) : damage;
                }
            }
        }

        private static string? Validate(TrainCombatState source, int roomIndex, IReadOnlyList<CardActionEffect> effects,
            int targetId, bool fullTrain, int selfUnitId = 0, int targetSpawnPointIndex = -1, int sourceCardId = 0)
        {
            if (fullTrain)
            {
                string? error = TrainCombatModel.Validate(source, linkedHealthOnly: MaximumHealthTemporaryPreview(source.Context, effects));
                if (error != null) return error;
            }
            RoomCombatState? selected = source.Rooms.FirstOrDefault(room => room.RoomIndex == roomIndex);
            if (selected == null) return "The selected spell room does not exist.";
            if (source.Context == null) return "A spell requires shared battle context.";
            if (effects.Any(effect => effect.Type == PyreAttackDamage))
            {
                string? abilityId = sourceCardId > 0 ? source.Context.FindCard(sourceCardId)?.DataId :
                    source.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == selfUnitId)?.Ability?.DataId;
                if (!fullTrain || selfUnitId <= 0 || abilityId != PyreStewardAbilityId ||
                    effects.Any(effect => effect.Type == PyreAttackDamage &&
                        effect is not { Target: "Room", AllowEnemy: true, AllowPlayer: false, Value: 1, Range: null }))
                    return "Pyre-attack damage requires the original Pyre Steward ability and its activating unit.";
                if (source.Context.Resources == null ||
                    source.Rooms.SelectMany(room => room.Units).Where(unit => unit.IsPyre).ToArray() is not [{ Modifiers: not null }])
                    return "Pyre-attack damage requires captured live Pyre stats and the saved attack offset.";
            }
            if (effects.Any(effect => effect.Type == "RandomDiscard"))
            {
                if (effects.Any(effect => effect.Type == "RandomDiscard" && (effect.Value < 0 || effect.Range?.Min < 0)))
                    return "Negative random discard counts are not modeled.";
                if (!RandomDiscardModel.EligibleCount(source.Context, sourceCardId, out string? discardError).HasValue)
                    return discardError;
            }
            if (effects.Any(effect => effect.Type == "AbilityTeleport") &&
                (!fullTrain || selfUnitId <= 0 || effects.Any(effect => effect.Type == "AbilityTeleport" && effect.Target is not ("Self" or "Room")) ||
                 source.Context.SpawnPoints == null))
                return "Unit ability teleport requires its activating actor and captured train spawn points.";
            if (effects.Any(effect => effect.Type == "FloorRearrange" && effect.Target == "Self") && selfUnitId <= 0)
                return "Self floor rearrangement requires its activating unit.";
            if (effects.Any(effect => effect.Type == "SacrificeOrFeed") && selfUnitId <= 0)
                return "Sacrifice-or-feed requires its activating unit.";
            foreach (CardActionEffect scaledStatus in effects.Where(effect => effect.Type == "AddStatusPerCasterStatus"))
            {
                if (selfUnitId <= 0 || scaledStatus.Statuses.Count < 2)
                    return "Scaled skill statuses require a captured actor and their original status definitions.";
            }
            foreach (CardActionEffect scaledStatus in effects.Where(effect => effect.Type == "AddStatusPerMissingHp" ||
                effect.Type == MissingHealthStatusModel.FriendlyEffect || effect.Type == MissingHealthStatusModel.CasterDamage))
            {
                if (scaledStatus.Statuses.Count != 1 || scaledStatus.Statuses[0].Stackable != true)
                    return "Missing-health/status-derived effects require one captured stackable status.";
                if (scaledStatus.Type == MissingHealthStatusModel.FriendlyEffect && !scaledStatus.FriendlyMissingHealthAllFloors.HasValue)
                    return "Friendly missing-health status requires its native room/tower scope.";
                if (!fullTrain && scaledStatus.Type == MissingHealthStatusModel.FriendlyEffect && scaledStatus.FriendlyMissingHealthAllFloors == true)
                    return "Tower missing-health status requires the complete train state.";
                if (scaledStatus.Type == MissingHealthStatusModel.CasterDamage && selfUnitId <= 0)
                    return "Status-scaled damage requires its captured activating caster.";
            }
            if (!fullTrain && effects.Any(effect => CardTargetModel.IsCrossRoom(effect.Target)))
                return "Cross-room spells require the complete train state.";
            if (fullTrain)
            {
                string? hoardRefreshError = ValidateHoardRefresh(source.Rooms.SelectMany(room => room.Units), source.Context, effects);
                if (hoardRefreshError != null) return hoardRefreshError;
            }
            foreach (CardActionEffect effect in effects.Where(effect => effect.Type == "SetMoonPhase" ||
                effect.Type == "AdvanceMoonPhase"))
            {
                string? moonError = MoonPhaseTransitionModel.Validate(source, effect, sourceCardId);
                if (moonError != null) return moonError;
            }
            foreach (CardActionEffect effect in effects.Where(effect => effect.Type == "RefreshMoonPhase"))
            {
                if (selected.Preview) continue;
                string? refreshError = RoomMoonPhaseModel.Refresh(source, effect.Value != 0).UnsupportedReason;
                if (refreshError != null) return refreshError;
            }
            string? validation = Validate(selected, effects, targetId);
            if (validation != null) return validation;
            if (CardTargetModel.IsRandom(effects[0].Target))
            {
                CardTargets candidates = CardTargetModel.RandomCandidates(source, roomIndex, effects[0]);
                if (!candidates.Supported) return candidates.UnsupportedReason;
                CombatUnit[] possible = source.Rooms.SelectMany(room => room.Units).Where(unit => candidates.UnitIds.Contains(unit.Id)).ToArray();
                foreach (CardActionEffect effect in effects.Skip(1))
                {
                    if (effect.Target == "DropTargetCharacter" && effect.Tests?.ShouldTest != false) break;
                    if (!(effects[0].Target == "RandomFromAnyRoom" && effect.Target == "StrongestLastTargetedCharactersRoom" ||
                        AttackChange(effect) && effect.Target.Contains("LastTargeted")) || effect.Tests?.ShouldTest == false || effect.Tests?.FailToCast != true) continue;
                    var outcomes = new List<bool>();
                    foreach (CombatUnit unit in possible)
                    {
                        CardTargets testTargets = CardTargetModel.Collect(source, roomIndex, effect, new[] { unit.Id }, isTesting: true);
                        if (!testTargets.Supported) return testTargets.UnsupportedReason;
                        int count = TestCount(source, effect, testTargets);
                        if (count < 0) return "All-status adjustment requires complete propagation metadata.";
                        outcomes.Add(PassesTest(effect, count, source.Context.AllScenarioBossesDead == true, source.Context));
                    }
                    if (outcomes.Distinct().Count() > 1) return "Mandatory last-target tests after random selection depend on the auxiliary test stream.";
                }
            }
            return null;
        }

        private static TrainCombatState SingleRoom(RoomCombatState room) => new TrainCombatState(new[] { room },
            Array.Empty<EnemyMovement>(), 1, room.Context);

        internal static TrainCombatState WithContext(TrainCombatState source, CombatContext context)
        {
            CombatUnit? adjustedPyre = RelicDeckPyreStatsModel.ChangedPyre(source.Context, context);
            return new TrainCombatState(source.Rooms.Select(room =>
            {
                if (adjustedPyre != null) room = RelicDeckPyreStatsModel.ReplaceHealth(room, adjustedPyre);
                return room.WithContext(context);
            }).ToArray(), source.Movement, source.EnemySlotsPerRoom, context);
        }

        private static bool RemovedLinkedGroup(TrainCombatState source, RoomCombatState changed) =>
            source.Context?.LifeLinks is { Actors.Count: 5 } links && links.Actors.All(actor => actor.TrueFinalBoss) &&
            changed.Context?.LifeLinks == null && changed.Context?.AllScenarioBossesDead == true && changed.Context.Enchantments != null;

        internal static TrainCombatState ReplaceRoom(TrainCombatState source, RoomCombatState changed)
        {
            // Removing an original true-final-boss body removes its complete
            // linked group, including actors on the other three floors.
            bool removedLinkedGroup = RemovedLinkedGroup(source, changed);
            RoomCombatState[] rooms = removedLinkedGroup ? changed.Context!.Enchantments!.Rooms.ToArray() :
                source.Rooms.Select(room => room.RoomIndex == changed.RoomIndex ? changed : room).ToArray();
            if (!removedLinkedGroup)
                RelicDeckPyreStatsModel.UpdateRemoteHealth(rooms, changed.RoomIndex, source.Context, changed.Context);
            if (!removedLinkedGroup && changed.Context?.LifeLinks is LifeLinkContext links && changed.Context.Enchantments is EnchantmentWorld world)
            {
                // A body API can write the shared owner's HP/max HP on another
                // floor. Preserve that write before the next world refresh.
                var prior = source.Context?.Enchantments?.Rooms.SelectMany(room => room.Units).ToDictionary(unit => unit.Id);
                var shared = world.Rooms.SelectMany(room => room.Units).Where(unit => links.Actors.Any(actor => actor.Id == unit.Id) &&
                    prior != null && prior.TryGetValue(unit.Id, out CombatUnit? old) &&
                    (old.Health != unit.Health || old.MaxHealth != unit.MaxHealth)).ToDictionary(unit => unit.Id);
                rooms = rooms.Select(room => new RoomCombatState(room.RoomIndex, room.Deployment,
                    room.Units.Select(unit => shared.TryGetValue(unit.Id, out CombatUnit? updated) ?
                        unit.WithHealthAndMaxHealth(updated.Health, updated.MaxHealth) : unit).ToArray(),
                    room.ExternalInteractions, room.Context, room.Preview, room.ActiveCompanionBossIds)).ToArray();
            }
            var alive = new HashSet<int>(rooms.SelectMany(room => room.Units).Select(unit => unit.Id));
            return WithContext(new TrainCombatState(rooms, source.Movement.Concat((changed.Context?.Enchantments?.Movement ?? Array.Empty<EnemyMovement>())
                .Where(move => !source.Movement.Any(old => old.UnitId == move.UnitId))).Where(move => alive.Contains(move.UnitId)).ToArray(),
                source.EnemySlotsPerRoom, changed.Context), changed.Context!);
        }

        private static bool ActorIsLive(CombatUnit unit) => unit.Health > 0 && unit.DeathState?.IsDestroyed != true &&
            unit.DeathState?.IsDespawned != true;

        internal static TrainCombatState ReplaceExternalActor(TrainCombatState source, int roomIndex, CombatUnit actor)
        {
            CombatContext context = source.Context!;
            bool live = ActorIsLive(actor);
            RoomCombatState[] rooms = source.Rooms.Select(room =>
            {
                if (room.RoomIndex != roomIndex) return new RoomCombatState(room.RoomIndex, room.Deployment, room.Units,
                    room.ExternalInteractions, context, room.Preview, room.ActiveCompanionBossIds);
                CombatUnit[] units = room.Units.Select(unit => unit.Id == actor.Id && live ? actor : unit)
                    .Where(unit => unit.Id != actor.Id || live).ToArray();
                return new RoomCombatState(room.RoomIndex, room.Deployment, units, room.ExternalInteractions, context,
                    room.Preview, room.ActiveCompanionBossIds);
            }).ToArray();
            var activeIds = rooms.SelectMany(room => room.Units).Select(unit => unit.Id).ToHashSet();
            return WithContext(new TrainCombatState(rooms, source.Movement.Where(move => activeIds.Contains(move.UnitId)).ToArray(),
                source.EnemySlotsPerRoom, context), context);
        }

        internal static TrainSpellResult ApplyUnitAttackTurn(TrainCombatState source, int roomIndex, int actorId,
            Func<CombatContext, bool, RelicPyreAttackRefreshResult> refreshPyre, bool ignoreAttackPrevention = true,
            IReadOnlyList<int>? overrideTargets = null, CombatTeam? targetTeam = null)
        {
            RoomCombatState? attackRoom = source.Rooms.FirstOrDefault(room => room.RoomIndex == roomIndex);
            RoomCombatState? actorRoom = source.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == actorId));
            CombatUnit? actor = actorRoom?.Units.FirstOrDefault(unit => unit.Id == actorId);
            if (attackRoom == null || actorRoom == null || actor == null)
                return UnsupportedTrain("Unit attack requires a live actor and attack room.");
            bool external = actorRoom.RoomIndex != attackRoom.RoomIndex;
            RoomCombatResult turn = RoomCombatModel.ApplyUnitTurn(attackRoom, actorId, refreshPyre,
                ignoreAttackPrevention: ignoreAttackPrevention, externalActor: external ? actor : null,
                overrideTargets: overrideTargets, targetTeam: targetTeam);
            if (!turn.Supported) return UnsupportedTrain(turn.UnsupportedReason!);

            TrainCombatState changed;
            CombatUnit? updatedActor = null;
            if (!external) changed = ReplaceRoom(source, turn.State!);
            else
            {
                updatedActor = turn.RetainedUnits.FirstOrDefault(unit => unit.Id == actorId);
                if (updatedActor == null)
                    return UnsupportedTrain("External unit attack did not retain the actor's updated state.");
                CombatContext context = turn.State!.Context!;
                // Group death can remove actors on every floor while the
                // commanded attacker stays in its original physical room.
                IReadOnlyList<RoomCombatState> physicalRooms = RemovedLinkedGroup(source, turn.State)
                    ? context.Enchantments!.Rooms : source.Rooms;
                RoomCombatState[] rooms = physicalRooms.Select(room =>
                {
                    if (room.RoomIndex == attackRoom.RoomIndex) return turn.State;
                    if (room.RoomIndex != actorRoom.RoomIndex) return new RoomCombatState(room.RoomIndex, room.Deployment,
                        room.Units, room.ExternalInteractions, context, room.Preview, room.ActiveCompanionBossIds);
                    bool actorAlive = updatedActor.Health > 0 && updatedActor.DeathState?.IsDestroyed != true &&
                        updatedActor.DeathState?.IsDespawned != true;
                    CombatUnit[] units = room.Units.Select(unit => unit.Id == actorId && actorAlive ? updatedActor : unit)
                        .Where(unit => unit.Id != actorId || actorAlive).ToArray();
                    return new RoomCombatState(room.RoomIndex, room.Deployment, units, room.ExternalInteractions, context,
                        room.Preview, room.ActiveCompanionBossIds);
                }).ToArray();
                var aliveIds = new HashSet<int>(rooms.SelectMany(room => room.Units).Select(unit => unit.Id));
                changed = WithContext(new TrainCombatState(rooms, source.Movement.Where(move => aliveIds.Contains(move.UnitId)).ToArray(),
                    source.EnemySlotsPerRoom, context), context);
            }
            IReadOnlyList<CombatUnit> retained = turn.RetainedUnits.Where(unit => !external || unit.Id != actorId ||
                updatedActor!.Health <= 0 || updatedActor.DeathState?.IsDestroyed == true || updatedActor.DeathState?.IsDespawned == true).ToArray();
            return new TrainSpellResult(changed, turn.Outcome, turn.Events, otherPiles: changed.Context!.OtherPiles,
                pendingCallbacks: turn.PendingCallbacks, retainedUnits: retained);
        }

        private static bool MaximumHealthTemporaryPreview(CombatContext? context, IReadOnlyList<CardActionEffect> effects) =>
            context?.LifeLinks?.TemporaryPreviewIds != null && effects.Count > 0 &&
            effects.All(effect => effect.Type is "BuffHealth" or "DebuffHealth");

        private static string? Validate(RoomCombatState source, IReadOnlyList<CardActionEffect> effects, int targetId)
        {
            string? error = RoomCombatModel.Validate(source, linkedHealthOnly: MaximumHealthTemporaryPreview(source.Context, effects));
            if (error != null) return error;
            if (source.Context == null || effects.Count == 0) return "A spell requires context and effects.";
            if (RequiresUnitTarget(effects) && !source.Units.Any(unit => unit.Id == targetId)) return "The spell target is missing.";
            if (effects[0].Tests?.ShouldTest == false && effects.Skip(1).Any(effect => effect.Target.Contains("LastTargeted")))
                return "Casting with an untested first effect requires uncaptured target history.";
            if (CardTargetModel.IsRandom(effects[0].Target) && effects[0].AllowEnemy && effects[0].AllowPlayer && effects.Skip(1).Any(effect =>
                effect.Tests?.ShouldTest != false && effect.Tests?.FailToCast == true && effect.Target == "LastTargetedCharacters" &&
                (effects[0].AllowEnemy && !effect.AllowEnemy || effects[0].AllowPlayer && !effect.AllowPlayer)))
                return "Mandatory last-target team tests after random selection depend on the auxiliary test stream.";
            foreach (CardActionEffect effect in effects)
            {
                if (DevotionModel.HasRequirements(effect.Tests))
                {
                    string? requirementError = DevotionModel.Validate(source.Context);
                    if (requirementError != null) return requirementError;
                    if (effect.Type is "ReplayTrigger" or "UpgradeDeckSpells" or "MergeEquipment" or "Unbox" or
                        "MixRandom" or "Mix" or "CraftSpike" or "CopyLastTurn" or "GenerateUpgradedCopy")
                        return "Devotion-gated special card effects require separate native application calibration.";
                }
                string? filterError = effect.Target == "Pyre" ? null : effect.Filters?.Validate();
                if (filterError != null) return filterError;
                if ((effect.Type == "AddStatus" || effect.Type == DevotionStatusModel.Effect) && (effect.Tests?.StrictTargets == true || effect.Target is "DropTargetCharacter" or "RoomExceptDropTarget") &&
                    effect.Statuses.Any(status => status.Stackable == false) &&
                    (effect.Statuses.Count != 1 || effect.TargetSubtype.Length != 0 || effect.Filters?.IgnoreBosses == true || CardTargetModel.IsRandom(effect.Target)))
                    return "Nonstackable status tests require one fixed status, an unrestricted subtype and deterministic targets.";
                if (effect.Range != null && effect.Type != "CopyUnits" && effect.Type != "Bump" && effect.Type != "DiscardHand" && effect.Type != "RandomDiscard" && effect.Type != "Generate" && effect.Type != "AdjustCapacity" && effect.Type != "AttachRoomCapacity" && effect.Type != "ScheduleNextDrawUpgrade" &&
                    !AbilityLifecycleModel.IsEffect(effect.Type))
                {
                    if (effect.Type == "AdjustAllStatusEffects") return "Status adjustment effects use a fixed integer value, not an integer range.";
                    if (!EnergyModel.IsEffect(effect.Type) && effect.Type != ForgePointsModel.Effect && effect.Type != DevotionModel.Effect && !new[] { "Damage", ExaltationModel.Effect, DragThemDownModel.Effect, FloorDamageModel.Effect, "DamagePerHp", "Heal", "HealOverheal", "AddStatus", DevotionStatusModel.Effect, "MultiplyStatus", "MultiplyAllPositiveStatusEffects", "BuffAttack", "DebuffAttack", "BuffHealth", "DebuffHealth", "Draw", "DrawType", "DrawNextTurn" }.Contains(effect.Type))
                        return "Unmodeled range consumer " + effect.Type;
                    string? rangeError = effect.Range.Validate();
                    if (rangeError != null) return rangeError;
                }
                if (effect.Type == "RewardGold")
                {
                    if (!effect.GoldCostRequired.HasValue) return "Missing native gold cost requirement.";
                    if (effect.Range != null) return "Gold rewards with setup-time range initialization require captured runtime effect amounts.";
                    if (source.Context.Resources == null) return "Gold rewards require captured Pyre and gold resource rules.";
                    continue;
                }
                if (effect.Type == "AdjustDragonsHoard")
                {
                    if (effect.Range != null) return "Dragon's Hoard adjustments with setup-time ranges require captured runtime amounts.";
                    if (source.Context.QueryFrame?.DragonsHoard == null || source.Context.Resources?.DragonsHoardCap == null)
                        return "Dragon's Hoard adjustments require captured current amount and cap.";
                    if (source.Context.Resources.DragonsHoardCap < 0) return "Invalid Dragon's Hoard cap.";
                    string? hoardRefreshError = ValidateHoardRefresh(source.Units, source.Context, [effect]);
                    if (hoardRefreshError != null) return hoardRefreshError;
                    continue;
                }
                if (effect.Type == "RewardGoldPerDragonHoard")
                {
                    if (effect.Range != null) return "Dragon's Hoard gold rewards with setup-time ranges require captured runtime amounts.";
                    if (source.Context.QueryFrame?.DragonsHoard == null || source.Context.Resources == null)
                        return "Dragon's Hoard gold rewards require captured amount and gold resource rules.";
                    continue;
                }
                if (effect.Type is "HealTrain" or "HealTrainPerEmber")
                {
                    if (effect.Target != "Pyre" || source.Preview || effect.Range != null)
                        return "Train healing requires a fixed Pyre target outside preview.";
                    if (source.Context.Resources?.TowerHealingDisabled == null)
                        return "Train healing requires captured tower-healing rules.";
                    continue;
                }
                if (effect.Type == "FeederRules")
                {
                    if (effect.Range != null || !effect.AllowPlayer || effect.AllowEnemy)
                        return "Forced feeding requires captured player targets and fixed parameters.";
                    continue;
                }
                if (effect.Type == "HandUpgrade")
                {
                    if (effect.Upgrade == null) return "Missing hand upgrade definition.";
                    if (effect.Target != "Hand" && effect.Target != "Room") return "Unmodeled hand upgrade target collection.";
                    continue;
                }
                if (effect.Type == "UpgradeDeckSpells")
                {
                    if (effect.Upgrade == null) return "Missing deck spell upgrade definition.";
                    if (effect.Lifetime != "TemporaryUntilEndOfBattle") return "Deck spell upgrade has an unsupported lifetime.";
                    if (source.Context.CardInstances == null || source.Context.CardRegistry == null || source.Context.OtherPiles == null)
                        return "Deck spell upgrade requires captured card definitions, instances and all piles.";
                    if (effect.Upgrade.ExternalInteractions.Count > 0) return string.Join("; ", effect.Upgrade.ExternalInteractions);
                    continue;
                }
                if (effect.Type == "CraftSpike")
                {
                    if (effect.Value != 1 || effect.SpikeRecipe == null || effects.Count != 1)
                        return "Spike crafting requires the original single-stage fixed recipe.";
                    continue;
                }
                if (effect.Type == "CopyLastTurn")
                {
                    if (effect.Generation == null) return "Last-turn copying requires original creation templates.";
                    CardLastTurnCopyModel.EligibleCards(source.Context!, effect, out string? historyError);
                    if (historyError != null) return historyError;
                    continue;
                }
                if (effect.Type == "GenerateUpgradedCopy")
                {
                    if (effect.Generation == null || !effect.Generation.RequireCopyableSource)
                        return "Missing upgraded-copy source or generation rules.";
                    continue;
                }
                if (effect.Type is "FreezeCard" or "FreezeAllCards" or "DuplicateCard")
                {
                    if (source.Context?.CardRegistry == null) return "Hand-card choice requires captured card instances.";
                    continue;
                }
                if (effect.Type == "ChooseDiscard")
                {
                    string? chooseError = CardChooseDiscardModel.Validate(effect, source.Context);
                    if (chooseError != null) return chooseError;
                    continue;
                }
                if (effect.Type == "Recursion")
                {
                    string? recursionError = CardRecursionModel.Validate(effect, source.Context.OtherPiles, source.Context.Cards);
                    if (recursionError != null) return recursionError;
                    continue;
                }
                if (effect.Type != "Mix" && effect.Type != "MixRandom" && effect.Type != "Unbox" && !CardOnlyPileTarget(effect) && !CardTargetModel.Supports(effect.Target))
                    return "Unimplemented spell targeting " + effect.Target;
                if (effect.Type == "ScheduleNextDrawUpgrade")
                {
                    if (effect.NextDrawUpgrade == null) return "Missing next-draw upgrade definition.";
                    if (source.Context.Cards.NextDrawUpgrades == null) return "Missing captured next-draw upgrade queue.";
                    if (!source.Context.Cards.NextUpgradeReferenceId.HasValue) return "Missing captured next-draw upgrade reference allocation.";
                    if (effect.NextDrawUpgrade.Upgrade.ExternalInteractions.Count > 0)
                        return string.Join("; ", effect.NextDrawUpgrade.Upgrade.ExternalInteractions);
                    continue;
                }
                if (effect.Type == "DrawType")
                {
                    if (effect.TypedDraw == null) return "Missing typed-draw definition.";
                    continue;
                }
                if (effect.Type == "RemoveStatus")
                {
                    string? removalError = StatusRemovalModel.Validate(effect, source);
                    if (removalError != null) return removalError;
                    continue;
                }
                if (effect.Type == "RemoveAllStatusEffects")
                {
                    string? removalError = StatusRemovalModel.ValidateAll(effect);
                    if (removalError != null) return removalError;
                    continue;
                }
                if (effect.Type is "Sacrifice" or "SacrificeOrFeed" && !effect.DoNotFullyRemove.HasValue)
                    return "Missing native do-not-fully-remove sacrifice parameter.";
                if (effect.Type == "DamageByUnitsKilled" &&
                    (effect.Target != "Room" || !effect.AllowEnemy || !effect.AllowPlayer ||
                     string.IsNullOrEmpty(effect.TargetSubtype) || effect.Range != null || effect.Value < 0))
                    return "Damage by killed units requires a fixed room multiplier and subtype on both teams.";
                if (AbilityLifecycleModel.IsEffect(effect.Type))
                {
                    if (effect.AbilityChange == null) return "Missing lifecycle effect definition.";
                    continue;
                }
                if (AbilityCooldownModel.IsEffect(effect.Type))
                {
                    if (!effect.CooldownParameter.HasValue) return "Missing ability cooldown parameter.";
                    if (effect.Type == "ResetCooldown" && source.Context?.StatusRules.All(rule => rule.Id != "cooldown") != false)
                        return "Missing cooldown status definition.";
                    continue;
                }
                if (effect.Type == "AdjustCapacity")
                {
                    string? capacityError = RoomCapacityModel.Validate(source.Context);
                    if (capacityError != null) return capacityError;
                    continue;
                }
                if (effect.Type == "AdjustMaxCorruption" || effect.Type == "AdjustCorruption" ||
                    effect.Type == "AddPermanentCorruption")
                {
                    string? corruptionError = RoomCorruptionModel.Validate(source.Context, effect);
                    if (corruptionError != null) return corruptionError;
                    continue;
                }
                if (effect.Type == "AttachRoomCapacity")
                {
                    if (effect.RoomAttachment == null || effect.RoomAttachment.AttachmentType != 0)
                        return "Missing supported primary capacity attachment definition.";
                    string? capacityError = RoomCapacityModel.Validate(source.Context);
                    if (capacityError != null) return capacityError;
                    continue;
                }
                if (effect.Type == "DrawNextTurn")
                {
                    if (source.Context?.Cards.BonusDraw == null) return "Missing bonus-draw state.";
                    string? bonusError = BonusDrawModel.Validate(source.Context.Cards);
                    if (bonusError != null) return bonusError;
                    if (effect.Upgrade?.ExternalInteractions.Count > 0) return string.Join("; ", effect.Upgrade.ExternalInteractions);
                    continue;
                }
                if (EnergyModel.IsEffect(effect.Type))
                {
                    string? energyError = EnergyModel.Validate(source.Context);
                    if (energyError != null) return energyError;
                    continue;
                }
                if (effect.Type == "RefreshMoonPhase")
                {
                    // The train-level validator checks this global operation
                    // with all rooms and callback actors in scope.
                    continue;
                }
                if (effect.Type == "SetMoonPhase" || effect.Type == "AdvanceMoonPhase")
                    continue;
                if (effect.Type == DevotionModel.Effect)
                {
                    string? devotionError = DevotionModel.Validate(source.Context);
                    if (devotionError != null) return devotionError;
                    if (!effect.DevotionPerLevel.HasValue) return "Missing native additional Devotion per level.";
                    continue;
                }
                if (effect.Type == DevotionStatusModel.Effect)
                {
                    string? devotionError = DevotionModel.Validate(source.Context);
                    if (devotionError != null) return devotionError;
                    if (!effect.DevotionLevelsPerGrant.HasValue) return "Missing native Devotion levels per status grant.";
                }
                if (effect.Type == ForgePointsModel.Effect)
                {
                    string? forgeError = ForgePointsModel.Validate(source.Context);
                    if (forgeError != null) return forgeError;
                    continue;
                }
                if (effect.Type == "PlayUnitTrigger")
                {
                    if (effect.UnitTriggerKind is not ("OnEaten" or "OnDeath") || effect.Range != null)
                        return "Unit-trigger cards require a calibrated fixed OnEaten or OnDeath payload.";
                    continue;
                }
                if (effect.Type == ExaltationModel.Effect)
                {
                    if (!effect.ExaltationHeal.HasValue || effect.ExaltationHeal.Value < 0)
                        return "Exaltation requires its captured nonnegative, unscaled healing amount.";
                    continue;
                }
                if (effect.Type == "HealRelative")
                {
                    if (!effect.HealDamageMultiplier.HasValue || effect.Range != null || effect.Value < 0 ||
                        effect.Target != "DropTargetCharacter" || !effect.AllowPlayer || effect.AllowEnemy)
                        return "Heal-relative damage requires the calibrated fixed player drop target and nonnegative heal.";
                    continue;
                }
                if (effect.Type == "Unbox")
                {
                    if (source.Context?.CardInstances == null)
                        return "Unboxing requires captured card instances.";
                    continue;
                }
                if (effect.Type == "MergeEquipment")
                {
                    if (effect.EquipmentMerge == null || source.Context?.CardInstances == null)
                        return "Equipment merging requires output, filters and source instances.";
                    EquipmentMergeModel.Eligible(source.Context, effect.EquipmentMerge, out string? mergeError);
                    if (mergeError != null) return mergeError;
                    continue;
                }
                if (effect.Type == "MixRandom")
                {
                    if (source.Context.MixState == null || effect.Range != null || effect.Value < 0)
                        return "Random mixing requires captured selection state and a nonnegative fixed count.";
                    continue;
                }
                if (effect.Type == "ReturnUnit")
                {
                    if (effect.UnitReturn == null || source.Context?.OtherPiles == null || source.Context.CardInstances == null)
                        return "Unit recall requires captured options, piles and spawners.";
                    continue;
                }
                if (effect.Type == "ReplayTrigger")
                {
                    if (effect.UnitTriggerKind != "OnSpawn" || source.Context.TriggerCounts?.ReplayHistory == null)
                        return "Replay requires captured OnSpawn history and a self target.";
                    continue;
                }
                if (effect.Type is "SwapStats" or "StatusNull" or "SacrificeOrFeed" or PyreAttackDamage) continue;
                if (effect.Type == "SummonChoice")
                {
                    if (effect.Target != "Room" || effect.SummonChoice?.CardlessStatus == null ||
                        effect.SummonChoice.Pool.Any(card => card.HasSpawnCharacter && card.Unit == null) ||
                        !source.Preview && source.Context.SpawnPoints == null)
                        return "Summon choice requires a room, captured candidates, cardless status and physical positions.";
                    continue;
                }
                if (effect.Type == "Mix")
                {
                    if (effect.Value < 1 || source.Context.MixState == null || source.Context.OtherPiles == null)
                        return "Mix requires a positive draft size and captured elixir state.";
                    continue;
                }
                if (!new[] { "Null", "CopyUnits", "Bump", "AbilityTeleport", "AttackWithUnit", "AttackTargetsWithSelfUnit", "Damage", "DamageCurrentHealthPercent", FloorDamageModel.Effect, "DamagePerSourceAttack", "DamagePerHp", "DamageByUnitsKilled", "TransferAttackFromUnit", "TransferAllStatusesFromUnit", "TransferAllStatuses", "Heal", "HealOverheal", "SetHealth", UnitHealthPercentModel.Effect, DiscardHandStatusModel.Effect, DragThemDownModel.Effect, "Sacrifice", "Kill", "AddStatus", DevotionStatusModel.Effect, "AddStatusPerCasterStatus", "AddStatusPerMissingHp", MissingHealthStatusModel.FriendlyEffect, MissingHealthStatusModel.CasterDamage, "RemoveAllStatusEffects", "MultiplyStatus", "MultiplyAllPositiveStatusEffects", "AdjustAllStatusEffects", "AddStatusPerOtherEffect", "SpawnOrStatus", "FloorRearrange", "UnitUpgrade", "UnitUpgradePerStatus", "BuffEquipment", "RemoveUnitUpgrade", "AttachEquipment", "RemoveEquipment", "BuffAttack", "DebuffAttack", "BuffHealth", "DebuffHealth", "Draw", "DiscardHand", "RandomDiscard", "Generate" }.Contains(effect.Type))
                    return "Unimplemented spell effect " + effect.Type;
                if (effect.Type == "TransferAllStatuses" &&
                    (effect.Target != "DropTargetCharacter" || effect.Statuses.Count != 1))
                    return "Room-status transfer requires one selected target and status definition.";
                if (effect.Type == "TransferAllStatusesFromUnit" &&
                    (effect.Target != "LastSacrificedCharacter" || effect.Value != 2 || effect.Statuses.Count != 0))
                    return "Unmodeled status-transfer configuration.";
                if (effect.Type == "TransferAttackFromUnit" && (effect.Value < 0 || effect.Value > 1))
                    return "Unknown attack transfer recipient mode.";
                if (effect.Type == "SetHealth" && effect.Value <= 0)
                    return "SetHealth requires a positive health value.";
                if (effect.Type == "Generate" && effect.Generation == null) return "Missing generated card rules.";
                if ((effect.Type == "UnitUpgrade" || effect.Type == "UnitUpgradePerStatus" ||
                    effect.Type == "BuffEquipment" || effect.Type == "RemoveUnitUpgrade") && effect.Upgrade == null)
                    return "Missing unit upgrade definition.";
                if (effect.Type == "UnitUpgradePerStatus" && (effect.Target != "Self" || effect.Statuses.Count == 0))
                    return "Status-scaled unit upgrades require a captured self target and status filters.";
                if (effect.Type == "BuffEquipment" && effect.Lifetime != "TemporaryUntilUnitDeath")
                    return "Equipment buffs require the native unit-death lifetime.";
                if (effect.Value < 0 && !AttackChange(effect) && effect.Type != ForgePointsModel.Effect && !new[] { "CopyUnits", "Bump", "Damage", FloorDamageModel.Effect, "DamagePerSourceAttack", "DamagePerHp", "Heal", "HealOverheal", "AddStatus", DevotionStatusModel.Effect, MissingHealthStatusModel.FriendlyEffect, MissingHealthStatusModel.CasterDamage, "AddStatusPerOtherEffect", "SpawnOrStatus", "MultiplyAllPositiveStatusEffects", "AdjustAllStatusEffects", "AdjustDragonsHoard", "BuffHealth", "DebuffHealth", "Draw", "DiscardHand", "Generate" }.Contains(effect.Type) ||
                    effect.Type == "FloorRearrange" && effect.Value > 1) return "Invalid spell effect value.";
                if (effect.Type == "BuffHealth" && effect.Lifetime != "" && effect.Lifetime != "TemporaryUntilEndOfBattle" &&
                    effect.Lifetime != "TemporaryUntilUnitDeath") return "Unmodeled maximum-health buff lifetime.";
                if (effect.Type == "FloorRearrange" && effect.Target != "DropTargetCharacter" &&
                    effect.Target != "FrontInRoom" && effect.Target != "StrongestLastTargetedCharactersRoom" && effect.Target != "LastTargetedCharacters" &&
                    effect.Target != "Self" && effect.Target != "RandomInRoom")
                    return "Uncalibrated floor rearrangement target selector.";
                if (effect.Type == "AdjustAllStatusEffects" && (!effect.StatusAdjustmentFilter.HasValue || effect.StatusAdjustmentFilter < 0 || effect.StatusAdjustmentFilter > 1))
                    return "Unmodeled all-status adjustment filter.";
                if ((effect.Type == "AddStatus" || effect.Type == DevotionStatusModel.Effect || effect.Type == "MultiplyStatus") && effect.Statuses.Count == 0)
                    return "A status effect requires at least one status definition.";
                if (effect.Type == "HealOverheal" && (effect.Overheal == null || effect.Value < 0 || effect.Range?.Min < 0))
                    return "Overheal requires its captured multipliers and a nonnegative healing amount.";
                if (effect.Type == "AddStatusPerOtherEffect" && effect.Statuses.Count < 2)
                    return "A per-status effect requires both applied and counted status definitions.";
                if (effect.Type == "SpawnOrStatus" && (effect.Statuses.Count == 0 || effect.SpawnFallbackUnit == null))
                    return "Spawn-or-status requires a status and fallback unit definition.";
                foreach (CombatStatus status in effect.Statuses)
                {
                    // This unit validates a definition, not captured live attack history.
                    // Retain the context for status rules while satisfying its cache guard.
                    var test = new CombatUnit(0, "status-validation", CombatTeam.Player, 0, 1, 1, false, false, false, new[] { status },
                        modifiers: new UnitModifiers(0, 0, 0, 1, 1, true, false, Array.Empty<CardUpgradeModifier>(),
                            damageBuffFromStatusEffects: 0),
                        hordeDefinition: status.Id == "horde" ? new HordeBaseStats(0, 1) : null);
                    error = RoomCombatModel.Validate(new RoomCombatState(source.RoomIndex, source.Deployment,
                        new[] { test }, Array.Empty<string>(), source.Context, source.Preview, source.ActiveCompanionBossIds));
                    if (error != null) return error;
                }
            }
            return null;
        }

        internal static string? ValidateHoardRefresh(IEnumerable<CombatUnit> units, CombatContext? context,
            IReadOnlyList<CardActionEffect> effects)
        {
            if (context?.QueryFrame?.DragonsHoard is not int current || context.Resources?.DragonsHoardCap is not int cap || cap < 0)
                return null;
            bool changes = effects.Where(effect => effect.Type == "AdjustDragonsHoard")
                .Any(effect => Math.Clamp(unchecked(current + effect.Value), 0, cap) != current);
            if (!changes) return null;
            return units.Where(unit => unit.Team == CombatTeam.Player && unit.SpawnerCardId > 0)
                .Any(unit => context.FindCard(unit.SpawnerCardId)?.UnitUpgradeScalingTraits?
                    .Any(trait => trait.Query.Type == "DragonsHoardAmount") == true)
                ? "Dragon's Hoard changes with active resource-scaled unit upgrades require native stat refresh."
                : null;
        }

        private static CardTargets Collect(TrainCombatState state, int roomIndex, CardActionEffect effect, IReadOnlyList<int> last,
            CombatUnit? initial, int dropPosition, int index, BattlePlayRules? definitions, bool isTesting = false,
            IReadOnlyDictionary<int, int>? pendingDeadRooms = null, IReadOnlyDictionary<int, int>? positions = null, int selfUnitId = 0,
            int sourceCardId = 0, int lastSacrificedUnitId = 0, bool hasPriorTargets = false, CombatUnit? retainedSelf = null,
            bool? previewDropOverride = null, CombatUnit? retainedDropTarget = null)
        {
            if ((effect.Type is "Damage" or "Heal") && effect.Target == "DropTargetCharacter" && previewDropOverride == true)
            {
                RoomCombatState room = state.Rooms.Single(item => item.RoomIndex == roomIndex);
                // GameEffectHelper decides whether to override DropTargetCharacter
                // from the card's main effects, including while running OnCast.
                if (state.Context?.Enchantments?.TemporaryPreviewUnitIds != null &&
                    retainedDropTarget?.Health <= 0 && retainedDropTarget.DeathState?.HasFinishedDying == true &&
                    !state.Rooms.SelectMany(item => item.Units).Any(unit => unit.Id == retainedDropTarget.Id))
                    return CardTargetModel.Collect(room.WithUnits(new[] { retainedDropTarget }), effect, last,
                        retainedDropTarget.Team, 0, isTesting: isTesting);
            }
            // A completed OnShift death removes the native ability caster before
            // the following scalar status effects collect Self again. Keep the
            // rejection for unknown actors and other retained-actor effects.
            if (effect.Target == "Self" && effect.Type is "AddStatus" or DevotionStatusModel.Effect or "AddStatusPerOtherEffect" &&
                retainedSelf?.Health <= 0 && retainedSelf.DeathState?.HasFinishedDying == true &&
                retainedSelf.DeathState.IsBeingRemoved &&
                state.Rooms.SelectMany(room => room.Units).All(unit => unit.Id != selfUnitId))
                return new CardTargets(Array.Empty<int>());
            // Self keeps the dead caster while its physical removal is queued.
            // RunUnitTurn stops before attacking when IsDead. Admit this no-op
            // only without turn triggers or statuses that execute turn effects;
            // those require a separate retained-actor turn lifecycle.
            if (effect.Target == "Self" && effect.Type == "AttackWithUnit" && !effect.UseSelectedRoom &&
                retainedSelf?.Health <= 0 && retainedSelf.DeathState?.HasFinishedDying == true &&
                retainedSelf.Triggers.All(trigger => trigger.Kind != "OnTurnBegin") && retainedSelf.Statuses.All(status =>
                    status.Id is "cooldown" or "unit_ability" or "unit_ability_available" or "spite" or "fullmoon" or "buff" or "scorch") &&
                state.Rooms.SelectMany(room => room.Units).All(unit => unit.Id != selfUnitId))
                return CardTargetModel.Collect(state.Rooms.Single(room => room.RoomIndex == roomIndex)
                    .WithUnits(new[] { retainedSelf }), effect, last, isTesting: isTesting, selfUnitId: selfUnitId);
            // Sacrifice's native Self target remains the ability actor even
            // after an earlier damage effect removed it. Its own-ability and
            // sacrifice callbacks still run against the retained object.
            if (effect.Target == "Self" && effect.Type == "Sacrifice" &&
                retainedSelf?.Health <= 0 && retainedSelf.DeathState?.HasFinishedDying == true &&
                state.Rooms.SelectMany(room => room.Units).All(unit => unit.Id != selfUnitId))
                return CardTargetModel.Collect(state.Rooms.Single(room => room.RoomIndex == roomIndex)
                    .WithUnits(new[] { retainedSelf }), effect, last, isTesting: isTesting, selfUnitId: selfUnitId);
            if (effect.Type == "CopyLastTurn")
            {
                IReadOnlyList<int> cards = CardLastTurnCopyModel.EligibleCards(state.Context!, effect, out string? error);
                return new CardTargets(Array.Empty<int>(), error, cardIds: cards);
            }
            if (effect.Type == "DuplicateCard")
            {
                IReadOnlyList<int> cardIds = CardDuplicateModel.EligibleCards(state.Context!, effect, sourceCardId, out string? error);
                return new CardTargets(Array.Empty<int>(), error, cardIds: cardIds);
            }
            if (effect.Type == "FreezeCard")
            {
                IReadOnlyList<int> cardIds = CardFreezeModel.EligibleCards(state.Context!, sourceCardId, out string? error);
                return new CardTargets(Array.Empty<int>(), error, cardIds: cardIds);
            }
            if (effect.Type == "ChooseDiscard")
            {
                IReadOnlyList<int> cardIds = CardChooseDiscardModel.EligibleCards(state.Context!, effect,
                    sourceCardId, out string? error);
                return new CardTargets(Array.Empty<int>(), error, cardIds: cardIds);
            }
            if (effect.Type == "Recursion")
            {
                IReadOnlyList<int> cardIds = CardRecursionModel.EligibleCards(state.Context!.Cards,
                    state.Context.OtherPiles, effect, definitions, sourceCardId, out string? error,
                    state.Context.CardRegistry, OriginalAllSubtypesModel.Active(state.Context, deployment: state.Context.QueryFrame?.Turn == 0));
                return new CardTargets(Array.Empty<int>(), error, cardIds: cardIds);
            }
            if (effect.Type == "SpawnOrStatus")
            {
                RoomCombatState? room = state.Rooms.FirstOrDefault(item => item.RoomIndex == roomIndex);
                RoomPlayRule? rule = definitions?.Rooms.FirstOrDefault(item => item.RoomIndex == roomIndex);
                if (room == null || rule == null) return new CardTargets(Array.Empty<int>(), "Spawn-or-status requires the selected room rule.");
                if (rule.IsPyre || !rule.Enabled || rule.SummonBlocked) return new CardTargets(Array.Empty<int>());
                if (effect.Filters == null) return new CardTargets(Array.Empty<int>(), "Spawn-or-status requires its subtype filter metadata.");
                bool allSubtypes = OriginalAllSubtypesModel.Active(state.Context, room.Deployment);
                IEnumerable<CombatUnit> candidates = room.Units.Where(unit => unit.Team == CombatTeam.Player);
                if (positions != null)
                    candidates = candidates.OrderBy(unit => positions.TryGetValue(unit.Id, out int position) ? position : int.MaxValue);
                foreach (CombatUnit unit in candidates)
                {
                    if (unit.IsPyre || unit.Health <= 0 && (unit.Status("undying")?.Stacks ?? 0) <= 0 ||
                        unit.DeathState?.IsBeingRemoved == true || unit.DeathState?.IsDestroyed == true || unit.DeathState?.IsDespawned == true)
                        continue;
                    if (effect.Filters.Subtype.Length > 0 && !OriginalAllSubtypesModel.MatchesCharacter(unit, effect.Filters.Subtype, allSubtypes)) continue;
                    if (!unit.IsBoss.HasValue) return new CardTargets(Array.Empty<int>(), "Spawn-or-status requires captured boss classification.");
                    if (unit.IsBoss.Value) continue;
                    return new CardTargets(new[] { unit.Id });
                }
                if (state.Context?.SpawnPoints == null)
                    return new CardTargets(Array.Empty<int>(), "Spawn-or-status fallback requires captured spawn points.");
                return new CardTargets(Array.Empty<int>());
            }
            return effect.Type is "Mix" or "MixRandom" or "Unbox" or "CraftSpike" || effect.Type == "HandUpgrade" && effect.Target == "Hand" || CardOnlyPileTarget(effect)
                ? new CardTargets(Array.Empty<int>()) : CardTargetModel.Collect(state, roomIndex, effect, last, initial?.Team, dropPosition,
                    index == 0 && !hasPriorTargets, isTesting, definitions?.Rooms.FirstOrDefault(room => room.IsPyre)?.RoomIndex, pendingDeadRooms,
                    positions, selfUnitId, lastSacrificedUnitId: lastSacrificedUnitId, dropOverride: previewDropOverride ?? true);
        }

        private static void Remember(CardActionEffect effect, int index, CardTargets targets, ref IReadOnlyList<int> last,
            bool rememberFirst = true, bool dropOverride = true)
        {
            if (effect.Type == "SpawnOrStatus") return;
            if (index == 0 && rememberFirst || effect.Target == "DropTargetCharacter" && dropOverride) last = targets.UnitIds;
        }

        private static int DropPosition(RoomCombatState source, CombatUnit? initial) => initial == null ? -1 :
            source.Units.Where(unit => unit.Team == initial.Team).TakeWhile(unit => unit.Id != initial.Id).Count();

        private static bool PassesTest(CardActionEffect effect, int count, bool bossDead = false, CombatContext? context = null, bool preview = false,
            RoomCombatState? room = null, bool? pyreAlive = null, int sourceCardId = 0)
        {
            if (effect.Type == DiscardHandStatusModel.Effect)
                return PassesTest(DevotionStatusModel.AsStatus(effect), count, bossDead, context, preview, room, pyreAlive, sourceCardId);
            if (!DevotionModel.MeetsRequirements(context, effect.Tests)) return false;
            if (effect.Type == DevotionStatusModel.Effect)
                return DevotionStatusModel.Grants(context, effect) > 0 && PassesTest(DevotionStatusModel.AsStatus(effect),
                    count, bossDead, context, preview, room, pyreAlive, sourceCardId);
            if (effect.Type == "SummonChoice") return !bossDead;
            if (effect.Type == "CraftSpike") return true;
            if (effect.Type == "CopyLastTurn") return !preview && !bossDead && count > 0;
            if (effect.Type == "FeederRules") return room?.Deployment == false;
            if (effect.Type == "RewardGold")
            {
                if (context == null || (pyreAlive ?? context.EnergyState?.PyreAlive) != true) return false;
                CardInstanceState? card = context.FindCard(sourceCardId);
                var additions = CardPlayedGoldModel.Amount(context, card);
                if (!additions.Supported) return false;
                int total = unchecked(effect.Value + additions.Value);
                return total >= 0 || effect.GoldCostRequired == false || context.Gold >= unchecked(-total);
            }
            if (effect.Type == "AdjustDragonsHoard") return (pyreAlive ?? context?.EnergyState?.PyreAlive) == true;
            if (effect.Type == "RewardGoldPerDragonHoard") return effect.Value > 0;
            if (effect.Type == "AdjustCapacity") return !preview && !bossDead && RoomCapacityModel.Test(room, effect);
            if (effect.Type == "AdjustMaxCorruption") return !preview && !bossDead && RoomCorruptionModel.Test(room, effect);
            if (effect.Type == "AdjustCorruption" || effect.Type == "AddPermanentCorruption")
                return RoomCorruptionModel.Test(room, effect);
            if (effect.Type == "AttachRoomCapacity") return !preview && !bossDead && RoomCapacityModel.TestAttachment(room, effect);
            if (effect.Type == ForgePointsModel.Effect) return ForgePointsModel.Test(pyreAlive ?? context?.EnergyState?.PyreAlive);
            if (effect.Type == DevotionModel.Effect) return !preview && DevotionModel.Test(context, effect);
            if (EnergyModel.IsEffect(effect.Type)) return !preview && !bossDead && EnergyModel.Test(context!, effect.Type);
            if (effect.Type is "FreezeCard" or "FreezeAllCards") return !preview && !bossDead;
            if (effect.Type == "DuplicateCard") return !preview && !bossDead && count > 0;
            if (preview && (effect.Type == "Draw" || effect.Type == "DrawType" || effect.Type == "ScheduleNextDrawUpgrade" || effect.Type == "DrawNextTurn" || effect.Type == "DiscardHand" || effect.Type == "RandomDiscard" || effect.Type == "ChooseDiscard" || effect.Type == "Generate")) return false;
            if (bossDead && !(effect.Tests?.CanPlayAfterBossDead ?? (effect.Type != "HandUpgrade" && effect.Type != "Draw" && effect.Type != "DrawType" && effect.Type != "ScheduleNextDrawUpgrade" && effect.Type != "DrawNextTurn" && effect.Type != "DiscardHand" && effect.Type != "RandomDiscard" && effect.Type != "Generate"))) return false;
            if (effect.Type == "RandomDiscard") return context != null &&
                RandomDiscardModel.EligibleCount(context, sourceCardId, out _) is int eligible && eligible > 0;
            if (effect.Type == "ChooseDiscard") return effect.ChooseDiscard?.Condition == 5 || count > 0;
            if (effect.Type == "Generate" && effect.Generation?.RequireHandSpace == true && context != null && context.Cards.Hand.Count >= context.MaxHandSize) return false;
            switch (effect.Type)
            {
                case "StatusNull": return true;
                case "Null": return count > 0 || effect.NullTargetless;
                case "RemoveStatus": return string.IsNullOrEmpty(effect.Filters?.Subtype) || count > 0;
                case "Draw": return context != null && context.Cards.Hand.Count - 1 < context.MaxHandSize;
                case "ScheduleNextDrawUpgrade": return context != null && (Math.Abs(effect.RequiredGold) == 0 || context.Gold >= Math.Abs(effect.RequiredGold));
                case DragThemDownModel.Effect:
                case FloorDamageModel.Effect:
                case PyreAttackDamage:
                case "Damage": return effect.Value >= 0 && (effect.Range == null || effect.Range.Max > 0) &&
                    (effect.Target != "DropTargetCharacter" || count > 0);
                case "DamagePerSourceAttack": return count > 0;
                case "DamagePerHp":
                case "DamageCurrentHealthPercent": return count > 0;
                case "DamageByUnitsKilled": return count > 0;
                case "TransferAttackFromUnit": return count > 0;
                case "ReturnUnit": return count > 0;
                case "MergeEquipment": return context != null && effect.EquipmentMerge != null &&
                    EquipmentMergeModel.Eligible(context, effect.EquipmentMerge, out _).Count >= 2;
                case "TransferAllStatusesFromUnit": return count > 0;
                case "TransferAllStatuses": return count > 0;
                case "Heal": return effect.Target == "Room" || count > 0;
                case "HealOverheal": return count > 0;
                case ExaltationModel.Effect:
                case "HealRelative":
                case "SwapStats": return count > 0;
                case "HealTrain": case "HealTrainPerEmber": return count > 0;
                case "Sacrifice": return count > 0;
                case "SacrificeOrFeed": return count > 0;
                case "Kill": return effect.Tests?.MustHaveValidTargets != true || count > 0;
                case "Recursion":
                    if (effect.Recursion?.SelectionMode == "RandomToRoomUntilCapacityFull")
                        return room != null && !room.Units.Any(unit => unit.IsPyre);
                    if (count > 0)
                        return effect.Recursion?.SelectionMode is "ChooseToHand" or "ChooseToDeck" || effect.Value > 0;
                    // Rapid Raise can be cast without an eligible exhausted monster.
                    return context?.FindCard(sourceCardId)?.DataId == "5b88c130-70b3-42cc-9903-4d245b4f946f" &&
                        effect is { Target: "Exhaust", Value: 2,
                            Tests: { ShouldTest: true, FailToCast: false, StrictTargets: false, MustHaveValidTargets: false },
                            Recursion: { SelectionMode: "RandomToHand", CardType: "Monster", Subtype: "", RequiresRoomInHand: false,
                                DisallowOverflowToDrawPile: false, HasCardFilter: false, CardFilter: null, HasUpgrade: true },
                            Upgrade: { DataId: "8e99fcbd-5415-4bc9-9133-7131b0fb33a6", AssetKey: "Raise",
                                Stats: { Damage: 5, Health: 5, Cost: -99 } } };
                case "AddStatus":
                case "MultiplyStatus": return effect.Tests?.StrictTargets != true && effect.Target != "DropTargetCharacter" &&
                    (effect.Type != "AddStatus" || effect.Target != "RoomExceptDropTarget") || count > 0;
                case "MultiplyAllPositiveStatusEffects": return effect.Target != "DropTargetCharacter" || count > 0;
                case "AdjustAllStatusEffects": return effect.Tests?.StrictTargets != true || count > 0;
                case "AddStatusPerOtherEffect": return count > 0;
                case "AddStatusPerCasterStatus": return effect.Statuses.Count >= 2 && count > 0;
                case "AddStatusPerMissingHp":
                case MissingHealthStatusModel.FriendlyEffect:
                    return effect.Tests?.StrictTargets != true && effect.Target is not ("DropTargetCharacter" or "RoomExceptDropTarget") || count > 0;
                case MissingHealthStatusModel.CasterDamage: return count > 0;
                case "SpawnOrStatus": return count > 0 || CanSpawnFallback(context, room, effect);
                case "FloorRearrange":
                case "CopyUnits":
                case "BuffAttack":
                case "DebuffAttack":
                case "UnitUpgrade":
                case "UnitUpgradePerStatus":
                case "BuffEquipment":
                case "AttachEquipment":
                case "RemoveEquipment": return count > 0;
                default: return true;
            }
        }

        private static bool PassesTargetSubtype(TrainCombatState source, CardActionEffect effect, CardTargets targets)
        {
            if (effect.Type != "Kill" || effect.TargetSubtype.Length == 0) return true;
            bool allSubtypes = OriginalAllSubtypesModel.Active(source.Context, deployment: source.Rooms.Any(room => room.Deployment));
            CombatUnit[] units = source.Rooms.SelectMany(room => room.Units).ToArray();
            return targets.UnitIds.All(id => units.Any(unit => unit.Id == id &&
                OriginalAllSubtypesModel.MatchesCharacter(unit, effect.TargetSubtype, allSubtypes)));
        }

        private static bool? PyreAlive(TrainCombatState state, bool fullTrain)
        {
            CombatUnit? pyre = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.IsPyre);
            return pyre != null ? pyre.Health > 0 : fullTrain ? false : state.Context?.EnergyState?.PyreAlive;
        }

        private static bool CanSpawnFallback(CombatContext? context, RoomCombatState? room, CardActionEffect effect)
        {
            if (context?.SpawnPoints == null || room == null || effect.SpawnFallbackUnit == null ||
                room.Units.Any(unit => unit.IsPyre) || context.RoomCapacities?.FirstOrDefault(item => item.RoomIndex == room.RoomIndex)?.IsPyre == true)
                return false;
            return context.SpawnPoints.FirstEmpty(room.RoomIndex, CombatTeam.Player) >= 0;
        }

        private static string? BuffEquipmentCards(ref TrainCombatState state, int targetId, int sourceCardId,
            CardActionEffect effect, bool preview, List<RoomCombatModel.QueuedCharacterTrigger> callbacks,
            List<CombatEvent> events, ref RoomOutcome outcome,
            Func<CombatContext, bool, RelicPyreAttackRefreshResult> refreshPyre)
        {
            RoomCombatState? initialRoom = state.Rooms.FirstOrDefault(room => room.Units.Any(unit => unit.Id == targetId));
            CombatUnit? target = initialRoom?.Units.FirstOrDefault(unit => unit.Id == targetId);
            if (target?.EquipmentCards == null || state.Context?.CardInstances == null)
                return "Equipment buffs require captured equipped-card ownership state.";
            if (effect.Upgrade == null) return "Equipment buff is missing its upgrade definition.";
            if (effect.Upgrade.ExternalInteractions.Count > 0)
                return string.Join("; ", effect.Upgrade.ExternalInteractions);
            bool persistent = !preview && state.Context.IsolatedBattlePreview != true;
            foreach (int equipmentId in target.EquipmentCards.ToArray())
            {
                if (equipmentId == sourceCardId) continue;
                CardInstanceState? card = state.Context!.CardInstances?.FirstOrDefault(item => item.InstanceId == equipmentId);
                if (card == null) return "Equipment buff could not resolve an attached card instance.";
                CardUpgradeModifier unitUpgrade = effect.Upgrade.WithSharedReference(null);
                if (persistent)
                {
                    CardUpgradeModifier? existingEquipmentUpgrade = effect.ScaleUpgrade
                        ? card.Permanent.Upgrades.FirstOrDefault(item => item.DataId == effect.Upgrade.DataId) : null;
                    CardUpgradeModifier cardUpgrade = existingEquipmentUpgrade == null
                        ? CardMagicPowerModel.Scale(unitUpgrade, CardMagicPowerModel.Multiplier(card))
                        : unitUpgrade;
                    CardInstanceState upgraded = card.WithPermanentUpgrade(cardUpgrade, effect.ScaleUpgrade);
                    if (effect.ScaleUpgrade)
                        unitUpgrade = upgraded.Permanent.Upgrades.First(item => item.DataId == effect.Upgrade.DataId);
                    else unitUpgrade = cardUpgrade;
                    state = WithContext(state, state.Context!.WithCard(upgraded));
                }

                RoomCombatState? room = state.Rooms.FirstOrDefault(item => item.Units.Any(unit => unit.Id == targetId));
                CombatUnit? liveTarget = room?.Units.FirstOrDefault(unit => unit.Id == targetId);
                if (room == null || liveTarget?.Modifiers == null)
                    return "Equipment buff host left the modeled room before all attached equipment resolved.";
                bool hasUpgrade = liveTarget.Modifiers.Upgrades.Any(item => item.DataId == effect.Upgrade.DataId);
                bool scaleUnit = persistent && effect.ScaleUpgrade;
                if (scaleUnit && hasUpgrade)
                    unitUpgrade = effect.Upgrade.WithSharedReference(null);
                RoomCombatResult applied = UnitModifierModel.Apply(room, targetId, unitUpgrade,
                    "TemporaryUntilUnitDeath", sourceCardId: 0, scaleUpgrade: scaleUnit, refreshPyre: refreshPyre,
                    accumulateScaledUpgradeRecord: false);
                if (!applied.Supported) return applied.UnsupportedReason;
                state = ReplaceRoom(state, applied.State!);
                callbacks.AddRange(applied.PendingCallbacks);
                events.AddRange(applied.Events);
                if (applied.Outcome == RoomOutcome.BattleWon || applied.Outcome == RoomOutcome.PlayerDefeated)
                    outcome = applied.Outcome;
            }
            return null;
        }

        private static bool AttackChange(CardActionEffect effect) => effect.Type == "BuffAttack" || effect.Type == "DebuffAttack";
        private static bool CardOnlyPileTarget(CardActionEffect effect) =>
            effect.Type == "RandomDiscard" && effect.Target == "Hand" || effect.Type == "Recursion" ||
            effect.Type == "Generate" && effect.Target == "Hand" ||
            effect.Type is "ChooseDiscard" or "FreezeCard" or "FreezeAllCards" or "DuplicateCard" || CardOnlyDrawTarget(effect);
        private static bool CardOnlyDrawTarget(CardActionEffect effect) =>
            effect.Type == "Draw" && effect.Target == "DrawPile" ||
            (effect.Type == "DrawType" || effect.Type == "ScheduleNextDrawUpgrade") &&
            (effect.Target == "DrawPile" || effect.Target == "Hand" || effect.Target == "LastDrawnCard");
        private static bool IsDamage(CardActionEffect effect) => effect.Type is "Damage" or "DamageCurrentHealthPercent" or PyreAttackDamage || effect.Type == MissingHealthStatusModel.CasterDamage || effect.Type == DragThemDownModel.Effect || effect.Type == FloorDamageModel.Effect || effect.Type == "DamagePerSourceAttack";
        private static bool QuantityTest(CardActionEffect effect) => IsDamage(effect) && effect.Type is not (MissingHealthStatusModel.CasterDamage or "DamageCurrentHealthPercent") || effect.Type == "Draw";
        // RandomManager converts Battle to BattleTest while a native card hover
        // owns temporary copies. Tests and applications share that persistent stream.
        private static UnityRng RuntimeRng(TrainCombatState state) =>
            state.Context!.Enchantments is { Preview: true, TemporaryPreviewUnitIds: not null } world
                ? world.TestRng : state.Context.BattleRng;
        private static TrainCombatState WithRuntimeRng(TrainCombatState state, UnityRng rng) =>
            WithContext(state, state.Context!.Enchantments is { Preview: true, TemporaryPreviewUnitIds: not null } world
                ? state.Context.WithEnchantments(world.WithTestRng(rng)) : state.Context.WithBattleRng(rng));
        private static CardActionEffect Sample(CardActionEffect effect, ref UnityRng rng)
        {
            if (effect.Range == null) return effect;
            RngDraw draw = effect.Range.Sample(rng); rng = draw.State;
            return new CardActionEffect(effect.Type, effect.Target, draw.Value, effect.AllowEnemy, effect.AllowPlayer,
                effect.Statuses, effect.Upgrade, effect.Lifetime, effect.Tests, effect.Range, effect.Filters, effect.Generation,
                effect.OnlyIfNoEnemies, effect.CooldownParameter, effect.AbilityChange, effect.CopyHeroStats, effect.ScaleUpgrade,
                effect.DoNotFullyRemove, effect.TargetSubtype, effect.TypedDraw, effect.NextDrawUpgrade, effect.RequiredGold, effect.GoldCostRequired,
                effect.UseCardTraits, effect.RequireEquipment, effect.UseSelectedRoom, effect.CountStatusOnlyOnTargets,
                effect.SpawnFallbackUnit, effect.DisallowStatusStackModifiers, effect.StatusAdjustmentFilter,
                effect.DamagePerHpLastAttacker, effect.DamagePerHpIncludeArmor, effect.RoomAttachment, effect.Recursion,
                effect.CardFilter, effect.UpgradeFilters, effect.RemoveHalfStatusEffects, effect.Overheal, effect.CorruptionAdd,
                chooseDiscard: effect.ChooseDiscard, transferAttackMultiplier: effect.TransferAttackMultiplier,
                statusTransfer: effect.StatusTransfer, unitTriggerKind: effect.UnitTriggerKind,
                healDamageMultiplier: effect.HealDamageMultiplier, unitReturn: effect.UnitReturn, equipmentMerge: effect.EquipmentMerge,
                sourceStatusMultiplier: effect.SourceStatusMultiplier, suppressPyreRoomFocus: effect.SuppressPyreRoomFocus, spikeRecipe: effect.SpikeRecipe,
                ignoreDualism: effect.IgnoreDualism, devotionPerLevel: effect.DevotionPerLevel, devotionLevelsPerGrant: effect.DevotionLevelsPerGrant, exaltationHeal: effect.ExaltationHeal, friendlyMissingHealthAllFloors: effect.FriendlyMissingHealthAllFloors, summonChoice: effect.SummonChoice);
        }
        internal static int TestCount(TrainCombatState state, CardActionEffect effect, CardTargets targets)
        {
            if ((effect.Type == "AddStatus" || effect.Type == DevotionStatusModel.Effect) && effect.Statuses.Count == 1 && effect.Statuses[0].Stackable == false &&
                (effect.Tests?.StrictTargets == true || effect.Target is "DropTargetCharacter" or "RoomExceptDropTarget"))
                return state.Rooms.SelectMany(room => room.Units).Count(unit => targets.UnitIds.Contains(unit.Id) &&
                    !unit.IsPyre && unit.Status(effect.Statuses[0].Id)?.Stacks is not > 0);
            if (effect.Type == "AttachEquipment" && effect.UpgradeFilters.Count > 0)
            {
                CombatUnit? target = state.Rooms.SelectMany(room => room.Units).FirstOrDefault(unit => unit.Id == targets.UnitIds.FirstOrDefault());
                if (target == null) return 0;
                var mask = new CardUpgradeMaskCharacter(target.Subtypes, (target.StatusRegistry ?? target.Statuses).Select(status => status.Id).ToArray(), target.Size);
                bool allSubtypes = OriginalAllSubtypesModel.Active(state.Context, state.Rooms.Any(room => room.Deployment));
                return effect.UpgradeFilters.All(filter => CardUpgradeMaskModel.FilterCharacter(filter, mask, allSubtypes)) ? 1 : 0;
            }
            if (effect.Type == "ReturnUnit")
                return state.Rooms.SelectMany(room => room.Units).Count(unit => targets.UnitIds.Contains(unit.Id) &&
                    unit.Status("cardless")?.Stacks is not > 0);
            if (effect.Type is "Recursion" or "ChooseDiscard" or "FreezeCard" or "DuplicateCard" or "CopyLastTurn") return targets.CardIds.Count;
            if (effect.Type == "AdjustAllStatusEffects")
            {
                if (effect.StatusAdjustmentFilter == 0 && effect.Statuses.Count == 0) return 0;
                CombatUnit[] targetUnits = state.Rooms.SelectMany(room => room.Units).Where(unit => targets.UnitIds.Contains(unit.Id)).ToArray();
                if (effect.StatusAdjustmentFilter == 1)
                foreach (CombatUnit unit in targetUnits)
                foreach (CombatStatus status in unit.Statuses.Where(status => status.Stacks > 0))
                {
                    if (!status.Propagatable.HasValue || status.Propagatable.Value &&
                        !(unit.Team == CombatTeam.Enemy ? status.ExcludeHeroPropagation.HasValue : status.ExcludeMonsterPropagation.HasValue))
                        return -1;
                }
                return targetUnits.Count(unit => unit.Statuses.Any(status =>
                    status.Stacks > 0 && StatusAdjustmentMatches(unit, status, effect, allowEmptyList: false)));
            }
            if (effect.Type == "RemoveStatus" && !string.IsNullOrEmpty(effect.Filters?.Subtype))
                return state.Rooms.SelectMany(room => room.Units).Count(unit =>
                    targets.UnitIds.Contains(unit.Id) && unit.Subtypes.Contains(effect.Filters!.Subtype));
            if (effect.Type == "RemoveEquipment")
                return state.Rooms.SelectMany(room => room.Units).Count(unit => targets.UnitIds.Contains(unit.Id) && unit.EquipmentCards?.Count > 0);
            if (effect.Type == "DamageByUnitsKilled")
            {
                bool allSubtypes = OriginalAllSubtypesModel.Active(state.Context, deployment: state.Rooms.Any(room => room.Deployment));
                return state.Rooms.SelectMany(room => room.Units).Count(unit => targets.UnitIds.Contains(unit.Id) &&
                    IsDamageByUnitsKilledSource(unit, effect.TargetSubtype, allSubtypes));
            }
            return !AttackChange(effect) ? targets.UnitIds.Count : state.Rooms.SelectMany(room => room.Units)
                .Count(unit => targets.UnitIds.Contains(unit.Id) && (unit.IsPyre || unit.CanAttack));
        }
        private static bool IsDamageByUnitsKilledSource(CombatUnit unit, string subtype, bool allSubtypes) =>
            unit.Team == CombatTeam.Player && unit.IsBoss != true && !unit.IsPyre && unit.BumpRules?.OuterBoss != true &&
            !(unit.Modifiers?.IsChampion ?? unit.Subtypes.Contains(RelicStartTurnHealModel.ChampionSubtype)) &&
            OriginalAllSubtypesModel.MatchesCharacter(unit, subtype, allSubtypes);

        private static bool StatusAdjustmentMatches(CombatUnit unit, CombatStatus status, CardActionEffect effect, bool allowEmptyList)
        {
            if (effect.StatusAdjustmentFilter == 0)
                return effect.Statuses.Count == 0 ? allowEmptyList : effect.Statuses.Any(item => item.Id == status.Id);
            if (effect.StatusAdjustmentFilter != 1 || status.Propagatable != true) return false;
            return unit.Team == CombatTeam.Enemy ? status.ExcludeHeroPropagation == false : status.ExcludeMonsterPropagation == false;
        }
        private static string? DamagePerHpTargetError(TrainCombatState state, CardActionEffect effect, CardTargets targets, int selfUnitId)
        {
            if (effect.Type != "DamagePerHp" || !effect.DamagePerHpLastAttacker || targets.UnitIds.Count == 0) return null;
            int targetId = targets.UnitIds[0];
            RoomCombatState? room = state.Rooms.FirstOrDefault(item => item.Units.Any(unit => unit.Id == targetId));
            CombatUnit? target = room?.Units.FirstOrDefault(unit => unit.Id == targetId);
            if (room == null || target == null) return "Damage-per-HP target left the captured train before target validation.";
            if (selfUnitId <= 0) return null;
            CombatUnit? source = state.Rooms.SelectMany(item => item.Units).FirstOrDefault(unit => unit.Id == selfUnitId);
            if (source == null) return "Damage-per-HP last-attacker source left the captured train before target validation.";
            if (!source.LastAttackerId.HasValue)
                return "Damage-per-HP last-attacker targeting requires a captured source attacker reference.";
            int attackerId = source.LastAttackerId.Value;
            if (attackerId == 0) return null;
            CombatUnit? attacker = state.Rooms.SelectMany(item => item.Units)
                .FirstOrDefault(unit => unit.Id == attackerId);
            return attacker == null ? "Damage-per-HP last attacker is missing from the captured train." : null;
        }
        private static string? AttackTestError(TrainCombatState state, int roomIndex, CardActionEffect effect)
        {
            if (!AttackChange(effect) || !CardTargetModel.IsRandom(effect.Target)) return null;
            CardTargets candidates = CardTargetModel.RandomCandidates(state, roomIndex, effect);
            if (!candidates.Supported) return candidates.UnsupportedReason;
            bool[] outcomes = state.Rooms.SelectMany(room => room.Units).Where(unit => candidates.UnitIds.Contains(unit.Id))
                .Select(unit => unit.IsPyre || unit.CanAttack).Distinct().ToArray();
            return outcomes.Length > 1 ? "Random attack-change tests depend on the auxiliary test stream." : null;
        }

        internal static RoomCombatResult ApplyStatusAdjustment(RoomCombatState state, CardActionEffect effect, int targetId,
            int sourceCardId, bool sourceHasDuality) => ApplyOne(state, effect, state.Units.Single(unit => unit.Id == targetId),
                sourceCardId, null, null, sourceHasDuality: sourceHasDuality);

        internal static RoomCombatResult ApplyRearrangement(RoomCombatState state, CardActionEffect effect, int targetId) =>
            ApplyOne(state, effect, state.Units.Single(unit => unit.Id == targetId), 0, null, null);

        private static RoomCombatResult ApplyOne(RoomCombatState state, CardActionEffect effect, CombatUnit target,
            int sourceCardId, int? playerCapacity, int? enemyCapacity, bool deferSpawnerExhaustion = false, int? scaledDamage = null, int selfUnitId = 0,
            bool sourceHasDuality = false, Func<CombatContext, bool, RelicPyreAttackRefreshResult>? refreshPyre = null,
            CombatUnit? externalActor = null, int externalActorRoomIndex = -1,
            Action<RoomCombatModel.QueuedCharacterTrigger>? enqueueCharacterTrigger = null,
            IReadOnlyList<(int RoomIndex, CombatUnit Unit)>? healTargets = null)
        {
            if (effect.Type == "AddStatusPerMissingHp")
            {
                // This native iterator uses the plain CharacterState overload: it
                // supplies an actor, but no played-card parameters or attribution.
                sourceCardId = 0;
                effect = MissingHealthStatusModel.AsStatus(effect, unchecked(target.MaxHealth - target.Health));
            }
            else if (effect.Type == MissingHealthStatusModel.FriendlyEffect)
                effect = MissingHealthStatusModel.AsStatus(effect, effect.Statuses[0].Stacks);
            if (effect.Type == "DamageCurrentHealthPercent" && !scaledDamage.HasValue)
            {
                if (!target.IsPyre || selfUnitId != 0 || effect.Value < 0 || effect.Value > 100 || effect.Range != null)
                    return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(),
                        "Unsupported remaining-health Pyre damage inputs.");
                scaledDamage = (int)Math.Floor((float)effect.Value / 100f * (float)target.Health);
                sourceCardId = 0;
            }
            if (IsDamage(effect)) return scaledDamage.HasValue
                ? RoomCombatModel.ApplyCardDamageAfterTraits(state, target.Id, scaledDamage.Value, sourceCardId,
                    deferSpawnerExhaustion, selfUnitId, refreshPyre: refreshPyre, externalActor: externalActor,
                    externalActorRoomIndex: externalActorRoomIndex, enqueueCharacterTrigger: enqueueCharacterTrigger)
                : RoomCombatModel.ApplyCardDamage(state, target.Id, Math.Max(0, effect.Value), sourceCardId, deferSpawnerExhaustion, selfUnitId, refreshPyre: refreshPyre);
            if (effect.Type == "Heal" || effect.Type == "HealOverheal") return effect.Value < 0 ? Unchanged(state) : RoomCombatModel.ApplyCardHeal(state, target.Id, effect.Value, refreshPyre: refreshPyre, externalTargets: healTargets);
            if (AttackChange(effect))
            {
                DamageScalingResult buff = effect.Type == "BuffAttack"
                    ? CardBuffDamageModel.Apply(state.Context, sourceCardId, effect.Value, target.IsPyre)
                    : new DamageScalingResult(state.Context, effect.Value);
                if (!buff.Supported) return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(), buff.UnsupportedReason);
                var frame = new RoomCombatState(state.RoomIndex, state.Deployment, state.Units, state.ExternalInteractions, buff.Context,
                    state.Preview, state.ActiveCompanionBossIds);
                return UnitAttackModel.Apply(frame, target.Id, buff.Damage, effect.Type == "DebuffAttack");
            }
            if (effect.Type == "BuffHealth" || effect.Type == "DebuffHealth")
                return UnitHealthModel.Apply(state, target.Id, effect.Value, effect.Type == "DebuffHealth", effect.Lifetime, refreshPyre: refreshPyre);
            if (effect.Type == "UnitUpgrade" || effect.Type == "BuffEquipment" || effect.Type == "RemoveUnitUpgrade")
                return UnitModifierModel.Apply(state, target.Id, effect.Upgrade!, effect.Lifetime,
                    effect.Type == "RemoveUnitUpgrade", target.Team == CombatTeam.Player ? playerCapacity : enemyCapacity,
                    sourceCardId, scaleUpgrade: effect.ScaleUpgrade, refreshPyre: refreshPyre);
            if (effect.Type == "AdjustAllStatusEffects")
            {
                int filter = effect.StatusAdjustmentFilter!.Value;
                var adjusted = new List<CombatStatus>();
                foreach (CombatStatus status in target.Statuses)
                {
                    if (status.Stacks <= 0) continue;
                    if (filter == 0)
                    {
                        if (effect.Statuses.Count > 0 && !effect.Statuses.Any(item => item.Id == status.Id)) continue;
                    }
                    else
                    {
                        if (!status.Propagatable.HasValue)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(),
                                "All-status adjustment requires captured propagatable-status metadata.");
                        if (!status.Propagatable.Value) continue;
                        bool? excluded = target.Team == CombatTeam.Enemy ? status.ExcludeHeroPropagation : status.ExcludeMonsterPropagation;
                        if (!excluded.HasValue)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(),
                                "All-status adjustment requires captured team-propagation metadata.");
                        if (excluded.Value) continue;
                    }
                    adjusted.Add(status);
                }
                var events = new List<CombatEvent>();
                var callbacks = new List<RoomCombatModel.QueuedCharacterTrigger>();
                var retained = new List<CombatUnit>();
                var dispatches = new List<CharacterTriggerDispatch>();
                RoomOutcome outcome = RoomOutcome.Exchanged;
                foreach (CombatStatus status in adjusted)
                {
                    RoomCombatResult applied;
                    if (effect.Value >= 0)
                    {
                        if (filter == 0 && sourceHasDuality && status.Id != "armor" && status.DisplayCategory == null)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, events,
                                "Duality status adjustment requires a captured display category.");
                        bool doubleForDuality = filter == 0 && sourceHasDuality && (status.Id == "armor" ||
                            status.DisplayCategory == "Positive" || status.DisplayCategory == "Negative");
                        applied = StatusApplicationModel.Apply(state, target.Id, status.WithStacks(effect.Value), sourceCardId,
                            overrideImmunity: effect.Target == "Pyre", fromEffectType: "CardEffectAdjustAllStatusEffects",
                            doubleForDuality: doubleForDuality);
                    }
                    else
                    {
                        if (effect.Value == int.MinValue)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, events,
                                "The all-status removal amount exceeds the modeled signed range.");
                        applied = StatusRemovalModel.Remove(state, target.Id, status.Id, -effect.Value, sourceCardId);
                    }
                    if (!applied.Supported) return applied;
                    state = applied.State!;
                    events.AddRange(applied.Events);
                    callbacks.AddRange(applied.PendingCallbacks);
                    retained.AddRange(applied.RetainedUnits);
                    dispatches.AddRange(applied.Dispatches);
                    if (applied.Outcome != RoomOutcome.Exchanged)
                    {
                        if (outcome != RoomOutcome.Exchanged && outcome != applied.Outcome)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, events,
                                "Conflicting terminal results in one status adjustment effect are not modeled.");
                        outcome = applied.Outcome;
                    }
                }
                return new RoomCombatResult(state, outcome, 0, events, pendingCallbacks: callbacks,
                    retainedUnits: retained, dispatches: dispatches);
            }
            if (effect.Type == "MultiplyAllPositiveStatusEffects")
            {
                var events = new List<CombatEvent>();
                var callbacks = new List<RoomCombatModel.QueuedCharacterTrigger>();
                var retained = new List<CombatUnit>();
                var dispatches = new List<CharacterTriggerDispatch>();
                RoomOutcome outcome = RoomOutcome.Exchanged;
                foreach (CombatStatus status in target.Statuses)
                {
                    if (status.Id == "horde") continue;
                    if (status.DisplayCategory == null)
                        return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, events,
                            "Positive-status multiplication requires captured status display categories.");
                    if (status.DisplayCategory != "Positive") continue;
                    int multiplied;
                    int added;
                    unchecked
                    {
                        multiplied = status.Stacks * effect.Value;
                        added = multiplied - status.Stacks;
                    }
                    if (multiplied <= 0 || added <= 0) continue;
                    RoomCombatResult applied = StatusApplicationModel.Apply(state, target.Id, status.WithStacks(added), sourceCardId,
                        overrideImmunity: effect.Target == "Pyre", fromEffectType: "CardEffectMultiplyAllStatusEffects");
                    if (!applied.Supported) return applied;
                    state = applied.State!;
                    events.AddRange(applied.Events);
                    callbacks.AddRange(applied.PendingCallbacks);
                    retained.AddRange(applied.RetainedUnits);
                    dispatches.AddRange(applied.Dispatches);
                    if (applied.Outcome != RoomOutcome.Exchanged)
                    {
                        if (outcome != RoomOutcome.Exchanged && outcome != applied.Outcome)
                            return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, events,
                                "Conflicting terminal results in one status multiplication effect are not modeled.");
                        outcome = applied.Outcome;
                    }
                }
                return new RoomCombatResult(state, outcome, 0, events, pendingCallbacks: callbacks,
                    retainedUnits: retained, dispatches: dispatches);
            }
            if (effect.Type == "AddStatus" || effect.Type == "MultiplyStatus" || effect.Type == "SpawnOrStatus")
            {
                if (effect.Type != "SpawnOrStatus" && effect.Value != 0)
                {
                    // Chance is evaluated for every collected target before status immunity is checked.
                    RngDraw chance = state.Context!.BattleRng.Range(0, 100);
                    state = new RoomCombatState(state.RoomIndex, state.Deployment, state.Units, state.ExternalInteractions,
                        state.Context.WithBattleRng(chance.State), state.Preview, state.ActiveCompanionBossIds);
                    if (chance.Value >= effect.Value) return Unchanged(state);
                }
                if (effect.Type == "MultiplyStatus")
                {
                    CombatStatus status = effect.Statuses[0];
                    int current = target.Status(status.Id)?.Stacks ?? 0;
                    int multiplied;
                    int added;
                    unchecked
                    {
                        multiplied = current * status.Stacks;
                        added = multiplied - current;
                    }
                    if (multiplied <= 0) return Unchanged(state);
                    return StatusApplicationModel.Apply(state, target.Id, status.WithStacks(added), sourceCardId,
                        overrideImmunity: effect.Target == "Pyre", fromEffectType: "CardEffectMultiplyStatusEffect");
                }
                CombatStatus incoming = effect.Statuses[0];
                bool duality = effect.Type == "AddStatus" && sourceHasDuality && !effect.IgnoreDualism;
                if (duality && incoming.Id != "armor" && incoming.DisplayCategory == null)
                    return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(),
                        "Unit ability Duality requires captured status display-category metadata.");
                return StatusApplicationModel.Apply(state, target.Id, incoming, sourceCardId,
                    overrideImmunity: effect.Target == "Pyre", fromEffectType: effect.Type == "SpawnOrStatus"
                        ? "CardEffectSpawnMonsterOrAddStatusEffect" : null,
                    allowStackModifiers: effect.Type != "SpawnOrStatus" || !effect.DisallowStatusStackModifiers,
                    doubleForDuality: duality && (incoming.Id == "armor" || incoming.DisplayCategory is "Positive" or "Negative"));
            }
            if (effect.Type == "AbilityTeleport") return Unchanged(state);
            if (target.Statuses.Any(status => status.Id == "immobile")) return Unchanged(state);
            var team = state.Units.Where(unit => unit.Team == target.Team).ToList();
            if (state.Context?.SpawnPoints is BattleSpawnPoints points)
            {
                UnitSpawnPointState reference = points.Units.Single(unit => unit.UnitId == target.Id);
                if (reference.OuterBoss) return Unchanged(state);
                if (reference.Current == null) return new RoomCombatResult(null, RoomOutcome.Unsupported, 0,
                    new List<CombatEvent>(), "Floor rearrangement requires the target's physical point.");
                // Outer boss anchors are visible in the room but occupy no slot in the rearrangement order.
                int destination = effect.Value == 0 ? 0 :
                    team.Count(unit => !points.Units.Any(point => point.UnitId == unit.Id && point.OuterBoss)) - 1;
                var moved = BattleSpawnPointModel.Apply(points, state, "Rearrange", target.Team,
                    index: reference.Current.Index, targetIndex: destination);
                if (!moved.Supported) return new RoomCombatResult(null, RoomOutcome.Unsupported, 0, new List<CombatEvent>(), moved.Error!);
                var context = state.Context.WithSpawnPoints(moved.State!);
                var ordered = BattleSpawnPointModel.Order(context.SpawnPoints, state.RoomIndex, state.Units);
                context = ConduitModel.Order(context, state.RoomIndex, ordered)!;
                return Unchanged(EnchantmentWorldModel.Sync(new RoomCombatState(state.RoomIndex, state.Deployment,
                    ordered, state.ExternalInteractions, context,
                    state.Preview, state.ActiveCompanionBossIds)));
            }
            team.Remove(target); team.Insert(effect.Value == 0 ? 0 : team.Count, target);
            CombatUnit[] enemies = target.Team == CombatTeam.Enemy ? team.ToArray() : state.Units.Where(unit => unit.Team == CombatTeam.Enemy).ToArray();
            CombatUnit[] players = target.Team == CombatTeam.Player ? team.ToArray() : state.Units.Where(unit => unit.Team == CombatTeam.Player).ToArray();
            var reordered = enemies.Concat(players).ToArray();
            return Unchanged(EnchantmentWorldModel.Sync(new RoomCombatState(state.RoomIndex, state.Deployment, reordered,
                state.ExternalInteractions, ConduitModel.Order(state.Context, state.RoomIndex, reordered), state.Preview, state.ActiveCompanionBossIds)));
        }

        internal static CombatUnit Copy(CombatUnit unit, int health, IReadOnlyList<CombatStatus> statuses) =>
            new CombatUnit(unit.Id, unit.AssetKey, unit.Team, unit.BaseAttack, health, unit.MaxHealth, unit.CanAttack,
                unit.IsPyre, unit.EndsBattleOnDeath, statuses, unit.Triggers, unit.SpawnerCardId, unit.Size, unit.StatusImmunities, unit.Subtypes, unit.Modifiers, unit.IsBoss, unit.LastAttackerId, unit.StatusRegistry, unit.EquipmentCards, unit.NextTriggerId, unit.Ability, unit.StatusDictionary, unit.AbilityRules, unit.HordeDefinition, unit.IsSpawning, unit.SacrificeCardId, unit.DeathState, bumpRules: unit.BumpRules, lastFeederId: unit.LastFeederId, moonPhaseMask: unit.MoonPhaseMask, damageHistory: unit.DamageHistory);
        private static RoomCombatResult Unchanged(RoomCombatState state) => new RoomCombatResult(state, RoomOutcome.Exchanged, 0, new List<CombatEvent>());
        private static TrainSpellResult IllegalSummon(string reason) => new TrainSpellResult(null, RoomOutcome.Unsupported,
            Array.Empty<CombatEvent>(), reason, illegalChoice: true);
        private static TrainSpellResult UnsupportedTrain(string reason) => new TrainSpellResult(null, RoomOutcome.Unsupported,
            Array.Empty<CombatEvent>(), reason);
    }
}
