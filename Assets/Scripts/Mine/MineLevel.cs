using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace FarmLab
{
    [Serializable] public sealed class MineTheme {public TileBase floor,wall,edge,corner,decor;public Sprite stairs;}
    [Serializable] public sealed class MineDifficulty {public int theme,enemyHP=3,damage=8,rockHP=2;public float speed=1.2f;}
    public sealed class MineLevel:MonoBehaviour
    {
        public SaveSystem game;public InteriorRoom room;public Grid grid;public Tilemap ground,walls,decor;public MineTheme[] themes;public MineDifficulty[] floors;public Sprite[] rocks,slime,fly,skeleton;readonly System.Collections.Generic.List<MineRock> rockActors=new System.Collections.Generic.List<MineRock>();public int fixedSeed;[Range(44,48)] public int mapWidth=48;[Range(28,32)] public int mapHeight=32;public Vector2 homeReturn;public Transform actors;public MineGenerator Map {get;private set;}
        public MineDifficulty Config=>floors[game.mine.floor-1];
        public Vector2 World(Vector2Int cell)=>(Vector2)grid.GetCellCenterWorld((Vector3Int)cell);
        public Vector2Int Cell(Vector2 p)=>(Vector2Int)grid.WorldToCell(p);
        public void Bind(InteriorTransition transition)
        {
            game=transition.inventoryUI.GetComponent<ProcessingUI>().game;
            if(!game.mine.active)game.mine=new MineSave{active=true,width=mapWidth,height=mapHeight,seed=fixedSeed==0?Environment.TickCount:fixedSeed};
            Build();room.entry.position=World(Map.entry);room.exit.transform.position=World(Map.entry+Vector2Int.left);
        }
        public void Build()
        {
            foreach(Transform child in actors){child.gameObject.SetActive(false);Destroy(child.gameObject);}rockActors.Clear();ground.ClearAllTiles();walls.ClearAllTiles();decor.ClearAllTiles();
            Map=new MineGenerator(game.mine.seed,game.mine.floor,game.mine.width,game.mine.height);room.cameraBounds=new Rect(512,0,Map.width,Map.height);var theme=themes[Config.theme];
            for(int y=0;y<Map.height;y++)for(int x=0;x<Map.width;x++){var c=new Vector3Int(x,y);if(Map.floor[x,y]){ground.SetTile(c,theme.floor);if((x*17+y*11)%113==0)decor.SetTile(c,theme.decor);}else {bool below=Map.Walk(new Vector2Int(x,y-1)),side=Map.Walk(new Vector2Int(x-1,y))||Map.Walk(new Vector2Int(x+1,y));walls.SetTile(c,below?theme.edge:side?theme.corner:theme.wall);}}
            foreach(var s in Map.spawns)
            {
                var change=game.mine.changes.FirstOrDefault(a=>a.floor==game.mine.floor&&a.id==s.Id(Map.width)&&a.enemy==s.enemy);if(change!=null&&change.hp==0)continue;
                var go=new GameObject(s.enemy?"Enemy":"Rock");go.SetActive(false);go.transform.SetParent(actors,false);go.transform.position=World(s.cell);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=game.farm.cropMaterial;go.AddComponent<FootSorting>();var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.65f,.5f);box.offset=Vector2.up*.2f;
                if(s.enemy){var e=go.AddComponent<MineEnemy>();e.level=this;e.id=s.Id(Map.width);e.kind=s.type;e.hp=change==null?Config.enemyHP:change.hp;e.frames=s.type==0?slime:s.type==1?fly:skeleton;sr.sprite=e.frames[0];go.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;}
                else{sr.sprite=rocks[s.type];var rock=go.AddComponent<MineRock>();rock.level=this;rock.id=s.Id(Map.width);rock.kind=s.type;rock.hp=change==null?Config.rockHP:change.hp;rockActors.Add(rock);}go.SetActive(true);
            }
            var portal=new GameObject("Downstairs",typeof(SpriteRenderer),typeof(CircleCollider2D),typeof(MinePortal));portal.transform.SetParent(actors,false);portal.transform.position=World(Map.stairs);portal.GetComponent<SpriteRenderer>().sprite=theme.stairs;portal.GetComponent<SpriteRenderer>().sortingOrder=5;portal.GetComponent<CircleCollider2D>().isTrigger=true;portal.GetComponent<CircleCollider2D>().radius=.4f;portal.GetComponent<MinePortal>().level=this;
            Label(portal.transform,game.mine.floor==5?"E COMPLETE":"E DOWN");Physics2D.SyncTransforms();
        }
        public bool Walk(Vector2 position)
        {
            foreach(var offset in new[]{new Vector2(-.28f,0),new Vector2(.28f,0),new Vector2(-.28f,.45f),new Vector2(.28f,.45f)})if(!Map.Walk(Cell(position+offset)))return false;
            return !rockActors.Any(r=>r.hp>0&&Vector2.Distance(r.transform.position,position)<.65f);
        }
        public void Record(int id,bool enemy,int hp){var row=game.mine.changes.FirstOrDefault(c=>c.floor==game.mine.floor&&c.id==id&&c.enemy==enemy);if(row==null){row=new MineChange{floor=game.mine.floor,id=id,enemy=enemy};game.mine.changes.Add(row);}row.hp=hp;}
        void ClearDrops(){foreach(var w in game.spawner.itemParent.GetComponentsInChildren<WorldItem>())if(game.RoomAt(w.transform.position)=="Mine_Interior"){w.gameObject.SetActive(false);Destroy(w.gameObject);}}
        public void Next(){if(game.IsBusy||game.tools.IsActing||game.inventoryUI.IsWorldInputBlocked)return;if(game.mine.floor==5){game.inventory.GetComponent<PlayerCombat>().MessageOnReturn("Exploration complete; returned to farm");game.interiors.UseDoor(room.exit);return;}ClearDrops();game.mine.floor++;Build();var body=game.inventory.GetComponent<Rigidbody2D>();body.position=World(Map.entry);game.inventory.transform.position=body.position;Physics2D.SyncTransforms();}
        public static void Label(Transform parent,string message){var go=new GameObject("Label",typeof(TextMesh));go.transform.SetParent(parent,false);go.transform.localPosition=Vector3.up*.8f;var text=go.GetComponent<TextMesh>();text.text=message;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=32;text.characterSize=.45f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color(1,.8f,.4f);go.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;go.GetComponent<MeshRenderer>().sortingOrder=3101;}
        public void Leave(){ClearDrops();game.mine=new MineSave();}
        public void Defeat(){game.inventory.GetComponent<PlayerCombat>().MessageOnReturn("Recovered at farmhouse; carried items kept");game.interiors.ReturnToFarm(homeReturn);}
    }
    public sealed class MinePortal:MonoBehaviour,IInteractable {public MineLevel level;public void Interact(InteractionUI ui)=>level.Next();}
}
