using System;
using System.Collections.Generic;
using System.Linq;

namespace MonsterTrain2Poju.Model
{
    // Unity's Mono dictionary enumerates allocated slots and reuses removed slots in LIFO order.
    public sealed class StatusDictionaryState
    {
        public IReadOnlyList<string?> Slots { get; }
        public IReadOnlyList<int> FreeSlots { get; }
        public StatusDictionaryState(IReadOnlyList<string?> slots, IReadOnlyList<int> freeSlots)
        { Slots = Array.AsReadOnly(slots.ToArray()); FreeSlots = Array.AsReadOnly(freeSlots.ToArray()); }
        internal StatusDictionaryState Sync(IReadOnlyList<CombatStatus> registry)
        {
            bool allPresent = true;
            for (int i = 0; i < registry.Count; i++)
            {
                string id = registry[i].Id;
                bool found = false;
                for (int j = 0; j < Slots.Count; j++)
                    if (Slots[j] == id) { found = true; break; }
                if (!found) { allPresent = false; break; }
            }
            if (allPresent) return this;
            var slots = Slots.ToList(); var free = FreeSlots.ToList();
            for (int i = 0; i < registry.Count; i++)
            {
                string id = registry[i].Id;
                if (slots.Contains(id)) continue;
                if (free.Count == 0) slots.Add(id);
                else { int index = free[0]; free.RemoveAt(0); slots[index] = id; }
            }
            return new StatusDictionaryState(slots, free);
        }
        internal StatusDictionaryState Remove(string id)
        {
            int index = -1;
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i] == id) { index = i; break; }
            if (index < 0) return this;
            var slots = new string?[Slots.Count];
            for (int i = 0; i < Slots.Count; i++) slots[i] = Slots[i];
            slots[index] = null;
            var nextFree = new int[FreeSlots.Count + 1];
            nextFree[0] = index;
            for (int i = 0; i < FreeSlots.Count; i++) nextFree[i + 1] = FreeSlots[i];
            return new StatusDictionaryState(slots, nextFree);
        }
        internal CombatStatus[] Order(IReadOnlyList<CombatStatus> registry)
        {
            int count = 0;
            for (int i = 0; i < Slots.Count; i++)
                if (Slots[i] != null) count++;
            if (count == 0) return Array.Empty<CombatStatus>();
            var ordered = new CombatStatus[count];
            int dest = 0;
            for (int i = 0; i < Slots.Count; i++)
            {
                string? id = Slots[i];
                if (id == null) continue;
                CombatStatus? match = null;
                for (int j = 0; j < registry.Count; j++)
                {
                    if (registry[j].Id == id)
                    {
                        if (match != null) throw new InvalidOperationException("Sequence contains more than one matching element");
                        match = registry[j];
                    }
                }
                if (match == null) throw new InvalidOperationException("Sequence contains no matching element");
                ordered[dest++] = match;
            }
            return ordered;
        }
        internal bool IsOrdered(IReadOnlyList<CombatStatus> registry)
        {
            int dest = 0;
            for (int i = 0; i < Slots.Count; i++)
            {
                string? id = Slots[i];
                if (id == null) continue;
                if (dest >= registry.Count || registry[dest].Id != id) return false;
                dest++;
            }
            return dest == registry.Count;
        }
        internal string? Validate(IReadOnlyList<CombatStatus>? registry)
        {
            if (registry == null) return "Invalid captured status dictionary slots.";
            int slotCount = Slots.Count;
            int nonNull = 0, nullCount = 0;
            for (int i = 0; i < slotCount; i++)
                if (Slots[i] != null) nonNull++; else nullCount++;
            if (nonNull != registry.Count || FreeSlots.Count != nullCount)
                return "Invalid captured status dictionary slots.";
            int freeCount = FreeSlots.Count;
            for (int i = 0; i < freeCount; i++)
            {
                int idx = FreeSlots[i];
                if (idx < 0 || idx >= slotCount || Slots[idx] != null)
                    return "Invalid captured status dictionary slots.";
                for (int j = 0; j < i; j++)
                    if (FreeSlots[j] == idx) return "Invalid captured status dictionary slots.";
            }
            if (slotCount <= 32)
            {
                for (int i = 0; i < slotCount; i++)
                {
                    string? id = Slots[i];
                    if (id == null) continue;
                    for (int j = 0; j < i; j++)
                        if (Slots[j] == id) return "Invalid captured status dictionary slots.";
                    bool inRegistry = false;
                    for (int k = 0; k < registry.Count; k++)
                        if (registry[k].Id == id) { inRegistry = true; break; }
                    if (!inRegistry) return "Invalid captured status dictionary slots.";
                }
                for (int i = 0; i < registry.Count; i++)
                    for (int j = 0; j < i; j++)
                        if (registry[i].Id == registry[j].Id) return "Invalid captured status dictionary slots.";
                return null;
            }
            return Slots.Where(id => id != null).Distinct().Count() != nonNull ||
                !Slots.Where(id => id != null).OrderBy(id => id).SequenceEqual(registry.Select(status => status.Id).OrderBy(id => id))
                ? "Invalid captured status dictionary slots." : null;
        }
    }
}
