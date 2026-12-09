using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
namespace FarmLab.Editor
{
    public static class Step12Setup
    {
        public const string Game="Assets/Scenes/Peninsula_Game.unity", Art="Assets/Art/Interiors/Step12/";
        public static readonly string[] Rooms={"Farmhouse_Interior","BeachShop_Interior","BeachFamily_Interior"};
        public static string ScenePath(int i)=>"Assets/Scenes/Interiors/"+Rooms[i]+".unity";
        public static readonly Vector2[] Approaches={new Vector2(26,63.6f),new Vector2(73.5f,23.6f),new Vector2(59,25.6f)};
        static Material Material=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
        [MenuItem("Tools/Farm Lab/Setup Step 12")]
        public static void Menu(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode required.");
            Directory.CreateDirectory("Assets/Scenes/Interiors");AssetDatabase.Refresh();
            foreach(var file in Directory.GetFiles(Art,"*.png"))Import(file.Replace('\\','/'));
            // Existing rooms are deliberately not regenerated: hand-edited furniture and walls survive reruns.
            for(int i=0;i<3;i++)if(!File.Exists(ScenePath(i)))BuildRoom(i);
            EditorSceneManager.OpenScene(Game);
            var ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            var transition=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
            if(transition==null)
            {
                transition=new GameObject("Step12_InteriorTransition").AddComponent<InteriorTransition>();
                transition.player=ui.inventory.GetComponent<PlayerMovement2D>();
                transition.cameraFollow=UnityEngine.Object.FindFirstObjectByType<PixelCameraFollow>();
                transition.inventoryUI=ui;transition.prompt=UnityEngine.Object.FindFirstObjectByType<InteractionUI>();
                transition.originalSleep=UnityEngine.Object.FindFirstObjectByType<SleepInteractable>();
                transition.originalShop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();
                transition.blockedInputs=new Behaviour[]{ui.inventory.GetComponent<PlayerToolController>(),ui.inventory.GetComponent<PlayerDropInput>(),ui,UnityEngine.Object.FindFirstObjectByType<InventoryDebugInput>()};
                var veil=new GameObject("Step12_TravelCurtain",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));
                var rect=(RectTransform)veil.transform;rect.SetParent(ui.transform,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                veil.GetComponent<Image>().color=new Color(.025f,.045f,.04f,1);transition.curtain=veil.GetComponent<CanvasGroup>();transition.curtain.alpha=0;veil.SetActive(false);
            }
            if(transition.blockedInputs[3]==null)transition.blockedInputs[3]=UnityEngine.Object.FindFirstObjectByType<InventoryDebugInput>();
            // Keep the old business components and all their data; only the competing outdoor query colliders retire.
            transition.originalSleep.GetComponent<Collider2D>().enabled=false;
            transition.originalShop.GetComponent<Collider2D>().enabled=false;
            var hint=UnityEngine.Object.FindFirstObjectByType<TimeHUD>().transform.Find("SleepHint").GetComponent<Text>();
            if(hint.text=="FARMHOUSE DOOR: E TO SLEEP")hint.text="DOOR: E ENTER | BED: E SLEEP";
            var farmDoor=transition.originalSleep.transform.position;
            var shopDoor=transition.originalShop.transform.position;
            var home=GameObject.Find("BeachHome");var homeSprite=home.GetComponent<SpriteRenderer>();
            // Inspected BeachHome 80x112: actual green front door centre x56, original pivot x40.
            var homeDoor=home.transform.TransformPoint(new Vector3((56-homeSprite.sprite.pivot.x)/homeSprite.sprite.pixelsPerUnit,0,0));
            homeDoor.y=home.GetComponent<Collider2D>().bounds.min.y-.3f;
            var positions=new[]{farmDoor,shopDoor,homeDoor};
            for(int i=0;i<3;i++)
            {
                var name="Step12_Door_"+Rooms[i];var obj=GameObject.Find(name);
                if(obj==null){obj=new GameObject(name);obj.transform.position=positions[i];var door=Trigger<InteriorDoor>(obj);door.transition=transition;door.doorId=Rooms[i]+"_outdoor";door.scenePath=ScenePath(i);}
            }
            var scenes=EditorBuildSettings.scenes.ToList();
            for(int i=0;i<3;i++){var index=scenes.FindIndex(s=>s.path==ScenePath(i));if(index<0)scenes.Add(new EditorBuildSettingsScene(ScenePath(i),true));else scenes[index]=new EditorBuildSettingsScene(ScenePath(i),true);}
            EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP12_SETUP_COMPLETE: existing world + 3 additive rooms; no old builders called.");
        }
        static void Import(string path)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer.userData=="FarmLab.Step12.v1")return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=new Vector2(.5f,new[]{"Floor","WallUpper","WallBase","Trim"}.Contains(Path.GetFileNameWithoutExtension(path))?.5f:0);settings.spriteGenerateFallbackPhysicsShape=false;
            importer.SetTextureSettings(settings);importer.userData="FarmLab.Step12.v1";importer.SaveAndReimport();
        }
        static Sprite Sprite(string id)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+id+".png");
        static Tile Tile(string id)
        {
            string path=Art+id+".asset";var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);if(tile!=null)return tile;
            tile=ScriptableObject.CreateInstance<Tile>();tile.sprite=Sprite(id);tile.colliderType=id=="Floor"?UnityEngine.Tilemaps.Tile.ColliderType.None:UnityEngine.Tilemaps.Tile.ColliderType.Grid;AssetDatabase.CreateAsset(tile,path);return tile;
        }
        static Transform Point(string name,Transform parent,float x,float y)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,y,0);return t;}
        static T Trigger<T>(GameObject go) where T:Component
        {var c=go.AddComponent<CircleCollider2D>();c.isTrigger=true;c.radius=.3f;return go.AddComponent<T>();}
        static Tilemap Map(string name,Transform parent,int order,bool solid)
        {
            var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));go.transform.SetParent(parent,false);var renderer=go.GetComponent<TilemapRenderer>();renderer.sharedMaterial=Material;renderer.sortingOrder=order;
            if(solid)go.AddComponent<TilemapCollider2D>();return go.GetComponent<Tilemap>();
        }
        static void Furniture(string id,string name,Transform parent,float x,float y,Vector2 size,float offset)
        {
            var t=Point(name,parent,x,y);var renderer=t.gameObject.AddComponent<SpriteRenderer>();renderer.sprite=Sprite(id);renderer.sharedMaterial=Material;renderer.spriteSortPoint=SpriteSortPoint.Pivot;t.gameObject.AddComponent<FootSorting>();
            var collider=t.gameObject.AddComponent<BoxCollider2D>();collider.size=size;collider.offset=new Vector2(0,offset);
        }
        static void BuildRoom(int i)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            float origin=160+i*64;int width=i==0?16:i==1?22:28,height=i==0?12:i==1?16:20;
            var root=new GameObject(Rooms[i]);root.transform.position=new Vector3(origin,0,0);var room=root.AddComponent<InteriorRoom>();
            room.cameraBounds=new Rect(origin,-3,width,height+4);
            var grid=new GameObject("Grid",typeof(Grid)).transform;grid.SetParent(root.transform,false);
            var floor=Map("Floor",grid,-400,false);var wall=Map("Walls",grid,-200,true);var floorTile=Tile("Floor");var upper=Tile("WallUpper");var wallBase=Tile("WallBase");var trim=Tile("Trim");
            int entrance=width/2;
            for(int x=1;x<width-1;x++)for(int y=1;y<height-1;y++)floor.SetTile(new Vector3Int(x,y),floorTile);
            for(int x=0;x<width;x++)
            {
                wall.SetTile(new Vector3Int(x,height-2),wallBase);wall.SetTile(new Vector3Int(x,height-1),upper);
                if(x!=entrance && x!=entrance-1)wall.SetTile(new Vector3Int(x,0),trim);
            }
            for(int y=1;y<height-2;y++)foreach(int x in new[]{0,width-1})
            {var cell=new Vector3Int(x,y);wall.SetTile(cell,trim);wall.SetTransformMatrix(cell,Matrix4x4.Rotate(Quaternion.Euler(0,0,x==0?-90:90)));}
            // The door gap has floor and a physical threshold beyond it; E is always explicit.
            floor.SetTile(new Vector3Int(entrance,0),floorTile);floor.SetTile(new Vector3Int(entrance-1,0),floorTile);
            var sill=Point("ThresholdCollision",root.transform,entrance,-.2f).gameObject.AddComponent<BoxCollider2D>();sill.size=new Vector2(2,.3f);
            room.entry=Point("Entry",root.transform,entrance,2);
            var exit=Point("Exit_E",root.transform,entrance,.7f);room.exit=Trigger<InteriorDoor>(exit.gameObject);room.exit.isExit=true;room.exit.doorId=Rooms[i]+"_exit";
            var doorArt=Point("DoorFrame",root.transform,entrance,0).gameObject.AddComponent<SpriteRenderer>();doorArt.sprite=Sprite("Door");doorArt.sharedMaterial=Material;doorArt.sortingOrder=-150;
            var furniture=Point("Furniture",root.transform,0,0);
            if(i==0)
            {
                Furniture("FarmBed","Bed",furniture,11,7,new Vector2(1.7f,2.5f),1.3f);
                Furniture("FarmBookcase","Bookcase",furniture,13,3,new Vector2(1.7f,.8f),.5f);
                Furniture("FarmTable","Table",furniture,6,4.5f,new Vector2(2.5f,1.7f),1);
                Furniture("Cabinet","BedsideCabinet",furniture,13,8,new Vector2(.9f,1.4f),.8f);
                Kitchen(furniture,2.5f,8);
                Furniture("Plant","Plant",furniture,2,2.5f,new Vector2(.65f,.65f),.4f);
                var action=Trigger<InteriorAction>(Point("Bed_E",root.transform,9.4f,8).gameObject);action.kind=InteriorActionKind.Sleep;room.actions=new[]{action};
                room.npcAnchors=Array.Empty<Transform>();
            }
            else if(i==1)
            {
                Furniture("Counter","DisplayCounter",furniture,11,11.5f,new Vector2(7.7f,1.5f),.8f);
                foreach(float x in new[]{3,19})Furniture("Shelf","Shelf_"+x,furniture,x,6,new Vector2(1.7f,.8f),.5f);
                foreach(float x in new[]{6,16})Furniture("Goods","Produce_"+x,furniture,x,6,new Vector2(1.7f,1.5f),.8f);
                Furniture("Plant","Plant",furniture,2,2,new Vector2(.65f,.65f),.4f);
                var action=Trigger<InteriorAction>(Point("Counter_E",root.transform,11,10.8f).gameObject);action.kind=InteriorActionKind.Shop;room.actions=new[]{action};room.npcAnchors=Array.Empty<Transform>();
            }
            else
            {
                // Rear two bedrooms, open central hall, front living, adjacent dining and kitchen.
                for(int x=1;x<width-1;x++)if(!new[]{6,7,18,19}.Contains(x))
                {wall.SetTile(new Vector3Int(x,11),wallBase);wall.SetTile(new Vector3Int(x,12),upper);}
                for(int y=13;y<height-2;y++)wall.SetTile(new Vector3Int(13,y),wallBase);
                for(int x=1;x<=4;x++)if(x!=3)wall.SetTile(new Vector3Int(x,6),wallBase);
                for(int y=7;y<=10;y++)wall.SetTile(new Vector3Int(4,y),wallBase);
                Furniture("DoubleBed","Grandparents_DoubleBed",furniture,6,14,new Vector2(2.7f,3.4f),1.8f);
                Furniture("Bookcase","Grandparents_Bookcase",furniture,10.5f,16,new Vector2(1.7f,.8f),.5f);
                Furniture("SingleBed","GranddaughterA_Bed",furniture,18,14,new Vector2(1.7f,3.4f),1.8f);
                Furniture("SingleBed","GranddaughterB_Bed",furniture,23,14,new Vector2(1.7f,3.4f),1.8f);
                Furniture("Bookcase","Girls_Bookcase",furniture,25.5f,16,new Vector2(1.7f,.8f),.5f);
                Furniture("Sofa","Living_Sofa",furniture,6,3.5f,new Vector2(2.7f,1.2f),.7f);
                Furniture("Table","Living_CoffeeTable",furniture,10,3,new Vector2(1.8f,1.2f),.7f);
                Furniture("Plant","Living_Plant",furniture,3,3,new Vector2(.65f,.65f),.4f);
                Furniture("DiningTable","Dining_Table",furniture,23,2.7f,new Vector2(3.7f,2),1.1f);
                foreach(float x in new[]{20.5f,25.8f})Furniture("Chair","Dining_Chair"+x,furniture,x,2.8f,new Vector2(.8f,.7f),.4f);
                Kitchen(furniture,23,8);
                Furniture("Fridge","Kitchen_Fridge",furniture,21,8,new Vector2(.9f,1.2f),.7f);
                Furniture("Sink","Washroom_Sink",furniture,2.5f,8.5f,new Vector2(.9f,1.4f),.8f);
                room.actions=Array.Empty<InteriorAction>();
                room.npcAnchors=new[]{Point("grandpa_bed",root.transform,4,14),Point("grandma_bed",root.transform,8,14),Point("granddaughter_a_bed",root.transform,16,14),Point("granddaughter_b_bed",root.transform,21,14),Point("family_living",root.transform,14,5)};
            }
            EditorSceneManager.SaveScene(scene,ScenePath(i));
        }
        static void Kitchen(Transform parent,float x,float y)
        {
            foreach(var pair in new[]{("Cabinet",0),("Stove",1),("Sink",2)})Furniture(pair.Item1,"Kitchen_"+pair.Item1,parent,x+pair.Item2,y,new Vector2(.9f,1.4f),.8f);
        }
    }
}
