using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    public sealed class TriggerCountModifier
    {
        public string Kind { get; }
        public int Value { get; }
        public TriggerCountModifier(string kind, int value) { Kind = kind; Value = value; }
    }

    public sealed class EquipmentTriggerDefinition
    {
        public string DataId { get; }
        public IReadOnlyList<string> Kinds { get; }
        public EquipmentTriggerDefinition(string dataId, IReadOnlyList<string> kinds)
        { DataId = dataId; Kinds = Array.AsReadOnly(kinds.ToArray()); }
    }

    // Registration-time native cache. Conditions are tested when registering the
    // relic, not each time a unit queries its fire count. Preserve that history.
    public sealed class TriggerCountState
    {
        private RelicValidationCache? validation;
        internal RelicValidationCache? GetValidation() => Volatile.Read(ref validation);
        internal void SetValidation(RelicValidationCache result) => Volatile.Write(ref validation, result);

        public IReadOnlyList<TriggerCountModifier> Modifiers { get; }
        public IReadOnlyList<string> EnemyAllowedKinds { get; }
        public IReadOnlyList<string> ExcludedCardTriggers { get; }
        // Only the original AttachEquipment parameter's character triggers grant
        // enemy eligibility; permanent/temporary card upgrades do not grant it.
        public IReadOnlyList<EquipmentTriggerDefinition> EquipmentDefinitions { get; }
        public BattleTriggerHistory? ReplayHistory { get; }
        public TriggerCountState(IReadOnlyList<TriggerCountModifier> modifiers, IReadOnlyList<string> enemyAllowedKinds,
            IReadOnlyList<string> excludedCardTriggers, IReadOnlyList<EquipmentTriggerDefinition> equipmentDefinitions,
            BattleTriggerHistory? replayHistory = null)
        {
            Modifiers = Array.AsReadOnly(modifiers.ToArray());
            EnemyAllowedKinds = Array.AsReadOnly(enemyAllowedKinds.ToArray());
            ExcludedCardTriggers = Array.AsReadOnly(excludedCardTriggers.ToArray());
            EquipmentDefinitions = Array.AsReadOnly(equipmentDefinitions.ToArray());
            ReplayHistory = replayHistory;
        }
        internal TriggerCountState WithReplayHistory(BattleTriggerHistory history) =>
            new TriggerCountState(Modifiers, EnemyAllowedKinds, ExcludedCardTriggers, EquipmentDefinitions, history);
    }

    internal static class TriggerCountModel
    {
        internal static string? Validate(TriggerCountState? state)
        {
            if (state == null) return null;
            if (state.GetValidation() is RelicValidationCache cached) return cached.Error;
            string? error = ValidateCore(state);
            state.SetValidation(error == null ? RelicValidationCache.Valid : new RelicValidationCache(error));
            return error;
        }

        private static string? ValidateCore(TriggerCountState state)
        {
            if (state.ReplayHistory is BattleTriggerHistory history &&
                (history.CapturedKinds.Distinct().Count() != history.CapturedKinds.Count ||
                 history.CapturedKinds.Any(kind => kind != "OnSpawn") ||
                 history.Batches.Any(batch => !history.CapturedKinds.Contains(batch.Kind) || batch.SpawnerCardId < 0 || batch.Effects.Count == 0)))
                return "Invalid or uncalibrated battle trigger history.";
            if (state.Modifiers.Any(item => string.IsNullOrEmpty(item.Kind)) ||
                state.Modifiers.Select(item => item.Kind).Distinct(StringComparer.Ordinal).Count() != state.Modifiers.Count ||
                state.EnemyAllowedKinds.Any(string.IsNullOrEmpty) || state.EnemyAllowedKinds.Distinct().Count() != state.EnemyAllowedKinds.Count ||
                state.ExcludedCardTriggers.Any(string.IsNullOrEmpty) || state.ExcludedCardTriggers.Distinct().Count() != state.ExcludedCardTriggers.Count ||
                state.EquipmentDefinitions.Any(item => string.IsNullOrEmpty(item.DataId) || item.Kinds.Any(string.IsNullOrEmpty)) ||
                state.EquipmentDefinitions.Select(item => item.DataId).Distinct().Count() != state.EquipmentDefinitions.Count)
                return "Invalid captured trigger count cache.";
            return null;
        }

        internal static int Query(CombatContext? context, CombatUnit unit, CombatTrigger trigger, out string? error, int roomModifier = 0)
        {
            error = null;
            TriggerCountState? state = context?.TriggerCounts;
            if (state == null) return trigger.FireCount; // Historical captures.
            if (!trigger.NoCountModifiersAllowed.HasValue)
            { error = "Missing native trigger count admission flag."; return 0; }
            if (unit.Team == CombatTeam.Enemy)
            {
                bool allowed = false;
                for (int i = 0; i < state.EnemyAllowedKinds.Count; i++)
                    if (state.EnemyAllowedKinds[i] == trigger.Kind) { allowed = true; break; }
                if (!allowed) return 1;
                if (unit.EquipmentCards == null)
                { error = "Missing attached equipment for enemy trigger count query."; return 0; }
                bool eligible = false;
                for (int e = 0; e < unit.EquipmentCards.Count; e++)
                {
                    CardInstanceState? card = context!.FindCard(unit.EquipmentCards[e]);
                    EquipmentTriggerDefinition? definition = null;
                    if (card != null)
                    {
                        for (int d = 0; d < state.EquipmentDefinitions.Count; d++)
                            if (state.EquipmentDefinitions[d].DataId == card.DataId) { definition = state.EquipmentDefinitions[d]; break; }
                    }
                    if (definition == null)
                    { error = "Missing original equipment trigger definition."; return 0; }
                    for (int k = 0; k < definition.Kinds.Count; k++)
                        if (definition.Kinds[k] == trigger.Kind) { eligible = true; break; }
                }
                if (!eligible) return 1;
            }
            if (trigger.NoCountModifiersAllowed == true) return 1;
            int modifier = 0;
            for (int i = 0; i < state.Modifiers.Count; i++)
                if (state.Modifiers[i].Kind == trigger.Kind) { modifier = state.Modifiers[i].Value; break; }
            return unchecked(1 + roomModifier + modifier);
        }

        internal static CombatUnit Refresh(CombatContext? context, CombatUnit unit, out string? error, Func<string, int>? roomModifier = null)
        {
            error = null;
            if (context?.TriggerCounts == null || unit.Triggers.Count == 0) return unit;
            CombatTrigger[]? triggers = null;
            for (int index = 0; index < unit.Triggers.Count; index++)
            {
                CombatTrigger current = unit.Triggers[index];
                int count = Query(context, unit, current, out error, roomModifier?.Invoke(current.Kind) ?? 0);
                if (error != null) return unit;
                if (count == current.FireCount) continue;
                triggers ??= unit.Triggers.ToArray();
                triggers[index] = current.WithFireCount(count);
            }
            return triggers != null ? unit.WithTriggers(triggers) : unit;
        }
    }
}
