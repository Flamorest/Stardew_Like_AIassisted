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
    public static class Step17Setup
    {
        public static readonly string[] Ids={"fish_sea_blue","fish_sea_silver","fish_sea_gold","fish_sea_orange","fish_sea_red","fish_sea_purple","fish_fresh_brown","fish_fresh_green","fish_fresh_jade","fishing_rod"};
        static readonly string[] Names={"Bluefin","Silver Scale","Golden Stripe","Orangefin","Redtail","Violet Fish","Brown Riverfish","Green Streamfish","Jadefin","Wooden Rod"};
        public static readonly int[] Prices={25,35,45,60,80,120,20,35,60,100};
        static readonly Vector2 TL=new Vector2(0,1);static readonly Color Ink=new Color(.085f,.14f,.14f,.98f),Gold=new Color(.91f,.75f,.43f);
        [MenuItem("Tools/Farm Lab/Step17/Setup fishing (incremental)")]
        public static void Menu(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            if(SceneManager.GetActiveScene().path!=Step17AnimationSetup.ScenePath)EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);
            Directory.CreateDirectory("Assets/Data/Fishing");AssetDatabase.Refresh();
            var definitions=new ItemDefinition[10];var fish=new FishDefinition[9];
            for(int i=0;i<10;i++)
            {
                string spritePath="Assets/Art/Fishing/Step17/"+Ids[i]+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(spritePath);
                if(importer.userData!="FarmLab.Step17.v1")
                {importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.userData="FarmLab.Step17.v1";importer.SaveAndReimport();}
                string path="Assets/Data/Items/"+Ids[i]+".asset";var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if(item==null)
                {item=ScriptableObject.CreateInstance<ItemDefinition>();item.id=Ids[i];item.displayName=Names[i];item.icon=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);item.maxStack=i==9?1:99;item.toolKind=i==9?ToolKind.FishingRod:ToolKind.None;AssetDatabase.CreateAsset(item,path);}
                definitions[i]=item;
                if(i==9)continue;
                path="Assets/Data/Fishing/"+Ids[i]+".asset";var f=AssetDatabase.LoadAssetAtPath<FishDefinition>(path);
                if(f==null)
                {
                    f=ScriptableObject.CreateInstance<FishDefinition>();f.item=item;f.region=i<6?FishingRegion.Sea:FishingRegion.Freshwater;
                    bool easy=i==0||i==1||i==6;bool hard=i==4||i==5||i==8;bool sprint=i==3||i==4||i==7;
                    f.weight=easy?3:hard?1:2;f.resistance=easy?.3f:hard?.85f:.6f;f.sprintStrength=sprint?1.4f:easy?.65f:1;
                    f.stateDurations=easy?new Vector4(4,1,2,2.5f):sprint?new Vector4(3,1.2f,2,1.6f):new Vector4(3.8f,1.2f,3,2);
                    AssetDatabase.CreateAsset(f,path);
                }
                fish[i]=f;
            }
            var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();
            var catalog=game.interiors.originalShop.catalog;
            var entries=catalog.entries.ToList();for(int i=0;i<10;i++)if(!entries.Any(e=>e.item.id==Ids[i]))entries.Add(new ShopEntry{item=definitions[i],buyPrice=i==9?Prices[i]:0,sellPrice=i==9?0:Prices[i]});catalog.entries=entries.ToArray();EditorUtility.SetDirty(catalog);
            var items=game.items.ToList();foreach(var item in definitions)if(!items.Any(i=>i.id==item.id))items.Add(item);game.items=items.ToArray();
            var controller=game.inventory.GetComponent<FishingController>();
            if(controller==null)
            {
                var root=new GameObject("Step17_FishingWorld");var area=root.AddComponent<FishingWater>();
                var grid=game.farm.grid;area.grid=grid;area.water=grid.transform.Find("Water").GetComponent<Tilemap>();area.ground=grid.transform.Find("Ground").GetComponent<Tilemap>();area.details=grid.transform.Find("GroundDetails").GetComponent<Tilemap>();
                TileBase Tile(string name)=>AssetDatabase.FindAssets(name+" t:Tile").Select(AssetDatabase.GUIDToAssetPath).Select(p=>AssetDatabase.LoadAssetAtPath<TileBase>(p)).First(t=>t.name==name);
                area.sea=Tile("Sea");area.shallow=Tile("ShallowSea");area.surf=Tile("Surf");area.board=Tile("Board");area.waterCollision=grid.transform.Find("DeepWaterCollision").GetComponent<CompositeCollider2D>();
                controller=game.inventory.gameObject.AddComponent<FishingController>();controller.game=game;controller.water=area;controller.fishes=fish;controller.ui=BuildUI(game.inventoryUI);
                controller.line=Line("FishingLine",root.transform,game.farm.cropMaterial,.0625f);controller.line.startColor=controller.line.endColor=new Color(.75f,.8f,.73f);
                controller.bobber=Line("Bobber",root.transform,game.farm.cropMaterial,.14f);controller.bobber.startColor=Color.white;controller.bobber.endColor=new Color(.9f,.25f,.15f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            }
            if(game.fishing==null)game.fishing=controller;if(game.inventoryUI.fishing==null)game.inventoryUI.fishing=controller;if(game.tools.fishing==null)game.tools.fishing=controller;
            var audio=UnityEngine.Object.FindFirstObjectByType<GameAudio>(FindObjectsInactive.Include);if(audio.fishing==null)audio.fishing=controller;
            if(!game.blockedInputs.Contains(controller))game.blockedInputs=game.blockedInputs.Concat(new Behaviour[]{controller}).ToArray();
            if(!game.interiors.blockedInputs.Contains(controller))game.interiors.blockedInputs=game.interiors.blockedInputs.Concat(new Behaviour[]{controller}).ToArray();
            foreach(var c in new UnityEngine.Object[]{game,game.inventoryUI,game.tools,game.interiors,audio,controller})EditorUtility.SetDirty(c);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("STEP17_FISHING_SETUP_COMPLETE items="+game.items.Length+" shop="+catalog.entries.Length);
        }
        static LineRenderer Line(string name,Transform parent,Material material,float width)
        {var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(parent,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=material;line.positionCount=2;line.startWidth=line.endWidth=width;line.useWorldSpace=true;line.sortingOrder=3100;line.enabled=false;return line;}
        static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=TL;r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        static Text Text(string name,Transform parent,string value,int font,float x,float y,float w,float h)
        {var r=Rect(name,parent,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=font;t.text=value;t.color=Gold;t.raycastTarget=false;return t;}
        static Image Image(string name,Transform parent,float x,float y,float w,float h,Color color)
        {var r=Rect(name,parent,x,y,w,h);var image=r.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
        static Image Bar(string name,Transform parent,float y,Color color)
        {
            var bg=Image(name+"Background",parent,12,y,282,12,new Color(.04f,.08f,.08f));var fill=Image(name+"Fill",bg.transform,0,0,282,12,color);
            // Filled Image needs a real sprite. Reuse Unity's built-in UI atlas, no downloaded art.
            fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;return fill;
        }
        static FishingUI BuildUI(InventoryUI inventory)
        {
            var root=Rect("Step17_FishingUI",inventory.transform,0,0,0,0);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            var ui=root.gameObject.AddComponent<FishingUI>();ui.inventoryUI=inventory;
            var panel=Rect("TensionWindow",root,0,0,306,232);panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;panel.gameObject.AddComponent<UnityEngine.UI.Image>().color=Ink;ui.panel=panel.gameObject;
            Text("Title",panel,"REEL / SLACK",19,12,8,282,26);ui.fishIcon=Image("FishIcon",panel,12,41,28,28,Color.white);ui.fishIcon.preserveAspect=true;ui.fishName=Text("FishName",panel,"Fish",16,50,43,244,24);
            ui.distanceText=Text("Distance",panel,"DISTANCE LEFT",15,12,78,282,22);ui.distanceFill=Bar("Distance",panel,103,new Color(.35f,.7f,.48f));
            ui.tensionText=Text("Tension",panel,"TENSION",15,12,122,282,22);ui.tensionFill=Bar("Tension",panel,147,Gold);
            ui.moodText=Text("Mood",panel,"NORMAL",15,12,165,282,22);ui.helpText=Text("Controls",panel,"SPACE",14,12,191,282,38);panel.gameObject.SetActive(false);
            var status=Rect("FishingStatus",root,0,85,310,58);status.anchorMin=status.anchorMax=status.pivot=new Vector2(.5f,1);status.anchoredPosition=new Vector2(0,-85);status.gameObject.AddComponent<UnityEngine.UI.Image>().color=Ink;ui.statusPanel=status.gameObject;
            ui.statusIcon=Image("ResultIcon",status,10,14,28,28,Color.white);ui.statusIcon.preserveAspect=true;ui.statusIcon.enabled=false;ui.statusText=Text("Status",status,"",15,44,8,258,46);status.gameObject.SetActive(false);
            return ui;
        }
    }
}
