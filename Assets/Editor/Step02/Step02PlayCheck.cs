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
    public static class Step02PlayCheck
    {
        const string Running="FarmLab.Step02.Check", Pass="FarmLab.Step02.Pass", Failures="FarmLab.Step02.Failures";
        const string Report="Assets/Docs/Step02/PLAYMODE_VALIDATION.md";
        static PlayerInventory bag;
        static InventoryUI ui;
        static Keyboard keyboard;
        static Mouse mouse;
        static IEnumerator routine;
        static float next, started;
        static bool walking;
        static WorldItemSpawner spawner;
        static KeyboardState keyboardState;
        static MouseState mouseState;
        static bool keyboardPending, mousePending;
        static InputSettings.BackgroundBehavior previousBackground;
        static InputSettings.EditorInputBehaviorInPlayMode previousRouting;
        static Step02PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 02 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step02Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 02 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step02CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step02CheckMouse");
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
                    Debug.Log("STEP02_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>240) { Check("Acceptance completed before timeout",false); Finish(); return; }
            try { if (!routine.MoveNext()) { Finish(); return; } }
            catch (Exception error) { Check("Unexpected test exception: "+error.Message,false); Debug.LogException(error); Finish(); return; }
            next=Time.realtimeSinceStartup+(walking ? .01f : .14f);
        }
        static void Check(string label,bool passed)
        {
            File.AppendAllText(Report,"- "+(passed ? "PASS" : "FAIL")+": "+label+" (frame "+Time.frameCount+")\n");
            if (!passed) SessionState.SetInt(Failures,SessionState.GetInt(Failures,0)+1);
        }
        static IEnumerable<int> Tap(Key key, bool shift=false)
        {
            if (shift) { keyboardState=new KeyboardState(Key.LeftShift,key); keyboardPending=true; } else SetKey(key); yield return 0;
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
        static WorldItem[] World() => spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Count>0).ToArray();
        static int WorldCount(ItemDefinition item) => World().Where(w=>w.Item==item).Sum(w=>w.Count);
        static int BagCount(ItemDefinition item) => Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==item).Sum(i=>bag.GetSlot(i).Count);
        static IEnumerable<int> ResetAt(Vector2 position)
        {
            SetKey(); bag.Clear(); ui.CancelSelection(); ui.SetOpen(false);
            foreach(var w in World()) UnityEngine.Object.Destroy(w.gameObject);
            var body=bag.GetComponent<Rigidbody2D>(); body.linearVelocity=Vector2.zero; body.position=position;
            Physics2D.SyncTransforms(); yield return 0; yield return 0;
        }
        static IEnumerable<int> WalkTo(Vector2 target)
        {
            walking=true; var body=bag.GetComponent<Rigidbody2D>();
            while(Vector2.Distance(body.position,target)>.14f)
            {
                var delta=target-body.position;
                SetKey(Mathf.Abs(delta.x)>Mathf.Abs(delta.y) ? delta.x>0 ? Key.D : Key.A : delta.y>0 ? Key.W : Key.S);
                yield return 0;
            }
            SetKey(); yield return 0; walking=false;
        }
        static IEnumerable<int> Hold(Key key,int ticks=5)
        {
            SetKey(key); for(int i=0;i<ticks;i++) yield return 0;
            SetKey(); yield return 0;
        }
        static IEnumerator Exercise()
        {
            var wood=Step02Setup.Item("wood"); var stone=Step02Setup.Item("stone"); var crystal=Step02Setup.Item("test_crystal");
            var body=bag.GetComponent<Rigidbody2D>(); Vector2 origin=new Vector2(31.5f,63.5f);
            Check("Empty initial inventory and three unlocked preset stacks",Empty() && World().Length==3 && World().All(w=>w.BlockedOwner==null));
            foreach(var _ in WalkTo(new Vector2(28.5f,61.5f))) yield return null;
            Check("Actual movement/physics trigger collects preset wood x3",BagCount(wood)==3 && WorldCount(wood)==0);

            foreach(var _ in ResetAt(origin)) yield return null;
            foreach(var _ in Tap(Key.G)) yield return null;
            foreach(var _ in Tap(Key.G,true)) yield return null;
            Check("G and Shift+G on an empty selected slot are no-ops",Empty() && World().Length==0);
            foreach(var _ in Tap(Key.F6)) yield return null;
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            foreach(var _ in Tap(Key.G)) yield return null;
            Check("G removes exactly one from selected slot 1, not same-kind slot 0",bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==20 && WorldCount(wood)==1);
            foreach(var _ in Tap(Key.G,true)) yield return null;
            Check("Shift+G drops only current stack and merges into ground stack",bag.GetSlot(1).IsEmpty && bag.GetSlot(0).Count==99 && WorldCount(wood)==21 && World().Single(w=>w.Item==wood).BlockedOwner==bag);
            for(int i=0;i<7;i++) yield return null;
            Check("Standing still never repicks freshly dropped/merged items",WorldCount(wood)==21 && BagCount(wood)==99);
            foreach(var _ in WalkTo(origin+Vector2.right*2)) yield return null;
            Check("Leaving actual trigger radius unlocks the stack",World().Single(w=>w.Item==wood).BlockedOwner==null);
            foreach(var _ in WalkTo(origin)) yield return null;
            yield return null;
            Check("Return auto-picks full stack; total wood remains 120",WorldCount(wood)==0 && BagCount(wood)==120);
            for(int cycle=0;cycle<3;cycle++)
            {
                foreach(var _ in Tap(Key.G)) yield return null;
                Check("Repeated drop conserves inventory+world, cycle "+cycle,BagCount(wood)+WorldCount(wood)==120 && WorldCount(wood)==1);
                foreach(var _ in WalkTo(origin+Vector2.right*2)) yield return null;
                foreach(var _ in WalkTo(origin)) yield return null;
                yield return null;
                Check("Repeated leave/return collects exactly once, cycle "+cycle,BagCount(wood)==120 && WorldCount(wood)==0);
            }
            var configured=spawner.prefab; spawner.prefab=null;
            int before=BagCount(wood);
            foreach(var _ in Tap(Key.G)) yield return null;
            Check("Invalid prefab reference cannot remove inventory",BagCount(wood)==before && WorldCount(wood)==0);
            spawner.prefab=configured;

            foreach(var _ in ResetAt(origin)) yield return null;
            bag.AddItem(crystal,24);
            Vector2 pickupPoint=origin+Vector2.right*3;
            spawner.Spawn(wood,5,pickupPoint);
            foreach(var _ in WalkTo(pickupPoint)) yield return null;
            for(int i=0;i<4;i++) yield return null;
            Check("Full 24-crystal inventory leaves world wood untouched",BagCount(crystal)==24 && WorldCount(wood)==5 && BagCount(wood)==0);
            bag.Clear(); bag.AddItem(wood,98); bag.AddItem(crystal,23);
            for(int i=0;i<4;i++) yield return null;
            Check("One available capacity picks 1 of 5, retaining 4",BagCount(wood)==99 && WorldCount(wood)==4 && BagCount(crystal)==23);
            for(int i=0;i<4;i++) yield return null;
            Check("Continued overlap cannot duplicate or consume full-inventory surplus",BagCount(wood)+WorldCount(wood)==103 && WorldCount(wood)==4);
            bag.TryRemoveItem(crystal,1);
            foreach(var _ in WalkTo(pickupPoint+Vector2.right*.1f)) yield return null;
            yield return null;
            Check("OnTriggerStay retries remaining stack when capacity becomes available",BagCount(wood)==103 && WorldCount(wood)==0);

            foreach(var _ in ResetAt(origin)) yield return null;
            Vector3 mergePoint=new Vector3(38,60,0);
            spawner.Spawn(wood,70,mergePoint); spawner.Spawn(wood,50,mergePoint);
            var counts=World().Where(w=>w.Item==wood).Select(w=>w.Count).OrderBy(x=>x).ToArray();
            Check("World 70+50 -> 99+21, conserved 120",counts.SequenceEqual(new[]{21,99}) && WorldCount(wood)==120);
            spawner.Spawn(stone,2,mergePoint); spawner.Spawn(crystal,2,mergePoint);
            yield return null;
            Check("Different kinds stay separate; maxStack=1 never forms count 2",WorldCount(wood)==120 && WorldCount(stone)==2 && World().Count(w=>w.Item==crystal && w.Count==1)==2);
            Check("World wood and stone use distinct original item sprites",World().First(w=>w.Item==wood).visual.sprite==wood.icon && World().First(w=>w.Item==stone).visual.sprite==stone.icon && wood.icon!=stone.icon);
            spawner.Spawn(stone,2,GameObject.Find("NPC_Grandpa").transform.position);
            yield return null; yield return null;
            Check("NPC collider cannot consume a world item",WorldCount(stone)==4 && Empty());

            foreach(var _ in ResetAt(origin)) yield return null;
            spawner.Spawn(wood,3,new Vector3(30,62)); spawner.Spawn(stone,2,new Vector3(33,62));
            foreach(var _ in Tap(Key.F6)) yield return null;
            foreach(var _ in Tap(Key.I)) yield return null;
            Check("F6 and I still inject/open the existing inventory",ui.IsOpen && bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==21);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step02/DropPickup_Play.png"); yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            Check("UI whole-stack move and shared hotbar refresh",bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Count==99 && !ui.hotbarSlots[0].icon.enabled);
            foreach(var _ in Click(ui.bagSlots[1])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            Check("UI same-kind merge retains overflow",bag.GetSlot(0).Count==99 && bag.GetSlot(8).Count==21);
            foreach(var _ in Click(ui.bagSlots[2])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            Check("UI different-kind swap",bag.GetSlot(0).Item==stone && bag.GetSlot(2).Item==wood);
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            foreach(var _ in Click(ui.bagSlots[23])) yield return null;
            Check("UI right-click odd split still produces 3+2",bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            foreach(var _ in Click(ui.bagSlots[3])) yield return null;
            foreach(var _ in Tap(Key.Escape)) yield return null;
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Tap(Key.Digit8)) yield return null;
            Check("Esc/Tab/1-8 preserve selection rules",ui.SourceIndex==-1 && !ui.IsOpen && bag.SelectedHotbar==7 && ui.hotbarSlots[7].highlight.enabled);
            foreach(var _ in Tap(Key.F7)) yield return null;
            Check("F7 clears only the existing inventory",Empty() && ui.SourceIndex==-1 && WorldCount(wood)==3 && WorldCount(stone)==2);

            foreach(var _ in ResetAt(origin)) yield return null;
            Key[] movement={Key.D,Key.UpArrow,Key.A,Key.DownArrow};
            Vector2[] direction={Vector2.right,Vector2.up,Vector2.left,Vector2.down};
            for(int i=0;i<4;i++)
            {
                Vector2 old=body.position;
                foreach(var _ in Tap(movement[i])) yield return null;
                Check("Movement/animation regression "+movement[i],Vector2.Dot(body.position-old,direction[i])>.15f && bag.GetComponent<Animator>().GetInteger("Direction")==new[]{1,2,3,0}[i]);
            }
            foreach(var _ in ResetAt(new Vector2(20,63))) yield return null;
            foreach(var _ in Hold(Key.W)) yield return null;
            Check("Existing oak trunk blocks actual movement",body.position.y<63.65f && body.position.y>63);
            foreach(var _ in ResetAt(new Vector2(76.5f,8.5f))) yield return null;
            foreach(var _ in Hold(Key.S)) yield return null;
            Check("Existing deep water blocks walking off the pier",body.position.y>=7.98f && body.position.y<8.3f);
            foreach(var _ in ResetAt(origin)) yield return null;
            foreach(var goal in new[]{new Vector2Int(57,23),new Vector2Int(75,23)})
            {
                var route=FindRoute(Vector2Int.FloorToInt(body.position),goal);
                Check("Farm to beach collision route found "+goal,route.Count>0);
                foreach(var point in route) foreach(var _ in WalkTo(point)) yield return null;
                Check("Actually walked to beach target "+goal,Vector2.Distance(body.position,goal+Vector2.one*.5f)<.8f);
            }
            Check("Camera follows and all four named NPCs remain",Vector2.Distance(Camera.main.transform.position,body.position)<3 && new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"}.All(n=>GameObject.Find(n)!=null));
            spawner.Spawn(wood,4,body.position+Vector2.up*.2f,bag);
            foreach(var _ in Tap(Key.F6)) yield return null;
        }
        static IEnumerator Restart()
        {
            yield return null;
            Check("Second Play resets inventory and restores only 3 preset stacks",Empty() && World().Length==3 &&
                World().Single(w=>w.name=="Preset_Wood_3").Count==3 && World().Single(w=>w.name=="Preset_Stone_2").Count==2 && World().Single(w=>w.name=="Preset_Fiber_5").Count==5 && World().All(w=>w.BlockedOwner==null));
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
