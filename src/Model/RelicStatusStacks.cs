using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    public sealed class RelicStatusStacks
    {
        public int EffectIndex { get; }
        public string SourceTeam { get; }
        public string StatusId { get; }
        public int AdditionalStacks { get; }
        public int AddCondition { get; }
        public string? TriggerStatusId { get; }
        public CombatStatus? AddedStatusDefinition { get; }
        public int? MultiplierPercent { get; }
        public bool ShouldSerializeMultiplierPercent() => MultiplierPercent.HasValue;
        public IReadOnlyList<RelicConditionState> Conditions { get; }
        public RelicStatusStacks(int effectIndex, string sourceTeam, string statusId, int additionalStacks,
            int addCondition, IReadOnlyList<RelicConditionState>? conditions = null,
            string? triggerStatusId = null, CombatStatus? addedStatusDefinition = null, int? multiplierPercent = null)
        {
            EffectIndex = effectIndex; SourceTeam = sourceTeam; StatusId = statusId;
            AdditionalStacks = additionalStacks; AddCondition = addCondition;
            TriggerStatusId = triggerStatusId; AddedStatusDefinition = addedStatusDefinition;
            MultiplierPercent = multiplierPercent;
            Conditions = Array.AsReadOnly((conditions ?? Array.Empty<RelicConditionState>()).ToArray());
        }
        internal RelicStatusStacks WithConditions(IReadOnlyList<RelicConditionState> conditions) =>
            new RelicStatusStacks(EffectIndex, SourceTeam, StatusId, AdditionalStacks, AddCondition, conditions,
                TriggerStatusId, AddedStatusDefinition, MultiplierPercent);
    }

    public static class RelicStatusStackModel
    {
        internal const string MultiplierEffect = "RelicEffectAddStatusEffectMultiplier";
        internal const string DoubleStatusEffectsId = "459c7ec3-9c35-4298-8873-bda051605210";

        private static readonly string[] RemovedStatusExclusions =
        { "CardEffectTransferAllStatusEffects", "CardEffectMultiplyStatusEffect", "CardEffectTransferAllStatusEffectsFromUnit" };

        // The observed callback responds only to Burnout removal. Moon status changes
        // and hand trait refreshes leave it idle.
        internal static bool IsCalibratedBurnoutLossRelic(CombatRelicState relic) =>
            relic.DataId == "85667d60-8053-4204-8c02-ba101dab7945" && relic.AssetKey == "RageOnBurnoutStackLoss" &&
            relic.IsCovenant == false && relic.DisallowedInPlacementPhase == false &&
            relic.EffectTypes.SequenceEqual(new[] { RelicModel.AddStatusOnOtherStatusRemoved }) &&
            (relic.StatusMagnitudes?.Count ?? 0) == 0 && relic.StatusStackAdditions?.Count == 1 &&
            relic.StatusStackAdditions[0] is { EffectIndex: 0, SourceTeam: "Monsters", StatusId: "buff",
                TriggerStatusId: "ephemeral", AdditionalStacks: 3, AddCondition: 0, Conditions.Count: 0,
                AddedStatusDefinition: { Id: "buff", Stacks: 3, ParamInt: 2 } } && Validate(relic) == null;

        internal static string? Validate(CombatRelicState relic)
        {
            if (ReferenceEquals(relic.GetDetailValidation(), RelicValidationCache.Valid)) return null;
            int[] indices = relic.EffectTypes.Select((type, index) => new { type, index })
                .Where(item => item.type == RelicModel.AddStatusOnApplied || item.type == RelicModel.AddStatusOnOtherStatusRemoved ||
                    item.type == MultiplierEffect)
                .Select(item => item.index).ToArray();
            if (!indices.SequenceEqual((relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>()).Select(rule => rule.EffectIndex)))
                return "Missing or unordered relic status-stack additions on " + relic.AssetKey + ".";
            foreach (RelicStatusStacks rule in relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>())
            {
                if (relic.EffectTypes[rule.EffectIndex] == MultiplierEffect)
                {
                    if (relic is not { DataId: DoubleStatusEffectsId, AssetKey: "DoubleStatusEffects", IsCovenant: false,
                        DisallowedInPlacementPhase: false, EffectTypes: [MultiplierEffect] } ||
                        rule is not { MultiplierPercent: 200, SourceTeam: "None", StatusId: "", AdditionalStacks: 0,
                            AddCondition: 0, TriggerStatusId: null, AddedStatusDefinition: null, Conditions.Count: 0 })
                        return "Unmodeled relic status-stack multiplier on " + relic.AssetKey + ".";
                    continue;
                }
                if (string.IsNullOrEmpty(rule.SourceTeam) || !RoomCombatModel.KnowsStatus(rule.StatusId) ||
                    rule.MultiplierPercent.HasValue ||
                    (rule.TriggerStatusId == null) != (relic.EffectTypes[rule.EffectIndex] == RelicModel.AddStatusOnApplied) ||
                    rule.TriggerStatusId != null && (!RoomCombatModel.KnowsStatus(rule.TriggerStatusId) ||
                        rule.AddedStatusDefinition?.Id != rule.StatusId || rule.Conditions.Count != 0))
                    return "Unmodeled relic status-stack definition on " + relic.AssetKey + ".";
            }
            return null;
        }

        private static bool ExcludesAdders(string? fromEffectType) => fromEffectType == "CardEffectTransferAllStatusEffects" ||
            fromEffectType == "CardEffectMultiplyStatusEffect" || fromEffectType == "CardEffectTransferAllStatusEffectsFromUnit";

        // Native value queries ignore outer conditions. Adders see the running
        // amount, while first-application tests see the unchanged target dictionary.
        public static int GetStacks(IReadOnlyList<CombatRelicState>? relics, string statusId, int incoming,
            CombatTeam? targetTeam, bool hasStatus, bool fromPermanentUpgrade = false, bool deferred = false,
            string? fromEffectType = null, bool includeAdders = true)
        {
            int total = MultiplyStacks(relics, statusId, incoming);
            if (!includeAdders || ExcludesAdders(fromEffectType)) return total;
            foreach (CombatRelicState relic in relics ?? Array.Empty<CombatRelicState>())
            foreach (RelicStatusStacks rule in relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>())
            {
                if (rule.TriggerStatusId != null || rule.MultiplierPercent.HasValue) continue;
                if (rule.StatusId != statusId || targetTeam.HasValue && rule.SourceTeam != "None" &&
                    rule.SourceTeam != (targetTeam == CombatTeam.Player ? "Monsters" : "Heroes")) continue;
                bool add = deferred ? fromPermanentUpgrade : !fromPermanentUpgrade &&
                    (rule.AddCondition == 1 ? total > 0 : rule.AddCondition == 2 ? targetTeam.HasValue && !hasStatus : true);
                if (add) total = unchecked(total + MultiplyStacks(relics, statusId, rule.AdditionalStacks));
            }
            return total;
        }

        private static int MultiplyStacks(IReadOnlyList<CombatRelicState>? relics, string statusId, int stacks)
        {
            if (statusId == "cooldown") return stacks;
            foreach (CombatRelicState relic in relics ?? Array.Empty<CombatRelicState>())
            foreach (RelicStatusStacks rule in relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>())
            {
                if (rule.MultiplierPercent is not int percent) continue;
                stacks = Math.Max(0, Scale(stacks, percent));
            }
            return stacks;
        }

        internal static int ScaleStatusRemoval(IReadOnlyList<CombatRelicState>? relics, int stacks)
        {
            foreach (CombatRelicState relic in relics ?? Array.Empty<CombatRelicState>())
            foreach (RelicStatusStacks rule in relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>())
                if (rule.MultiplierPercent is int percent) stacks = Scale(stacks, percent);
            return stacks;
        }

        private static int Scale(int stacks, int percent)
        {
            float scaled = stacks * (percent / 100f);
            return scaled is >= 2147483648f or < -2147483648f ? int.MinValue : (int)scaled;
        }

        internal static RoomCombatResult OnStatusRemoved(RoomCombatState source, int targetId, string statusId,
            ref int requestedStacks, string? fromEffectType, bool fromCardUpgrade = false)
        {
            if (source.Context?.Relics == null) return new RoomCombatResult(source, RoomOutcome.Exchanged, 0, new List<CombatEvent>());
            RoomCombatState state = source;
            var callbacks = new List<RoomCombatModel.QueuedCharacterTrigger>();
            foreach (CombatRelicState relic in source.Context.Relics)
            {
                string? error = Validate(relic);
                if (error != null) return Unsupported(error);
                foreach (RelicStatusStacks rule in relic.StatusStackAdditions ?? Array.Empty<RelicStatusStacks>())
                {
                    if ((fromCardUpgrade || fromEffectType == "CardEffectEnchant") && rule.MultiplierPercent is int percent)
                        requestedStacks = Scale(requestedStacks, percent);
                    if (rule.TriggerStatusId != statusId || RemovedStatusExclusions.Contains(fromEffectType ?? "", StringComparer.Ordinal)) continue;
                    CombatUnit? target = state.Units.FirstOrDefault(unit => unit.Id == targetId);
                    if (target == null) return Unsupported("Missing status removal target.");
                    if (rule.SourceTeam != "None" && rule.SourceTeam != (target.Team == CombatTeam.Player ? "Monsters" : "Heroes")) continue;
                    int amount = unchecked(rule.AdditionalStacks * requestedStacks);
                    RoomCombatResult added = StatusApplicationModel.ApplyRetained(state, targetId,
                        rule.AddedStatusDefinition!.WithStacks(amount), 0);
                    if (!added.Supported) return added;
                    state = added.State!;
                    callbacks.AddRange(added.PendingCallbacks);
                }
            }
            return new RoomCombatResult(state, RoomOutcome.Exchanged, 0, new List<CombatEvent>(), pendingCallbacks: callbacks);
        }

        internal static StatusScalingResult Notify(CombatContext? source, bool preview, string? fromEffectType)
        {
            if (source?.Relics == null) return new StatusScalingResult(source, 0);
            CombatContext context = source;
            // Both callbacks evaluate conditions before the status dictionary and
            // responsible-card statistics change. Only the adder callback records.
            for (int phase = 0; phase < 2; phase++)
            for (int relicIndex = 0; relicIndex < context.Relics!.Count; relicIndex++)
            {
                if (phase == 0)
                {
                    var passive = RelicConditionModel.EvaluatePassiveCardPlayConditions(context, context.Relics[relicIndex]);
                    if (!passive.Supported) return new StatusScalingResult(null, 0, passive.UnsupportedReason);
                    context = passive.Context;
                }
                var rules = context.Relics![relicIndex].StatusStackAdditions;
                if (rules == null) continue;
                for (int ruleIndex = 0; ruleIndex < rules.Count; ruleIndex++)
                {
                    RelicStatusStacks rule = context.Relics![relicIndex].StatusStackAdditions![ruleIndex];
                    if (rule.TriggerStatusId != null || rule.MultiplierPercent.HasValue) continue;
                    RelicConditionEvaluation checkedCondition = RelicConditionModel.Evaluate(context, rule.Conditions);
                    if (!checkedCondition.Supported) return new StatusScalingResult(null, 0, checkedCondition.UnsupportedReason);
                    context = checkedCondition.Context;
                    if (phase == 0 || !checkedCondition.Passed || preview || ExcludesAdders(fromEffectType)) continue;
                    RelicConditionRecord record = RelicConditionModel.Record(context, rule.Conditions);
                    if (!record.Supported) return new StatusScalingResult(null, 0, record.UnsupportedReason);
                    context = record.Context;
                    CombatRelicState relic = context.Relics![relicIndex];
                    var changedRules = relic.StatusStackAdditions!.ToArray();
                    changedRules[ruleIndex] = rule.WithConditions(record.Conditions);
                    var changedRelics = context.Relics.ToArray();
                    changedRelics[relicIndex] = relic.WithStatusStackAdditions(changedRules);
                    context = context.WithRelics(changedRelics);
                }
            }
            return new StatusScalingResult(context, 0);
        }

        private static RoomCombatResult Unsupported(string reason) => new(null, RoomOutcome.Unsupported, 0,
            new List<CombatEvent>(), reason);
    }
}
