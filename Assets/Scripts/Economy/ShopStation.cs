using UnityEngine;

namespace FarmLab
{
    public sealed class ShopStation : MonoBehaviour, IInteractable
    {
        public PlayerInventory inventory;
        public PlayerWallet wallet;
        public ShopCatalog catalog;
        public ShopUI shopUI;
        bool committing;
        public event System.Action Traded;
        public string ConfigurationError() => inventory == null || wallet == null || catalog == null || shopUI == null
            ? "ShopStation: assign player inventory, wallet, catalog and UI" : catalog.ConfigurationError();
        void Awake()
        { var error = ConfigurationError(); if (error != null) throw new System.InvalidOperationException(error); }
        public void Interact(InteractionUI _) => shopUI.Open(this);
        void OnDisable() { if (shopUI != null && shopUI.Current == this) shopUI.Close(); }
        public bool CanTrade(ItemDefinition item, int quantity, bool buying, out string reason)
            => Prepare(item, quantity, buying, out _, out _, out reason);
        public bool Buy(ItemDefinition item, int quantity) => Trade(item, quantity, true);
        public bool Sell(ItemDefinition item, int quantity) => Trade(item, quantity, false);
        bool Prepare(ItemDefinition item, int quantity, bool buying, out InventorySlots trial, out long delta, out string reason)
        {
            trial = null; delta = 0; reason = ConfigurationError();
            if (reason != null) return false;
            if (item == null || quantity <= 0) { reason = "Invalid item or quantity"; return false; }
            int price = 0;
            foreach (var entry in catalog.entries)
                if (entry.item == item) { price = buying ? entry.buyPrice : entry.sellPrice; break; }
            // Tools and seeds are never sale sources, even if a catalog is edited accidentally.
            if (price <= 0 || !buying && (item.toolKind != ToolKind.None || item.id.EndsWith("_seed")))
            { reason = "Item not traded"; return false; }
            long total = (long)price * quantity;
            if (total > int.MaxValue) { reason = "Trade amount too large"; return false; }
            delta = buying ? -total : total;
            if (buying && wallet.Coins < total) { reason = "Not enough gold"; return false; }
            if (!buying && total > (long)int.MaxValue - wallet.Coins) { reason = "Gold limit reached"; return false; }
            trial = inventory.Slots.Clone();
            if (buying ? trial.AddItem(item, quantity) != 0 : !trial.TryRemoveItem(item, quantity))
            { reason = buying ? "Inventory full" : "Not enough items"; return false; }
            reason = "Ready"; return true;
        }
        bool Trade(ItemDefinition item, int quantity, bool buying)
        {
            if (committing || !Prepare(item, quantity, buying, out var trial, out long delta, out _)) return false;
            committing = true;
            // Both values are final before either event. Prepare checked every possible failure.
            inventory.Slots.CopyFrom(trial, () => wallet.TryChangeCoins(delta));
            committing = false; Traded?.Invoke(); return true;
        }
    }
}
