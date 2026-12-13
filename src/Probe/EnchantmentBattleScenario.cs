using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using HarmonyLib;
using MonsterTrain2Poju.Model;

namespace MonsterTrain2Poju.Probe
{
    internal static class EnchantmentBattleScenario
    {
        internal static bool Prepared;
        internal static bool ChildSummons => (Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "").StartsWith("persistent-enchantment", StringComparison.Ordinal) &&
            (Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "").Contains("-summons");
        internal static bool FreshSummons => ChildSummons && (Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "").EndsWith("-fresh", StringComparison.Ordinal);
        internal static bool ChildUpgrades => (Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "").EndsWith("-upgrades", StringComparison.Ordinal);
        internal static bool RandomPools => (Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") ?? "").StartsWith("persistent-enchantment-random", StringComparison.Ordinal);
        internal static bool SourceRevivals => Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") == "persistent-enchantment-revivals" || Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") == "persistent-enchantment-random-revivals";
        internal static bool SourceDeaths => SourceRevivals || Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") == "persistent-enchantment-deaths" || Environment.GetEnvironmentVariable("MT2_PROBE_MODIFIERS") == "persistent-enchantment-random-deaths";
        internal static bool IsScenario(string scenario) => scenario == "persistent-enchantment" || scenario == "persistent-enchantment-deaths" || scenario == "persistent-enchantment-revivals" ||
            scenario == "persistent-enchantment-random" || scenario == "persistent-enchantment-random-deaths" || scenario == "persistent-enchantment-random-revivals" ||
            scenario == "persistent-enchantment-upgrades" || scenario == "persistent-enchantment-random-upgrades" ||
            scenario == "persistent-enchantment-summons" || scenario == "persistent-enchantment-summons-fresh" ||
            scenario == "persistent-enchantment-random-summons" || scenario == "persistent-enchantment-random-summons-fresh";
        private static readonly Dictionary<int, (CharacterState Native, int Room)> observed = new Dictionary<int, (CharacterState, int)>();
        private static FullBattleTrace? observedTrace;
        internal static void ResetAdvisorSession()
        {
            observed.Clear();
            observedTrace = null;
        }
        internal static void Prepare(AllGameManagers managers, ManualLogSource log)
        {
            SaveManager save = managers.GetSaveManager();
            CardState[] owned = managers.GetCardManager()!.GetAllCards(new List<CardState>()).ToArray();
            string sourceCard = "d14a50f3-728d-43e1-87f0-ef1b013f6678";
            CardData[] stewards = owned.Where(card => card.GetSpawnCharacterData() != null &&
                card.GetSpawnCharacterData()!.name.StartsWith("TrainSteward", StringComparison.Ordinal))
                .Select(card => save.GetAllGameData().FindCardData(card.GetCardDataID())!).Distinct().ToArray();
            CardData? childCard = ChildSummons ? stewards.First(data => data.GetID() != sourceCard) : null;
            var summons = new List<CardEffectData>();
            foreach (CardData data in stewards)
            {
                CharacterData unit = data.GetSpawnCharacterData()!;
                Set(unit, "size", 1); Set(unit, "health", 30); Set(unit, "attackDamage", 8);
                var triggers = new List<CharacterTriggerData>();
                CharacterTriggerData changed = HealingScenario.HealGold(1, false, true);
                Set(changed, "trigger", CharacterTriggerData.Trigger.OnStatusEffectChanged); triggers.Add(changed);
                if (ChildUpgrades) triggers.Add(UpgradeChild());
                if (ChildSummons && data.GetID() == sourceCard)
                {
                    var summon = new CardEffectData("CardEffectSpawnMonster", null!, Team.Type.Monsters);
                    summon.Cheat_SetTargetMode(TargetMode.Room);
                    Set(summon, "paramCharacterData", childCard!.GetSpawnCharacterData()!);
                    Set(summon, "paramInt", 2); Set(summon, "paramBool", FreshSummons);
                    Set(summon, "paramCardUpgradeData", DynamicUpgradeScenario.Upgrade("PojuAuraSummonChild",
                        "ed1091ee-b111-4db1-b5e1-b69f15a50703", 1, 2, 0, 0, "armor", 1));
                    CharacterTriggerData child = HealingScenario.HealGold(0, true, true);
                    Set(child, "trigger", CharacterTriggerData.Trigger.OnStatusEffectChanged);
                    Set(child, "effects", new List<CardEffectData> { summon }); triggers.Add(child);
                    summons.Add(summon);
                }
                if (ChildSummons && data == childCard)
                    foreach (var pair in new[] { (CharacterTriggerData.Trigger.OnUnscaledSpawn, 4),
                        (CharacterTriggerData.Trigger.OnSpawnNotFromCard, 5), (CharacterTriggerData.Trigger.CardMonsterPlayed, 3) })
                    {
                        CharacterTriggerData child = HealingScenario.HealGold(pair.Item2, false, true);
                        Set(child, "trigger", pair.Item1); triggers.Add(child);
                    }
                if (data.GetID() == sourceCard || ChildSummons && data == childCard)
                {
                    if (SourceRevivals) Set(unit, "startingStatusEffects", new[] { new StatusEffectStackData { statusId = "undying", count = 2 } });
                    var aura = new CardEffectData("CardEffectEnchant", null!, Team.Type.Heroes | Team.Type.Monsters);
                    aura.Cheat_SetTargetMode(TargetMode.Room);
                    Set(aura, "paramStatusEffects", RandomPools ? new[] { new StatusEffectStackData { statusId = "armor", count = 2 },
                        new StatusEffectStackData { statusId = "regen", count = 1 }, new StatusEffectStackData { statusId = "buff", count = 1 } } :
                        new[] { new StatusEffectStackData { statusId = "armor", count = 2 } });
                    CharacterTriggerData spawn = HealingScenario.HealGold(0, false, true);
                    Set(spawn, "trigger", CharacterTriggerData.Trigger.OnSpawn);
                    Set(spawn, "effects", new List<CardEffectData> { aura }); triggers.Add(spawn);
                    if (SourceDeaths)
                    {
                        var damage = new CardEffectData("CardEffectDamage", null!, Team.Type.Monsters);
                        damage.Cheat_SetTargetMode(TargetMode.Self); Set(damage, "paramInt", 9999);
                        CharacterTriggerData turn = HealingScenario.HealGold(0, false, true);
                        Set(turn, "trigger", CharacterTriggerData.Trigger.OnTurnBegin);
                        var damageEffects = new List<CardEffectData> { damage };
                        if (SourceRevivals)
                        {
                            var second = new CardEffectData("CardEffectDamage", null!, Team.Type.Monsters);
                            second.Cheat_SetTargetMode(TargetMode.Self); Set(second, "paramInt", 9999); damageEffects.Add(second);
                            foreach (var pair in new[] { (CharacterTriggerData.Trigger.OnReanimated, 5),
                                (CharacterTriggerData.Trigger.OnAnyMonsterDeathOnFloor, 2), (CharacterTriggerData.Trigger.OnAnyUnitDeathOnFloor, 4) })
                            {
                                CharacterTriggerData child = HealingScenario.HealGold(pair.Item2, false, true);
                                Set(child, "trigger", pair.Item1); triggers.Add(child);
                            }
                        }
                        Set(turn, "effects", damageEffects); triggers.Add(turn);
                        CharacterTriggerData death = HealingScenario.HealGold(3, false, true);
                        Set(death, "trigger", CharacterTriggerData.Trigger.OnDeath); triggers.Add(death);
                    }
                }
                Set(unit, "triggers", triggers);
                foreach (CardState card in owned.Where(card => card.GetCardDataID() == data.GetID())) card.Setup(data, save);
            }
            // Seed the finite catalog only after every referenced character's triggers are finalized.
            foreach (CardEffectData summon in summons) TriggeredSummonProbe.Definition(summon);
            Prepared = true; Set(managers.GetCombatManager()!, "combatStateChanged", true);
            log.LogInfo("PERSISTENT-ENCHANTMENT-PREPARED paid Steward aura on both teams, status callbacks, unchanged original Boss/waves; sourceDeaths=" + SourceDeaths + " sourceRevivals=" + SourceRevivals + " randomPools=" + RandomPools + " childUpgrades=" + ChildUpgrades + " childSummons=" + ChildSummons + " freshSummons=" + FreshSummons);
        }
        private static CharacterTriggerData UpgradeChild()
        {
            CardUpgradeData temporary = DynamicUpgradeScenario.Upgrade("PojuAuraTemporaryChild",
                "ed1091ee-b111-4db1-b5e1-b69f15a50701", 1, 1, 0, 0, "spikes", 1);
            CardUpgradeData permanent = DynamicUpgradeScenario.Upgrade("PojuAuraPermanentChild",
                "ed1091ee-b111-4db1-b5e1-b69f15a50702", 2, 3, 0, 0, "regen", 1);
            CharacterTriggerData temporaryChanged = HealingScenario.HealGold(2, false, true);
            Set(temporaryChanged, "trigger", CharacterTriggerData.Trigger.OnStatusEffectChanged);
            temporary.GetCharacterTriggerUpgrades().Add(temporaryChanged);
            CharacterTriggerData permanentChanged = HealingScenario.HealGold(4, false, true);
            Set(permanentChanged, "trigger", CharacterTriggerData.Trigger.OnStatusEffectChanged);
            permanent.GetCharacterTriggerUpgrades().Add(permanentChanged);
            CharacterTriggerData hit = HealingScenario.HealGold(3, false, true);
            Set(hit, "trigger", CharacterTriggerData.Trigger.OnHit);
            permanent.GetCharacterTriggerUpgrades().Add(hit);
            CardEffectData Effect(string type, CardUpgradeData upgrade, UnitUpgradeLifetime lifetime)
            {
                var effect = new CardEffectData(type, null!, Team.Type.Monsters);
                effect.Cheat_SetTargetMode(TargetMode.Self);
                Set(effect, "paramCardUpgradeData", upgrade); Set(effect, "additionalParamInt1", (int)lifetime);
                return effect;
            }
            CharacterTriggerData child = HealingScenario.HealGold(0, true, true);
            Set(child, "trigger", CharacterTriggerData.Trigger.OnStatusEffectChanged);
            Set(child, "effects", new List<CardEffectData> {
                Effect("CardEffectAddTempCardUpgradeToUnits", temporary, UnitUpgradeLifetime.TemporaryUntilEndOfBattle),
                Effect("CardEffectAddTempCardUpgradeToUnits", temporary, UnitUpgradeLifetime.TemporaryUntilEndOfBattle),
                Effect("CardEffectRemoveTempUpgradeFromUnit", temporary, UnitUpgradeLifetime.TemporaryUntilEndOfBattle),
                Effect("CardEffectAddCardUpgradeToUnits", permanent, UnitUpgradeLifetime.Permanent) });
            return child;
        }
        internal static EnchantmentWorld CaptureWorld(FullBattleTrace trace)
        {
            // Scope observed character snapshots strictly to the active trace so
            // Undo Turn, Restart Battle, and battle transitions never carry stale
            // pre-reset actors or emit duplicate unit IDs in RetainedUnits.
            if (!ReferenceEquals(observedTrace, trace))
            {
                observed.Clear();
                observedTrace = trace;
            }
            TrainCombatState train = trace.CaptureEnchantmentRooms();
            var live = train.Rooms.SelectMany(room => room.Units).Select(unit => unit.Id).ToHashSet();
            foreach (RoomCombatState room in train.Rooms)
                foreach (CombatUnit unit in room.Units)
                {
                    CharacterState native = trace.KnownUnits.Single(actor => trace.UnitId(actor) == unit.Id);
                    observed[unit.Id] = (native, room.RoomIndex);
                }
            // Preview-only births can leave every live room while shared aura maps
            // still retain the managed objects. Include these initialized identities.
            foreach (CharacterState native in trace.KnownUnits.Where(actor => actor.SpawnedInPreviewMode))
                using (new CharacterState.SetAllowDestroyedAccessHelper(native, onlyIfDestroyed: true))
                    observed[trace.UnitId(native)] = (native, native.GetCurrentRoomIndex());
            var retained = new List<EnchantmentRetainedUnit>();
            var retainedIds = new HashSet<int>();
            var enchanters = new List<int>();
            var enchanterIds = new HashSet<int>();
            var pendingRemovals = new HashSet<int>();
            foreach (var pair in observed)
            {
                CharacterState actor = pair.Value.Native;
                using (new CharacterState.SetAllowDestroyedAccessHelper(actor, true))
                {
                    int actorId = trace.UnitId(actor);
                    if (actor.IsEnchanter && enchanterIds.Add(actorId)) enchanters.Add(actorId);
                    if (!live.Contains(actorId) && retainedIds.Add(actorId))
                    {
                        CombatUnit captured = trace.CaptureUnit(actor);
                        retained.Add(new EnchantmentRetainedUnit(captured, actor.GetCurrentRoomIndex(), actor.PreviewMode));
                        // An active-list removal can precede its death coroutine's
                        // spawner return and physical removal. Keep that input.
                        // CheckForDeath sets hasFinishedDying before dispatching
                        // removal callbacks. Terminal Pyre death stops earlier
                        // inside ShowKillCam and has not entered that queue.
                        if (captured.Health <= 0 && captured.DeathState?.HasFinishedDying == true &&
                            !actor.PreviewMode && actor.GetSpawnPoint() != null)
                            pendingRemovals.Add(actorId);
                    }
                }
            }
            var referenced = train.Rooms.SelectMany(room => room.Units).Concat(retained.Select(actor => actor.Unit))
                .SelectMany(unit => unit.Triggers).SelectMany(trigger => trigger.Effects).Where(effect => effect.Enchantment != null)
                .SelectMany(effect => effect.Enchantment!.State.PrimaryTargets.Concat(effect.Enchantment.State.PreviewTargets))
                .Select(target => target.UnitId).Concat(enchanters).ToHashSet();
            if (RelicResourceProbe.RequiresPhysicalWorld(AllGameManagers.Instance!))
                referenced.UnionWith(BattleSpawnPointProbe.Capture(trace).Groups.SelectMany(group => group.Occupants));
            // A cardless real birth can die entirely between player captures.
            // Aura dictionaries still hold its managed object after destruction.
            // Close only missing references, without recapturing known actors or
            // depending on development room snapshots to have observed a birth.
            if (referenced.Any(id => !observed.ContainsKey(id)))
            {
                var pending = new Queue<int>(referenced.Where(id => !observed.ContainsKey(id)));
                while (pending.Count > 0)
                {
                    int id = pending.Dequeue();
                    if (observed.ContainsKey(id)) continue;
                    CharacterState? native = trace.KnownUnits.FirstOrDefault(actor => trace.UnitId(actor) == id);
                    if (ReferenceEquals(native, null)) continue;
                    using (new CharacterState.SetAllowDestroyedAccessHelper(native, onlyIfDestroyed: true))
                    {
                        observed[id] = (native, native.GetCurrentRoomIndex());
                        CombatUnit unit = trace.CaptureUnit(native);
                        if (!live.Contains(id) && retainedIds.Add(id)) retained.Add(new EnchantmentRetainedUnit(unit, native.GetCurrentRoomIndex(), native.PreviewMode));
                        if (native.IsEnchanter && enchanterIds.Add(id)) enchanters.Add(id);
                        foreach (int target in unit.Triggers.SelectMany(trigger => trigger.Effects).Where(effect => effect.Enchantment != null)
                            .SelectMany(effect => effect.Enchantment!.State.PrimaryTargets.Concat(effect.Enchantment.State.PreviewTargets))
                            .Select(target => target.UnitId))
                            if (referenced.Add(target) && !observed.ContainsKey(target)) pending.Enqueue(target);
                    }
                }
            }
            if (RoomDeathEffectProbe.RequiresBirthWorld(trace))
            {
                referenced.UnionWith(BattleSpawnPointProbe.Capture(trace).Groups.SelectMany(group => group.Occupants));
                referenced.UnionWith(trace.KnownUnits.Where(actor => actor.SpawnedInPreviewMode).Select(trace.UnitId));
            }
            retained = retained.Where(actor => referenced.Contains(actor.Unit.Id) || pendingRemovals.Contains(actor.Unit.Id)).ToList();
            AllGameManagers managers = AllGameManagers.Instance!;
            CanonicalizeEndlessRing2Enchanters(managers, train, enchanters);
            RoomManager rooms = managers.GetRoomManager()!;
            uint[] test = RngCalibration.Words(RandomManager.GetState(RngId.BattleTest));
            return new EnchantmentWorld(train.Rooms, train.Movement, train.EnemySlotsPerRoom, retained, enchanters,
                rooms.AllowEnchantmentUpdates, (bool)AccessTools.Field(typeof(RoomManager), "_updatingEnchantments").GetValue(rooms),
                managers.GetSaveManager().PreviewMode, new UnityRng(test[0], test[1], test[2], test[3]), true);
        }

        private static void CanonicalizeEndlessRing2Enchanters(AllGameManagers managers, TrainCombatState train, List<int> enchanters)
        {
            SaveManager save = managers.GetSaveManager();
            if (enchanters.Count is not (3 or 4 or 9) || save.PreviewMode || !EndlessEnemyBirthStatsProbe.IsPinnedRing2(save))
                return;
            int phase = (int)AccessTools.Field(typeof(HeroManager), "spawnPatternPhase").GetValue(managers.GetHeroManager());
            if (phase == 6 && enchanters.Count == 9)
            {
                CanonicalizeEndlessRing2BossWave(train, managers.GetCombatManager()?.GetTurnCount(), enchanters);
                return;
            }
            if (phase is not (2 or 3) || enchanters.Count != phase + 1)
                return;
            var pairRoom = train.Rooms.FirstOrDefault(room => room.Units.Any(actor => actor.Id == enchanters[1] &&
                EndlessEnemyBirthStats.IsUnscaledSilenceAura(actor)));
            if (pairRoom == null ||
                !train.Rooms.Any(room => room.RoomIndex == pairRoom.RoomIndex + 1 && room.Units.Any(actor =>
                    actor.Id == enchanters[0] && EndlessEnemyBirthStats.OriginalTitanSkinAura(actor) != null)) ||
                !pairRoom.Units.Any(actor => actor.Id == enchanters[1] &&
                    actor.Triggers[0].Effects[0].Enchantment!.Bound && actor.Statuses is [{ Id: "titanskin", Stacks: 10 }]) ||
                !pairRoom.Units.Any(actor => actor.Id == enchanters[2] &&
                    EndlessEnemyBirthStats.OriginalTitanSkinAura(actor) != null) ||
                phase == 3 && !train.Rooms.Any(room => room.RoomIndex == pairRoom.RoomIndex - 1 && room.Units.Any(actor =>
                    actor.Id == enchanters[3] && EndlessEnemyBirthStats.OriginalTitanSkinAura(actor) != null)))
                return;
            // The capture walks rooms and sees Silence first. The two new auras target
            // opposite teams without randomness, so retain the spawn-registration order.
            (enchanters[1], enchanters[2]) = (enchanters[2], enchanters[1]);
        }

        private static void CanonicalizeEndlessRing2BossWave(TrainCombatState train, int? turn, List<int> enchanters)
        {
            if (turn is not (6 or 7))
                return;
            int secondId = enchanters[7], firstId = enchanters[8], bossId = firstId + 1;
            if (secondId != firstId + 2)
                return;
            var room = train.Rooms.FirstOrDefault(candidate => candidate.RoomIndex == turn.Value - 6);
            CombatUnit? first = room?.Units.FirstOrDefault(actor => actor.Id == firstId);
            CombatUnit? second = room?.Units.FirstOrDefault(actor => actor.Id == secondId);
            CombatUnit? boss = room?.Units.FirstOrDefault(actor => actor.Id == bossId);
            if (first == null || second == null ||
                boss is not { AssetKey: "Boss_Level2_BigStats", Team: CombatTeam.Enemy, IsBoss: true } ||
                boss.Status("titanskin")?.Stacks != 20 ||
                EndlessEnemyBirthStats.OriginalTitanSkinAura(first) is not EnchantmentRule firstAura ||
                EndlessEnemyBirthStats.OriginalTitanSkinAura(second) is not EnchantmentRule secondAura ||
                !MatchesTargets(firstAura, bossId, secondId) || !MatchesTargets(secondAura, firstId, bossId))
                return;
            // The room walk sees the later birth first. Both identical deterministic auras
            // have completed in the opposite, captured callback order.
            (enchanters[7], enchanters[8]) = (firstId, secondId);

            bool MatchesTargets(EnchantmentRule aura, int left, int right) =>
                aura.State.PrimaryTargets is [{ IsEnchanted: true, NextAction: 0, AppliedUpgrade: null } a,
                    { IsEnchanted: true, NextAction: 0, AppliedUpgrade: null } b] && a.UnitId == left && b.UnitId == right &&
                (turn == 6 ? aura.State.PreviewTargets.Count == 0 :
                    aura.State.PreviewTargets is [{ IsEnchanted: true, NextAction: 1, AppliedUpgrade: null } x,
                        { IsEnchanted: true, NextAction: 1, AppliedUpgrade: null } y] && x.UnitId == left && y.UnitId == right);
        }

        private static void Set(object target, string field, object value) => AccessTools.Field(target.GetType(), field).SetValue(target, value);
    }
}
