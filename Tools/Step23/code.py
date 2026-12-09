from pathlib import Path
r=Path.cwd()
def put(n,s):
 p=r/('Assets/Scripts/Mine/'+n+'.cs');p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
put('MineGenerator','''using System;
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
        }
        public bool Walk(Vector2Int c)=>c.x>=0&&c.y>=0&&c.x<width&&c.y<height&&floor[c.x,c.y];
        public string Fingerprint()=>string.Join(";",rooms)+"/"+string.Join(";",spawns.Select(s=>s.cell+":"+s.type+":"+s.enemy));
    }
    [Serializable] public sealed class MineSave {public bool active;public int seed,floor=1,hp=100;public List<MineChange> changes=new List<MineChange>();}
    [Serializable] public sealed class MineChange {public int floor,id,hp;public bool enemy;}
}
''')
put('MineLevel','''using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace FarmLab
{
    [Serializable] public sealed class MineTheme {public TileBase floor,wall,edge,corner,decor;public Sprite stairs;}
    [Serializable] public sealed class MineDifficulty {public int theme,enemyHP=3,damage=8,rockHP=2;public float speed=1.2f;}
    public sealed class MineLevel:MonoBehaviour
    {
        public SaveSystem game;public InteriorRoom room;public Grid grid;public Tilemap ground,walls,decor;public MineTheme[] themes;public MineDifficulty[] floors;public Sprite[] rocks,slime,fly,skeleton;public int fixedSeed;public Vector2 homeReturn;public Transform actors;public MineGenerator Map {get;private set;}
        public MineDifficulty Config=>floors[game.mine.floor-1];
        public Vector2 World(Vector2Int cell)=>(Vector2)grid.GetCellCenterWorld((Vector3Int)cell);
        public Vector2Int Cell(Vector2 p)=>(Vector2Int)grid.WorldToCell(p);
        public void Bind(InteriorTransition transition)
        {
            game=transition.inventoryUI.GetComponent<ProcessingUI>().game;
            if(!game.mine.active)game.mine=new MineSave{active=true,seed=fixedSeed==0?Environment.TickCount:fixedSeed};
            Build();room.entry.position=World(Map.entry);room.exit.transform.position=World(Map.entry+Vector2Int.left);
        }
        public void Build()
        {
            foreach(Transform child in actors){child.gameObject.SetActive(false);Destroy(child.gameObject);}ground.ClearAllTiles();walls.ClearAllTiles();decor.ClearAllTiles();
            Map=new MineGenerator(game.mine.seed,game.mine.floor);var theme=themes[Config.theme];
            for(int y=0;y<Map.height;y++)for(int x=0;x<Map.width;x++){var c=new Vector3Int(x,y);if(Map.floor[x,y]){ground.SetTile(c,theme.floor);if((x*17+y*11)%113==0)decor.SetTile(c,theme.decor);}else {bool below=Map.Walk(new Vector2Int(x,y-1)),side=Map.Walk(new Vector2Int(x-1,y))||Map.Walk(new Vector2Int(x+1,y));walls.SetTile(c,below?theme.edge:side?theme.corner:theme.wall);}}
            foreach(var s in Map.spawns)
            {
                var change=game.mine.changes.FirstOrDefault(a=>a.floor==game.mine.floor&&a.id==s.Id(Map.width)&&a.enemy==s.enemy);if(change!=null&&change.hp==0)continue;
                var go=new GameObject(s.enemy?"Enemy":"Rock");go.SetActive(false);go.transform.SetParent(actors,false);go.transform.position=World(s.cell);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=game.farm.cropMaterial;go.AddComponent<FootSorting>();var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.65f,.5f);box.offset=Vector2.up*.2f;
                if(s.enemy){var e=go.AddComponent<MineEnemy>();e.level=this;e.id=s.Id(Map.width);e.kind=s.type;e.hp=change==null?Config.enemyHP:change.hp;e.frames=s.type==0?slime:s.type==1?fly:skeleton;sr.sprite=e.frames[0];go.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;}
                else{sr.sprite=rocks[s.type];var rock=go.AddComponent<MineRock>();rock.level=this;rock.id=s.Id(Map.width);rock.kind=s.type;rock.hp=change==null?Config.rockHP:change.hp;}go.SetActive(true);
            }
            var portal=new GameObject("Downstairs",typeof(SpriteRenderer),typeof(CircleCollider2D),typeof(MinePortal));portal.transform.SetParent(actors,false);portal.transform.position=World(Map.stairs);portal.GetComponent<SpriteRenderer>().sprite=theme.stairs;portal.GetComponent<SpriteRenderer>().sortingOrder=5;portal.GetComponent<CircleCollider2D>().isTrigger=true;portal.GetComponent<CircleCollider2D>().radius=.4f;portal.GetComponent<MinePortal>().level=this;Physics2D.SyncTransforms();
        }
        public bool Walk(Vector2 position)
        {
            foreach(var offset in new[]{new Vector2(-.28f,0),new Vector2(.28f,0),new Vector2(-.28f,.45f),new Vector2(.28f,.45f)})if(!Map.Walk(Cell(position+offset)))return false;
            return !actors.GetComponentsInChildren<MineRock>().Any(r=>r.hp>0&&Vector2.Distance(r.transform.position,position)<.65f);
        }
        public void Record(int id,bool enemy,int hp){var row=game.mine.changes.FirstOrDefault(c=>c.floor==game.mine.floor&&c.id==id&&c.enemy==enemy);if(row==null){row=new MineChange{floor=game.mine.floor,id=id,enemy=enemy};game.mine.changes.Add(row);}row.hp=hp;}
        void ClearDrops(){foreach(var w in game.spawner.itemParent.GetComponentsInChildren<WorldItem>())if(game.RoomAt(w.transform.position)=="Mine_Interior"){w.gameObject.SetActive(false);Destroy(w.gameObject);}}
        public void Next(){if(game.IsBusy||game.tools.IsActing||game.inventoryUI.IsWorldInputBlocked)return;if(game.mine.floor==5){game.interiors.prompt.Show("Mine","Exploration complete; returned to farm");game.interiors.UseDoor(room.exit);return;}ClearDrops();game.mine.floor++;Build();var body=game.inventory.GetComponent<Rigidbody2D>();body.position=World(Map.entry);game.inventory.transform.position=body.position;Physics2D.SyncTransforms();}
        public void Leave(){ClearDrops();game.mine=new MineSave();}
        public void Defeat(){game.interiors.ReturnToFarm(homeReturn);}
    }
    public sealed class MinePortal:MonoBehaviour,IInteractable {public MineLevel level;public void Interact(InteractionUI ui)=>level.Next();}
}
''')
put('MineRock','''using UnityEngine;
namespace FarmLab
{
    public sealed class MineRock:MonoBehaviour,IToolTarget
    {
        public MineLevel level;public int id,kind,hp;
        public bool Accepts(ToolKind tool)=>tool==ToolKind.Pickaxe&&hp>0;
        public void OnToolHit(ToolKind tool){if(!Accepts(tool))return;hp--;level.Record(id,false,hp);if(hp>0)return;GetComponent<Collider2D>().enabled=false;gameObject.SetActive(false);var ids=new[]{"stone","ore","copper_ore","iron_ore","crystal"};level.game.spawner.Spawn(level.game.Item(ids[kind]),1,transform.position);}
    }
}
''')
put('MineEnemy','''using System.Collections.Generic;
using UnityEngine;
namespace FarmLab
{
    public enum MineEnemyState { Idle,Chase,Warning,Dash,Cooldown,Windup }
    public sealed class MineEnemy:MonoBehaviour
    {
        public MineLevel level;public int id,kind,hp;public Sprite[] frames;public MineEnemyState State {get;private set;}
        float nextPath,timer;Vector2 dash;List<Vector3Int> route=new List<Vector3Int>();int step;SpriteRenderer visual;
        void Awake()=>visual=GetComponent<SpriteRenderer>();
        public void Hit(int damage){if(hp<=0)return;hp=Mathf.Max(0,hp-damage);level.Record(id,true,hp);visual.color=Color.red;if(hp>0)return;gameObject.SetActive(false);level.game.spawner.Spawn(level.game.Item("ore"),1,transform.position);}
        void FixedUpdate()
        {
            var g=level.game;if(g.IsBusy||g.interiors.IsTransitioning||g.dayTransition.IsTransitioning||g.inventoryUI.IsWorldInputBlocked||hp<=0)return;var target=(Vector2)g.inventory.transform.position;var pos=(Vector2)transform.position;float distance=Vector2.Distance(pos,target);timer-=Time.fixedDeltaTime;visual.sprite=frames[(int)(Time.time*6)%frames.Length];visual.color=State==MineEnemyState.Warning||State==MineEnemyState.Windup?Color.yellow:Color.white;visual.flipX=target.x<pos.x;
            if(State==MineEnemyState.Cooldown){if(timer<=0)State=MineEnemyState.Idle;return;}
            if(State==MineEnemyState.Warning){if(timer<=0){State=MineEnemyState.Dash;timer=.45f;}return;}
            if(State==MineEnemyState.Windup){if(timer<=0){if(distance<1.6f)g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);State=MineEnemyState.Cooldown;timer=1;}return;}
            if(State==MineEnemyState.Dash){Move(pos+dash*4*Time.fixedDeltaTime);if(distance<1)g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);if(timer<=0){State=MineEnemyState.Cooldown;timer=1.2f;}return;}
            if(distance>7){State=MineEnemyState.Idle;return;}
            if(kind==1&&distance<4){State=MineEnemyState.Warning;timer=.4f;dash=(target-pos).normalized;return;}
            if(distance<1.2f){if(kind==2){State=MineEnemyState.Windup;timer=.5f;}else{g.inventory.GetComponent<PlayerCombat>().Hurt(level.Config.damage);State=MineEnemyState.Cooldown;timer=.8f;}return;}
            State=MineEnemyState.Chase;if(Time.time>=nextPath){nextPath=Time.time+.7f;route=GridPathfinder.Search((Vector3Int)level.Cell(pos),(Vector3Int)level.Cell(target),c=>level.Map.Walk((Vector2Int)c)&&level.Walk(level.World((Vector2Int)c)),out _);step=1;}
            if(step<route.Count){var goal=level.World((Vector2Int)route[step]);Move(Vector2.MoveTowards(pos,goal,level.Config.speed*Time.fixedDeltaTime));if(Vector2.Distance(transform.position,goal)<.08f)step++;}
        }
        void Move(Vector2 point){if(level.Walk(point))GetComponent<Rigidbody2D>().MovePosition(point);}
    }
}
''')
put('PlayerCombat','''using UnityEngine;
namespace FarmLab
{
    public sealed class PlayerCombat:MonoBehaviour
    {
        public SaveSystem game;public SpriteRenderer blade;public float immunity=.6f;public int maxHP=100,damage=2;float invulnerable;
        public MineLevel Level=>game.interiors.CurrentRoom==null?null:game.interiors.CurrentRoom.mine;
        public void Hit(){if(Level==null)return;var point=(Vector2)transform.position+game.interiors.player.FacingVector;var visited=new System.Collections.Generic.HashSet<MineEnemy>();foreach(var c in Physics2D.OverlapBoxAll(point,new Vector2(1.3f,1.3f),0)){var enemy=c.GetComponent<MineEnemy>();if(enemy!=null&&visited.Add(enemy))enemy.Hit(damage);}}
        public void Hurt(int amount){if(Level==null||game.IsBusy||Time.time<invulnerable||game.mine.hp<=0)return;game.mine.hp=Mathf.Max(0,game.mine.hp-amount);invulnerable=Time.time+immunity;if(game.mine.hp==0)Level.Defeat();}
        void LateUpdate(){bool sword=game.tools.IsSwordSwing;blade.enabled=sword;if(sword){blade.transform.position=transform.position+(Vector3)game.interiors.player.FacingVector*.7f+Vector3.up*.6f;blade.transform.rotation=Quaternion.Euler(0,0,-game.interiors.player.Facing*90+Mathf.Sin(Time.time*18)*30);}GetComponent<SpriteRenderer>().color=Level!=null&&Time.time<invulnerable?new Color(1,.4f,.4f):Color.white;}
        void OnGUI(){if(Level==null)return;GUI.Label(new Rect(12,72,320,32),"Mine "+game.mine.floor+"F | HP "+game.mine.hp+"/"+maxHP+" | E stairs/entrance");}
    }
}
''')
# Small integration points keep original owner flows.
p=r/'Assets/Scripts/Interiors/InteriorRoom.cs';s=p.read_text().replace('public Transform entry;','public MineLevel mine;\n        public Transform entry;').replace('exit.transition=transition;','exit.transition=transition;\n            if(mine!=null)mine.Bind(transition);');p.write_text(s)
p=r/'Assets/Scripts/Interiors/InteriorTransition.cs';s=p.read_text().replace('public void UseDoor(InteriorDoor door)','public void ReturnToFarm(Vector2 position){returnPosition=position;UseDoor(CurrentRoom.exit);}\n        public void UseDoor(InteriorDoor door)').replace('var roomScene=CurrentRoom.gameObject.scene;','if(CurrentRoom.mine!=null)CurrentRoom.mine.Leave();\n                var roomScene=CurrentRoom.gameObject.scene;');p.write_text(s)
p=r/'Assets/Scripts/Player/PlayerToolController.cs';s=p.read_text().replace('public ToolKind ActiveTool','public bool IsSwordSwing {get;private set;}\n        public ToolKind ActiveTool');s=s.replace('if (item == null || item.toolKind == ToolKind.None)','if(item!=null&&item.id=="sword"){IsSwordSwing=true;ActiveTool=ToolKind.Hoe;}\n            else if (item == null || item.toolKind == ToolKind.None)');s=s.replace('ActiveTool = item.toolKind;','if(!IsSwordSwing)ActiveTool = item.toolKind;');s=s.replace('hitDelivered = true;','hitDelivered = true;\n            if(IsSwordSwing){GetComponent<PlayerCombat>().Hit();return;}');s=s.replace('IsActing = false; ActiveTool','IsActing = false; IsSwordSwing=false; ActiveTool');p.write_text(s)
p=r/'Assets/Scripts/Interaction/PlayerInteraction.cs';s=p.read_text().replace('if (target is InteriorDoor)','if (target is MinePortal) return "E  NEXT FLOOR / COMPLETE";\n            if (target is InteriorDoor)');p.write_text(s)
p=r/'Assets/Scripts/Save/SaveData.cs';s=p.read_text().replace('public int version = 1;','public MineSave mine;\n        public int version = 1;');p.write_text(s)
p=r/'Assets/Scripts/Save/SaveSystem.cs';s=p.read_text().replace('public PlayerInventory inventory;','public MineSave mine=new MineSave();\n        public PlayerInventory inventory;');s=s.replace('return data;','data.mine=JsonUtility.FromJson<MineSave>(JsonUtility.ToJson(mine));\n            return data;',1);s=s.replace('yield return interiors.RestoreLocation','mine=data.mine;\n                yield return interiors.RestoreLocation');s=s.replace('if(d==null)return "Missing snapshot";','if(d==null)return "Missing snapshot";\n            if(d.mine==null)d.mine=new MineSave();\n            if(d.mine.changes==null)d.mine.changes=new List<MineChange>();\n            if(d.mine.active!=(d.location!=null&&d.location.roomId=="Mine_Interior")||d.mine.floor<1||d.mine.floor>5||d.mine.hp<1||d.mine.hp>100||d.mine.changes.Count>2048||d.mine.changes.Any(c=>c==null||c.floor<1||c.floor>5||c.id<0||c.id>=48*32||c.hp<0||c.hp>100)||d.mine.changes.Select(c=>(c.floor,c.id,c.enemy)).Distinct().Count()!=d.mine.changes.Count)return "Invalid mine state";');p.write_text(s)
