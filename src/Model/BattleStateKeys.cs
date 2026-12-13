using System;
using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    // Scoped to one planning call and its immutable snapshots. Every public
    // state property participates, including private-history projections, RNG,
    // card identities and ordered collections. Shared immutable subtrees are
    // hashed once. Hashes are only a search optimization; native replay remains
    // the correctness oracle for a returned recommendation.
    public sealed class BattleStateKeys : IDisposable
    {
        private readonly Dictionary<object, string> objects = new Dictionary<object, string>(new IdentityComparer());
        private readonly Dictionary<string, string> strings = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<object, string> scalars = new Dictionary<object, string>();
        // Layouts and getters depend only on the model type. Share them across
        // captures/workers; hashed values remain local to one immutable branch.
        private static readonly ConcurrentDictionary<Type, Lazy<Field[]>> layouts = new ConcurrentDictionary<Type, Lazy<Field[]>>();
        private readonly SHA256 hash = SHA256.Create();
        private readonly Stack<StringBuilder> builders = new Stack<StringBuilder>();
        private readonly char[] hex = new char[64];
        private char[]? characters;
        private byte[]? encoded;
        private bool disposed;
        private readonly bool ignorePreviewCopyAllocator;
        private readonly bool ignoreRoomSelection;
        private readonly PreviewNormalization? preview;
        private readonly string? targetCoreLib;
        private static readonly string LocalCoreLib = typeof(int).Assembly.FullName ?? "";
        private static readonly ConcurrentDictionary<(Type, string), string> mappedTypeNames = new ConcurrentDictionary<(Type, string), string>();

        public BattleStateKeys() { }
        // UI previews can allocate additional copies between settled captures.
        // Only their next unused number is irrelevant to a retained verified line;
        // allocator presence, existing copy identities and every RNG remain keyed.
        public BattleStateKeys(bool ignorePreviewCopyAllocator) : this(ignorePreviewCopyAllocator, false) { }

        internal BattleStateKeys(bool ignorePreviewCopyAllocator, bool ignoreRoomSelection,
            PreviewNormalization? preview = null, string? targetCoreLib = null)
        {
            this.ignorePreviewCopyAllocator = ignorePreviewCopyAllocator;
            this.ignoreRoomSelection = ignoreRoomSelection;
            this.preview = preview;
            this.targetCoreLib = !string.IsNullOrEmpty(targetCoreLib) && targetCoreLib != LocalCoreLib ? targetCoreLib : null;
        }

        private string TypeKeyName(Type type)
        {
            if (targetCoreLib == null) return type.FullName ?? type.Name;
            return mappedTypeNames.GetOrAdd((type, targetCoreLib), static key =>
                (key.Item1.FullName ?? key.Item1.Name).Replace(LocalCoreLib, key.Item2, StringComparison.Ordinal));
        }

        internal sealed class PreviewNormalization
        {
            internal readonly HashSet<int> GhostUnitIds;
            internal readonly IReadOnlyDictionary<int, int> UnitIdMap;

            internal PreviewNormalization(HashSet<int> ghostUnitIds, IReadOnlyDictionary<int, int> unitIdMap)
            { GhostUnitIds = ghostUnitIds; UnitIdMap = unitIdMap; }

            internal int MapUnitId(int id) => id <= 0 ? id :
                UnitIdMap.TryGetValue(id, out int mapped) ? mapped : id + 1000000;
            internal int? MapNullableUnitId(int? id) => id.HasValue ? MapUnitId(id.Value) : (int?)null;
            internal IReadOnlyList<int>? MapUnitIds(IReadOnlyList<int>? ids) =>
                ids == null ? null : Array.AsReadOnly(ids.Select(MapUnitId).ToArray());

            internal int MapNextUnitId(int nextUnitId)
            {
                int removed = 0;
                foreach (int ghost in GhostUnitIds)
                    if (ghost > 0 && ghost < nextUnitId) removed++;
                return nextUnitId - removed;
            }

            internal string MapPrefixedUnitKey(string value)
            {
                if (string.IsNullOrEmpty(value)) return value;
                if (value.StartsWith("conduit:", StringComparison.Ordinal) &&
                    int.TryParse(value.Substring(8), NumberStyles.None, CultureInfo.InvariantCulture, out int conduitId))
                    return "conduit:" + MapUnitId(conduitId).ToString(CultureInfo.InvariantCulture);
                if (value.StartsWith("troop-aura:", StringComparison.Ordinal) &&
                    int.TryParse(value.Substring(11), NumberStyles.None, CultureInfo.InvariantCulture, out int auraId))
                    return "troop-aura:" + MapUnitId(auraId).ToString(CultureInfo.InvariantCulture);
                if (value.StartsWith("unit:", StringComparison.Ordinal))
                {
                    int second = value.IndexOf(':', 5);
                    if (second > 5 && int.TryParse(value.Substring(5, second - 5), NumberStyles.None,
                            CultureInfo.InvariantCulture, out int bonusUnitId))
                        return "unit:" + MapUnitId(bonusUnitId).ToString(CultureInfo.InvariantCulture) + value.Substring(second);
                }
                return value;
            }
        }

        public string Key(BattleTurnState state) => SnapshotKey(state);
        // Inspect the same complete immutable graph as the state key, including
        // future waves, summon/copy definitions and generated-card payloads.
        // Reuse compiled getters, but keep the visited set local to this walk.
        internal static bool AnySnapshot(object snapshot, Func<object, bool> predicate, CancellationToken token)
        {
            var visited = new HashSet<object>(new IdentityComparer());
            bool Visit(object? value)
            {
                if (token.IsCancellationRequested) return true;
                if (value == null || value is string) return false;
                Type type = value.GetType();
                if (type.IsPrimitive || type.IsEnum || value is decimal) return false;
                if (!type.IsValueType && !visited.Add(value)) return false;
                if (predicate(value)) return true;
                if (value is IEnumerable sequence)
                { foreach (object? item in sequence) if (Visit(item)) return true; }
                else
                    foreach (Field field in Layout(type)) if (Visit(field.Read(value))) return true;
                return false;
            }
            return Visit(snapshot);
        }

        private static Field[] Layout(Type type) => layouts.GetOrAdd(type, item => new Lazy<Field[]>(() => item
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(field => field.CanRead && field.GetIndexParameters().Length == 0)
            .OrderBy(field => field.Name, StringComparer.Ordinal).Select(field => new Field(field)).ToArray())).Value;

        public string SnapshotKey(object? snapshot)
        {
            if (disposed) throw new ObjectDisposedException(nameof(BattleStateKeys));
            return Value(snapshot);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            hash.Dispose(); objects.Clear(); strings.Clear(); scalars.Clear(); builders.Clear();
            if (characters != null) ArrayPool<char>.Shared.Return(characters);
            if (encoded != null) ArrayPool<byte>.Shared.Return(encoded);
            characters = null; encoded = null;
        }

        private static readonly string[] LengthPrefixes = Enumerable.Range(0, 128)
            .Select(length => length.ToString(CultureInfo.InvariantCulture) + ":").ToArray();
        private static readonly string[] SmallIntScalars = Enumerable.Range(-1, 258)
            .Select(value => "System.Int32:" + value.ToString(CultureInfo.InvariantCulture)).ToArray();
        private const string TrueScalar = "System.Boolean:True";
        private const string FalseScalar = "System.Boolean:False";

        private string Value(object? value)
        {
            if (value == null) return "null";
            if (value is string text)
            {
                if (strings.TryGetValue(text, out string? cachedText)) return cachedText;
                string result = "s" + (text.Length < LengthPrefixes.Length ? LengthPrefixes[text.Length] :
                    text.Length.ToString(CultureInfo.InvariantCulture) + ":") + text;
                strings.Add(text, result); return result;
            }
            if (value is bool flag) return flag ? TrueScalar : FalseScalar;
            if (value is int integer && integer >= -1 && integer <= 256) return SmallIntScalars[integer + 1];
            Type type = value.GetType();
            if (value is double real) return "double:" + real.ToString("R", CultureInfo.InvariantCulture);
            if (value is float single) return "float:" + single.ToString("R", CultureInfo.InvariantCulture);
            if (type.IsPrimitive || type.IsEnum || value is decimal)
            {
                // Decimal equality ignores scale, but its existing key text does
                // not. Floats above also preserve signed zero and round-trip text.
                if (value is not decimal && scalars.TryGetValue(value, out string? cachedScalar)) return cachedScalar;
                string result = type.FullName + ":" + (value is IFormattable formatted ? formatted.ToString(null, CultureInfo.InvariantCulture) : value.ToString());
                if (value is not decimal) scalars.Add(value, result);
                return result;
            }
            if (!type.IsValueType && objects.TryGetValue(value, out string? cached)) return cached;
            StringBuilder data = builders.Count == 0 ? new StringBuilder() : builders.Pop();
            try
            {
                data.Append(TypeKeyName(type)).Append('|');
                void Append(string field)
                {
                    int len = field.Length;
                    if (len < LengthPrefixes.Length) data.Append(LengthPrefixes[len]);
                    else data.Append(len.ToString(CultureInfo.InvariantCulture)).Append(':');
                    data.Append(field);
                }
                if (value is IEnumerable sequence)
                {
                    foreach (object? item in sequence) Append(Value(item));
                }
                else
                {
                    Field[] fields = Layout(type);
                    foreach (Field field in fields)
                    {
                        if (value is RelicResourceEffect { LastKnownDeckCount: null } &&
                            field.Name == nameof(RelicResourceEffect.LastKnownDeckCount)) continue;
                        if (value is RelicResourceEffect { PactDraw: null } && field.Name == nameof(RelicResourceEffect.PactDraw)) continue;
                        if (value is RelicSpawnStatus { FirstSpawnLatched: null } &&
                            field.Name == nameof(RelicSpawnStatus.FirstSpawnLatched)) continue;
                        if (value is CardMaskDescriptor { RandomTargetsFromRelic: null } &&
                            field.Name == nameof(CardMaskDescriptor.RandomTargetsFromRelic)) continue;
                        if (value is CardCreationRule { SizeBeforeAddCardUpgrades: null } &&
                            field.Name == nameof(CardCreationRule.SizeBeforeAddCardUpgrades)) continue;
                        data.Append(field.PrefixedName);
                        if (ignoreRoomSelection &&
                            (value is BattleTurnState && field.Name == nameof(BattleTurnState.SelectedRoom) ||
                             value is StatisticQueryFrame && field.Name == nameof(StatisticQueryFrame.SelectedRoomIndex)) &&
                            field.Read(value) is int selected && selected >= 0)
                            Append("known-room-selection");
                        else if (ignorePreviewCopyAllocator && value is BattleSpawnPoints points &&
                            field.Name == nameof(BattleSpawnPoints.NextPreviewCopyId) && points.NextPreviewCopyId is int next &&
                            next > 0 && points.Groups.All(group => !group.PreviewCopyId.HasValue || group.PreviewCopyId.Value < next))
                            Append("enabled-preview-copy-allocator");
                        else if (preview != null && TryFormatPreviewNormalized(value, field, out string normalized))
                            Append(normalized);
                        else Append(Value(field.Read(value)));
                    }
                }
                // Children finish hashing before their parent reaches this point,
                // so one scratch pair serves every node without per-node strings
                // or UTF-8 arrays. Buffers belong to this key instance/worker only.
                if (characters == null || characters.Length < data.Length)
                {
                    char[] next = ArrayPool<char>.Shared.Rent(data.Length);
                    if (characters != null) ArrayPool<char>.Shared.Return(characters);
                    characters = next;
                }
                data.CopyTo(0, characters, 0, data.Length);
                int capacity = Encoding.UTF8.GetMaxByteCount(data.Length);
                if (encoded == null || encoded.Length < capacity)
                {
                    byte[] next = ArrayPool<byte>.Shared.Rent(capacity);
                    if (encoded != null) ArrayPool<byte>.Shared.Return(encoded);
                    encoded = next;
                }
                int length = Encoding.UTF8.GetBytes(characters, 0, data.Length, encoded, 0);
                Span<byte> digest = stackalloc byte[32];
                if (!hash.TryComputeHash(encoded.AsSpan(0, length), digest, out int written) || written != digest.Length)
                    throw new CryptographicException("Could not compute a SHA-256 state key.");
                const string alphabet = "0123456789ABCDEF";
                for (int index = 0; index < digest.Length; index++)
                { hex[index * 2] = alphabet[digest[index] >> 4]; hex[index * 2 + 1] = alphabet[digest[index] & 15]; }
                string result = new string(hex);
                if (!type.IsValueType) objects.Add(value, result);
                return result;
            }
            finally
            {
                // Avoid retaining unusually large builders for the whole search.
                if (data.Capacity <= 16384) { data.Clear(); builders.Push(data); }
            }
        }

        private bool TryFormatPreviewNormalized(object value, Field field, out string normalized)
        {
            PreviewNormalization norm = preview!;
            switch (value)
            {
                case EnchantmentWorld world:
                    if (field.Name == nameof(EnchantmentWorld.TestRng))
                    { normalized = "ignored-preview-test-rng"; return true; }
                    if (field.Name == nameof(EnchantmentWorld.RetainedUnits))
                    {
                        normalized = Value(Array.AsReadOnly(world.RetainedUnits
                            .Where(actor => !norm.GhostUnitIds.Contains(actor.Unit.Id)).ToArray()));
                        return true;
                    }
                    if (field.Name == nameof(EnchantmentWorld.EnchanterIds))
                    { normalized = Value(norm.MapUnitIds(world.EnchanterIds)); return true; }
                    if (field.Name == nameof(EnchantmentWorld.TemporaryPreviewUnitIds))
                    { normalized = Value(norm.MapUnitIds(world.TemporaryPreviewUnitIds)); return true; }
                    break;
                case LifeLinkContext links:
                    if (field.Name == nameof(LifeLinkContext.SharedPreviewHpChange))
                    { normalized = "ignored-preview-hp-change"; return true; }
                    if (field.Name == nameof(LifeLinkContext.TemporaryPreviewIds))
                    { normalized = Value(norm.MapUnitIds(links.TemporaryPreviewIds)); return true; }
                    break;
                case LifeLinkActor lifeActor:
                    if (field.Name == nameof(LifeLinkActor.Id))
                    { normalized = Value(norm.MapUnitId(lifeActor.Id)); return true; }
                    if (field.Name == nameof(LifeLinkActor.LinkedId))
                    { normalized = Value(norm.MapUnitId(lifeActor.LinkedId)); return true; }
                    break;
                case BattleSpawnPoints spawnPoints:
                    if (field.Name == nameof(BattleSpawnPoints.Units))
                    {
                        normalized = Value(Array.AsReadOnly(spawnPoints.Units
                            .Where(unit => !norm.GhostUnitIds.Contains(unit.UnitId)).ToArray()));
                        return true;
                    }
                    break;
                case UnitSpawnPointState unitPoint:
                    if (field.Name == nameof(UnitSpawnPointState.UnitId))
                    { normalized = Value(norm.MapUnitId(unitPoint.UnitId)); return true; }
                    break;
                case SpawnPointGroupState groupState:
                    if (field.Name == nameof(SpawnPointGroupState.Occupants))
                    { normalized = Value(norm.MapUnitIds(groupState.Occupants)); return true; }
                    break;
                case EnemySpawnState spawnState:
                    if (field.Name == nameof(EnemySpawnState.NextUnitId))
                    { normalized = Value(norm.MapNextUnitId(spawnState.NextUnitId)); return true; }
                    if (field.Name == nameof(EnemySpawnState.PendingDestroyedUnitIds))
                    { normalized = Value(norm.MapUnitIds(spawnState.PendingDestroyedUnitIds)); return true; }
                    break;
                case CombatContext context:
                    if (field.Name == nameof(CombatContext.NextUnitId))
                    { normalized = Value(context.NextUnitId.HasValue ? norm.MapNextUnitId(context.NextUnitId.Value) : (int?)null); return true; }
                    if (field.Name == nameof(CombatContext.LastSpawnedUnitId))
                    { normalized = Value(norm.MapNullableUnitId(context.LastSpawnedUnitId)); return true; }
                    if (field.Name == nameof(CombatContext.LastAbilityActivatorUnitId))
                    { normalized = Value(norm.MapNullableUnitId(context.LastAbilityActivatorUnitId)); return true; }
                    break;
                case CombatUnit unit:
                    if (field.Name == nameof(CombatUnit.Id))
                    { normalized = Value(norm.MapUnitId(unit.Id)); return true; }
                    if (field.Name == nameof(CombatUnit.LastAttackerId))
                    { normalized = Value(norm.MapNullableUnitId(unit.LastAttackerId)); return true; }
                    if (field.Name == nameof(CombatUnit.LastFeederId))
                    { normalized = Value(norm.MapNullableUnitId(unit.LastFeederId)); return true; }
                    break;
                case RoomCombatState room:
                    if (field.Name == nameof(RoomCombatState.ActiveCompanionBossIds))
                    { normalized = Value(norm.MapUnitIds(room.ActiveCompanionBossIds)); return true; }
                    break;
                case CardInstanceState card:
                    if (field.Name == nameof(CardInstanceState.EquippedUnitId))
                    { normalized = Value(norm.MapNullableUnitId(card.EquippedUnitId)); return true; }
                    if (field.Name == nameof(CardInstanceState.PlayedRoomUnitIds))
                    { normalized = Value(norm.MapUnitIds(card.PlayedRoomUnitIds)); return true; }
                    if (field.Name == nameof(CardInstanceState.RawPlayedRoomUnitIds))
                    { normalized = Value(norm.MapUnitIds(card.RawPlayedRoomUnitIds)); return true; }
                    break;
                case UnitStandbyCondition standby:
                    if (field.Name == nameof(UnitStandbyCondition.HostUnitId))
                    { normalized = Value(norm.MapUnitId(standby.HostUnitId)); return true; }
                    break;
                case EnemyMovement movement:
                    if (field.Name == nameof(EnemyMovement.UnitId))
                    { normalized = Value(norm.MapUnitId(movement.UnitId)); return true; }
                    break;
                case UnitBumpRules bump:
                    if (field.Name == nameof(UnitBumpRules.PairedBossUnitId))
                    { normalized = Value(norm.MapUnitId(bump.PairedBossUnitId)); return true; }
                    break;
                case EnchantmentTarget enchantmentTarget:
                    if (field.Name == nameof(EnchantmentTarget.UnitId))
                    { normalized = Value(norm.MapUnitId(enchantmentTarget.UnitId)); return true; }
                    break;
                case ConduitUnitState conduitUnit:
                    if (field.Name == nameof(ConduitUnitState.UnitId))
                    { normalized = Value(norm.MapUnitId(conduitUnit.UnitId)); return true; }
                    break;
                case TroopAuraState troopAura:
                    if (field.Name == nameof(TroopAuraState.Targets))
                    { normalized = Value(norm.MapUnitIds(troopAura.Targets)); return true; }
                    break;
                case OuterBossProgress outerBoss:
                    if (field.Name == nameof(OuterBossProgress.UnitId))
                    { normalized = Value(norm.MapUnitId(outerBoss.UnitId)); return true; }
                    break;
                case RelicSoloUnitUpgrade soloUpgrade:
                    if (field.Name == nameof(RelicSoloUnitUpgrade.TrackedUnitIds))
                    { normalized = Value(norm.MapUnitIds(soloUpgrade.TrackedUnitIds)); return true; }
                    break;
                case CardUpgradeModifier upgrade:
                    if (field.Name == nameof(CardUpgradeModifier.DataId))
                    { normalized = Value(norm.MapPrefixedUnitKey(upgrade.DataId)); return true; }
                    break;
                case CombatTriggerOrigin triggerOrigin:
                    if (field.Name == nameof(CombatTriggerOrigin.UpgradeId))
                    { normalized = Value(norm.MapPrefixedUnitKey(triggerOrigin.UpgradeId)); return true; }
                    break;
                case BonusDrawState bonusDraw:
                    if (field.Name == nameof(BonusDrawState.Counters))
                    {
                        normalized = Value(Array.AsReadOnly(bonusDraw.Counters
                            .Select(counter => new BonusDrawCounter(norm.MapPrefixedUnitKey(counter.Key), counter.Value))
                            .OrderBy(counter => counter.Key, StringComparer.Ordinal).ToArray()));
                        return true;
                    }
                    break;
                case BonusDrawListener bonusListener:
                    if (field.Name == nameof(BonusDrawListener.Key))
                    { normalized = Value(norm.MapPrefixedUnitKey(bonusListener.Key)); return true; }
                    break;
            }
            normalized = null!;
            return false;
        }

        private sealed class Field
        {
            internal readonly string Name;
            internal readonly string PrefixedName;
            internal readonly Func<object, object?> Read;
            internal Field(PropertyInfo property)
            {
                Name = property.Name;
                PrefixedName = Name.Length.ToString(CultureInfo.InvariantCulture) + ":" + Name;
                var target = Expression.Parameter(typeof(object), "target");
                Read = Expression.Lambda<Func<object, object?>>(Expression.Convert(Expression.Property(
                    Expression.Convert(target, property.DeclaringType!), property), typeof(object)), target).Compile();
            }
        }

        private sealed class IdentityComparer : IEqualityComparer<object>
        {
            public new bool Equals(object? left, object? right) => ReferenceEquals(left, right);
            public int GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
        }
    }
}
