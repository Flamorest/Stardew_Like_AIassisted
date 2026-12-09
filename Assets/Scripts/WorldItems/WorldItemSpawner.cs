using System;
using UnityEngine;

namespace FarmLab
{
    public sealed class WorldItemSpawner : MonoBehaviour
    {
        public WorldItem prefab;
        public Transform itemParent;
        [Min(0)] public float mergeRadius = .75f;
        public WorldItem RestoreStack(ItemDefinition item,int count,Vector2 position,PlayerInventory blockedOwner)
        {
            var stack=Instantiate(prefab,position,Quaternion.identity,itemParent);stack.name="World_"+item.id;
            stack.Initialize(item,count,blockedOwner);stack.enabled=false;stack.pickupTrigger.enabled=false;return stack;
        }

        public bool CanSpawn(ItemDefinition item) => isActiveAndEnabled && item != null && item.icon != null &&
            prefab != null && prefab.IsConfigured && itemParent != null;

        public void Spawn(ItemDefinition item, int count, Vector3 position, PlayerInventory droppedBy = null)
        {
            if (!CanSpawn(item) || count <= 0) throw new ArgumentException("Configure the world item prefab/parent and pass a valid item/count.");
            // Make repeated Spawn calls in the same frame see the previous call's new colliders.
            Physics2D.SyncTransforms();
            var nearby = Physics2D.OverlapCircleAll(position, mergeRadius);
            int nearbyStacks = 0;
            foreach (var collider in nearby)
            {
                if (!collider.TryGetComponent<WorldItem>(out var stack) || stack.Count == 0) continue;
                if (Vector2.Distance(stack.transform.position, position) > mergeRadius) continue;
                nearbyStacks++;
                if (stack.Item == item) count = stack.Merge(count, droppedBy);
                if (count == 0) return;
            }
            int limit = Mathf.Max(1, item.maxStack);
            while (count > 0)
            {
                int amount = Mathf.Min(count, limit);
                // Keep offsets inside the player's foot-collider footprint, rather than throwing toward a wall/sea.
                Vector3 offset = Vector3.zero;
                if (nearbyStacks > 0)
                {
                    float angle = (nearbyStacks - 1) * Mathf.PI / 4;
                    offset = new Vector3(Mathf.Round(Mathf.Cos(angle) * 4) / 16,
                        Mathf.Round(Mathf.Sin(angle)) / 16, 0);
                }
                var stack = Instantiate(prefab, position + offset, Quaternion.identity, itemParent);
                stack.name = "World_" + item.id;
                stack.Initialize(item, amount, droppedBy);
                count -= amount; nearbyStacks++;
            }
        }
    }
}
