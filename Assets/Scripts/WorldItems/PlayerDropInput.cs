using UnityEngine;
using UnityEngine.InputSystem;

namespace FarmLab
{
    public sealed class PlayerDropInput : MonoBehaviour
    {
        public PlayerInventory inventory;
        public WorldItemSpawner spawner;
        public InventoryUI inventoryUI;

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || !keys.gKey.wasPressedThisFrame) return;
            DropSelected(keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
        }
        public void DropSelected(bool wholeStack)
        {
            if(inventoryUI!=null&&inventoryUI.placement!=null&&inventoryUI.placement.IsBuilding)return;
            if (inventoryUI != null && inventoryUI.IsWorldInputBlocked) return;
            int index = inventory.SelectedHotbar;
            var slot = inventory.GetSlot(index);
            if (slot.IsEmpty || spawner == null || !spawner.CanSpawn(slot.Item)) return;
            int amount = wholeStack ? slot.Count : 1;
            if (inventory.TryRemoveFromSlot(index, amount, out var definition))
                spawner.Spawn(definition, amount, transform.position + Vector3.up * .2f, inventory);
        }
    }
}
