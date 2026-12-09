using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmLab
{
    // One outdoor cache shared by the four original residents. No per-node physics in A*.
    public sealed class GridPathfinder : MonoBehaviour
    {
        public Grid grid;
        public Tilemap ground, details;
        public TileBase boardTile;
        public RectInt bounds = new RectInt(0,0,96,80);
        public CapsuleCollider2D footprint;
        public LayerMask obstacleMask = 1;
        public PlacementController placement;
        public GatherableResource[] resources;
        public int ObstacleVersion { get; private set; }
        public int Queries { get; private set; }
        public int StaticBuilds { get; private set; }
        public double WorstQueryMilliseconds { get; private set; }
        public int LastExpanded { get; private set; }
        bool[,] walkable;
        NpcGridPath sampler;
        readonly HashSet<Vector3Int> solids = new HashSet<Vector3Int>();
        public static readonly Vector3Int[] Steps = {Vector3Int.down,Vector3Int.right,Vector3Int.up,Vector3Int.left};
        void OnEnable()
        {
            placement.ObstaclesChanged += PlacementChanged;
            foreach(var resource in resources)resource.ObstacleChanged += ResourceChanged;
        }
        void OnDisable()
        {
            placement.ObstaclesChanged -= PlacementChanged;
            foreach(var resource in resources)resource.ObstacleChanged -= ResourceChanged;
        }
        void EnsureReady(){if(walkable==null)RefreshAfterRestore();}
        public void RefreshAfterRestore()
        {
            Physics2D.SyncTransforms();
            sampler=new NpcGridPath(grid,ground,details,boardTile,bounds,footprint,obstacleMask,true);
            walkable=new bool[bounds.width,bounds.height];
            foreach(var p in bounds.allPositionsWithin)Cache((Vector3Int)p);
            StaticBuilds++;RefreshSolids();ObstacleVersion++;
        }
        void Cache(Vector3Int cell)=>walkable[cell.x-bounds.xMin,cell.y-bounds.yMin]=sampler.CanWalk(cell);
        void RefreshSolids()
        {
            solids.Clear();
            foreach(var obj in placement.Objects)
                if(string.IsNullOrEmpty(obj.sceneId)&&obj.definition.kind==PlacementKind.SolidPrefab)
                    foreach(var cell in obj.Cells.allPositionsWithin)solids.Add((Vector3Int)cell);
        }
        void PlacementChanged(){RefreshSolids();ObstacleVersion++;}
        void ResourceChanged(Bounds changed)
        {
            if(walkable==null)return;
            Physics2D.SyncTransforms();
            // Include the old AND new shape plus the resident's footprint, not the entire map.
            changed.Expand(2);var min=grid.WorldToCell(changed.min);var max=grid.WorldToCell(changed.max);
            for(int y=Mathf.Max(bounds.yMin,min.y);y<=Mathf.Min(bounds.yMax-1,max.y);y++)
                for(int x=Mathf.Max(bounds.xMin,min.x);x<=Mathf.Min(bounds.xMax-1,max.x);x++)Cache(new Vector3Int(x,y));
            ObstacleVersion++;
        }
        public bool CanWalk(Vector3Int cell)
        {
            EnsureReady();return cell.z==0&&bounds.Contains((Vector2Int)cell)&&walkable[cell.x-bounds.xMin,cell.y-bounds.yMin]&&!solids.Contains(cell);
        }
        public bool CanStand(Vector2 feet){EnsureReady();return sampler.CanStand(feet)&&!solids.Contains(grid.WorldToCell(feet));}
        public List<Vector3Int> FindPath(Vector3Int start,Vector3Int goal,int maxGoalSearchRadius=0)
        {
            EnsureReady();var timer=System.Diagnostics.Stopwatch.StartNew();Queries++;int expanded=0;
            List<Vector3Int> result;
            if(CanWalk(goal))result=Search(start,goal,CanWalk,out expanded);
            else
            {
                result=new List<Vector3Int>();
                // Bounded rings only when the requested stand cell itself is occupied.
                for(int radius=1;radius<=maxGoalSearchRadius&&result.Count==0;radius++)
                    for(int y=-radius;y<=radius&&result.Count==0;y++)
                        for(int x=-radius;x<=radius&&result.Count==0;x++)
                        {
                            if(Mathf.Abs(x)+Mathf.Abs(y)!=radius)continue;
                            var candidate=goal+new Vector3Int(x,y);if(!CanWalk(candidate))continue;
                            result=Search(start,candidate,CanWalk,out int count);expanded+=count;
                        }
            }
            timer.Stop();LastExpanded=expanded;WorstQueryMilliseconds=Math.Max(WorstQueryMilliseconds,timer.Elapsed.TotalMilliseconds);return result;
        }
        public static int Manhattan(Vector3Int a,Vector3Int b)=>Mathf.Abs(a.x-b.x)+Mathf.Abs(a.y-b.y);
        // Uniform edge cost 1; Manhattan is admissible for these four cardinal neighbours.
        public static List<Vector3Int> Search(Vector3Int start,Vector3Int goal,Func<Vector3Int,bool> canWalk,out int expanded)
        {
            expanded=0;var result=new List<Vector3Int>();if(!canWalk(start)||!canWalk(goal))return result;
            var open=new List<Vector3Int>{start};var inOpen=new HashSet<Vector3Int>{start};var closed=new HashSet<Vector3Int>();
            var cameFrom=new Dictionary<Vector3Int,Vector3Int>();var gScore=new Dictionary<Vector3Int,int>{{start,0}};
            var fScore=new Dictionary<Vector3Int,int>{{start,Manhattan(start,goal)}};
            while(open.Count>0)
            {
                int best=0;for(int i=1;i<open.Count;i++)if(fScore[open[i]]<fScore[open[best]])best=i;
                var current=open[best];open.RemoveAt(best);inOpen.Remove(current);expanded++;
                if(current==goal)
                {
                    for(var cell=goal;cell!=start;cell=cameFrom[cell])result.Add(cell);
                    result.Add(start);result.Reverse();return result;
                }
                closed.Add(current);
                foreach(var step in Steps)
                {
                    var neighbour=current+step;if(closed.Contains(neighbour)||!canWalk(neighbour))continue;
                    int score=gScore[current]+1;if(gScore.TryGetValue(neighbour,out int old)&&score>=old)continue;
                    cameFrom[neighbour]=current;gScore[neighbour]=score;fScore[neighbour]=score+Manhattan(neighbour,goal);
                    if(inOpen.Add(neighbour))open.Add(neighbour);
                }
            }
            return result;
        }
    }
}
