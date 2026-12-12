using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    public sealed class RoomMagicPower
    {
        public int RoomIndex { get; }
        public CombatTeam Team { get; }
        public int Value { get; }
        public ConduitRoomState? Conduit { get; }
        public RoomMagicPower(int roomIndex, CombatTeam team, int value, ConduitRoomState? conduit = null)
        { RoomIndex = roomIndex; Team = team; Value = value; Conduit = conduit; }
    }

    // Shared outputs of unit effects. The room and train phases carry this state forward.
    public sealed class CombatContext
    {
        private static readonly IReadOnlyList<CardUpgradeModifier> EmptyUpgrades = Array.AsReadOnly(Array.Empty<CardUpgradeModifier>());
        private RelicValidationCache? relicContextValidation;
        private RelicValidationCache? relicsListValidation;
        internal RelicValidationCache? GetRelicContextValidation() => Volatile.Read(ref relicContextValidation);
        internal void SetRelicContextValidation(RelicValidationCache result) => Volatile.Write(ref relicContextValidation, result);
        internal RelicValidationCache? GetRelicsListValidation() => Volatile.Read(ref relicsListValidation);
        internal void SetRelicsListValidation(RelicValidationCache result) => Volatile.Write(ref relicsListValidation, result);

        public CardCycleState Cards { get; private set; }
        public UnityRng BattleRng { get; private set; }
        public int Gold { get; private set; }
        public int NextCardId { get; private set; }
        public int MaxHandSize { get; }
        public IReadOnlyList<CombatStatus> StatusRules { get; }
        public BattleStatistics? Statistics { get; private set; }
        public IReadOnlyList<CardInstanceState>? CardInstances { get; private set; }
        // Identity store for observed cards, including references retained after ClearCards.
        // Membership here does not make a card owned or playable.
        public IReadOnlyList<CardInstanceState>? CardRegistry { get; private set; }
        public bool? AllScenarioBossesDead { get; private set; }
        public IReadOnlyList<CardUpgradeModifier>? NextAddedTemporaryUpgrades { get; private set; }
        // Shared with room/effect resolution; null identifies legacy captures without this state.
        public IReadOnlyList<CardPileState>? OtherPiles { get; private set; }
        public StatisticQueryFrame? QueryFrame { get; private set; }
        // Native kill-camera activation gates clearing once, including nested terminal deaths.
        // Null preserves captures made before this state was observed.
        public bool? KillCamActivated { get; }
        public IReadOnlyList<RoomMagicPower>? MagicPower { get; private set; }
        public bool? IsolatedBattlePreview { get; }
        public BattleEnergyState? EnergyState { get; private set; }
        public IReadOnlyList<RoomCapacityState>? RoomCapacities { get; private set; }
        public IReadOnlyList<AbilityCardCacheEntry>? AbilityCardCache { get; }
        public int? LastAbilityActivatorUnitId { get; private set; }
        public int? LastSpawnedUnitId { get; private set; }
        // Shared by card/character effects; null preserves legacy captures.
        public int? NextUnitId { get; private set; }
        public BattleSpawnPoints? SpawnPoints { get; private set; }
        public TriggeredSummonCatalog? SummonCatalog { get; private set; }
        public EnchantmentWorld? Enchantments { get; private set; }
        public IReadOnlyList<string>? PurifyBlockedTriggers { get; }
        public IReadOnlyList<CombatRelicState>? Relics { get; private set; }
        public TriggerCountState? TriggerCounts { get; private set; }
        public BattleResourceState? Resources { get; private set; }
        public MixRuntimeState? MixState { get; private set; }
        // Null identifies captures without detached/dead private Conduit trackers.
        public IReadOnlyList<RetainedConduitState>? ConduitRetained { get; private set; }
        public IReadOnlyList<string>? PermanentlyDisabledAbilities { get; private set; }
        // Canonical live linked-boss roster, independent of UI preview copies.
        public LifeLinkContext? LifeLinks { get; private set; }
        public bool ShouldSerializeLifeLinks() => LifeLinks != null;
        public CombatContext(CardCycleState cards, UnityRng battleRng, int gold, int nextCardId, int maxHandSize,
            IReadOnlyList<CombatStatus>? statusRules = null, BattleStatistics? statistics = null, IReadOnlyList<CardInstanceState>? cardInstances = null,
            IReadOnlyList<CardInstanceState>? cardRegistry = null, bool? allScenarioBossesDead = null,
            IReadOnlyList<CardUpgradeModifier>? nextAddedTemporaryUpgrades = null, IReadOnlyList<CardPileState>? otherPiles = null,
            StatisticQueryFrame? queryFrame = null, bool? killCamActivated = null, IReadOnlyList<RoomMagicPower>? magicPower = null,
            bool? isolatedBattlePreview = null, BattleEnergyState? energyState = null, IReadOnlyList<RoomCapacityState>? roomCapacities = null,
            IReadOnlyList<AbilityCardCacheEntry>? abilityCardCache = null, int? lastAbilityActivatorUnitId = null,
            IReadOnlyList<string>? permanentlyDisabledAbilities = null, int? lastSpawnedUnitId = null, int? nextUnitId = null, BattleSpawnPoints? spawnPoints = null,
            TriggeredSummonCatalog? summonCatalog = null, EnchantmentWorld? enchantments = null,
            IReadOnlyList<string>? purifyBlockedTriggers = null, IReadOnlyList<CombatRelicState>? relics = null,
            TriggerCountState? triggerCounts = null, BattleResourceState? resources = null,
            MixRuntimeState? mixState = null, IReadOnlyList<RetainedConduitState>? conduitRetained = null,
            LifeLinkContext? lifeLinks = null)
        { Cards = cards; BattleRng = battleRng; Gold = gold; NextCardId = nextCardId; MaxHandSize = maxHandSize;
            StatusRules = Array.AsReadOnly((statusRules ?? Array.Empty<CombatStatus>()).ToArray());
            CardInstances = cardInstances == null ? null : Array.AsReadOnly(cardInstances.OrderBy(card => card.InstanceId).ToArray());
            Statistics = CardInstances == null ? statistics : statistics?.WithOwnedCards(CardInstances);
            CardRegistry = cardRegistry == null ? null : Array.AsReadOnly(cardRegistry.Concat(cardInstances ?? Array.Empty<CardInstanceState>())
                .GroupBy(card => card.InstanceId).Select(group => group.Last()).OrderBy(card => card.InstanceId).ToArray());
            AllScenarioBossesDead = allScenarioBossesDead;
            NextAddedTemporaryUpgrades = nextAddedTemporaryUpgrades == null ? null : Array.AsReadOnly(nextAddedTemporaryUpgrades.ToArray());
            OtherPiles = otherPiles == null ? null : Array.AsReadOnly(otherPiles.ToArray()); QueryFrame = queryFrame; KillCamActivated = killCamActivated;
            MagicPower = magicPower == null ? null : Array.AsReadOnly(magicPower.OrderBy(room => room.RoomIndex).ThenBy(room => room.Team).ToArray());
            IsolatedBattlePreview = isolatedBattlePreview; EnergyState = energyState;
            RoomCapacities = roomCapacities == null ? null : Array.AsReadOnly(roomCapacities.OrderBy(room => room.RoomIndex).ToArray());
            AbilityCardCache = abilityCardCache == null ? null : Array.AsReadOnly(abilityCardCache.OrderBy(entry => entry.DataId, StringComparer.Ordinal).ToArray());
            LastAbilityActivatorUnitId = lastAbilityActivatorUnitId; LastSpawnedUnitId = lastSpawnedUnitId;
            NextUnitId = nextUnitId; SpawnPoints = spawnPoints; SummonCatalog = summonCatalog;
            Enchantments = enchantments;
            PurifyBlockedTriggers = purifyBlockedTriggers == null ? null : Array.AsReadOnly(purifyBlockedTriggers.ToArray());
            Relics = relics == null ? null : Array.AsReadOnly(relics.ToArray());
            TriggerCounts = triggerCounts;
            Resources = resources;
            MixState = mixState;
            LifeLinks = lifeLinks;
            ConduitRetained = conduitRetained == null ? null : Array.AsReadOnly(conduitRetained
                .OrderBy(value => value.Contributor.UnitId).ToArray());
            PermanentlyDisabledAbilities = permanentlyDisabledAbilities == null ? null : Array.AsReadOnly(permanentlyDisabledAbilities.ToArray()); }
        // The public constructor already owns and canonicalizes these collections.
        // Each fork changes a single field before publishing the copy.
        private CombatContext Copy()
        {
            var copy = (CombatContext)MemberwiseClone();
            copy.relicContextValidation = null;
            return copy;
        }

        internal CombatContext WithLifeLinks(LifeLinkContext? world)
        {
            var copy = Copy();
            copy.LifeLinks = world;
            return copy;
        }
        internal CombatContext WithConduitRetained(IReadOnlyList<RetainedConduitState>? retained)
        {
            var copy = Copy();
            copy.ConduitRetained = retained == null ? null : Array.AsReadOnly(retained.OrderBy(value => value.Contributor.UnitId).ToArray());
            return copy;
        }
        internal CombatContext WithRelics(IReadOnlyList<CombatRelicState>? relics)
        {
            var copy = Copy();
            copy.Relics = relics == null ? null : Array.AsReadOnly(relics.ToArray());
            copy.relicsListValidation = null;
            return copy;
        }
        internal CombatContext WithTriggerCounts(TriggerCountState counts)
        {
            var copy = Copy();
            copy.TriggerCounts = counts;
            return copy;
        }
        internal CombatContext WithResources(BattleResourceState? resources)
        {
            var copy = Copy();
            copy.Resources = resources;
            return copy;
        }
        internal CombatContext WithEnchantments(EnchantmentWorld? world)
        {
            var copy = Copy();
            copy.Enchantments = world;
            return copy;
        }
        internal CombatContext WithNextCardId(int nextCardId)
        {
            var copy = Copy();
            copy.NextCardId = nextCardId;
            return copy;
        }
        internal CombatContext WithSummonCatalog(TriggeredSummonCatalog catalog)
        {
            var copy = Copy();
            copy.SummonCatalog = catalog;
            return copy;
        }
        internal CombatContext WithNextUnitId(int nextUnitId)
        {
            var copy = Copy();
            copy.NextUnitId = nextUnitId;
            return copy;
        }
        internal CombatContext WithSpawnPoints(BattleSpawnPoints spawnPoints)
        {
            var copy = Copy();
            copy.SpawnPoints = spawnPoints;
            return ConduitModel.Physical(this, copy);
        }
        internal CombatContext WithLastSpawned(int? unitId)
        {
            var copy = Copy();
            copy.LastSpawnedUnitId = unitId;
            return copy;
        }
        internal CombatContext WithAbilityActivator(int? unitId)
        {
            var copy = Copy();
            copy.LastAbilityActivatorUnitId = unitId;
            return copy;
        }
        internal CombatContext WithRoomCapacities(IReadOnlyList<RoomCapacityState> capacities)
        {
            var copy = Copy();
            copy.RoomCapacities = capacities == null ? null : Array.AsReadOnly(capacities.OrderBy(room => room.RoomIndex).ToArray());
            return copy;
        }
        internal CombatContext WithEnergyState(BattleEnergyState state)
        {
            var copy = Copy();
            copy.EnergyState = state;
            return copy;
        }
        internal CombatContext WithQueryFrame(StatisticQueryFrame? frame)
            => ConduitModel.Select(WithSnapshotQueryFrame(frame), QueryFrame?.SelectedRoomIndex, frame?.SelectedRoomIndex);
        internal CombatContext WithSnapshotQueryFrame(StatisticQueryFrame? frame)
        {
            // Project snapshot metadata without executing a room selection callback.
            var copy = Copy();
            copy.QueryFrame = frame;
            return copy;
        }
        internal CombatContext WithMagicPower(IReadOnlyList<RoomMagicPower> power)
        {
            var copy = Copy();
            copy.MagicPower = power == null ? null : Array.AsReadOnly(power.OrderBy(room => room.RoomIndex).ThenBy(room => room.Team).ToArray());
            return copy;
        }
        internal CombatContext WithStatistics(BattleStatistics? statistics)
        {
            BattleStatistics? next = CardInstances == null ? statistics : statistics?.WithOwnedCards(CardInstances);
            if (ReferenceEquals(next, Statistics)) return this;
            var copy = Copy();
            copy.Statistics = next;
            return copy;
        }
        internal CombatContext WithCardInstances(IReadOnlyList<CardInstanceState>? instances)
        {
            var copy = Copy();
            copy.CardInstances = instances == null ? null : Array.AsReadOnly(instances.OrderBy(card => card.InstanceId).ToArray());
            copy.Statistics = copy.CardInstances == null ? Statistics : Statistics?.WithOwnedCards(copy.CardInstances);
            if (CardRegistry != null)
                copy.CardRegistry = Array.AsReadOnly(CardRegistry.Concat(instances ?? Array.Empty<CardInstanceState>())
                    .GroupBy(card => card.InstanceId).Select(group => group.Last()).OrderBy(card => card.InstanceId).ToArray());
            return copy;
        }
        internal CombatContext FinishCardPlay(CardCycleState cards, BattleStatistics? statistics,
            IReadOnlyList<CardInstanceState>? resolvedInstances, IReadOnlyList<CardPileState>? piles,
            StatisticQueryFrame? queryFrame)
        {
            var copy = Copy();
            copy.Cards = cards;
            copy.CardInstances = resolvedInstances == null ? null : Array.AsReadOnly(resolvedInstances.OrderBy(card => card.InstanceId).ToArray());
            copy.Statistics = copy.CardInstances == null ? statistics : statistics?.WithOwnedCards(copy.CardInstances);
            if (CardRegistry != null)
                copy.CardRegistry = Array.AsReadOnly(CardRegistry.Concat(resolvedInstances ?? Array.Empty<CardInstanceState>())
                    .GroupBy(card => card.InstanceId).Select(group => group.Last()).OrderBy(card => card.InstanceId).ToArray());
            copy.OtherPiles = OtherPiles == null ? null : piles == null ? null : Array.AsReadOnly(piles.ToArray());
            copy.QueryFrame = queryFrame;
            return copy;
        }
        internal CombatContext AddCreatedCard(CardCycleState cards, UnityRng rng, int nextCardId,
            BattleStatistics? statistics, CardInstanceState added)
        {
            var copy = Copy();
            copy.Cards = cards;
            copy.BattleRng = rng;
            copy.NextCardId = nextCardId;
            if (CardInstances != null)
            {
                var nextInstances = new CardInstanceState[CardInstances.Count + 1];
                int i = 0;
                while (i < CardInstances.Count && CardInstances[i].InstanceId <= added.InstanceId) { nextInstances[i] = CardInstances[i]; i++; }
                nextInstances[i] = added;
                for (; i < CardInstances.Count; i++) nextInstances[i + 1] = CardInstances[i];
                copy.CardInstances = Array.AsReadOnly(nextInstances);
                copy.Statistics = statistics?.WithOwnedCards(copy.CardInstances);
            }
            else copy.Statistics = statistics;
            if (CardRegistry != null)
                copy.CardRegistry = Array.AsReadOnly(CardRegistry.Concat(copy.CardInstances ?? Array.Empty<CardInstanceState>())
                    .GroupBy(card => card.InstanceId).Select(group => group.Last()).OrderBy(card => card.InstanceId).ToArray());
            copy.NextAddedTemporaryUpgrades = NextAddedTemporaryUpgrades == null ? null : EmptyUpgrades;
            return copy;
        }
        internal CombatContext WithCardRegistry(IReadOnlyList<CardInstanceState>? registry)
        {
            var copy = Copy();
            copy.CardRegistry = registry == null ? null : Array.AsReadOnly(registry.Concat(CardInstances ?? Array.Empty<CardInstanceState>())
                .GroupBy(card => card.InstanceId).Select(group => group.Last()).OrderBy(card => card.InstanceId).ToArray());
            return copy;
        }
        private static CardInstanceState? BinaryFindCard(IReadOnlyList<CardInstanceState>? list, int id)
        {
            if (list == null || list.Count == 0) return null;
            int low = 0, high = list.Count - 1;
            while (low <= high)
            {
                int mid = low + ((high - low) >> 1);
                int current = list[mid].InstanceId;
                if (current == id)
                {
                    while (mid > 0 && list[mid - 1].InstanceId == id) mid--;
                    return list[mid];
                }
                if (current < id) low = mid + 1;
                else high = mid - 1;
            }
            return null;
        }
        private static IReadOnlyList<CardInstanceState>? ReplaceCard(IReadOnlyList<CardInstanceState>? list, CardInstanceState changed, out bool modified)
        {
            modified = false;
            if (list == null) return null;
            int count = list.Count;
            int targetId = changed.InstanceId;
            CardInstanceState[]? next = null;
            for (int i = 0; i < count; i++)
            {
                CardInstanceState item = list[i];
                if (item.InstanceId == targetId && !ReferenceEquals(item, changed))
                {
                    if (next == null)
                    {
                        next = new CardInstanceState[count];
                        for (int j = 0; j < i; j++) next[j] = list[j];
                    }
                    next[i] = changed;
                    modified = true;
                }
                else if (next != null) next[i] = item;
            }
            return next == null ? list : Array.AsReadOnly(next);
        }
        internal CardInstanceState? FindCard(int id) => BinaryFindCard(CardInstances, id) ?? BinaryFindCard(CardRegistry, id);
        internal CombatContext WithPermanentlyDisabledAbilities(IReadOnlyList<string> abilities)
        {
            var copy = Copy();
            copy.PermanentlyDisabledAbilities = abilities == null ? null : Array.AsReadOnly(abilities.ToArray());
            return copy;
        }
        internal CombatContext WithCard(CardInstanceState changed)
        {
            IReadOnlyList<CardInstanceState>? instances = ReplaceCard(CardInstances, changed, out bool instancesChanged);
            IReadOnlyList<CardInstanceState>? registry = ReplaceCard(CardRegistry, changed, out bool registryChanged);
            if (!instancesChanged && !registryChanged) return this;
            var copy = Copy();
            copy.CardInstances = instances;
            copy.CardRegistry = registry;
            return copy;
        }
        internal CombatContext WithBossesDead()
        {
            if (!AllScenarioBossesDead.HasValue || AllScenarioBossesDead.Value) return this;
            var copy = Copy();
            copy.AllScenarioBossesDead = true;
            return copy;
        }
        internal BattleStatistics? LiveStatistics => CardInstances?.Count == 0 ? Statistics?.RefreshDeckAfterCardTerminal() : Statistics;
        internal CombatContext WithBattleRng(UnityRng rng)
        {
            var copy = Copy();
            copy.BattleRng = rng;
            return copy;
        }
        internal CombatContext WithCards(CardCycleState cards)
        {
            var copy = Copy();
            copy.Cards = cards;
            return copy;
        }
        internal CombatContext WithOtherPiles(IReadOnlyList<CardPileState> piles)
        {
            if (OtherPiles == null) return this;
            var copy = Copy();
            copy.OtherPiles = piles == null ? null : Array.AsReadOnly(piles.ToArray());
            return copy;
        }
        internal CombatContext AfterCardEffects()
        {
            if ((NextAddedTemporaryUpgrades == null || NextAddedTemporaryUpgrades.Count == 0) &&
                (Cards.NextDrawUpgrades == null || Cards.NextDrawUpgrades.Count == 0)) return this;
            var copy = Copy();
            copy.Cards = NextDrawUpgradeModel.Clear(Cards);
            copy.NextAddedTemporaryUpgrades = NextAddedTemporaryUpgrades == null ? null : EmptyUpgrades;
            return copy;
        }
        internal CombatContext WithGold(int gold)
        {
            var copy = Copy();
            copy.Gold = gold;
            return copy;
        }
        internal CombatContext WithMixState(MixRuntimeState mixState)
        {
            var copy = Copy();
            copy.MixState = mixState;
            return copy;
        }
    }

    public sealed class CombatEffect
    {
        public string Type { get; }
        public int Value { get; }
        public int Counter { get; }
        public string Destination { get; }
        public int Count { get; }
        public IReadOnlyList<string> CardPool { get; }
        public bool SkipDuplicateInHand { get; }
        public CardGenerationRule? Generation { get; }
        public CardActionEffect? UnitUpgrade { get; }
        public CardActionEffect? Action { get; }
        // Null disables scaling; otherwise native reads stacks from the triggering unit.
        public string? DamageStatusMultiplier { get; }
        public TriggeredStatusScaling? StatusScaling { get; }
        public TriggeredSummonRule? Summon { get; }
        public EnchantmentRule? Enchantment { get; }
        // Null is an uninitialized native Jack-in-the-Box pool; empty is exhausted.
        public IReadOnlyList<int>? BoxedPool { get; }
        public CombatEffect(string type, int value, int counter, string destination, int count,
            IReadOnlyList<string> cardPool, bool skipDuplicateInHand, CardGenerationRule? generation = null,
            CardActionEffect? unitUpgrade = null, CardActionEffect? action = null, string? damageStatusMultiplier = null,
            TriggeredStatusScaling? statusScaling = null, TriggeredSummonRule? summon = null, EnchantmentRule? enchantment = null,
            IReadOnlyList<int>? boxedPool = null)
        {
            Type = type; Value = value;
            // Every remaining count <= 1 despawns on the next application. Native UI previews can
            // decrement the private counter below zero; canonicalize only those equivalent states.
            Counter = type == "CardEffectDespawnCharacter" ? Math.Max(1, counter) : counter;
            // Only generated-card effects interpret this parameter as a pile destination.
            Destination = type is "CardEffectAddBattleCard" or "CardEffectAddRunCard" ? destination : ""; Count = count;
            CardPool = Array.AsReadOnly(cardPool.ToArray()); SkipDuplicateInHand = skipDuplicateInHand;
            Generation = generation; UnitUpgrade = unitUpgrade; Action = action; DamageStatusMultiplier = damageStatusMultiplier; StatusScaling = statusScaling; Summon = summon;
            Enchantment = enchantment; BoxedPool = boxedPool == null ? null : Array.AsReadOnly(boxedPool.ToArray());
        }
        internal CombatEffect WithAction(CardActionEffect action) => new CombatEffect(Type, Value, Counter,
            Destination, Count, CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, action, DamageStatusMultiplier, StatusScaling, Summon, Enchantment, BoxedPool);
        internal CombatEffect WithCounter(int counter) => new CombatEffect(Type, Value, counter,
            Destination, Count, CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, Action, DamageStatusMultiplier, StatusScaling, Summon, Enchantment, BoxedPool);
        internal CombatEffect WithSummon(TriggeredSummonRule summon) => new CombatEffect(Type, Value, Counter,
            Destination, Count, CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, Action, DamageStatusMultiplier, StatusScaling, summon, Enchantment, BoxedPool);
        internal CombatEffect WithEnchantment(EnchantmentRule enchantment) => new CombatEffect(Type, Value, Counter,
            Destination, Count, CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, Action, DamageStatusMultiplier, StatusScaling, Summon, enchantment, BoxedPool);
        internal CombatEffect WithBoxedPool(IReadOnlyList<int> pool) => new CombatEffect(Type, Value, Counter,
            Destination, Count, CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, Action, DamageStatusMultiplier, StatusScaling, Summon, Enchantment, pool);
        internal CombatEffect WithActionValue(int value) => new CombatEffect(Type, value, Counter, Destination, Count,
            CardPool, SkipDuplicateInHand, Generation, UnitUpgrade, Action == null ? null : new CardActionEffect(Action.Type,
                Action.Target, value, Action.AllowEnemy, Action.AllowPlayer, Action.Statuses, Action.Upgrade, Action.Lifetime,
                Action.Tests, Action.Range, Action.Filters, Action.Generation, Action.OnlyIfNoEnemies, Action.CooldownParameter,
                Action.AbilityChange, Action.CopyHeroStats, Action.ScaleUpgrade, Action.DoNotFullyRemove,
                Action.TargetSubtype, Action.TypedDraw, Action.NextDrawUpgrade, Action.RequiredGold, Action.GoldCostRequired,
                Action.UseCardTraits, Action.RequireEquipment, Action.UseSelectedRoom, Action.CountStatusOnlyOnTargets,
                Action.SpawnFallbackUnit, Action.DisallowStatusStackModifiers,
                damagePerHpLastAttacker: Action.DamagePerHpLastAttacker,
                damagePerHpIncludeArmor: Action.DamagePerHpIncludeArmor,
                roomAttachment: Action.RoomAttachment, recursion: Action.Recursion, overheal: Action.Overheal,
                corruptionAdd: Action.CorruptionAdd, chooseDiscard: Action.ChooseDiscard,
                transferAttackMultiplier: Action.TransferAttackMultiplier), DamageStatusMultiplier, StatusScaling, Summon, Enchantment, BoxedPool);
    }

    public sealed class CombatTriggerOrigin
    {
        public string UpgradeId { get; }
        public int EquipmentCardId { get; }
        public bool IsFromEquipment { get; }
        public bool OnlyIfEquipped { get; }
        public CombatTriggerOrigin(string upgradeId, int equipmentCardId, bool isFromEquipment, bool onlyIfEquipped)
        { UpgradeId = upgradeId; EquipmentCardId = equipmentCardId; IsFromEquipment = isFromEquipment; OnlyIfEquipped = onlyIfEquipped; }
    }

    public sealed class CombatTriggerConditions
    {
        public IReadOnlyList<string> RequiredStatuses { get; }
        public IReadOnlyList<string> RequiredDyingStatuses { get; }
        public CombatTriggerConditions(IReadOnlyList<string> requiredStatuses, IReadOnlyList<string> requiredDyingStatuses)
        { RequiredStatuses = Array.AsReadOnly(requiredStatuses.ToArray()); RequiredDyingStatuses = Array.AsReadOnly(requiredDyingStatuses.ToArray()); }
    }

    public sealed class CombatTrigger
    {
        public string Kind { get; }
        public bool Once { get; }
        public bool HasTriggered { get; }
        public bool IgnoreSilence { get; }
        public int FireCount { get; }
        public IReadOnlyList<CombatEffect> Effects { get; }
        public bool? SkipDuringDeployment { get; }
        public int? TriggerAtThreshold { get; }
        public CombatTriggerOrigin? Origin { get; }
        // Per-unit allocation survives list shifts and removal; null denotes a legacy capture.
        public int? StateId { get; }
        // Native conditional-source membership is separate from the one-shot flag.
        public bool? DeathwishActive { get; }
        // Null preserves legacy front-position Deathwish and Vanguard captures.
        // New health-based Deathwish must never be inferred from its old name.
        public string? ActivationCondition { get; }
        public CombatTriggerConditions? Conditions { get; }
        public bool RemoveOnRelentlessChange { get; }
        public bool? NoCountModifiersAllowed { get; }
        public bool? SuppressTriggerNotification { get; }
        // Immutable copies retain the native trigger object's identity inside an engine.
        // This token is local to an in-memory branch and is never serialized.
        internal object Identity { get; }
        public CombatTrigger(string kind, bool once, bool hasTriggered, bool ignoreSilence,
            int fireCount, IReadOnlyList<CombatEffect> effects, bool? skipDuringDeployment = null, int? triggerAtThreshold = null,
            CombatTriggerOrigin? origin = null, int? stateId = null, CombatTriggerConditions? conditions = null,
            bool removeOnRelentlessChange = false, bool? noCountModifiersAllowed = null, bool? deathwishActive = null,
            bool? suppressTriggerNotification = null, string? activationCondition = null)
        {
            Kind = kind; Once = once; HasTriggered = hasTriggered; IgnoreSilence = ignoreSilence;
            FireCount = fireCount; Effects = Array.AsReadOnly(effects.ToArray()); SkipDuringDeployment = skipDuringDeployment;
            TriggerAtThreshold = triggerAtThreshold;
            Origin = origin;
            StateId = stateId;
            DeathwishActive = deathwishActive ?? (DeathwishModel.CallbackKinds.Contains(kind) ? false : (bool?)null);
            ActivationCondition = activationCondition;
            Conditions = conditions;
            RemoveOnRelentlessChange = removeOnRelentlessChange;
            NoCountModifiersAllowed = noCountModifiersAllowed;
            SuppressTriggerNotification = suppressTriggerNotification;
            Identity = new object();
        }
        private CombatTrigger(CombatTrigger source, bool hasTriggered, IReadOnlyList<CombatEffect> effects, int? stateId,
            int? fireCount = null, bool? deathwishActive = null)
        {
            Kind = source.Kind; Once = source.Once; HasTriggered = hasTriggered; IgnoreSilence = source.IgnoreSilence;
            FireCount = fireCount ?? source.FireCount; Effects = Array.AsReadOnly(effects.ToArray()); SkipDuringDeployment = source.SkipDuringDeployment;
            TriggerAtThreshold = source.TriggerAtThreshold; Origin = source.Origin; Identity = source.Identity; StateId = stateId;
            DeathwishActive = deathwishActive ?? source.DeathwishActive; ActivationCondition = source.ActivationCondition; Conditions = source.Conditions;
            RemoveOnRelentlessChange = source.RemoveOnRelentlessChange;
            NoCountModifiersAllowed = source.NoCountModifiersAllowed;
            SuppressTriggerNotification = source.SuppressTriggerNotification;
        }
        internal CombatTrigger Fired(IReadOnlyList<CombatEffect> effects) => new CombatTrigger(this, true, effects, StateId);
        internal CombatTrigger ForPreview() => new CombatTrigger(this, false, Effects, StateId);
        internal CombatTrigger WithEffects(IReadOnlyList<CombatEffect> effects) => new CombatTrigger(this, HasTriggered, effects, StateId);
        public CombatTrigger WithStateId(int? stateId) => new CombatTrigger(this, HasTriggered, Effects, stateId);
        internal CombatTrigger WithDeathwishActive(bool active) => new CombatTrigger(this, HasTriggered, Effects, StateId,
            deathwishActive: active);
        internal CombatTrigger WithFireCount(int fireCount) => new CombatTrigger(this, HasTriggered, Effects, StateId, fireCount);
        internal CombatTrigger WithOrigin(string upgradeId, int equipmentCardId, int? stateId = null) => new CombatTrigger(Kind, Once, false,
            IgnoreSilence, FireCount, Effects, SkipDuringDeployment, TriggerAtThreshold,
            new CombatTriggerOrigin(upgradeId, equipmentCardId, equipmentCardId > 0, Origin?.OnlyIfEquipped == true), stateId, Conditions, RemoveOnRelentlessChange, NoCountModifiersAllowed,
            suppressTriggerNotification: SuppressTriggerNotification, activationCondition: ActivationCondition);
    }
}
