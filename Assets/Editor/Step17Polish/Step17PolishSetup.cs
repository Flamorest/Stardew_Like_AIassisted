using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace FarmLab.Editor
{
    public static class Step17PolishSetup
    {
        [MenuItem("Tools/Farm Lab/Step17 Polish/Apply watering timing")]
        public static void Water()
        {
            foreach(var direction in Step17AnimationSetup.Directions)
            {
                var clip=Step17AnimationSetup.Clip("WateringCan",direction);
                var binding=EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite");
                float[] times={0,.18f,.28f,.46f,.64f,.8f};var keys=new ObjectReferenceKeyframe[6];
                for(int i=0;i<6;i++)keys[i]=new ObjectReferenceKeyframe{time=times[i],value=Step17AnimationSetup.Frame("WateringCan",direction,Mathf.Min(i,4))};
                AnimationUtility.SetObjectReferenceCurve(clip,binding,keys);clip.frameRate=50;
                AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{time=.28f,functionName="OnToolAnimationHit"},new AnimationEvent{time=.8f,functionName="OnToolAnimationEnd"}});EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();Debug.Log("POLISH_WATER_SETUP .8s contact .28s");
        }
        public static void WaterPlay(){Water();Step17AnimationCheck.Run();}
        public static void Final()
        {
            Step17FinalCheck.Run();var f=UnityEngine.Object.FindFirstObjectByType<FishingController>();
            if(f.splash==null||f.ui.moodBackground==null||f.rodAnchors.Length!=4||f.reelingSpeeds.z>1.5f)throw new Exception("Polish presentation wiring missing");
            foreach(var d in Step17AnimationSetup.Directions)
            {
                var clip=Step17AnimationSetup.Clip("WateringCan",d);var events=AnimationUtility.GetAnimationEvents(clip);
                // Unity adds one50Hz sample after the last Sprite key; the .8s event ends the action.
                if(Mathf.Abs(clip.length-.82f)>.001f||events.Length!=2||Mathf.Abs(events[0].time-.28f)>.001f||Mathf.Abs(events[1].time-.8f)>.001f)throw new Exception("Water timing mismatch "+d);
            }
            Debug.Log("POLISH_FINAL_COMPLETE water .8/.28, shared UI/splash/anchors");
        }
        static void Rect(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        [MenuItem("Tools/Farm Lab/Step17 Polish/Apply compact fishing layout once")]
        public static void Fishing()
        {
            EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var f=game.fishing;var ui=f.ui;
            if(ui.panel.transform.Find("MoodBand")!=null){Debug.Log("Polish layout already applied; manual settings preserved");return;}
            var panel=(RectTransform)ui.panel.transform;panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one;panel.anchoredPosition=new Vector2(-10,-100);panel.sizeDelta=new Vector2(176,226);
            void Label(Text t,float x,float y,float w,float h,int size){Rect(t.rectTransform,x,y,w,h);t.fontSize=size;t.horizontalOverflow=HorizontalWrapMode.Wrap;}
            Label(panel.Find("Title").GetComponent<Text>(),8,6,160,20,14);
            Rect(ui.fishIcon.rectTransform,8,30,22,22);Label(ui.fishName,36,31,132,24,13);
            Label(ui.distanceText,8,62,160,30,12);Rect((RectTransform)ui.distanceFill.transform.parent,8,95,160,10);Rect(ui.distanceFill.rectTransform,0,0,160,10);
            Label(ui.tensionText,8,112,160,30,12);Rect((RectTransform)ui.tensionFill.transform.parent,8,145,160,10);Rect(ui.tensionFill.rectTransform,0,0,160,10);
            var band=new GameObject("MoodBand",typeof(RectTransform),typeof(Image));band.transform.SetParent(panel,false);Rect((RectTransform)band.transform,8,164,160,28);band.transform.SetAsFirstSibling();ui.moodBackground=band.GetComponent<Image>();ui.moodBackground.raycastTarget=false;
            Label(ui.moodText,12,167,152,24,12);Label(ui.helpText,8,198,160,26,11);
            var splash=new GameObject("LandingSplash",typeof(LineRenderer));splash.transform.SetParent(f.line.transform.parent,false);f.splash=splash.GetComponent<LineRenderer>();f.splash.sharedMaterial=game.farm.cropMaterial;f.splash.positionCount=5;f.splash.startWidth=f.splash.endWidth=.045f;f.splash.startColor=f.splash.endColor=new Color(.5f,.85f,.95f);f.splash.sortingOrder=3101;f.splash.enabled=false;
            EditorUtility.SetDirty(f);EditorUtility.SetDirty(ui);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();Debug.Log("POLISH_FISHING_SETUP_COMPLETE");
        }
    }
}
