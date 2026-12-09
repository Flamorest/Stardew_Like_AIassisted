using UnityEngine;
using UnityEngine.Tilemaps;
namespace FarmLab
{
    // Water exists under land in this map. Require the actual water tile AND absence of land/surf/board.
    public sealed class FishingWater : MonoBehaviour
    {
        public Grid grid;
        public Tilemap water,ground,details;
        public TileBase sea,shallow,surf,board;
        public Collider2D waterCollision;
        public Vector2 pondCenter=new Vector2(44,49),pondRadii=new Vector2(4.8f,3.2f);
        [Range(2,5)] public float minimumRange=2,maximumRange=4;
        public FishingRegion RegionAt(Vector3Int cell)
        {
            var tile=water.GetTile(cell);var detail=details.GetTile(cell);
            if((tile!=sea&&tile!=shallow)||ground.HasTile(cell)||detail==surf||detail==board)return FishingRegion.None;
            Vector2 p=grid.GetCellCenterWorld(cell);p=(p-pondCenter)/pondRadii;
            return p.sqrMagnitude<1?FishingRegion.Freshwater:FishingRegion.Sea;
        }
        public bool TryLanding(Vector2 origin,Vector2 direction,Collider2D player,out Vector2 landing,out FishingRegion region)
        {
            landing=default;region=FishingRegion.None;
            var front=grid.WorldToCell(origin)+new Vector3Int(Mathf.RoundToInt(direction.x),Mathf.RoundToInt(direction.y));
            if(RegionAt(front)==FishingRegion.None)return false;
            // Follow contiguous water; never jump across a spit of land or a building to its far side.
            bool entered=false;
            for(float distance=.25f;distance<=maximumRange;distance+=.25f)
            {
                Vector2 point=origin+direction*distance;var current=RegionAt(grid.WorldToCell(point));
                if(current==FishingRegion.None){if(entered)return false;continue;}
                entered=true;if(distance<minimumRange)continue;
                point=grid.GetCellCenterWorld(grid.WorldToCell(point));
                foreach(var hit in Physics2D.LinecastAll(origin+Vector2.up*.2f,point))
                    if(hit.collider!=player&&hit.collider.gameObject!=waterCollision.gameObject&&!hit.collider.isTrigger)return false;
                landing=point;region=current;return true;
            }
            return false;
        }
    }
}
