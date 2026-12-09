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
    public static class Step20Setup
    {
        public const string Art="Assets/Art/Animals/Step20/",Data="Assets/Data/Animals/Step20/";
        public static string Root=>Path.GetFullPath(Path.GetFileName(Environment.CurrentDirectory)==".s20"?"..":".");
        public static readonly string[] Species={"chicken","cow","sheep","goat"},Rooms={"Coop_Interior","Barn_Interior"};
        public static string RoomPath(int i)=>"Assets/Scenes/Interiors/"+Rooms[i]+".unity";
        public static void Regression()=>Step17Input.Start("PlacementBoundary");
        public static void Fishing()=>Step17Input.Start("Fishing");
        public static void PrepareRelease()
        {RepairOwnedLayouts();Step19Setup.Api();Final();Build();}
        public static void Final()
        {
            AssetDatabase.Refresh();EditorSceneManager.OpenScene(Step11Setup.ScenePath);var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var h=game.husbandry;
            if(game.items.Length!=49||game.items.Select(i=>i.id).Distinct().Count()!=49||game.rooms.Length!=5||game.npcs.Length!=4||game.resources.Length!=58||game.chests.Length!=2||h.definitions.Length!=4)throw new Exception("Registry/configuration mismatch");
            foreach(var def in h.definitions)
            {if(def.product==null||def.productionDays<1||def.buyPrice<0||def.adult.Length!=(def.speciesId=="chicken"?16:12)||def.adult.Any(s=>s==null)||def.growDays>0&&def.young.Any(s=>s==null))throw new Exception("Invalid animal definition "+def.name);}
            var area=h.buildings[0].outdoors;int capacity=h.buildings[0].capacity;h.buildings[0].capacity=6;Setup();if(h.buildings[0].capacity!=6||h.buildings[0].outdoors!=area)throw new Exception("Repeat Setup overwrites tuning");h.buildings[0].capacity=capacity;
            foreach(var room in game.rooms)EditorSceneManager.OpenScene(room.scenePath,OpenSceneMode.Additive);
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g=>g.scene.IsValid()))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)throw new Exception("Missing script "+go.name);
            Debug.Log("STEP20_FINAL_COMPLETE 49IDs/4species/5rooms/4NPC/58resources/2fixedchests/Setup idempotent");
        }
        public static void Build()
        {
            string output=Path.Combine(Root,"Builds/Step20-Windows/Step20.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var rooms=Enumerable.Range(0,3).Select(Step12Setup.ScenePath).Concat(Enumerable.Range(0,2).Select(RoomPath));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Step11Setup.ScenePath}.Concat(rooms).ToArray(),target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.None,extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText(Path.Combine(Root,"Logs/Step20/Build.txt"),result.summary.result+"\nerrors="+result.summary.totalErrors+"\nbytes="+result.summary.totalSize+"\nBuildOptions=None\n");if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Step20 build failed");Debug.Log("STEP20_BUILD_COMPLETE");
        }
        static Material Material=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
        static Sprite Sprite(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+name+".png");
        [MenuItem("Tools/Farm Lab/Step20/Setup incrementally")]
        public static void Menu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new Exception("Exit Play first");if(SceneManager.GetActiveScene().path!=Step11Setup.ScenePath)EditorSceneManager.OpenScene(Step11Setup.ScenePath);
            if(UnityEngine.Object.FindFirstObjectByType<AnimalHusbandry>()!=null){Debug.Log("STEP20 already configured; manual settings retained");return;}
            Directory.CreateDirectory(Data);Directory.CreateDirectory("Assets/Prefabs/Animals/Step20");AssetDatabase.Refresh();
            foreach(var path in Directory.GetFiles(Art,"*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Custom;string n=Path.GetFileNameWithoutExtension(path);settings.spritePivot=n.Contains('_')&&!new[]{"egg_white","egg_brown","cow_milk","goat_milk"}.Contains(n)?new Vector2(.5f,.125f):new Vector2(.5f,.5f);
                if(n=="wool"||n=="hay")settings.spritePivot=Vector2.one*.5f;if(n.EndsWith("Exterior")||n=="Trough")settings.spritePivot=new Vector2(.5f,0);settings.spriteGenerateFallbackPhysicsShape=false;importer.SetTextureSettings(settings);importer.SaveAndReimport();
            }
            var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var catalog=game.interiors.originalShop.catalog;var items=game.items.ToList();var entries=catalog.entries.ToList();
            string[] ids={"egg_white","egg_brown","cow_milk","goat_milk","wool","hay"};int[] sell={20,20,60,90,80,1};
            foreach(string id in ids)
            {int i=Array.IndexOf(ids,id);var item=ScriptableObject.CreateInstance<ItemDefinition>();item.id=id;item.displayName=id.Replace('_',' ');item.maxStack=99;item.icon=Sprite(id);AssetDatabase.CreateAsset(item,"Assets/Data/Items/"+id+".asset");items.Add(item);entries.Add(new ShopEntry{item=item,buyPrice=id=="hay"?5:0,sellPrice=sell[i]});}
            game.items=items.ToArray();catalog.entries=entries.ToArray();EditorUtility.SetDirty(catalog);
            var root=new GameObject("Step20_Husbandry");var owner=root.AddComponent<AnimalHusbandry>();owner.game=game;owner.hayItem=game.Item("hay");owner.animalRoot=new GameObject("Animals").transform;owner.animalRoot.SetParent(root.transform,false);
            owner.buildings=new[]{new AnimalBuilding{id="coop",sceneId=Rooms[0],outdoors=new RectInt(59,63,6,2),indoors=new RectInt(387,3,10,5),outsideFeeder=new Vector2(62.5f,63.5f),insideFeeder=new Vector2(392.5f,6.5f)},new AnimalBuilding{id="barn",sceneId=Rooms[1],outdoors=new RectInt(51,65,4,4),indoors=new RectInt(451,3,10,5),outsideFeeder=new Vector2(52.5f,67.5f),insideFeeder=new Vector2(456.5f,6.5f)}};
            owner.definitions=new AnimalDefinition[4];int[] days={3,0,4,4},period={1,1,3,2},prices={100,300,180,200};string[] babies={"chick",null,"lamb","kid"},adults={"chicken","cow_brown","sheep","goat"},products={"egg_brown","cow_milk","wool","goat_milk"};
            Sprite[] Frames(string key)=>new[]{"Down","Right","Up","Left"}.Take(key=="chick"||key=="chicken"?4:3).SelectMany(dir=>Enumerable.Range(0,4).Select(frame=>Sprite(key+"_"+dir+"_"+frame))).ToArray();
            for(int i=0;i<4;i++)
            {var def=ScriptableObject.CreateInstance<AnimalDefinition>();def.speciesId=Species[i];def.displayName=Species[i];def.buildingId=i==0?"coop":"barn";def.growDays=days[i];def.productionDays=period[i];def.buyPrice=prices[i];def.young=babies[i]==null?Array.Empty<Sprite>():Frames(babies[i]);def.adult=Frames(adults[i]);def.sheared=i==2?Frames("sheared"):Array.Empty<Sprite>();def.whiteAdult=i==1?Frames("cow_white"):Array.Empty<Sprite>();def.product=game.Item(products[i]);if(i==0)def.adultBody=new Vector2(.6f,.35f);AssetDatabase.CreateAsset(def,Data+Species[i]+".asset");owner.definitions[i]=def;}
            var animal=new GameObject("FarmAnimal",typeof(SpriteRenderer),typeof(Rigidbody2D),typeof(BoxCollider2D),typeof(FootSorting),typeof(FarmAnimal));animal.layer=2;animal.SetActive(false);animal.GetComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;animal.GetComponent<Rigidbody2D>().gravityScale=0;animal.GetComponent<Rigidbody2D>().constraints=RigidbodyConstraints2D.FreezeRotation;animal.GetComponent<Rigidbody2D>().interpolation=RigidbodyInterpolation2D.Interpolate;animal.GetComponent<SpriteRenderer>().sharedMaterial=Material;animal.GetComponent<SpriteRenderer>().sprite=Sprite("chick_Down_0");animal.GetComponent<SpriteRenderer>().spriteSortPoint=SpriteSortPoint.Pivot;
            owner.prefab=PrefabUtility.SaveAsPrefabAsset(animal,"Assets/Prefabs/Animals/Step20/FarmAnimal.prefab").GetComponent<FarmAnimal>();UnityEngine.Object.DestroyImmediate(animal);
            var positions=new[]{new Vector2(65,66.2f),new Vector2(55.5f,70.2f)};
            for(int i=0;i<2;i++)
            {
                var go=new GameObject(i==0?"Step20_Coop":"Step20_Barn",typeof(SpriteRenderer),typeof(FootSorting));go.transform.SetParent(root.transform,false);go.transform.position=positions[i];go.GetComponent<SpriteRenderer>().sprite=Sprite(i==0?"CoopExterior":"BarnExterior");go.GetComponent<SpriteRenderer>().sharedMaterial=Material;go.GetComponent<SpriteRenderer>().spriteSortPoint=SpriteSortPoint.Pivot;
                var collider=go.AddComponent<BoxCollider2D>();collider.size=new Vector2(i==0?5.5f:6.4f,1.7f);collider.offset=Vector2.up*.85f;
                var door=new GameObject("Door_E",typeof(CircleCollider2D),typeof(InteriorDoor));door.transform.SetParent(root.transform,false);door.transform.position=positions[i]+new Vector2(i==0?-1.5f:-2,-.2f);door.GetComponent<CircleCollider2D>().isTrigger=true;door.GetComponent<CircleCollider2D>().radius=.3f;var d=door.GetComponent<InteriorDoor>();d.transition=game.interiors;d.doorId=Rooms[i]+"_outdoor";d.scenePath=RoomPath(i);
                Fence(owner.buildings[i],root.transform,i);
            }
            Station("AnimalMarket",root.transform,new Vector2(57.5f,65.5f),"coop",true,owner,game.placement.Definition("wood_fence").item.icon);
            Station("CoopFeeder",root.transform,new Vector2(64.5f,65.3f),"coop",false,owner,Sprite("Trough"));Station("BarnFeeder",root.transform,new Vector2(54.5f,69.4f),"barn",false,owner,Sprite("Trough"));
            BuildUI(owner);game.husbandry=owner;game.inventoryUI.husbandry=owner;game.interiors.husbandry=owner;
            game.rooms=game.rooms.Concat(Enumerable.Range(0,2).Select(i=>new SaveRoom{id=Rooms[i],doorId=Rooms[i]+"_outdoor",scenePath=RoomPath(i),bounds=new Rect(384+i*64,0,16,12)})).ToArray();
            foreach(var o in new UnityEngine.Object[]{game,game.inventoryUI,game.interiors,owner})EditorUtility.SetDirty(o);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();
            for(int i=0;i<2;i++)if(!File.Exists(RoomPath(i)))Room(i);
            var scenes=EditorBuildSettings.scenes.ToList();for(int i=0;i<2;i++)if(!scenes.Any(s=>s.path==RoomPath(i)))scenes.Add(new EditorBuildSettingsScene(RoomPath(i),true));EditorBuildSettings.scenes=scenes.ToArray();EditorSceneManager.OpenScene(Step11Setup.ScenePath);Debug.Log("STEP20_SETUP_COMPLETE");
        }
        public static void RepairOwnedLayouts()
        {
            EditorSceneManager.OpenScene(Step11Setup.ScenePath);
            GameObject.Find("Step20_Coop").transform.position=new Vector2(65,66.2f);
            UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==RoomPath(0)).transform.position=new Vector2(63.5f,66);
            foreach(var fence in GameObject.Find("Step20_Husbandry").GetComponentsInChildren<Transform>().Where(t=>t.name=="AnimalFence_coop"&&Mathf.Abs(t.position.y-65.5f)<.01f))
            {if(Mathf.Abs(fence.position.x-63.5f)<.01f)fence.position=new Vector2(61.5f,65.5f);else if(Mathf.Abs(fence.position.x-64.5f)<.01f)fence.position=new Vector2(62.5f,65.5f);}
            foreach(var go in GameObject.Find("Step20_Husbandry").GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("AnimalFence_")))if(go.GetComponent<FootSorting>()==null)go.gameObject.AddComponent<FootSorting>();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            for(int i=0;i<2;i++)
            {
                var scene=EditorSceneManager.OpenScene(RoomPath(i));var walls=UnityEngine.Object.FindFirstObjectByType<InteriorRoom>().transform.Find("Grid/Walls").GetComponent<Tilemap>();
                var top=AssetDatabase.LoadAssetAtPath<TileBase>(Step12Setup.Art+"WallUpper.asset");var bottom=AssetDatabase.LoadAssetAtPath<TileBase>(Step12Setup.Art+"WallBase.asset");
                for(int x=0;x<16;x++){walls.SetTile(new Vector3Int(x,10),bottom);walls.SetTile(new Vector3Int(x,11),top);}
                for(int y=1;y<10;y++)foreach(int x in new[]{0,15}){var cell=new Vector3Int(x,y);walls.SetTileFlags(cell,TileFlags.None);walls.SetTransformMatrix(cell,Matrix4x4.Rotate(Quaternion.Euler(0,0,x==0?-90:90)));}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene(Step11Setup.ScenePath);Debug.Log("STEP20_OWNED_LAYOUTS_REPAIRED original rooms untouched");
        }
        static void Fence(AnimalBuilding b,Transform parent,int index)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Step00/Fence.prefab");var area=b.outdoors;
            for(int y=area.yMin-1;y<=area.yMax;y++)for(int x=area.xMin-1;x<=area.xMax;x++)
            {if(area.Contains(new Vector2Int(x,y))||y==area.yMax&&(x==area.xMin+2||x==area.xMin+3)||y==area.yMin-1&&x==area.xMin+2)continue;var point=new Vector2(x+.5f,y+.5f);if(Physics2D.OverlapBoxAll(point,new Vector2(.85f,.85f),0).Any(c=>!c.isTrigger))continue;var fence=(GameObject)PrefabUtility.InstantiatePrefab(prefab);fence.name="AnimalFence_"+b.id;fence.transform.SetParent(parent,false);fence.transform.position=point;}
        }
        static AnimalStation Station(string name,Transform parent,Vector2 pos,string building,bool market,AnimalHusbandry owner,Sprite sprite)
        {var go=new GameObject(name,typeof(SpriteRenderer),typeof(BoxCollider2D),typeof(FootSorting),typeof(AnimalStation));go.transform.SetParent(parent,false);go.transform.position=pos;go.GetComponent<SpriteRenderer>().sprite=sprite;go.GetComponent<SpriteRenderer>().sharedMaterial=Material;var shape=go.GetComponent<BoxCollider2D>();shape.size=new Vector2(.7f,.45f);shape.offset=Vector2.up*.25f;var station=go.GetComponent<AnimalStation>();station.owner=owner;station.buildingId=building;station.market=market;return station;}
        static Text Label(string name,Transform parent,string text,Vector2 position,Vector2 size)
        {var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=16;t.color=new Color(.91f,.75f,.43f);t.text=text;t.raycastTarget=false;return t;}
        static Button Button(string name,Transform parent,string label,Vector2 position)
        {var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=position;r.sizeDelta=new Vector2(360,30);go.GetComponent<Image>().color=new Color(.14f,.21f,.2f);var t=Label("Text",go.transform,label,new Vector2(4,-2),new Vector2(352,26));t.alignment=TextAnchor.MiddleCenter;var b=go.GetComponent<Button>();b.targetGraphic=go.GetComponent<Image>();b.navigation=new Navigation{mode=Navigation.Mode.None};return b;}
        static void BuildUI(AnimalHusbandry owner)
        {var go=new GameObject("Step20_AnimalPanel",typeof(RectTransform),typeof(Image));go.transform.SetParent(owner.game.inventoryUI.transform,false);var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.sizeDelta=new Vector2(400,300);go.GetComponent<Image>().color=new Color(.055f,.1f,.09f,.98f);owner.panel=go;owner.title=Label("Title",go.transform,"",new Vector2(20,-10),new Vector2(360,55));owner.buyButtons=new Button[4];owner.buyLabels=new Text[4];for(int i=0;i<4;i++){owner.buyButtons[i]=Button("Buy_"+Species[i],go.transform,"",new Vector2(20,-65-i*35));owner.buyLabels[i]=owner.buyButtons[i].GetComponentInChildren<Text>();}owner.feedButton=Button("AddHay",go.transform,"ADD HAY x1",new Vector2(20,-100));owner.closeButton=Button("Close",go.transform,"CLOSE",new Vector2(20,-250));go.SetActive(false);}
        static void Room(int i)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);float origin=384+i*64;var root=new GameObject(Rooms[i]);root.transform.position=new Vector2(origin,0);var room=root.AddComponent<InteriorRoom>();room.cameraBounds=new Rect(origin,-3,16,16);room.actions=Array.Empty<InteriorAction>();room.npcAnchors=Array.Empty<Transform>();
            var grid=new GameObject("Grid",typeof(Grid));grid.transform.SetParent(root.transform,false);
            Tilemap Map(string name,int order,bool solid){var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));go.transform.SetParent(grid.transform,false);go.GetComponent<TilemapRenderer>().sharedMaterial=Material;go.GetComponent<TilemapRenderer>().sortingOrder=order;if(solid)go.AddComponent<TilemapCollider2D>();return go.GetComponent<Tilemap>();}
            var floor=Map("Floor",-400,false);var walls=Map("Walls",-200,true);var ft=AssetDatabase.LoadAssetAtPath<TileBase>(Step12Setup.Art+"Floor.asset");var wt=AssetDatabase.LoadAssetAtPath<TileBase>(Step12Setup.Art+"Trim.asset");
            for(int y=0;y<12;y++)for(int x=0;x<16;x++){if(x>0&&x<15&&y>0&&y<11||y==0&&(x==7||x==8))floor.SetTile(new Vector3Int(x,y),ft);else walls.SetTile(new Vector3Int(x,y),wt);}
            room.entry=new GameObject("Entry").transform;room.entry.SetParent(root.transform,false);room.entry.localPosition=new Vector2(8,2);var exit=new GameObject("Exit_E",typeof(CircleCollider2D),typeof(InteriorDoor));exit.transform.SetParent(root.transform,false);exit.transform.localPosition=new Vector2(8,.7f);exit.GetComponent<CircleCollider2D>().isTrigger=true;exit.GetComponent<CircleCollider2D>().radius=.3f;room.exit=exit.GetComponent<InteriorDoor>();room.exit.isExit=true;room.exit.doorId=Rooms[i]+"_exit";
            var threshold=new GameObject("Threshold",typeof(BoxCollider2D));threshold.transform.SetParent(root.transform,false);threshold.transform.localPosition=new Vector2(8,-.2f);threshold.GetComponent<BoxCollider2D>().size=new Vector2(2,.3f);
            Station("Feeder_E",root.transform,new Vector2(origin+8.5f,8),i==0?"coop":"barn",false,null,Sprite("Trough"));EditorSceneManager.SaveScene(scene,RoomPath(i));
        }
    }
}
