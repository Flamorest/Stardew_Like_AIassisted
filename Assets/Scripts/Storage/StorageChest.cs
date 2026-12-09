using UnityEngine;

namespace FarmLab
{
    public sealed class StorageChest : MonoBehaviour, IInteractable
    {
        public string chestId;
        public string displayName;
        public StorageUI storageUI;
        public InventorySlots Slots { get; } = new InventorySlots();
        void Awake()
        {
            if (string.IsNullOrWhiteSpace(chestId) || storageUI == null)
                throw new System.InvalidOperationException(name + ": assign a stable chestId and the scene StorageUI.");
        }
        public void Interact(InteractionUI ui) => storageUI.Open(this);
        void OnDisable()
        {
            if (storageUI != null && storageUI.Current == this) storageUI.Close();
        }
    }
}
