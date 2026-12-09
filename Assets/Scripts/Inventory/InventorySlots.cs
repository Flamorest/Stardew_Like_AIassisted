using System;
using UnityEngine;

namespace FarmLab
{
    // Plain runtime data shared by the player and each chest. No UI or hotbar knowledge.
    public sealed class InventorySlots
    {
        public const int Capacity = 24;
        readonly InventorySlot[] slots = new InventorySlot[Capacity];
        public event Action OnChanged;
        public InventorySlot GetSlot(int index) => slots[index];
        static bool Valid(int index) => index >= 0 && index < Capacity;
        internal void NotifyChanged() => OnChanged?.Invoke();
        void Set(int index, ItemDefinition item, int count) => slots[index] = count == 0 ? default : new InventorySlot(item, count);

        public InventorySlots Clone()
        {
            var copy = new InventorySlots(); Array.Copy(slots, copy.slots, Capacity); return copy;
        }
        // SaveSystem validates the whole snapshot before any state is changed; notify only after all systems agree.
        public void RestoreSlots(InventorySlot[] snapshot) => Array.Copy(snapshot, slots, Capacity);
        // Keep this data object and its listeners; commit the simulated values once.
        public void CopyFrom(InventorySlots snapshot, Action beforeNotify = null)
        {
            bool changed = false;
            for (int i = 0; i < Capacity; i++)
                changed |= slots[i].Item != snapshot.slots[i].Item || slots[i].Count != snapshot.slots[i].Count;
            if (!changed) return;
            Array.Copy(snapshot.slots, slots, Capacity);
            // Optional paired state commit (wallet) runs before inventory listeners see the new slots.
            beforeNotify?.Invoke(); NotifyChanged();
        }

        public int AddItem(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0) return Mathf.Max(0, amount);
            int remaining = Add(item, amount);
            if (remaining != amount) NotifyChanged();
            return remaining;
        }
        int Add(ItemDefinition item, int amount)
        {
            int remaining = amount, limit = Mathf.Max(1, item.maxStack);
            for (int pass = 0; pass < 2 && remaining > 0; pass++)
            for (int i = 0; i < Capacity && remaining > 0; i++)
            {
                var slot = slots[i];
                if (pass == 0 ? slot.IsEmpty || slot.Item != item : !slot.IsEmpty) continue;
                int added = Mathf.Min(remaining, limit - slot.Count);
                if (added <= 0) continue;
                slots[i] = new InventorySlot(item, slot.Count + added); remaining -= added;
            }
            return remaining;
        }
        public bool TryRemoveItem(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0) return false;
            long total = 0;
            foreach (var slot in slots) if (slot.Item == item) total += slot.Count;
            if (total < amount) return false;
            int remaining = amount;
            for (int i = 0; i < Capacity && remaining > 0; i++)
            {
                if (slots[i].Item != item) continue;
                int removed = Mathf.Min(remaining, slots[i].Count);
                Set(i, item, slots[i].Count - removed); remaining -= removed;
            }
            NotifyChanged(); return true;
        }
        public bool TryRemoveFromSlot(int index, int amount, out ItemDefinition definition)
        {
            definition = null;
            if (!Valid(index) || amount <= 0 || slots[index].IsEmpty || slots[index].Count < amount) return false;
            definition = slots[index].Item; Set(index, definition, slots[index].Count - amount);
            NotifyChanged(); return true;
        }
        public void Clear()
        {
            bool changed = false;
            for (int i = 0; i < Capacity; i++) { changed |= !slots[i].IsEmpty; slots[i] = default; }
            if (changed) NotifyChanged();
        }
        // Both arrays are committed before either notification, so listeners see conserved totals.
        public static bool Transfer(InventorySlots source, int sourceIndex, InventorySlots target, int targetIndex, bool splitHalf = false)
        {
            if (!Valid(sourceIndex) || !Valid(targetIndex) || source == target && sourceIndex == targetIndex) return false;
            var from = source.slots[sourceIndex]; var to = target.slots[targetIndex];
            if (from.IsEmpty || splitHalf && (from.Count < 2 || !to.IsEmpty && to.Item != from.Item)) return false;
            if (to.IsEmpty || to.Item == from.Item)
            {
                int amount = splitHalf ? from.Count / 2 : from.Count;
                int moved = Mathf.Min(amount, Mathf.Max(1, from.Item.maxStack) - to.Count);
                if (moved <= 0) return false;
                target.slots[targetIndex] = new InventorySlot(from.Item, to.Count + moved);
                source.Set(sourceIndex, from.Item, from.Count - moved);
            }
            else
            { source.slots[sourceIndex] = to; target.slots[targetIndex] = from; }
            source.NotifyChanged(); if (source != target) target.NotifyChanged();
            return true;
        }
        public static int QuickTransfer(InventorySlots source, int sourceIndex, InventorySlots target)
        {
            if (source == target || !Valid(sourceIndex) || source.slots[sourceIndex].IsEmpty) return 0;
            var from = source.slots[sourceIndex]; long room = 0;
            foreach (var to in target.slots)
                if (to.IsEmpty || to.Item == from.Item) room += Mathf.Max(1, from.Item.maxStack) - to.Count;
            int moved = (int)Math.Min(from.Count, room);
            if (moved == 0) return 0;
            target.Add(from.Item, moved); source.Set(sourceIndex, from.Item, from.Count - moved);
            source.NotifyChanged(); target.NotifyChanged(); return moved;
        }
    }
}
