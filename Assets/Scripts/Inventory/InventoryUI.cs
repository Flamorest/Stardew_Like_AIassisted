using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class InventoryUI : MonoBehaviour
    {
        public PlayerInventory inventory;
        public GameObject panel;
        public InventorySlotUI[] bagSlots, hotbarSlots;
        public Text statusLabel;
        public StorageUI storageUI;
        public CraftingUI craftingUI;
        public ShopUI shopUI;
        public NpcDialogueUI dialogueUI;
        public QuestUI questUI;
        public GameObject hud, hotbar;
        public FishingController fishing;
        public PlacementController placement;
        public AnimalHusbandry husbandry;
        public ProcessingUI processing;
        public bool IsQuestOpen => questUI != null && questUI.IsOpen;
        public bool IsWorldInputBlocked => (processing!=null&&processing.IsOpen) || IsOpen || IsDialogueOpen || IsQuestOpen || (husbandry!=null&&husbandry.IsOpen) || (fishing != null && fishing.IsActive);
        public bool IsDialogueOpen => dialogueUI != null && dialogueUI.IsOpen;
        int source = -1;
        bool split;
        CanvasGroup hudVisibility;
        public bool IsOpen => panel.activeSelf;
        public int SourceIndex => source;
        public bool IsSplitSelection => split;

        void OnEnable() { if (hud != null) hudVisibility = hud.GetComponent<CanvasGroup>(); inventory.OnChanged += Refresh; Refresh(); }
        void OnDisable() { inventory.OnChanged -= Refresh; }
        void LateUpdate()
        {
            bool show = !IsWorldInputBlocked;
            // The HUD root also owns DayTransitionUI: hide graphics without disabling its fade coroutine.
            if (hudVisibility != null && hudVisibility.alpha != (show ? 1 : 0)) hudVisibility.alpha = show ? 1 : 0;
            if (hotbar != null && hotbar.activeSelf != show) hotbar.SetActive(show);
        }
        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (fishing != null && fishing.IsActive) return;
            if (keys.jKey.wasPressedThisFrame && questUI != null) { questUI.Toggle(); return; }
            if(processing!=null&&processing.IsOpen)
            {if(keys.iKey.wasPressedThisFrame||keys.tabKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame)processing.Close();}
            else if (husbandry!=null&&husbandry.IsOpen)
            {if(keys.iKey.wasPressedThisFrame||keys.tabKey.wasPressedThisFrame||keys.escapeKey.wasPressedThisFrame)husbandry.Close();}
            else if (IsQuestOpen)
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) questUI.Close();
            }
            else if (IsDialogueOpen)
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) dialogueUI.Close();
            }
            else if (shopUI != null && shopUI.IsOpen)
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) shopUI.Close();
            }
            else if (craftingUI != null && craftingUI.IsOpen)
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) craftingUI.Close();
            }
            else if (storageUI != null && storageUI.IsOpen)
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame) storageUI.Close();
            }
            else
            {
                if (keys.iKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame) SetOpen(!IsOpen);
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    if (source >= 0) CancelSelection();
                    else SetOpen(false);
                }
            }
            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
                if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) inventory.SelectHotbar(i);
        }

        public void SetOpen(bool open)
        {
            if(processing!=null)processing.Close();
            if(husbandry!=null)husbandry.Close();
            if(placement!=null)placement.Cancel();
            if (fishing != null && fishing.IsActive) fishing.Cancel();
            if (IsQuestOpen) questUI.Close();
            if (IsDialogueOpen) dialogueUI.Close();
            if (shopUI != null && shopUI.IsOpen) { shopUI.Close(); if (!open) return; }
            if (craftingUI != null && craftingUI.IsOpen) { craftingUI.Close(); if (!open) return; }
            if (storageUI != null && storageUI.IsOpen) { storageUI.Close(); if (!open) return; }
            panel.SetActive(open);
            CancelSelection();
        }
        public void CancelSelection() { source = -1; split = false; Refresh(); }

        public void ClickSlot(int index, bool rightClick)
        {
            if (fishing != null && fishing.IsActive) return;
            if (index < 0 || index >= PlayerInventory.Capacity) return;
            if (!IsOpen) { if (index < PlayerInventory.HotbarSize) inventory.SelectHotbar(index); return; }
            if (index == source) { CancelSelection(); return; }
            var slot = inventory.GetSlot(index);
            if (rightClick)
            {
                if (!slot.IsEmpty) { source = index; split = true; Refresh(); }
                return;
            }
            if (source >= 0)
            {
                inventory.Transfer(source, index, split);
                CancelSelection();
            }
            else if (!slot.IsEmpty) { source = index; split = false; Refresh(); }
        }

        public void Refresh()
        {
            // A debug clear or a future pickup/remove can invalidate an existing UI selection.
            if (source >= 0 && inventory.GetSlot(source).IsEmpty) { source = -1; split = false; }
            foreach (var view in bagSlots) view.Refresh(inventory.GetSlot(view.index),view.index == source,split,false);
            foreach (var view in hotbarSlots) view.Refresh(inventory.GetSlot(view.index),IsOpen && view.index == source,split,view.index == inventory.SelectedHotbar);
            if (source >= 0)
                statusLabel.text = (split ? "SPLIT HALF" : "MOVE / MERGE / SWAP") + "  -  " + inventory.GetSlot(source).Item.displayName + "  |  Click target / Esc cancel";
            else
                statusLabel.text = "Left: source + target  |  Right: split\nEsc / I / Tab: close";
        }
    }
}
