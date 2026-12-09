using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class StorageUI : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public GameObject panel;
        public InventorySlotUI[] chestSlots;
        public Text chestTitle, selectionStatus;
        public Vector2 bagPosition = new Vector2(-288, 10);
        public float closeDistance = 3.5f;
        public StorageChest Current { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public int SourceIndex { get; private set; } = -1;
        public bool SourceIsChest { get; private set; }
        public bool IsSplit { get; private set; }
        InventorySlots openedSlots;
        RectTransform bagRect;
        Transform originalParent;
        int originalSibling;
        Vector2 originalMin, originalMax, originalPivot, originalPosition, originalSize;
        Vector3 originalScale;
        InventorySlots Player => inventoryUI.inventory.Slots;

        void Awake()
        {
            if (inventoryUI == null || panel == null || chestTitle == null || selectionStatus == null || chestSlots == null || chestSlots.Length != 24 || closeDistance <= 0)
                throw new System.InvalidOperationException("StorageUI: assign original InventoryUI, panel, labels, 24 slot views and positive close distance.");
        }
        void Update()
        {
            if (IsOpen && (Current == null || !Current.isActiveAndEnabled ||
                ((Vector2)(inventoryUI.inventory.transform.position - Current.transform.position)).sqrMagnitude > closeDistance * closeDistance)) Close();
        }
        public void Open(StorageChest chest)
        {
            Close(); inventoryUI.SetOpen(true);
            bagRect = (RectTransform)inventoryUI.panel.transform;
            originalParent = bagRect.parent; originalSibling = bagRect.GetSiblingIndex();
            originalMin = bagRect.anchorMin; originalMax = bagRect.anchorMax; originalPivot = bagRect.pivot;
            originalPosition = bagRect.anchoredPosition; originalSize = bagRect.sizeDelta; originalScale = bagRect.localScale;
            bagRect.SetParent(panel.transform, false);
            bagRect.anchorMin = bagRect.anchorMax = bagRect.pivot = new Vector2(.5f,.5f);
            bagRect.anchoredPosition = bagPosition;
            Current = chest; openedSlots = chest.Slots; SourceIndex = -1; IsSplit = false;
            chestTitle.text = chest.displayName;
            panel.SetActive(true);
            Player.OnChanged += Refresh; openedSlots.OnChanged += Refresh; Refresh();
        }
        public void Close()
        {
            if (!IsOpen) return;
            Player.OnChanged -= Refresh; openedSlots.OnChanged -= Refresh;
            Current = null; openedSlots = null; SourceIndex = -1; IsSplit = false;
            bagRect.SetParent(originalParent, false); bagRect.SetSiblingIndex(originalSibling);
            bagRect.anchorMin = originalMin; bagRect.anchorMax = originalMax; bagRect.pivot = originalPivot;
            bagRect.anchoredPosition = originalPosition; bagRect.sizeDelta = originalSize; bagRect.localScale = originalScale;
            panel.SetActive(false); inventoryUI.SetOpen(false);
        }
        void OnDisable() { if (panel != null) Close(); }
        InventorySlots Side(bool chest) => chest ? openedSlots : Player;
        public void ClickSlot(bool chest, int index, bool rightClick, bool quickTransfer)
        {
            if (!IsOpen || index < 0 || index >= InventorySlots.Capacity) return;
            var slots = Side(chest);
            if (quickTransfer)
            {
                SourceIndex = -1; IsSplit = false;
                InventorySlots.QuickTransfer(slots, index, Side(!chest)); Refresh(); return;
            }
            if (index == SourceIndex && chest == SourceIsChest) { SourceIndex = -1; IsSplit = false; Refresh(); return; }
            if (rightClick)
            {
                if (!slots.GetSlot(index).IsEmpty) { SourceIndex = index; SourceIsChest = chest; IsSplit = true; }
            }
            else if (SourceIndex >= 0)
            {
                InventorySlots.Transfer(Side(SourceIsChest), SourceIndex, slots, index, IsSplit);
                SourceIndex = -1; IsSplit = false;
            }
            else if (!slots.GetSlot(index).IsEmpty) { SourceIndex = index; SourceIsChest = chest; IsSplit = false; }
            Refresh();
        }
        public void Refresh()
        {
            if (SourceIndex >= 0 && Side(SourceIsChest).GetSlot(SourceIndex).IsEmpty) { SourceIndex = -1; IsSplit = false; }
            foreach (var view in inventoryUI.bagSlots) view.Refresh(Player.GetSlot(view.index), !SourceIsChest && view.index == SourceIndex, IsSplit, false);
            foreach (var view in inventoryUI.hotbarSlots) view.Refresh(Player.GetSlot(view.index), !SourceIsChest && view.index == SourceIndex, IsSplit, view.index == inventoryUI.inventory.SelectedHotbar);
            foreach (var view in chestSlots) view.Refresh(openedSlots.GetSlot(view.index), SourceIsChest && view.index == SourceIndex, IsSplit, false);
            string text = SourceIndex < 0 ? "Select a source slot" : (IsSplit ? "SPLIT HALF" : "MOVE / MERGE / SWAP") +
                "  -  " + Side(SourceIsChest).GetSlot(SourceIndex).Item.displayName;
            inventoryUI.statusLabel.text = text; selectionStatus.text = text;
        }
    }
}
