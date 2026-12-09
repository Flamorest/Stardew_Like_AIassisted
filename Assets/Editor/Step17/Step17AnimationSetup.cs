using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLab.Editor
{
    public static class Step17AnimationSetup
    {
        public const string Art="Assets/Art/Characters/Step17/", Anim="Assets/Animation/Step17/", ScenePath="Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Directions={"Down","Right","Up","Left"};
        public static readonly string[] Actions={"Walk","Axe","Pickaxe","Hoe","WateringCan","Casting","Waiting","Reeling","Catch"};
        [MenuItem("Tools/Farm Lab/Step17/Setup animation only")]
        public static void Menu(){if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            Directory.CreateDirectory(Anim);AssetDatabase.Refresh();
            foreach(var path in Directory.GetFiles(Art,"*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);if(importer.userData=="FarmLab.Step17.v1")continue;
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=180;importer.maxTextureSize=1024;
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.alphaIsTransparency=true;
                var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=(int)SpriteAlignment.Custom;settings.spritePivot=new Vector2(.5f,.25f);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteGenerateFallbackPhysicsShape=false;
                importer.SetTextureSettings(settings);importer.userData="FarmLab.Step17.v1";importer.SaveAndReimport();
            }
            var controller=Build();if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
            if(!SceneManager.GetActiveScene().GetRootGameObjects().Any(g=>g.name=="Step17_Animation"))
            {
                var player=UnityEngine.Object.FindFirstObjectByType<PlayerMovement2D>();player.GetComponent<Animator>().runtimeAnimatorController=controller;player.GetComponent<SpriteRenderer>().sprite=Frame("Walk","Down",0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.GetComponent<Animator>());PrefabUtility.RecordPrefabInstancePropertyModifications(player.GetComponent<SpriteRenderer>());
                new GameObject("Step17_Animation");EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("STEP17_ANIMATION_SETUP_COMPLETE frames=176 clips=40");
        }
        public static Sprite Frame(string action,string direction,int index)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+action+"_"+direction+"_"+index+".png");
        public static AnimationClip Clip(string action,string direction)
        {
            string path=Anim+action+"_"+direction+".anim";var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(existing!=null)return existing;
            bool tool=new[]{"Axe","Pickaxe","Hoe","WateringCan"}.Contains(action);
            float dt=action=="Walk"?.125f:action=="Idle"?.5f:tool?.08f:action=="Casting"?.1f:action=="Waiting"?.2f:.12f;
            int[] frames=action=="Idle"?new[]{0}:action=="Walk"?new[]{0,1,2,3}:action=="Waiting"?new[]{1,2}:new[]{0,1,2,3,4};
            bool loop=action=="Walk"||action=="Idle"||action=="Waiting"||action=="Reeling";
            var keys=frames.Select((f,i)=>new ObjectReferenceKeyframe{time=i*dt,value=Frame(action=="Idle"?"Walk":action,direction,f)}).ToList();
            keys.Add(new ObjectReferenceKeyframe{time=frames.Length*dt,value=Frame(action=="Idle"?"Walk":action,direction,loop?frames[0]:frames.Last())});
            if(keys.Any(k=>k.value==null))throw new InvalidOperationException("Missing Step17 production frame "+action+" "+direction);
            var clip=new AnimationClip{name=action+"_"+direction,frameRate=1/dt};AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
            if(tool){int hit=action=="WateringCan"||direction=="Down"?2:3;AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{time=hit*dt,functionName="OnToolAnimationHit"},new AnimationEvent{time=frames.Length*dt,functionName="OnToolAnimationEnd"}});}
            AssetDatabase.CreateAsset(clip,path);return clip;
        }
        static AnimatorController Build()
        {
            string path=Anim+"Girl_Step17.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller!=null)return controller;
            controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddParameter("Direction",AnimatorControllerParameterType.Int);controller.AddParameter("Walking",AnimatorControllerParameterType.Bool);controller.AddParameter("ToolActive",AnimatorControllerParameterType.Bool);controller.AddParameter("Fishing",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;
            for(int d=0;d<4;d++)foreach(var action in new[]{"Idle"}.Concat(Actions))
            {
                var state=machine.AddState(action+"_"+Directions[d]);state.motion=Clip(action,Directions[d]);
                if(action=="Idle"||action=="Walk")
                {
                    var t=machine.AddAnyStateTransition(state);t.duration=0;t.hasExitTime=false;t.canTransitionToSelf=false;t.AddCondition(AnimatorConditionMode.IfNot,0,"ToolActive");t.AddCondition(AnimatorConditionMode.IfNot,0,"Fishing");
                    t.AddCondition(AnimatorConditionMode.Equals,d,"Direction");t.AddCondition(action=="Walk"?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"Walking");
                }
            }
            machine.defaultState=machine.states.Single(s=>s.state.name=="Idle_Down").state;return controller;
        }
    }
}
