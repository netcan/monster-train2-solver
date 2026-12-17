using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    internal sealed class RelicValidationCache
    {
        internal static readonly RelicValidationCache Valid = new RelicValidationCache(null);
        internal static readonly RelicValidationCache NeedsListCheck = new RelicValidationCache(null);
        internal readonly string? Error;
        internal RelicValidationCache(string? error) => Error = error;
    }

    // Preserve the native manager's order and runtime effect types. Duplicate relic
    // definitions can be separate instances; their presence is not a stack count.
    public sealed class CombatRelicState
    {
        private RelicValidationCache? selfValidation;
        private RelicValidationCache? detailValidation;
        internal RelicValidationCache? GetSelfValidation() => Volatile.Read(ref selfValidation);
        internal void SetSelfValidation(RelicValidationCache result) => Volatile.Write(ref selfValidation, result);
        internal RelicValidationCache? GetDetailValidation() => Volatile.Read(ref detailValidation);
        internal void SetDetailValidation(RelicValidationCache result) => Volatile.Write(ref detailValidation, result);
        public string DataId { get; }
        public string AssetKey { get; }
        public IReadOnlyList<string> EffectTypes { get; }
        public IReadOnlyList<RelicSpawnStatus>? SpawnStatuses { get; }
        public IReadOnlyList<RelicRoomEntryStatus>? RoomEntryStatuses { get; }
        public bool? IsCovenant { get; }
        public bool? DisallowedInPlacementPhase { get; }
        public IReadOnlyList<RelicCardModifier>? CardModifiers { get; }
        public IReadOnlyList<RelicCharacterTriggers>? TriggerAdditions { get; }
        public IReadOnlyList<RelicStatusStacks>? StatusStackAdditions { get; }
        public IReadOnlyList<RelicStatusMagnitude>? StatusMagnitudes { get; }
        public IReadOnlyList<RelicStatusDecay>? StatusDecays { get; }
        public IReadOnlyList<RelicResourceEffect>? ResourceEffects { get; }
        public IReadOnlyList<RelicMagicPowerModifier>? MagicPowerModifiers { get; }
        public IReadOnlyList<RelicCardPlayMagicPowerModifier>? CardPlayMagicPowerModifiers { get; }
        public IReadOnlyList<RelicUnitUpgradeTrigger>? UnitUpgradeTriggers { get; }
        public IReadOnlyList<RelicForgePointModifier>? ForgePointModifiers { get; }
        public IReadOnlyList<RelicCardHealthModifier>? CardHealthModifiers { get; }
        public IReadOnlyList<RelicCardAttackModifier>? CardAttackModifiers { get; }
        public IReadOnlyList<RelicCardDrawOnCardPlayModifier>? CardDrawOnCardPlayModifiers { get; }
        public IReadOnlyList<RelicCorruptionStatus>? CorruptionStatuses { get; }
        public IReadOnlyList<RelicCardTypeCost>? CardTypeCosts { get; }
        public IReadOnlyList<RelicStatusAttackModifier>? StatusAttackModifiers { get; }
        public IReadOnlyList<RelicCardPlayRoomCapacityModifier>? CardPlayRoomCapacityModifiers { get; }
        public IReadOnlyList<RelicCardPlayCorruptionModifier>? CardPlayCorruptionModifiers { get; }
        public IReadOnlyList<RelicMoonPhaseHealRule>? MoonPhaseHealRules { get; }
        public IReadOnlyList<RelicRoomAttachmentReplication>? RoomAttachmentReplications { get; }
        public IReadOnlyList<RelicSummonDamageRule>? SummonDamageRules { get; }
        public IReadOnlyList<RelicFloorTransitionDamageRule>? FloorTransitionDamageRules { get; }
        public IReadOnlyList<RelicCheaperSpellUpgradeModifier>? CheaperSpellUpgradeModifiers { get; }
        public IReadOnlyList<RelicUnstableRebalanceModifier>? UnstableRebalances { get; }
        public IReadOnlyList<RelicCopyCardOnCardPlayModifier>? CopyCardOnCardPlayModifiers { get; }
        public IReadOnlyList<RelicMonsterSpellTargetingModifier>? MonsterSpellTargetingModifiers { get; }
        public IReadOnlyList<RelicSoloUnitUpgrade>? SoloUnitUpgrades { get; }
        public IReadOnlyList<RelicAfterSpawnChanceRule>? AfterSpawnChanceRules { get; }
        public IReadOnlyList<RelicPercentageStat>? PercentageStats { get; }
        public CombatRelicState(string dataId, string assetKey, IReadOnlyList<string> effectTypes,
            IReadOnlyList<RelicSpawnStatus>? spawnStatuses = null, bool? isCovenant = null, bool? disallowedInPlacementPhase = null,
            IReadOnlyList<RelicCardModifier>? cardModifiers = null, IReadOnlyList<RelicCharacterTriggers>? triggerAdditions = null,
            IReadOnlyList<RelicStatusStacks>? statusStackAdditions = null, IReadOnlyList<RelicStatusMagnitude>? statusMagnitudes = null,
            IReadOnlyList<RelicStatusDecay>? statusDecays = null, IReadOnlyList<RelicResourceEffect>? resourceEffects = null,
            IReadOnlyList<RelicMagicPowerModifier>? magicPowerModifiers = null,
            IReadOnlyList<RelicCardPlayMagicPowerModifier>? cardPlayMagicPowerModifiers = null,
            IReadOnlyList<RelicRoomEntryStatus>? roomEntryStatuses = null,
            IReadOnlyList<RelicUnitUpgradeTrigger>? unitUpgradeTriggers = null,
            IReadOnlyList<RelicForgePointModifier>? forgePointModifiers = null,
            IReadOnlyList<RelicCardHealthModifier>? cardHealthModifiers = null,
            IReadOnlyList<RelicCardAttackModifier>? cardAttackModifiers = null,
            IReadOnlyList<RelicCardDrawOnCardPlayModifier>? cardDrawOnCardPlayModifiers = null,
            IReadOnlyList<RelicCorruptionStatus>? corruptionStatuses = null,
            IReadOnlyList<RelicCardTypeCost>? cardTypeCosts = null,
            IReadOnlyList<RelicStatusAttackModifier>? statusAttackModifiers = null,
            IReadOnlyList<RelicCardPlayRoomCapacityModifier>? cardPlayRoomCapacityModifiers = null,
            IReadOnlyList<RelicMoonPhaseHealRule>? moonPhaseHealRules = null,
            IReadOnlyList<RelicRoomAttachmentReplication>? roomAttachmentReplications = null,
            IReadOnlyList<RelicSummonDamageRule>? summonDamageRules = null,
            IReadOnlyList<RelicCheaperSpellUpgradeModifier>? cheaperSpellUpgradeModifiers = null,
            IReadOnlyList<RelicUnstableRebalanceModifier>? unstableRebalances = null,
            IReadOnlyList<RelicCopyCardOnCardPlayModifier>? copyCardOnCardPlayModifiers = null,
            IReadOnlyList<RelicFloorTransitionDamageRule>? floorTransitionDamageRules = null,
            IReadOnlyList<RelicSoloUnitUpgrade>? soloUnitUpgrades = null,
            IReadOnlyList<RelicMonsterSpellTargetingModifier>? monsterSpellTargetingModifiers = null,
            IReadOnlyList<RelicCardPlayCorruptionModifier>? cardPlayCorruptionModifiers = null,
            IReadOnlyList<RelicAfterSpawnChanceRule>? afterSpawnChanceRules = null,
            IReadOnlyList<RelicPercentageStat>? percentageStats = null)
        { DataId = dataId; AssetKey = assetKey; EffectTypes = Array.AsReadOnly(effectTypes.ToArray());
            SpawnStatuses = spawnStatuses == null ? null : Array.AsReadOnly(spawnStatuses.ToArray());
            RoomEntryStatuses = roomEntryStatuses == null ? null : Array.AsReadOnly(roomEntryStatuses.ToArray());
            IsCovenant = isCovenant; DisallowedInPlacementPhase = disallowedInPlacementPhase;
            CardModifiers = cardModifiers == null ? null : Array.AsReadOnly(cardModifiers.ToArray());
            TriggerAdditions = triggerAdditions == null ? null : Array.AsReadOnly(triggerAdditions.ToArray());
            StatusStackAdditions = statusStackAdditions == null ? null : Array.AsReadOnly(statusStackAdditions.ToArray());
            StatusMagnitudes = statusMagnitudes == null ? null : Array.AsReadOnly(statusMagnitudes.ToArray());
            StatusDecays = statusDecays == null ? null : Array.AsReadOnly(statusDecays.ToArray());
            ResourceEffects = resourceEffects == null ? null : Array.AsReadOnly(resourceEffects.ToArray());
            MagicPowerModifiers = magicPowerModifiers == null ? null : Array.AsReadOnly(magicPowerModifiers.ToArray());
            CardPlayMagicPowerModifiers = cardPlayMagicPowerModifiers == null ? null : Array.AsReadOnly(cardPlayMagicPowerModifiers.ToArray());
            UnitUpgradeTriggers = unitUpgradeTriggers == null ? null : Array.AsReadOnly(unitUpgradeTriggers.ToArray());
            ForgePointModifiers = forgePointModifiers == null ? null : Array.AsReadOnly(forgePointModifiers.ToArray());
            CardHealthModifiers = cardHealthModifiers == null ? null : Array.AsReadOnly(cardHealthModifiers.ToArray());
            CardAttackModifiers = cardAttackModifiers == null ? null : Array.AsReadOnly(cardAttackModifiers.ToArray());
            CardDrawOnCardPlayModifiers = cardDrawOnCardPlayModifiers == null ? null : Array.AsReadOnly(cardDrawOnCardPlayModifiers.ToArray());
            CorruptionStatuses = corruptionStatuses == null ? null : Array.AsReadOnly(corruptionStatuses.ToArray());
            CardTypeCosts = cardTypeCosts == null ? null : Array.AsReadOnly(cardTypeCosts.ToArray());
            StatusAttackModifiers = statusAttackModifiers == null ? null : Array.AsReadOnly(statusAttackModifiers.ToArray());
            CardPlayRoomCapacityModifiers = cardPlayRoomCapacityModifiers == null ? null : Array.AsReadOnly(cardPlayRoomCapacityModifiers.ToArray());
            MoonPhaseHealRules = moonPhaseHealRules == null ? null : Array.AsReadOnly(moonPhaseHealRules.ToArray());
            RoomAttachmentReplications = roomAttachmentReplications == null ? null : Array.AsReadOnly(roomAttachmentReplications.ToArray());
            SummonDamageRules = summonDamageRules == null ? null : Array.AsReadOnly(summonDamageRules.ToArray());
            CheaperSpellUpgradeModifiers = cheaperSpellUpgradeModifiers == null ? null : Array.AsReadOnly(cheaperSpellUpgradeModifiers.ToArray());
            UnstableRebalances = unstableRebalances == null ? null : Array.AsReadOnly(unstableRebalances.ToArray());
            CopyCardOnCardPlayModifiers = copyCardOnCardPlayModifiers == null ? null : Array.AsReadOnly(copyCardOnCardPlayModifiers.ToArray());
            MonsterSpellTargetingModifiers = monsterSpellTargetingModifiers == null ? null : Array.AsReadOnly(monsterSpellTargetingModifiers.ToArray());
            FloorTransitionDamageRules = floorTransitionDamageRules == null ? null : Array.AsReadOnly(floorTransitionDamageRules.ToArray());
            SoloUnitUpgrades = soloUnitUpgrades == null ? null : Array.AsReadOnly(soloUnitUpgrades.ToArray());
            CardPlayCorruptionModifiers = cardPlayCorruptionModifiers == null ? null : Array.AsReadOnly(cardPlayCorruptionModifiers.ToArray());
            AfterSpawnChanceRules = afterSpawnChanceRules == null ? null : Array.AsReadOnly(afterSpawnChanceRules.ToArray());
            PercentageStats = percentageStats == null ? null : Array.AsReadOnly(percentageStats.ToArray()); }
        internal CombatRelicState WithSoloUnitUpgrades(IReadOnlyList<RelicSoloUnitUpgrade> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase,
                CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects,
                MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers,
                CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts,
                StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications,
                SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers,
                floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: rules, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardTypeCosts(IReadOnlyList<RelicCardTypeCost> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase,
                cardModifiers: CardModifiers, triggerAdditions: TriggerAdditions, statusStackAdditions: StatusStackAdditions,
                statusMagnitudes: StatusMagnitudes, statusDecays: StatusDecays, resourceEffects: ResourceEffects,
                magicPowerModifiers: MagicPowerModifiers, cardPlayMagicPowerModifiers: CardPlayMagicPowerModifiers,
                roomEntryStatuses: RoomEntryStatuses, unitUpgradeTriggers: UnitUpgradeTriggers,
                forgePointModifiers: ForgePointModifiers, cardHealthModifiers: CardHealthModifiers,
                cardAttackModifiers: CardAttackModifiers, cardDrawOnCardPlayModifiers: CardDrawOnCardPlayModifiers,
                corruptionStatuses: CorruptionStatuses, cardTypeCosts: rules, statusAttackModifiers: StatusAttackModifiers,
                cardPlayRoomCapacityModifiers: CardPlayRoomCapacityModifiers, moonPhaseHealRules: MoonPhaseHealRules,
                roomAttachmentReplications: RoomAttachmentReplications, summonDamageRules: SummonDamageRules,
                cheaperSpellUpgradeModifiers: CheaperSpellUpgradeModifiers, unstableRebalances: UnstableRebalances,
                copyCardOnCardPlayModifiers: CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules,
                soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers,
                cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithSpawnStatuses(IReadOnlyList<RelicSpawnStatus> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, rules, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithRoomEntryStatuses(IReadOnlyList<RelicRoomEntryStatus> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, rules, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardModifiers(IReadOnlyList<RelicCardModifier> modifiers) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, modifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithTriggerAdditions(IReadOnlyList<RelicCharacterTriggers> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, rules, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithStatusStackAdditions(IReadOnlyList<RelicStatusStacks> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, rules, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithStatusMagnitudes(IReadOnlyList<RelicStatusMagnitude> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, rules, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithResourceEffects(IReadOnlyList<RelicResourceEffect> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, rules, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithMagicPowerModifiers(IReadOnlyList<RelicMagicPowerModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, rules, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, null, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardPlayMagicPowerModifiers(IReadOnlyList<RelicCardPlayMagicPowerModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, rules, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithUnitUpgradeTriggers(IReadOnlyList<RelicUnitUpgradeTrigger> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, rules, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithForgePointModifiers(IReadOnlyList<RelicForgePointModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, rules, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardHealthModifiers(IReadOnlyList<RelicCardHealthModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, rules, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardAttackModifiers(IReadOnlyList<RelicCardAttackModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, rules, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardDrawOnCardPlayModifiers(IReadOnlyList<RelicCardDrawOnCardPlayModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, rules, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithStatusAttackModifiers(IReadOnlyList<RelicStatusAttackModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, rules, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardPlayRoomCapacityModifiers(IReadOnlyList<RelicCardPlayRoomCapacityModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, rules, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithMoonPhaseHealRules(IReadOnlyList<RelicMoonPhaseHealRule> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, rules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithRoomAttachmentReplications(IReadOnlyList<RelicRoomAttachmentReplication> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, rules, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithSummonDamageRules(IReadOnlyList<RelicSummonDamageRule> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, rules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCheaperSpellUpgradeModifiers(IReadOnlyList<RelicCheaperSpellUpgradeModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, rules, UnstableRebalances, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithUnstableRebalances(IReadOnlyList<RelicUnstableRebalanceModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, rules, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithCopyCardOnCardPlayModifiers(IReadOnlyList<RelicCopyCardOnCardPlayModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, rules, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithMonsterSpellTargetingModifiers(IReadOnlyList<RelicMonsterSpellTargetingModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: rules, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
        internal CombatRelicState WithAfterSpawnChanceRules(IReadOnlyList<RelicAfterSpawnChanceRule> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: CardPlayCorruptionModifiers, afterSpawnChanceRules: rules, percentageStats: PercentageStats);
        internal CombatRelicState WithCardPlayCorruptionModifiers(IReadOnlyList<RelicCardPlayCorruptionModifier> rules) =>
            new CombatRelicState(DataId, AssetKey, EffectTypes, SpawnStatuses, IsCovenant, DisallowedInPlacementPhase, CardModifiers, TriggerAdditions, StatusStackAdditions, StatusMagnitudes, StatusDecays, ResourceEffects, MagicPowerModifiers, CardPlayMagicPowerModifiers, RoomEntryStatuses, UnitUpgradeTriggers, ForgePointModifiers, CardHealthModifiers, CardAttackModifiers, CardDrawOnCardPlayModifiers, CorruptionStatuses, CardTypeCosts, StatusAttackModifiers, CardPlayRoomCapacityModifiers, MoonPhaseHealRules, RoomAttachmentReplications, SummonDamageRules, CheaperSpellUpgradeModifiers, UnstableRebalances, CopyCardOnCardPlayModifiers, floorTransitionDamageRules: FloorTransitionDamageRules, soloUnitUpgrades: SoloUnitUpgrades, monsterSpellTargetingModifiers: MonsterSpellTargetingModifiers, cardPlayCorruptionModifiers: rules, afterSpawnChanceRules: AfterSpawnChanceRules, percentageStats: PercentageStats);
    }

    internal static class RelicModel
    {
        internal static bool IsOriginalSpellUpgradeSlotOwner(CombatRelicState relic) =>
            relic.DataId == "60a7f580-0788-42f2-8896-cb8d22e849a5" && relic.AssetKey == "ExtraSpellUpgrades" &&
            relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
            relic.EffectTypes is ["RelicEffectAddSpellUpgradeSlot"];

        internal static bool IsOriginalAlliedDraftOwner(CombatRelicState relic) =>
            relic.DataId == "656861c9-a96d-4c99-988c-390b75e5d8d4" && relic.AssetKey == "AlliedClassRelic" &&
            relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
            relic.EffectTypes is ["RelicEffectOverrideCardDraftClassType"];

        // These original owners only change campaign draft options or upgrade slot limits.
        internal static bool HasCombatEffects(CombatRelicState relic) => relic.EffectTypes.Count > 0 &&
            !IsOriginalAlliedDraftOwner(relic) && !IsOriginalSpellUpgradeSlotOwner(relic);

        internal const string AbilityIncant = "RelicEffectIncantTriggeredByUnitAbilities";
        internal const string ModifyTriggerCount = "RelicEffectModifyTriggerCount";
        internal const string AddStatusOnSpawn = "RelicEffectAddStatusEffectOnSpawn";
        internal const string AddStatusPerDevotionOnSpawn = "RelicEffectAddStatusEffectPerDevotionOnSpawn";
        internal const string RemoveStatusOnSpawn = "RelicEffectRemoveStatusEffectOnSpawn";
        internal const string AddStatusOnTeamSpawn = "RelicEffectAddStatusEffectToTeamOnSpawn";
        internal const string AddStatusOnRoomEntry = "RelicEffectAddStatusEffectOnEnterRoomIndex";
        internal const string AddStatusOnUnitMovedUpDown = "RelicEffectAddStatusOnUnitMovedUpDown";
        internal const string AddStatusOnCorruption = "RelicEffectAddStatusEffectOnCorruptionAdded";
        internal const string ChanceAddEffectAfterSpawn = RelicAfterSpawnChanceStatusModel.Effect;
        internal const string AddTempUpgrade = "RelicEffectAddTempUpgrade";
        internal const string ModifyTrait = "RelicEffectModifyTrait";
        internal const string ModifyCardCostIfNoUpgrades = RelicNoUpgradeCardCostModel.Effect;
        internal const string PurgeToExhaustId = "10648aee-8577-49b6-8659-318a7f922d5a";
        internal const string PurgeToExhaustKey = "PurgeToExhaust";
        internal const string ModifyCardTypeCost = "RelicEffectModifyCardTypeCost";
        internal const string ModifyFirstCardCostPerPile = "RelicEffectModifyFirstCardCostPerPile";
        internal const string ModifyCardHealth = "RelicEffectModifyCardHealth";
        internal const string ModifyCardAttack = "RelicEffectModifyCardAttack";
        internal const string ChanceToDestroySelf = "RelicEffectChanceToDestroySelf";
        internal const string BalatroBananaShake = "RelicEffectBalatroBananaShake";
        internal const string ModifyAttackByStatus = "RelicEffectAdjustAttackByStatusEffect";
        internal const string AddRemoveTempUpgradeOnUnitTrigger = "RelicEffectAddRemoveTempUpgradeOnUnitTrigger";
        internal const string AddTempSoloUnitUpgradeStartOfTurn = "RelicEffectAddTempSoloUnitUpgradeStartOfTurn";
        // This type only provides generated-card tooltip data and has no battle hook.
        internal const string AddCardsNull = "RelicEffectAddCardsNull";
        internal const string Null = "RelicEffectNull";
        internal const string ModifyCardMagicalPower = "RelicEffectModifyCardMagicalPower";
        internal const string ModifyCardHealingPower = "RelicEffectModifyCardHealingPower";
        internal const string ModifyCardMagicPowerOnCardPlayed = "RelicEffectModifyCardMagicPowerOnCardPlayed";
        internal const string AddStatusEffectOnDamage = "RelicEffectAddStatusEffectOnDamage";
        internal const string AddTempUpgradeToHandCardsIfCheaper = "RelicEffectAddTempUpgradeToCardsInHandIfCheaper";
        internal const string CardDrawOnCardPlay = "RelicEffectCardDrawOnCardPlay";
        internal const string CopyCardOnCardPlay = "RelicEffectCopyCardOnCardPlay";
        internal const string MonsterSpellTargeting = RelicMonsterSpellTargetingModel.Effect;
        internal const string ModifyRoomCapacityOnCardPlay = "RelicEffectModifyRoomCapacityOnCardPlay";
        internal const string ModifyCorruptionOnCardPlayed = "RelicEffectModifyCorruptionOnCardPlayed";
        internal const string FirstRoomCardOnAllFloors = "RelicEffectFirstRoomCardIsPlayedOnAllFloors";
        internal const string FirstRoomCardRelicId = "e55235f7-1d84-43f0-b8f5-037b64b8f582";
        internal const string FirstRoomCardRelicKey = "FirstRoomCardOnAllFloors";
        internal const string AddTrigger = "RelicEffectAddTrigger";
        internal const string AddEffectOnStatusAdded = "RelicEffectAddEffectOnStatusAdded";
        internal const string AddStatusOnApplied = "RelicEffectAddStatusEffectOnStatusApplied";
        internal const string AddStatusOnOtherStatusRemoved = "RelicEffectAddStatusEffectOnOtherStatusRemoved";
        internal const string ModifyStatusMagnitude = "RelicEffectModifyStatusMagnitude";
        internal const string RebalanceValor = "RelicEffectRebalanceValor";
        internal const string PreventStatusDecay = "RelicEffectPreventStatusEffectDecay";
        internal const string EnergyAndCardDrawOnUnitSpawned = "RelicEffectEnergyAndCardDrawOnUnitSpawned";
        internal const string ApplyCardUpgradeToHandEndOfTurnOnMoon = "RelicEffectApplyCardUpgradeToHandEndOfTurnOnMoon";
        // These effects are resolved by SpawnGroupData.GetCharacters before the
        // native enemy definitions are captured for a spawn decision.
        internal const string ModifyCharacterAttackDamage = "RelicEffectModifyCharacterAttackDamage";
        internal const string ModifyCharacterMaxHealth = "RelicEffectModifyCharacterMaxHealth";
        internal const string ModifyCardHealthPerRarityType = "RelicEffectModifyCardHealthPerRarityType";
        internal const string ModifyCharacterMaxHealthPerRarityType = "RelicEffectModifyCharacterMaxHealthPerRarityType";
        internal const string ModifyCharacterMaxHealthPerRarityTypeTrigger = "RelicEffectModifyCharacterMaxHealthPerRarityTypeTrigger";
        internal const string AllDamageIsPiercing = "RelicEffectAllDamageIsPiercing";
        internal const string PreventMonsterDamage = "RelicEffectPreventMonstersDamagingHeroes";
        internal const string PreventMonsterDamageOwnerId = "2bfeeb36-11e6-4894-8006-99356276a17b";
        internal const string PreventMonsterDamageOwnerKey = "Echoes_FriendlyUnitsDealNoDamageToEnemyUnits";
        internal const string DisableRoomPreview = "RelicEffectDisableRoomPreview";
        internal const string DisableRoomPreviewOwnerId = "d32fad27-7d66-4d6e-8db7-6f35bcba988c";
        internal const string DisableRoomPreviewOwnerKey = "NoCombatPreviews";
        internal const string EndlessEnemyBirthEffect = "RelicEffectEndlessScalingOnSpawn";
        internal const string EndlessEnemyBirthOwnerId = "b342ef1d-306b-4d40-aa9d-782bbae58af3";
        internal const string EndlessEnemyBirthOwnerKey = "Enemy_EndlessScaling";

        internal static bool IsOriginalEndlessEnemyBirth(CombatRelicState owner) => owner is
        {
            DataId: EndlessEnemyBirthOwnerId, AssetKey: EndlessEnemyBirthOwnerKey, IsCovenant: false,
            DisallowedInPlacementPhase: false, EffectTypes: [EndlessEnemyBirthEffect]
        };
        internal const string AlwaysEmbeddedRoomsEffect = "RelicEffectTrainRoomAttachmentsAlwaysEmbedded";
        internal const string AlwaysEmbeddedRoomsOwnerId = "c6f4df71-db09-4006-9d92-5035b78d1152";
        internal const string AlwaysEmbeddedRoomsOwnerKey = "Echoes_NoRoomOverriding";

        internal static bool IsOriginalAlwaysEmbeddedRooms(CombatRelicState owner) => owner is
        {
            DataId: AlwaysEmbeddedRoomsOwnerId, AssetKey: AlwaysEmbeddedRoomsOwnerKey, IsCovenant: false,
            DisallowedInPlacementPhase: false, EffectTypes: [AlwaysEmbeddedRoomsEffect]
        };
        internal const string BigMonstersEffect = "RelicEffectModifyMonsterCapacity";
        internal const string BigMonstersOwnerId = "af623737-a208-4b85-bce3-e1066b4f4bcd";
        internal const string BigMonstersOwnerKey = "BigMonsters";

        internal static bool IsOriginalBigMonsters(CombatRelicState owner) =>
            owner.DataId == BigMonstersOwnerId && owner.AssetKey == BigMonstersOwnerKey &&
            owner.IsCovenant == false && owner.DisallowedInPlacementPhase == false &&
            owner.EffectTypes.Count == 1 && owner.EffectTypes[0] == BigMonstersEffect;

        internal const string LonelyRoomsEffect = "RelicEffectRoomMonsterCapacityModifier";
        internal const string LonelyRoomsOwnerId = "2b03086c-4fdb-4d08-806c-99c307de3085";
        internal const string LonelyRoomsOwnerKey = "LonelyRooms";
        internal const int LonelyRoomsPlayerSlots = 1;

        internal static bool IsOriginalLonelyRooms(CombatRelicState owner) => owner is
        {
            DataId: LonelyRoomsOwnerId, AssetKey: LonelyRoomsOwnerKey, IsCovenant: false,
            DisallowedInPlacementPhase: false, EffectTypes: [LonelyRoomsEffect]
        };

        private static string? ValidateLonelyRooms(CombatContext? context)
        {
            if (context?.Relics?.Any(IsOriginalLonelyRooms) != true) return null;
            if (context.RoomCapacities == null || context.SpawnPoints == null ||
                !context.RoomCapacities.Any(room => !room.IsPyre) || context.RoomCapacities.Any(room => !room.IsPyre &&
                    context.SpawnPoints.Group(room.RoomIndex, CombatTeam.Player) is not
                        { InnerCount: LonelyRoomsPlayerSlots, GroupCount: LonelyRoomsPlayerSlots }))
                return "Missing settled native LonelyRooms player spawn points.";
            return null;
        }

        internal const string DeploymentSummonBlock = "RelicEffectBlockRoomSummon";
        internal const string DeploymentSummonBlockOwnerId = "cdd8f536-acb4-4f82-a2f3-fc2a593af09b";
        internal const string DeploymentSummonBlockOwnerKey = "Echoes_DeployOnlyToTopFloor";
        internal const int DeploymentSummonBlockMask = 3;

        internal static bool IsOriginalDeploymentSummonBlock(CombatRelicState owner) =>
            owner.DataId == DeploymentSummonBlockOwnerId && owner.AssetKey == DeploymentSummonBlockOwnerKey &&
            owner.IsCovenant == false && owner.DisallowedInPlacementPhase == false &&
            owner.EffectTypes.Count == 1 && owner.EffectTypes[0] == DeploymentSummonBlock;

        internal static bool IsDeploymentBlockedRoom(RoomPlayRule room) =>
            !room.IsPyre && room.RoomIndex is 0 or 1;
        internal const string AdditionalForgePoints = "RelicEffectAdditionalForgePoints";
        internal const string ModifyForgeUpgrade = "RelicEffectModifyForgeUpgrade";
        internal const string HealOnMoonPhase = "RelicEffectHealOnMoonPhase";
        internal const string DamageOnMonsterSummoned = "RelicEffectDamageOnMonsterSummoned";
        internal const string DamageEnemyOnAscend = "RelicEffectDamageEnemyOnAscend";
        internal const string DamageEnemyOnDescend = "RelicEffectDamageEnemyOnDescend";
        internal const string ModifyDragonsHoardCap = "RelicEffectModifyDragonsHoardCap";
        internal static bool IsOriginalSilverPostBattleOwner(CombatRelicState relic) =>
            relic is { IsCovenant: false, DisallowedInPlacementPhase: false,
                EffectTypes: ["RelicEffectBuffPyreForBossKill", "RelicEffectAddPostBattleRewardOnBossDeath"] } &&
            (relic.DataId, relic.AssetKey) is
                ("50198df9-788c-4618-942a-57361c585a57", "SilverT1") or
                ("354e6614-8b05-4933-bd24-97a41fc63061", "SilverT2") or
                ("44e74028-4548-4f36-911d-cdf4dd821511", "SilverT3");

        internal const string ChampionReplacementId = "8bf5c01f-cd2a-46d2-8ba5-c4f594bf2753";
        internal const string ForceTrialId = "77e682d9-0167-40bb-b8c7-e9ffd49065bb";
        internal static bool IsOriginalBattleSetupOwner(CombatRelicState relic) => relic is
        {
            IsCovenant: false, DisallowedInPlacementPhase: false
        } && (relic.DataId, relic.AssetKey, relic.EffectTypes) is
            (ChampionReplacementId, "ChampionReplacement", ["RelicEffectReplaceChampion"]) or
            (ForceTrialId, "TimeForTrials", ["RelicEffectModifyTrial"]);

        internal const string SoulSaviorStarterDeckId = "28d887c8-4fe3-4c55-a92e-90cd4b1baa25";
        internal const string SoulSaviorStarterDeckKey = "SoulSavior_StarterDeck";
        internal static bool IsSoulSaviorStarterDeck(CombatRelicState relic) => relic is
        {
            DataId: SoulSaviorStarterDeckId, AssetKey: SoulSaviorStarterDeckKey,
            IsCovenant: false, DisallowedInPlacementPhase: false,
            EffectTypes: ["RelicEffectPurgeStarterDeck", "RelicEffectAddCardSetStartOfRun"]
        };
        internal static bool IsSoulSaviorFirstRegionScaling(CombatRelicState relic) => relic is
        {
            DataId: "c9860ec2-1227-4333-8ca7-9e10b93c8810", AssetKey: "SoulSavior_RunDistance1",
            IsCovenant: false, DisallowedInPlacementPhase: false
        } && relic.EffectTypes is [ModifyCharacterMaxHealth, ModifyCharacterAttackDamage,
            RelicResourceModel.PyreHealth, RelicResourceModel.PyreAttack, ..] && relic.EffectTypes.Count == 15 &&
            relic.EffectTypes.Skip(4).All(effect => effect == RelicPercentageStatModel.Effect);

        internal static bool IsObservedSoulSaviorBossStatTarget(CombatUnit unit) => unit is
        {
            AssetKey: "Boss_SoulSavior_R2_TrainBoss_Titanskin", Team: CombatTeam.Enemy, Health: > 0, IsBoss: true,
            SpawnerCardId: 0, Modifiers.IsClone: false
        } && unit.Subtypes.Contains("SubtypesData_Boss");
        internal static bool AbilitiesTriggerIncant(CombatContext? context) =>
            context?.Relics?.Any(relic => relic.EffectTypes.Contains(AbilityIncant)) == true;
        internal static string? Validate(CombatContext? context)
        {
            if (context == null) return null;
            if (context.GetRelicContextValidation() is RelicValidationCache cached) return cached.Error;
            string? error = ConduitModel.Validate(context) ?? ValidateContextRelics(context) ??
                StartingUnitDeckUpgradeModel.Validate(context) ??
                ValidateLonelyRooms(context) ?? RelicStartCombatAttachmentModel.Validate(context) ?? RelicShowtimeModel.Validate(context) ??
                GoldRewardModel.Validate(context) ??
                (HasTriggerCountRelic(context.Relics) && context.TriggerCounts == null
                    ? "Missing native relic trigger count cache." : TriggerCountModel.Validate(context.TriggerCounts)) ??
                (HasRelicEffect(context.Relics, ModifyDragonsHoardCap) &&
                    (context.Resources?.DragonsHoardCap is not int cap || context.QueryFrame?.DragonsHoard is not int hoard || hoard < 0 || hoard > cap)
                    ? "Missing or inconsistent settled native Dragon's Hoard state." : RelicResourceModel.Validate(context));
            context.SetRelicContextValidation(error == null ? RelicValidationCache.Valid : new RelicValidationCache(error));
            return error;
        }

        private static string? ValidateContextRelics(CombatContext context)
        {
            if (context.GetRelicsListValidation() is RelicValidationCache cached) return cached.Error;
            string? error = Validate(context.Relics);
            context.SetRelicsListValidation(error == null ? RelicValidationCache.Valid : new RelicValidationCache(error));
            return error;
        }

        private static bool HasTriggerCountRelic(IReadOnlyList<CombatRelicState>? relics)
        {
            if (relics == null) return false;
            for (int i = 0; i < relics.Count; i++)
            {
                IReadOnlyList<string> effects = relics[i].EffectTypes;
                for (int j = 0; j < effects.Count; j++)
                    if (effects[j] == ModifyTriggerCount || effects[j] == AddTrigger) return true;
            }
            return false;
        }

        private static bool HasRelicEffect(IReadOnlyList<CombatRelicState>? relics, string target)
        {
            if (relics == null) return false;
            for (int i = 0; i < relics.Count; i++)
            {
                IReadOnlyList<string> effects = relics[i].EffectTypes;
                for (int j = 0; j < effects.Count; j++)
                    if (effects[j] == target) return true;
            }
            return false;
        }

        private static string? ValidateDetailsCached(CombatRelicState relic)
        {
            if (relic.GetDetailValidation() is RelicValidationCache cached) return cached.Error;
            string? error = RelicPercentageStatModel.Validate(relic) ?? RelicAfterSpawnChanceStatusModel.Validate(relic) ?? RelicStartCombatAttachmentModel.Validate(relic) ?? RelicCardModifierModel.Validate(relic) ?? RelicCardTypeCostModel.Validate(relic) ?? RelicCardHealthModel.Validate(relic) ?? RelicCardAttackModel.Validate(relic) ?? RelicUnitUpgradeTriggerModel.Validate(relic) ?? RelicSoloUnitUpgradeModel.Validate(relic) ?? RelicMagicPowerModel.Validate(relic) ?? RelicCardPlayMagicPowerModel.Validate(relic) ?? RelicCardDamageStatusModel.Validate(relic) ?? RelicCardPlayCorruptionModel.Validate(relic) ?? RelicCardPlayGoldOnExhaustModel.Validate(relic) ?? RelicCopyCardOnCardPlayModel.Validate(relic) ?? RelicMonsterSpellTargetingModel.Validate(relic) ?? RelicCheaperSpellUpgradeModel.Validate(relic) ?? RelicUnstableRebalanceModel.Validate(relic) ?? RelicCardDrawOnCardPlayModel.Validate(relic) ?? RelicCardPlayRoomCapacityModel.Validate(relic) ?? RelicRoomAttachmentReplicationModel.Validate(relic) ?? RelicSummonDamageModel.Validate(relic) ?? RelicFloorTransitionDamageModel.Validate(relic) ?? RelicSpawnStatusModel.Validate(relic) ?? RelicRoomEntryStatusModel.Validate(relic) ?? RelicCorruptionStatusModel.Validate(relic) ?? RelicCharacterTriggerModel.Validate(relic) ?? RelicStatusStackModel.Validate(relic) ?? RelicStatusMagnitudeModel.Validate(relic) ?? RelicStatusDecayModel.Validate(relic) ?? RelicForgePointModel.Validate(relic) ?? RelicMoonPhaseHealModel.Validate(relic) ?? RelicMoonPhaseStatusModel.Validate(relic) ?? RelicResourceModel.Validate(relic);
            relic.SetDetailValidation(error == null ? RelicValidationCache.Valid : new RelicValidationCache(error));
            return error;
        }

        internal static string? Validate(IReadOnlyList<CombatRelicState>? relics)
        {
            if (relics == null) return null; // Legacy captures retained their external-effect guard.
            int bothSidesCount = 0;
            int allSubtypesCount = 0;
            for (int i = 0; i < relics.Count; i++)
            {
                CombatRelicState item = relics[i];
                if (RelicBothSidesUnitsModel.Applies(item) && ++bothSidesCount > 1)
                    return "Duplicate original BothSidesUnitsAreStronger owner.";
                if (OriginalAllSubtypesModel.IsOwner(item)) allSubtypesCount++;
            }
            if (allSubtypesCount > 1)
                return "Duplicate original AllUnitsAllSubtypes owner.";
            for (int i = 0; i < relics.Count; i++)
            {
                CombatRelicState relic = relics[i];
                RelicValidationCache? self = relic.GetSelfValidation();
                if (ReferenceEquals(self, RelicValidationCache.Valid)) continue;
                if (self != null && !ReferenceEquals(self, RelicValidationCache.NeedsListCheck)) return self.Error;
                string? error = ValidateRelicEntry(relic, relics, self == null);
                if (error != null) return error;
            }
            return null;
        }

        private static string? ValidateRelicEntry(CombatRelicState relic, IReadOnlyList<CombatRelicState> relics, bool cacheSelf)
        {
            string? Fail(string message, bool sawListCheck)
            {
                if (cacheSelf)
                    relic.SetSelfValidation(sawListCheck ? RelicValidationCache.NeedsListCheck : new RelicValidationCache(message));
                return message;
            }
            {
                string? attackError = RelicStatusAttackModel.Validate(relic);
                if (attackError != null) return Fail(attackError, false);
                if (string.IsNullOrEmpty(relic.DataId) || string.IsNullOrEmpty(relic.AssetKey))
                    return Fail("Missing captured relic identity.", false);
                string? bothSidesError = RelicBothSidesUnitsModel.Validate(relic);
                if (bothSidesError != null) return Fail(bothSidesError, false);
                string? endCombatError = RelicEndCombatModel.Validate(relic);
                if (endCombatError != null) return Fail(endCombatError, false);
                bool sawListCheck = false;
                foreach (string effect in relic.EffectTypes)
                {
                    // This RegionRun owner builds the deck before combat. Card
                    // instances and any permanent starter upgrades are captured.
                    if (IsSoulSaviorStarterDeck(relic)) continue;
                    // BattleComplete and post-battle reward generation run after the combat terminal snapshot.
                    if (IsOriginalSilverPostBattleOwner(relic)) continue;
                    // The initial deck and active trial effects are already in the battle snapshot.
                    if (IsOriginalBattleSetupOwner(relic)) continue;
                    if (effect == StartingUnitDeckUpgradeModel.Effect && StartingUnitDeckUpgradeModel.IsOriginalOwner(relic)) continue;
                    if (effect == GoldRewardModel.MultiplierEffect && GoldRewardModel.IsOriginalMultiplier(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(owner => owner.DataId == relic.DataId) == 1) continue;
                    }
                    if (effect == OriginalAllSubtypesModel.Effect && OriginalAllSubtypesModel.IsOwner(relic) &&
                        relic.DisallowedInPlacementPhase == false) continue;
                    if (effect == RelicDeckPyreStatsModel.CardCopies && RelicDeckPyreStatsModel.IsOriginal(relic)) continue;
                    if (effect == RelicLateAttackModel.Effect) continue;
                    if (effect == RelicSpawnSilenceModel.Effect) continue;
                    if (effect == RelicFreezeHandUpgradeModel.Effect) continue;
                    if (effect == RelicRandomFreezeModel.Effect) continue;
                    if (effect == RelicRandomHandUpgradeModel.Effect) continue;
                    if (effect is RelicRandomizedWavesModel.Shuffle or RelicRandomizedWavesModel.ForceBonusEnemy &&
                        RelicRandomizedWavesModel.IsOriginal(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(RelicRandomizedWavesModel.IsOriginal) == 1) continue;
                    }
                    if (effect == CampaignPurgeGoldModel.CanioEffect && CampaignPurgeGoldModel.IsOriginalCombatNoOp(relic)) continue;
                    if (effect == RelicMoreTreasureUnitsModel.Effect && RelicMoreTreasureUnitsModel.IsOriginal(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(RelicMoreTreasureUnitsModel.IsOriginal) == 1) continue;
                    }
                    if (effect == RelicSkullCollectorsModel.Effect && RelicSkullCollectorsModel.IsOriginal(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(RelicSkullCollectorsModel.IsOriginal) == 1) continue;
                    }
                    if (effect == RelicSecondFloorEnemyOpeningModel.Effect && RelicSecondFloorEnemyOpeningModel.IsOriginal(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(RelicSecondFloorEnemyOpeningModel.IsOriginal) == 1) continue;
                    }
                    if (effect == AlwaysEmbeddedRoomsEffect && IsOriginalAlwaysEmbeddedRooms(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(IsOriginalAlwaysEmbeddedRooms) == 1) continue;
                    }
                    if (effect == EndlessEnemyBirthEffect && IsOriginalEndlessEnemyBirth(relic))
                    {
                        sawListCheck = true;
                        if (relics.Count(IsOriginalEndlessEnemyBirth) == 1) continue;
                    }
                    // Native IOverrideDraftRarityRelicEffect is consulted only by
                    // reward drafts. Its acquired deck is already in battle state.
                    if (effect == "RelicEffectOverrideCardDraftRarity") continue;
                    // These original draft and post-battle owners are consumed by
                    // the campaign after the captured combat terminal boundary.
                    if (IsOriginalAlliedDraftOwner(relic)) continue;
                    if (relic.EffectTypes.Count == 1 && relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
                        (effect, relic.DataId, relic.AssetKey) is
                            ("RelicEffectChangeNumCardsToApplyRandomDraftEnhancerTo", "9427e610-0c7b-4430-ab1f-c84049097168", "DrawOnCorruption") or
                            ("RelicEffectCopyRandomCardFromDeckEndOfBattle", "8ee399d2-4ee4-409d-af95-319bcd6accc4", "MothersRemnant1Relic")) continue;
                    // Sealed IAddStartingUpgradeToCardDrafts is called only
                    // by CardDraftScreen. Acquired permanent upgrades are
                    // already captured; battle branches never draft rewards.
                    if (effect == "RelicEffectAddStartingUpgradeToCardDrafts") continue;
                    // The sealed acquire effect changes Pyre HP/max HP before
                    // battle. Both values are already in the captured Pyre;
                    // it has no combat callback to replay in search branches.
                    if (effect == "RelicEffectModifyTowerMaxHealth") continue;
                    // Sealed IMerchantRelicEffect supplies a price multiplier only;
                    // it has no battle callbacks, including for CheaperMerchants.
                    if (effect == "RelicEffectModifyMerchantAllCosts") continue;
                    // This original Covenant purges/builds its deck only in
                    // ApplyStartOfRunRelicEffects. Special-character selection
                    // is already carried by the captured native spawn pattern.
                    if (relic.IsCovenant == true && relic.AssetKey == "Covenant01_StrongerEnemiesMoreCards" &&
                        effect is "RelicEffectPurgeStarterDeck" or "RelicEffectAddCardSetStartOfRun" or "RelicEffectEnableSpecialCharacters") continue;
                    // These sealed native IMerchantRelicEffect implementations
                    // expose merchant price data and have no combat callbacks.
                    if (TrueFinalBossCovenantModel.MerchantOnlyOwner(relic)) continue;
                    // This original Covenant only adds/upgrades starting cards.
                    // Their actual native state is captured before combat.
                    if (TrueFinalBossCovenantModel.StartupCardsOwner(relic)) continue;
                    // Reward-only draft additions and startup Pyre damage have
                    // already affected captured deck/health. NoRespite is read
                    // only for wave messages; native wave selection is captured.
                    if (TrueFinalBossCovenantModel.DraftOnlyOwner(relic) ||
                        TrueFinalBossCovenantModel.WaveMessageOwner(relic) ||
                        TrueFinalBossCovenantModel.StartingPyreOwner(relic)) continue;
                    // ICharacterGeneratingRelicEffect only supplies a tooltip
                    // character. The sealed native type has no combat hooks.
                    if (effect == "RelicEffectOnlyTooltips") continue;
                    // Native creation substitutions are resolved while capturing
                    // every queued/wave definition. Uncalibrated mappings add an
                    // external interaction there; no combat callbacks run here.
                    if (effect == "RelicEffectOnSpawnHeroSubstitution") continue;
                    // IModifyCardUpgradeSlotCountRelicEffect is consumed by
                    // BalanceData.GetUpgradeSlots, not combat callbacks. Its
                    // acquired card upgrades are already in the native input.
                    if (effect == "RelicEffectAddSpellUpgradeSlot" || effect == "RelicEffectAddUnitUpgradeSlot") continue;
                    // SoulHelper applies this marker's upgrade while attaching the soul.
                    // The battle model reads the resulting card modifiers.
                    if (effect == "RelicEffectCardUpgrade") continue;
                    // The random deck-upgrade effect only runs at run start or
                    // soul acquisition. Native card modifiers already include the results.
                    if (effect == "RelicEffectCardUpgradeRandomCardsInDeck") continue;
                    // IRelicEffectModifyTrialGoldRewards is consumed only by
                    // SaveManager.GetAdjustedGoldAmount for trial rewards.
                    // Acquired gold and permanent upgrades are already captured;
                    // the original effect has no battle callbacks.
                    if (effect == "RelicEffectModifyTrialGoldRewards") continue;
                    // These original effects adjust the cap on acquisition or removal.
                    // A battle decision uses the settled cap and amount from its native save.
                    if (effect == ModifyDragonsHoardCap && relic.EffectTypes.Count == 1 &&
                        relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false && (relic.DataId, relic.AssetKey) is
                        ("00a8f443-cdea-437a-98bf-0ebe0ead00b0", "ModifyDragonsHoardCap") or
                        ("c3f91e0e-629f-4d3f-b422-ce1653147293", "ModifyDragonsHoardCap_DH")) continue;
                    // RelicManager.ApplyPostBattleRelicRewards is the only
                    // consumer. This effect gathers rewards after combat;
                    // it neither runs battle callbacks nor grants them here.
                    // Keep checking every companion effect on the relic.
                    if (effect == "RelicEffectAddPostBattleReward") continue;
                    // These sealed effects only remember private Pyre damage
                    // during combat. Their trigger Test always returns false;
                    // resources change only in ApplyEndOfBattleRelicEffects.
                    // The separate campaign resource consumer models those
                    // rewards and their gate; keep checking companion effects.
                    if (effect is "RelicEffectModifyGoldEndOfBattle" or "RelicEffectModifyDragonsHoardEndOfBattle") continue;
                    if (effect == PreventMonsterDamage)
                    {
                        if (relic.DataId == PreventMonsterDamageOwnerId &&
                            relic.AssetKey == PreventMonsterDamageOwnerKey && relic.EffectTypes.Count == 1) continue;
                        return Fail("Missing or changed original monster damage prevention owner.", sawListCheck);
                    }
                    if (effect == RelicPersistentMonsterHealthModel.Effect)
                    {
                        if (RelicPersistentMonsterHealthModel.IsOriginal(relic)) continue;
                        return Fail("Missing or changed original persistent monster health owner.", sawListCheck);
                    }
                    if (effect == DisableRoomPreview)
                    {
                        // The runtime exports this setting on every captured battle decision.
                        if (relic.DataId == DisableRoomPreviewOwnerId && relic.AssetKey == DisableRoomPreviewOwnerKey &&
                            relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false && relic.EffectTypes.Count == 1) continue;
                        return Fail("Missing or changed original room preview setting owner.", sawListCheck);
                    }
                    if (effect == DeploymentSummonBlock)
                    {
                        if (IsOriginalDeploymentSummonBlock(relic)) continue;
                        return Fail("Missing or changed original deployment summon restriction owner.", sawListCheck);
                    }
                    if (effect == RelicHandAndEmberModel.SuppressDiscardEffect)
                    {
                        sawListCheck = true;
                        if (RelicHandAndEmberModel.OriginalHand(relic) && relics.Count(RelicHandAndEmberModel.OriginalHand) == 1) continue;
                        return Fail("Missing, changed or duplicate original hand discard mutator.", true);
                    }
                    // ChaosCost grants the draw-cost relic once at run start. Only the
                    // acquired relic participates in battle draws.
                    if (effect == RelicHandAndEmberModel.StartingRelicEffect && relic.DataId == RelicRandomDrawCostModel.ChaosCostId)
                    {
                        sawListCheck = true;
                        if (RelicRandomDrawCostModel.SupportsChaosCost(relics)) continue;
                        return Fail("Missing or changed ChaosCost mutator or its acquired draw-cost relic.", true);
                    }
                    if (effect == RelicHandAndEmberModel.SuppressBaseEnergyEffect ||
                        effect == RelicHandAndEmberModel.StartingRelicEffect && relic.DataId == RelicHandAndEmberModel.EmberOwnerId)
                    {
                        sawListCheck = true;
                        if (RelicHandAndEmberModel.OriginalEmber(relic) && RelicHandAndEmberModel.SupportsEnergyOwner(relics)) continue;
                        return Fail("Missing or changed original opening Ember mutator or its acquired relic.", true);
                    }
                    if (effect == BigMonstersEffect)
                    {
                        sawListCheck = true;
                        if (IsOriginalBigMonsters(relic) && relics.Count(IsOriginalBigMonsters) == 1) continue;
                        return Fail("Missing, changed or duplicate original BigMonsters owner.", true);
                    }
                    if (effect == LonelyRoomsEffect)
                    {
                        sawListCheck = true;
                        if (IsOriginalLonelyRooms(relic) && relics.Count(IsOriginalLonelyRooms) == 1) continue;
                        return Fail("Missing, changed or duplicate original LonelyRooms owner.", true);
                    }
                    if (effect == RelicPercentageStatModel.UnhealedEffect)
                    {
                        sawListCheck = true;
                        if (RelicPercentageStatModel.IsOriginalUnhealed(relic) &&
                            relics.Count(RelicPercentageStatModel.IsOriginalUnhealed) == 1) continue;
                        return Fail("Missing, changed or duplicate original unhealed percentage health owner.", true);
                    }
                    if (effect == RelicShuffleUnitsModel.Effect)
                    {
                        sawListCheck = true;
                        if (RelicShuffleUnitsModel.IsOriginal(relic) && relics.Count(RelicShuffleUnitsModel.IsOriginal) == 1) continue;
                        return Fail("Missing, changed or duplicate original ShuffleUnits owner.", true);
                    }
                    if (effect == RelicSpellDamageMoveModel.Effect)
                    {
                        sawListCheck = true;
                        if (RelicSpellDamageMoveModel.IsOriginal(relic) && relics.Count(RelicSpellDamageMoveModel.IsOriginal) == 1)
                            continue;
                        return Fail("Missing, changed or duplicate original spell-damage move owner.", true);
                    }
                    if (effect == RelicPyreAbilityCooldownModel.Effect)
                    {
                        if (RelicPyreAbilityCooldownModel.IsOriginal(relic)) continue;
                        return Fail("Missing or changed original Pyre ability cooldown owner.", sawListCheck);
                    }
                    if (effect is RelicRandomSpellTargetsModel.Effect or RelicRandomSpellTargetsModel.DisableUndo)
                    {
                        if (RelicRandomSpellTargetsModel.IsOriginal(relic)) continue;
                        return Fail("Missing or changed original random spell targeting owner.", sawListCheck);
                    }
                    if (effect == ModifyCardHealingPower || effect == Null ||
                        effect == ChanceToDestroySelf || effect == BalatroBananaShake ||
                        effect == RelicSpawnStatusModel.FirstSpawnEffect) continue;
                    if (effect != RelicPercentageStatModel.Effect && effect != AbilityIncant && effect != ModifyTriggerCount && effect != AddStatusOnSpawn && effect != AddStatusPerDevotionOnSpawn && effect != RemoveStatusOnSpawn && effect != AddStatusOnTeamSpawn && effect != AddStatusOnRoomEntry && effect != AddStatusOnUnitMovedUpDown && effect != AddStatusOnCorruption && effect != ChanceAddEffectAfterSpawn && effect != AddTempUpgrade && effect != ModifyTrait && effect != ModifyCardCostIfNoUpgrades && effect != AddTempUpgradeToHandCardsIfCheaper && effect != ModifyForgeUpgrade && effect != ModifyCardTypeCost && effect != ModifyFirstCardCostPerPile && effect != ModifyCardHealth && effect != ModifyCardHealthPerRarityType && effect != ModifyCharacterMaxHealthPerRarityType && effect != ModifyCharacterMaxHealthPerRarityTypeTrigger && effect != ModifyCardAttack && effect != ModifyAttackByStatus && effect != AddRemoveTempUpgradeOnUnitTrigger && effect != AddTempSoloUnitUpgradeStartOfTurn && effect != AddCardsNull && effect != ModifyCardMagicalPower && effect != ModifyCardMagicPowerOnCardPlayed && effect != AddStatusEffectOnDamage && effect != CardDrawOnCardPlay && effect != CopyCardOnCardPlay && effect != MonsterSpellTargeting && effect != ModifyRoomCapacityOnCardPlay && effect != ModifyCorruptionOnCardPlayed && effect != FirstRoomCardOnAllFloors && effect != RelicStartCombatAttachmentModel.Effect && effect != RelicShowtimeModel.Effect && effect != AddTrigger && effect != AddEffectOnStatusAdded && effect != AddStatusOnApplied && effect != AddStatusOnOtherStatusRemoved && effect != RelicStatusStackModel.MultiplierEffect && effect != ModifyStatusMagnitude && effect != RebalanceValor && effect != PreventStatusDecay && effect != EnergyAndCardDrawOnUnitSpawned && effect != ApplyCardUpgradeToHandEndOfTurnOnMoon && effect != RelicSoloUnitUpgradeModel.FrontRoomEffect && effect != ModifyCharacterAttackDamage && effect != ModifyCharacterMaxHealth && effect != AllDamageIsPiercing && effect != AdditionalForgePoints && effect != HealOnMoonPhase && effect != DamageOnMonsterSummoned && effect != DamageEnemyOnAscend && effect != DamageEnemyOnDescend && effect != RelicUnstableRebalanceModel.Effect && effect != RelicExpensiveCardUpgradeModel.Effect && !RelicResourceModel.IsEffect(effect))
                        return Fail("Unmodeled relic effect " + effect + " on " + relic.AssetKey + ".", sawListCheck);
                }
                string? error = ValidateDetailsCached(relic);
                if (error != null) return Fail(error, sawListCheck);
                if (cacheSelf)
                    relic.SetSelfValidation(sawListCheck ? RelicValidationCache.NeedsListCheck : RelicValidationCache.Valid);
            }
            return null;
        }

    }
}
