using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step16Setup
    {
        const string ScenePath="Assets/Scenes/Peninsula_Game.unity";
        static readonly Vector2 TopLeft=new Vector2(0,1), Center=new Vector2(.5f,.5f);
        [MenuItem("Tools/Farm Lab/Setup Step 16 (incremental)")]
        public static void Menu()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Setup();
        }
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
            var save=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var ui=save.inventoryUI;
            if(SceneManager.GetActiveScene().GetRootGameObjects().Any(g=>g.name=="Step16_Polish"))
            {TransferHelp(ui);HudGroup(ui);HintBackground(ui);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Debug.Log("STEP16_SETUP_PRESERVED existing hand edits");return;}
            var marker=new GameObject("Step16_Polish");
            ui.GetComponent<CanvasScaler>().referenceResolution=new Vector2(640,360);
            ui.GetComponent<CanvasScaler>().matchWidthOrHeight=1;
            ui.hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>().gameObject;ui.hotbar=ui.transform.Find("Hotbar").gameObject;
            HudGroup(ui);
            Bag(ui);Storage(ui);TransferHelp(ui);Craft(ui);Shop(ui);Talk(ui);Journal(ui);Hud(ui,save);
            var interaction=save.inventory.GetComponent<PlayerInteraction>();interaction.inventoryUI=ui;
            var prompt=interaction.ui;
            prompt.hint=Label("Step16_InteractionHint",ui.transform,"",16,Vector2.zero,new Vector2(220,24));
            Place(prompt.hint.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,69),new Vector2(220,24));prompt.hint.alignment=TextAnchor.MiddleCenter;
            HintBackground(ui);
            var promptRect=(RectTransform)prompt.panel.transform;Place(promptRect,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,98),new Vector2(610,44));
            Place(prompt.message.rectTransform,TopLeft,TopLeft,new Vector2(8,-4),new Vector2(594,36));prompt.message.fontSize=15;
            Place((RectTransform)save.feedback.transform.parent,TopLeft,TopLeft,new Vector2(10,-10),new Vector2(234,22));save.feedback.fontSize=14;
            var debug=ui.GetComponent<InventoryDebugInput>();debug.editorHint.SetActive(false);
            foreach(var button in ui.GetComponentsInChildren<Button>(true))
            {
                var colors=button.colors;colors.highlightedColor=new Color(1,1,.7f);colors.pressedColor=new Color(.65f,.8f,.65f);colors.disabledColor=new Color(.48f,.48f,.48f,.85f);button.colors=colors;
            }
            Audio(marker,save);
            foreach(var component in ui.GetComponentsInChildren<Component>(true))if(component!=null){EditorUtility.SetDirty(component);if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);}
            EditorUtility.SetDirty(interaction);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Art(save);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ScenePath);Debug.Log("STEP16_SETUP_COMPLETE");
        }
        static RectTransform R(Transform parent,string path)=>(RectTransform)parent.Find(path);
        static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size){r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=pos;r.sizeDelta=size;}
        static void Set(Transform parent,string path,float x,float y,float w,float h,int font=0,string text=null)
        {
            var r=R(parent,path);Place(r,TopLeft,TopLeft,new Vector2(x,-y),new Vector2(w,h));
            var label=r.GetComponent<Text>();if(label!=null){if(font>0)label.fontSize=font;if(text!=null)label.text=text;}
        }
        static Text Label(string name,Transform parent,string value,int font,Vector2 pos,Vector2 size)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform),typeof(Text)).transform;r.SetParent(parent,false);Place(r,TopLeft,TopLeft,pos,size);
            var t=r.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=font;t.text=value;t.color=new Color(.91f,.75f,.43f);t.raycastTarget=false;return t;
        }
        static void Slot(InventorySlotUI slot)
        {
            slot.icon.rectTransform.sizeDelta=new Vector2(24,24);
            Place(slot.countLabel.rectTransform,new Vector2(1,0),new Vector2(1,0),new Vector2(-1,0),new Vector2(30,17));slot.countLabel.fontSize=14;
            Place(slot.indexLabel.rectTransform,TopLeft,TopLeft,new Vector2(1,-1),new Vector2(15,14));slot.indexLabel.fontSize=10;
        }
        static void BagPanel(Transform panel)
        {
            Set(panel,"TopAccent",0,0,306,3);Set(panel,"Title",10,7,286,23,19);
            Set(panel,"Subtitle",10,31,286,18,12,"24 SLOTS / SHARED QUICK SLOTS 1-8");
            Set(panel,"Slots_8x3",10,53,286,104);var grid=R(panel,"Slots_8x3").GetComponent<GridLayoutGroup>();grid.cellSize=new Vector2(32,32);grid.spacing=new Vector2(4,4);
            Set(panel,"SelectionStatus",10,160,286,40,14);
        }
        static void Bag(InventoryUI ui)
        {
            Place((RectTransform)ui.panel.transform,Vector2.one,Vector2.one,new Vector2(-12,-76),new Vector2(306,204));BagPanel(ui.panel.transform);
            foreach(var slot in ui.bagSlots.Concat(ui.hotbarSlots))Slot(slot);
            var bar=ui.hotbar.transform;Place((RectTransform)bar,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,8),new Vector2(306,57));
            Set(bar,"SharedSlots_0to7",10,5,286,32);var grid=R(bar,"SharedSlots_0to7").GetComponent<GridLayoutGroup>();grid.cellSize=new Vector2(32,32);grid.spacing=new Vector2(4,0);
            Set(bar,"Controls",10,39,286,17,12,"I / TAB  BAG    1-8  SELECT    J  QUESTS");
        }
        static void Storage(InventoryUI ui)
        {
            var storage=ui.storageUI;var panel=storage.panel.transform;
            Place((RectTransform)panel,Center,Center,Vector2.zero,new Vector2(624,260));storage.bagPosition=new Vector2(-157,16);
            Place(R(panel,"ChestPanel"),Center,Center,new Vector2(157,16),new Vector2(306,204));BagPanel(panel.Find("ChestPanel"));
            Set(panel.Find("ChestPanel"),"Subtitle",10,31,286,18,12,"24 SLOTS / LOCAL STORAGE");
            foreach(var slot in storage.chestSlots)Slot(slot);
            Place(R(panel,"Help"),new Vector2(.5f,0),new Vector2(.5f,0),Vector2.zero,new Vector2(612,44));R(panel,"Help").GetComponent<Text>().fontSize=14;
            R(panel,"Help").GetComponent<Text>().text="Shift+click: quick transfer  |  Right: split half\nLeft: source + target  |  Esc / I / Tab: close";
        }
        static void TransferHelp(InventoryUI ui)
        {
            var root=ui.storageUI.panel.transform;if(root.Find("Step16_TransferHelp")!=null)return;
            var help=R(root,"Help");var panel=(RectTransform)new GameObject("Step16_TransferHelp",typeof(RectTransform),typeof(Image)).transform;
            panel.SetParent(root,false);Place(panel,new Vector2(.5f,0),new Vector2(.5f,0),Vector2.zero,new Vector2(612,44));
            panel.GetComponent<Image>().color=new Color(.085f,.14f,.14f,.98f);panel.GetComponent<Image>().raycastTarget=false;
            help.SetParent(panel,false);help.anchorMin=Vector2.zero;help.anchorMax=Vector2.one;help.offsetMin=help.offsetMax=Vector2.zero;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        static void HudGroup(InventoryUI ui)
        {
            if(ui.hud.GetComponent<CanvasGroup>()!=null)return;
            var group=ui.hud.AddComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        static void HintBackground(InventoryUI ui)
        {
            var prompt=ui.GetComponent<InteractionUI>();if(prompt.hintPanel!=null)return;
            var rect=(RectTransform)new GameObject("Step16_HintBackground",typeof(RectTransform),typeof(Image)).transform;rect.SetParent(ui.transform,false);
            Place(rect,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,69),new Vector2(220,24));rect.GetComponent<Image>().color=new Color(.085f,.14f,.14f,.96f);rect.GetComponent<Image>().raycastTarget=false;
            var label=prompt.hint.rectTransform;label.SetParent(rect,false);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=label.offsetMax=Vector2.zero;
            prompt.hintPanel=rect.gameObject;rect.gameObject.SetActive(false);EditorUtility.SetDirty(prompt);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        static void Craft(InventoryUI ui)
        {
            var craft=ui.craftingUI;var p=craft.panel.transform;Place((RectTransform)p,TopLeft,TopLeft,new Vector2(12,-18),new Vector2(306,304));
            Set(p,"TopAccent",0,0,306,3);Set(p,"Title",10,8,286,25,19);Set(p,"Subtitle",10,34,286,18,12,"MATERIALS FROM YOUR BAG");
            for(int i=0;i<4;i++)
            {Set(p,"Recipe_"+i,10,57+i*33,286,30);Set(craft.recipeButtons[i].transform,"Name",38,3,242,24,15);craft.recipeIcons[i].rectTransform.sizeDelta=new Vector2(24,24);}
            Set(p,"Ingredients",10,191,286,48,14);Set(p,"Reason",10,240,286,20,14);Set(p,"Craft",10,263,286,28);Set(craft.craftButton.transform,"Label",0,0,286,28,16);
            Set(p,"Help",10,292,286,15,12,"Esc / I / Tab: close");
        }
        static void Shop(InventoryUI ui)
        {
            var shop=ui.shopUI;var p=shop.panel.transform;Place((RectTransform)p,TopLeft,TopLeft,new Vector2(12,-18),new Vector2(306,306));
            Set(p,"Accent",0,0,306,3);Set(p,"Title",10,8,200,25,19);Set(p,"Gold",208,9,88,24,17);
            Set(p,"BuyTab",10,38,139,26);Set(p,"SellTab",157,38,139,26);
            for(int i=0;i<4;i++)
            {Set(p,"Item_"+i,10,70+i*37,286,34);Set(shop.rowButtons[i].transform,"Icon",4,5,24,24);Set(shop.rowButtons[i].transform,"Label",34,0,248,34,14);}
            Set(p,"Previous",10,220,90,24);Set(p,"Page",105,220,96,24,14);Set(p,"Next",206,220,90,24);
            Set(p,"Selected",10,246,286,18,14);Set(p,"Reason",10,265,286,18,13);
            Set(p,"Trade1",10,284,139,28);Set(p,"Trade5",157,284,139,28);Set(p,"Help",10,315,286,16,12,"Esc / I / Tab: close");
            ((RectTransform)p).sizeDelta=new Vector2(306,334);
            foreach(var b in new[]{shop.buyTab,shop.sellTab,shop.previousPage,shop.nextPage,shop.tradeOne,shop.tradeFive})
            {var text=b.GetComponentInChildren<Text>();Set(b.transform,text.name,0,0,((RectTransform)b.transform).sizeDelta.x,((RectTransform)b.transform).sizeDelta.y,15);}
        }
        static void Talk(InventoryUI ui)
        {
            var talk=ui.dialogueUI;var p=talk.panel.transform;Place((RectTransform)p,Center,Center,Vector2.zero,new Vector2(612,306));
            Set(p,"Accent",0,0,612,3);Set(p,"Portrait",10,12,68,68);Set(p,"Name",88,8,514,24,19);Set(p,"Body",88,37,514,46,15);
            Set(p,"Friendship",10,88,592,22,14);Set(p,"GiftIcon",10,114,22,22);Set(p,"Gift",40,114,562,22,14);
            Set(p,"Topic0",10,142,292,29);Set(p,"Topic1",310,142,292,29);Set(p,"Back",10,142,292,29);
            Set(p,"Feedback",10,177,592,22,14);Set(p,"GiveGift",10,204,292,29);Set(p,"Close",310,204,292,29);
            Set(p,"Help",10,237,592,17,12,"1-8: gift  |  Esc / I / Tab: close");
            Set(p,"Step13_Quest",10,257,592,42);Set(talk.questPanel.transform,"QuestAction",0,4,160,34);Set(talk.questPanel.transform,"QuestProgress",170,0,418,42,14);
            foreach(var b in talk.topicButtons.Concat(new[]{talk.backButton,talk.giftButton,talk.closeButton,talk.questButton}))
            {var text=b.GetComponentInChildren<Text>();Set(b.transform,text.name,0,0,((RectTransform)b.transform).sizeDelta.x,((RectTransform)b.transform).sizeDelta.y,15);}
        }
        static void Journal(InventoryUI ui)
        {
            var p=ui.questUI.panel.transform;Place((RectTransform)p,Center,Center,Vector2.zero,new Vector2(612,290));Set(p,"Title",10,10,470,26,19);Set(p,"Close",502,10,100,26);
            Set(p.Find("Close"),"Label",0,0,100,26,15);
            for(int i=0;i<4;i++)Set(p,"Quest"+i,10,47+i*51,592,48,15);
            Set(p,"Help",10,259,592,25,13,"J / Esc / I / Tab: close  |  Return to giver for rewards");
        }
        static void Hud(InventoryUI ui,SaveSystem save)
        {
            var p=ui.hud.transform;Place((RectTransform)p,Vector2.one,Vector2.one,new Vector2(-10,-10),new Vector2(153,70));
            Set(p,"GoldAccent",0,0,153,3);Set(p,"Year",8,5,137,16,12);Set(p,"Date",8,21,137,20,15);Set(p,"Time",8,41,75,25,21);
            p.Find("SleepHint").gameObject.SetActive(false);
            var weather=save.weatherVFX.weatherText;Place(weather.rectTransform,TopLeft,TopLeft,new Vector2(82,-46),new Vector2(65,19));weather.fontSize=12;
        }
        static void Audio(GameObject marker,SaveSystem save)
        {
            var audio=marker.AddComponent<GameAudio>();audio.game=save;audio.workbench=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();
            audio.effects=marker.AddComponent<AudioSource>();audio.ambience=marker.AddComponent<AudioSource>();
            foreach(var source in new[]{audio.effects,audio.ambience}){source.playOnAwake=false;source.spatialBlend=0;}
            audio.ambience.loop=true;
            AudioClip Clip(string n)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Step16/"+n+".wav");
            audio.click=Clip("Click");audio.chop=Clip("Chop");audio.mine=Clip("Mine");audio.soil=Clip("Soil");audio.water=Clip("Water");audio.pickup=Clip("Pickup");audio.success=Clip("Success");audio.rain=Clip("Rain");
            foreach(var clip in new[]{audio.click,audio.chop,audio.mine,audio.soil,audio.water,audio.pickup,audio.success,audio.rain})if(clip==null)throw new InvalidOperationException("Missing generated audio");
        }
        static void Art(SaveSystem save)
        {
            foreach(var name in new[]{"GreenRug","BlueRug"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Art/Interiors/Step16/"+name+".png");
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=16;importer.filterMode=FilterMode.Point;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            }
            for(int i=0;i<save.rooms.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(save.rooms[i].scenePath,OpenSceneMode.Additive);var room=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<InteriorRoom>()).Single();
                if(room.transform.Find("Step16_Rug")==null)
                {
                    var rug=new GameObject("Step16_Rug",typeof(SpriteRenderer));rug.transform.SetParent(room.transform,false);
                    rug.transform.position=new[]{new Vector3(166,5),new Vector3(235,5),new Vector3(298,4)}[i];
                    var renderer=rug.GetComponent<SpriteRenderer>();renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Interiors/Step16/"+(i==1?"BlueRug":"GreenRug")+".png");
                    renderer.sharedMaterial=save.farm.cropMaterial;renderer.sortingOrder=-80;
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
