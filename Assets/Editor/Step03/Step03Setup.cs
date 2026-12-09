using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step03Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        public const string Art = "Assets/Art/Characters/Step03/";
        public const string Animation = "Assets/Animation/Step03/";
        public const string ControllerPath = Animation + "Girl.controller";
        public static readonly string[] Directions = { "Down", "Right", "Up", "Left" };
        public static readonly string[] ToolIds = { "axe", "pickaxe", "hoe", "watering_can" };
        public static readonly string[] Actions = { "Axe", "Pickaxe", "Hoe", "WateringCan" };
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f), Gold = new Color(.91f,.75f,.43f);

        [MenuItem("Tools/Farm Lab/Setup Step 03")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (!File.Exists(Art + "Walk_Down_0.png")) throw new InvalidOperationException("Run Tools/Step03/prepare_art.py from the project root first.");
            Directory.CreateDirectory(Animation); AssetDatabase.Refresh();
            ImportFrames();
            var icons = ImportIcons();
            var tools = new ItemDefinition[4];
            for (int i=0;i<4;i++)
            {
                string path="Assets/Data/Items/"+ToolIds[i]+".asset";
                tools[i]=AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (tools[i]!=null) continue;
                tools[i]=ScriptableObject.CreateInstance<ItemDefinition>();
                tools[i].id=ToolIds[i]; tools[i].displayName=i==3 ? "Watering Can" : Actions[i];
                tools[i].icon=icons[i]; tools[i].maxStack=1; tools[i].toolKind=(ToolKind)(i+1);
                AssetDatabase.CreateAsset(tools[i],path);
            }
            var controller=BuildController();
            if (SceneManager.GetActiveScene().path!=ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var player=GameObject.Find("Player_Blonde");
            if (player==null || player.GetComponent<PlayerInventory>()==null) throw new InvalidOperationException("Existing Step02 player required.");
            var animator=player.GetComponent<Animator>(); animator.runtimeAnimatorController=controller;
            var renderer=player.GetComponent<SpriteRenderer>(); renderer.sprite=Frame("Walk","Down",0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            var inventoryUI=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            var dialogue=inventoryUI.GetComponent<InteractionUI>();
            if (dialogue==null) dialogue=BuildDialogue(inventoryUI.transform);
            var tool=player.GetComponent<PlayerToolController>();
            if (tool==null)
            {
                tool=player.AddComponent<PlayerToolController>(); tool.inventoryUI=inventoryUI;
                tool.grid=GameObject.Find("PeninsulaGrid_16px").GetComponent<Grid>();
                var marker=new GameObject("Step03_CellFeedback",typeof(LineRenderer));
                var line=marker.GetComponent<LineRenderer>(); line.useWorldSpace=true; line.loop=true;
                line.positionCount=4; line.startWidth=line.endWidth=.125f;
                line.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
                line.sortingOrder=500; line.enabled=false; tool.cellMarker=line;
            }
            // Upgrade the original subpixel preview width for the 16 PPU camera.
            if (Mathf.Approximately(tool.cellMarker.startWidth,.045f))
                tool.cellMarker.startWidth=tool.cellMarker.endWidth=.125f;
            var interaction=player.GetComponent<PlayerInteraction>();
            if (interaction==null) { interaction=player.AddComponent<PlayerInteraction>(); interaction.ui=dialogue; }
            var debug=inventoryUI.GetComponent<InventoryDebugInput>(); debug.tools=tools;
            var hint=debug.editorHint.GetComponent<Text>();
            hint.text="EDITOR  F6: items   F7: clear   F8: tools";
            string[] npcs={"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"};
            string[] speakers={"Grandpa","Grandma","Hazel","Poppy"};
            string[] lines={"The trees know every season. Listen before you swing.","Take a walk by the sea, and come home before supper.","I found a shell shaped like a tiny moon!","One day I will sail beyond the end of this pier."};
            for (int i=0;i<4;i++) AddDialogue(GameObject.Find(npcs[i]),speakers[i],lines[i]);
            AddDialogue(GameObject.Find("Farm_NoTurnipsInTheSea"),"Farm sign","Tools: left click. Talk: E. Please keep turnips out of the sea.");
            AddProbe(new Vector2(20,64),ToolKind.Axe);
            AddProbe(new Vector2(51,71),ToolKind.Axe);
            AddProbe(new Vector2(24,57),ToolKind.Pickaxe);
            AddProbe(new Vector2(22,58),ToolKind.Pickaxe);
            EditorUtility.SetDirty(debug); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            Debug.Log("STEP03_SETUP_COMPLETE: existing scene incrementally wired; old assets retained.");
        }
        static void ImportFrames()
        {
            foreach (string file in Directory.GetFiles(Art,"*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=180; importer.filterMode=FilterMode.Point;
                importer.textureCompression=TextureImporterCompression.Uncompressed; importer.mipmapEnabled=false;
                importer.alphaIsTransparency=true; importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=512;
                var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment=(int)SpriteAlignment.Custom; settings.spritePivot=new Vector2(.5f,40f/384);
                settings.spriteMeshType=SpriteMeshType.FullRect; settings.spriteGenerateFallbackPhysicsShape=false;
                importer.SetTextureSettings(settings); importer.SaveAndReimport();
            }
        }
        static Sprite[] ImportIcons()
        {
            const string path="Assets/素材/Tools.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            // Only append named slices: retain every previous Sprite GUID/fileID.
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.filterMode=FilterMode.Point; importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled=false; importer.npotScale=TextureImporterNPOTScale.None;
            importer.alphaIsTransparency=true; importer.spritePixelsPerUnit=16; importer.SaveAndReimport();
            var factories=new SpriteDataProviderFactories(); factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var rects=provider.GetSpriteRects().ToList();
            var crops=new[]{new RectInt(36,158,10,18),new RectInt(32,92,16,20),new RectInt(35,29,13,19),new RectInt(32,228,16,11)};
            importer.GetSourceTextureWidthAndHeight(out int width,out int height);
            for(int i=0;i<4;i++)
            {
                string name="ToolIcon_"+ToolIds[i]; var rect=rects.FirstOrDefault(r=>r.name==name);
                if(rect==null) { rect=new SpriteRect {name=name,spriteID=GUID.Generate()}; rects.Add(rect); }
                var crop=crops[i]; rect.rect=new Rect(crop.x,height-crop.yMax,crop.width,crop.height);
                rect.pivot=new Vector2(.5f,.5f); rect.alignment=SpriteAlignment.Custom;
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply(); importer.SaveAndReimport();
            return ToolIds.Select(id=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(s=>s.name=="ToolIcon_"+id)).ToArray();
        }
        public static Sprite Frame(string action,string direction,int frame) => AssetDatabase.LoadAssetAtPath<Sprite>(Art+action+"_"+direction+"_"+frame+".png");
        static AnimationClip Clip(string action,string direction)
        {
            string path=Animation+action+"_"+direction+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(clip!=null) return clip;
            clip=new AnimationClip {name=action+"_"+direction,frameRate=action=="Walk" ? 8 : 12.5f};
            bool tool=action!="Walk" && action!="Idle";
            float frameTime=action=="Walk" ? .125f : .08f;
            var keys=Enumerable.Range(0,action=="Idle" ? 2 : 5).Select(i=>new ObjectReferenceKeyframe {
                time=action=="Idle" ? i*.5f : i*frameTime,
                value=Frame(action=="Idle" ? "Walk" : action,direction,action=="Idle" ? 0 : Mathf.Min(i,3))
            }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
            var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=!tool;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            if(tool) AnimationUtility.SetAnimationEvents(clip,new[]{
                new AnimationEvent {time=.16f,functionName="OnToolAnimationHit"},
                new AnimationEvent {time=.32f,functionName="OnToolAnimationEnd"}});
            AssetDatabase.CreateAsset(clip,path); return clip;
        }
        static AnimatorController BuildController()
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if(controller!=null) return controller;
            controller=AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Direction",AnimatorControllerParameterType.Int);
            controller.AddParameter("Walking",AnimatorControllerParameterType.Bool);
            controller.AddParameter("ToolActive",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;
            for(int d=0;d<4;d++)
            {
                foreach(string action in new[]{"Idle","Walk"})
                {
                    var state=machine.AddState(action+"_"+Directions[d]); state.motion=Clip(action,Directions[d]);
                    var transition=machine.AddAnyStateTransition(state); transition.hasExitTime=false; transition.duration=0;
                    transition.canTransitionToSelf=false;
                    transition.AddCondition(AnimatorConditionMode.IfNot,0,"ToolActive");
                    transition.AddCondition(AnimatorConditionMode.Equals,d,"Direction");
                    transition.AddCondition(action=="Walk" ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,0,"Walking");
                }
                foreach(string action in Actions)
                {
                    var state=machine.AddState(action+"_"+Directions[d]); state.motion=Clip(action,Directions[d]);
                }
            }
            machine.defaultState=machine.states.Single(s=>s.state.name=="Idle_Down").state;
            return controller;
        }
        static void AddProbe(Vector2 position,ToolKind tool)
        {
            var renderer=UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Single(r=>(Vector2)r.transform.position==position && r.GetComponent<Collider2D>()!=null);
            if(renderer.GetComponents<MonoBehaviour>().OfType<IToolTarget>().Any()) return;
            renderer.gameObject.AddComponent<ToolTargetProbe>().acceptedTool=tool;
        }
        static void AddDialogue(GameObject go,string speaker,string line)
        {
            if(go==null) throw new InvalidOperationException("Missing existing interactable: "+speaker);
            if(go.GetComponent<NpcInteractable>()!=null) return;
            var npc=go.AddComponent<NpcInteractable>(); npc.speaker=speaker; npc.line=line;
        }
        static InteractionUI BuildDialogue(Transform canvas)
        {
            var ui=canvas.gameObject.AddComponent<InteractionUI>();
            var panel=new GameObject("Step03_Dialogue",typeof(RectTransform),typeof(Image)); panel.transform.SetParent(canvas,false);
            var rect=(RectTransform)panel.transform; rect.anchorMin=rect.anchorMax=new Vector2(.5f,0); rect.pivot=new Vector2(.5f,0);
            rect.anchoredPosition=new Vector2(0,166); rect.sizeDelta=new Vector2(650,102);
            var image=panel.GetComponent<Image>(); image.color=Ink; image.raycastTarget=false;
            var accent=new GameObject("GoldAccent",typeof(RectTransform),typeof(Image)); accent.transform.SetParent(panel.transform,false);
            var a=(RectTransform)accent.transform; a.anchorMin=new Vector2(0,1); a.anchorMax=Vector2.one; a.pivot=new Vector2(.5f,1);
            a.anchoredPosition=Vector2.zero; a.sizeDelta=new Vector2(0,4); accent.GetComponent<Image>().color=Gold; accent.GetComponent<Image>().raycastTarget=false;
            var label=new GameObject("Message",typeof(RectTransform),typeof(Text)); label.transform.SetParent(panel.transform,false);
            var text=label.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=19; text.color=Gold; text.alignment=TextAnchor.MiddleLeft; text.raycastTarget=false;
            var t=(RectTransform)label.transform; t.anchorMin=Vector2.zero; t.anchorMax=Vector2.one; t.offsetMin=new Vector2(24,12); t.offsetMax=new Vector2(-24,-12);
            ui.panel=panel; ui.message=text; panel.SetActive(false); return ui;
        }
    }
}
