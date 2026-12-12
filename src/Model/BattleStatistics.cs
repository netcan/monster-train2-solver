using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    public sealed class CardStatisticValue
    {
        public int CardId { get; }
        public string Duration { get; }
        public string Type { get; }
        public int Value { get; }
        public CardStatisticValue(int cardId, string duration, string type, int value)
        { CardId = cardId; Duration = duration; Type = type; Value = value; }
    }

    public sealed class StatisticCount
    {
        public string Key { get; }
        public int Value { get; }
        public StatisticCount(string key, int value) { Key = key; Value = value; }
    }

    public sealed class CardPlayedCost
    {
        public int CardId { get; }
        public int Cost { get; }
        public CardPlayedCost(int cardId, int cost) { CardId = cardId; Cost = cost; }
    }

    // Zero entries inserted by native statistic queries have the same meaning as absent entries.
    // Capture and model both canonicalize these without invoking the native mutating getters.
    public sealed class BattleStatistics
    {
        public IReadOnlyList<CardStatisticValue> Values { get; private set; }
        public IReadOnlyList<int> TrackedCards { get; private set; }
        // Native deckStats keys; ownership alone does not create a cached entry.
        // Null preserves captures that projected the two memberships together.
        public IReadOnlyList<int>? StoredCards { get; private set; }
        public IReadOnlyList<int>? DeckCards { get; private set; }
        public IReadOnlyList<CardPlayedCost> PlayedCosts { get; private set; }
        public IReadOnlyList<int> CardsPlayedThisTurn { get; private set; }
        // CardManager history contains direct hand plays in MonsterTurn only.
        // CardStatistics.CardsPlayedThisTurn also counts abilities and free casts.
        public IReadOnlyList<int>? HandCardsPlayedThisTurn { get; private set; }
        public IReadOnlyList<int>? HandCardsPlayedLastTurn { get; private set; }
        public IReadOnlyList<StatisticCount> SpawnedThisTurnPerFloor { get; private set; }
        public IReadOnlyList<StatisticCount> SpawnedThisBattlePerFloor { get; private set; }
        public IReadOnlyList<StatisticCount> SubtypesSpawnedThisTurn { get; private set; }
        public IReadOnlyList<StatisticCount> SubtypesSpawnedThisBattle { get; private set; }
        public int MonstersDeadThisTurn { get; private set; }
        public int MonstersDeadThisBattle { get; private set; }
        public int EnergyRemainingEndOfTurn { get; private set; }
        public int GoldStartOfThisTurn { get; private set; }
        public int LastAttackDamageDealt { get; private set; }
        public MonsterDamageStatistics? MonsterDamage { get; private set; }

        public BattleStatistics(IReadOnlyList<CardStatisticValue> values, IReadOnlyList<CardPlayedCost> playedCosts,
            IReadOnlyList<int> cardsPlayedThisTurn, IReadOnlyList<StatisticCount> spawnedThisTurnPerFloor,
            IReadOnlyList<StatisticCount> spawnedThisBattlePerFloor, IReadOnlyList<StatisticCount> subtypesSpawnedThisTurn,
            IReadOnlyList<StatisticCount> subtypesSpawnedThisBattle, int monstersDeadThisTurn, int monstersDeadThisBattle,
            int energyRemainingEndOfTurn, int goldStartOfThisTurn, int lastAttackDamageDealt, IReadOnlyList<int>? trackedCards = null,
            IReadOnlyList<int>? deckCards = null, IReadOnlyList<int>? storedCards = null,
            IReadOnlyList<int>? handCardsPlayedThisTurn = null, IReadOnlyList<int>? handCardsPlayedLastTurn = null,
            MonsterDamageStatistics? monsterDamage = null)
        {
            Values = Array.AsReadOnly(values.Where(value => value.Value != 0).OrderBy(value => value.CardId)
                .ThenBy(value => value.Duration, StringComparer.Ordinal).ThenBy(value => value.Type, StringComparer.Ordinal).ToArray());
            TrackedCards = Array.AsReadOnly((trackedCards ?? values.Select(value => value.CardId).ToArray()).Distinct().OrderBy(id => id).ToArray());
            StoredCards = storedCards == null ? null : Array.AsReadOnly(storedCards.Distinct().OrderBy(id => id).ToArray());
            DeckCards = deckCards == null ? null : Array.AsReadOnly(deckCards.Distinct().OrderBy(id => id).ToArray());
            PlayedCosts = Array.AsReadOnly(playedCosts.OrderBy(value => value.CardId).ToArray());
            CardsPlayedThisTurn = Array.AsReadOnly(cardsPlayedThisTurn.ToArray());
            HandCardsPlayedThisTurn = handCardsPlayedThisTurn == null ? null : Array.AsReadOnly(handCardsPlayedThisTurn.ToArray());
            HandCardsPlayedLastTurn = handCardsPlayedLastTurn == null ? null : Array.AsReadOnly(handCardsPlayedLastTurn.ToArray());
            SpawnedThisTurnPerFloor = Counts(spawnedThisTurnPerFloor);
            SpawnedThisBattlePerFloor = Counts(spawnedThisBattlePerFloor);
            SubtypesSpawnedThisTurn = Counts(subtypesSpawnedThisTurn);
            SubtypesSpawnedThisBattle = Counts(subtypesSpawnedThisBattle);
            MonstersDeadThisTurn = monstersDeadThisTurn; MonstersDeadThisBattle = monstersDeadThisBattle;
            EnergyRemainingEndOfTurn = energyRemainingEndOfTurn; GoldStartOfThisTurn = goldStartOfThisTurn;
            LastAttackDamageDealt = lastAttackDamageDealt;
            MonsterDamage = monsterDamage;
        }

        public static BattleStatistics Empty(int gold = 0, IReadOnlyList<int>? deckCards = null) => new BattleStatistics(Array.Empty<CardStatisticValue>(),
            Array.Empty<CardPlayedCost>(), Array.Empty<int>(), Array.Empty<StatisticCount>(), Array.Empty<StatisticCount>(),
            Array.Empty<StatisticCount>(), Array.Empty<StatisticCount>(), 0, 0, 0, gold, 0, deckCards: deckCards);

        public int Value(int cardId, string type, string duration = "ThisTurn")
        {
            for (int i = 0; i < Values.Count; i++)
            {
                CardStatisticValue value = Values[i];
                if (value.CardId == cardId && value.Type == type && value.Duration == duration) return value.Value;
                if (value.CardId > cardId) break;
            }
            return 0;
        }

        public BattleStatistics Increment(int cardId, string type, int amount = 1, bool requireTrackedCard = false)
        {
            if (cardId <= 0) return this;
            var values = Values.ToList();
            int[] tracked = requireTrackedCard || StoredCards != null ? TrackedCards.ToArray() : TrackedCards.Concat(new[] { cardId }).Distinct().ToArray();
            bool hasSource = tracked.Contains(cardId);
            foreach (string duration in new[] { "ThisTurn", "ThisBattle" })
            {
                if (hasSource) AddValue(cardId, duration, type, amount);
                string? any = type == "HeroesKilled" ? "AnyHeroKilled" : type == "SpawnedMonsterDeaths" ? "AnyMonsterDeath" :
                    type == "TimesDiscarded" ? "AnyDiscarded" : type == "TimesPlayed" ? "AnyCardPlayed" :
                    type == "TimesDrawn" ? "AnyCardDrawn" : type == "TimesExhausted" ? "AnyExhausted" : null;
                if (any != null)
                {
                    // Native UpdateScalingTraits increments every entry, and the source entry once more.
                    // This increments per event even when the original amount is zero or larger.
                    foreach (int id in tracked) AddValue(id, duration, any, 1);
                    if (hasSource) AddValue(cardId, duration, any, 1);
                }
            }
            return Copy(values: values, tracked: tracked, stored: StoredCards == null ? null : tracked,
                played: type == "TimesPlayed" ? CardsPlayedThisTurn.Concat(new[] { cardId }).ToArray() : null);
            void AddValue(int id, string duration, string counter, int addition)
            {
                CardStatisticValue? prior = values.FirstOrDefault(value => value.CardId == id && value.Type == counter && value.Duration == duration);
                if (prior != null) values.Remove(prior);
                values.Add(new CardStatisticValue(id, duration, counter, unchecked((prior?.Value ?? 0) + addition)));
            }
        }

        public BattleStatistics TrackCards(IEnumerable<int> cards) => Copy(tracked: TrackedCards.Concat(cards).Distinct().ToArray());
        internal BattleStatistics AddDeckCards(IEnumerable<int> cards)
        {
            if (DeckCards == null) return this;
            var copy = (BattleStatistics)MemberwiseClone();
            copy.DeckCards = Array.AsReadOnly(DeckCards.Concat(cards).Distinct().OrderBy(id => id).ToArray());
            return copy;
        }
        public BattleStatistics RecordPlayedCard(int cardId) => Copy(played: CardsPlayedThisTurn.Concat(new[] { cardId }).ToArray());
        internal BattleStatistics RecordHandCardPlayed(int cardId) => HandCardsPlayedThisTurn == null ? this :
            Copy(handPlayed: HandCardsPlayedThisTurn.Concat(new[] { cardId }).ToArray());
        public BattleStatistics WithPlayedCost(int cardId, int? cost)
        {
            if (cost == null)
            {
                bool found = false;
                for (int i = 0; i < PlayedCosts.Count; i++)
                    if (PlayedCosts[i].CardId == cardId) { found = true; break; }
                if (!found) return this;
            }
            return Copy(costs: PlayedCosts.Where(value => value.CardId != cardId)
                .Concat(cost == null ? Array.Empty<CardPlayedCost>() : new[] { new CardPlayedCost(cardId, cost.Value) }).ToArray());
        }
        public BattleStatistics RefreshDeckAfterCardTerminal() => DeckCards == null ? this :
            RefreshOwnedCards(DeckCards);
        internal BattleStatistics RemoveDeckCard(int cardId)
        {
            if (DeckCards == null || !DeckCards.Contains(cardId)) return this;
            var copy = (BattleStatistics)MemberwiseClone();
            copy.DeckCards = Array.AsReadOnly(DeckCards.Where(id => id != cardId).ToArray());
            return copy;
        }
        internal BattleStatistics WithOwnedCards(IReadOnlyList<CardInstanceState> sortedCards)
        {
            if (StoredCards == null) return this;
            // StoredCards and TrackedCards are strictly increasing; sortedCards is
            // sorted ascending by InstanceId. Merge-compare without allocations first.
            int si = 0, ci = 0, ti = 0;
            int sCount = StoredCards.Count, cCount = sortedCards.Count, tCount = TrackedCards.Count;
            bool equal = true;
            while (si < sCount || ci < cCount)
            {
                int next;
                if (si < sCount && (ci >= cCount || StoredCards[si] < sortedCards[ci].InstanceId))
                    next = StoredCards[si++];
                else if (ci < cCount && (si >= sCount || sortedCards[ci].InstanceId < StoredCards[si]))
                {
                    next = sortedCards[ci++].InstanceId;
                    while (ci < cCount && sortedCards[ci].InstanceId == next) ci++;
                }
                else
                {
                    next = StoredCards[si++];
                    ci++;
                    while (ci < cCount && sortedCards[ci].InstanceId == next) ci++;
                }
                if (ti >= tCount || TrackedCards[ti++] != next) { equal = false; break; }
            }
            if (equal && ti == tCount) return this;
            var merged = new List<int>(sCount + cCount);
            si = 0; ci = 0;
            while (si < sCount || ci < cCount)
            {
                int next;
                if (si < sCount && (ci >= cCount || StoredCards[si] < sortedCards[ci].InstanceId))
                    next = StoredCards[si++];
                else if (ci < cCount && (si >= sCount || sortedCards[ci].InstanceId < StoredCards[si]))
                {
                    next = sortedCards[ci++].InstanceId;
                    while (ci < cCount && sortedCards[ci].InstanceId == next) ci++;
                }
                else
                {
                    next = StoredCards[si++];
                    ci++;
                    while (ci < cCount && sortedCards[ci].InstanceId == next) ci++;
                }
                merged.Add(next);
            }
            var copy = (BattleStatistics)MemberwiseClone();
            copy.TrackedCards = Array.AsReadOnly(merged.ToArray());
            return copy;
        }
        internal BattleStatistics WithOwnedCards(IEnumerable<int> cards)
        {
            if (StoredCards == null) return this;
            var tracked = new HashSet<int>(StoredCards);
            tracked.UnionWith(cards);
            // The constructor keeps tracked IDs unique and sorted. Reuse the
            // immutable statistics when a context clone keeps that membership.
            return tracked.SetEquals(TrackedCards) ? this : Copy(tracked: tracked.ToArray());
        }
        public BattleStatistics RefreshOwnedCards(IEnumerable<int> cards)
        {
            int[] owned = cards.Distinct().ToArray();
            return Copy(values: Values.Where(value => owned.Contains(value.CardId)).ToArray(), tracked: owned,
                stored: StoredCards == null ? null : owned);
        }

        public BattleStatistics Spawn(int roomIndex, IReadOnlyList<string> subtypes) => Copy(
            turnFloors: Add(SpawnedThisTurnPerFloor, new[] { roomIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) }),
            battleFloors: Add(SpawnedThisBattlePerFloor, new[] { roomIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) }),
            turnSubtypes: Add(SubtypesSpawnedThisTurn, subtypes), battleSubtypes: Add(SubtypesSpawnedThisBattle, subtypes));

        public BattleStatistics Death(bool player, int responsibleCardId, bool requireTrackedCard = false) => Copy(
            deadTurn: unchecked(MonstersDeadThisTurn + (player ? 1 : 0)), deadBattle: unchecked(MonstersDeadThisBattle + (player ? 1 : 0)))
            .Increment(responsibleCardId, player ? "SpawnedMonsterDeaths" : "HeroesKilled", requireTrackedCard: requireTrackedCard);

        public BattleStatistics WithEndTurnEnergy(int energy) => Copy(energy: energy);
        public BattleStatistics WithLastAttackDamage(int damage) => Copy(lastDamage: damage);
        internal BattleStatistics RecordMonsterDamage(int amount, int friendlyAmount, IEnumerable<int> ownedCards) =>
            MonsterDamage == null || amount <= 0 && friendlyAmount <= 0 ? this :
            Copy(monsterDamage: MonsterDamage.Increment(amount, friendlyAmount)).RefreshOwnedCards(ownedCards);
        private static bool ContainsSorted(IReadOnlyList<int> sorted, int target)
        {
            int low = 0, high = sorted.Count - 1;
            while (low <= high)
            {
                int mid = low + ((high - low) >> 1);
                int current = sorted[mid];
                if (current == target) return true;
                if (current < target) low = mid + 1;
                else high = mid - 1;
            }
            return false;
        }
        internal BattleStatistics RetainPreviewQueries(BattleStatistics preview)
        {
            if (preview.StoredCards == null)
                return preview.LastAttackDamageDealt == LastAttackDamageDealt ? this : Copy(lastDamage: preview.LastAttackDamageDealt);
            bool valuesUnchanged = true;
            for (int i = 0; i < Values.Count; i++)
                if (!ContainsSorted(preview.StoredCards, Values[i].CardId)) { valuesUnchanged = false; break; }
            bool trackedUnchanged = true;
            for (int i = 0; i < preview.StoredCards.Count; i++)
                if (!ContainsSorted(TrackedCards, preview.StoredCards[i])) { trackedUnchanged = false; break; }
            bool storedUnchanged = StoredCards != null && StoredCards.Count == preview.StoredCards.Count;
            if (storedUnchanged)
                for (int i = 0; i < StoredCards!.Count; i++)
                    if (StoredCards[i] != preview.StoredCards[i]) { storedUnchanged = false; break; }
            if (valuesUnchanged && trackedUnchanged && storedUnchanged && preview.LastAttackDamageDealt == LastAttackDamageDealt)
                return this;
            return Copy(
                // Native preview restores actors, but GetStatValue's deckStats refresh
                // and the last-attack scalar are shared with the live battle.
                values: valuesUnchanged ? null : Values.Where(value => ContainsSorted(preview.StoredCards, value.CardId)).ToArray(),
                tracked: trackedUnchanged ? null : TrackedCards.Concat(preview.StoredCards).Distinct().ToArray(),
                stored: storedUnchanged ? null : preview.StoredCards,
                lastDamage: preview.LastAttackDamageDealt);
        }
        internal BattleStatistics ClearHandPlayHistory() => Copy(
            handPlayed: HandCardsPlayedThisTurn == null ? null : Array.Empty<int>(),
            handLast: HandCardsPlayedLastTurn == null ? null : Array.Empty<int>());

        public BattleStatistics NextTurn(int gold) => Copy(values: Values.Where(value => value.Duration == "ThisBattle")
            .Concat(Values.Where(value => value.Duration == "ThisTurn").Select(value =>
                new CardStatisticValue(value.CardId, "PreviousTurn", value.Type, value.Value))).ToArray(),
            played: Array.Empty<int>(), turnFloors: Array.Empty<StatisticCount>(), turnSubtypes: Array.Empty<StatisticCount>(),
            deadTurn: 0, energy: 0, gold: gold, stored: StoredCards == null ? null : TrackedCards,
            handPlayed: HandCardsPlayedThisTurn == null ? null : Array.Empty<int>(), handLast: HandCardsPlayedThisTurn,
            monsterDamage: MonsterDamage?.NextTurn());

        internal string Signature() => string.Join(",", TrackedCards) + "|" + string.Join(";", Values.Select(value =>
            value.CardId + ":" + value.Duration + ":" + value.Type + ":" + value.Value)) + "|" +
            string.Join(";", PlayedCosts.Select(value => value.CardId + ":" + value.Cost)) + "|" +
            string.Join(",", CardsPlayedThisTurn) + "|" + string.Join("|", new[] {
                SpawnedThisTurnPerFloor, SpawnedThisBattlePerFloor, SubtypesSpawnedThisTurn, SubtypesSpawnedThisBattle
            }.Select(counts => string.Join(";", counts.Select(value => value.Key + ":" + value.Value)))) + "|" +
            MonstersDeadThisTurn + ":" + MonstersDeadThisBattle + ":" + EnergyRemainingEndOfTurn + ":" +
            GoldStartOfThisTurn + ":" + LastAttackDamageDealt + "|" + (DeckCards == null ? "legacy" : string.Join(",", DeckCards)) + "|" +
            (StoredCards == null ? "legacy" : string.Join(",", StoredCards)) + "|" +
            (HandCardsPlayedThisTurn == null ? "legacy" : string.Join(",", HandCardsPlayedThisTurn)) + "|" +
            (HandCardsPlayedLastTurn == null ? "legacy" : string.Join(",", HandCardsPlayedLastTurn)) + "|" +
            (MonsterDamage == null ? "legacy" : MonsterDamage.Signature());

        private BattleStatistics Copy(IReadOnlyList<CardStatisticValue>? values = null, IReadOnlyList<int>? played = null, IReadOnlyList<int>? tracked = null,
            IReadOnlyList<StatisticCount>? turnFloors = null, IReadOnlyList<StatisticCount>? battleFloors = null,
            IReadOnlyList<StatisticCount>? turnSubtypes = null, IReadOnlyList<StatisticCount>? battleSubtypes = null,
            int? deadTurn = null, int? deadBattle = null, int? energy = null, int? gold = null, int? lastDamage = null,
            IReadOnlyList<CardPlayedCost>? costs = null, IReadOnlyList<int>? stored = null,
            IReadOnlyList<int>? handPlayed = null, IReadOnlyList<int>? handLast = null,
            MonsterDamageStatistics? monsterDamage = null)
        {
            var copy = (BattleStatistics)MemberwiseClone();
            if (values != null)
                copy.Values = Array.AsReadOnly(values.Where(value => value.Value != 0).OrderBy(value => value.CardId)
                    .ThenBy(value => value.Duration, StringComparer.Ordinal).ThenBy(value => value.Type, StringComparer.Ordinal).ToArray());
            if (costs != null) copy.PlayedCosts = Array.AsReadOnly(costs.OrderBy(value => value.CardId).ToArray());
            if (played != null) copy.CardsPlayedThisTurn = Array.AsReadOnly(played.ToArray());
            if (turnFloors != null) copy.SpawnedThisTurnPerFloor = Counts(turnFloors);
            if (battleFloors != null) copy.SpawnedThisBattlePerFloor = Counts(battleFloors);
            if (turnSubtypes != null) copy.SubtypesSpawnedThisTurn = Counts(turnSubtypes);
            if (battleSubtypes != null) copy.SubtypesSpawnedThisBattle = Counts(battleSubtypes);
            if (deadTurn.HasValue) copy.MonstersDeadThisTurn = deadTurn.Value;
            if (deadBattle.HasValue) copy.MonstersDeadThisBattle = deadBattle.Value;
            if (energy.HasValue) copy.EnergyRemainingEndOfTurn = energy.Value;
            if (gold.HasValue) copy.GoldStartOfThisTurn = gold.Value;
            if (lastDamage.HasValue) copy.LastAttackDamageDealt = lastDamage.Value;
            if (tracked != null) copy.TrackedCards = Array.AsReadOnly(tracked.Distinct().OrderBy(id => id).ToArray());
            if (stored != null) copy.StoredCards = Array.AsReadOnly(stored.Distinct().OrderBy(id => id).ToArray());
            if (handPlayed != null) copy.HandCardsPlayedThisTurn = Array.AsReadOnly(handPlayed.ToArray());
            if (handLast != null) copy.HandCardsPlayedLastTurn = Array.AsReadOnly(handLast.ToArray());
            if (monsterDamage != null) copy.MonsterDamage = monsterDamage;
            return copy;
        }

        private static IReadOnlyList<StatisticCount> Counts(IReadOnlyList<StatisticCount> values) =>
            Array.AsReadOnly(values.Where(value => value.Value != 0).OrderBy(value => value.Key, StringComparer.Ordinal).ToArray());
        private static IReadOnlyList<StatisticCount> Add(IReadOnlyList<StatisticCount> source, IEnumerable<string> keys)
        {
            var counts = source.ToDictionary(value => value.Key, value => value.Value);
            foreach (string key in keys) counts[key] = counts.TryGetValue(key, out int prior) ? unchecked(prior + 1) : 1;
            return counts.Select(pair => new StatisticCount(pair.Key, pair.Value)).ToArray();
        }
    }
}
