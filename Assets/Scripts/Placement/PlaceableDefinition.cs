using System;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace FarmLab
{
    public enum PlacementKind { GroundTile, SolidPrefab }
    public enum PlacementScene { Farm, Farmhouse }
    [CreateAssetMenu(menuName="Farm Lab/Placeable")]
    public sealed class PlaceableDefinition : ScriptableObject
    {
        public ItemDefinition item;
        public PlacementKind kind;
        public PlacementScene allowedScene;
        public Vector2Int footprint=Vector2Int.one;
        public PlacedObject prefab;
        public TileBase[] groundTiles;
        public float visualScale=1;
        public bool removable=true,storage,workbench;
    }
    [Serializable] public sealed class PlacementZone
    {
        public string sceneId;
        public PlacementScene sceneType;
        public Vector2Int origin;
        public RectInt bounds;
        public RectInt[] protectedCells;
        public Tilemap overlay;
    }
}
