using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step10Setup
    {
        public const string ScenePath="Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Names={"Grandpa","Grandma","GranddaughterA","GranddaughterB"};
        public static readonly string[] Objects={"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"};
        public static readonly string[] Ids={"grandpa","grandma","granddaughter_a","granddaughter_b"};
        static readonly string[] Display={"Grandpa","Grandma","Granddaughter A","Granddaughter B"};
        static readonly Color Ink=new Color(.085f,.14f,.14f,.98f), Gold=new Color(.91f,.75f,.43f);
        static Font Font=>Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        [MenuItem("Tools/Farm Lab/Setup Step 10")]
        public static void Menu()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;Setup();
        }
        public static void Setup()
        {
            if(EditorApplication.isPlaying || !File.Exists(ScenePath))throw new InvalidOperationException("Existing Game scene in Edit Mode required.");
            if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Assets/Data/NPC");Directory.CreateDirectory("Assets/Docs/Step10");AssetDatabase.Refresh();
            var owner=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();
            var ui=owner.GetComponent<NpcDialogueUI>();if(ui==null)ui=BuildUI(owner);
            if(owner.dialogueUI==null)owner.dialogueUI=ui;
            var drop=owner.inventory.GetComponent<PlayerDropInput>();if(drop.inventoryUI==null)drop.inventoryUI=owner;
            for(int i=0;i<4;i++)
            {
                ImportPortrait(i);var profile=Profile(i);
                if(profile==null)
                {
                    profile=CreateProfile(i);AssetDatabase.CreateAsset(profile,"Assets/Data/NPC/"+Names[i]+".asset");
                }
                var npc=GameObject.Find(Objects[i]).GetComponent<NpcInteractable>();
                if(npc==null)throw new InvalidOperationException("Expected original NPC interaction: "+Objects[i]);
                if(npc.profile==null)npc.profile=profile;if(npc.inventory==null)npc.inventory=owner.inventory;
                if(npc.clock==null)npc.clock=clock;if(npc.dialogueUI==null)npc.dialogueUI=ui;EditorUtility.SetDirty(npc);
            }
            EditorUtility.SetDirty(owner);EditorUtility.SetDirty(drop);EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP10_SETUP_COMPLETE: original four NPCs, independent profiles, one shared dialogue UI.");
        }
        public static NpcProfile Profile(int index)=>AssetDatabase.LoadAssetAtPath<NpcProfile>("Assets/Data/NPC/"+Names[index]+".asset");
        public static ItemDefinition Item(string id)=>AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/"+id+".asset");
        static NpcProfile CreateProfile(int i)
        {
            var p=ScriptableObject.CreateInstance<NpcProfile>();p.id=Ids[i];p.displayName=Display[i];p.portrait=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/NPC/Step10/"+Names[i]+".png");
            string[] greetings={"The old boats still have stories to tell.","A fresh crop makes any meal feel like home.","Race you to the edge of the forest! After lunch.","I found a tiny shell. Small things deserve a shelf."};
            string[] nights={"After dark, even the fishing boats whisper.","It's late. Save a little soup for tomorrow.","Night adventures? Let's bring a very big lantern.","The quiet tide is my favorite bedtime story."};
            string[] friendly={"My friend! Come hear another tale from the sea.","There's always a place for you at our table.","My favorite adventurer! Ready for our next plan?","I saved the prettiest little shell to show you."};
            string[] titlesA={"About the boats","About cooking","About adventures","About collections"};
            string[] titlesB={"An old beach story","About the farm","About the forest","About making things"};
            string[] repliesA={"That boat survived three storms. I still owe it a new coat of paint.","Fresh vegetables, a warm pot, and someone to share it with. That's my recipe.","A proper adventure needs a map, snacks, and a slightly silly idea.","I keep shells by size. The smallest one gets the biggest label."};
            string[] repliesB={"Once I caught a boot. The other boot turned up the next summer.","Your fields smell like a good supper waiting to happen.","The forest has secret paths. Mostly made by squirrels ignoring the map.","A little wood and rope can turn a stray idea into something real."};
            string[] closeA={"I'll show you how to patch the old boat. You're family on this shore.","Come cook with me next time. I'll trust you with my best soup pot.","You bring the map; I'll bring enough snacks for both of us.","You're the first person I'd invite to see my secret shell shelf."};
            string[] closeB={"You can have that old boot story. Tell it better than I do.","I'm proud of your farm. Bring a crop and we'll make supper together.","Let's explore those squirrel trails together. We can get lost as a team.","Let's build something together. I already saved you the smoothest plank."};
            p.greeting=greetings[i];p.nightGreeting=nights[i];p.friendlyGreeting=friendly[i];
            p.topics=new[]{new NpcProfile.Topic{title=titlesA[i],response=repliesA[i],friendlyResponse=closeA[i]},new NpcProfile.Topic{title=titlesB[i],response=repliesB[i],friendlyResponse=closeB[i]}};
            string[][] liked={new[]{"stone","ore"},new[]{"parsnip","strawberry"},new[]{"blueberry","pumpkin"},new[]{"rope","plank"}};
            p.likedGifts=new[]{Item(liked[i][0]),Item(liked[i][1])};p.dislikedGifts=new[]{Item(new[]{"fiber","stone","ore","fiber"}[i])};return p;
        }
        static void ImportPortrait(int i)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Art/NPC/Step10/"+Names[i]+".png");
            if(importer.userData=="FarmLab.Step10.v1")return;
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;
            importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;
            settings.spriteAlignment=(int)SpriteAlignment.Center;settings.spriteGenerateFallbackPhysicsShape=false;importer.SetTextureSettings(settings);
            importer.userData="FarmLab.Step10.v1";importer.SaveAndReimport();
        }
        static NpcDialogueUI BuildUI(InventoryUI owner)
        {
            var ui=owner.gameObject.AddComponent<NpcDialogueUI>();ui.inventoryUI=owner;ui.promptUI=owner.GetComponent<InteractionUI>();
            var panel=Rect("Step10_NpcDialogue",owner.transform,Vector2.zero,new Vector2(1120,400));
            panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.gameObject.AddComponent<Image>().color=Ink;panel.gameObject.SetActive(false);ui.panel=panel.gameObject;
            var top=Rect("Accent",panel,Vector2.zero,new Vector2(1120,4));var accent=top.gameObject.AddComponent<Image>();accent.color=Gold;accent.raycastTarget=false;
            ui.portrait=Icon("Portrait",panel,new Vector2(24,-24),new Vector2(128,128));
            ui.nameText=Label("Name",panel,"NPC",27,new Vector2(174,-18),new Vector2(922,36));
            ui.bodyText=Label("Body",panel,"Hello",24,new Vector2(174,-65),new Vector2(922,78));
            ui.friendshipText=Label("Friendship",panel,"Friendship 0/100",20,new Vector2(174,-146),new Vector2(922,26));
            ui.giftIcon=Icon("GiftIcon",panel,new Vector2(24,-178),new Vector2(32,32));
            ui.giftText=Label("Gift",panel,"Gift",20,new Vector2(68,-180),new Vector2(1028,28));
            ui.topicButtons=new Button[2];ui.topicLabels=new Text[2];
            ui.topicButtons[0]=Button("Topic0",panel,"Topic",new Vector2(24,-220),out ui.topicLabels[0]);
            ui.topicButtons[1]=Button("Topic1",panel,"Topic",new Vector2(572,-220),out ui.topicLabels[1]);
            ui.backButton=Button("Back",panel,"< BACK",new Vector2(24,-220),out _);
            ui.feedbackText=Label("Feedback",panel,"Select a gift",20,new Vector2(24,-276),new Vector2(1072,42));
            ui.giftButton=Button("GiveGift",panel,"GIVE GIFT (1)",new Vector2(24,-328),out _);
            ui.closeButton=Button("Close",panel,"CLOSE",new Vector2(572,-328),out _);
            Label("Help",panel,"1-8: choose gift    |    ESC / I / TAB: close    |    Walk away to close",15,new Vector2(24,-377),new Vector2(1072,20));
            return ui;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));var r=(RectTransform)go.transform;r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        static Image Icon(string name,Transform parent,Vector2 pos,Vector2 size)
        {var r=Rect(name,parent,pos,size);var image=r.gameObject.AddComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;return image;}
        static Text Label(string name,Transform parent,string text,int size,Vector2 pos,Vector2 dimensions)
        {
            var r=Rect(name,parent,pos,dimensions);var label=r.gameObject.AddComponent<Text>();label.font=Font;label.text=text;label.fontSize=size;label.color=Gold;label.raycastTarget=false;return label;
        }
        static Button Button(string name,Transform parent,string text,Vector2 pos,out Text label)
        {
            var rect=Rect(name,parent,pos,new Vector2(524,44));var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.15f,.22f,.22f);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};
            var colors=button.colors;colors.highlightedColor=new Color(.9f,1,.9f);colors.pressedColor=new Color(.65f,.8f,.65f);colors.disabledColor=new Color(.4f,.4f,.4f,.7f);button.colors=colors;
            label=Label("Label",rect,text,22,new Vector2(0,-2),new Vector2(524,40));label.alignment=TextAnchor.MiddleCenter;return button;
        }
    }
}
