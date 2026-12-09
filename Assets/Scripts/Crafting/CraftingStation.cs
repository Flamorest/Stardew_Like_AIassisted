using System;
using UnityEngine;

namespace FarmLab
{
    public sealed class CraftingStation : MonoBehaviour, IInteractable
    {
        public PlayerInventory inventory;
        public CraftingUI craftingUI;
        public CraftingRecipe[] recipes;
        public event Action Crafted;
        public string ConfigurationError()
        {
            if (inventory == null || craftingUI == null || recipes == null || recipes.Length == 0)
                return "CraftingStation: assign the player, CraftingUI and recipes.";
            foreach (var recipe in recipes)
                if (recipe == null || recipe.ConfigurationError() != null) return "CraftingStation: invalid recipe configuration.";
            return null;
        }
        void Awake()
        {
            string error = ConfigurationError(); if (error != null) throw new InvalidOperationException(error);
        }
        public void Interact(InteractionUI ui) => craftingUI.Open(this);
        public bool CanCraft(CraftingRecipe recipe, out string reason) => TryPrepare(recipe, out _, out reason);
        public bool TryCraft(CraftingRecipe recipe)
        {
            if (!TryPrepare(recipe, out var prepared, out _)) return false;
            inventory.Slots.CopyFrom(prepared); NotifyCrafted(); return true;
        }
        public void NotifyCrafted()=>Crafted?.Invoke();
        bool TryPrepare(CraftingRecipe recipe, out InventorySlots prepared, out string reason)
        {
            prepared = null;
            reason = recipe == null ? "Select a recipe" : recipe.ConfigurationError();
            if (reason != null) return false;
            var trial = inventory.Slots.Clone();
            foreach (var ingredient in recipe.ingredients)
                if (!trial.TryRemoveItem(ingredient.item, ingredient.amount)) { reason = "Not enough materials"; return false; }
            if (trial.AddItem(recipe.result, recipe.resultCount) != 0) { reason = "Not enough bag space"; return false; }
            prepared = trial; reason = "Ready to craft"; return true;
        }
        void OnDisable()
        {
            if (craftingUI != null && craftingUI.Current == this) craftingUI.Close();
        }
    }
}
