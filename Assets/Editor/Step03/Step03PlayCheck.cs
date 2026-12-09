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
    public static class Step03PlayCheck
    {
        const string Running="FarmLab.Step03.Check", Pass="FarmLab.Step03.Pass", Failures="FarmLab.Step03.Failures";
        const string Report="Assets/Docs/Step03/PLAYMODE_VALIDATION.md";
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
        static Step03PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 03 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step03Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 03 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step03CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step03CheckMouse");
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
                    Debug.Log("STEP03_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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
        static IEnumerable<int> Wait(float seconds)
        {
            float until=Time.time+seconds;
            while(Time.time<until) yield return 0;
        }
        static IEnumerable<int> WorldClick()
        {
            var position=new Vector2(20,Screen.height-20);
            SetMouse(new MouseState { position=position }); yield return 0;
            SetMouse(new MouseState { position=position }.WithButton(MouseButton.Left)); yield return 0;
            SetMouse(new MouseState { position=position }); yield return 0;
        }
        static IEnumerable<int> FaceAt(Vector2 position,Key facing)
        {
            var body=bag.GetComponent<Rigidbody2D>(); body.position=position; body.linearVelocity=Vector2.zero;
            Physics2D.SyncTransforms(); yield return 0;
            foreach(var _ in Tap(facing)) yield return 0;
        }
        static IEnumerator Exercise()
        {
            var body=bag.GetComponent<Rigidbody2D>(); var tool=bag.GetComponent<PlayerToolController>();
            var movement=bag.GetComponent<PlayerMovement2D>(); var animator=bag.GetComponent<Animator>();
            var renderer=bag.GetComponent<SpriteRenderer>(); var dialogue=ui.GetComponent<InteractionUI>();
            var origin=new Vector2(40.5f,64.5f);
            Check("Empty start, three original presets, new idle sprite",Empty() && World().Length==3 && renderer.sprite.texture.name.StartsWith("Walk_"));
            foreach(var _ in Tap(Key.F7)) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;
            Check("F7/F8 injects four ordinary tools in slots 1-4",Enumerable.Range(0,4).All(i=>bag.GetSlot(i).Item.id==Step03Setup.ToolIds[i] && bag.GetSlot(i).Count==1));
            int gridHits=0; ToolKind lastKind=ToolKind.None; Vector3Int lastCell=default;
            tool.GridToolHit+=(kind,cell)=>{gridHits++;lastKind=kind;lastCell=cell;};
            Key[] keys={Key.S,Key.D,Key.W,Key.A};
            walking=true;
            for(int t=0;t<4;t++)
            {
                foreach(var _ in Tap((Key)((int)Key.Digit1+t))) yield return null;
                for(int d=0;d<4;d++)
                {
                    foreach(var _ in FaceAt(origin,keys[d])) yield return null;
                    Check("New walk/idle direction "+Step03Setup.Directions[d],movement.Facing==d && renderer.sprite.texture.name.StartsWith("Walk_"+Step03Setup.Directions[d]));
                    foreach(var _ in WorldClick()) yield return null;
                    Vector2 start=body.position; int before=gridHits;
                    Check("Action starts "+Step03Setup.Actions[t]+" "+Step03Setup.Directions[d],tool.IsActing && movement.ActionLocked);
                    SetKey(keys[(d+1)%4]);
                    // Attempt reentry before the hit frame. Hold cannot start repeated actions.
                    foreach(var _ in WorldClick()) yield return null;
                    Check("No early grid hit / facing remains locked",gridHits==before && movement.Facing==d);
                    var seen=new HashSet<string>(); bool stopped=true, captured=false, markerCaptured=false;
                    float until=Time.time+.42f;
                    while(Time.time<until)
                    {
                        seen.Add(renderer.sprite.texture.name);
                        if(tool.IsActing) stopped &= Vector2.Distance(body.position,start)<.03f && body.linearVelocity.sqrMagnitude<.001f;
                        if(!captured && renderer.sprite.texture.name==Step03Setup.Actions[t]+"_"+Step03Setup.Directions[d]+"_2")
                        {
                            Directory.CreateDirectory("Logs/Step03GameFrames");
                            ScreenCapture.CaptureScreenshot("Logs/Step03GameFrames/"+Step03Setup.Actions[t]+"_"+Step03Setup.Directions[d]+".png");
                            captured=true;
                        }
                        if(t>=2 && tool.cellMarker.enabled && !markerCaptured)
                        {
                            ScreenCapture.CaptureScreenshot("Logs/Step03GameFrames/Cell_"+Step03Setup.Actions[t]+"_"+Step03Setup.Directions[d]+".png");
                            markerCaptured=true;
                        }
                        if(!tool.IsActing) SetKey();
                        yield return null;
                    }
                    SetKey(); yield return null;
                    Check("Physics stays stopped through the action "+t+"/"+d,stopped);
                    if(t>=2) Check("Cell feedback renderer enabled at hit frame "+t+"/"+d,markerCaptured);
                    Check("Single Animator chain, action frames then unlock "+t+"/"+d,!tool.IsActing && !movement.ActionLocked &&
                        seen.Any(s=>s.StartsWith(Step03Setup.Actions[t]+"_"+Step03Setup.Directions[d])) && seen.All(s=>!s.Contains("Rival")));
                    if(t>=2) Check("One hit-frame grid event and correct cell "+t+"/"+d,gridHits==before+1 && lastKind==(ToolKind)(t+1) &&
                        lastCell==tool.LastGridCell && lastCell==tool.grid.WorldToCell((Vector3)start+(Vector3)new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left}[d]));
                }
            }
            walking=false;
            foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W)) yield return null;
            var tree=UnityEngine.Object.FindObjectsByType<ToolTargetProbe>(FindObjectsSortMode.None).Single(p=>(Vector2)p.transform.position==new Vector2(20,64));
            int hits=tree.HitCount;
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            foreach(var _ in WorldClick()) yield return null;
            foreach(var _ in Wait(.45f)) yield return null;
            Check("Axe hits actual tree exactly once",tree.HitCount==hits+1);
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            foreach(var _ in WorldClick()) yield return null;
            foreach(var _ in Wait(.45f)) yield return null;
            Check("Wrong Pickaxe does not hit tree",tree.HitCount==hits+1);
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W)) yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<ToolTargetProbe>(FindObjectsSortMode.None).Single(p=>(Vector2)p.transform.position==new Vector2(24,57));
            hits=rock.HitCount;
            foreach(var _ in WorldClick()) yield return null;
            foreach(var _ in Wait(.45f)) yield return null;
            Check("Pickaxe hits actual stone exactly once",rock.HitCount==hits+1);
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            foreach(var _ in WorldClick()) yield return null;
            foreach(var _ in Wait(.45f)) yield return null;
            Check("Wrong Axe does not hit stone",rock.HitCount==hits+1);

            foreach(var _ in FaceAt(origin,Key.S)) yield return null;
            foreach(var _ in Tap(Key.I)) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            Check("Tools move through existing uGUI; UI clicks do not use them",bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Item.id=="axe" && !tool.IsActing);
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            var old=body.position;
            foreach(var _ in Hold(Key.D,2)) yield return null;
            Check("Open backpack preserves movement",body.position.x>old.x+.1f);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Click(ui.hotbarSlots[0])) yield return null;
            Check("Closed hotbar mouse selection cannot penetrate into tool action",!tool.IsActing);
            foreach(var _ in Tap(Key.G)) yield return null;
            Check("G drops tool as maxStack=1, current slot becomes empty",bag.GetSlot(0).IsEmpty && WorldCount(Step02Setup.Item("axe"))==1);
            foreach(var _ in WorldClick()) yield return null;
            Check("Dropped absent tool cannot be used",!tool.IsActing);
            old=body.position;
            foreach(var _ in WalkTo(old+Vector2.right*2.5f)) yield return null;
            foreach(var _ in WalkTo(old)) yield return null;
            yield return null;
            Check("Real trigger picks dropped tool back up",BagCount(Step02Setup.Item("axe"))==1 && WorldCount(Step02Setup.Item("axe"))==0);
            foreach(var _ in Tap(Key.G,true)) yield return null;
            Check("Shift+G also drops nonstackable tool",WorldCount(Step02Setup.Item("axe"))==1 && BagCount(Step02Setup.Item("axe"))==0);
            foreach(var _ in Tap(Key.F7)) yield return null;
            foreach(var _ in Tap(Key.F6)) yield return null;
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            foreach(var _ in WorldClick()) yield return null;
            Check("F6 original material / empty left click does nothing",bag.GetSlot(0).Item.id=="wood" && bag.GetSlot(0).Count==99 && !tool.IsActing);
            foreach(var _ in Tap(Key.I)) yield return null;
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            foreach(var _ in Click(ui.bagSlots[23])) yield return null;
            Check("Original odd split still gives 3+2 ore",bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step03/Tools_Play.png"); yield return null;
            string[] npcs={"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"};
            var messages=new HashSet<string>();
            foreach(string npc in npcs)
            {
                var target=GameObject.Find(npc).GetComponent<NpcInteractable>();
                foreach(var _ in FaceAt((Vector2)target.transform.position+Vector2.down*1.1f,Key.W)) yield return null;
                foreach(var _ in Tap(Key.E)) yield return null;
                Check("E faces and talks to "+npc,dialogue.panel.activeSelf && dialogue.message.text.Contains(target.line));
                messages.Add(dialogue.message.text);
                if(npc==npcs[0]) { ScreenCapture.CaptureScreenshot("Assets/Docs/Step03/Dialogue_Play.png"); yield return null; }
                foreach(var _ in Tap(Key.Escape)) yield return null;
                Check("Escape closes dialogue",!dialogue.panel.activeSelf);
            }
            Check("Four distinct Inspector sentences",messages.Count==4);
            foreach(var _ in ResetAt(new Vector2(20,63))) yield return null;
            foreach(var _ in Hold(Key.W)) yield return null;
            Check("Existing oak trunk still blocks movement",body.position.y>63 && body.position.y<63.65f);
            foreach(var _ in ResetAt(new Vector2(76.5f,8.5f))) yield return null;
            foreach(var _ in Hold(Key.S)) yield return null;
            Check("Existing sea still blocks pier exit",body.position.y>=7.98f && body.position.y<8.3f);
            foreach(var _ in ResetAt(new Vector2(31.5f,63.5f))) yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(57,23));
            Check("Existing farm to beach collision route exists",route.Count>0);
            foreach(var point in route) foreach(var _ in WalkTo(point)) yield return null;
            Check("Real movement reaches beach with camera following",Vector2.Distance(body.position,new Vector2(57.5f,23.5f))<.8f && Vector2.Distance(Camera.main.transform.position,body.position)<3);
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
