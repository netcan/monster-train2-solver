using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    public sealed class CardMoonUpgradeState
    {
        public bool Active { get; }
        public bool Cached { get; }
        public CardUpgradeModifier Upgrade { get; }
        public CardMoonUpgradeState(bool active, bool cached, CardUpgradeModifier upgrade)
        { Active = active; Cached = cached; Upgrade = upgrade; }
    }
    public sealed class CardMoonUpgradeResult
    {
        public CardInstanceState? Card { get; }
        public string? UnsupportedReason { get; }
        public bool Supported => Card != null;
        internal CardMoonUpgradeResult(CardInstanceState? card, string? reason = null) { Card = card; UnsupportedReason = reason; }
    }
    public static class CardMoonUpgradeModel
    {
        public const string Trait = "CardTraitAddCardUpgradeOnMoonPhase";
        private const string HeavenfallFullMoonUpgrade = "de575a7e-a3cf-45de-a67b-949ac05fcee6";
        internal static bool Present(CardInstanceState card) => card.MaskDescriptor?.BaseTraits.Concat(card.MaskDescriptor.TemporaryTraits)
            .Any(trait => trait.RuntimeType == Trait) == true || card.MaskDescriptor?.PermanentReplacements.Any(rule => rule.OldName == Trait || rule.NewRuntimeType == Trait) == true ||
            card.Permanent.Upgrades.Concat(card.Temporary.Upgrades).Any(upgrade => upgrade.Lifecycle?.AddedTraits.Any(trait => trait.RuntimeType == Trait) == true);
        internal static string? Validate(CardInstanceState card) => Present(card) ? Update(card, 1, preview: true).UnsupportedReason : null;
        internal static CombatContext RefreshHand(CombatContext source, out string? error, IReadOnlyList<int>? drawn = null)
        {
            error = null; CombatContext context = source;
            foreach (CardToken token in source.Cards.Hand.Where(token => drawn == null || drawn.Contains(token.InstanceId)))
            {
                CardInstanceState? card = context.FindCard(token.InstanceId);
                if (card == null || !Present(card)) continue;
                // Refreshing traits does not dispatch phase-change callbacks.
                // Existing healing-power offsets stay fixed; phase healing is
                // dispatched separately by the ordered global moon pipeline.
                if (context.QueryFrame?.MoonPhase is not (1 or 2) || context.QueryFrame.SelectedRoomIndex == null)
                { error = "Moon spell upgrades require captured phase and selected room."; return source; }
                if (!CalibratedCovenants(context.Relics))
                { error = "Uncalibrated cumulative Covenant signature during moon hand refresh."; return source; }
                CombatRelicState? incompatible = context.Relics?.FirstOrDefault(relic => !CompatibleRelic(relic, context));
                if (incompatible != null)
                { error = "Uncalibrated moon hand-refresh relic: " + incompatible.AssetKey + "."; return source; }
                if ((RelicModel.Validate(context.Relics) ?? GoldRewardModel.Validate(context)) is string relicError)
                { error = relicError; return source; }
                foreach (RoomMoonPhaseRule rule in context.RoomCapacities?.SelectMany(room => room.Attachments ?? Array.Empty<RoomCapacityAttachmentState>())
                    .Select(attachment => attachment.MoonPhase).OfType<RoomMoonPhaseRule>() ?? Enumerable.Empty<RoomMoonPhaseRule>())
                    if (RoomMoonPhaseModel.Validate(rule) is string reason) { error = reason; return source; }
                int roomMask = context.RoomCapacities?.FirstOrDefault(room => room.RoomIndex == context.QueryFrame.SelectedRoomIndex)?.Attachments?
                    .Aggregate(0, (mask, attachment) => mask | (attachment.MoonPhase?.AdditionalMask ?? 0)) ?? 0;
                CardMoonUpgradeResult result = Update(card, context.QueryFrame.MoonPhase.Value, preview: context.IsolatedBattlePreview == true && drawn == null,
                    roomMask: roomMask);
                if (!result.Supported) { error = result.UnsupportedReason; return source; }
                context = context.WithCard(result.Card!);
                // Managing a moon upgrade reapplies magic-power traits with the
                // native managers, dispatching CardUpdated to selected-room
                // modifiers. Conduit must rebuild its tracked upgrade as well.
                if (!ReferenceEquals(card, result.Card)) context = ConduitModel.Updated(context, token.InstanceId);
            }
            return context;
        }
        // Preserve the native cumulative prefix and complete effect signatures.
        // Later ranks supply captured startup/wave data and separately modeled
        // enemy birth modifiers, rather than moon hand-refresh callbacks.
        internal static bool CalibratedCovenants(IReadOnlyList<CombatRelicState>? relics)
        {
            CombatRelicState[] owners = relics?.Where(relic => relic.IsCovenant == true).ToArray() ?? Array.Empty<CombatRelicState>();
            if (owners.Length == 0) return true;
            return owners.Length <= 10 && owners.Take(3).Select(owner => owner.DataId).SequenceEqual(new[] {
                "d3b53481-f26b-4344-ae8e-ec80b28d6004", "92c18b99-e4c0-4953-ba2c-4815f570a66e",
                "dcb31cd7-4293-4b07-b396-5456a0ce0b6e" }.Take(owners.Length)) &&
                owners[0].AssetKey == "Covenant01_StrongerEnemiesMoreCards" && owners[0].EffectTypes.SequenceEqual(
                    new[] { "RelicEffectPurgeStarterDeck", "RelicEffectAddCardSetStartOfRun", "RelicEffectEnableSpecialCharacters" }
                        .Concat(Enumerable.Repeat("RelicEffectModifyCharacterMaxHealth", 6))
                        .Concat(Enumerable.Repeat("RelicEffectModifyCharacterAttackDamage", 5))
                        .Concat(Enumerable.Repeat("RelicEffectModifyCharacterMaxHealth", 3))) &&
                (owners.Length < 2 || owners[1].AssetKey == "Covenant02_BattlesNewEnemies" && owners[1].EffectTypes.Count == 0) &&
                (owners.Length < 3 || TrueFinalBossCovenantModel.MerchantOnlyOwner(owners[2])) &&
                owners.Skip(3).Select(owner => owner.AssetKey).SequenceEqual(new[] {
                    "Covenant04_StrongerBosses", "Covenant05_VengefulShards", "Covenant06_RandomDudUpgradeOnDraft",
                    "Covenant07_NoRespite", "Covenant08_StrongerEnemies", "Covenant09_PyreDamage",
                    "Covenant10_ChosenEnemiesDuringFlyingBosses" }.Take(Math.Max(0, owners.Length - 3))) &&
                owners.Skip(3).All(TrueFinalBossCovenantModel.OrdinaryWaveExtensionOwner);
        }
        private static bool CompatibleRelic(CombatRelicState relic, CombatContext context) => relic.IsCovenant == true ||
            IndependentRelic(relic) ||
            CompatibleSpellThresholdRelic(relic, context) ||
            relic.EffectTypes.All(type => type is RelicModel.ModifyCardTypeCost or RelicModel.ModifyCardAttack) &&
                (relic.CardAttackModifiers == null || relic.CardAttackModifiers.All(rule =>
                    rule.CardType == "Monster" && rule.CharacterName == "" &&
                    rule.CharacterSubtypeKey == "" && rule.CardFilter == null)) ||
            relic.DataId == "03613302-e55a-4e6c-99a1-c198c8d3175c" && relic.AssetKey == "IncreaseSpellHealing" &&
                relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes.SequenceEqual(new[] { RelicModel.ModifyCardHealingPower }) &&
                relic.MagicPowerModifiers?.Count == 1 && relic.MagicPowerModifiers[0].EffectIndex == 0 &&
                relic.MagicPowerModifiers[0].PowerModifier == 10 && relic.MagicPowerModifiers[0].ConditionCount == 0 ||
            CompatiblePhaseHealRelic(relic) || CompatiblePhaseEnergyRelic(relic) ||
            RelicMoonPhaseHandUpgradeModel.CompatibleMoonSpells(relic) ||
            relic.DataId == RelicMoonPhaseStatusModel.DataId && relic.EffectTypes.SequenceEqual(new[] { RelicMoonPhaseStatusModel.Effect }) &&
                RelicMoonPhaseStatusModel.Validate(relic) == null;

        // This original owner updates fixed offsets on card-play callbacks.
        // Moon/CardUpdated callbacks must retain those offsets, including when
        // StrongerMagicPower is added or removed. Do not admit other thresholds.
        private static bool CompatibleSpellThresholdRelic(CombatRelicState relic, CombatContext context)
        {
            if (relic.DataId != "76166da7-d9aa-4c68-9a78-64914ec49f81" || relic.AssetKey != "IncreaseMagicPowerOnSpellsPlayed" ||
                relic.IsCovenant != false || relic.DisallowedInPlacementPhase != false ||
                !relic.EffectTypes.SequenceEqual(new[] { RelicModel.ModifyCardMagicPowerOnCardPlayed }) ||
                relic.CardPlayMagicPowerModifiers?.Count != 1) return false;
            RelicCardPlayMagicPowerModifier effect = relic.CardPlayMagicPowerModifiers[0];
            if (effect.EffectIndex != 0 || effect.PowerModifier != 1 || effect.RequiredTraits.Count != 0 ||
                effect.ConditionCount != 1 || effect.Conditions.Count != 1) return false;
            RelicConditionState condition = effect.Conditions[0];
            CardStatisticQuery query = condition.Query;
            return !condition.TrackTriggerCount && condition.Comparator == 6 && condition.Value == 3 && !condition.AllowMultiple &&
                query.Type == "AnyCardPlayed" && query.Duration == "ThisTurn" && query.TypeMatchDataIds?.Count > 0 &&
                query.SubtypeMatchDataIds?.Count == 0 && query.SubtypeIsNone && query.Subtype == "SubtypesData_None" &&
                query.SpecificCardDataId == null && query.SourceRawCost == 0 && !query.VariableCost && query.TargetTeam == "None" &&
                !query.CurrentCostCardModifiersOnly && !query.CurrentCostSourceIsSpell && query.StatusIds == null &&
                context.CardInstances != null && context.CardInstances.All(card => card.MaskDescriptor != null &&
                    query.TypeMatchDataIds.Contains(card.DataId) == (card.MaskDescriptor.Definition.CardType == "Spell"));
        }

        private static bool IndependentRelic(CombatRelicState relic)
        {
            if (relic.IsCovenant != false) return false;
            // Arkion's trial adds attack at character birth, not on CardUpdated.
            if (ArkionAttackTrial.IsOwner(relic)) return ArkionAttackTrial.Validate(relic) == null;
            if (RelicStatusStackModel.IsCalibratedBurnoutLossRelic(relic)) return true;
            if (RelicAscensionHealModel.IsOwner(relic)) return true;
            if (RelicSkullCollectorsModel.IsOriginal(relic)) return true;
            if (relic.EffectTypes is [RelicSpawnStatusModel.FirstSpawnEffect])
                return RelicSpawnStatusModel.Validate(relic) == null;
            // Equilibrius freezes its existing purge-count draw bonus through combat.
            if (RelicResourceModel.IsPurgeCountDrawOwner(relic)) return true;
            if (HivemindTurnUpgrade.IsSproutOwner(relic)) return true;
            // These owners from the native Soul Savior run dispatch through
            // setup, unit triggers, birth, or before-draw resources. The
            // ordinary relic validator still checks their captured payloads.
            if (IndependentSoulSaviorRelic(relic)) return true;
            if (RelicModel.IsOriginalSilverPostBattleOwner(relic) || RelicModel.IsOriginalBattleSetupOwner(relic)) return true;
            if (StartingUnitDeckUpgradeModel.IsOriginalOwner(relic)) return true;
            if (GoldRewardModel.IsOriginalMultiplier(relic)) return true;
            // The original Hoard reward observes Pyre damage and settles after
            // combat. It has no moon change or CardUpdated callback.
            if (relic.DataId == "26c9bc93-f5a6-439d-8239-14c22cbeb02e" &&
                relic.AssetKey == "ModifyDragonsHoardBattleEnd" && relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes.SequenceEqual(new[] { "RelicEffectModifyDragonsHoardEndOfBattle" })) return true;
            // This original reward-only effect changes trial gold after combat.
            // It receives neither moon transitions nor CardUpdated callbacks.
            if (relic.DataId == "07bdefdb-03b8-4159-b74b-be85f68c4c56" && relic.AssetKey == "ApplyUnitUpgradeWhenRich" &&
                relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes.SequenceEqual(new[] { "RelicEffectModifyTrialGoldRewards" })) return true;
            // Character birth and floor movement are dispatched separately.
            // Neither occurs while refreshing the moon traits of a held card.
            if (relic.EffectTypes is [RelicModel.AddStatusOnSpawn] &&
                (relic is { DataId: "22f5ff29-69be-4043-9fe1-245392ea3c95", AssetKey: "StealthWaxers" } ||
                 relic.SpawnStatuses is [{ TargetEnemy: true, TargetPlayer: false, Conditions.Count: 0,
                     Statuses: [{ Id: "titanskin", Stacks: > 0 }] }]))
                return RelicSpawnStatusModel.Validate(relic) == null;
            if (relic.EffectTypes is [RelicModel.DamageEnemyOnAscend, RelicModel.DamageEnemyOnDescend])
                return RelicFloorTransitionDamageModel.Validate(relic) == null;
            // Sealed RelicEffectAddTrigger only installs character callbacks in
            // OnCharacterAdded. Refreshing a spell's moon upgrade neither adds
            // characters nor invokes those callbacks; retain ordered payload
            // validation and the separate character/global-moon dispatchers.
            if (relic.EffectTypes.Count > 0 && relic.EffectTypes.All(type => type == RelicModel.AddTrigger))
                return RelicCharacterTriggerModel.Validate(relic) == null;
            // Both original Siphon Rage owners install a character-death trigger
            // and carry a no-op effect. The character callback is validated separately.
            if ((relic.DataId, relic.AssetKey) is
                    ("85ee2dcc-aa59-4be3-90ad-2a1d6ecba3df", "Enemy_Boss_Level3SiphonRage") or
                    ("1ee2320c-75e1-4d28-93c6-24c160bab659", "Enemy_Boss_Level3SiphonRage_TitanTrial") &&
                relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes.SequenceEqual(new[] { RelicModel.AddTrigger, RelicModel.Null }))
                return RelicCharacterTriggerModel.Validate(relic) == null;
            // Start-turn propagation has its own before-draw dispatcher. A
            // moon hand refresh must retain, rather than repeat, that effect.
            if (relic.DataId == RelicStartTurnPropagationModel.DataId && relic.ResourceEffects?.Count == 1)
                return RelicStartTurnPropagationModel.Validate(relic, relic.ResourceEffects[0]) == null;
            // Card-play sequence counters reset at turn start and advance only
            // for played cards. Trait refresh must preserve their captured list.
            if (relic.DataId == RelicCardTypeSequenceModel.DataId && relic.ResourceEffects?.Count == 1)
                return RelicCardTypeSequenceModel.Validate(relic, relic.ResourceEffects[0]) == null;
            // Fixed turn energy and capacity rewards do not receive CardUpdated.
            // Preserve the indexed values already captured by the resource model.
            if (relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes is [RelicResourceModel.Energy] or
                    [RelicResourceModel.FloorCapacity, RelicResourceModel.PyreHealth, RelicResourceModel.PyreAttack] &&
                relic.ResourceEffects?.Count == relic.EffectTypes.Count &&
                RelicResourceModel.Validate(relic) == null &&
                relic.ResourceEffects.All(effect => effect.Conditions.Count == 0 && !effect.CanApplyInPreviewMode &&
                    effect.RequiredMutatorId == null && effect.ParamInt2 == 0 && effect.ParamMinInt == 0)) return true;
            // The original boss reward only changes turn/deployment energy and
            // indexed Pyre stats. None of its four native interfaces receives
            // moon changes or CardUpdated; acquisition is already settled.
            if (relic.DataId == "780f977e-4007-45ae-900f-c8929b2bf000" && relic.AssetKey == "BossEmber" &&
                relic.DisallowedInPlacementPhase == false && relic.EffectTypes.SequenceEqual(new[] {
                    RelicResourceModel.Energy, RelicResourceModel.PyreHealth,
                    RelicResourceModel.PyreAttack, RelicResourceModel.DeploymentEnergy }) &&
                relic.ResourceEffects?.Count == 4 && RelicResourceModel.Validate(relic) == null &&
                relic.ResourceEffects.All(effect => effect.Conditions.Count == 0 && !effect.CanApplyInPreviewMode &&
                    effect.RequiredMutatorId == null && effect.ParamInt2 == 0 && effect.ParamMinInt == 0) &&
                relic.ResourceEffects.Select(effect => effect.ParamInt).SequenceEqual(new[] { 1, 30, 10, 1 })) return true;
            // This original boss artifact contains only two null effects.
            // It has no moon or CardUpdated callback to change spell upgrades.
            if ((relic.DataId == "741546e7-71a9-4817-aab9-066af7c32fcf" &&
                    relic.AssetKey == "Enemy_Boss_Level3_ImmortalMass_Corruption" ||
                relic.DataId == "2424d14a-6fd6-4458-836e-75ad7315a22a" &&
                    relic.AssetKey == "Enemy_SpawnHeroEaterFeedLifesteal") &&
                relic.DisallowedInPlacementPhase == false &&
                relic.EffectTypes.SequenceEqual(new[] { "RelicEffectNull", "RelicEffectNull" })) return true;
            // Native balance/draft interfaces have no moon or card-update hook.
            if (relic.EffectTypes.All(type => type is RelicResourceModel.Draw or "RelicEffectOverrideCardDraftRarity" or "RelicEffectModifyMerchantAllCosts")) return true;
            // Opening births run in the ordered battle-start dispatcher. They
            // have no moon/card-update callback; retain their payload guard.
            if (relic.EffectTypes.All(type => type == RelicOpeningSpawnModel.Effect))
                return RelicResourceModel.Validate(relic) == null;
            // End-of-turn cost changes have their own ordered handler and do
            // not dispatch during a phase refresh. Validate the original payload.
            if (relic.CardModifiers?.Count != 1) return false;
            RelicCardModifier modifier = relic.CardModifiers[0];
            if (relic.DataId == RelicFreezeHandUpgradeModel.DataId)
                return RelicFreezeHandUpgradeModel.Validate(relic, modifier) == null;
            // Acquisition modifiers such as Savagery only target Monster cards.
            // Spell moon upgrades cannot reapply it or change its filter result.
            return relic.EffectTypes.SequenceEqual(new[] { RelicModel.AddTempUpgrade }) &&
                modifier.Rule?.Filters.Any(filter => filter.CardType == "Monster" && filter.AdditionalCardTypes.Count == 0) == true &&
                RelicCardModifierModel.Validate(relic) == null;
        }

        private static bool IndependentSoulSaviorRelic(CombatRelicState relic)
        {
            if (relic.DisallowedInPlacementPhase != false) return false;
            if (RelicModel.IsSoulSaviorStarterDeck(relic) || RelicModel.IsSoulSaviorFirstRegionScaling(relic)) return true;
            return (relic.DataId, relic.AssetKey) switch
            {
                ("4687feca-a053-48ed-b208-81dc6dfc6e72", "UnitsGainStealthOnSlayPlusAttack") =>
                    relic.EffectTypes is [RelicModel.ModifyAttackByStatus, RelicModel.AddTrigger] &&
                    relic.StatusAttackModifiers is [{ StatusId: "stealth", Team: "Monsters", Multiplier: 3, LateAttack: null }],
                ("f2c1e86b-ac5c-474f-8c3a-ebee76981fb8", "SoulSavior_DifficultyTier2") =>
                    relic.EffectTypes.Count == 12 && relic.EffectTypes.Take(11).All(type => type == RelicPercentageStatModel.Effect) &&
                    relic.EffectTypes[11] == RelicSpawnStatusScalingModel.Effect,
                ("e21a3bc5-0816-4bec-8d0d-9a1fe80b6308", "GrumpT3") =>
                    relic.EffectTypes is ["RelicEffectCardUpgrade"],
                ("75b688f5-daa0-487b-bf02-81d5ff014135", "WormgutT3") =>
                    relic.EffectTypes is ["RelicEffectModifyEnergyWhenFloorsOccupied", "RelicEffectChangeFloorCapacity"],
                ("c8c93ca2-014e-405c-8d86-7573f40c9520", "LilCapT3") =>
                    relic.EffectTypes is [RelicPileSpawnUpgradeModel.Effect],
                _ => false
            };
        }

        // Starstruck's original moon Daze fires after its damage has settled.
        // Native OnCast retains the dead drop-point object and its statistics;
        // it does not require that object to remain a live room occupant.
        internal static bool RetiredStarstruckTarget(CardInstanceState? card, IReadOnlyList<CardActionEffect> effects)
        {
            if (card?.DataId != "753f20a2-c625-47b3-be4b-8600b673841e" || !Present(card) ||
                effects.Count != 1 || effects[0].Type != "AddStatus" || effects[0].Target != "DropTargetCharacter" ||
                effects[0].Statuses.Count != 1 || effects[0].Statuses[0].Id != "dazed" || effects[0].Statuses[0].Stacks != 1)
                return false;
            CardUpgradeModifier[] triggers = card.Permanent.Upgrades.Concat(card.Temporary.Upgrades)
                .Where(upgrade => upgrade.Lifecycle?.Triggers.Any(trigger => trigger.Type == "OnCast") == true).ToArray();
            return triggers.Length == 1 && triggers[0].DataId == "12793a9c-fae4-42ab-80bb-c3274e681c19" && KnownPayload(triggers[0]);
        }

        // Each original Heavenfall upgrade creates one separate OnCast trigger.
        // Native resolves the selected room again between these triggers.
        internal static bool SeparateCastRooms(CardInstanceState card) =>
            card.DataId == "8757357b-c36f-476d-88de-b9a481d89fcb" && Present(card) &&
            card.Permanent.Upgrades.Concat(card.Temporary.Upgrades)
                .Where(upgrade => upgrade.Lifecycle?.Triggers.Count > 0)
                .All(upgrade => KnownPayload(upgrade) && upgrade.Lifecycle!.Triggers.Count == 1 &&
                    upgrade.Lifecycle.Triggers[0].Actions.Count == 1);

        private static bool CompatiblePhaseEnergyRelic(CombatRelicState relic)
        {
            if (relic.DataId != "70096a91-220a-4ab3-b8d0-b8fe8f3a819c" || relic.AssetKey != "MoonPhaseModifyEmber" ||
                relic.IsCovenant != false || relic.DisallowedInPlacementPhase != false ||
                !relic.EffectTypes.SequenceEqual(new[] { RelicResourceModel.MoonPhaseEnergy }) || relic.ResourceEffects?.Count != 1)
                return false;
            RelicResourceEffect effect = relic.ResourceEffects[0];
            if (effect.EffectIndex != 0 || effect.Type != RelicResourceModel.MoonPhaseEnergy || effect.ParamInt != 1 ||
                effect.ParamInt2 != 2 || effect.Amount != 1 || effect.CanApplyInPreviewMode ||
                effect.RequiredMutatorId != null || effect.Conditions.Count != 1) return false;
            RelicConditionState condition = effect.Conditions[0];
            return condition.Query.Type == "MoonPhase" && condition.Query.Duration == "ThisTurn" &&
                condition.Query.TypeMatchDataIds == null && condition.Query.SubtypeMatchDataIds == null &&
                condition.Query.SubtypeIsNone && condition.Query.Subtype == null && condition.Query.SpecificCardDataId == null &&
                condition.Query.SourceRawCost == null && !condition.Query.VariableCost && condition.Query.TargetTeam == "None" &&
                !condition.Query.CurrentCostCardModifiersOnly && condition.TrackTriggerCount && condition.Comparator == 6 &&
                condition.Value == 1 && !condition.AllowMultiple;
        }

        private static bool CompatiblePhaseHealRelic(CombatRelicState relic) =>
            relic.DataId == "6d977136-5aac-44fd-9843-54cf2a0bd01d" && relic.AssetKey == "MooncycleRestoreFriendlyHealth" &&
            relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
            relic.EffectTypes.SequenceEqual(new[] { RelicMoonPhaseHealModel.Effect }) &&
            relic.MoonPhaseHealRules?.Count == 1 && relic.MoonPhaseHealRules[0].EffectIndex == 0 &&
            relic.MoonPhaseHealRules[0].TargetPlayer && !relic.MoonPhaseHealRules[0].TargetEnemy &&
            relic.MoonPhaseHealRules[0].TargetMode == "WeakestAllRooms" && relic.MoonPhaseHealRules[0].RequiredSubtype == null &&
            relic.MoonPhaseHealRules[0].HealthAmount == 10 && relic.MoonPhaseHealRules[0].MoonPhaseMask == -1 &&
            relic.MoonPhaseHealRules[0].ConditionCount == 0;
        // This boundary covers spell-owned upgrades; living unit callbacks are separate.
        public static CardMoonUpgradeResult Update(CardInstanceState source, int phase, bool reset = false, bool preview = false, int roomMask = 0)
        {
            CardMaskDescriptor? descriptor = source.MaskDescriptor;
            if (!Present(source))
                return new CardMoonUpgradeResult(source);
            CardMoonUpgradeResult Reject(string reason) => new CardMoonUpgradeResult(null, reason);
            if (descriptor == null || descriptor.Definition.CardType != "Spell" || descriptor.SourceTraits == null || phase is not (1 or 2) || roomMask is not (0 or 1) ||
                descriptor.TemporaryTraits.Any(trait => trait.RuntimeType == Trait) || descriptor.PermanentReplacements.Any(rule => rule.OldName == Trait || rule.NewRuntimeType == Trait) ||
                source.Permanent.Upgrades.Concat(source.Temporary.Upgrades).Any(upgrade => upgrade.Lifecycle?.AddedTraits.Any(trait => trait.RuntimeType == Trait) == true))
                return Reject("Moon card upgrades require unchanged spell base traits and captured source parameters.");
            CardSourceTrait[] definitions = descriptor.SourceTraits.Where(trait => trait.Type == Trait).ToArray();
            int[] indices = descriptor.BaseTraits.Select((trait, index) => (trait, index)).Where(item => item.trait.RuntimeType == Trait).Select(item => item.index).ToArray();
            string[] expected = source.DataId switch
            {
                "108b9153-0236-4ba2-ad20-d03a991bbd57" => new[] { "328c86e6-19c4-4bf8-a717-4bae655edf2b" },
                "753f20a2-c625-47b3-be4b-8600b673841e" => new[] { "12793a9c-fae4-42ab-80bb-c3274e681c19" },
                "8757357b-c36f-476d-88de-b9a481d89fcb" => new[] { "9492665d-c631-41a8-9b87-5acd0b80bd91", HeavenfallFullMoonUpgrade },
                "87e45427-921e-45d3-b4c4-9c156a83cedf" => new[] { "6b7b5abc-4397-4e6e-9c25-3db5a7de0dd2", "3bbf752b-475b-4975-b3c7-b970f44a20b6" },
                "cbf4d65d-afdb-4fd8-a7ce-216d58a6b486" => new[] { "0c025567-26a8-4dae-8dca-5d49cef0e291" },
                _ => Array.Empty<string>()
            };
            if (indices.Length != definitions.Length || definitions.Length != expected.Length)
                return Reject("Original moon upgrade source/runtime trait count or identity differs.");
            CardInstanceState card = source;
            for (int position = 0; position < indices.Length; position++)
            {
                int index = indices[position]; descriptor = card.MaskDescriptor!;
                CardTraitValue trait = descriptor.BaseTraits[index]; CardSourceTrait definition = definitions[position];
                CardMoonUpgradeState? state = trait.MoonPhaseUpgradeState;
                if (state == null || definition.MoonPhaseUpgrade == null || trait.ParamInt != definition.Int || trait.DefinitionParamInt != definition.Int ||
                    trait.DeclaredName != Trait || trait.StackMode != 0 || definition.Int is not (1 or 2) || definition.Int2 is not (0 or 1) ||
                    definition.Int3 != 0 || definition.Str.Length != 0 || definition.Float != 0 || definition.Scaling || definition.TrackedValue != "MoonPhase" || definition.EntryDuration != "ThisTurn" ||
                    definition.MoonPhaseUpgrade.DataId != expected[position] || definition.Int != (expected.Length == 2 ? position + 1 : 2) ||
                    definition.Int2 != (source.DataId == "87e45427-921e-45d3-b4c4-9c156a83cedf" ? 1 : 0) ||
                    definition.Bool != (definition.MoonPhaseUpgrade.DataId != "9492665d-c631-41a8-9b87-5acd0b80bd91") ||
                    !KnownPayload(definition.MoonPhaseUpgrade) || !KnownPayload(state.Upgrade) || state.Upgrade.DataId != definition.MoonPhaseUpgrade.DataId)
                    return Reject("Missing or uncalibrated original moon upgrade payload/private state.");
                if (state.Upgrade.DataId == HeavenfallFullMoonUpgrade &&
                    state.Upgrade.Lifecycle!.Triggers[0].Actions[0].Type != definition.MoonPhaseUpgrade.Lifecycle!.Triggers[0].Actions[0].Type)
                    return Reject("Heavenfall full-moon source and runtime effect types differ.");
                if (preview && !reset) continue;
                // Native Exclusive uses a nonzero room override in place of
                // global phase; Additive accepts either. The original Gravity
                // traits are Exclusive, even when Eclipse exposes both phases
                // to ordinary character callbacks on the same floor.
                int effective = definition.Int2 == 1 && roomMask != 0 ? roomMask : phase | roomMask;
                bool active = !reset && (definition.Int & effective) != 0;
                if (!reset && state.Active == active) continue;
                CardUpgradeModifier upgrade = state.Upgrade;
                var bases = descriptor.BaseTraits.ToList(); var permanent = card.Permanent.Upgrades.ToList();
                var castEffects = descriptor.AuthoredCastEffects.ToList();
                var modified = new List<string>();
                if (active)
                {
                    CardUpgradeModifier? installed = permanent.FirstOrDefault(item => item.DataId == upgrade.DataId);
                    if (installed != null)
                    {
                        if (permanent.Count(item => item.DataId == upgrade.DataId) != 1 || !MatchesInstalledMoonCast(installed, upgrade, castEffects))
                            return Reject("Duplicate moon upgrades require reference-identity calibration.");
                    }
                    else
                    {
                        foreach (CardTraitValue added in upgrade.Lifecycle!.AddedTraits)
                            if (!CardExhaustModel.RefreshTraits(card).CombinedTraits!.Any(item => item.RuntimeType == added.RuntimeType))
                            { bases.Add(added); modified.Add(added.RuntimeType); }
                        CardLifecycleUpgrade lifecycle = WithModified(upgrade.Lifecycle, modified);
                        upgrade = upgrade.WithLifecycle(lifecycle); permanent.Add(upgrade);
                        castEffects.AddRange(lifecycle.Triggers.Where(trigger => trigger.Type == "OnCast").SelectMany(trigger => trigger.Effects));
                    }
                }
                else
                {
                    foreach (string removed in upgrade.Lifecycle!.TraitsModified)
                        bases.RemoveAll(item => item.RuntimeType == removed && item.Removable);
                    int removedIndex = permanent.FindIndex(item => item.DataId == upgrade.DataId);
                    if (removedIndex >= 0)
                    {
                        permanent.RemoveAt(removedIndex);
                        foreach (string effect in upgrade.Lifecycle.Triggers.Where(trigger => trigger.Type == "OnCast").SelectMany(trigger => trigger.Effects))
                            castEffects.Remove(effect);
                    }
                    upgrade = upgrade.WithLifecycle(upgrade.Lifecycle.ClearModified());
                }
                bases[index] = trait.WithMoonUpgrade(new CardMoonUpgradeState(active, true, upgrade));
                card = card.WithMaskDescriptor(descriptor.WithBaseTraits(bases).WithAuthoredCastEffects(castEffects));
                card = card.WithModifiers(new CardModifiers(card.Permanent.Offsets, permanent, card.Permanent.PersistentHealth,
                    card.Permanent.ExternalInteractions, card.Permanent.BoxedCards, card.Permanent.MergedEquipment), card.Temporary, refreshTraits: false);
                card = CardMagicPowerModel.Refresh(card, CardMagicPowerModel.Multiplier(CardExhaustModel.RefreshTraits(card).CombinedTraits!));
            }
            return new CardMoonUpgradeResult(card);
        }

        // A card copy can already carry this upgrade before its Moon trait first
        // refreshes. Native membership uses the definition ID and keeps the existing cast.
        private static bool MatchesInstalledMoonCast(CardUpgradeModifier installed, CardUpgradeModifier cached,
            IReadOnlyList<string> castEffects)
        {
            if (string.IsNullOrEmpty(cached.DataId) || cached.Lifecycle is not
                { AddedTraits.Count: 0, TraitsModified.Count: 0, Triggers: [{ Type: "OnCast", Effects: [var effect] }] } ||
                castEffects.Count(item => item == effect) != 1)
                return false;
            using var keys = new BattleStateKeys();
            return keys.SnapshotKey(installed) == keys.SnapshotKey(cached);
        }

        private static CardLifecycleUpgrade WithModified(CardLifecycleUpgrade source, IReadOnlyList<string> modified) => new CardLifecycleUpgrade(
            source.Values, source.AssetKey, source.Unique, source.RemoveOnDiscard, source.AddedTraits, source.RemovedRuntimeTypes,
            source.AvoidClobbering, modified, source.ReplacedAssets, source.Triggers, source.OriginalDamage, source.OriginalHeal, source.InstanceId);
        internal static bool KnownPayload(CardUpgradeModifier upgrade)
        {
            CardLifecycleUpgrade? life = upgrade.Lifecycle;
            if (life == null || !life.AvoidClobbering || life.RemovedRuntimeTypes.Count != 0 || life.ReplacedAssets.Count != 0 ||
                upgrade.ExternalInteractions.Count != 0 || upgrade.RemoveOnDiscard || upgrade.Unique || upgrade.ExcludeFromClones || upgrade.Statuses.Count != 0 ||
                upgrade.Stats.Damage != 0 || upgrade.Stats.Heal != 0 || upgrade.Stats.Cost != 0 || upgrade.Stats.Health != 0 || upgrade.Stats.Size != 0 ||
                upgrade.Stats.XCost != 0 || upgrade.Stats.EquipmentLimit != 0 || upgrade.Stats.UpgradeSlotCount != 0) return false;
            if (upgrade.DataId == "328c86e6-19c4-4bf8-a717-4bae655edf2b")
                return life.Triggers.Count == 0 && life.AddedTraits.Count == 1 && life.AddedTraits[0].RuntimeType == "CardTraitStrongerMagicPower" && life.AddedTraits[0].StackMode == 0;
            if (life.AddedTraits.Count != 0 || life.Triggers.Count != 1 || life.Triggers[0].Type != "OnCast" || life.Triggers[0].ExternalInteractions.Count != 0 || life.Triggers[0].Actions.Count != 1) return false;
            CardActionEffect effect = life.Triggers[0].Actions[0];
            return upgrade.DataId switch
            {
                "12793a9c-fae4-42ab-80bb-c3274e681c19" => effect.Type == "AddStatus" && effect.Target == "DropTargetCharacter" && effect.Statuses.Count == 1 && effect.Statuses[0].Id == "dazed" && effect.Statuses[0].Stacks == 1,
                "9492665d-c631-41a8-9b87-5acd0b80bd91" => effect.Type == "Damage" && effect.Target == "Room" && effect.Value == 80,
                HeavenfallFullMoonUpgrade => effect.Target == "Tower" && effect.Value == 80 &&
                    (effect.Type == "Damage" || MatchesHeavenfallFloorDamage(life.Triggers[0], effect)),
                "6b7b5abc-4397-4e6e-9c25-3db5a7de0dd2" => effect.Type == "Bump" && effect.Target == "LastTargetedCharacters" && effect.Value == -1,
                "3bbf752b-475b-4975-b3c7-b970f44a20b6" => effect.Type == "Bump" && effect.Target == "LastTargetedCharacters" && effect.Value == 1,
                "0c025567-26a8-4dae-8dca-5d49cef0e291" => effect.Type == "Damage" && effect.Target == "FrontInRoom" && effect.Value == 25,
                _ => false
            };
        }

        // Build 26650011 projects the full-moon callback through the existing
        // physical floor sweep. Older archives retain the original tower damage.
        private static bool MatchesHeavenfallFloorDamage(CardLifecycleTrigger trigger, CardActionEffect effect) =>
            trigger.Effects.Count == 1 && trigger.Effects[0] == "CardEffectDamageFloorByFloor" &&
            effect is
            {
                Type: FloorDamageModel.Effect, AllowEnemy: true, AllowPlayer: false, Range: null,
                Tests: { ShouldTest: true, FailToCast: false, CancelSubsequent: false, StrictTargets: false,
                    CanPlayAfterBossDead: true, MustHaveValidTargets: false, DevotionRequirement: 0, DevotionRequirementMax: 0 },
                Filters: { Health: "Both", RequiredStatuses.Count: 0, ExcludedStatuses.Count: 0, IgnoreBosses: false,
                    Subtype: "", ExcludedSubtypes.Count: 0, SelfHealthFilter: true },
                Statuses.Count: 0, Lifetime: "", Upgrade: null, Generation: null, OnlyIfNoEnemies: false,
                CooldownParameter: null, AbilityChange: null, CopyHeroStats: null, ScaleUpgrade: false, DoNotFullyRemove: null,
                TargetSubtype: "", TypedDraw: null, NextDrawUpgrade: null, RequiredGold: 0, GoldCostRequired: null,
                UseCardTraits: false, RequireEquipment: false, UseSelectedRoom: false, CountStatusOnlyOnTargets: false,
                SpawnFallbackUnit: null, DisallowStatusStackModifiers: false, SourceStatusMultiplier: null,
                StatusAdjustmentFilter: null, RemoveHalfStatusEffects: null, Overheal: null, CorruptionAdd: null,
                DamagePerHpLastAttacker: false, DamagePerHpIncludeArmor: false, RoomAttachment: null, Recursion: null,
                CardFilter: null, UpgradeFilters.Count: 0, NullTargetless: false, NullForwardSelf: false, ChooseDiscard: null,
                TransferAttackMultiplier: 0, StatusTransfer: null, UnitTriggerKind: null, HealDamageMultiplier: null,
                UnitReturn: null, EquipmentMerge: null, SuppressPyreRoomFocus: null, SpikeRecipe: null, IgnoreDualism: false,
                ExaltationHeal: null, SummonChoice: null, FriendlyMissingHealthAllFloors: null,
                DevotionPerLevel: null, DevotionLevelsPerGrant: null
            };
    }
}
