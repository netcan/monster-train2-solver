using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    // Raw save/balance/definition inputs. Live energy, HP and pending draws stay
    // in their existing runtime ledgers; these values never reapply acquisitions.
    public sealed class BattleResourceState
    {
        public int BaseEnergy { get; }
        public int DeploymentExtraEnergy { get; }
        public int BaseDraw { get; }
        public int MaxEnergy { get; }
        public int MaxHandSize { get; }
        public string PyreDataId { get; }
        public int PyreBaseAttack { get; }
        public int BasePyreMaxHealth { get; }
        public int PyrePersistentDamage { get; }
        public int PyreModifiedBaseAttack { get; }
        public IReadOnlyList<int> UpgradeAttack { get; }
        public IReadOnlyList<int> UpgradeHealth { get; }
        public IReadOnlyList<string> MutatorIds { get; }
        public float GoldRewardMultiplier { get; }
        public int? BaseFloorCapacity { get; }
        public int? DragonsHoardCap { get; }
        public bool? TowerHealingDisabled { get; }
        public int VisibleDeckCount { get; }
        public int? CorruptionPerCorruptTrait { get; }
        public bool? OpeningCapacitySettled { get; }
        public bool? OpeningPyreDamageSettled { get; }
        public bool ShouldSerializeOpeningPyreDamageSettled() => OpeningPyreDamageSettled.HasValue;
        public StartingUnitDeckUpgradeState? Dominion { get; }
        public bool ShouldSerializeDominion() => Dominion != null;
        public StartingUnitDeckUpgradeState? Savagery { get; }
        public bool ShouldSerializeSavagery() => Savagery != null;
        public BattleResourceState(int baseEnergy, int deploymentExtraEnergy, int baseDraw, int maxEnergy, int maxHandSize,
            string pyreDataId, int pyreBaseAttack, int basePyreMaxHealth, int pyrePersistentDamage, int pyreModifiedBaseAttack,
            IReadOnlyList<int> upgradeAttack, IReadOnlyList<int> upgradeHealth, IReadOnlyList<string> mutatorIds,
            float goldRewardMultiplier = 1f, int? baseFloorCapacity = null, int? dragonsHoardCap = null,
            bool? towerHealingDisabled = null, int visibleDeckCount = 0, int? corruptionPerCorruptTrait = null,
            bool? openingCapacitySettled = null, bool? openingPyreDamageSettled = null,
            StartingUnitDeckUpgradeState? dominion = null, StartingUnitDeckUpgradeState? savagery = null)
        {
            BaseEnergy = baseEnergy; DeploymentExtraEnergy = deploymentExtraEnergy; BaseDraw = baseDraw;
            MaxEnergy = maxEnergy; MaxHandSize = maxHandSize; PyreDataId = pyreDataId; PyreBaseAttack = pyreBaseAttack;
            BasePyreMaxHealth = basePyreMaxHealth; PyrePersistentDamage = pyrePersistentDamage;
            PyreModifiedBaseAttack = pyreModifiedBaseAttack;
            GoldRewardMultiplier = goldRewardMultiplier;
            BaseFloorCapacity = baseFloorCapacity;
            DragonsHoardCap = dragonsHoardCap;
            TowerHealingDisabled = towerHealingDisabled;
            VisibleDeckCount = visibleDeckCount;
            CorruptionPerCorruptTrait = corruptionPerCorruptTrait;
            OpeningCapacitySettled = openingCapacitySettled;
            OpeningPyreDamageSettled = openingPyreDamageSettled;
            Dominion = dominion;
            Savagery = savagery;
            UpgradeAttack = Array.AsReadOnly(upgradeAttack.ToArray()); UpgradeHealth = Array.AsReadOnly(upgradeHealth.ToArray());
            MutatorIds = Array.AsReadOnly(mutatorIds.ToArray());
        }
        internal BattleResourceState WithPyreModifiedBaseAttack(int value) => new(BaseEnergy, DeploymentExtraEnergy,
            BaseDraw, MaxEnergy, MaxHandSize, PyreDataId, PyreBaseAttack, BasePyreMaxHealth, PyrePersistentDamage,
            value, UpgradeAttack, UpgradeHealth, MutatorIds, GoldRewardMultiplier, BaseFloorCapacity, DragonsHoardCap,
            TowerHealingDisabled, VisibleDeckCount, CorruptionPerCorruptTrait, OpeningCapacitySettled, OpeningPyreDamageSettled, Dominion, Savagery);
        internal BattleResourceState WithVisibleDeckCount(int value) => new(BaseEnergy, DeploymentExtraEnergy,
            BaseDraw, MaxEnergy, MaxHandSize, PyreDataId, PyreBaseAttack, BasePyreMaxHealth, PyrePersistentDamage,
            PyreModifiedBaseAttack, UpgradeAttack, UpgradeHealth, MutatorIds, GoldRewardMultiplier, BaseFloorCapacity,
            DragonsHoardCap, TowerHealingDisabled, value, CorruptionPerCorruptTrait, OpeningCapacitySettled, OpeningPyreDamageSettled, Dominion, Savagery);
        internal BattleResourceState WithBasePyreMaxHealth(int value) => new(BaseEnergy, DeploymentExtraEnergy,
            BaseDraw, MaxEnergy, MaxHandSize, PyreDataId, PyreBaseAttack, value, PyrePersistentDamage,
            PyreModifiedBaseAttack, UpgradeAttack, UpgradeHealth, MutatorIds, GoldRewardMultiplier, BaseFloorCapacity,
            DragonsHoardCap, TowerHealingDisabled, VisibleDeckCount, CorruptionPerCorruptTrait, OpeningCapacitySettled, OpeningPyreDamageSettled, Dominion, Savagery);
        internal BattleResourceState WithDominion(StartingUnitDeckUpgradeState value) => new(BaseEnergy, DeploymentExtraEnergy,
            BaseDraw, MaxEnergy, MaxHandSize, PyreDataId, PyreBaseAttack, BasePyreMaxHealth, PyrePersistentDamage,
            PyreModifiedBaseAttack, UpgradeAttack, UpgradeHealth, MutatorIds, GoldRewardMultiplier, BaseFloorCapacity,
            DragonsHoardCap, TowerHealingDisabled, VisibleDeckCount, CorruptionPerCorruptTrait, OpeningCapacitySettled,
            OpeningPyreDamageSettled, value, Savagery);
    }

    public sealed class RelicPileStartTurnRule
    {
        public string Pile { get; }
        public int Threshold { get; }
        public bool ApplyAllRooms { get; }
        public CardActionEffect Effect { get; }
        public IReadOnlyList<string> ExternalInteractions { get; }
        public RelicPileStartTurnRule(string pile, int threshold, bool applyAllRooms, CardActionEffect effect,
            IReadOnlyList<string>? externalInteractions = null)
        {
            Pile = pile; Threshold = threshold; ApplyAllRooms = applyAllRooms; Effect = effect;
            ExternalInteractions = Array.AsReadOnly((externalInteractions ?? Array.Empty<string>()).ToArray());
        }
    }

    public sealed class RelicStartTurnHealRule
    {
        public int EffectIndex { get; }
        public int MaxTurns { get; }
        public int Behavior { get; }
        public float HealingAmount { get; }
        public string SourceTeam { get; }
        public string TargetMode { get; }
        public string? RequiredSubtype { get; }
        public int ConditionCount { get; }
        public RelicStartTurnHealRule(int effectIndex, int maxTurns, int behavior, float healingAmount,
            string sourceTeam, string targetMode, string? requiredSubtype, int conditionCount)
        {
            EffectIndex = effectIndex; MaxTurns = maxTurns; Behavior = behavior; HealingAmount = healingAmount;
            SourceTeam = sourceTeam; TargetMode = targetMode; RequiredSubtype = requiredSubtype;
            ConditionCount = conditionCount;
        }
    }

    public sealed class RelicStartTurnEffectTriggerMetadata
    {
        public string Kind { get; }
        public bool Once { get; }
        public bool IgnoreSilence { get; }
        public bool OnlyIfEquipped { get; }
        public IReadOnlyList<CardActionEffect> Effects { get; }
        public RelicStartTurnEffectTriggerMetadata(string kind, bool once, bool ignoreSilence,
            bool onlyIfEquipped, IReadOnlyList<CardActionEffect> effects)
        {
            Kind = kind; Once = once; IgnoreSilence = ignoreSilence; OnlyIfEquipped = onlyIfEquipped;
            Effects = Array.AsReadOnly(effects.ToArray());
        }
    }

    public sealed class RelicStartTurnRoomEffectRule
    {
        public int EffectIndex { get; }
        public int Mode { get; }
        public int ParamMaxInt { get; }
        public float ParamFloat { get; }
        public bool ParamBool { get; }
        public bool ParamBool2 { get; }
        public bool ParamBool3 { get; }
        public bool ParamBool4 { get; }
        public CardActionEffect Action { get; }
        public IReadOnlyList<string> ExternalInteractions { get; }
        public bool UseStatusStackMultiplier { get; }
        public bool UseHealthMissingStackMultiplier { get; }
        public bool UseMagicPowerMultiplier { get; }
        public bool IgnoreDualism { get; }
        public IReadOnlyList<RelicStartTurnEffectTriggerMetadata> TriggerMetadata { get; }
        public RelicStartTurnRoomEffectRule(int effectIndex, int mode, int paramMaxInt, float paramFloat,
            bool paramBool, bool paramBool2, bool paramBool3, bool paramBool4, CardActionEffect action,
            IReadOnlyList<string> externalInteractions, bool useStatusStackMultiplier,
            bool useHealthMissingStackMultiplier, bool useMagicPowerMultiplier, bool ignoreDualism,
            IReadOnlyList<RelicStartTurnEffectTriggerMetadata> triggerMetadata)
        {
            EffectIndex = effectIndex; Mode = mode; ParamMaxInt = paramMaxInt; ParamFloat = paramFloat;
            ParamBool = paramBool; ParamBool2 = paramBool2; ParamBool3 = paramBool3; ParamBool4 = paramBool4;
            Action = action; ExternalInteractions = Array.AsReadOnly(externalInteractions.ToArray());
            UseStatusStackMultiplier = useStatusStackMultiplier;
            UseHealthMissingStackMultiplier = useHealthMissingStackMultiplier;
            UseMagicPowerMultiplier = useMagicPowerMultiplier; IgnoreDualism = ignoreDualism;
            TriggerMetadata = Array.AsReadOnly(triggerMetadata.ToArray());
        }
    }

    public sealed class RelicResourceEffect
    {
        public int EffectIndex { get; }
        public string Type { get; }
        public int ParamInt { get; }
        public int ParamInt2 { get; }
        public int ParamMinInt { get; }
        public int Amount { get; private set; }
        public bool CanApplyInPreviewMode { get; }
        public string? RequiredMutatorId { get; }
        public IReadOnlyList<RelicConditionState> Conditions { get; }
        public float? DrawValue { get; private set; }
        public int? DrawMutationOrder { get; }
        public float? CapacityValue { get; }
        public int? CapacityMutationOrder { get; }
        public float ParamFloat { get; }
        public CardGenerationRule? CardGeneration { get; }
        public RelicUnitResourceRule? UnitTrigger { get; }
        public RelicOpeningDrawRule? OpeningDraw { get; }
        public RelicPileStartTurnRule? PileStartTurn { get; }
        public RelicMoonPhaseStatusRule? MoonPhaseStatus { get; }
        public RelicStartTurnHealRule? StartTurnHeal { get; }
        public RelicStartTurnRoomEffectRule? StartTurnRoomEffect { get; }
        public RelicCardPlayDamageRule? CardPlayDamage { get; }
        public RelicFriendlyTriggerDamageRule? UnitDamage { get; }
        public RelicMooncycleRoomEffectRule? MooncycleRoomEffect { get; }
        public RelicRandomDrawCostRule? RandomDrawCost { get; }
        public RelicSuppressExhaustRule? SuppressExhaust { get; }
        public RelicEndTurnHealthRule? EndTurnHealth { get; }
        public RelicCardTypeSequenceRule? CardTypeSequence { get; }
        public RelicPactDrawRule? PactDraw { get; private set; }
        public bool ShouldSerializePactDraw() => PactDraw != null;
        public RelicUnitSpawnEffectRule? UnitSpawnEffect { get; }
        public RelicDeathEffectRule? DeathEffect { get; }
        public RelicOpeningSpawnRule? OpeningSpawn { get; }
        public RelicOpeningDeckSpawnRule? DeckSpawn { get; }
        public RelicDrawAndEnergyRule? DrawAndEnergy { get; }
        public RelicPileSpawnUpgradeRule? PileSpawnUpgrade { get; }
        public RelicSpawnStatusScalingRule? SpawnStatusScaling { get; }
        public RelicTurnEnergyRule? TurnEnergy { get; private set; }
        public RelicHandTraitRule? HandTrait { get; }
        public bool ShouldSerializeHandTrait() => HandTrait != null;
        public RelicUnitSpawnCountRule? UnitSpawnCount { get; }
        public bool ShouldSerializeUnitSpawnCount() => UnitSpawnCount != null;
        public IReadOnlyList<int>? GoldMagicPowerCards { get; private set; }
        public int? LastKnownDeckCount { get; private set; }
        public bool ShouldSerializeGoldMagicPowerCards() => GoldMagicPowerCards != null;
        public bool ShouldSerializeLastKnownDeckCount() => LastKnownDeckCount.HasValue;
        internal RelicResourceEffect WithLastKnownDeckCount(int count)
        {
            var copy = (RelicResourceEffect)MemberwiseClone();
            copy.LastKnownDeckCount = count;
            return copy;
        }
        internal RelicResourceEffect WithGoldMagicPowerCards(IEnumerable<int> cards)
        {
            var copy = (RelicResourceEffect)MemberwiseClone();
            copy.GoldMagicPowerCards = Array.AsReadOnly(cards.OrderBy(id => id).ToArray());
            return copy;
        }
        internal RelicResourceEffect WithTurnEnergy(RelicTurnEnergyRule rule)
        { var copy = (RelicResourceEffect)MemberwiseClone(); copy.TurnEnergy = rule; return copy; }
        internal RelicResourceEffect WithPactDraw(RelicPactDrawRule rule)
        { var copy = (RelicResourceEffect)MemberwiseClone(); copy.PactDraw = rule; return copy; }
        internal RelicResourceEffect WithDrawMutation(int amount)
        { var copy = (RelicResourceEffect)MemberwiseClone(); copy.Amount = amount; copy.DrawValue = amount; return copy; }
        public RelicResourceEffect(int effectIndex, string type, int paramInt, int paramInt2, int amount,
            bool canApplyInPreviewMode, string? requiredMutatorId = null, IReadOnlyList<RelicConditionState>? conditions = null,
            float? drawValue = null, int? drawMutationOrder = null,
            float? capacityValue = null, int? capacityMutationOrder = null, int paramMinInt = 0, float paramFloat = 0,
            CardGenerationRule? cardGeneration = null, RelicUnitResourceRule? unitTrigger = null,
            RelicOpeningDrawRule? openingDraw = null, RelicPileStartTurnRule? pileStartTurn = null,
            RelicMoonPhaseStatusRule? moonPhaseStatus = null, RelicStartTurnHealRule? startTurnHeal = null,
            RelicStartTurnRoomEffectRule? startTurnRoomEffect = null, RelicCardPlayDamageRule? cardPlayDamage = null,
            RelicFriendlyTriggerDamageRule? unitDamage = null, RelicMooncycleRoomEffectRule? mooncycleRoomEffect = null,
            RelicRandomDrawCostRule? randomDrawCost = null, RelicSuppressExhaustRule? suppressExhaust = null,
            RelicEndTurnHealthRule? endTurnHealth = null, RelicCardTypeSequenceRule? cardTypeSequence = null,
            RelicUnitSpawnEffectRule? unitSpawnEffect = null, RelicDeathEffectRule? deathEffect = null,
            RelicOpeningSpawnRule? openingSpawn = null, RelicOpeningDeckSpawnRule? deckSpawn = null,
            RelicDrawAndEnergyRule? drawAndEnergy = null, RelicPileSpawnUpgradeRule? pileSpawnUpgrade = null,
            RelicSpawnStatusScalingRule? spawnStatusScaling = null, RelicTurnEnergyRule? turnEnergy = null,
            IReadOnlyList<int>? goldMagicPowerCards = null, int? lastKnownDeckCount = null, RelicHandTraitRule? handTrait = null,
            RelicUnitSpawnCountRule? unitSpawnCount = null, RelicPactDrawRule? pactDraw = null)
        {
            EffectIndex = effectIndex; Type = type; ParamInt = paramInt; ParamInt2 = paramInt2; Amount = amount;
            ParamMinInt = paramMinInt;
            ParamFloat = paramFloat;
            CardGeneration = cardGeneration;
            UnitTrigger = unitTrigger;
            OpeningDraw = openingDraw;
            PileStartTurn = pileStartTurn;
            MoonPhaseStatus = moonPhaseStatus;
            StartTurnHeal = startTurnHeal;
            StartTurnRoomEffect = startTurnRoomEffect;
            CardPlayDamage = cardPlayDamage;
            UnitDamage = unitDamage;
            MooncycleRoomEffect = mooncycleRoomEffect;
            RandomDrawCost = randomDrawCost;
            SuppressExhaust = suppressExhaust;
            EndTurnHealth = endTurnHealth;
            CardTypeSequence = cardTypeSequence;
            PactDraw = pactDraw;
            UnitSpawnEffect = unitSpawnEffect;
            DeathEffect = deathEffect;
            OpeningSpawn = openingSpawn;
            DeckSpawn = deckSpawn;
            DrawAndEnergy = drawAndEnergy;
            PileSpawnUpgrade = pileSpawnUpgrade; SpawnStatusScaling = spawnStatusScaling; TurnEnergy = turnEnergy;
            GoldMagicPowerCards = goldMagicPowerCards == null ? null : Array.AsReadOnly(goldMagicPowerCards.OrderBy(id => id).ToArray());
            CanApplyInPreviewMode = canApplyInPreviewMode; RequiredMutatorId = requiredMutatorId;
            Conditions = Array.AsReadOnly((conditions ?? Array.Empty<RelicConditionState>()).ToArray());
            LastKnownDeckCount = lastKnownDeckCount;
            HandTrait = handTrait;
            UnitSpawnCount = unitSpawnCount;
            DrawValue = drawValue; DrawMutationOrder = drawMutationOrder;
            CapacityValue = capacityValue; CapacityMutationOrder = capacityMutationOrder;
        }
        internal RelicResourceEffect WithConditions(IReadOnlyList<RelicConditionState> conditions) =>
            new RelicResourceEffect(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode,
                RequiredMutatorId, conditions, DrawValue, DrawMutationOrder, CapacityValue, CapacityMutationOrder, ParamMinInt, ParamFloat, CardGeneration, UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal, StartTurnRoomEffect, CardPlayDamage, UnitDamage, MooncycleRoomEffect, RandomDrawCost, SuppressExhaust, EndTurnHealth, CardTypeSequence, UnitSpawnEffect, DeathEffect, OpeningSpawn, DeckSpawn, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
        internal RelicResourceEffect WithDrawValue(float value) =>
            new RelicResourceEffect(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode,
                RequiredMutatorId, Conditions, value, DrawMutationOrder, CapacityValue, CapacityMutationOrder, ParamMinInt, ParamFloat, CardGeneration, UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal, StartTurnRoomEffect, CardPlayDamage, UnitDamage, MooncycleRoomEffect, RandomDrawCost, SuppressExhaust, EndTurnHealth, CardTypeSequence, UnitSpawnEffect, DeathEffect, OpeningSpawn, DeckSpawn, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
        internal RelicResourceEffect WithCardGeneration(CardGenerationRule generation) =>
            new RelicResourceEffect(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode,
                RequiredMutatorId, Conditions, DrawValue, DrawMutationOrder, CapacityValue, CapacityMutationOrder,
                ParamMinInt, ParamFloat, generation, UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal, StartTurnRoomEffect, CardPlayDamage, UnitDamage, MooncycleRoomEffect, RandomDrawCost, SuppressExhaust, EndTurnHealth, CardTypeSequence, UnitSpawnEffect, DeathEffect, OpeningSpawn, DeckSpawn, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
        internal RelicResourceEffect WithSuppressExhaust(RelicSuppressExhaustRule rule) =>
            new RelicResourceEffect(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode,
                RequiredMutatorId, Conditions, DrawValue, DrawMutationOrder, CapacityValue, CapacityMutationOrder,
                ParamMinInt, ParamFloat, CardGeneration, UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal,
                StartTurnRoomEffect, CardPlayDamage, UnitDamage, MooncycleRoomEffect, RandomDrawCost, rule, EndTurnHealth, CardTypeSequence, UnitSpawnEffect, DeathEffect, OpeningSpawn, DeckSpawn, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
        internal RelicResourceEffect WithCardTypeSequence(RelicCardTypeSequenceRule rule) =>
            new RelicResourceEffect(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode,
                RequiredMutatorId, Conditions, DrawValue, DrawMutationOrder, CapacityValue, CapacityMutationOrder, ParamMinInt, ParamFloat,
                CardGeneration, UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal, StartTurnRoomEffect,
                CardPlayDamage, UnitDamage, MooncycleRoomEffect, RandomDrawCost, SuppressExhaust, EndTurnHealth, rule, UnitSpawnEffect, DeathEffect, OpeningSpawn, DeckSpawn, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
        internal RelicResourceEffect WithDeckSpawn(RelicOpeningDeckSpawnRule rule) =>
            new(EffectIndex, Type, ParamInt, ParamInt2, Amount, CanApplyInPreviewMode, RequiredMutatorId, Conditions,
                DrawValue, DrawMutationOrder, CapacityValue, CapacityMutationOrder, ParamMinInt, ParamFloat, CardGeneration,
                UnitTrigger, OpeningDraw, PileStartTurn, MoonPhaseStatus, StartTurnHeal, StartTurnRoomEffect, CardPlayDamage,
                UnitDamage, MooncycleRoomEffect, RandomDrawCost, SuppressExhaust, EndTurnHealth, CardTypeSequence,
                UnitSpawnEffect, DeathEffect, OpeningSpawn, rule, DrawAndEnergy, PileSpawnUpgrade, SpawnStatusScaling, TurnEnergy, GoldMagicPowerCards, LastKnownDeckCount, HandTrait, UnitSpawnCount, PactDraw);
    }

    public sealed class RelicResourceEvent
    {
        public string RelicId { get; }
        public int EffectIndex { get; }
        public int Before { get; }
        public int After { get; }
        public bool Notified { get; }
        internal RelicResourceEvent(string relicId, int effectIndex, int before, int after, bool notified)
        { RelicId = relicId; EffectIndex = effectIndex; Before = before; After = after; Notified = notified; }
    }

    public sealed class RelicResourceResult
    {
        public CombatContext? Context { get; }
        public int Value { get; }
        public IReadOnlyList<RelicResourceEvent> Events { get; }
        public string? UnsupportedReason { get; }
        public bool Supported => Context != null;
        internal RelicResourceResult(CombatContext? context, int value, string? error = null,
            IReadOnlyList<RelicResourceEvent>? events = null)
        { Context = context; Value = value; UnsupportedReason = error; Events = Array.AsReadOnly((events ?? Array.Empty<RelicResourceEvent>()).ToArray()); }
    }

    public sealed class RelicPyreResourceResult
    {
        public CombatContext? Context { get; }
        public int Attack { get; }
        public int Health { get; }
        public int MaxHealth { get; }
        public string? UnsupportedReason { get; }
        public bool Supported => Context != null;
        internal RelicPyreResourceResult(CombatContext? context, int attack, int health, int maxHealth, string? error = null)
        { Context = context; Attack = attack; Health = health; MaxHealth = maxHealth; UnsupportedReason = error; }
    }

    public static partial class RelicResourceModel
    {
        public const string Energy = "RelicEffectModifyEnergy";
        public const string DeploymentEnergy = "RelicEffectModifyEnergyDuringDeployment";
        public const string StartCombatEnergy = "RelicEffectModifyEnergyStartOfCombat";
        public const string StartCombatHoard = "RelicEffectModifyDragonsHoardStartOfCombat";
        public const string Draw = "RelicEffectChangeStartingHandSize";
        internal const string PurgeCountDraw = "RelicEffectPurgeCardsUntilDeckLimitMet";
        public const string PyreAttack = "RelicEffectIncreasePyreAttack";
        public const string PyreHealth = "RelicEffectIncreasePyreHealth";
        public const string PayCardCostWithPyreHealth = "RelicEffectPayCardCostWithPyreHealth";
        public const string FloorCapacity = "RelicEffectChangeFloorCapacity";
        public const string MoonPhaseEnergy = "RelicEffectModifyEnergyOnMoonPhase";
        public const string MoonPhaseStatus = RelicMoonPhaseStatusModel.Effect;
        public const string EnergyOnCardEarlyDiscard = "RelicEffectEnergyOnCardEarlyDiscard";
        public const string GoldOnExhaust = RelicCardPlayGoldOnExhaustModel.Effect;
        public const string EnergyOnCorruptRestrictedPlayed = "RelicEffectEnergyOnCorruptRestrictedPlayed";
        public const string CorruptionOnCorruptRestrictedPlayed = "RelicEffectCorruptionOnCorruptRestrictedPlayed";
        public const string AdditionalSmeltEmber = "RelicEffectAdditionalSmeltEmber";
        public const string AdjustMixAmount = "RelicEffectAdjustMixAmount";
        public const string ConserveEnergyEndOfTurn = "RelicEffectConserveEnergyEndOfTurn";
        public const string PermanentPyreAttackAdjustment = "CardEffectPermanentlyAdjustPyreAttack";
        public const string PileStartTurn = "RelicEffectAddEffectPerPileStartOfTurn";
        public const string StartTurnHeal = RelicStartTurnHealModel.Effect;
        public const string StartTurnRoomEffect = RelicStartTurnStatusModel.Effect;
        public const string PostOpeningDiscardReplacement = RelicJudgesScalesModel.Effect;
        public static bool IsEffect(string type) => type == Energy || type == DeploymentEnergy || type == StartCombatEnergy || type == StartCombatHoard || type == Draw || type == PurgeCountDraw ||
            type == PyreAttack || type == RelicBothSidesUnitsModel.PyreEffect || type == PyreHealth || type == ExtraPyreDamage || type == GoldOnPyreDamage || type == RelicPileSpawnUpgradeModel.Effect || type == RelicSpawnStatusScalingModel.Effect || type == PayCardCostWithPyreHealth || type == FloorCapacity || type == MoonPhaseEnergy || type == MoonPhaseStatus || type == RelicDamagedFloorEnergyModel.Effect || RelicTurnEnergyModel.IsEffect(type) || type == RelicEntropyDrawModel.Effect ||
            type == EnergyOnCardEarlyDiscard || type == RelicEndCombatModel.GrosMichelDestroy || type == RelicPyreResurrectionModel.Effect || type == RelicDecayDeathModel.Effect ||
            type == GoldOnExhaust || type == RelicOpeningSpawnModel.Effect || type == RelicAfterDrawSpawnModel.Effect || type == RelicOpeningDeckSpawnModel.Effect || type == RelicCorruptedAngelsModel.Effect ||
            type == EnergyOnCorruptRestrictedPlayed || type == CorruptionOnCorruptRestrictedPlayed ||
            type == AdditionalSmeltEmber || type == AdjustMixAmount || type == ConserveEnergyEndOfTurn || type == ConserveForgePoints ||
            type == RelicCardGenerationModel.AfterDraw || type == RelicCardGenerationModel.StartOfBattle ||
            type == RelicCardGenerationModel.PrecachedPlayerClan ||
            type == RelicCardGenerationModel.ChampionCardAfterDraw || type == RelicHoldoverGrantModel.Effect ||
            type == RelicTurnDrawModel.FullHealth || type == RelicRelentlessDrawModel.Effect || type == RelicTurnDrawModel.Opening || type == RelicDeckTurnDrawModel.Effect || type == RelicOccupiedFloorDrawModel.Effect ||
            type == RelicCardPlayDamageModel.Effect || type == RelicConsumeDamageModel.Effect || RelicFriendlyTriggerDamageModel.IsEffect(type) || type == RelicHealDamageModel.Effect || type == RelicUnitSpawnEffectModel.Effect ||
            RelicUnitResourceModel.IsEffect(type) || RelicCardDrawOnHealModel.IsEffect(type) || type == RelicDevotionOnDamageModel.Effect || type == RelicRandomDrawCostModel.Effect || type == RelicSuppressExhaustModel.Effect || type == RelicEndTurnHealthModel.Effect || type == RelicCardTypeSequenceModel.Effect || type == RelicPactDrawModel.Effect ||
            RelicUnitTriggerCardGenerationModel.IsEffect(type) || type == RelicAscensionHealModel.Effect ||
            RelicOpeningDrawModel.IsEffect(type) || IsOpeningCorruption(type) || type == PileStartTurn || type == StartTurnHeal ||
            type == StartTurnRoomEffect || type == PostOpeningDiscardReplacement || type == RelicSingleFloorCapacityModel.Effect ||
            RelicOpeningCapacityModel.IsEffect(type) || type == RelicGoldMagicPowerModel.Effect || type == RelicTurnEndBumpModel.Effect || type == RelicOpeningPyreDamageModel.Effect || type == RelicMooncycleRoomEffectModel.Effect || type == RelicDeckPyreStatsModel.Effect || type == RelicUnitSpawnCountModel.Effect;

        internal static string? Validate(CombatRelicState relic)
        {
            if (ReferenceEquals(relic.GetDetailValidation(), RelicValidationCache.Valid)) return null;
            int[] indices = relic.EffectTypes.Select((type, index) => new { type, index }).Where(item => IsEffect(item.type))
                .Select(item => item.index).ToArray();
            var rules = relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>();
            if (!indices.SequenceEqual(rules.Select(rule => rule.EffectIndex)))
                return "Missing or unordered relic resource definitions on " + relic.AssetKey + ".";
            string? earlyDiscardError = RelicEarlyDiscardEnergyModel.Validate(relic);
            if (earlyDiscardError != null) return earlyDiscardError;
            foreach (RelicResourceEffect rule in rules)
            {
                if (rule.Type != relic.EffectTypes[rule.EffectIndex]) return "Relic resource runtime type differs from its effect index.";
                if (rule.Type == RelicAscensionHealModel.Effect && RelicAscensionHealModel.Validate(relic, rule) is string ascendError)
                    return ascendError;
                if (rule.Type == RelicUnitSpawnCountModel.Effect)
                {
                    string? spawnCountError = RelicUnitSpawnCountModel.Validate(relic, rule);
                    if (spawnCountError != null) return spawnCountError;
                }
                else if (rule.UnitSpawnCount != null) return "Unexpected unit spawn-count payload on another effect.";
                if (rule.Type == RelicDeckPyreStatsModel.Effect)
                {
                    string? deckError = RelicDeckPyreStatsModel.Validate(relic, rule);
                    if (deckError != null) return deckError;
                }
                else if (rule.LastKnownDeckCount.HasValue) return "Unexpected Pyre deck-count cache on another effect.";
                if (rule.Type == RelicHoldoverGrantModel.Effect)
                {
                    string? holdoverError = RelicHoldoverGrantModel.Validate(relic, rule);
                    if (holdoverError != null) return holdoverError;
                }
                else if (rule.HandTrait != null) return "Unexpected hand-trait payload on another effect.";
                if (rule.Type == RelicOpeningSpawnModel.Effect)
                {
                    string? openingError = RelicOpeningSpawnModel.Validate(relic, rule);
                    if (openingError != null) return openingError;
                }
                else if (rule.Type == RelicAfterDrawSpawnModel.Effect)
                {
                    string? spawnError = RelicAfterDrawSpawnModel.Validate(relic, rule);
                    if (spawnError != null) return spawnError;
                }
                else if (rule.OpeningSpawn != null) return "Unexpected opening-spawn payload on another effect.";
                if (rule.Type == RelicOpeningDeckSpawnModel.Effect)
                {
                    string? deckSpawnError = RelicOpeningDeckSpawnModel.Validate(relic, rule);
                    if (deckSpawnError != null) return deckSpawnError;
                }
                else if (rule.DeckSpawn != null) return "Unexpected opening deck-spawn payload on another effect.";
                if (rule.Type == RelicCorruptedAngelsModel.Effect)
                {
                    string? angelsError = RelicCorruptedAngelsModel.Validate(relic, rule);
                    if (angelsError != null) return angelsError;
                }
                else if (rule.DrawAndEnergy != null) return "Unexpected draw/energy payload on another effect.";
                if (rule.Type == RelicDecayDeathModel.Effect)
                {
                    string? deathError = RelicDecayDeathModel.Validate(relic, rule);
                    if (deathError != null) return deathError;
                }
                else if (rule.DeathEffect != null) return "Unexpected death-effect payload on another effect.";
                if (rule.Type == RelicPyreResurrectionModel.Effect)
                {
                    string? resurrectionError = RelicPyreResurrectionModel.Validate(relic, rule);
                    if (resurrectionError != null) return resurrectionError;
                }
                if (rule.Type == RelicUnitSpawnEffectModel.Effect)
                {
                    string? spawnError = RelicUnitSpawnEffectModel.Validate(relic, rule);
                    if (spawnError != null) return spawnError;
                }
                else if (rule.UnitSpawnEffect != null) return "Unexpected unit-spawn effect payload on another effect.";
                if (RelicTurnEnergyModel.IsEffect(rule.Type))
                {
                    string? turnError = RelicTurnEnergyModel.Validate(relic, rule);
                    if (turnError != null) return turnError;
                }
                else if (rule.TurnEnergy != null) return "Unexpected dynamic turn energy payload.";
                if (rule.Type == RelicSpawnStatusScalingModel.Effect)
                {
                    string? scalingError = RelicSpawnStatusScalingModel.Validate(relic, rule);
                    if (scalingError != null) return scalingError;
                }
                else if (rule.SpawnStatusScaling != null) return "Unexpected birth status scaling payload.";
                if (rule.Type == RelicPileSpawnUpgradeModel.Effect)
                {
                    string? pileError = RelicPileSpawnUpgradeModel.Validate(relic, rule);
                    if (pileError != null) return pileError;
                }
                else if (rule.PileSpawnUpgrade != null) return "Unexpected pile-count birth upgrade payload.";
                if (rule.Type == RelicCardTypeSequenceModel.Effect)
                {
                    string? sequenceError = RelicCardTypeSequenceModel.Validate(relic, rule);
                    if (sequenceError != null) return sequenceError;
                }
                else if (rule.CardTypeSequence != null) return "Unexpected card-type sequence payload on another effect.";
                if (rule.Type == RelicPactDrawModel.Effect)
                {
                    string? pactError = RelicPactDrawModel.Validate(relic, rule);
                    if (pactError != null) return pactError;
                }
                else if (rule.PactDraw != null) return "Unexpected Pact Pyre payload on another effect.";
                if (rule.Type == RelicEndTurnHealthModel.Effect)
                {
                    string? healthError = RelicEndTurnHealthModel.Validate(relic, rule);
                    if (healthError != null) return healthError;
                }
                else if (rule.EndTurnHealth != null) return "Unexpected end-turn health payload on another effect.";
                if (rule.Type == RelicSuppressExhaustModel.Effect)
                {
                    string? suppressionError = RelicSuppressExhaustModel.Validate(relic, rule);
                    if (suppressionError != null) return suppressionError;
                }
                else if (rule.SuppressExhaust != null) return "Unexpected exhaust-suppression payload on another effect.";
                if (rule.Type == RelicRandomDrawCostModel.Effect)
                {
                    string? drawCostError = RelicRandomDrawCostModel.Validate(relic, rule);
                    if (drawCostError != null) return drawCostError;
                }
                else if (rule.RandomDrawCost != null) return "Unexpected random draw-cost payload on another effect.";
                if (rule.Type == RelicMooncycleRoomEffectModel.Effect)
                {
                    string? mooncycleError = RelicMooncycleRoomEffectModel.Validate(relic, rule);
                    if (mooncycleError != null) return mooncycleError;
                }
                else if (rule.MooncycleRoomEffect != null) return "Unexpected mooncycle room-effect payload on another effect.";
                if (rule.Type == RelicOpeningPyreDamageModel.Effect)
                {
                    string? openingDamageError = RelicOpeningPyreDamageModel.Validate(relic, rule);
                    if (openingDamageError != null) return openingDamageError;
                }
                if (rule.Type == RelicTurnEndBumpModel.Effect)
                {
                    string? movementError = RelicTurnEndBumpModel.Validate(relic, rule);
                    if (movementError != null) return movementError;
                }
                if (rule.Type == RelicGoldMagicPowerModel.Effect)
                {
                    string? error = RelicGoldMagicPowerModel.Validate(relic, rule);
                    if (error != null) return error;
                }
                if (RelicOpeningCapacityModel.IsEffect(rule.Type))
                {
                    string? openingCapacityError = RelicOpeningCapacityModel.Validate(relic, rule);
                    if (openingCapacityError != null) return openingCapacityError;
                }
                if (rule.Type == RelicSingleFloorCapacityModel.Effect)
                {
                    string? capacityError = RelicSingleFloorCapacityModel.Validate(relic, rule);
                    if (capacityError != null) return capacityError;
                }
                if (RelicFriendlyTriggerDamageModel.IsEffect(rule.Type))
                {
                    string? damageError = RelicFriendlyTriggerDamageModel.Validate(relic, rule);
                    if (damageError != null) return damageError;
                }
                else if (rule.Type == RelicHealDamageModel.Effect)
                {
                    string? damageError = RelicHealDamageModel.Validate(relic, rule);
                    if (damageError != null) return damageError;
                }
                else if (rule.UnitDamage != null) return "Unexpected unit-trigger damage payload on another effect.";
                if (rule.Type == RelicCardPlayDamageModel.Effect)
                {
                    string? damageError = RelicCardPlayDamageModel.Validate(relic, rule);
                    if (damageError != null) return damageError;
                }
                else if (rule.Type == RelicConsumeDamageModel.Effect)
                {
                    string? damageError = RelicConsumeDamageModel.Validate(relic, rule);
                    if (damageError != null) return damageError;
                }
                else if (rule.CardPlayDamage != null) return "Unexpected card-play damage payload on another effect.";
                if (rule.Type == RelicDeckTurnDrawModel.Effect)
                {
                    string? drawError = RelicDeckTurnDrawModel.Validate(relic, rule);
                    if (drawError != null) return drawError;
                }
                if (rule.Type == StartTurnHeal)
                {
                    string? healingError = RelicStartTurnHealModel.Validate(relic);
                    if (healingError != null) return healingError;
                }
                else if (rule.StartTurnHeal != null) return "Unexpected start-turn healing payload on another effect.";
                if (rule.Type == StartTurnRoomEffect)
                {
                    string? startTurnError = RelicStartTurnStatusModel.Validate(relic, rule);
                    if (startTurnError != null) return startTurnError;
                }
                else if (rule.StartTurnRoomEffect != null) return "Unexpected start-turn room-effect payload on another effect.";
                if (rule.Type == PostOpeningDiscardReplacement)
                {
                    string? discardError = RelicJudgesScalesModel.Validate(relic, rule);
                    if (discardError != null) return discardError;
                }
                if (rule.Type == PayCardCostWithPyreHealth)
                {
                    string? paymentError = RelicPayCardCostWithPyreHealthModel.Validate(relic, rule);
                    if (paymentError != null) return paymentError;
                }
                if (RelicOpeningDrawModel.IsEffect(rule.Type))
                {
                    string? openingError = RelicOpeningDrawModel.Validate(relic, rule);
                    if (openingError != null) return openingError;
                }
                else if (rule.OpeningDraw != null) return "Unexpected opening-draw payload on another effect.";
                if (RelicUnitResourceModel.IsEffect(rule.Type))
                {
                    string? triggerError = RelicUnitResourceModel.Validate(relic, rule);
                    if (triggerError != null) return triggerError;
                }
                else if (RelicCardDrawOnHealModel.IsEffect(rule.Type))
                {
                    string? drawError = RelicCardDrawOnHealModel.Validate(relic, rule);
                    if (drawError != null) return drawError;
                }
                else if (rule.Type == RelicDevotionOnDamageModel.Effect)
                {
                    string? devotionError = RelicDevotionOnDamageModel.Validate(relic, rule);
                    if (devotionError != null) return devotionError;
                }
                else if (RelicUnitTriggerCardGenerationModel.IsEffect(rule.Type))
                {
                    string? generationError = RelicUnitTriggerCardGenerationModel.Validate(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (rule.UnitTrigger != null && !RelicFriendlyTriggerDamageModel.IsEffect(rule.Type) && rule.Type != RelicHealDamageModel.Effect)
                    return "Unexpected unit resource callback on another effect.";
                if (rule.Type == RelicCardGenerationModel.AfterDraw)
                {
                    string? generationError = RelicCardGenerationModel.Validate(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (rule.Type == RelicCardGenerationModel.StartOfBattle)
                {
                    string? generationError = RelicCardGenerationModel.ValidateStartOfBattle(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (rule.Type == RelicCardGenerationModel.PrecachedPlayerClan)
                {
                    string? generationError = RelicCardGenerationModel.ValidatePrecachedPlayerClan(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (rule.Type == RelicCardGenerationModel.ChampionCardAfterDraw)
                {
                    string? generationError = RelicCardGenerationModel.ValidateChampionCardAfterDraw(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (RelicUnitTriggerCardGenerationModel.IsEffect(rule.Type))
                {
                    string? generationError = RelicUnitTriggerCardGenerationModel.Validate(relic, rule);
                    if (generationError != null) return generationError;
                }
                else if (rule.CardGeneration != null) return "Unexpected relic card generation on another resource effect.";
                if (rule.Type == MoonPhaseStatus)
                {
                    string? statusError = RelicMoonPhaseStatusModel.Validate(relic, rule);
                    if (statusError != null) return statusError;
                }
                else if (rule.MoonPhaseStatus != null) return "Unexpected moon-phase status payload on another resource effect.";
                if (rule.Type == PileStartTurn)
                {
                    string? pileError = RelicPileStartTurnModel.Validate(relic, rule);
                    if (pileError != null) return pileError;
                }
                else if (rule.PileStartTurn != null) return "Unexpected pile start-of-turn payload on another resource effect.";
                if (rule.RequiredMutatorId == "") return "Empty required resource mutator identity.";
                if (rule.Type == ExtraPyreDamage && (rule.Amount != rule.ParamInt || !rule.CanApplyInPreviewMode ||
                    rule.RequiredMutatorId != null || !relic.DisallowedInPlacementPhase.HasValue || !relic.IsCovenant.HasValue))
                    return "Missing or inconsistent native extra Pyre damage definition.";
                if (rule.Type == GoldOnPyreDamage && !IsFhyraGold(relic, rule))
                    return "Missing or inconsistent native Fhyra Pyre damage reward.";
                if ((rule.Type == Energy || rule.Type == DeploymentEnergy || rule.Type == StartCombatEnergy || rule.Type == RelicDamagedFloorEnergyModel.Effect) && rule.Amount != rule.ParamInt)
                    return "Relic energy initialized amount differs from its original parameter.";
                if (rule.Type == MoonPhaseEnergy && (rule.Amount != rule.ParamInt || rule.ParamInt2 <= 0 || (rule.ParamInt2 & ~7) != 0))
                    return "Moon-phase energy amount or phase mask differs from its original parameters.";
                if (rule.Type == EnergyOnCardEarlyDiscard && rule.Amount != rule.ParamInt)
                    return "Early-discard energy amount differs from its original parameter.";
                if (rule.Type == GoldOnExhaust && (rule.Amount != rule.ParamInt || rule.Conditions.Count != 0 ||
                    rule.RequiredMutatorId != null || rule.CanApplyInPreviewMode))
                    return "Gold-on-exhaust amount or callback restrictions differ from its native parameters.";
                if ((rule.Type == EnergyOnCorruptRestrictedPlayed || rule.Type == CorruptionOnCorruptRestrictedPlayed) &&
                    (rule.Amount != rule.ParamInt || !relic.DisallowedInPlacementPhase.HasValue))
                    return "Corrupt Restricted card-play resource amount or placement restriction differs from its native parameter.";
                if (rule.Type == AdditionalSmeltEmber && rule.Amount != rule.ParamInt)
                    return "Additional smelt Ember amount differs from its original parameter.";
                if (rule.Type == AdjustMixAmount && rule.Amount != rule.ParamInt)
                    return "Mix adjustment differs from its original parameter.";
                if (IsOpeningCorruption(rule.Type) && (rule.Amount != rule.ParamInt || !relic.DisallowedInPlacementPhase.HasValue ||
                    rule.RequiredMutatorId != null || float.IsNaN(rule.ParamFloat) || float.IsInfinity(rule.ParamFloat)))
                    return "Opening corruption payload or placement restriction is incomplete.";
                if (rule.Type == ConserveForgePoints && (rule.Amount != (rule.ParamInt2 == 0 ? Math.Max(0, rule.ParamInt) :
                    Math.Min(100, Math.Max(0, rule.ParamInt))) || rule.RequiredMutatorId != null))
                    return "Initialized forge conservation cap/percentage differs from its native parameter.";
                if (rule.Type == ConserveEnergyEndOfTurn && (rule.ParamInt != 0 || rule.ParamInt2 != 0 ||
                    rule.ParamMinInt != 0 || rule.Amount != 0 || rule.RequiredMutatorId != null || rule.CanApplyInPreviewMode))
                    return "End-of-turn conservation differs from the native conserve-all payload.";
                if (rule.Type == RelicRelentlessDrawModel.Effect)
                {
                    string? relentlessError = RelicRelentlessDrawModel.Validate(relic, rule);
                    if (relentlessError != null) return relentlessError;
                }
                else if (rule.Type == RelicOccupiedFloorDrawModel.Effect)
                {
                    string? occupiedError = RelicOccupiedFloorDrawModel.Validate(relic, rule);
                    if (occupiedError != null) return occupiedError;
                }
                else if (rule.Type == RelicEntropyDrawModel.Effect)
                {
                    string? entropyError = RelicEntropyDrawModel.Validate(relic, rule);
                    if (entropyError != null) return entropyError;
                }
                else if (rule.Type == PurgeCountDraw)
                {
                    if (!IsPurgeCountDrawOwner(relic) || rule.EffectIndex != 0 || rule.ParamInt2 != 4 ||
                        rule.ParamInt != (relic.AssetKey == "EquilibriusT1" ? 9 : relic.AssetKey == "EquilibriusT2" ? 7 : 5) ||
                        rule.Conditions.Count != 0 || rule.RequiredMutatorId != null ||
                        rule.Amount is < 0 or > 5 || rule.DrawValue != rule.Amount || rule.DrawMutationOrder < 0)
                        return "Missing or changed original Equilibrius draw metadata.";
                }
                else if (rule.Type == Draw || rule.Type == RelicTurnDrawModel.FullHealth)
                {
                    if (!rule.DrawValue.HasValue ||
                        (rule.Type == Draw ? rule.DrawValue.Value != (float)rule.ParamInt : rule.DrawValue.Value != 0 && rule.DrawValue.Value != rule.ParamInt) ||
                        !TryRound(rule.DrawValue.Value, out int rounded) ||
                        (rule.Type == Draw ? rounded != rule.Amount : rule.Amount != rule.ParamInt) || rule.DrawMutationOrder < 0)
                        return "Missing or inconsistent native float draw mutation metadata.";
                }
                else if (rule.DrawValue.HasValue || rule.DrawMutationOrder.HasValue)
                    return "Unexpected native draw metadata on a different resource effect.";
                if (rule.Type == FloorCapacity)
                {
                    if (!rule.CapacityValue.HasValue || rule.CapacityValue.Value != (float)rule.ParamInt ||
                        !TryRound(rule.CapacityValue.Value, out int rounded) || rounded != rule.Amount || rule.CapacityMutationOrder < 0)
                        return "Missing or inconsistent native float floor capacity mutation metadata.";
                }
                else if (rule.CapacityValue.HasValue || rule.CapacityMutationOrder.HasValue)
                    return "Unexpected native floor capacity metadata on a different resource effect.";
                if ((rule.Type == Energy || rule.Type == DeploymentEnergy || rule.Type == StartCombatEnergy || rule.Type == Draw || rule.Type == FloorCapacity || rule.Type == RelicDamagedFloorEnergyModel.Effect) && rule.RequiredMutatorId != null)
                    return "Unexpected required mutator on a resource effect without that native gate.";
                if ((rule.Type == Energy || rule.Type == DeploymentEnergy || rule.Type == StartCombatEnergy || rule.Type == PyreAttack || rule.Type == PyreHealth ||
                    rule.Type == MoonPhaseEnergy || rule.Type == RelicDamagedFloorEnergyModel.Effect || rule.Type == EnergyOnCardEarlyDiscard || rule.Type == ConserveEnergyEndOfTurn ||
                    rule.Type == EnergyOnCorruptRestrictedPlayed || rule.Type == CorruptionOnCorruptRestrictedPlayed ||
                    RelicCardDrawOnHealModel.IsEffect(rule.Type)) &&
                    !relic.DisallowedInPlacementPhase.HasValue)
                    return "Missing native resource owner placement restriction.";
            }
            return null;
        }

        internal static string? Validate(CombatContext? context)
        {
            bool required = context?.Relics?.Any(relic => relic.EffectTypes.Any(IsEffect)) == true;
            if (context?.Resources == null) return required ? "Missing raw native resource inputs." : null;
            BattleResourceState raw = context.Resources;
            if (context.Relics == null || raw.BaseEnergy < 0 || raw.BaseDraw < 0 || raw.MaxEnergy < 0 || raw.MaxHandSize < 1 ||
                raw.BasePyreMaxHealth < 1 || raw.VisibleDeckCount < 0 || string.IsNullOrEmpty(raw.PyreDataId) || raw.MutatorIds.Any(string.IsNullOrEmpty) ||
                raw.MutatorIds.Distinct().Count() != raw.MutatorIds.Count || context.MaxHandSize != raw.MaxHandSize ||
                context.EnergyState?.Maximum != raw.MaxEnergy || float.IsNaN(raw.GoldRewardMultiplier) || float.IsInfinity(raw.GoldRewardMultiplier))
                return "Invalid or inconsistent raw native resource inputs.";
            if (RelicOpeningPyreDamageModel.Present(context) && raw.OpeningPyreDamageSettled != true)
                return "Opening small-deck damage requires the settled native Pyre state.";
            if (RelicDeckPyreStatsModel.Present(context) && context.Statistics?.DeckCards == null)
                return "Thik requires the captured permanent deck membership.";
            string? openingCapacityError = RelicOpeningCapacityModel.Validate(context);
            if (openingCapacityError != null) return openingCapacityError;
            var orders = new List<int>();
            var capacityOrders = new List<int>();
            foreach (CombatRelicState relic in context.Relics)
            {
                string? error = Validate(relic);
                if (error != null) return error;
                foreach (RelicResourceEffect rule in relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>())
                {
                    if (rule.DrawMutationOrder.HasValue) orders.Add(rule.DrawMutationOrder.Value);
                    if (rule.Type == FloorCapacity)
                    {
                        if (!raw.BaseFloorCapacity.HasValue) return "Missing raw native base floor capacity.";
                        if (rule.CapacityMutationOrder.HasValue) capacityOrders.Add(rule.CapacityMutationOrder.Value);
                    }
                    if (rule.Type == PyreAttack || rule.Type == PyreHealth)
                    {
                        IReadOnlyList<int> table = rule.Type == PyreAttack ? raw.UpgradeAttack : raw.UpgradeHealth;
                        int expected = rule.ParamInt2 >= 0 && rule.ParamInt2 < table.Count ? table[rule.ParamInt2] : 0;
                        if (rule.Amount != expected) return "Initialized Pyre resource amount differs from its original upgrade index/table.";
                    }
                }
            }
            if (orders.Distinct().Count() != orders.Count) return "Duplicate native draw mutation registration order.";
            return capacityOrders.Distinct().Count() != capacityOrders.Count ? "Duplicate native floor capacity mutation registration order." : null;
        }

        private static string? Ready(CombatContext source) => RelicModel.Validate(source) ??
            (source.Resources == null ? "Missing raw native resource inputs." : null);
        private static RelicResourceResult Fail(string error) => new RelicResourceResult(null, 0, error);
        private static RelicPyreResourceResult PyreFail(string error) => new RelicPyreResourceResult(null, 0, 0, 0, error);
        private static bool MutatorMatches(CombatContext context, RelicResourceEffect rule) => rule.RequiredMutatorId == null ||
            context.Resources!.MutatorIds.Contains(rule.RequiredMutatorId);

        // Native RelicManager queries conservation after hand callbacks. Unlike
        // timing effects, this path does not gate conservation on preview support;
        // only NotifyRelicTriggeredScreenCenter suppresses notification in preview.
        public static RelicResourceResult GetEnergyToRemoveAtTurnEnd(CombatContext source, int remainingPlayerEnergy,
            bool placement = false, bool preview = false)
        {
            if (remainingPlayerEnergy < 0) return Fail("Negative remaining energy at the end-of-turn boundary.");
            string? error = RelicModel.Validate(source);
            if (error != null) return Fail(error);
            if (source.Relics?.Any(relic => relic.EffectTypes.Contains(ConserveEnergyEndOfTurn)) != true)
                return new RelicResourceResult(source, remainingPlayerEnergy);
            CombatContext context = source;
            int conserved = 0;
            var events = new List<RelicResourceEvent>();
            for (int relicIndex = 0; relicIndex < context.Relics!.Count; relicIndex++)
            {
                CombatRelicState owner = context.Relics[relicIndex];
                if (placement && owner.DisallowedInPlacementPhase == true) continue;
                for (int ruleIndex = 0; ruleIndex < (owner.ResourceEffects?.Count ?? 0); ruleIndex++)
                {
                    RelicResourceEffect rule = context.Relics![relicIndex].ResourceEffects![ruleIndex];
                    if (rule.Type != ConserveEnergyEndOfTurn) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (!evaluation.Passed) continue;
                    int before = conserved;
                    conserved = remainingPlayerEnergy;
                    bool notify = conserved > 0 && conserved > before && !preview;
                    if (notify)
                    {
                        RelicConditionRecord recorded = RelicConditionModel.Record(context, rule.Conditions);
                        if (!recorded.Supported) return Fail(recorded.UnsupportedReason!);
                        context = ReplaceConditions(recorded.Context, relicIndex, ruleIndex, recorded.Conditions);
                    }
                    events.Add(new RelicResourceEvent(owner.DataId, rule.EffectIndex, before, conserved, notify));
                }
            }
            return new RelicResourceResult(context, Math.Max(0, remainingPlayerEnergy - conserved), events: events);
        }

        public static RelicResourceResult GetAdditionalSmeltEmber(CombatContext source, bool preview = false, bool placement = false)
        {
            if (source.Relics?.Any(relic => relic.EffectTypes.Contains(AdditionalSmeltEmber)) != true)
                return new RelicResourceResult(source, 0);
            string? error = Ready(source);
            if (error != null) return Fail(error);
            CombatContext context = source;
            int total = 0;
            foreach (CombatRelicState relic in source.Relics!)
            {
                if (placement && relic.DisallowedInPlacementPhase == true) continue;
                foreach (RelicResourceEffect rule in relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>())
                {
                    if (rule.Type != AdditionalSmeltEmber || preview && !rule.CanApplyInPreviewMode) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (evaluation.Passed && rule.Amount > 0) total = unchecked(total + rule.Amount);
                }
            }
            return new RelicResourceResult(context, total);
        }

        // This getter models the display/query contract, not the ordered timing
        // effects. It evaluates conditions without notifying or recording them.
        public static RelicResourceResult GetEnergyModification(CombatContext source, bool deployment = false, bool preview = false, TrainCombatState? train = null)
        {
            string? error = Ready(source);
            if (error != null) return Fail(error);
            CombatContext context = source; int total = 0;
            foreach (CombatRelicState relic in source.Relics!)
            foreach (RelicResourceEffect rule in relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>())
            {
                bool dynamic = !deployment && (rule.Type == RelicDamagedFloorEnergyModel.Effect || RelicTurnEnergyModel.IsEffect(rule.Type));
                if (rule.Type != (deployment ? DeploymentEnergy : Energy) && !dynamic || preview && !rule.CanApplyInPreviewMode) continue;
                RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                context = evaluation.Context;
                if (!evaluation.Passed) continue;
                if (rule.Type == RelicDamagedFloorEnergyModel.Effect)
                {
                    error = RelicDamagedFloorEnergyModel.Check(train, out bool passed);
                    if (error != null) return Fail(error);
                    if (!passed) continue;
                }
                if (rule.Type == RelicTurnEnergyModel.Occupied)
                {
                    error = RelicTurnEnergyModel.Occupancy(train, out bool occupied, out _);
                    if (error != null) return Fail(error);
                    if (occupied) total = unchecked(total + rule.TurnEnergy!.OccupancyBonus);
                }
                else total = unchecked(total + (rule.Type == RelicTurnEnergyModel.Reducing ?
                    rule.TurnEnergy!.ReducingAmount(rule.TurnEnergy.LastCheckedTurn) : rule.Amount));
            }
            return new RelicResourceResult(context, deployment ? total : Math.Max(total, 0));
        }

        internal static bool IsPurgeCountDrawOwner(CombatRelicState owner) => owner.IsCovenant == false &&
            owner.DisallowedInPlacementPhase == false && (owner.DataId, owner.AssetKey) switch
            {
                ("c2d2d959-3a97-4dc1-99ba-4a9120785dba", "EquilibriusT1") => owner.EffectTypes is [PurgeCountDraw, RelicModel.Null],
                ("4ec8b4b4-70dc-4edd-847b-0294a7d5ec1b", "EquilibriusT2") or
                ("b7648a1e-47c3-4d52-a0ab-065079c7ae06", "EquilibriusT3") => owner.EffectTypes is [PurgeCountDraw, RelicModel.Null, RelicModel.Null],
                _ => false
            };

        public static RelicResourceResult GetDrawCount(CombatContext source)
        {
            string? error = Ready(source);
            if (error != null) return Fail(error);
            int value = source.Resources!.BaseDraw;
            // MutableRules tracks initialized object registration independently
            // of current manager order, preview, placement and outer conditions.
            foreach (RelicResourceEffect rule in source.Relics!.SelectMany(relic => relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>())
                .Where(rule => (rule.Type is Draw or PurgeCountDraw || rule.Type == RelicTurnDrawModel.FullHealth || rule.Type == RelicOccupiedFloorDrawModel.Effect || rule.Type == RelicRelentlessDrawModel.Effect || rule.Type == RelicEntropyDrawModel.Effect) && rule.DrawMutationOrder.HasValue).OrderBy(rule => rule.DrawMutationOrder))
                value = unchecked(value + (rule.Type is Draw or PurgeCountDraw ? rule.Amount : rule.Type == RelicRelentlessDrawModel.Effect ? RelicRelentlessDrawModel.RoundedValue(rule.DrawValue!.Value) : (int)rule.DrawValue!.Value));
            return new RelicResourceResult(source, Math.Min(source.Resources.MaxHandSize, Math.Max(1, value)));
        }

        public static RelicResourceResult ApplyEnergyTiming(CombatContext source, bool deployment = false,
            bool preview = false, bool placement = false, bool startOfCombat = false, TrainCombatState? train = null, int? onlyOwner = null, int? onlyEffect = null)
        {
            string? error = Ready(source) ?? EnergyModel.Validate(source);
            if (error != null) return Fail(error);
            CombatContext context = source; var events = new List<RelicResourceEvent>();
            for (int relicIndex = 0; relicIndex < context.Relics!.Count; relicIndex++)
            {
                CombatRelicState owner = context.Relics[relicIndex];
                if (startOfCombat ? owner.DisallowedInPlacementPhase == placement : placement && owner.DisallowedInPlacementPhase == true) continue;
                for (int ruleIndex = 0; ruleIndex < (owner.ResourceEffects?.Count ?? 0); ruleIndex++)
                {
                    RelicResourceEffect rule = context.Relics[relicIndex].ResourceEffects![ruleIndex];
                    if (onlyOwner.HasValue && relicIndex != onlyOwner || onlyEffect.HasValue && rule.EffectIndex != onlyEffect) continue;
                    bool dynamic = !startOfCombat && !deployment && (rule.Type == RelicDamagedFloorEnergyModel.Effect || RelicTurnEnergyModel.IsEffect(rule.Type));
                    if (rule.Type != (startOfCombat ? StartCombatEnergy : deployment ? DeploymentEnergy : Energy) && !dynamic || preview && !rule.CanApplyInPreviewMode) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (!evaluation.Passed) continue;
                    if (!RelicTurnEnergyModel.IsEffect(rule.Type) && rule.Amount == 0) continue;
                    if (rule.Type == RelicDamagedFloorEnergyModel.Effect)
                    {
                        error = RelicDamagedFloorEnergyModel.Check(train, out bool passed);
                        if (error != null) return Fail(error);
                        if (!passed) continue;
                    }
                    int[] amounts;
                    if (RelicTurnEnergyModel.IsEffect(rule.Type))
                    {
                        bool occupied = true; int size = 0;
                        if (rule.Type == RelicTurnEnergyModel.Occupied)
                        {
                            error = RelicTurnEnergyModel.Occupancy(train, out occupied, out size);
                            if (error != null) return Fail(error);
                            if (!occupied) continue; // native AreConditionsTrue gate
                        }
                        if (rule.Type == RelicTurnEnergyModel.Reducing && !context.QueryFrame!.Turn.HasValue) return Fail("Missing current turn for reducing energy timing.");
                        if (rule.Type == RelicTurnEnergyModel.Reducing)
                        {
                            rule = rule.WithTurnEnergy(rule.TurnEnergy!.WithCheckedTurn(context.QueryFrame.Turn.Value));
                            var rules = context.Relics[relicIndex].ResourceEffects!.ToArray(); rules[ruleIndex] = rule;
                            var owners = context.Relics.ToArray(); owners[relicIndex] = owner.WithResourceEffects(rules); context = context.WithRelics(owners);
                        }
                        amounts = RelicTurnEnergyModel.Requests(rule, context.QueryFrame!.Turn.GetValueOrDefault(), occupied, size);
                    }
                    else amounts = rule.Amount == 0 ? Array.Empty<int>() : new[] { rule.Amount };
                    if (amounts.Length == 0) continue;
                    int before = context.QueryFrame!.Energy!.Value; int after = before;
                    foreach (int amount in amounts)
                    {
                        if (amount == int.MinValue) return Fail("Native resource energy removal overflows Math.Abs(Int32.MinValue).");
                        after = amount > 0 ? Math.Min(context.Resources!.MaxEnergy, unchecked(after + amount)) : Math.Max(0, unchecked(after - Math.Abs(amount)));
                    }
                    context = context.WithQueryFrame(context.QueryFrame.With(energy: after));
                    bool notify = rule.Type == Energy || rule.Type == RelicDamagedFloorEnergyModel.Effect || RelicTurnEnergyModel.IsEffect(rule.Type);
                    if (notify)
                    {
                        RelicConditionRecord recorded = RelicConditionModel.Record(context, rule.Conditions);
                        if (!recorded.Supported) return Fail(recorded.UnsupportedReason!);
                        context = ReplaceConditions(recorded.Context, relicIndex, ruleIndex, recorded.Conditions);
                    }
                    events.Add(new RelicResourceEvent(owner.DataId, rule.EffectIndex, before, after, notify));
                }
            }
            return new RelicResourceResult(context, context.QueryFrame!.Energy!.Value, events: events);
        }

        public static RelicResourceResult ApplyMoonPhaseEnergy(CombatContext source, string moonPhase,
            bool preview = false, bool placement = false)
        {
            string? error = Ready(source) ?? EnergyModel.Validate(source);
            if (error != null) return Fail(error);
            int phaseMask = moonPhase switch { "New" => 1, "Full" => 2, _ => 0 };
            if (phaseMask == 0) return Fail("Unmodeled moon phase energy transition.");
            CombatContext context = source;
            var events = new List<RelicResourceEvent>();
            for (int relicIndex = 0; relicIndex < context.Relics!.Count; relicIndex++)
            {
                CombatRelicState owner = context.Relics[relicIndex];
                if (placement && owner.DisallowedInPlacementPhase == true) continue;
                for (int ruleIndex = 0; ruleIndex < (owner.ResourceEffects?.Count ?? 0); ruleIndex++)
                {
                    RelicResourceEffect rule = context.Relics[relicIndex].ResourceEffects![ruleIndex];
                    if (rule.Type != MoonPhaseEnergy || preview && !rule.CanApplyInPreviewMode) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (!evaluation.Passed || (rule.ParamInt2 & phaseMask) == 0) continue;
                    if (rule.Amount == int.MinValue)
                        return Fail("Native moon-phase energy removal overflows Int32 minimum.");
                    int before = context.QueryFrame!.Energy!.Value;
                    int after = rule.Amount > 0 ? Math.Min(context.Resources!.MaxEnergy, unchecked(before + rule.Amount)) :
                        Math.Max(0, unchecked(before - Math.Abs(rule.Amount)));
                    context = context.WithQueryFrame(context.QueryFrame.With(energy: after));
                    RelicConditionRecord recorded = RelicConditionModel.Record(context, rule.Conditions);
                    if (!recorded.Supported) return Fail(recorded.UnsupportedReason!);
                    context = ReplaceConditions(recorded.Context, relicIndex, ruleIndex, recorded.Conditions);
                    events.Add(new RelicResourceEvent(owner.DataId, rule.EffectIndex, before, after, true));
                }
            }
            return new RelicResourceResult(context, context.QueryFrame!.Energy!.Value, events: events);
        }

        public static RelicResourceResult StartTurn(CombatContext source, bool deployment = false, bool preview = false, int unitRoomEnergy = 0, TrainCombatState? train = null, bool applyTiming = true)
        {
            string? error = Ready(source) ?? EnergyModel.Validate(source) ?? (applyTiming ?
                RelicDamagedFloorEnergyModel.ValidateBeforeDrawOrder(source) ?? RelicRelentlessDrawModel.ValidateBeforeDrawOrder(source) : null);
            if (error != null) return Fail(error);
            CombatContext context = EnergyModel.SetPhase(source, "MonsterTurn");
            int baseEnergy = !deployment && RelicHandAndEmberModel.SupportsEnergyOwner(context.Relics!) ? 0 : context.Resources!.BaseEnergy;
            int income = unchecked(baseEnergy + context.EnergyState!.NextTurn + context.EnergyState.EveryTurn + RoomCapacityModel.EnergyPerTurnDelta(context) + unitRoomEnergy +
                (deployment ? context.Resources.DeploymentExtraEnergy : 0));
            if (deployment || income > 0) context = context.WithQueryFrame(context.QueryFrame!.With(
                energy: Math.Min(context.Resources.MaxEnergy, unchecked(context.QueryFrame.Energy!.Value + income))));
            var events = new List<RelicResourceEvent>();
            if (deployment)
            {
                RelicResourceResult deployed = ApplyEnergyTiming(context, deployment: true, preview: preview, placement: true);
                if (!deployed.Supported) return deployed;
                context = deployed.Context!; events.AddRange(deployed.Events);
            }
            context = context.WithEnergyState(context.EnergyState!.With(nextTurn: 0));
            if (!applyTiming) return new RelicResourceResult(context, context.QueryFrame!.Energy!.Value, events: events);
            RelicResourceResult timed = ApplyEnergyTiming(context, preview: preview, placement: deployment, train: train);
            if (!timed.Supported) return timed;
            events.AddRange(timed.Events);
            return new RelicResourceResult(timed.Context, timed.Value, events: events);
        }

        public static RelicResourceResult GetPyreAttack(CombatContext source, bool placement = false, bool notify = false)
        {
            string? error = Ready(source);
            if (error != null) return Fail(error);
            CombatContext context = source;
            int attack = unchecked(source.Resources!.PyreBaseAttack + source.Resources.PyrePersistentDamage);
            for (int relicIndex = 0; relicIndex < context.Relics!.Count; relicIndex++)
            {
                CombatRelicState owner = context.Relics[relicIndex];
                if (placement && owner.DisallowedInPlacementPhase == true) continue;
                for (int ruleIndex = 0; ruleIndex < (owner.ResourceEffects?.Count ?? 0); ruleIndex++)
                {
                    RelicResourceEffect rule = context.Relics[relicIndex].ResourceEffects![ruleIndex];
                    if (rule.Type is not (PyreAttack or RelicBothSidesUnitsModel.PyreEffect)) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return Fail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (!evaluation.Passed) continue;
                    int before = attack;
                    if (!MutatorMatches(context, rule)) { attack = 0; continue; }
                    attack = Math.Max(0, unchecked(attack + rule.Amount));
                    if (notify && before != attack)
                    {
                        RelicConditionRecord recorded = RelicConditionModel.Record(context, rule.Conditions);
                        if (!recorded.Supported) return Fail(recorded.UnsupportedReason!);
                        context = ReplaceConditions(recorded.Context, relicIndex, ruleIndex, recorded.Conditions);
                    }
                }
            }
            return new RelicResourceResult(context, attack);
        }

        public static RelicResourceResult GetPyreMaxHealth(CombatContext source)
        {
            string? error = Ready(source);
            if (error != null) return Fail(error);
            int max = source.Resources!.BasePyreMaxHealth;
            // SaveManager enumerates all installed health effects with no outer
            // condition, preview or placement filtering.
            foreach (RelicResourceEffect rule in source.Relics!.SelectMany(relic => relic.ResourceEffects ?? Array.Empty<RelicResourceEffect>()))
                if (rule.Type == PyreHealth && MutatorMatches(source, rule)) max = unchecked(max + rule.Amount);
            return max < 0 ? Fail("Native negative Pyre maximum health is not a supported live initialization.") : new RelicResourceResult(source, max);
        }

        public static RelicPyreResourceResult InitializePyre(CombatContext source, int currentHp, bool placement = false)
        {
            RelicResourceResult max = GetPyreMaxHealth(source);
            if (!max.Supported) return PyreFail(max.UnsupportedReason!);
            RelicResourceResult attack = GetPyreAttack(max.Context!, placement);
            return attack.Supported ? new RelicPyreResourceResult(attack.Context, attack.Value,
                Math.Min(max.Value, Math.Max(0, currentHp)), max.Value) : PyreFail(attack.UnsupportedReason!);
        }

        // Call only for a recorded acquisition, after the owner is installed.
        // StartTurn deliberately never invokes this API.
        public static RelicPyreResourceResult Acquire(CombatContext source, int relicIndex, int currentHp, bool placement = false)
        {
            RelicResourceResult max = GetPyreMaxHealth(source);
            if (!max.Supported) return PyreFail(max.UnsupportedReason!);
            if (relicIndex < 0 || relicIndex >= source.Relics!.Count) return PyreFail("Missing acquired resource owner.");
            CombatContext context = source;
            int health = Math.Min(max.Value, Math.Max(0, currentHp));
            CombatRelicState owner = source.Relics[relicIndex];
            if (!placement || owner.DisallowedInPlacementPhase != true)
                foreach (RelicResourceEffect rule in owner.ResourceEffects ?? Array.Empty<RelicResourceEffect>())
                {
                    if (rule.Type != PyreHealth) continue;
                    RelicConditionEvaluation evaluation = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!evaluation.Supported) return PyreFail(evaluation.UnsupportedReason!);
                    context = evaluation.Context;
                    if (evaluation.Passed && MutatorMatches(context, rule) && rule.Amount > 0)
                        health = Math.Min(max.Value, Math.Max(0, unchecked(health + rule.Amount)));
                }
            return new RelicPyreResourceResult(context, 0, health, max.Value);
        }

        internal static CombatContext ReplaceConditions(CombatContext context, int relicIndex, int ruleIndex,
            IReadOnlyList<RelicConditionState> conditions)
        {
            CombatRelicState owner = context.Relics![relicIndex];
            var rules = owner.ResourceEffects!.ToArray(); rules[ruleIndex] = rules[ruleIndex].WithConditions(conditions);
            var relics = context.Relics.ToArray(); relics[relicIndex] = owner.WithResourceEffects(rules);
            return context.WithRelics(relics);
        }
        private static bool TryRound(float value, out int rounded)
        {
            double result = Math.Round(value, MidpointRounding.ToEven);
            if (double.IsNaN(result) || result < int.MinValue || result > int.MaxValue) { rounded = 0; return false; }
            rounded = (int)result; return true;
        }
    }
}
