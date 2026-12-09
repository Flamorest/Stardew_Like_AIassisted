using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FarmLab
{
    public sealed class MineGenerator
    {
        public struct Spawn {public Vector2Int cell;public int type;public bool enemy;public int Id(int width)=>cell.x+cell.y*width;}
        public readonly int width,height;public readonly bool[,] floor;public readonly List<RectInt> rooms=new List<RectInt>();public readonly List<Spawn> spawns=new List<Spawn>();public Vector2Int entry,stairs;
        public MineGenerator(int seed,int level,int w=48,int h=32)
        {
            width=w;height=h;floor=new bool[w,h];var random=new System.Random(unchecked(seed*397+level*7919));int target=random.Next(5,9);
            for(int attempt=0;attempt<240&&rooms.Count<target;attempt++){int rw=random.Next(5,10),rh=random.Next(5,8);var rect=new RectInt(random.Next(2,w-rw-2),random.Next(2,h-rh-2),rw,rh);if(rooms.Any(a=>new RectInt(a.x-1,a.y-1,a.width+2,a.height+2).Overlaps(rect)))continue;rooms.Add(rect);}
            if(rooms.Count<5){rooms.Clear();for(int y=0;y<2;y++)for(int x=0;x<3;x++)rooms.Add(new RectInt(3+x*14,3+y*14,8,8));}
            foreach(var room in rooms)foreach(var c in room.allPositionsWithin)floor[c.x,c.y]=true;
            Vector2Int Center(RectInt a)=>new Vector2Int(a.x+a.width/2,a.y+a.height/2);
            for(int i=1;i<rooms.Count;i++){var a=Center(rooms[i-1]);var b=Center(rooms[i]);bool horizontal=random.Next(2)==0;while(a!=b){if(horizontal&&a.x!=b.x||a.y==b.y)a.x+=Math.Sign(b.x-a.x);else a.y+=Math.Sign(b.y-a.y);floor[a.x,a.y]=true;floor[a.x+1,a.y]=true;}}
            entry=Center(rooms[0]);var distances=new Dictionary<Vector2Int,int>{{entry,0}};var queue=new Queue<Vector2Int>();queue.Enqueue(entry);var dirs=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};while(queue.Count>0){var c=queue.Dequeue();foreach(var d in dirs){var n=c+d;if(Walk(n)&&!distances.ContainsKey(n)){distances[n]=distances[c]+1;queue.Enqueue(n);}}}
            stairs=rooms.Select(Center).OrderByDescending(c=>distances[c]).First();var route=GridPathfinder.Search((Vector3Int)entry,(Vector3Int)stairs,c=>Walk((Vector2Int)c),out _);var reserved=new HashSet<Vector2Int>(route.Select(c=>(Vector2Int)c));
            foreach(var room in rooms)foreach(var c in new RectInt(room.x+1,room.y+1,room.width-2,room.height-2).allPositionsWithin)
            {
                if(reserved.Contains(c)||Vector2Int.Distance(c,entry)<4||Vector2Int.Distance(c,stairs)<3||spawns.Any(s=>Vector2Int.Distance(s.cell,c)<2))continue;
                int roll=random.Next(100);if(roll<10+level*2){bool enemy=roll<level+1;spawns.Add(new Spawn{cell=c,enemy=enemy,type=enemy?random.Next(level<3?2:3):random.Next(Math.Min(5,level+2))});}
            }
            if(level>=3)for(int kind=0;kind<3;kind++)if(!spawns.Any(s=>s.enemy&&s.type==kind)){int index=spawns.FindIndex(s=>!s.enemy);if(index>=0){var spawn=spawns[index];spawn.enemy=true;spawn.type=kind;spawns[index]=spawn;}}
        }
        public bool Walk(Vector2Int c)=>c.x>=0&&c.y>=0&&c.x<width&&c.y<height&&floor[c.x,c.y];
        public string Fingerprint()=>string.Join("",Enumerable.Range(0,width*height).Select(i=>floor[i%width,i/width]?"1":"0"))+entry+"/"+stairs+"/"+string.Join(";",rooms)+"/"+string.Join(";",spawns.Select(s=>s.cell+":"+s.type+":"+s.enemy));
    }
    [Serializable] public sealed class MineSave {public bool active;public int seed,floor=1,hp=100,width=48,height=32;public List<MineChange> changes=new List<MineChange>();}
    [Serializable] public sealed class MineChange {public int floor,id,hp;public bool enemy;}
}
