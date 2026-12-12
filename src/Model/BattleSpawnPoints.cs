using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonsterTrain2Poju.Model
{
    public sealed class UnitSpawnPointState
    {
        public int UnitId { get; }
        public SpawnPointReference? Current { get; }
        public SpawnPointReference? LastKnown { get; }
        public bool OuterBoss { get; }
        public bool SpawnedInPreview { get; }
        public UnitSpawnPointState(int unitId, SpawnPointReference? current, SpawnPointReference? lastKnown,
            bool outerBoss = false, bool spawnedInPreview = false)
        { UnitId = unitId; Current = current; LastKnown = lastKnown; OuterBoss = outerBoss; SpawnedInPreview = spawnedInPreview; }
    }
    // Position ownership survives unit removal. Health/status/lifecycle inputs are
    // supplied by the actual operation's combat actors rather than duplicated here.
    public sealed class BattleSpawnPoints
    {
        private int cachedMaxValidUnitId = -1;
        internal int GetCachedMaxValidUnitId() => Volatile.Read(ref cachedMaxValidUnitId);
        internal void SetCachedMaxValidUnitId(int maxUnitId) => Volatile.Write(ref cachedMaxValidUnitId, maxUnitId);

        public IReadOnlyList<SpawnPointGroupState> Groups { get; }
        public IReadOnlyList<UnitSpawnPointState> Units { get; }
        public int? NextPreviewCopyId { get; }
        // These are simulation-owned selected planes. Native captures expose the
        // primary pointers; preview operations temporarily select a different list.
        internal IReadOnlyList<int> ActiveCopies { get; private set; } = Array.Empty<int>();
        internal IReadOnlyList<UnitSpawnPointState> BirthPrimaries { get; private set; } = Array.Empty<UnitSpawnPointState>();
        public BattleSpawnPoints(IReadOnlyList<SpawnPointGroupState> groups, IReadOnlyList<UnitSpawnPointState> units,
            int? nextPreviewCopyId = null)
        { Groups = Array.AsReadOnly(groups.OrderBy(group => group.RoomIndex).ThenBy(group => group.Team).ThenBy(group => group.PreviewCopyId).ToArray());
            Units = Array.AsReadOnly(units.OrderBy(unit => unit.UnitId).ToArray()); NextPreviewCopyId = nextPreviewCopyId; }
        public SpawnPointGroupState? Group(int roomIndex, CombatTeam team, int? previewCopyId = null)
        {
            SpawnPointGroupState? match = null;
            for (int i = 0; i < Groups.Count; i++)
            {
                SpawnPointGroupState group = Groups[i];
                if (group.RoomIndex == roomIndex && group.Team == team && group.PreviewCopyId == previewCopyId)
                {
                    if (match != null) throw new InvalidOperationException("Sequence contains more than one matching element");
                    match = group;
                }
            }
            return match;
        }
        public int FirstEmpty(int roomIndex, CombatTeam team)
            => FirstEmpty(roomIndex, team, fromBack: false);
        internal int FirstEmpty(int roomIndex, CombatTeam team, bool fromBack)
        {
            SpawnPointGroupState? group = SelectedGroup(roomIndex, team);
            if (group == null) return -1;
            for (int offset = 0; offset < group.GroupCount; offset++)
            {
                int index = fromBack ? group.GroupCount - 1 - offset : offset;
                if (group.Occupants[index] == 0) return index;
            }
            return -1;
        }
        internal SpawnPointGroupState? SelectedGroup(int roomIndex, CombatTeam team) => ActiveCopies.Count == 0 ?
            Group(roomIndex, team) : Groups.SingleOrDefault(group => group.RoomIndex == roomIndex &&
                group.Team == team && group.PreviewCopyId.HasValue && ActiveCopies.Contains(group.PreviewCopyId.Value));
        internal BattleSpawnPoints WithState(IReadOnlyList<SpawnPointGroupState> groups, IReadOnlyList<UnitSpawnPointState> units)
            => new BattleSpawnPoints(groups, units, NextPreviewCopyId) { ActiveCopies = ActiveCopies, BirthPrimaries = BirthPrimaries };
        internal BattleSpawnPoints WithBirthPrimary(int id)
            => new BattleSpawnPoints(Groups, Units, NextPreviewCopyId) { ActiveCopies = ActiveCopies,
                BirthPrimaries = Array.AsReadOnly(BirthPrimaries.Append(Units.Single(unit => unit.UnitId == id)).ToArray()) };
        internal BattleSpawnPoints ForgetUnreferencedPreviewBirths(int nextUnitId)
        {
            if (!Units.Any(unit => unit.SpawnedInPreview && unit.UnitId >= nextUnitId && unit.Current == null && unit.LastKnown == null))
                return this;
            var occupied = Groups.SelectMany(group => group.Occupants).Where(id => id > 0).ToHashSet();
            var forgotten = Units.Where(unit => unit.SpawnedInPreview && unit.UnitId >= nextUnitId &&
                unit.Current == null && unit.LastKnown == null && !occupied.Contains(unit.UnitId)).Select(unit => unit.UnitId).ToHashSet();
            if (forgotten.Count == 0) return this;
            return new BattleSpawnPoints(Groups, Units.Where(unit => !forgotten.Contains(unit.UnitId)).ToArray(), NextPreviewCopyId)
            { ActiveCopies = ActiveCopies, BirthPrimaries = Array.AsReadOnly(BirthPrimaries.Where(unit => !forgotten.Contains(unit.UnitId)).ToArray()) };
        }
        internal int RetainedPreviewNextUnitId(int current, int? previewNext)
        {
            UnitSpawnPointState[] pending = Units.Where(unit => unit.UnitId >= current).ToArray();
            return pending.Length > 0 && pending.All(unit => unit.SpawnedInPreview) && previewNext is int next &&
                pending.All(unit => unit.UnitId < next) ? next : current;
        }
        internal static BattleSpawnPoints FromWorld(BattleSpawnPoints source, SpawnPointWorld world) => source.WithState(world.Groups,
            world.Units.Select(unit => new UnitSpawnPointState(unit.UnitId, unit.Current, unit.LastKnown,
                unit.OuterBoss, unit.SpawnedInPreview)).ToArray());

        internal BattleSpawnPoints BeginPreview()
        {
            if (!NextPreviewCopyId.HasValue || ActiveCopies.Count > 0) return this;
            int next = NextPreviewCopyId.Value;
            var copies = Groups.Where(group => !group.PreviewCopyId.HasValue).Select(group => new SpawnPointGroupState(
                group.RoomIndex, group.Team, group.InnerCount, group.GroupCount, group.Occupants, group.Outside, next++)).ToArray();
            return new BattleSpawnPoints(Groups.Concat(copies).ToArray(), Units, next)
            { ActiveCopies = Array.AsReadOnly(copies.Select(group => group.PreviewCopyId!.Value).ToArray()), BirthPrimaries = BirthPrimaries };
        }

        internal BattleSpawnPoints ClearDestroyedPreviewBirths(IReadOnlyCollection<int> destroyedIds)
        {
            // Native destroys removed temporary player objects before the next
            // exchange capture. Living preview births keep their copied points.
            if (!Units.Any(unit => unit.SpawnedInPreview && destroyedIds.Contains(unit.UnitId) &&
                (unit.Current != null || unit.LastKnown != null))) return this;
            UnitSpawnPointState[] units = Units.Select(unit => unit.SpawnedInPreview && destroyedIds.Contains(unit.UnitId)
                ? new UnitSpawnPointState(unit.UnitId, null, null, unit.OuterBoss, true) : unit).ToArray();
            var used = units.SelectMany(unit => new[] { unit.Current, unit.LastKnown })
                .Where(point => point?.PreviewCopyId != null).Select(point => point!.PreviewCopyId!.Value).ToHashSet();
            return WithState(Groups.Where(group => !group.PreviewCopyId.HasValue || used.Contains(group.PreviewCopyId.Value)).ToArray(), units);
        }

        internal static BattleSpawnPoints EndPreview(BattleSpawnPoints primary, BattleSpawnPoints selected, bool clearBirths,
            IReadOnlyCollection<int>? clearBirthUnitIds = null)
        {
            if (!primary.NextPreviewCopyId.HasValue) return primary;
            var existing = primary.Units.Select(unit => unit.UnitId).ToHashSet();
            var births = selected.Units.Where(unit => !existing.Contains(unit.UnitId)).Select(unit => clearBirths ||
                clearBirthUnitIds?.Contains(unit.UnitId) == true ?
                new UnitSpawnPointState(unit.UnitId, null, null, unit.OuterBoss, unit.SpawnedInPreview) :
                selected.BirthPrimaries.FirstOrDefault(birth => birth.UnitId == unit.UnitId) ?? unit).ToArray();
            UnitSpawnPointState[] units = primary.Units.Concat(births).ToArray();
            var retained = units.SelectMany(unit => new[] { unit.Current, unit.LastKnown }).Where(point => point?.PreviewCopyId != null)
                .Select(point => point!.PreviewCopyId!.Value).ToHashSet();
            var groups = primary.Groups.Where(group => !group.PreviewCopyId.HasValue).Concat(
                selected.Groups.Where(group => group.PreviewCopyId.HasValue && retained.Contains(group.PreviewCopyId.Value))).ToArray();
            return new BattleSpawnPoints(groups, units, selected.NextPreviewCopyId);
        }
    }
    internal sealed class BattleSpawnPointResult
    {
        internal BattleSpawnPoints? State { get; }
        internal bool Supported => State != null;
        internal string? Error { get; }
        internal int PivotMoves { get; }
        internal BattleSpawnPointResult(BattleSpawnPoints? state, string? error = null, int pivotMoves = 0)
        { State = state; Error = error; PivotMoves = pivotMoves; }
    }
    internal static class BattleSpawnPointModel
    {
        internal static BattleSpawnPointResult CenterAfterActionRemovals(TrainCombatState before, TrainCombatState after)
        {
            BattleSpawnPoints points = after.Context!.SpawnPoints!;
            foreach (RoomCombatState oldRoom in before.Rooms)
            {
                RoomCombatState room = after.Rooms.Single(item => item.RoomIndex == oldRoom.RoomIndex);
                if (room.Preview || !oldRoom.Units.Any(unit => room.Units.All(living => living.Id != unit.Id))) continue;
                foreach (CombatTeam team in new[] { CombatTeam.Enemy, CombatTeam.Player })
                {
                    BattleSpawnPointResult centered = Apply(points, room, "Compact", team);
                    if (!centered.Supported) return centered;
                    points = centered.State!;
                }
            }
            return new BattleSpawnPointResult(points);
        }

        private static bool ContainsUnitIdSorted(IReadOnlyList<UnitSpawnPointState> units, int id)
        {
            int low = 0, high = units.Count - 1;
            while (low <= high)
            {
                int mid = low + ((high - low) >> 1);
                int cur = units[mid].UnitId;
                if (cur == id) return true;
                if (cur < id) low = mid + 1;
                else high = mid - 1;
            }
            return false;
        }
        internal static string? Validate(BattleSpawnPoints source, int? nextUnitId)
        {
            int cachedMax = source.GetCachedMaxValidUnitId();
            if (cachedMax >= 0 && nextUnitId.HasValue && cachedMax < nextUnitId.Value) return null;
            int unitCount = source.Units.Count;
            int groupCount = source.Groups.Count;
            int maxUnitId = 0;
            bool badIdentity = !nextUnitId.HasValue;
            for (int i = 0; !badIdentity && i < unitCount; i++)
            {
                int id = source.Units[i].UnitId;
                if (id <= 0 || id >= nextUnitId!.Value || i > 0 && id == source.Units[i - 1].UnitId) badIdentity = true;
                if (id > maxUnitId) maxUnitId = id;
            }
            for (int i = 1; !badIdentity && i < groupCount; i++)
            {
                SpawnPointGroupState prev = source.Groups[i - 1], cur = source.Groups[i];
                if (cur.RoomIndex == prev.RoomIndex && cur.Team == prev.Team && cur.PreviewCopyId == prev.PreviewCopyId)
                    badIdentity = true;
            }
            if (badIdentity)
                return "Invalid retained physical identities or missing shared counter: next=" + nextUnitId +
                    ", retained=" + string.Join(",", source.Units.Select(unit => unit.UnitId)) + ".";
            if (source.NextPreviewCopyId <= 0) return "Invalid copied point identity counter.";
            for (int i = 0; i < groupCount; i++)
                if (source.Groups[i].PreviewCopyId >= source.NextPreviewCopyId)
                    return "Invalid copied point identity counter.";
            for (int i = 0; i < groupCount; i++)
            {
                SpawnPointGroupState group = source.Groups[i];
                if (group.PreviewCopyId <= 0 || group.InnerCount < 1 || group.GroupCount < 0 ||
                    Math.Max(group.InnerCount, group.GroupCount) > group.Occupants.Count || group.Outside.Count != group.Occupants.Count)
                    return "Invalid physical point layout.";
                for (int j = 0; j < group.Occupants.Count; j++)
                {
                    int occ = group.Occupants[j];
                    if (occ < 0 || occ > 0 && !ContainsUnitIdSorted(source.Units, occ))
                        return "Invalid physical point layout.";
                }
            }
            for (int i = 0; i < unitCount; i++)
            {
                UnitSpawnPointState owner = source.Units[i];
                for (int pass = 0; pass < 2; pass++)
                {
                    SpawnPointReference? reference = pass == 0 ? owner.Current : owner.LastKnown;
                    if (reference == null) continue;
                    if (reference.OuterBossAnchor)
                    {
                        bool hasRoom = false;
                        for (int g = 0; g < groupCount; g++)
                            if (source.Groups[g].RoomIndex == reference.RoomIndex) { hasRoom = true; break; }
                        if (!owner.OuterBoss || reference.Team != CombatTeam.Enemy || reference.Index != 0 || reference.PreviewCopyId.HasValue || !hasRoom)
                            return "Invalid outer Boss anchor reference.";
                        continue;
                    }
                    SpawnPointGroupState? group = source.Group(reference.RoomIndex, reference.Team, reference.PreviewCopyId);
                    if (group == null || reference.Index < 0 || reference.Index >= group.Occupants.Count)
                        return "Uncaptured retained physical reference.";
                }
            }
            source.SetCachedMaxValidUnitId(maxUnitId);
            return null;
        }
        internal static BattleSpawnPointResult Apply(BattleSpawnPoints source, RoomCombatState room, string operation,
            CombatTeam team, int unitId = 0, int index = -1, int targetIndex = -1, SpawnPointReference? target = null,
            CombatUnit? newUnit = null)
        {
            string? invalid = Validate(source, room.Context?.NextUnitId);
            if (invalid != null) return Reject(invalid);
            UnitSpawnPointState[] references = source.Units.ToArray();
            if (newUnit != null)
            {
                if (references.Any(unit => unit.UnitId == newUnit.Id)) return Reject("A birth reused a retained physical identity.");
                references = references.Append(new UnitSpawnPointState(newUnit.Id, null, null, spawnedInPreview: room.Preview)).ToArray();
            }
            var known = (room.Context?.Enchantments?.RetainedUnits.Select(actor => actor.Unit) ?? Array.Empty<CombatUnit>())
                .Concat(room.Units).Concat(newUnit == null ? Array.Empty<CombatUnit>() : new[] { newUnit })
                .GroupBy(unit => unit.Id).ToDictionary(group => group.Key, group => group.Last());
            SpawnPointGroupState? group = source.SelectedGroup(room.RoomIndex, team);
            if (group == null) return Reject("Missing physical spawn point group.");
            if (operation == "Compact" || operation == "ShiftOccupants")
                foreach (int id in group.Occupants.Where(id => id != 0))
                    if (!known.ContainsKey(id)) return Reject("Physical shift requires its retained occupant's combat state: unit=" + id +
                        ", room=" + room.RoomIndex + ", preview=" + room.Preview + ".");
            var world = new SpawnPointWorld(room.Preview, source.Groups, references.Select(reference =>
            {
                known.TryGetValue(reference.UnitId, out CombatUnit? unit);
                // Unaffected groups retain their references. Their numerical fields
                // are never used by this operation; the selected group's actors are required above.
                int hp = unit?.Health ?? 1;
                bool alive = hp > 0 && unit?.DeathState?.IsDespawned != true;
                return new SpawnPointOccupant(reference.UnitId, hp, alive, !alive, unit?.DeathState?.IsDestroyed == true,
                    unit?.Status("undying")?.Stacks ?? 0, reference.SpawnedInPreview, reference.OuterBoss,
                    reference.Current, reference.LastKnown);
            }).ToArray());
            var result = SpawnPointModel.Apply(world, operation, room.RoomIndex, team, unitId, index, targetIndex, target,
                previewCopyId: group.PreviewCopyId);
            if (!result.Supported) return Reject(result.UnsupportedReason!);
            BattleSpawnPoints updated = BattleSpawnPoints.FromWorld(source, result.State!);
            if (operation == "Set" && target?.OuterBossAnchor == true)
            {
                UnitBumpRules? rules = known.TryGetValue(unitId, out CombatUnit? actor) ? actor.BumpRules : null;
                IReadOnlyList<int>? anchors = rules?.OuterBossRelentlessPhase == true ? rules.RelentlessAnchorSlots : rules?.CastingAnchorSlots;
                if (anchors != null && (target.RoomIndex >= anchors.Count || anchors[target.RoomIndex] < 0))
                    return Reject("Missing native Boss anchor for the target room and attack phase.");
                var shadow = MoveOuterBossGroupSlot(source, updated, unitId, target, anchors?[target.RoomIndex]);
                if (!shadow.Supported) return shadow;
                updated = shadow.State!;
            }
            else if ((operation == "Remove" || operation == "Set" && target == null) &&
                source.Units.SingleOrDefault(unit => unit.UnitId == unitId)?.Current is SpawnPointReference anchor && anchor.OuterBossAnchor)
            {
                // Boss anchors have a separate reserved hero-point occupant.
                // SetSpawnPoint(null) clears both references on native death.
                updated = updated.WithState(updated.Groups.Select(points => points.RoomIndex == anchor.RoomIndex &&
                    points.Team == CombatTeam.Enemy && !points.PreviewCopyId.HasValue
                    ? new SpawnPointGroupState(points.RoomIndex, points.Team, points.InnerCount, points.GroupCount,
                        points.Occupants.Select(id => id == unitId ? 0 : id).ToArray(), points.Outside, points.PreviewCopyId)
                    : points).ToArray(), updated.Units);
            }
            return new BattleSpawnPointResult(updated, pivotMoves: result.PivotMoves);
        }

        private static BattleSpawnPointResult MoveOuterBossGroupSlot(BattleSpawnPoints source,
            BattleSpawnPoints updated, int unitId, SpawnPointReference target, int? anchorSlot)
        {
            UnitSpawnPointState? boss = source.Units.SingleOrDefault(unit => unit.UnitId == unitId);
            if (boss?.OuterBoss != true || boss.Current?.OuterBossAnchor != true)
                return Reject("Outer Boss anchor movement is missing its captured Boss state.");
            if (boss.Current.RoomIndex == target.RoomIndex && !anchorSlot.HasValue) return new BattleSpawnPointResult(updated);

            SpawnPointGroupState[] owners = source.Groups.Where(group => group.Team == CombatTeam.Enemy &&
                !group.PreviewCopyId.HasValue && group.Occupants.Contains(unitId)).ToArray();
            if (owners.Length == 0) return new BattleSpawnPointResult(updated);
            if (owners.Length != 1 || owners[0].RoomIndex != boss.Current.RoomIndex)
                return Reject("Outer Boss must occupy one reserved primary hero point in its anchor room.");

            SpawnPointGroupState origin = owners[0];
            int originIndex = Array.IndexOf(origin.Occupants.ToArray(), unitId);
            if (!origin.Outside[originIndex])
                return Reject("Outer Boss physical occupancy is not in a reserved hero point.");
            SpawnPointGroupState? destination = updated.Group(target.RoomIndex, CombatTeam.Enemy);
            if (destination == null) return Reject("Outer Boss destination hero points were not captured.");
            int destinationIndex = anchorSlot ?? Enumerable.Range(0, destination.Occupants.Count).Where(index =>
                destination.Outside[index] && destination.Occupants[index] == 0).DefaultIfEmpty(-1).First();
            if (destinationIndex < 0 || destinationIndex >= destination.Occupants.Count || !destination.Outside[destinationIndex] ||
                destination.Occupants[destinationIndex] != 0 && destination.Occupants[destinationIndex] != unitId)
                return Reject("Outer Boss destination has no free reserved hero point for its attack phase.");

            var groups = updated.Groups.Select(group =>
            {
                if (group.RoomIndex == origin.RoomIndex && group.Team == CombatTeam.Enemy && !group.PreviewCopyId.HasValue)
                {
                    int[] occupants = group.Occupants.ToArray();
                    occupants[originIndex] = 0;
                    if (origin.RoomIndex == destination.RoomIndex) occupants[destinationIndex] = unitId;
                    return new SpawnPointGroupState(group.RoomIndex, group.Team, group.InnerCount, group.GroupCount,
                        occupants, group.Outside, group.PreviewCopyId);
                }
                if (group.RoomIndex == destination.RoomIndex && group.Team == CombatTeam.Enemy && !group.PreviewCopyId.HasValue)
                {
                    int[] occupants = group.Occupants.ToArray();
                    occupants[destinationIndex] = unitId;
                    return new SpawnPointGroupState(group.RoomIndex, group.Team, group.InnerCount, group.GroupCount,
                        occupants, group.Outside, group.PreviewCopyId);
                }
                return group;
            }).ToArray();
            return new BattleSpawnPointResult(updated.WithState(groups, updated.Units));
        }

        internal static BattleSpawnPointResult Birth(BattleSpawnPoints source, RoomCombatState room, CombatUnit unit,
            int position, bool shift, bool compact = true)
        {
            SpawnPointGroupState? group = source.SelectedGroup(room.RoomIndex, unit.Team);
            if (group == null || position < 0 || position >= group.GroupCount) return Reject("Invalid physical birth point.");
            BattleSpawnPoints state = source;
            if (shift)
            {
                var moved = Apply(state, room, "ShiftOccupants", unit.Team, index: position);
                if (!moved.Supported) return moved;
                state = moved.State!;
            }
            int occupantId = state.SelectedGroup(room.RoomIndex, unit.Team)!.Occupants[position];
            if (occupantId != 0)
            {
                CombatUnit? occupant = room.Units.Concat(room.Context?.Enchantments?.RetainedUnits.Select(actor => actor.Unit)
                    ?? Array.Empty<CombatUnit>()).FirstOrDefault(actor => actor.Id == occupantId);
                if (occupant == null || occupant.Health > 0 && occupant.DeathState?.IsDespawned != true &&
                    occupant.DeathState?.IsDestroyed != true)
                    return Reject("Physical birth point is still occupied after insertion shifting: unit=" + occupantId + ".");
            }
            var placed = Apply(state, room, "Set", unit.Team, unit.Id,
                target: new SpawnPointReference(room.RoomIndex, unit.Team, position, group.PreviewCopyId), newUnit: unit);
            if (placed.Supported && source.ActiveCopies.Count > 0)
                placed = new BattleSpawnPointResult(placed.State!.WithBirthPrimary(unit.Id), pivotMoves: placed.PivotMoves);
            if (!compact || !placed.Supported || !shift && unit.Team != CombatTeam.Player || room.Preview) return placed;
            return Apply(placed.State!, new RoomCombatState(room.RoomIndex, room.Deployment, room.Units.Append(unit).ToArray(),
                room.ExternalInteractions, room.Context, room.Preview, room.ActiveCompanionBossIds), "Compact", unit.Team);
        }
        internal static CombatUnit[] Order(BattleSpawnPoints? source, int roomIndex, IReadOnlyList<CombatUnit> units)
        {
            if (source == null) return units.ToArray();
            var result = new List<CombatUnit>();
            foreach (CombatTeam team in new[] { CombatTeam.Enemy, CombatTeam.Player })
            {
                var members = units.Where(unit => unit.Team == team).ToDictionary(unit => unit.Id);
                foreach (int id in source.SelectedGroup(roomIndex, team)?.Occupants ?? Array.Empty<int>())
                    if (members.TryGetValue(id, out CombatUnit? unit)) { result.Add(unit); members.Remove(id); }
                result.AddRange(units.Where(unit => unit.Team == team && members.ContainsKey(unit.Id)));
            }
            return result.ToArray();
        }
        private static BattleSpawnPointResult Reject(string error) => new BattleSpawnPointResult(null, error);
    }
}
