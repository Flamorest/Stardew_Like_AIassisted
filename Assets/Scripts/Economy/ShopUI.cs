using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class ShopUI : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public GameObject panel;
        public Button buyTab, sellTab, previousPage, nextPage, tradeOne, tradeFive;
        public Button[] rowButtons;
        public Image[] rowIcons;
        public Text[] rowLabels;
        public Text goldText, pageText, detailsText, reasonText, oneLabel, fiveLabel;
        public float closeDistance = 3.5f;
        public ShopStation Current { get; private set; }
        public Transform InteractionAnchor { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public bool Buying { get; private set; } = true;
        public int Page { get; private set; }
        public ItemDefinition SelectedItem { get; private set; }
        readonly List<ShopEntry> visible = new List<ShopEntry>();
        void Awake()
        {
            if (inventoryUI == null || panel == null || rowButtons.Length != 4 || rowIcons.Length != 4 || rowLabels.Length != 4 ||
                goldText == null || pageText == null || detailsText == null || reasonText == null || closeDistance <= 0)
                throw new System.InvalidOperationException("ShopUI: assign original inventory, panel, four rows, controls, texts and positive close distance.");
            buyTab.onClick.AddListener(() => SetBuying(true)); sellTab.onClick.AddListener(() => SetBuying(false));
            previousPage.onClick.AddListener(() => ChangePage(-1)); nextPage.onClick.AddListener(() => ChangePage(1));
            tradeOne.onClick.AddListener(() => Trade(1)); tradeFive.onClick.AddListener(() => Trade(5));
            for (int i = 0; i < rowButtons.Length; i++) { int row = i; rowButtons[i].onClick.AddListener(() => SelectRow(row)); }
        }
        void Update()
        {
            if (IsOpen && (Current == null || !Current.isActiveAndEnabled ||
                InteractionAnchor == null || ((Vector2)(inventoryUI.inventory.transform.position - InteractionAnchor.position)).sqrMagnitude > closeDistance * closeDistance)) Close();
        }
        public void Open(ShopStation station, Transform anchor = null)
        {
            Close(); inventoryUI.SetOpen(true); Current = station; Buying = true; Page = 0; SelectedItem = null;
            InteractionAnchor = anchor != null ? anchor : station.transform;
            panel.SetActive(true); inventoryUI.inventory.OnChanged += Refresh; Current.wallet.CoinsChanged += Refresh; Refresh();
        }
        public void Close()
        {
            if (!IsOpen) return;
            inventoryUI.inventory.OnChanged -= Refresh; Current.wallet.CoinsChanged -= Refresh;
            panel.SetActive(false); Current = null; InteractionAnchor = null; inventoryUI.SetOpen(false);
        }
        void OnDisable() { if (panel != null) Close(); }
        public void SetBuying(bool buying) { if (!IsOpen) return; Buying = buying; Page = 0; SelectedItem = null; Refresh(); }
        public void ChangePage(int delta) { if (!IsOpen) return; Page += delta; SelectedItem = null; Refresh(); }
        public void SelectRow(int row)
        {
            int index = Page * 4 + row;
            if (!IsOpen || row < 0 || row >= 4 || index >= visible.Count) return;
            SelectedItem = visible[index].item; Refresh();
        }
        void Trade(int quantity)
        {
            if (!IsOpen || SelectedItem == null) return;
            string name = SelectedItem.displayName;
            bool success = Buying ? Current.Buy(SelectedItem, quantity) : Current.Sell(SelectedItem, quantity);
            Refresh();
            if (success) reasonText.text = (Buying ? "Bought " : "Sold ") + name + " x" + quantity;
        }
        long Owned(ItemDefinition item)
        {
            long count = 0;
            for (int i = 0; i < PlayerInventory.Capacity; i++) { var slot = inventoryUI.inventory.GetSlot(i); if (slot.Item == item) count += slot.Count; }
            return count;
        }
        public void Refresh()
        {
            if (!IsOpen) return;
            visible.Clear();
            foreach (var entry in Current.catalog.entries)
                if (Buying ? entry.buyPrice > 0 : entry.sellPrice > 0 && entry.item.toolKind == ToolKind.None && !entry.item.id.EndsWith("_seed") && Owned(entry.item) > 0) visible.Add(entry);
            int pages = Mathf.Max(1, (visible.Count + 3) / 4); Page = Mathf.Clamp(Page, 0, pages - 1);
            bool selected = visible.Exists(e => e.item == SelectedItem);
            if (!selected) SelectedItem = visible.Count > 0 ? visible[Page * 4].item : null;
            goldText.text = Current.wallet.Coins + " G"; pageText.text = (Page + 1) + " / " + pages;
            previousPage.interactable = Page > 0; nextPage.interactable = Page + 1 < pages;
            buyTab.interactable = !Buying; sellTab.interactable = Buying;
            for (int i = 0; i < 4; i++)
            {
                int index = Page * 4 + i; rowButtons[i].gameObject.SetActive(index < visible.Count);
                if (index >= visible.Count) continue;
                var entry = visible[index]; rowIcons[i].sprite = entry.item.icon;
                rowLabels[i].text = entry.item.displayName + "\n" + (Buying ? entry.buyPrice : entry.sellPrice) + " G each   |   Owned " + Owned(entry.item);
                rowButtons[i].GetComponent<Image>().color = entry.item == SelectedItem ? new Color(.3f,.4f,.3f) : new Color(.15f,.22f,.22f);
            }
            string action = Buying ? "BUY" : "SELL"; oneLabel.text = action + "  x1"; fiveLabel.text = action + "  x5";
            detailsText.text = SelectedItem == null ? "No sale items in your bag" : SelectedItem.displayName;
            string oneReason = "Select an item", fiveReason = oneReason;
            tradeOne.interactable = SelectedItem != null && Current.CanTrade(SelectedItem, 1, Buying, out oneReason);
            tradeFive.interactable = SelectedItem != null && Current.CanTrade(SelectedItem, 5, Buying, out fiveReason);
            reasonText.text = "x1: " + oneReason + "   |   x5: " + fiveReason;
        }
    }
}
