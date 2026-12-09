using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace FarmLab
{
    public sealed class InventoryDebugInput : MonoBehaviour
    {
        public PlayerInventory inventory;
        public InventoryUI ui;
        public ItemDefinition[] items;
        public ItemDefinition[] tools;
        public ItemDefinition[] seeds;
        public GameObject editorHint;
        void Awake()
        {
#if !UNITY_EDITOR
            if (editorHint != null) editorHint.SetActive(false);
#endif
        }
#if UNITY_EDITOR
        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.f6Key.wasPressedThisFrame) Inject();
            if (keys.f7Key.wasPressedThisFrame) { inventory.Clear(); ui.CancelSelection(); }
            if (keys.f8Key.wasPressedThisFrame)
                foreach (var tool in tools) inventory.AddItem(tool, 1);
            if (keys.f9Key.wasPressedThisFrame && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed))
                foreach (var seed in seeds) inventory.AddItem(seed, 16);
        }
        public void Inject()
        {
            int[] amounts = { 120,18,5,12,8,3,1 };
            for (int i = 0; i < items.Length; i++)
            {
                int remaining = inventory.AddItem(items[i], amounts[i]);
                if (remaining > 0) Debug.Log(items[i].id + ": inventory full, remaining " + remaining);
            }
        }
#endif
    }
}
