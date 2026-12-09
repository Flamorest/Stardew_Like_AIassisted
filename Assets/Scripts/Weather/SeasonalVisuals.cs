using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmLab
{
    public sealed class SeasonalVisuals : MonoBehaviour
    {
        [Serializable] public struct TileSet { public TileBase original; public TileBase[] seasons; }
        [Serializable] public struct PropSet
        {
            public SpriteRenderer renderer;
            public GatherableResource resource;
            public Sprite[] seasons, stumps;
        }
        public GameTime clock;
        public Tilemap[] tilemaps;
        public TileSet[] tiles;
        public PropSet[] props;
        public int AppliedSeason { get; private set; } = -1;
        public int ApplyCount { get; private set; }
        void OnEnable() { clock.SeasonChanged += Apply; Apply(); }
        void OnDisable() => clock.SeasonChanged -= Apply;
        public void Apply()
        {
            ApplySeason((int)clock.Season);
        }
#if UNITY_EDITOR
        // Preview only; no calendar, crop, NPC or inventory mutation.
        public void PreviewSeason(Season season) => ApplySeason((int)season);
#endif
        void ApplySeason(int season)
        {
            if (AppliedSeason == season) return;
            foreach (var map in tilemaps)
                foreach (var set in tiles)
                    map.SwapTile(AppliedSeason < 0 ? set.original : set.seasons[AppliedSeason], set.seasons[season]);
            ApplyProps(season);
            AppliedSeason = season; ApplyCount++;
        }
        public void RefreshVisuals()
        { if (AppliedSeason != (int)clock.Season) Apply(); else ApplyProps((int)clock.Season); }
        void ApplyProps(int season)
        {
            foreach (var set in props)
            {
                if (set.renderer == null || (set.resource != null && set.resource.Stage == ResourceStage.Removed)) continue;
                bool tree = set.resource != null && set.stumps.Length == 4;
                if (tree) set.resource.stumpSprite = set.stumps[season];
                set.renderer.sprite = tree && set.resource.Stage == ResourceStage.Stump ? set.stumps[season] : set.seasons[season];
            }
        }
    }
}
