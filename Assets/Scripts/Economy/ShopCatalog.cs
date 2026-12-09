using System;
using UnityEngine;

namespace FarmLab
{
    [Serializable]
    public struct ShopEntry
    {
        public ItemDefinition item;
        [Min(0)] public int buyPrice, sellPrice;
    }
    [CreateAssetMenu(menuName = "Farm Lab/Shop Catalog")]
    public sealed class ShopCatalog : ScriptableObject
    {
        public ShopEntry[] entries;
        public string ConfigurationError()
        {
            if (entries == null || entries.Length == 0) return "Shop catalog is empty";
            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                if (entry.item == null || entry.buyPrice < 0 || entry.sellPrice < 0) return "Invalid shop item or price";
                for (int j = 0; j < i; j++)
                    if (entries[j].item == entry.item || entries[j].item.id == entry.item.id) return "Duplicate shop item ID";
            }
            return null;
        }
    }
}
