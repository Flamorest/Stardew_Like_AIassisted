using System;
using UnityEngine;

namespace FarmLab
{
    [Serializable]
    public struct InventorySlot
    {
        [SerializeField] ItemDefinition item;
        [SerializeField] int count;
        public ItemDefinition Item => item;
        public int Count => count;
        public bool IsEmpty => item == null || count == 0;
        public InventorySlot(ItemDefinition item, int count) { this.item = item; this.count = count; }
    }

    public sealed class PlayerInventory : MonoBehaviour
    {
        public const int Capacity = InventorySlots.Capacity, HotbarSize = 8;
        public InventorySlots Slots { get; } = new InventorySlots();
        public int SelectedHotbar { get; private set; }
        public event Action PickedUp;
        public void NotifyPickup() => PickedUp?.Invoke();
        public void RestoreSelectedHotbar(int index) => SelectedHotbar = index;
        public event Action OnChanged { add => Slots.OnChanged += value; remove => Slots.OnChanged -= value; }
        public InventorySlot GetSlot(int index) => Slots.GetSlot(index);
        public void SelectHotbar(int index)
        {
            if (index < 0 || index >= HotbarSize || index == SelectedHotbar) return;
            SelectedHotbar = index; Slots.NotifyChanged();
        }
        public int AddItem(ItemDefinition item, int amount) => Slots.AddItem(item, amount);
        public bool TryRemoveItem(ItemDefinition item, int amount) => Slots.TryRemoveItem(item, amount);
        public bool TryRemoveFromSlot(int index, int amount, out ItemDefinition definition) => Slots.TryRemoveFromSlot(index, amount, out definition);
        public bool Transfer(int source, int target, bool splitHalf = false) => InventorySlots.Transfer(Slots, source, Slots, target, splitHalf);
        public void Clear() => Slots.Clear();
    }
}
