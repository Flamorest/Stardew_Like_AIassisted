using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmLab
{
    // Compatibility for existing Editor route tools; geometry is also used to build the shared cache.
    public sealed class NpcGridPath
    {
        readonly Grid grid;
        readonly Tilemap ground, details;
        readonly TileBase board;
        readonly RectInt bounds;
        readonly Vector2 size, offset;
        readonly Collider2D self;
        readonly LayerMask obstacles;
        readonly bool ignorePlaced;
        public NpcGridPath(Grid grid, Tilemap ground, Tilemap details, TileBase board, RectInt bounds, CapsuleCollider2D shape, LayerMask obstacles, bool ignorePlaced=false)
        {
            this.grid=grid; this.ground=ground; this.details=details; this.board=board; this.bounds=bounds;
            self=shape; size=Vector2.Scale(shape.size,shape.transform.lossyScale)+Vector2.one*.04f; offset=Vector2.Scale(shape.offset,shape.transform.lossyScale); this.obstacles=obstacles;this.ignorePlaced=ignorePlaced;
        }
        public static bool IsNpc(Collider2D collider)
        { var npc=collider.GetComponent<NpcInteractable>(); return npc!=null && npc.profile!=null; }
        bool Surface(Vector2 point)
        {
            var cell=grid.WorldToCell(point);
            return bounds.Contains(new Vector2Int(cell.x,cell.y)) && (ground.HasTile(cell) || details.GetTile(cell)==board);
        }
        public bool CanStand(Vector2 feet)
        {
            var center=feet+offset; var half=size*.5f;
            foreach(var corner in new[]{new Vector2(-half.x,-half.y),new Vector2(half.x,-half.y),new Vector2(-half.x,half.y),half})
                if(!Surface(center+corner))return false;
            foreach(var collider in Physics2D.OverlapBoxAll(center,size,0,obstacles))
                if(collider!=self && !collider.isTrigger && !IsNpc(collider) && collider.GetComponent<PlayerMovement2D>()==null && !(ignorePlaced&&collider.GetComponentInParent<PlacedObject>()!=null))return false;
            return true;
        }
        public bool CanWalk(Vector3Int cell) => cell.z==0 && bounds.Contains(new Vector2Int(cell.x,cell.y)) && CanStand(grid.GetCellCenterWorld(cell));
        public List<Vector3Int> FindPath(Vector3Int start,Vector3Int goal)
            => GridPathfinder.Search(start,goal,CanWalk,out _);
    }
}
