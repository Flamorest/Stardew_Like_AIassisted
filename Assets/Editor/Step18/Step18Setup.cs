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
    public static class Step18Setup
    {
        public const string Data="Assets/Data/Placement/Step18/",Art="Assets/Art/Placement/Step18/",Prefabs="Assets/Prefabs/Placement/Step18/";
        public static readonly string[] Ids={"stone_path","wood_path","wood_fence","flower_pot","placed_chest","placed_workbench","wood_table","wood_chair","sofa","bookshelf","rug","indoor_plant"};
        static readonly string[] Titles={"Stone Slabs","Wood Planks","Wooden Fence","Flower Pot","Storage Chest","Workbench","Wood Table","Wood Chair","Blue Sofa","Bookcase","Green Rug","House Plant"};
        static readonly int[] Widths={1,1,1,1,1,2,2,1,3,2,4,1},Heights={1,1,1,1,1,1,1,1,1,1,3,1},Wood={1,1,2,2,6,8,4,2,6,5,2,2},Stone={1,0,0,1,1,2,0,0,0,0,0,1},Prices={5,5,10,15,30,40,30,10,40,35,20,15};
        [MenuItem("Tools/Farm Lab/Step18/Setup incrementally")]
        public static void Menu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Play()
        {
            EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);var p=UnityEngine.Object.FindFirstObjectByType<PlacementController>();p.help.gameObject.SetActive(true);p.help.transform.parent.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(p.gameObject.scene);EditorSceneManager.SaveScene(p.gameObject.scene);Step18Check.Run();
        }
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first");if(SceneManager.GetActiveScene().path!=Step17AnimationSetup.ScenePath)EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);
            if(UnityEngine.Object.FindFirstObjectByType<PlacementController>()!=null){Debug.Log("STEP18 already applied; manual data preserved");return;}
            foreach(string dir in new[]{Data,Prefabs,"Assets/Data/Recipes/Step18"})Directory.CreateDirectory(dir);AssetDatabase.Refresh();
            foreach(string path in Directory.GetFiles(Art,"*.png"))
            {var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();}
            var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var bench=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();var stationRecipes=bench.recipes.ToList();var items=game.items.ToList();var catalog=game.interiors.originalShop.catalog;var goods=catalog.entries.ToList();
            Sprite Sprite(string file)=>AssetDatabase.LoadAssetAtPath<Sprite>(file);
            Sprite Old(string id)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Step00/"+id+".prefab").GetComponent<SpriteRenderer>().sprite;
            var icons=new[]{Sprite(Art+"stone_path.png"),Sprite(Art+"wood_path.png"),Old("Fence"),Sprite("Assets/Art/Interiors/Step12/Plant.png"),Old("Crate"),Old("Crate"),Sprite("Assets/Art/Interiors/Step12/Table.png"),Sprite("Assets/Art/Interiors/Step12/Chair.png"),Sprite("Assets/Art/Interiors/Step12/Sofa.png"),Sprite("Assets/Art/Interiors/Step12/Bookcase.png"),Sprite("Assets/Art/Interiors/Step16/GreenRug.png"),Sprite("Assets/Art/Interiors/Step12/Plant.png")};
            var defs=new PlaceableDefinition[12];
            for(int i=0;i<12;i++)
            {
                var item=ScriptableObject.CreateInstance<ItemDefinition>();item.id=Ids[i];item.displayName=Titles[i];item.icon=icons[i];item.maxStack=99;AssetDatabase.CreateAsset(item,"Assets/Data/Items/"+Ids[i]+".asset");items.Add(item);
                var def=ScriptableObject.CreateInstance<PlaceableDefinition>();def.item=item;def.kind=i<2||i==10?PlacementKind.GroundTile:PlacementKind.SolidPrefab;def.allowedScene=i<6?PlacementScene.Farm:PlacementScene.Farmhouse;def.footprint=new Vector2Int(Widths[i],Heights[i]);def.storage=i==4;def.workbench=i==5;def.visualScale=i==4?.5f:1;
                AssetDatabase.CreateAsset(def,Data+Ids[i]+".asset");defs[i]=def;
                if(def.kind==PlacementKind.GroundTile)
                {def.groundTiles=new TileBase[Widths[i]*Heights[i]];for(int n=0;n<def.groundTiles.Length;n++){var tile=ScriptableObject.CreateInstance<Tile>();tile.sprite=i==10?Sprite(Art+"Rug_"+n+".png"):icons[i];tile.colliderType=Tile.ColliderType.None;AssetDatabase.CreateAsset(tile,Data+Ids[i]+"_"+n+".asset");def.groundTiles[n]=tile;}}
                else
                {
                    var go=new GameObject(Ids[i]);go.SetActive(false);go.transform.localScale=Vector3.one*def.visualScale;var visual=go.AddComponent<SpriteRenderer>();visual.sprite=icons[i];visual.sharedMaterial=game.farm.cropMaterial;go.AddComponent<FootSorting>();
                    var collider=go.AddComponent<BoxCollider2D>();collider.size=new Vector2(Widths[i]*.85f/def.visualScale,.7f/def.visualScale);collider.offset=new Vector2(0,.4f/def.visualScale);
                    var placed=go.AddComponent<PlacedObject>();placed.definition=def;if(def.storage)go.AddComponent<StorageChest>();if(def.workbench)go.AddComponent<CraftingStation>();
                    var prefab=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+Ids[i]+".prefab");def.prefab=prefab.GetComponent<PlacedObject>();UnityEngine.Object.DestroyImmediate(go);
                }
                EditorUtility.SetDirty(def);
                var recipe=ScriptableObject.CreateInstance<CraftingRecipe>();recipe.id="build_"+Ids[i];recipe.displayName=Titles[i];recipe.result=item;recipe.resultCount=1;
                var ingredients=new System.Collections.Generic.List<CraftingRecipe.Ingredient>{new CraftingRecipe.Ingredient{item=game.Item("wood"),amount=Wood[i]}};
                if(Stone[i]>0)ingredients.Add(new CraftingRecipe.Ingredient{item=game.Item("stone"),amount=Stone[i]});recipe.ingredients=ingredients.ToArray();AssetDatabase.CreateAsset(recipe,"Assets/Data/Recipes/Step18/"+Ids[i]+".asset");stationRecipes.Add(recipe);
                goods.Add(new ShopEntry{item=item,buyPrice=Prices[i],sellPrice=0});
            }
            foreach(string id in new[]{"axe","pickaxe"})goods.Add(new ShopEntry{item=game.Item(id),buyPrice=50,sellPrice=0});catalog.entries=goods.ToArray();EditorUtility.SetDirty(catalog);game.items=items.ToArray();bench.recipes=stationRecipes.ToArray();EditorUtility.SetDirty(bench);
            var root=new GameObject("Step18_Placement");var p=root.AddComponent<PlacementController>();p.game=game;p.outdoorGrid=game.farm.grid;p.ground=p.outdoorGrid.transform.Find("Ground").GetComponent<Tilemap>();p.paths=p.outdoorGrid.transform.Find("Paths").GetComponent<Tilemap>();p.details=p.outdoorGrid.transform.Find("GroundDetails").GetComponent<Tilemap>();p.definitions=defs;p.workbench=bench;p.placedRoot=new GameObject("PlayerObjects").transform;p.placedRoot.SetParent(root.transform,false);
            Tilemap Overlay(string name,Vector2 origin,int order){var g=new GameObject(name+"Grid",typeof(Grid));g.transform.SetParent(root.transform,false);g.transform.position=origin;var go=new GameObject("PlacedGround",typeof(Tilemap),typeof(TilemapRenderer));go.transform.SetParent(g.transform,false);go.GetComponent<TilemapRenderer>().sortingOrder=order;go.GetComponent<TilemapRenderer>().sharedMaterial=game.farm.cropMaterial;return go.GetComponent<Tilemap>();}
            p.zones=new[]{new PlacementZone{sceneId="",sceneType=PlacementScene.Farm,origin=Vector2Int.zero,bounds=new RectInt(27,62,10,8),protectedCells=new[]{new RectInt(27,64,10,1),new RectInt(33,65,3,3)},overlay=Overlay("Farm",Vector2.zero,-250)},new PlacementZone{sceneId=game.rooms[0].id,sceneType=PlacementScene.Farmhouse,origin=new Vector2Int(160,0),bounds=new RectInt(1,1,14,8),protectedCells=new[]{new RectInt(7,0,2,7),new RectInt(8,7,6,3),new RectInt(1,7,5,3)},overlay=Overlay("Farmhouse",new Vector2(160,0),-70)}};
            p.ghost=new GameObject("PlacementGhost",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();p.ghost.transform.SetParent(root.transform,false);p.ghost.sharedMaterial=game.farm.cropMaterial;p.ghost.sortingOrder=3102;p.ghost.enabled=false;
            p.footprint=new GameObject("Footprint",typeof(LineRenderer)).GetComponent<LineRenderer>();p.footprint.transform.SetParent(root.transform,false);p.footprint.sharedMaterial=game.farm.cropMaterial;p.footprint.positionCount=4;p.footprint.loop=true;p.footprint.startWidth=p.footprint.endWidth=.045f;p.footprint.sortingOrder=3103;p.footprint.enabled=false;
            p.help=Label("Step18_BuildHelp",game.inventoryUI.transform,"",14,new Vector2(10,-92),new Vector2(430,40));p.help.transform.parent.gameObject.SetActive(false);
            var ui=game.inventoryUI.craftingUI;ui.pageLabel=ui.panel.transform.Find("Subtitle").GetComponent<Text>();Set(ui.pageLabel.rectTransform,new Vector2(64,-34),new Vector2(178,18));ui.pageLabel.alignment=TextAnchor.MiddleCenter;
            ui.previousPage=Button("Previous",ui.panel.transform,"<",new Vector2(10,-34));ui.nextPage=Button("Next",ui.panel.transform,">",new Vector2(248,-34));
            game.placement=p;game.inventoryUI.placement=p;game.blockedInputs=game.blockedInputs.Concat(new Behaviour[]{p}).ToArray();game.interiors.blockedInputs=game.interiors.blockedInputs.Concat(new Behaviour[]{p}).ToArray();
            foreach(var obj in new UnityEngine.Object[]{game,game.inventoryUI,game.interiors,ui,p})EditorUtility.SetDirty(obj);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();Debug.Log("STEP18_SETUP_COMPLETE 12definitions/43items/16recipes/40shop");
        }
        static void Set(RectTransform r,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;}
        static Text Label(string name,Transform parent,string value,int size,Vector2 pos,Vector2 dimensions){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);Set((RectTransform)go.transform,pos,dimensions);go.GetComponent<Image>().color=new Color(.085f,.14f,.14f,.95f);var textGo=new GameObject("Text",typeof(RectTransform));textGo.transform.SetParent(go.transform,false);Set((RectTransform)textGo.transform,Vector2.zero,dimensions);var text=textGo.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=size;text.text=value;text.color=new Color(.91f,.75f,.43f);text.raycastTarget=false;return text;}
        static Button Button(string name,Transform parent,string text,Vector2 pos){var label=Label(name,parent,text,14,pos,new Vector2(48,18));label.alignment=TextAnchor.MiddleCenter;var b=label.transform.parent.gameObject.AddComponent<Button>();b.targetGraphic=b.GetComponent<Image>();b.navigation=new Navigation{mode=Navigation.Mode.None};return b;}
        public static void Final()
        {
            AssetDatabase.Refresh();EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var p=game.placement;
            if(game.items.Length!=43||game.items.Select(i=>i.id).Distinct().Count()!=43||p.definitions.Length!=12||p.workbench.recipes.Length!=16||game.chests.Length!=2||game.resources.Length!=58||game.npcs.Length!=4)throw new Exception("Step18 configuration incomplete");
            foreach(var def in p.definitions)if(def.item.icon==null||def.footprint.x<1||def.footprint.y<1||(def.kind==PlacementKind.GroundTile?def.groundTiles.Length!=def.footprint.x*def.footprint.y:def.prefab==null))throw new Exception("Invalid placeable "+def.name);
            var bounds=p.zones[0].bounds;var pos=p.help.rectTransform.anchoredPosition;p.zones[0].bounds=new RectInt(27,62,9,8);p.help.rectTransform.anchoredPosition+=Vector2.right*3;Setup();
            if(p.zones[0].bounds.width!=9||p.help.rectTransform.anchoredPosition!=pos+Vector2.right*3)throw new Exception("Repeat Setup overwrites manual edits");p.zones[0].bounds=bounds;p.help.rectTransform.anchoredPosition=pos;
            foreach(var room in game.rooms)EditorSceneManager.OpenScene(room.scenePath,OpenSceneMode.Additive);
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g=>g.scene.IsValid()))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)throw new Exception("Missing script "+go.name);
            Debug.Log("STEP18_FINAL_COMPLETE 43IDs/12defs/16recipes/4scenes/Setup idempotent");
        }
        public static void Build()
        {
            string output=Path.GetFullPath("../Builds/Step18-Windows/Step18.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Step17AnimationSetup.ScenePath,"Assets/Scenes/Interiors/Farmhouse_Interior.unity","Assets/Scenes/Interiors/BeachShop_Interior.unity","Assets/Scenes/Interiors/BeachFamily_Interior.unity"},target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.None,extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText("../Logs/Step18/Build.txt",report.summary.result+"\nerrors="+report.summary.totalErrors+"\nbytes="+report.summary.totalSize+"\nBuildOptions=None\npath="+output+"\n");if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Step18 build failed");Debug.Log("STEP18_BUILD_COMPLETE");
        }
    }
}
