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
    public static class Step05PlayCheck
    {
        const string Running="FarmLab.Step05.Check", Pass="FarmLab.Step05.Pass", Failures="FarmLab.Step05.Failures";
        const string Report="Assets/Docs/Step05/PLAYMODE_VALIDATION.md";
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
        static Step05PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 05 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step05Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 05 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step05CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step05CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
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
                    Debug.Log("STEP05_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>300) { Check("Acceptance completed before timeout",false); Finish(); return; }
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
            var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>(); var hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>();
            var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>(); var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();
            var sleep=UnityEngine.Object.FindFirstObjectByType<SleepInteractable>();
            var body=bag.GetComponent<Rigidbody2D>(); var tools=bag.GetComponent<PlayerToolController>();
            var movement=bag.GetComponent<PlayerMovement2D>(); var visual=bag.GetComponent<SpriteRenderer>();
            int dayEvents=0, seasonEvents=0, incompleteDates=0;
            clock.DayChanged+=()=>{dayEvents++;if(clock.Hour!=6 || clock.Minute!=0)incompleteDates++;};
            clock.SeasonChanged+=()=>seasonEvents++;
            Check("Initial Year 1 / Spring 1 / 06:00 HUD, empty bag and original presets",clock.Year==1 && clock.Day==1 && clock.Season==Season.Spring &&
                clock.Hour==6 && clock.Minute==0 && hud.yearText.text=="Year 1" && hud.dateText.text=="Spring / Day 1" && hud.timeText.text=="06:00" && Empty() && World().Length==3);
            int minute=clock.MinuteOfDay;
            foreach(var _ in Wait(1.05f)) yield return null;
            Check("Actual Update/deltaTime advances ten minutes in about one real second",clock.MinuteOfDay-minute==10);
            clock.IsPaused=true;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step05/TimeHUD_Play.png"); yield return null;
            int day=clock.Day;
            foreach(var _ in Tap(Key.E)) yield return null;
            Check("E far from farmhouse does not sleep",clock.Day==day && !fade.IsTransitioning);
            Vector2 approach=Step05Setup.SleepApproach(sleep);
            foreach(var _ in WalkTo(approach)) yield return null;
            SetKey(Key.W); yield return null; SetKey(); yield return null;
            Vector2 beforeSleep=body.position;
            foreach(var _ in Tap(Key.E)) yield return null;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step05/DayTransition_Play.png"); yield return null;
            Check("Actual E at reachable farmhouse door advances one day and starts fade",clock.Day==day+1 && dayEvents==1 && fade.IsTransitioning && clock.Hour==6);
            foreach(var _ in Tap(Key.E)) yield return null;
            Check("Repeated E during fade cannot skip a second day",clock.Day==day+1 && dayEvents==1);
            foreach(var _ in Wait(.6f)) yield return null;
            Check("Fade clears completely, player stays on walkable ground, no input lock",!fade.IsTransitioning && fade.overlay.alpha==0 && !fade.overlay.gameObject.activeSelf &&
                Vector2.Distance(body.position,beforeSleep)<.05f && !movement.ActionLocked);
            clock.secondsPerTick=.1f; clock.IsPaused=false; minute=clock.MinuteOfDay;
            foreach(var _ in Wait(.35f)) yield return null;
            clock.IsPaused=true;
            Check("Inspector speed change is honored by actual Update",clock.MinuteOfDay-minute>=30 && clock.MinuteOfDay-minute<=50);
            clock.secondsPerTick=1;

            Step05Validation.SetState(clock,1,Season.Spring,7,1430); clock.IsPaused=false; clock.AdvanceTime(1); clock.IsPaused=true;
            Check("Midnight shows 00:00 in actual HUD without changing Day 7",clock.Day==7 && hud.timeText.text=="00:00" && hud.dateText.text=="Spring / Day 7");
            Step05Validation.SetState(clock,1,Season.Spring,7,1540); clock.IsPaused=false; clock.AdvanceTime(1); clock.IsPaused=true;
            Check("Extended 25:50 displays 01:50 on same date",clock.Day==7 && clock.MinuteOfDay==1550 && hud.timeText.text=="01:50");
            int oldEvents=dayEvents;
            clock.IsPaused=false; clock.AdvanceTime(1);
            Check("Automatic 02:00 uses same next-day event and fade once",clock.Day==8 && clock.Hour==6 && dayEvents==oldEvents+1 && fade.IsTransitioning);
            foreach(var _ in Wait(.85f)) yield return null; clock.IsPaused=true;
            Check("Automatic morning resets tint/HUD and leaves no black overlay",hud.timeText.text=="06:00" && tint.shade.color.a==0 && !fade.IsTransitioning && fade.overlay.alpha==0);
            oldEvents=seasonEvents;
            Step05Validation.SetState(clock,1,Season.Spring,28,1550); clock.AdvanceToNextDay();
            foreach(var _ in Wait(.85f)) yield return null;
            Check("Real subscribers refresh on Spring 28 -> Summer 1",clock.Season==Season.Summer && clock.Day==1 && seasonEvents==oldEvents+1 && hud.dateText.text=="Summer / Day 1");
            Step05Validation.SetState(clock,1,Season.Winter,28,1550); clock.AdvanceToNextDay();
            foreach(var _ in Wait(.85f)) yield return null;
            Check("Real HUD refreshes Winter 28 -> Year 2 Spring 1",clock.Year==2 && hud.yearText.text=="Year 2" && hud.dateText.text=="Spring / Day 1" && incompleteDates==0);

            foreach(var _ in ResetAt(new Vector2(20,62.9f))) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;
            var oak=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(20,64));
            foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W)) yield return null;
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            for(int i=0;i<4;i++) { foreach(var _ in WorldClick()) yield return null; foreach(var _ in Wait(.36f)) yield return null; }
            var wood=Step02Setup.Item("wood");var stone=Step02Setup.Item("stone");
            int woodCount=BagCount(wood)+WorldCount(wood);
            Check("Axe still chops real Oak to stump and drops wood 4-6",oak.Stage==ResourceStage.Stump && oak.RemainingHits==2 && woodCount>=4 && woodCount<=6);
            spawner.Spawn(stone,2,new Vector3(38,60));
            foreach(var _ in WalkTo(approach)) yield return null;
            SetKey(Key.W); yield return null; SetKey(); yield return null;
            day=clock.Day;
            foreach(var _ in Tap(Key.E)) yield return null;
            foreach(var _ in Wait(.85f)) yield return null;
            Check("Sleeping does not respawn harvested resources or delete ground items",clock.Day==day+1 && oak.Stage==ResourceStage.Stump && oak.RemainingHits==2 && WorldCount(stone)==2);
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W)) yield return null;
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(24,57));
            for(int i=0;i<2;i++) { foreach(var _ in WorldClick()) yield return null; foreach(var _ in Wait(.36f)) yield return null; }
            Check("Pickaxe mining and automatic stone pickup still work",rock==null && BagCount(stone)>=2 && BagCount(stone)<=3);
            foreach(var _ in FaceAt(new Vector2(40.5f,64.5f),Key.S)) yield return null;
            int woodIndex=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==wood);
            foreach(var _ in Tap((Key)((int)Key.Digit1+woodIndex))) yield return null;
            int gathered=BagCount(wood);
            foreach(var _ in Tap(Key.G)) yield return null;
            Check("G drops gathered wood with owner lock",BagCount(wood)==gathered-1 && WorldCount(wood)==1);
            foreach(var _ in Tap(Key.G,true)) yield return null;
            Check("Shift+G drops selected remainder",BagCount(wood)==0 && WorldCount(wood)==gathered);
            var here=body.position;
            foreach(var _ in WalkTo(here+Vector2.right*2.5f)) yield return null;
            foreach(var _ in WalkTo(here)) yield return null; yield return null;
            Check("Actual leave-return trigger picks wood back up",BagCount(wood)==gathered && WorldCount(wood)==0);
            foreach(var _ in Tap(Key.F7)) yield return null; foreach(var _ in Tap(Key.F6)) yield return null;
            var ink=ui.panel.GetComponent<Image>().color;
            Step05Validation.SetState(clock,2,Season.Spring,2,1070); clock.IsPaused=false; clock.AdvanceTime(1); clock.IsPaused=true;
            Check("Dusk tint is visible and softer than night",tint.shade.color.a>0 && tint.shade.color.a<tint.nightColor.a);
            Step05Validation.SetState(clock,2,Season.Spring,2,1190); clock.IsPaused=false; clock.AdvanceTime(1); clock.IsPaused=true;
            Check("Night applies actual blue overlay while HUD reads 20:00",tint.shade.color==tint.nightColor && hud.timeText.text=="20:00");
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step05/Night_Play.png"); yield return null;
            foreach(var _ in Tap(Key.I)) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            Check("Night overlay does not block actual inventory clicks or tint backpack graphics",bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Count==99 && ui.panel.GetComponent<Image>().color==ink && !tools.IsActing);
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            foreach(var _ in Click(ui.bagSlots[23])) yield return null;
            Check("F6 items / odd split still produce 3+2 ore",bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step05/Night_Backpack_Play.png"); yield return null;
            var old=body.position; foreach(var _ in Hold(Key.D,2)) yield return null;
            Check("Backpack-open movement remains enabled",body.position.x>old.x+.1f);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null; foreach(var _ in Tap(Key.F8)) yield return null;
            int cells=0; tools.GridToolHit+=(kind,cell)=>cells++;
            foreach(var _ in Tap(Key.Digit3)) yield return null; foreach(var _ in WorldClick()) yield return null; foreach(var _ in Wait(.36f)) yield return null;
            foreach(var _ in Tap(Key.Digit4)) yield return null; foreach(var _ in WorldClick()) yield return null; foreach(var _ in Wait(.36f)) yield return null;
            Check("Hoe/WateringCan still emit one GridToolHit each",cells==2);
            Key[] direction={Key.S,Key.D,Key.W,Key.A};
            for(int d=0;d<4;d++)
            { old=body.position; foreach(var _ in Tap(direction[d])) yield return null;
              Check("Four-direction new-character movement and idle "+d,movement.Facing==d && Vector2.Distance(body.position,old)>.1f && visual.sprite.texture.name.StartsWith("Walk_"+Step03Setup.Directions[d])); }
            foreach(var _ in ResetAt(new Vector2(76.5f,8.5f))) yield return null;
            foreach(var _ in Hold(Key.S)) yield return null;
            Check("Deep water still blocks walking off pier",body.position.y>=7.98f && body.position.y<8.3f);
            foreach(var _ in ResetAt(new Vector2(31.5f,63.5f))) yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(57,23));
            Check("Farm-to-beach collision route remains",route.Count>0);
            foreach(var point in route) foreach(var _ in WalkTo(point)) yield return null;
            Check("Real movement reaches beach with camera following",Vector2.Distance(body.position,new Vector2(57.5f,23.5f))<.8f && Vector2.Distance(Camera.main.transform.position,body.position)<3);
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();
                foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W)) yield return null;
                foreach(var _ in Tap(Key.E)) yield return null;
                Check("Existing E dialogue works "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line));
                foreach(var _ in Tap(Key.Escape)) yield return null;
                Check("Esc closes dialogue "+name,!dialogue.panel.activeSelf);
            }
        }
        static IEnumerator Restart()
        {
            yield return null;
            var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            Check("Second Play resets Year 1 / Spring 1 / 06:00, speed and clear tint",clock.Year==1 && clock.Season==Season.Spring && clock.Day==1 && clock.MinuteOfDay==360 &&
                clock.secondsPerTick==1 && !clock.IsPaused && tint.shade.color.a==0 && !fade.IsTransitioning);
            Check("Second Play restores empty bag, three presets and all 58 intact resources",Empty() && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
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
