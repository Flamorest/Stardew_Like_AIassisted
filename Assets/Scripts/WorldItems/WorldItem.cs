using System;
using UnityEngine;

namespace FarmLab
{
    public sealed class WorldItem : MonoBehaviour
    {
        [SerializeField] ItemDefinition item;
        [SerializeField, Min(0)] int count;
        public SpriteRenderer visual;
        public CircleCollider2D pickupTrigger;
        [Min(.1f)] public float visualSize = .85f;
        PlayerInventory blockedOwner;
        Collider2D blockedCollider;
        Collider2D pickupCandidate;
        public ItemDefinition Item => item;
        public int Count => count;
        public PlayerInventory BlockedOwner => blockedOwner;
        public bool IsConfigured => visual != null && pickupTrigger != null && pickupTrigger.isTrigger;

        void Awake() { if (item != null) ApplyVisual(); }
        void OnValidate() { if (item != null && visual != null) ApplyVisual(); }

        public void Initialize(ItemDefinition definition, int amount, PlayerInventory droppedBy = null)
        {
            if (definition == null || amount < 1 || amount > Mathf.Max(1, definition.maxStack))
                throw new ArgumentException("A world stack needs a definition and 1..maxStack items.");
            item = definition; count = amount;
            blockedOwner = null; blockedCollider = null;
            pickupCandidate = null;
            pickupTrigger.enabled = true;
            ApplyVisual();
            if (droppedBy != null) LockFor(droppedBy);
        }

        void ApplyVisual()
        {
            visual.sprite = item.icon;
            if (item.icon != null)
            {
                var size = item.icon.bounds.size;
                visual.transform.localScale = Vector3.one * (visualSize / Mathf.Max(size.x, size.y));
            }
        }

        public int Merge(int amount, PlayerInventory droppedBy = null)
        {
            if (count == 0 || amount <= 0) return amount;
            int added = Mathf.Min(amount, Mathf.Max(1, item.maxStack) - count);
            if (added <= 0) return amount;
            count += added;
            // Merging a freshly dropped stack must not bypass the leave-and-return rule.
            if (droppedBy != null) LockFor(droppedBy);
            return amount - added;
        }

        void LockFor(PlayerInventory owner)
        {
            blockedCollider = owner.GetComponent<Collider2D>();
            blockedOwner = blockedCollider != null && InPickupRange(blockedCollider) ? owner : null;
        }
        bool InPickupRange(Collider2D other)
        {
            Vector2 center = pickupTrigger.transform.TransformPoint(pickupTrigger.offset);
            float radius = pickupTrigger.radius * Mathf.Abs(pickupTrigger.transform.lossyScale.x);
            return (other.ClosestPoint(center) - center).sqrMagnitude <= radius * radius;
        }
        void FixedUpdate()
        {
            // Also covers an owner who was already outside at spawn, or left between physics contacts.
            if (blockedOwner != null && (blockedCollider == null || !InPickupRange(blockedCollider))) blockedOwner = null;
            // Trigger stay callbacks can stop when a stationary Rigidbody2D sleeps; keep checking this one known player.
            if (pickupCandidate != null) TryPickup(pickupCandidate);
        }
        void OnTriggerEnter2D(Collider2D other) => TryPickup(other);
        void OnTriggerStay2D(Collider2D other) => TryPickup(other);
        void OnTriggerExit2D(Collider2D other)
        {
            if (other == blockedCollider && !InPickupRange(other)) blockedOwner = null;
            if (other == pickupCandidate && !InPickupRange(other)) pickupCandidate = null;
        }
        void TryPickup(Collider2D other)
        {
            if (count == 0 || !other.TryGetComponent<PlayerInventory>(out var inventory)) return;
            pickupCandidate = other;
            if (inventory == blockedOwner || !InPickupRange(other)) return;
            int before = count;
            count = inventory.AddItem(item, count);
            if (count < before) inventory.NotifyPickup();
            if (count != 0) return;
            pickupTrigger.enabled = false;
            Destroy(gameObject);
        }
    }
}
