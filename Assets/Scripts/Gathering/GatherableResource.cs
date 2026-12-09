using System;
using UnityEngine;

namespace FarmLab
{
    [Serializable]
    public sealed class DropEntry
    {
        public ItemDefinition item;
        [Min(1)] public int minCount = 1, maxCount = 1;
        [Range(0, 1)] public float probability = 1;
    }

    public enum ResourceStage { Whole, Stump, Removed }

    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class GatherableResource : MonoBehaviour, IToolTarget
    {
        public string persistentId;
        public ToolKind acceptedTool = ToolKind.Axe;
        [Min(1)] public int maxHits = 4;
        public DropEntry[] drops = Array.Empty<DropEntry>();
        public WorldItemSpawner spawner;
        public Vector2 dropOffset = new Vector2(0, -.75f);
        public Color hitColor = new Color(1, .7f, .3f);
        [Min(0)] public float flashSeconds = .18f;

        [Header("Optional tree -> stump stage")]
        public Sprite stumpSprite;
        [Min(1)] public int stumpHits = 2;
        public DropEntry[] stumpDrops = Array.Empty<DropEntry>();
        public Vector2 stumpColliderSize = new Vector2(.65f, .5f);
        public Vector2 stumpColliderOffset = new Vector2(0, .15f);

        public int RemainingHits { get; private set; }
        public ResourceStage Stage { get; private set; }
        public event Action<ToolKind> HitSucceeded;
        public event Action<Bounds> ObstacleChanged;
        SpriteRenderer visual;
        BoxCollider2D shape;
        Color originalColor;
        float flashUntil;
        bool available;
        Sprite wholeSprite;
        Vector2 wholeSize, wholeOffset;

        public ResourceSave CaptureState() => new ResourceSave {id=persistentId,hp=RemainingHits,stage=Stage};
        public void RestoreState(ResourceSave data)
        {
            Stage=data.stage;RemainingHits=data.hp;available=Stage!=ResourceStage.Removed;flashUntil=0;visual.color=originalColor;
            visual.enabled=shape.enabled=available;visual.sprite=Stage==ResourceStage.Stump?stumpSprite:wholeSprite;
            shape.size=Stage==ResourceStage.Stump?stumpColliderSize:wholeSize;shape.offset=Stage==ResourceStage.Stump?stumpColliderOffset:wholeOffset;
        }

        void Awake()
        {
            string error = ConfigurationError();
            if (error != null) throw new InvalidOperationException(name + ": " + error);
            visual = GetComponent<SpriteRenderer>(); shape = GetComponent<BoxCollider2D>();
            originalColor = visual.color; RemainingHits = maxHits; available = true;
            wholeSprite=visual.sprite;wholeSize=shape.size;wholeOffset=shape.offset;
        }

        public bool Accepts(ToolKind tool) => available && tool == acceptedTool;

        public void OnToolHit(ToolKind tool)
        {
            if (!Accepts(tool)) return;
            RemainingHits--;
            HitSucceeded?.Invoke(tool);
            visual.color = hitColor; flashUntil = Time.time + flashSeconds;
            if (RemainingHits > 0) return;
            var previousBounds=shape.bounds;

            // Close this settlement before Spawn; Destroy itself is deferred until end of frame.
            available = false;
            var currentDrops = Stage == ResourceStage.Stump ? stumpDrops : drops;
            bool becomesStump = Stage == ResourceStage.Whole && stumpSprite != null;
            if (!becomesStump)
            {
                Stage = ResourceStage.Removed;
                shape.enabled = false; visual.enabled = false;
            }
            SpawnDrops(currentDrops);
            if (becomesStump)
            {
                Stage = ResourceStage.Stump;
                visual.sprite = stumpSprite;
                shape.size = stumpColliderSize; shape.offset = stumpColliderOffset;
                RemainingHits = stumpHits; available = true;
            }
            else if (string.IsNullOrEmpty(persistentId)) Destroy(gameObject);
            if(shape.enabled)previousBounds.Encapsulate(shape.bounds);ObstacleChanged?.Invoke(previousBounds);
        }

        void SpawnDrops(DropEntry[] entries)
        {
            Vector3 position = transform.TransformPoint(dropOffset);
            foreach (var drop in entries)
            {
                if (drop.probability <= 0 || (drop.probability < 1 && UnityEngine.Random.value >= drop.probability)) continue;
                int amount = UnityEngine.Random.Range(drop.minCount, drop.maxCount + 1);
                spawner.Spawn(drop.item, amount, position);
            }
        }
        void Update()
        {
            if (flashUntil > 0 && Time.time >= flashUntil) { visual.color = originalColor; flashUntil = 0; }
        }
        void OnDisable() { if (visual != null) visual.color = originalColor; }

        // Editor checks this too, so broken references/ranges are explicit configuration errors.
        public string ConfigurationError()
        {
            if (spawner == null) return "Assign the existing Step02 WorldItemSpawner.";
            if (acceptedTool != ToolKind.Axe && acceptedTool != ToolKind.Pickaxe) return "Resources accept Axe or Pickaxe.";
            if (maxHits < 1 || stumpHits < 1) return "Hit counts must be positive.";
            if (stumpSprite != null && (stumpColliderSize.x <= 0 || stumpColliderSize.y <= 0)) return "Stump collider size must be positive.";
            foreach (var entries in new[] { drops, stumpDrops })
            {
                if (entries == null) return "Drop arrays must be assigned (empty is allowed).";
                foreach (var drop in entries)
                    if (drop == null || drop.item == null || drop.item.icon == null || drop.minCount < 1 || drop.maxCount < drop.minCount ||
                        drop.maxCount == int.MaxValue || drop.probability < 0 || drop.probability > 1)
                        return "Each drop needs an item/icon, 1 <= minCount <= maxCount < int.MaxValue and probability 0..1.";
            }
            return null;
        }
    }
}
