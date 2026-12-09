using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    [InitializeOnLoad]
    public static class Step01PlayCheck
    {
        const string Running="FarmLab.Step01.Check", Pass="FarmLab.Step01.Pass", Failures="FarmLab.Step01.Failures";
        const string Report="Assets/Docs/Step01/PLAYMODE_VALIDATION.md";
        static PlayerInventory bag;
        static InventoryUI ui;
        static Keyboard keyboard;
        static Mouse mouse;
        static IEnumerator routine;
        static float next, started;
        static bool walking;
        static KeyboardState keyboardState;
        static MouseState mouseState;
        static bool keyboardPending, mousePending;
        static InputSettings.BackgroundBehavior previousBackground;
        static InputSettings.EditorInputBehaviorInPlayMode previousRouting;
        static Step01PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 01 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step01Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 01 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                keyboard=InputSystem.AddDevice<Keyboard>("Step01CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step01CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.8f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetInt(Pass,0)==0 ? Exercise() : Restart();
                EditorApplication.update+=Tick;
            }
            if (state==PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update-=Tick;
                InputSystem.onBeforeUpdate-=QueueForGameUpdate;
                InputSystem.settings.backgroundBehavior=previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode=previousRouting;
                if (keyboard!=null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
            }
            if (state==PlayModeStateChange.EnteredEditMode)
            {
                if (SessionState.GetInt(Pass,0)==1)
                {
                    SessionState.SetInt(Pass,2);
                    EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;
                }
                else
                {
                    SessionState.SetBool(Running,false); AssetDatabase.Refresh();
                    Debug.Log("STEP01_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>150) { Check("Acceptance completed before timeout",false); Finish(); return; }
            try { if (!routine.MoveNext()) { Finish(); return; } }
            catch (Exception error) { Check("Unexpected test exception: "+error.Message,false); Debug.LogException(error); Finish(); return; }
            next=Time.realtimeSinceStartup+(walking ? .01f : .14f);
        }
        static void Check(string label,bool passed)
        {
            File.AppendAllText(Report,"- "+(passed ? "PASS" : "FAIL")+": "+label+" (frame "+Time.frameCount+")\n");
            if (!passed) SessionState.SetInt(Failures,SessionState.GetInt(Failures,0)+1);
        }
        static IEnumerable<int> Tap(Key key)
        {
            SetKey(key); yield return 0;
            SetKey(); yield return 0;
        }
        // Queue transitions into the game update, so an intervening Editor input update cannot consume them.
        static void SetKey(Key key=Key.None) { keyboardState=key==Key.None ? new KeyboardState() : new KeyboardState(key); keyboardPending=true; }
        static void SetMouse(MouseState value) { mouseState=value; mousePending=true; }
        static void QueueForGameUpdate()
        {
            if (InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
            if (keyboardPending) { InputSystem.QueueStateEvent(keyboard,keyboardState); keyboardPending=false; }
            if (mousePending) { InputSystem.QueueStateEvent(mouse,mouseState); mousePending=false; }
        }
        static IEnumerable<int> Click(InventorySlotUI slot,bool right=false)
        {
            Canvas.ForceUpdateCanvases();
            var position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)slot.transform).position);
            SetMouse(new MouseState { position=position }); yield return 0;
            SetMouse(new MouseState { position=position }.WithButton(right ? MouseButton.Right : MouseButton.Left)); yield return 0;
            SetMouse(new MouseState { position=position }); yield return 0;
        }
        static bool Empty() => Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty);
        static IEnumerator Exercise()
        {
            Check("Play starts empty, backpack closed and 8-slot hotbar visible",Empty() && !ui.IsOpen && ui.hotbarSlots.Length==8 && ui.hotbarSlots.All(v=>v.gameObject.activeInHierarchy));
            foreach(var _ in Tap(Key.F6)) yield return null;
            Check("F6 injects 120 wood as 99+21 and six other item kinds",bag.GetSlot(0).Item?.id=="wood" && bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==21 && bag.GetSlot(7).Item?.id=="test_crystal");
            foreach(var _ in Tap(Key.I)) yield return null;
            Check("I opens 8x3 bag",ui.IsOpen && ui.bagSlots.All(v=>v.gameObject.activeInHierarchy));
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            Check("Left click selects the source and highlights it",ui.SourceIndex==0 && ui.bagSlots[0].highlight.enabled);
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            Check("Mouse moves a whole stack to empty slot; hotbar clears icon",bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Count==99 && !ui.hotbarSlots[0].icon.enabled);
            foreach(var _ in Click(ui.bagSlots[1])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            Check("Mouse merge respects 99 cap and retains 21 surplus",bag.GetSlot(0).Count==99 && bag.GetSlot(8).Count==21);
            foreach(var _ in Click(ui.bagSlots[2])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            Check("Mouse swaps different items",bag.GetSlot(0).Item?.id=="stone" && bag.GetSlot(2).Item?.id=="wood");
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            Check("Right click selects split mode with explicit label",ui.SourceIndex==3 && ui.IsSplitSelection && ui.statusLabel.text.Contains("SPLIT HALF"));
            foreach(var _ in Click(ui.bagSlots[23])) yield return null;
            Check("Right-then-left splits odd 5 into 3 + 2 at slot 23",bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            foreach(var _ in Click(ui.bagSlots[3])) yield return null;
            foreach(var _ in Tap(Key.Escape)) yield return null;
            Check("Esc cancels selection without changing counts",ui.SourceIndex==-1 && bag.GetSlot(3).Count==3);
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            foreach(var _ in Tap(Key.I)) yield return null;
            Check("Closing bag cancels pending split without losing items",!ui.IsOpen && ui.SourceIndex==-1 && bag.GetSlot(3).Count==3);
            foreach(var _ in Tap(Key.Digit8)) yield return null;
            Check("Digit 8 changes hotbar selection and highlight",bag.SelectedHotbar==7 && ui.hotbarSlots[7].highlight.enabled && !ui.hotbarSlots[0].highlight.enabled);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            Check("Tab opens backpack",ui.IsOpen);
            Check("First 8 bag views and hotbar share icons/counts",Enumerable.Range(0,8).All(i=>ui.bagSlots[i].icon.sprite==ui.hotbarSlots[i].icon.sprite && ui.bagSlots[i].countLabel.text==ui.hotbarSlots[i].countLabel.text));
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step01/Inventory_Play.png"); yield return null;
            foreach(var _ in Click(ui.bagSlots[3])) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null;
            Check("F7 clears data, pending selection, stale icons and counts",Empty() && ui.SourceIndex==-1 && ui.bagSlots.All(v=>!v.icon.enabled && v.countLabel.text==""));
            foreach(var _ in Tap(Key.Tab)) yield return null;
            var player=bag.GetComponent<PlayerMovement2D>();
            Key[] movement={Key.D,Key.UpArrow,Key.A,Key.DownArrow};
            Vector2[] direction={Vector2.right,Vector2.up,Vector2.left,Vector2.down};
            for(int i=0;i<4;i++)
            {
                Vector2 before=player.transform.position;
                foreach(var _ in Tap(movement[i])) yield return null;
                Check("Existing movement and animation "+movement[i],Vector2.Dot((Vector2)player.transform.position-before,direction[i])>.15f && player.GetComponent<Animator>().GetInteger("Direction")==new[]{1,2,3,0}[i]);
            }
            var body=bag.GetComponent<Rigidbody2D>(); body.position=new Vector2(31.5f,63.5f); Physics2D.SyncTransforms();
            foreach(var goal in new[]{new Vector2Int(57,23),new Vector2Int(75,23)})
            {
                var route=FindRoute(Vector2Int.FloorToInt(body.position),goal);
                Check("Collision route found for "+goal,route.Count>0);
                walking=true;
                foreach(var target in route)
                {
                    while(Vector2.Distance(body.position,target)>.18f)
                    {
                        var delta=target-body.position;
                        var key=Mathf.Abs(delta.x)>Mathf.Abs(delta.y) ? delta.x>0 ? Key.D : Key.A : delta.y>0 ? Key.W : Key.S;
                        SetKey(key);
                        yield return null;
                    }
                }
                walking=false;
                SetKey(); yield return null;
                Check("Actually walked farm to beach target "+goal,Vector2.Distance(body.position,goal+Vector2.one*.5f)<.8f);
            }
            Check("Existing camera follows to beach; player scale and NPCs preserved",Vector2.Distance(Camera.main.transform.position,body.position)<3 && player.transform.localScale==Vector3.one &&
                GameObject.Find("NPC_Grandpa")!=null && GameObject.Find("NPC_Grandma")!=null && GameObject.Find("NPC_Granddaughter_A")!=null && GameObject.Find("NPC_Granddaughter_B")!=null);
            foreach(var _ in Tap(Key.F6)) yield return null; // Leave runtime counts, then verify a real Play restart clears them.
        }
        static IEnumerator Restart()
        {
            yield return null;
            Check("Second Play session starts empty; runtime counts were not serialized",Empty() && !ui.IsOpen && ui.hotbarSlots.All(v=>!v.icon.enabled));
        }
        static List<Vector2> FindRoute(Vector2Int start,Vector2Int goal)
        {
            var previous=new Dictionary<Vector2Int,Vector2Int>{[start]=start}; var queue=new Queue<Vector2Int>(); queue.Enqueue(start);
            while(queue.Count>0 && !previous.ContainsKey(goal))
            {
                var cell=queue.Dequeue();
                foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left})
                {
                    var nextCell=cell+step;
                    if(nextCell.x<0 || nextCell.y<0 || nextCell.x>=96 || nextCell.y>=80 || previous.ContainsKey(nextCell)) continue;
                    if(Physics2D.OverlapBoxAll(nextCell+new Vector2(.5f,.7f),new Vector2(.75f,.5f),0).Any(c=>c.gameObject!=bag.gameObject && !c.isTrigger))continue;
                    previous[nextCell]=cell; queue.Enqueue(nextCell);
                }
            }
            var result=new List<Vector2>(); if(!previous.ContainsKey(goal))return result;
            for(var cell=goal;cell!=start;cell=previous[cell])result.Add(cell+Vector2.one*.5f);
            result.Reverse(); return result;
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick; EditorApplication.isPlaying=false;
        }
    }
}
