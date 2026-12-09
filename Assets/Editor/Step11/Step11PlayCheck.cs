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
    public static class Step11PlayCheck
    {
        const string Running="FarmLab.Step11.Check", Pass="FarmLab.Step11.Pass", Failures="FarmLab.Step11.Failures";
        const string Report="Assets/Docs/Step11/PLAYMODE_VALIDATION.md";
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
        static Step11PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 11 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step11Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 11 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 11 dialogue and reset followup")]
        public static void RunFollowup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step11Setup.ScenePath);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,2);SessionState.SetInt(Failures,0);
            File.AppendAllText(Report,"\n定向复测：重进Play复原与移动中对话，朝向按玩家实际相对位置核对。\n");EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                movers=Step11Setup.Objects.Select(n=>GameObject.Find(n).GetComponent<NpcScheduleMover>()).ToArray();
                enteredPositions=movers.Select(m=>m.GetComponent<Rigidbody2D>().position).ToArray();paths=movers.Select(m=>Step11Setup.PathFor(m.npc)).ToArray();
                samples=new HashSet<Sprite>[4,4];for(int p=0;p<4;p++)for(int d=0;d<4;d++)samples[p,d]=new HashSet<Sprite>();
                observe=true;trajectorySafe=true;sortingSafe=true;lastFixed=-1;
                keyboard=InputSystem.AddDevice<Keyboard>("Step11CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step11CheckMouse");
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
                    Debug.Log("STEP11_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            Observe();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>420) { Check("Acceptance completed before timeout",false); Finish(); return; }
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
        static IEnumerable<int> Click(InventorySlotUI slot,bool right=false,bool shift=false)
        {
            if(shift){SetKey(Key.LeftShift);yield return 0;}
            Canvas.ForceUpdateCanvases();
            var position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)slot.transform).position);
            SetMouse(new MouseState { position=position }); yield return 0;
            SetMouse(new MouseState { position=position }.WithButton(right ? MouseButton.Right : MouseButton.Left)); yield return 0;
            SetMouse(new MouseState { position=position }); yield return 0;
            if(shift){SetKey();yield return 0;}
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



        static int Count(InventorySlots slots,ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>slots.GetSlot(i).Item==item).Sum(i=>slots.GetSlot(i).Count);
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static IEnumerable<int> ClickButton(Button button)
        {
            Canvas.ForceUpdateCanvases();var p=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).position);
            foreach(var _ in MouseAt(p))yield return 0;
        }
        static IEnumerable<int> MouseAt(Vector2 p)
        {
            SetMouse(new MouseState{position=p});yield return 0;
            SetMouse(new MouseState{position=p}.WithButton(MouseButton.Left));yield return 0;
            SetMouse(new MouseState{position=p});yield return 0;
        }
        static bool Visible(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners.All(c=>c.x>=0 && c.x<=Screen.width && c.y>=0 && c.y<=Screen.height);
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



        static NpcScheduleMover[] movers;
        static NpcGridPath[] paths;
        static Vector2[] enteredPositions;
        static HashSet<Sprite>[,] samples;
        static bool observe,trajectorySafe,sortingSafe;
        static float lastFixed;
        static NpcDialogueUI talk=>ui.dialogueUI;
        static Rigidbody2D Body(NpcScheduleMover mover)=>mover.GetComponent<Rigidbody2D>();
        static Vector2 Position(NpcScheduleMover mover)=>Body(mover).position;
        static void Observe()
        {
            if(!observe || movers==null)return;
            for(int i=0;i<4;i++)
            {
                var m=movers[i];if(!m.isActiveAndEnabled)continue;
                if(m.State==NpcMotionState.Walking)samples[i,m.Facing].Add(m.GetComponent<SpriteRenderer>().sprite);
                sortingSafe &= Mathf.Abs(m.GetComponent<SpriteRenderer>().sortingOrder-FootSorting.Order(m.transform.position.y))<=2;
            }
            if(lastFixed==Time.fixedTime)return;lastFixed=Time.fixedTime;
            for(int i=0;i<4;i++)if(movers[i].isActiveAndEnabled)trajectorySafe &= paths[i].CanStand(Position(movers[i]));
        }
        static void PlayerAt(Vector2 position)
        {var body=bag.GetComponent<Rigidbody2D>();body.linearVelocity=Vector2.zero;body.position=position;Physics2D.SyncTransforms();}
        static void ParkPlayer()=>PlayerAt(new Vector2(31,63));
        static void Boundary(GameTime clock,int minute)
        {
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,minute-10);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;
        }
        static IEnumerable<int> CatchNpc(int index)
        {
            // Establish facing with normal input phases, then prepare the latest moving-target stance.
            // Sub-frame synthetic taps can be lost between Editor and game input updates.
            walking=false;foreach(var _ in Tap(Key.W))yield return 0;
            PlayerAt(Position(movers[index])+Vector2.down*1.1f);yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;yield return 0;
        }
        static IEnumerable<int> Arrive(string phase,float timeout=22)
        {
            float end=Time.time+timeout;
            while(Time.time<end && movers.Any(m=>m.State!=NpcMotionState.Idle || Vector2.Distance(Position(m),m.grid.GetCellCenterWorld(m.TargetCell))>.03f))yield return 0;
            Check("All4 actually reach "+phase+" goals and face assigned Idle direction",movers.All(m=>m.State==NpcMotionState.Idle && Vector2.Distance(Position(m),m.grid.GetCellCenterWorld(m.TargetCell))<.03f && m.Facing==m.schedule[m.CurrentPeriod].idleFacing));
        }
        static IEnumerable<int> CaptureNear(string path,Vector2 player)
        {PlayerAt(player);yield return 0;yield return 0;ScreenCapture.CaptureScreenshot(path);yield return 0;ParkPlayer();yield return 0;}
        static IEnumerable<int> Hit(int times)
        {for(int i=0;i<times;i++){foreach(var _ in WorldClick())yield return 0;foreach(var _ in Wait(.36f))yield return 0;}}
        static bool FacesPlayer(NpcScheduleMover mover)
        {
            int expected=NpcScheduleMover.Direction((Vector2)bag.transform.position-Position(mover));
            var frames=expected==0?mover.down:expected==1?mover.right:expected==2?mover.up:mover.left;
            return mover.Facing==expected && mover.GetComponent<SpriteRenderer>().sprite==frames[0];
        }
        static IEnumerator Exercise()
        {
            var clock=movers[0].clock;clock.IsPaused=true;var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();var tools=bag.GetComponent<PlayerToolController>();var wallet=bag.GetComponent<PlayerWallet>();
            var stone=Step10Setup.Item("stone");var parsnip=Step10Setup.Item("parsnip");var seed=Step10Setup.Item("parsnip_seed");
            var spawn=new[]{new Vector2(57,24),new Vector2(69,22),new Vector2(63,20),new Vector2(79,17)};
            Check("Play starts at original4 spawn positions/identities with one morning plan",enteredPositions.Select((p,i)=>Vector2.Distance(p,spawn[i])<.12f).All(b=>b) && movers.All(m=>m.CurrentPeriod==0 && m.RoutePlans==1 && m.npc.Friendship==0 && !m.npc.GiftedToday));
            Check("All4 autonomous kinematic NPCs move while test clock is paused",movers.All(m=>m.State==NpcMotionState.Walking && Vector2.Distance(Position(m),spawn[Array.IndexOf(movers,m)])>.02f));
            bag.AddItem(stone,3);bag.SelectHotbar(0);bool moving=movers[0].State==NpcMotionState.Walking;
            foreach(var _ in CatchNpc(0))yield return null;
            Check("Original real E catches moving Grandpa on same root/collider",moving && talk.IsOpen && talk.Current==movers[0].npc && talk.nameText.text=="Grandpa" && talk.portrait.sprite==movers[0].npc.profile.portrait);
            Vector2 held=Position(movers[0]);var others=movers.Skip(1).Select(Position).ToArray();
            foreach(var _ in Wait(.3f))yield return null;
            Check("Only current dialogue NPC stops; other3 continue their routes",movers[0].State==NpcMotionState.Talking && Vector2.Distance(held,Position(movers[0]))<.005f && movers.Skip(1).Select((m,i)=>Vector2.Distance(Position(m),others[i])>.1f).All(b=>b));
            foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;
            Check("Moving NPC retains Step10 topic response and faces actual player position",talk.bodyText.text==movers[0].npc.profile.topics[0].response && FacesPlayer(movers[0]));
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Actual gift during Talking removes1, gives10 and preserves exact stopped position",BagCount(stone)==2 && movers[0].npc.Friendship==10 && movers[0].npc.GiftedToday && Vector2.Distance(held,Position(movers[0]))<.005f);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step11/NPC_Talking_Play.png");yield return null;
            foreach(var _ in Tap(Key.Escape))yield return null;ParkPlayer();foreach(var _ in Wait(.3f))yield return null;
            Check("Closing dialogue resumes original cached route without new BFS or relationship reset",movers[0].State==NpcMotionState.Walking && Vector2.Distance(held,Position(movers[0]))>.1f && movers[0].RoutePlans==1 && movers[0].npc.Friendship==10 && movers[0].npc.GiftedToday);
            foreach(var _ in Arrive("morning"))yield return null;
            Check("Morning arrival uses Idle frame0 and original moving foot sorting",movers.All(m=>m.GetComponent<SpriteRenderer>().sprite==(m.Facing==0?m.down:m.Facing==1?m.right:m.Facing==2?m.up:m.left)[0] && m.GetComponent<SpriteRenderer>().sortingOrder==FootSorting.Order(m.transform.position.y)));
            foreach(var _ in CaptureNear("Assets/Docs/Step11/NPC_Morning_Play.png",new Vector2(69.5f,19.5f)))yield return null;
            foreach(var _ in CatchNpc(0))yield return null;held=Position(movers[0]);var plans=movers.Select(m=>m.RoutePlans).ToArray();Boundary(clock,720);yield return null;
            Check("12:00 during dialogue updates all targets once but keeps current NPC stopped",clock.Hour==12 && movers.Select((m,i)=>m.CurrentPeriod==1 && m.TargetCell==m.schedule[1].targetCell && m.RoutePlans==plans[i]+1).All(b=>b) && talk.IsOpen && movers[0].State==NpcMotionState.Talking && Vector2.Distance(held,Position(movers[0]))<.005f);
            plans=movers.Select(m=>m.RoutePlans).ToArray();clock.IsPaused=false;clock.AdvanceTime(6);clock.IsPaused=true;yield return null;
            Check("13:00 in same period does not re-run BFS or move current talker",clock.Hour==13 && movers.Select((m,i)=>m.RoutePlans==plans[i]).All(b=>b) && Vector2.Distance(held,Position(movers[0]))<.005f);
            foreach(var _ in Tap(Key.Escape))yield return null;ParkPlayer();foreach(var _ in Arrive("afternoon"))yield return null;
            Check("Afternoon executes updated goal, keeps friendship/daily cap and safe routes",movers[0].npc.Friendship==10 && movers[0].npc.GiftedToday && trajectorySafe && sortingSafe);
            for(int i=0;i<4;i++)foreach(var _ in CaptureNear("Assets/Docs/Step11/NPC_Afternoon_"+Step11Setup.Names[i]+"_Play.png",Position(movers[i])+Vector2.down*1.5f))yield return null;
            // All four shared dialogues still point to their own moving instance/Profile.
            for(int i=1;i<4;i++)
            {
                foreach(var _ in CatchNpc(i))yield return null;
                Check("Original E shows own portrait/name/topics after travel: "+movers[i].npc.profile.id,talk.Current==movers[i].npc && talk.portrait.sprite==movers[i].npc.profile.portrait && talk.topicButtons.All(b=>b.gameObject.activeSelf));
                foreach(var _ in ClickButton(talk.topicButtons[1]))yield return null;Check("Own actual topic1 remains usable: "+movers[i].npc.profile.id,talk.bodyText.text==movers[i].npc.profile.topics[1].response);
                foreach(var _ in Tap(Key.Escape))yield return null;
            }
            foreach(var _ in CatchNpc(2))yield return null;held=Position(movers[2]);plans=movers.Select(m=>m.RoutePlans).ToArray();Boundary(clock,1080);yield return null;
            Check("18:00 during A dialogue caches evening destination without drift",movers.Select((m,i)=>m.CurrentPeriod==2 && m.RoutePlans==plans[i]+1).All(b=>b) && movers[2].State==NpcMotionState.Talking && Vector2.Distance(held,Position(movers[2]))<.005f);
            foreach(var _ in Tap(Key.Tab))yield return null;ParkPlayer();foreach(var _ in Arrive("evening"))yield return null;
            foreach(var _ in CaptureNear("Assets/Docs/Step11/NPC_Evening_Play.png",new Vector2(58.5f,24)))yield return null;
            plans=movers.Select(m=>m.RoutePlans).ToArray();int day=clock.Day;Boundary(clock,1440);yield return null;
            Check("00:00 stays same evening/game day; no new BFS and gift cap stays used",clock.Hour==0 && clock.Day==day && movers.Select((m,i)=>m.CurrentPeriod==2 && m.RoutePlans==plans[i]).All(b=>b) && movers[0].npc.GiftedToday);
            foreach(var _ in CatchNpc(0))yield return null;
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;
            Check("02:00 auto-day closes bound dialogue, resets home and plans morning exactly once",clock.Day==day+1 && clock.Hour==6 && !talk.IsOpen && talk.Current==null &&
                movers.Select((m,i)=>m.CurrentPeriod==0 && m.RoutePlans==plans[i]+1 && Vector2.Distance(Position(m),m.grid.GetCellCenterWorld(m.homeCell))<.005f).All(b=>b) && movers[0].npc.Friendship==10 && movers.All(m=>!m.npc.GiftedToday));
            ParkPlayer();foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;foreach(var _ in Arrive("new-day morning"))yield return null;
            Check("All16 person/direction combinations use multiple actual walk sprites",Enumerable.Range(0,4).All(p=>Enumerable.Range(0,4).All(d=>samples[p,d].Count>=2)) && trajectorySafe && sortingSafe);
            foreach(var _ in CatchNpc(0))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("New day accepts second actual gift, cumulative relationship becomes20",BagCount(stone)==1 && movers[0].npc.Friendship==20 && movers[0].npc.GiftedToday && !talk.giftButton.interactable);
            foreach(var _ in Tap(Key.Escape))yield return null;
            // Mover lifecycle does not toggle the independent relationship component.
            plans=movers.Select(m=>m.RoutePlans).ToArray();movers[0].enabled=false;Boundary(clock,720);movers[0].enabled=true;yield return null;
            Check("Re-enabling mover picks current period once, without resetting relationship/daily gift",movers[0].CurrentPeriod==1 && movers[0].RoutePlans==plans[0]+1 && movers[0].npc.Friendship==20 && movers[0].npc.GiftedToday);
            // Normal farmhouse E is a second entry into the same DayChanged movement reset.
            foreach(var _ in FaceAt(new Vector2(26,63.6f),Key.W))yield return null;day=clock.Day;plans=movers.Select(m=>m.RoutePlans).ToArray();
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            Check("Real farmhouse E uses same new-day morning route and daily reset",clock.Day==day+1 && movers.Select((m,i)=>m.CurrentPeriod==0 && m.RoutePlans==plans[i]+1).All(b=>b) && movers[0].npc.Friendship==20 && movers.All(m=>!m.npc.GiftedToday) && !fade.IsTransitioning);
            ParkPlayer();foreach(var _ in Arrive("post-sleep morning"))yield return null;
            Check("All natural trajectories stayed on valid terrain/solids; no periodic BFS spam",trajectorySafe && sortingSafe && movers.All(m=>m.RoutePlans<=8));
            // Explicit failure fixture uses a blocked existing building cell; no automatic retries.
            observe=false;var saved=movers[0].schedule.ToArray();movers[0].enabled=false;var invalid=saved.ToArray();var blocked=invalid[0];blocked.targetCell=new Vector3Int(75,26);invalid[0]=blocked;movers[0].schedule=invalid;
            int warnings=0;Application.LogCallback warning=(message,stack,type)=>{if(type==LogType.Warning && message.Contains("Grandpa cannot reach schedule cell"))warnings++;};Application.logMessageReceived+=warning;
            movers[0].enabled=true;held=Position(movers[0]);int count=movers[0].RoutePlans;foreach(var _ in Wait(.5f))yield return null;
            Check("Unreachable goal stays Idle and reports exactly once without teleport/retries",movers[0].State==NpcMotionState.Idle && Vector2.Distance(held,Position(movers[0]))<.005f && movers[0].RoutePlans==count && warnings==1);
            Application.logMessageReceived-=warning;movers[0].enabled=false;movers[0].schedule=saved;movers[0].enabled=true;
            // Physical sweep/player case: a short clear fixture segment, with public config preserved afterwards.
            movers[0].enabled=false;var one=saved.ToArray();var entry=one[0];entry.targetCell=new Vector3Int(66,21);one[0]=entry;movers[0].schedule=one;Body(movers[0]).position=new Vector2(63.5f,21.5f);PlayerAt(new Vector2(65,21.5f));movers[0].enabled=true;
            var playerBody=bag.GetComponent<Rigidbody2D>();Vector2 playerBefore=playerBody.position;foreach(var _ in Wait(1.2f))yield return null;held=Position(movers[0]);count=movers[0].RoutePlans;
            Check("Actual collider sweep waits for player without pushing or dynamic replan",movers[0].State==NpcMotionState.Idle && held.x<64.5f && Vector2.Distance(playerBefore,playerBody.position)<.08f && movers[0].RoutePlans==count);
            ParkPlayer();foreach(var _ in Wait(1.2f))yield return null;
            Check("Player leaves and NPC resumes same cached route to goal",Vector2.Distance(Position(movers[0]),new Vector2(66.5f,21.5f))<.03f && movers[0].RoutePlans==count);
            movers[0].enabled=false;movers[0].schedule=saved;movers[0].enabled=true;
            // Compact regression: leave movers live while original shops/chests/UI operate.
            bag.Clear();foreach(var _ in FaceAt(new Vector2(73.5f,23.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            var shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;
            Check("Original fish-shop E/real Buy is reachable with mobile NPCs",ui.shopUI.IsOpen && !talk.IsOpen && wallet.Coins==280 && BagCount(seed)==1);
            Boundary(clock,720);var walkingBefore=movers.Select(Position).ToArray();foreach(var _ in Wait(.4f))yield return null;
            Check("Unrelated Shop UI does not globally pause walking NPCs",ui.shopUI.IsOpen && movers.Select((m,i)=>Vector2.Distance(Position(m),walkingBefore[i])>.1f).Any(b=>b));
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(69,23.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Original beach chest E remains reachable",ui.storageUI.IsOpen && ui.storageUI.Current.chestId=="chest_beach" && !talk.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(23,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Original farm chest E remains reachable",ui.storageUI.IsOpen && ui.storageUI.Current.chestId=="chest_farm" && !talk.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;bag.Clear();bag.AddItem(Step10Setup.Item("wood"),3);foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;
            Check("Original workbench E and actual Craft remain usable",ui.craftingUI.IsOpen && BagCount(Step10Setup.Item("plank"))==1 && !talk.IsOpen);
            foreach(var _ in ResetAt(new Vector2(36,58.9f)))yield return null;foreach(var _ in FaceAt(new Vector2(36,58.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            var prompt=ui.GetComponent<InteractionUI>();Check("No-profile farm sign keeps original timed E prompt",prompt.panel.activeSelf && prompt.message.text.Contains("Please keep turnips") && !talk.IsOpen);
            foreach(var _ in Wait(4.2f))yield return null;Check("Old sign still auto-closes",!prompt.panel.activeSelf);
            foreach(var _ in ResetAt(new Vector2(20,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in Hit(4))yield return null;
            foreach(var _ in FaceAt(new Vector2(22,56.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in Hit(3))yield return null;
            Check("Original tree/ore tools and physical drops still supply materials",BagCount(Step10Setup.Item("wood"))>=4 && BagCount(Step10Setup.Item("ore"))>=1 && !talk.IsOpen);
            foreach(var _ in ResetAt(new Vector2(40.5f,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var cell=new Vector3Int(40,64,0);field.TryGetCell(cell,out var crop);Check("Original Hoe/plant/Can restores wet crop with mobile NPCs",crop.tilled && crop.watered && crop.crop==field.crops[0]);
            fade.enabled=false;clock.AdvanceToNextDay();fade.enabled=true;field.TryGetCell(cell,out crop);Check("One shared DayChanged grows crop once and preserves relationship",crop.growthDays==1 && !crop.watered && movers[0].npc.Friendship==20 && movers.All(m=>m.CurrentPeriod==0));
            File.AppendAllText(Report,"\n移动由真实Kinematic Rigidbody2D/FixedUpdate/Collider.Cast执行，轨迹随物理时间变化采样检查地形与实体，Sprite按真实Renderer采样。早/午/晚及午夜边界用Editor设置前一tick后调用正常AdvanceTime，时间暂停仅是观察夹具，NPC仍正常更新。实际E捕获移动对象、话题/送礼/关闭、农舍睡觉、箱子/商店/合成/工具/农田回归均为合成Keyboard/Mouse经过Input System与uGUI；精确站位由Editor准备。无路/玩家阻挡两项明确使用临时运行配置，结束恢复；故意无路产生一条预期Warning。没有运行旧步骤完整验收。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;var spawn=new[]{new Vector2(57,24),new Vector2(69,22),new Vector2(63,20),new Vector2(79,17)};var clock=movers[0].clock;var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            clock.IsPaused=true;
            Check("Second Play restores original spawn positions/identities,0 relationship and morning plan",enteredPositions.Select((p,i)=>Vector2.Distance(p,spawn[i])<.12f).All(b=>b) && movers.All(m=>m.CurrentPeriod==0 && m.RoutePlans==1 && m.npc.Friendship==0 && !m.npc.GiftedToday) && !talk.IsOpen);
            Check("Second Play restores old empty bag/chests,300G,date/field/presets/resources",Empty() && bag.GetComponent<PlayerWallet>().Coins==300 && clock.Day==1 && clock.Season==Season.Spring && field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
            bag.AddItem(Step10Setup.Item("stone"),2);bag.SelectHotbar(0);bool moving=movers[0].State==NpcMotionState.Walking;
            foreach(var _ in CatchNpc(0))yield return null;
            Check("Followup real E catches moving NPC and correct portrait (playerFacing="+bag.GetComponent<PlayerMovement2D>().Facing+", state="+movers[0].State+")",moving && talk.IsOpen && talk.Current==movers[0].npc && talk.portrait.sprite==movers[0].npc.profile.portrait);
            foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;yield return null;
            int expected=NpcScheduleMover.Direction((Vector2)bag.transform.position-Position(movers[0]));
            Check("Followup topic and facing match actual relative position (actual="+movers[0].Facing+", expected="+expected+", sprite="+movers[0].GetComponent<SpriteRenderer>().sprite.name+")",talk.bodyText.text==movers[0].npc.profile.topics[0].response && FacesPlayer(movers[0]));
            var held=Position(movers[0]);foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Followup gift keeps NPC stopped and changes only selected item/relationship",BagCount(Step10Setup.Item("stone"))==1 && movers[0].npc.Friendship==10 && movers[0].npc.GiftedToday && Vector2.Distance(held,Position(movers[0]))<.005f);
            foreach(var _ in Tap(Key.Escape))yield return null;ParkPlayer();foreach(var _ in Wait(.3f))yield return null;
            Check("Followup closes and resumes same plan without resetting gift cap",movers[0].State==NpcMotionState.Walking && movers[0].RoutePlans==1 && movers[0].npc.Friendship==10 && movers[0].npc.GiftedToday);
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
