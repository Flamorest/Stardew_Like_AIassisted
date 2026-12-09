using System;
using UnityEngine;

namespace FarmLab
{
    [CreateAssetMenu(menuName = "Farm Lab/Crafting Recipe", fileName = "NewRecipe")]
    public sealed class CraftingRecipe : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemDefinition item;
            [Min(1)] public int amount;
        }
        public string id, displayName;
        public Ingredient[] ingredients;
        public ItemDefinition result;
        [Min(1)] public int resultCount = 1;
        public string ConfigurationError()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || result == null || result.icon == null || resultCount < 1)
                return name + ": assign recipe ID/name, a result with icon and positive result count.";
            if (ingredients == null || ingredients.Length == 0) return name + ": assign at least one ingredient.";
            foreach (var ingredient in ingredients)
                if (ingredient.item == null || ingredient.amount < 1) return name + ": ingredients require an item and positive amount.";
            return null;
        }
    }
}
