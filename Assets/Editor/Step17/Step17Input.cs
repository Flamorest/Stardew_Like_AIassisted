using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
namespace FarmLab.Editor
{
    [InitializeOnLoad]
    public static class Step17Input
    {
        public static SaveSystem game;public static Keyboard keyboard;public static Mouse mouse;
        public static string Mode=>SessionState.GetString("Step17.Test","");
        public static string Report=>Mode=="Placement"||Mode=="PlacementBoundary"?"Assets/Docs/Step18/PLAYMODE_VALIDATION.md":Mode=="Before"?"../Logs/Step17-OldAnimation.md":Mode=="Fishing"||Mode=="Extra"?"Assets/Docs/Step17/PLAYMODE_VALIDATION.md":"Assets/Docs/Step17/VALIDATION.md";
        static IEnumerator routine;static KeyboardState keys;static MouseState pointer;static bool keyPending,mousePending;
        static double next,started;static int failures;static InputSettings.BackgroundBehavior background;static InputSettings.EditorInputBehaviorInPlayMode routing;
        static Step17Input(){EditorApplication.playModeStateChanged+=Changed;}
        public static void Start(string mode)
        {
            EditorSceneManager.OpenScene(Step17AnimationSetup.ScenePath);SessionState.SetString("Step17.Test",mode);failures=0;
            if(mode=="Extra"||mode=="PlacementBoundary")File.AppendAllText(Report,"\n## Additional real-input regression (API staging/materials explicitly used)\n\n");
            else File.WriteAllText(Report,"# Step17 "+mode+" native Play verification\n\nSynthetic Input System/uGUI and physics; staging/tools/temporary targets are explicit fixtures, not human play.\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if(string.IsNullOrEmpty(Mode))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();game.TestDirectory=Path.GetFullPath("Logs/Step17-"+Mode+"Fixture");Directory.CreateDirectory(game.TestDirectory);
                keyboard=InputSystem.AddDevice<Keyboard>("Step17Keys");mouse=InputSystem.AddDevice<Mouse>("Step17Mouse");background=InputSystem.settings.backgroundBehavior;routing=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.onBeforeUpdate+=Queue;
                Application.runInBackground=true;routine=Mode=="Placement"?Step18Check.Exercise():Mode=="PlacementBoundary"?Step18Boundary.Exercise():Mode=="Extra"?Step17ExtraCheck.Exercise():Mode=="Fishing"?Step17FishingCheck.Exercise():Step17AnimationCheck.Exercise(Mode=="Before");started=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode)
            {InputSystem.onBeforeUpdate-=Queue;EditorApplication.update-=Tick;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=routing;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);}
            if(state==PlayModeStateChange.EnteredEditMode)
            {Debug.Log("STEP17_"+Mode+"_COMPLETE failures="+failures);SessionState.SetString("Step17.Test","");if(Application.isBatchMode)EditorApplication.Exit(failures==0?0:1);}
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup<next)return;
            try{if(EditorApplication.timeSinceStartup-started>900)throw new Exception("Acceptance timeout");if(!routine.MoveNext()){EditorApplication.isPlaying=false;return;}}
            catch(Exception e){Check("Exception "+e.Message,false);Debug.LogException(e);EditorApplication.isPlaying=false;}
            next=EditorApplication.timeSinceStartup+.04;
        }
        public static void Check(string label,bool ok){File.AppendAllText(Report,"- "+(ok?"PASS":"FAIL")+": "+label+"\n");Debug.Log("STEP17_CHECK "+(ok?"PASS ":"FAIL ")+label);if(!ok)failures++;}
        public static void Keys(params Key[] value){keys=new KeyboardState(value);keyPending=true;}
        public static void Pointer(MouseState value){pointer=value;mousePending=true;}
        static void Queue(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;if(keyPending){InputSystem.QueueStateEvent(keyboard,keys);keyPending=false;}if(mousePending){InputSystem.QueueStateEvent(mouse,pointer);mousePending=false;}}
        public static IEnumerable<int> Tap(Key key){Keys(key);yield return 0;Keys();yield return 0;}
        public static IEnumerable<int> Wait(float seconds){float end=Time.time+seconds;while(Time.time<end)yield return 0;}
        public static void At(Vector2 p){var b=game.inventory.GetComponent<Rigidbody2D>();b.position=p;b.linearVelocity=Vector2.zero;game.inventory.transform.position=p;Physics2D.SyncTransforms();}
        public static IEnumerable<int> Face(int direction,Vector2 p){foreach(var i in Tap(new[]{Key.S,Key.D,Key.W,Key.A}[direction]))yield return i;At(p);yield return 0;}
        public static IEnumerable<int> PressWorld(){var p=new Vector2(10,Screen.height-100);Pointer(new MouseState{position=p});yield return 0;Pointer(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=p});yield return 0;}
        public static IEnumerable<int> Click(Button button)
        {
            Canvas.ForceUpdateCanvases();var r=(RectTransform)button.transform;var p=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
            Pointer(new MouseState{position=p});yield return 0;Pointer(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=p});yield return 0;
        }
        public static IEnumerable<int> ClickSlot(InventorySlotUI slot,bool shift=false)
        {
            if(shift){Keys(Key.LeftShift);yield return 0;}Canvas.ForceUpdateCanvases();var r=(RectTransform)slot.transform;var p=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
            Pointer(new MouseState{position=p});yield return 0;Pointer(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=p});yield return 0;if(shift){Keys();yield return 0;}
        }
        public static IEnumerable<int> Photo(string name){ScreenCapture.CaptureScreenshot((Mode=="Placement"||Mode=="PlacementBoundary"?"Assets/Docs/Step18/":"Assets/Docs/Step17/")+name+".png");yield return 0;}
    }
}
