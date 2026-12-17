using System.Linq;

namespace MonsterTrain2Poju.Model
{
    internal static class TrueFinalBossCombatModel
    {
        // Native full-route captures include authored physical anchors and the
        // complete aura world. Ordinary summon/attack signatures and two
        // original Steward upgrades and one fixed OnHit weakness signature
        // are calibrated alongside the baseline actors. Other callbacks and
        // relentless layouts retain their guards.
        internal static bool SupportsAlly(CombatUnit unit) => SupportsAlly(unit, null);
        internal static bool SupportsAlly(CombatUnit unit, CombatContext? context, bool beforeSpawn = false)
        {
            if (SupportsSavageryAlly(unit, context, beforeSpawn)) return true;
            bool ordinary = SupportsOrdinaryAlly(unit, context);
            return unit.Team == CombatTeam.Player && !unit.IsPyre &&
            (unit.AssetKey == "TrainStewardBig" && unit.BaseAttack == 8 && unit.MaxHealth == 25 && unit.Size == 3 ||
                unit.AssetKey == "MonsterBanishedChampion1" && unit.BaseAttack == 1 && unit.MaxHealth == 10 && unit.Size == 2 ||
                SupportsUpgradedSteward(unit, context) || ordinary) &&
            unit.CanAttack && !unit.EndsBattleOnDeath && unit.Ability == null &&
            (unit.Triggers.Count == 0 || ordinary &&
                (unit.Status("valor") == null || context?.FindCard(unit.SpawnerCardId)?.Permanent.Upgrades.Count == 0 &&
                    context.LifeLinks is { Actors.Count: 5 } links && links.Actors.All(actor => actor.Health == 1)) &&
                SupportsOnHitMeleeWeakness(unit, context)) && unit.EquipmentCards.Count == 0 &&
            unit.Modifiers?.Upgrades.Count == 0 && unit.Statuses.All(status => status.Id == "corruption" ||
                ordinary && status.Id == "valor" && status.Stacks == 5 && status.ParamInt == 1 ||
                CapturedBattleStatus(unit, status, context) ||
                status.Id == "multistrike" && status.ParamInt == 2 &&
                    (unit.AssetKey == "MonsterBanishedChampion1" && status.Stacks == 1 || ordinary && status.Stacks is >= 1 and <= 2));
        }

        // The existing card pipeline applies these native status records on
        // validated allies without altering the linked boss roster.
        private static bool CapturedBattleStatus(CombatUnit unit, CombatStatus status, CombatContext? context) =>
            context?.LifeLinks is { Actors.Count: 5 } &&
            status is { Stacks: > 0 and <= 9999, Stackable: true, Hidden: false,
                RemoveAllAtEnd: false, RemoveAfterPostCombat: false,
                PreventRemovalDuringRelentless: false, SkipDuringDeployment: false,
                RemoveWhenTriggeredAfterCardPlayed: false, RemoveAtEndOfTurnIfTriggered: false,
                MarkedForRemovalAfterCardPlayed: false } &&
            (status is { Propagatable: true, RemoveWhenTriggered: false, RemoveDuringDeployment: false } &&
                status is
                    { Id: "valor", ParamInt: 1, RemoveStackAtEnd: false, DisplayCategory: "Positive",
                        TriggerVfxEnemy: false, TriggerVfxPlayer: false, ExcludeHeroPropagation: true, ExcludeMonsterPropagation: false } or
                    { Id: "pyregel", ParamInt: 1, RemoveStackAtEnd: false, DisplayCategory: "Negative",
                        TriggerVfxEnemy: true, TriggerVfxPlayer: true, ExcludeHeroPropagation: false, ExcludeMonsterPropagation: true } or
                    { Id: "debuff", ParamInt: 2, RemoveStackAtEnd: true, DisplayCategory: "Negative",
                        TriggerVfxEnemy: false, TriggerVfxPlayer: false, ExcludeHeroPropagation: false, ExcludeMonsterPropagation: true } ||
                unit.Status("valor") != null && status is { Id: "armor", ParamInt: 1, RemoveStackAtEnd: false, DisplayCategory: "Persistent",
                    Propagatable: false, RemoveWhenTriggered: true, RemoveDuringDeployment: true,
                    TriggerVfxEnemy: true, TriggerVfxPlayer: true, ExcludeHeroPropagation: false, ExcludeMonsterPropagation: false });

        private static bool SupportsOnHitMeleeWeakness(CombatUnit unit, CombatContext? context)
        {
            CardInstanceState? card = context?.FindCard(unit.SpawnerCardId);
            if (card == null || !OrdinaryPermanent(card.Permanent) || card.Temporary.Upgrades.Count != 0 || unit.Triggers.Count != 1) return false;
            CombatTrigger trigger = unit.Triggers[0];
            if (trigger.Kind != "OnHit" || trigger.Once || trigger.IgnoreSilence || trigger.FireCount != 1 ||
                trigger.SkipDuringDeployment != false || trigger.TriggerAtThreshold != 0 || trigger.StateId == null ||
                trigger.DeathwishActive != null || trigger.Conditions != null || trigger.RemoveOnRelentlessChange ||
                trigger.NoCountModifiersAllowed == true || trigger.SuppressTriggerNotification != null ||
                trigger.Origin is not { UpgradeId.Length: 0, EquipmentCardId: 0, IsFromEquipment: false, OnlyIfEquipped: false } ||
                trigger.Effects.Count != 1) return false;
            CombatEffect effect = trigger.Effects[0];
            CardActionEffect? action = effect.Action;
            TriggeredStatusScaling? scaling = effect.StatusScaling;
            return effect.Type == "CardEffectAddStatusEffect" && effect.Value == 0 && effect.Counter == 0 && effect.Count == 0 &&
                effect.CardPool.Count == 0 && !effect.SkipDuplicateInHand && effect.Generation == null && effect.UnitUpgrade == null &&
                effect.DamageStatusMultiplier == null && effect.Summon == null && effect.Enchantment == null && effect.BoxedPool == null &&
                scaling is { ActorStatus: null, MissingHealth: false, MagicPower: false, IgnoreDualism: false,
                    Subtype.Length: 0, HealthChoicePercent: null, HealthChoiceAbove: false } &&
                action is { Type: "AddStatus", Target: "LastAttackerCharacter", Value: 0, AllowEnemy: true, AllowPlayer: false,
                    Statuses.Count: 1, Upgrade: null, Range: null, Generation: null, Lifetime.Length: 0, OnlyIfNoEnemies: false,
                    CooldownParameter: null, AbilityChange: null, CopyHeroStats: null, ScaleUpgrade: false,
                    SourceStatusMultiplier: null, StatusAdjustmentFilter: null, RemoveHalfStatusEffects: null } &&
                action.Statuses[0] is { Id: "melee weakness", Stacks: 1, ParamInt: 0, RemoveWhenTriggered: true } &&
                action.Tests is { ShouldTest: true, FailToCast: false, CancelSubsequent: false, StrictTargets: false, MustHaveValidTargets: false } &&
                action.Filters is { Health: "Both", RequiredStatuses.Count: 0, ExcludedStatuses.Count: 0, IgnoreBosses: false,
                    Subtype.Length: 0, ExcludedSubtypes.Count: 0 };
        }

        // Hollows gain maximum health on spawn independently of card upgrades.
        private static int HollowSpawnHealth(CombatUnit unit) =>
            unit.AssetKey is "MonsterHollowGolem" or "MonsterIronMaiden" &&
            unit.Triggers.Where(t => t.Kind == "OnSpawn").ToArray() is
                [{ FireCount: 1, Effects: [{ Type: "CardEffectAdjustMaxHealth", Value: 60 }] }] ? 60 : 0;

        private static bool CombatStatChange(CardUpgradeModifier change) =>
            change.ExternalInteractions.Count == 0 && change.Statuses.Count == 0 &&
            change.TriggerUpgrades?.Count is not > 0 && change.AbilityUpgrade == null &&
            change.Stats is { Cost: 0, Heal: 0, Size: 0, XCost: 0, EquipmentLimit: 0, UpgradeSlotCount: 0 } &&
            (change is { AssetKey: "AwokenTradeHealthForAttackBuff", DataId: "8ddbb352-06df-41c0-b8cc-d6653d9104fe",
                Stats: { Damage: 12, Health: -2 } } ||
             change is { AssetKey: "", DataId: "", Lifecycle: not null } &&
                change.Stats.Damage != 0 && (long)change.Stats.Damage + change.Stats.Health == 0);

        private static bool ShellGrowth(CardUpgradeModifier m) =>
            m is { AssetKey: "ShatteredShellTrigger", DataId: "214658eb-db42-4734-879c-ff7414d8f21b",
                Stats: { Damage: > 0, Health: 0 }, ExternalInteractions.Count: 0, Statuses.Count: 0, AbilityUpgrade: null } &&
            m.Stats.Damage % 3 == 0 && Numeric(m.Stats) && m.TriggerUpgrades?.Count is not > 0;

        private static bool MatchingChanges(UnitModifiers mods, CardInstanceState card, bool shell)
        {
            if (card.Temporary.Upgrades.Count == 1) return !mods.Upgrades.Any(CombatStatChange);
            // Slay updates the live card before the actor. Preview growth only changes the actor.
            var changes = card.Temporary.Upgrades.Skip(1).Where(m => !shell || !ShellGrowth(m));
            return changes.All(CombatStatChange) && changes.Select(Key)
                .SequenceEqual(mods.Upgrades.Where(CombatStatChange).Select(Key));

            static (string, int, int) Key(CardUpgradeModifier m) => (m.DataId, m.Stats.Damage, m.Stats.Health);
        }

        private static bool GrowthOrEmptyModifier(CardUpgradeModifier m) =>
            m.ExternalInteractions.Count == 0 && m.Stats is { Damage: 0, Health: 0, Size: 0, Cost: 0, Heal: 0,
                EquipmentLimit: 0, UpgradeSlotCount: 0, XCost: 0 } && m.Statuses.Count == 0 &&
            m.AbilityUpgrade == null && m.DamageBuff == 0 &&
            (m is { AssetKey: "OldGrowth_Upgrade", DataId: "a0229e77-8a5d-4326-8308-ae9ae32af1bb",
                UnhealedHealth: 10, TriggerUpgrades.Count: 1 } ||
             m is { AssetKey: "", DataId: "", UnhealedHealth: 0 } && m.TriggerUpgrades?.Count is not > 0);

        private const string OldGrowthCard = "fa78eb5b-5475-4012-810b-961f72a0c76d";

        private static bool ReplacedOldGrowth(CombatUnit unit, CombatContext context) =>
            context.OtherPiles?.Any(pile => pile.Name == "Standby" &&
                pile.EquipmentConditions?.Any(binding => binding.HostUnitId == unit.Id &&
                    context.FindCard(binding.CardId) is { DataId: OldGrowthCard, EquippedUnitId: 0 }) == true) == true;

        private static bool HasOldGrowth(CombatUnit unit, CombatContext? context) =>
            unit.EquipmentCards is [var id] &&
            context?.FindCard(id) is { DataId: OldGrowthCard,
                MaskDescriptor.Definition.CardType: "Equipment", ExternalInteractions.Count: 0 } &&
            unit.Modifiers?.Upgrades.Where(GrowthOrEmptyModifier).Select(m => m.AssetKey).ToArray()
                is ["OldGrowth_Upgrade", ""] &&
            unit.Triggers.Count(t => t is { Kind: "OnHeal", FireCount: 1,
                Effects: [{ Type: "CardEffectAdjustMaxHealth", Value: 10 }] }) == 1;

        private static bool DoubleEdgedArms(CardUpgradeModifier upgrade) => upgrade is
            { AssetKey: "DoubleEdgedArms_Upgrade", DataId: "dd3a1bf7-d7d7-4333-baa7-4d7f16f2c2d8",
              Stats: { Damage: 10, Health: 0, Size: 0 }, Statuses: [{ Id: "multistrike", Stacks: 1, ParamInt: 2 }],
              ExternalInteractions.Count: 0, AbilityUpgrade: null } && upgrade.TriggerUpgrades?.Count is not > 0;

        private static bool GraftedBearer(CombatUnit unit, CombatContext? context)
        {
            const string arms = "c2689249-1886-423d-98d0-cd3857289b3e";
            if (unit.AssetKey != "MonsterDoubleEdgedBearer" ||
                unit.Modifiers?.Graft is not { Card.DataId: arms, Equipment.Upgrades: [var upgrade] } ||
                !DoubleEdgedArms(upgrade) || context?.FindCard(unit.SpawnerCardId) is not
                    { DataId: "eee797b2-ff2a-4d2d-9b23-d62a114388a5" } source) return false;
            // The body enters the room before UnitGraftModel attaches the equipment.
            if (unit.EquipmentCards.Count == 0)
                return !unit.Modifiers.Upgrades.Any(DoubleEdgedArms) && unit.Status("unit_grafted_equipment") == null;
            if (source.GraftedEquipmentCardId is int previous && !unit.EquipmentCards.Contains(previous))
                return context.FindCard(previous) is { DataId: arms, EquippedUnitId: 0, MaskDescriptor: { } mask } &&
                    mask.BaseTraits.Concat(mask.TemporaryTraits).Any(t => t.GraftSevered == true) &&
                    !unit.Modifiers.Upgrades.Any(DoubleEdgedArms) && unit.Status("unit_grafted_equipment") == null;
            // The graft status is applied after equipment validation.
            return unit.EquipmentCards is [var id] && source.GraftedEquipmentCardId == id &&
                context.FindCard(id)?.DataId == arms && unit.Modifiers.Upgrades.Count(DoubleEdgedArms) == 1 &&
                unit.Status("multistrike")?.Stacks == 1;
        }

        private static bool HammerTrigger(CombatTrigger trigger) => trigger is
            { Kind: "OnKill", FireCount: 1, Once: false, Effects: [
                { Type: "CardEffectAdjustRoomCapacity", Value: 1,
                  Action: { Type: "AdjustCapacity", Target: "Room", Value: 1 } }] };

        private static bool HammerUpgrade(CardUpgradeModifier m) => m is
            { AssetKey: "EventCard_HephsHammer_Equipment", DataId: "29645a63-f588-467f-ab02-08bdaec9c68f",
              Stats: { Damage: 20, Health: 0, Size: 0 }, ExternalInteractions.Count: 0,
              Statuses.Count: 0, AbilityUpgrade: null, TriggerUpgrades: [var trigger] } && HammerTrigger(trigger);

        private static bool HasHammer(CombatUnit unit, CombatContext? context) =>
            unit.EquipmentCards is [var id] &&
            context?.FindCard(id) is { DataId: "87c155c4-55e4-4434-a99d-1dda85d5784c",
                MaskDescriptor.Definition.CardType: "Equipment", ExternalInteractions.Count: 0 } &&
            unit.Modifiers?.Upgrades.Count(HammerUpgrade) == 1 && unit.Triggers.Count(HammerTrigger) == 1;

        // The Pyre Heart installs a temporary slay trigger on each monster.
        // Keep the source card and all triggers for the ordinary combat engine.
        private static bool SupportsSavageryAlly(CombatUnit unit, CombatContext? context, bool beforeSpawn)
        {
            bool oldGrowth = HasOldGrowth(unit, context);
            bool bearer = GraftedBearer(unit, context);
            bool hammer = HasHammer(unit, context);
            if (unit.Team != CombatTeam.Player || unit.IsPyre || !unit.CanAttack || unit.EndsBattleOnDeath ||
                unit.Ability != null && unit.AssetKey != "MonsterHarvestAttack" || unit.EquipmentCards.Count != 0 && !oldGrowth && !hammer &&
                    !(bearer && unit.Modifiers!.Upgrades.Any(DoubleEdgedArms)) ||
                unit.Modifiers is not { SpawnerMatchesDefinition: true, IsClone: false } mods ||
                context?.FindCard(unit.SpawnerCardId) is not { Temporary.Upgrades.Count: > 0 } card ||
                card.Temporary.Upgrades[0].AssetKey != "PyreHeartSavagery_UpgradeData" ||
                context.Relics?.Any(r => r.AssetKey == "PyreHeartSavagery_ArtifactData") != true ||
                card.ExternalInteractions.Count != 0 || card.MaskDescriptor?.Definition is not
                    { CardType: "Monster", IsSpawner: true, HasSpawnData: true, CanAttack: true,
                      AuthoredUnitAbility: false, EquipmentUnitAbility: false, AuthoredGraft: var graft } d || graft != bearer ||
                d.DataId != card.DataId || d.BaseSize != unit.Size ||
                d.UnmodifiedSpawnAttack is not int attack || d.UnmodifiedSpawnHealth is not int health ||
                !MatchingChanges(mods, card, unit.AssetKey == "ShatteredShell") ||
                !mods.Upgrades.All(m => CombatStatChange(m) ||
                    oldGrowth && GrowthOrEmptyModifier(m) ||
                    hammer && (HammerUpgrade(m) || m.AssetKey == "" && GrowthOrEmptyModifier(m)) ||
                    bearer && unit.EquipmentCards.Count == 1 &&
                        (DoubleEdgedArms(m) || m.AssetKey == "" && GrowthOrEmptyModifier(m)) ||
                    unit.AssetKey == "ShatteredShell" && ShellGrowth(m) ||
                    Numeric(m.Stats) && m.ExternalInteractions.Count == 0 &&
                        m.AssetKey is "PyreHeartSavagery_BonusStats_UpgradeData" or "HealOnHarvestTrigger2"))
                return false;
            long extraHealth = unit.MaxHealth - (long)CardModifierModel.UpgradedStat(health, "Health", true, card.Permanent)
                - mods.Upgrades.Sum(m => (long)m.Stats.Health) - (beforeSpawn ? 0 : HollowSpawnHealth(unit));
            // Old Growth heals permanently raise this body's maximum health. Removing
            // the equipment removes its own ten health, not previous healing triggers.
            if (oldGrowth || extraHealth != 0)
            {
                if (extraHealth < 10 || extraHealth % 10 != 0) return false;
                if (!oldGrowth && !(hammer && ReplacedOldGrowth(unit, context))) return false;
            }
            // Growth is reflected in the permanent card after live kills, but
            // temporary combat previews only update the actor.
            long damage = CardModifierModel.UpgradedStat(attack, "Damage", true, card.Permanent);
            long growth = mods.Upgrades.Sum(m => (long)m.Stats.Damage);
            if (damage + growth != unit.BaseAttack && damage + mods.Upgrades
                .Where(m => m.AssetKey != "PyreHeartSavagery_BonusStats_UpgradeData").Sum(m => (long)m.Stats.Damage) != unit.BaseAttack)
            {
                // A preview can add more kills after the same actor already
                // grew in live combat. Only the current spawn's last permanent
                // record overlaps the accumulated actor modifier.
                const string slay = "PyreHeartSavagery_BonusStats_UpgradeData";
                var applied = mods.Upgrades.Where(m => m.AssetKey == slay).ToArray();
                var live = card.Permanent.Upgrades.LastOrDefault(m => m.AssetKey == slay);
                if (context.LifeLinks?.CalculatingPreview != true || applied.Length != 1 ||
                    live == null || live.DataId != applied[0].DataId || live.Stats.Damage <= 0 ||
                    live.Stats.Damage >= applied[0].Stats.Damage ||
                    damage + growth - live.Stats.Damage != unit.BaseAttack) return false;
            }
            return unit.Triggers.Any(t => t.Kind == "OnKill" && t.Effects.Any(e => e.Type == "CardEffectAddCardUpgradeToUnits")) &&
                unit.Triggers.All(t => t.Effects.All(e => t.Kind == "OnKill" &&
                    e.Type is "CardEffectAddCardUpgradeToUnits" or "CardEffectRewardGold" ||
                    t.Kind == "OnAttacking" && e.Type == "CardEffectAddStatusEffect" ||
                    t.Kind == "OnEquipmentAdded" && e.Type == "CardEffectHeal" &&
                        context.Relics.Any(r => r.AssetKey == "SurgeonsStitcher" && !TrueFinalBossSpawningModel.UnsupportedRelic(r)) ||
                    hammer && HammerTrigger(t) ||
                    oldGrowth && t.Kind == "OnHeal" && e.Type == "CardEffectAdjustMaxHealth" && e.Value == 10 ||
                    (unit.AssetKey, t.Kind, e.Type) is
                        ("MonsterChampionAwokenHollow", "OnHeal", "CardEffectDamage") or
                        ("MonsterHollowGolem" or "MonsterIronMaiden", "OnSpawn", "CardEffectAdjustMaxHealth") or
                        ("MonsterHollowGolem", "OnHeal", "CardEffectAddTempCardUpgradeToUnits") or
                        ("MonsterIronMaiden", "OnHeal", "CardEffectAddStatusEffect") or
                        ("ShatteredShell", "OnKill", "CardEffectAddTempCardUpgradeToUnits") or
                        ("MonsterTombExploding", "OnDeath", "CardEffectDamage") or
                        ("MoltenEncasement", "OnDeath", "CardEffectAddStatusEffect") or
                        ("MonsterBlightedTotem", "CardSpellPlayed", "CardEffectAddStatusEffect") ||
                    unit.AssetKey == "MonsterHarvestAttack" && (t.Kind, e.Type) is
                        ("OnSpawn", "CardEffectAddStatusEffect" or "CardEffectResetCooldown") or
                        ("OnOwnAbilityActivated", "CardEffectResetCooldown") or
                        ("OnUnitAbilityAvailable", "CardEffectAddStatusEffect") or
                        ("OnUnitAbilityUnavailable", "CardEffectRemoveStatusEffect") or
                        ("OnAnyUnitDeathOnFloor", "CardEffectAddTempCardUpgradeToUnits"))) &&
                unit.Statuses.All(s => s.Id is "buff" or "unit_ability" or "unit_ability_available" or "ephemeral" or "titanite" or "multistrike" or "ambush" or "sweep" or "corruption" or "stealth" ||
                    bearer && s is { Id: "unit_grafted_equipment", Stacks: 1 } ||
                    s is { Id: "lifesteal", ParamInt: 0, Stacks: > 0, Stackable: true,
                        RemoveStackAtEnd: false, RemoveWhenTriggered: true } ||
                    s is { Id: "regen", ParamInt: 1, RemoveStackAtEnd: true, Stacks: > 0, Stackable: true } ||
                    CapturedBattleStatus(unit, s, context));
        }

        private static bool SupportsOrdinaryAlly(CombatUnit unit, CombatContext? context)
        {
            CardInstanceState? card = context?.FindCard(unit.SpawnerCardId);
            CardMaskDefinition? definition = card?.MaskDescriptor?.Definition;
            UnitModifiers? modifiers = unit.Modifiers;
            if (card == null || definition == null || modifiers == null || !modifiers.SpawnerMatchesDefinition || modifiers.IsClone ||
                card.ExternalInteractions.Count != 0 || !OrdinaryPermanent(card.Permanent) || !Unmodified(card.Temporary) ||
                definition.DataId != card.DataId || definition.CardType != "Monster" || !definition.IsSpawner || !definition.HasSpawnData || !definition.CanAttack ||
                definition.AuthoredUnitAbility || definition.EquipmentUnitAbility || definition.AuthoredGraft ||
                definition.MainEffectNames.Count != 1 || definition.MainEffectNames[0] != "CardEffectSpawnMonster" ||
                !definition.UnmodifiedSpawnAttack.HasValue || !definition.UnmodifiedSpawnHealth.HasValue ||
                CardModifierModel.UpgradedStat(definition.UnmodifiedSpawnAttack.Value, "Damage", true, card.Permanent) != unit.BaseAttack ||
                CardModifierModel.UpgradedStat(definition.UnmodifiedSpawnHealth.Value, "Health", true, card.Permanent) != unit.MaxHealth || definition.BaseSize != unit.Size ||
                modifiers.SelfAttackRules?.Count > 0 || modifiers.RoomResources?.Count > 0 || modifiers.RoomStatuses?.Count > 0 ||
                modifiers.RoomTriggerCounts?.Count > 0 || modifiers.SpawnCopySubtype != null || modifiers.Graft != null ||
                modifiers.SynergizeStatuses?.Count > 0 || modifiers.Sentry != null || modifiers.TroopAura != null ||
                modifiers.StatusAttackModifiers?.Count > 0) return false;
            return definition.StartingStatuses.All(status => status.Id == "multistrike" && status.Count is >= 1 and <= 2) &&
                unit.Statuses.Where(status => status.Id is not ("corruption" or "valor")).All(status =>
                    definition.StartingStatuses.Any(original => original.Id == status.Id && original.Count == status.Stacks) ||
                    CapturedBattleStatus(unit, status, context)) &&
                definition.StartingStatuses.All(original => unit.Status(original.Id)?.Stacks == original.Count);
        }
        private static bool Unmodified(CardModifiers modifiers) => modifiers.Upgrades.Count == 0 && NoOffsets(modifiers);
        private static bool OrdinaryPermanent(CardModifiers modifiers) => NoOffsets(modifiers) && modifiers.Upgrades.Count <= 2 &&
            modifiers.Upgrades.All(PureNumericUpgrade);
        private static bool PureNumericUpgrade(CardUpgradeModifier upgrade)
        {
            CardLifecycleUpgrade? lifecycle = upgrade.Lifecycle;
            return upgrade.DataId.Length > 0 && upgrade.AssetKey.Length > 0 && Numeric(upgrade.Stats) &&
                upgrade.Statuses.Count == 0 && upgrade.TriggerUpgrades?.Count is not > 0 && upgrade.AbilityUpgrade == null &&
                upgrade.ExternalInteractions.Count == 0 && !upgrade.RemoveOnDiscard && !upgrade.Unique && !upgrade.ExcludeFromClones &&
                !upgrade.RestrictSizeToRoomCapacity && !upgrade.MagicPowerTraitScalingOnly && !upgrade.DoNotReplaceExistingAbility &&
                upgrade.UnhealedHealth == 0 && upgrade.DamageBuff == 0 &&
                (upgrade.CloneDamageBase == null || upgrade.CloneDamageBase == upgrade.Stats.Damage) && upgrade.CloneHealBase == null &&
                upgrade.EquipmentSourceCardId == null && upgrade.EquipmentSourceUpgradeIndex == null &&
                upgrade.MaskMetadata is { UnitAbility: false, Statuses.Count: 0 } &&
                lifecycle != null && lifecycle.AssetKey == upgrade.AssetKey && lifecycle.Values.DataId == upgrade.DataId &&
                Numeric(lifecycle.Values.Stats) && lifecycle.Values.Stats.Damage == upgrade.Stats.Damage &&
                lifecycle.Values.Stats.Health == upgrade.Stats.Health && lifecycle.Values.Statuses.Count == 0 && !lifecycle.Values.UnitAbility &&
                !lifecycle.RemoveOnDiscard && !lifecycle.Unique && !lifecycle.AvoidClobbering && lifecycle.AddedTraits.Count == 0 &&
                lifecycle.RemovedRuntimeTypes.Count == 0 && lifecycle.TraitsModified.Count == 0 && lifecycle.ReplacedAssets.Count == 0 &&
                lifecycle.Triggers.Count == 0 && (lifecycle.OriginalDamage == null || lifecycle.OriginalDamage == upgrade.Stats.Damage) && lifecycle.OriginalHeal == null;
        }
        private static bool Numeric(CardStatModifier stats) => stats.Damage >= 0 && stats.Health >= 0 &&
            (stats.Damage > 0 || stats.Health > 0) && stats.Cost == 0 && stats.Heal == 0 && stats.Size == 0 &&
            stats.XCost == 0 && stats.EquipmentLimit == 0 && stats.UpgradeSlotCount == 0;
        private static bool NoOffsets(CardModifiers modifiers) => modifiers.PersistentHealth == 0 &&
            modifiers.ExternalInteractions.Count == 0 && modifiers.MergedEquipment == null && modifiers.BoxedCards?.Count is not > 0 &&
            modifiers.Offsets.Damage == 0 && modifiers.Offsets.Health == 0 && modifiers.Offsets.Cost == 0 && modifiers.Offsets.Heal == 0 &&
            modifiers.Offsets.Size == 0 && modifiers.Offsets.XCost == 0 && modifiers.Offsets.EquipmentLimit == 0 && modifiers.Offsets.UpgradeSlotCount == 0;

        private static bool SupportsUpgradedSteward(CombatUnit unit, CombatContext? context)
        {
            CardInstanceState? card = context?.FindCard(unit.SpawnerCardId);
            if (unit.AssetKey != "TrainStewardBig" || unit.Size != 3 || card?.Permanent.Upgrades.Count != 1 ||
                card.Temporary.Upgrades.Count != 0) return false;
            CardUpgradeModifier upgrade = card.Permanent.Upgrades[0];
            bool health = upgrade.DataId == "32c1b067-d47d-4841-b166-1a227378a937" && upgrade.AssetKey == "BlessingBonusHealth" &&
                upgrade.Stats.Health == 20 && upgrade.Stats.Damage == 0;
            bool damage = upgrade.DataId == "1f0a08f2-ab63-442e-a089-a1063bf7e7aa" && upgrade.AssetKey == "EnhanceAttackOnConsume" &&
                upgrade.Stats.Health == 0 && upgrade.Stats.Damage == 10;
            return (health || damage) && unit.BaseAttack == 8 + upgrade.Stats.Damage && unit.MaxHealth == 25 + upgrade.Stats.Health &&
                upgrade.Stats.Cost == 0 && upgrade.Stats.Heal == 0 && upgrade.Stats.Size == 0 && upgrade.Stats.XCost == 0 &&
                upgrade.Stats.EquipmentLimit == 0 && upgrade.Stats.UpgradeSlotCount == 0 && upgrade.Statuses.Count == 0 &&
                upgrade.TriggerUpgrades?.Count is not > 0 && upgrade.AbilityUpgrade == null && upgrade.ExternalInteractions.Count == 0;
        }

        internal static bool Supports(RoomCombatState room) => Supports(room, maximumPreview: false);
        internal static bool Supports(RoomCombatState room, bool maximumPreview, int? beforeSpawnId = null)
        {
            LifeLinkContext? links = room.Context?.LifeLinks;
            EnchantmentWorld? world = room.Context?.Enchantments;
            // Temporary-copy API evidence does not admit arbitrary room combat
            // with a mixture of primary actors and independent copies.
            if (links?.TemporaryPreviewIds != null && !maximumPreview) return false;
            bool localPreview = room.Preview && links is { CalculatingPreview: true, TemporaryPreviewIds: null } && world?.TemporaryPreviewUnitIds != null && world.Rooms.All(floor => floor.Preview == (floor.RoomIndex == room.RoomIndex));
            if (links == null || LifeLinkModel.Validate(links) != null || room.Preview != (links.CalculatingPreview || links.TemporaryPreviewIds != null) ||
                !room.Preview && links.SharedPreviewHpChange != 0 || links.Actors.Count != 5 ||
                links.Actors.Any(actor => !actor.Initialized || !actor.TrueFinalBoss || !actor.HasLifeLink || actor.Health <= 0 ||
                    links.TemporaryPreviewIds == null && actor.Health != actor.PreviewHealth) ||
                world?.AutomaticLifecycle != true || world.Preview != room.Preview || world.Rooms.Count != 4 ||
                links.TemporaryPreviewIds != null && (world.TemporaryPreviewUnitIds == null ||
                    !links.TemporaryPreviewIds.ToHashSet().SetEquals(world.TemporaryPreviewUnitIds.Where(id => links.Actors.Any(actor => actor.Id == id)))) ||
                world.Rooms.Where((floor, index) => floor.RoomIndex != index || !localPreview && floor.Preview != room.Preview ||
                    floor.ExternalInteractions.Any(interaction => !(maximumPreview && links.TemporaryPreviewIds != null &&
                        interaction == "Outer train boss" && floor.Units.Any(unit => unit.AssetKey == "Boss_Level9_Entropy_Top_V2")))).Any()) return false;
            CombatUnit[] units = world.Rooms.SelectMany(floor => floor.Units).ToArray();
            int livingPyres = units.Count(unit => unit.IsPyre && unit.Health > 0);
            // The room engine applies slay upgrades before refreshing the global aura snapshot.
            bool ValidAlly(CombatUnit unit)
            {
                if (SupportsAlly(unit, room.Context, unit.Id == beforeSpawnId)) return true;
                return unit.AssetKey == "ShatteredShell" && room.Units.Any(current =>
                    current.Id == unit.Id && current.AssetKey == unit.AssetKey &&
                    current.SpawnerCardId == unit.SpawnerCardId && current.BaseAttack > unit.BaseAttack &&
                    current.Modifiers?.Upgrades.Any(ShellGrowth) == true && SupportsAlly(current, room.Context));
            }
            if (units.Any(unit => unit.Team == CombatTeam.Player && !unit.IsPyre && !ValidAlly(unit)) ||
                livingPyres > 1 || !room.Preview && livingPyres != 1)
                return false;
            string[] assets = { "Boss_Level9_Dominion_V2", "Boss_Level9_Savagery_V2", "Boss_Level9_Entropy_Bot_V2",
                "Boss_Level9_Entropy_Mid_V2", "Boss_Level9_Entropy_Top_V2" };
            int[] floors = { 3, -1, 0, 1, 2 };
            CombatUnit[] bodies = units.Where(unit => links.Actors.Any(actor => actor.Id == unit.Id)).ToArray();
            if (bodies.Length != 5 || assets.Any(asset => bodies.Count(unit => unit.AssetKey == asset) != 1)) return false;
            int bottom = bodies.Single(unit => unit.AssetKey == assets[2]).Id;
            for (int index = 0; index < 5; index++)
            {
                CombatUnit unit = bodies.Single(actor => actor.AssetKey == assets[index]);
                LifeLinkActor actor = links.Actors.Single(link => link.Id == unit.Id);
                int floor = world.Rooms.Single(candidate => candidate.Units.Any(member => member.Id == unit.Id)).RoomIndex;
                // Slay upgrades validate the current room before its damage is published
                // to the enchantment world. Only the previewed outer body can lag.
                bool pendingPreviewHit = room.Preview && links.CalculatingPreview &&
                    links.TemporaryPreviewIds == null && actor.OuterBoss && floor == room.RoomIndex &&
                    unit.Health > actor.Health && (long)actor.Health + links.SharedPreviewHpChange >= unit.Health &&
                    links.Actors.Where(other => other.OuterBoss && other.Id != actor.Id)
                        .All(other => other.Health == (long)actor.Health + links.SharedPreviewHpChange) &&
                    room.Units.Any(current => current.Id == unit.Id && current.AssetKey == unit.AssetKey &&
                        current.Health == actor.Health && current.MaxHealth == unit.MaxHealth);
                if (!TrueFinalBossCovenantModel.Adjustment(room.Context, unit.AssetKey, out _, out _) ||
                    unit.Team != CombatTeam.Enemy || (unit.Health != actor.Health && !pendingPreviewHit) || unit.MaxHealth <= 0 || unit.MaxHealth > 99999 || unit.Status("lifelink") == null ||
                    actor.OuterBoss != (index >= 2) || actor.LinkedId != (index >= 3 ? bottom : 0) ||
                    index != 1 && floor != floors[index] || index == 1 && floor > 2 ||
                    index >= 2 && (unit.MaxHealth != bodies.Single(body => body.Id ==
                        (links.TemporaryPreviewIds == null ? bottom : LifeLinkModel.HealthOwner(links, actor))).MaxHealth ||
                        unit.BumpRules?.OuterBoss != true || unit.BumpRules.OuterBossRelentlessPhase &&
                        (index != 4 || unit.Status("relentless")?.Stacks != 1) ||
                        (!maximumPreview || links.TemporaryPreviewIds == null) &&
                        (unit.BumpRules.CastingAnchorSlots?.Count != 4 || unit.BumpRules.RelentlessAnchorSlots?.Count != 4))) return false;
            }
            return true;
        }
    }
}
