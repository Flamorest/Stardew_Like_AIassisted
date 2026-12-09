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
using UnityEngine.SceneManagement;

namespace FarmLab.Editor
{
    [InitializeOnLoad]
    public static class Step12PlayCheck
    {
        const string Running="FarmLab.Step12.Check", Pass="FarmLab.Step12.Pass", Failures="FarmLab.Step12.Failures";
        const string Report="Assets/Docs/Step12/PLAYMODE_VALIDATION.md";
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
        static Step12PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 12 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            SessionState.SetBool("FarmLab.Step12.Night",false);
            Step12Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 12 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 12 night and stack-drop followup")]
        public static void RunNightFollowup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play first.");
            Step12Validation.Run();
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,2);SessionState.SetInt(Failures,0);SessionState.SetBool("FarmLab.Step12.Night",true);
            File.AppendAllText(Report,"\n夜色/整组丢弃定向复测（新一轮Play，原核心往返结果见前文）：\n");EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step12CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step12CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetBool("FarmLab.Step12.Night",false) ? Night() : SessionState.GetInt(Pass,0)==0 ? Exercise() : Restart();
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
                    Debug.Log("STEP12_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>480) { Check("Acceptance completed before timeout",false); Finish(); return; }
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
            float deadline=Time.time+8;
            walking=true; var body=bag.GetComponent<Rigidbody2D>();
            while(Vector2.Distance(body.position,target)>.14f)
            {
                if(Time.time>deadline)throw new InvalidOperationException("Walk blocked at "+body.position+" towards "+target);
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
            Canvas.ForceUpdateCanvases();var p=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));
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



        static InteriorTransition transition=>UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
        static GameTime clock=>UnityEngine.Object.FindFirstObjectByType<GameTime>();
        static void PlayerAt(Vector2 p)
        {var body=bag.GetComponent<Rigidbody2D>();body.linearVelocity=Vector2.zero;body.position=p;bag.transform.position=p;Physics2D.SyncTransforms();}
        static IEnumerable<int> Go(Vector2 target)
        {
            var path=Step12Validation.Route(transition.CurrentRoom,bag.transform.position,target);
            if(path.Count==0 && Vector2Int.FloorToInt(bag.transform.position)!=Vector2Int.FloorToInt(target))throw new InvalidOperationException("No route to "+target);
            foreach(var point in path)foreach(var _ in WalkTo(point))yield return 0;
            foreach(var _ in WalkTo(target))yield return 0;
        }
        static IEnumerable<int> DoorOutside(int i)
        {
            foreach(var _ in Tap(Key.W))yield return 0;
            PlayerAt(Step12Setup.Approaches[i]+Vector2.up*.4f);yield return 0;
            var p=(Vector2)bag.transform.position;int facing=bag.GetComponent<PlayerMovement2D>().Facing;var previousDay=clock.Day;
            foreach(var _ in Tap(Key.E))yield return 0;
            float until=Time.time+15;while(transition.IsTransitioning && Time.time<until)yield return 0;
            Check("Real E enters "+Step12Setup.Rooms[i]+" additively without changing date",transition.CurrentRoom!=null && transition.CurrentRoom.gameObject.scene.name==Step12Setup.Rooms[i] && clock.Day==previousDay && SceneManager.GetSceneByPath(Step12Setup.Game).isLoaded && SceneManager.sceneCount==2);
            if(transition.CurrentRoom==null)throw new InvalidOperationException("Door failed "+i);
            expectedReturn=p;expectedFacing=facing;yield return 0;
        }
        static Vector2 expectedReturn;static int expectedFacing;
        static IEnumerable<int> Exit()
        {
            var room=transition.CurrentRoom;
            foreach(var _ in Go(new Vector2(room.entry.position.x,1.8f)))yield return 0;
            foreach(var _ in Tap(Key.S))yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
            float until=Time.time+15;while(transition.IsTransitioning && Time.time<until)yield return 0;
            Check("Real E exit unloads room, restores saved position/facing/camera/input",transition.CurrentRoom==null && SceneManager.sceneCount==1 && Vector2.Distance(bag.transform.position,expectedReturn)<.02f && bag.GetComponent<PlayerMovement2D>().Facing==expectedFacing && transition.cameraFollow.mapBounds==new Rect(0,0,96,80) && transition.blockedInputs.All(b=>b.enabled) && !bag.GetComponent<PlayerMovement2D>().ActionLocked);
            yield return 0;
        }
        static IEnumerable<int> Photo(string name)
        {yield return 0;yield return 0;ScreenCapture.CaptureScreenshot("Assets/Docs/Step12/"+name+".png");yield return 0;}
        static IEnumerator Exercise()
        {
            clock.IsPaused=true;var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var wallet=bag.GetComponent<PlayerWallet>();var shop=ui.shopUI;
            var npcs=UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).OrderBy(n=>n.npc.profile.id).ToArray();
            var chests=UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).OrderBy(c=>c.chestId).ToArray();
            int canvasCount=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length;
            var playerId=bag.GetInstanceID();var slots=bag.Slots;var fieldId=field.GetInstanceID();var timeId=clock.GetInstanceID();var npcIds=npcs.Select(n=>n.GetInstanceID()).ToArray();
            var wood=Step09Setup.Item("wood");var stone=Step09Setup.Item("stone");var seed=Step09Setup.Item("parsnip_seed");
            Check("Initial original world: 300G, empty bag, four active schedule movers, no room",wallet.Coins==300 && Empty() && npcs.Length==4 && transition.CurrentRoom==null && SceneManager.sceneCount==1);
            bag.AddItem(wood,12);bag.AddItem(seed,6);bag.AddItem(stone,8);bag.SelectHotbar(2);
            foreach(var npc in npcs)Check("API fixture gift prepares original identity "+npc.npc.profile.id,npc.npc.TryGiveGift(out _));
            var friendships=npcs.Select(n=>n.npc.Friendship).ToArray();var crop=field.crops.First(c=>c.seedItem==seed);var cell=new Vector3Int(38,62);
            Check("API fixture planted/watered original field",field.Till(cell) && field.TryPlant(cell,crop) && field.Water(cell));
            chests[0].Slots.AddItem(wood,9);chests[1].Slots.AddItem(stone,7);var chestSnapshots=chests.Select(c=>Snapshot(c.Slots)).ToArray();
            spawner.Spawn(wood,7,new Vector3(30,61,0));var outdoorDrops=World().Select(w=>w.GetInstanceID()).ToArray();
            var resource=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>r.stumpSprite!=null);resource.OnToolHit(resource.acceptedTool);int hp=resource.RemainingHits;
            bag.SelectHotbar(0);var snapshot=Snapshot(slots);
            int dayEvents=0,hourEvents=0;clock.DayChanged+=()=>dayEvents++;clock.HourChanged+=()=>hourEvents++;
            foreach(var _ in DoorOutside(0))yield return null;
            Check("First entrance retains same bag/slots/date/chests/field/drops/NPC gifts",bag.GetInstanceID()==playerId && ReferenceEquals(slots,bag.Slots) && Snapshot(slots)==snapshot && chests.Select(c=>Snapshot(c.Slots)).SequenceEqual(chestSnapshots) && outdoorDrops.All(id=>World().Any(w=>w.GetInstanceID()==id)) && npcs.All(n=>n.npc.GiftedToday) && dayEvents==0);
            foreach(var _ in Photo("Farmhouse_Interior_Play"))yield return null;
            foreach(var _ in Tap(Key.I))yield return null;Check("Indoor I opens original backpack",ui.IsOpen);foreach(var _ in Tap(Key.Tab))yield return null;Check("Indoor Tab closes backpack",!ui.IsOpen);
            foreach(var _ in Go(new Vector2(164,2)))yield return null;foreach(var _ in Tap(Key.G))yield return null;
            var dropped=World().FirstOrDefault(w=>w.Item==wood && w.transform.position.x>150);
            Check("Real indoor G removes one and creates owner-locked drop in persistent Game scene",BagCount(wood)==11 && dropped!=null && dropped.Count==1 && dropped.gameObject.scene.path==Step12Setup.Game);
            foreach(var _ in Exit())yield return null;Check("Indoor drop survives room unload",dropped!=null && dropped.Count==1);
            foreach(var _ in DoorOutside(0))yield return null;foreach(var _ in Go(new Vector2(164,2)))yield return null;
            foreach(var _ in Wait(.3f))yield return null;Check("Re-enter and walk back picks up original indoor drop",BagCount(wood)==12 && (dropped==null || dropped.Count==0));
            foreach(var _ in Go(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;
            foreach(var _ in Photo("Interior_Bed_Sleep_Play"))yield return null;
            int day=clock.Day;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            field.TryGetCell(cell,out var grown);
            Check("Real bedside E advances original day exactly once and grows watered field",clock.Day==day+1 && dayEvents==1 && grown.growthDays==1 && !grown.watered && grown.crop==crop && transition.CurrentRoom!=null);
            Check("Indoor sleep retains friendships and clears only daily gift caps",npcs.Select(n=>n.npc.Friendship).SequenceEqual(friendships) && npcs.All(n=>!n.npc.GiftedToday));
            foreach(var _ in Exit())yield return null;
            foreach(var _ in DoorOutside(1))yield return null;Check("Shop exterior E enters without opening old trade window",!shop.IsOpen);
            foreach(var _ in Go(new Vector2(235,6.5f)))yield return null;foreach(var _ in Photo("BeachShop_Interior_Play"))yield return null;
            var plans=npcs.Select(n=>n.RoutePlans).ToArray();Step05Validation.SetState(clock,1,Season.Spring,clock.Day,710);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;yield return null;
            Check("Indoor noon event reaches all four outdoor schedule movers exactly once",npcs.All(n=>n.CurrentPeriod==1) && npcs.Select((n,i)=>n.RoutePlans==plans[i]+1).All(v=>v) && hourEvents==1 && dayEvents==1);
            foreach(var _ in Go(new Vector2(235,9.3f)))yield return null;foreach(var _ in Tap(Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Real counter E keeps original ShopUI open against indoor anchor",shop.IsOpen && shop.Current==transition.originalShop && shop.InteractionAnchor==transition.CurrentRoom.actions[0].transform && Vector2.Distance(bag.transform.position,shop.InteractionAnchor.position)<3.5f);
            int before=wallet.Coins,owned=BagCount(seed);foreach(var _ in ClickButton(shop.tradeOne))yield return null;
            Check("Real indoor BUY x1 click uses original 20G transaction",wallet.Coins==before-20 && BagCount(seed)==owned+1);
            foreach(var _ in ClickButton(shop.sellTab))yield return null;before=wallet.Coins;owned=BagCount(wood);foreach(var _ in ClickButton(shop.tradeOne))yield return null;
            Check("Real indoor SELL x1 click uses original wood2G transaction",wallet.Coins==before+2 && BagCount(wood)==owned-1);
            foreach(var _ in Photo("Interior_Shop_Trade_Play"))yield return null;
            foreach(var _ in Tap(Key.Escape))yield return null;Check("Indoor shop Esc closes original panels",!shop.IsOpen && !ui.IsOpen);
            foreach(var _ in Tap(Key.E))yield return null;Check("Counter can reopen",shop.IsOpen);
            foreach(var _ in Go(new Vector2(235,6)))yield return null;Check("Shop closes beyond3.5 from counter",!shop.IsOpen);
            foreach(var _ in Exit())yield return null;
            field.Water(cell);
            foreach(var _ in DoorOutside(2))yield return null;foreach(var _ in Photo("BeachFamily_Living_Play"))yield return null;
            var goals=new[]{new Vector2(311.5f,6.5f),new Vector2(310.5f,10.5f),new Vector2(290.5f,7.5f),new Vector2(291.5f,14.5f),new Vector2(308.5f,14.5f),new Vector2(302.5f,9.5f)};
            foreach(var goal in goals){foreach(var _ in Go(goal))yield return null;Check("Real WASD route reaches family area "+goal,Vector2.Distance(bag.transform.position,goal)<.2f);}
            foreach(var _ in Photo("BeachFamily_Interior_Play"))yield return null;
            Check("Furniture and player use original foot sorting",transition.CurrentRoom.transform.Find("Furniture").GetComponentsInChildren<SpriteRenderer>().All(r=>r.sortingOrder==FootSorting.Order(r.transform.position.y)) && bag.GetComponent<SpriteRenderer>().sortingOrder==FootSorting.Order(bag.transform.position.y));
            int beforeWall=0;var old=(Vector2)bag.transform.position;foreach(var _ in Go(new Vector2(302.5f,13.5f)))yield return null;
            old=bag.transform.position;foreach(var _ in Hold(Key.A,10))yield return null;beforeWall=(int)bag.transform.position.x;
            Check("Real movement cannot cross solid bedroom partition",beforeWall>=302); // wall x301..302
            Step05Validation.SetState(clock,1,Season.Spring,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;field.TryGetCell(cell,out grown);
            Check("Indoor02:00 advances date/field once, original subscriptions remain active",dayEvents==2 && grown.growthDays==2 && npcs.All(n=>n.CurrentPeriod==0) && npcs.Select(n=>n.npc.Friendship).SequenceEqual(friendships));
            foreach(var _ in Exit())yield return null;
            snapshot=Snapshot(slots);int coins=wallet.Coins;
            for(int i=0;i<3;i++){foreach(var _ in DoorOutside(i))yield return null;foreach(var _ in Exit())yield return null;}
            Check("Repeated3-room roundtrips preserve unique runtime instances and all state",bag.GetInstanceID()==playerId && ReferenceEquals(slots,bag.Slots) && field.GetInstanceID()==fieldId && clock.GetInstanceID()==timeId && npcs.Select(n=>n.GetInstanceID()).SequenceEqual(npcIds) && Snapshot(slots)==snapshot && wallet.Coins==coins && chests.Select(c=>Snapshot(c.Slots)).SequenceEqual(chestSnapshots) && outdoorDrops.All(id=>World().Any(w=>w.GetInstanceID()==id)) && resource.RemainingHits==hp && dayEvents==2);
            Check("No extra camera/UI/clock/wallet/player/EventSystem; original night Canvas retained",UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==canvasCount && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length==1 && SceneManager.sceneCount==1);
            // Compact real-input regression of old world interfaces after the roundtrips.
            foreach(var _ in FaceAt(new Vector2(23,62.8f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Outdoor farm storage E preserved",ui.storageUI.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in FaceAt(new Vector2(69,23.8f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Outdoor beach storage E preserved",ui.storageUI.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Outdoor workbench E preserved",ui.craftingUI.IsOpen);foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;Check("Original craft API/UI consumes wood and adds plank",BagCount(Step09Setup.Item("plank"))==1);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Tap(Key.W))yield return null;PlayerAt((Vector2)npcs[0].transform.position+Vector2.down*1.1f);yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Outdoor original NPC real E dialogue preserved",ui.IsDialogueOpen && ui.dialogueUI.Current==npcs[0].npc);foreach(var _ in ClickButton(ui.dialogueUI.giftButton))yield return null;Check("Outdoor gift still commits original selected wood and daily cap",npcs[0].npc.GiftedToday);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Tap(Key.F7))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>Vector2.Distance(r.transform.position,new Vector2(24,57))<.1f);
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;
            for(int i=0;i<2;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Outdoor real pickaxe action still breaks original stone",rock==null || rock.Stage==ResourceStage.Removed);
            foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;
            foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;var otherCell=new Vector3Int(39,62);field.TryGetCell(otherCell,out var fresh);
            Check("Outdoor real hoe still tills original grid",fresh.tilled);
            foreach(var _ in Tap(Key.F9))yield return null;int seedSlot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==seed);foreach(var _ in Tap((Key)((int)Key.Digit1+seedSlot)))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;field.TryGetCell(otherCell,out fresh);
            Check("Outdoor real seed/Can still plant and water",fresh.crop!=null && fresh.watered);
            File.AppendAllText(Report,"\nFixture: 物品/两箱/种田/四人初次送礼及11:50/01:50时间由API准备；户外门辅助站位，E、所有室内路线、床、柜台/买卖/背包/丢弃/拾取/箱/工作台/对话均真实输入。截图为本次Game View。Windows Build、人工多分辨率、长期手动：NOT TESTED。\n");
        }
        static IEnumerator Restart()
        {
            clock.IsPaused=true;yield return null;
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            Check("Second Play restores original outdoor spawn and no loaded interior",Vector2.Distance(bag.transform.position,new Vector2(31,63))<.01f && transition.CurrentRoom==null && SceneManager.sceneCount==1 && transition.cameraFollow.mapBounds==new Rect(0,0,96,80));
            Check("Second Play restores empty bag/chests,300G,Spring1,field,resources and NPC gifts",Empty() && bag.GetComponent<PlayerWallet>().Coins==300 && clock.Day==1 && clock.Hour==6 && field.soilTilemap.GetUsedTilesCount()==0 && UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)) && UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).All(n=>n.npc.Friendship==0 && !n.npc.GiftedToday) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.RemainingHits==r.maxHits) && World().Length==3);
        }
        static IEnumerator Night()
        {
            clock.IsPaused=true;
            foreach(var _ in DoorOutside(0))yield return null;foreach(var _ in Photo("Farmhouse_Interior_Play"))yield return null;
            foreach(var _ in Go(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;foreach(var _ in Photo("Interior_Bed_Sleep_Play"))yield return null;
            int beforeDay=clock.Day;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            Check("Final furnished farmhouse: real walk and E sleep with separate bedside cabinet",clock.Day==beforeDay+1 && transition.CurrentRoom.transform.Find("Furniture/BedsideCabinet")!=null);
            foreach(var _ in Exit())yield return null;
            var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();var outdoorColor=transition.cameraFollow.GetComponent<Camera>().backgroundColor;
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1190);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;
            Color night=tint.shade.color;var wood=Step09Setup.Item("wood");bag.AddItem(wood,4);bag.SelectHotbar(3);
            foreach(var _ in DoorOutside(0))yield return null;
            Check("Night entry retains same night tint/HUD/time and selected hotbar",tint.shade.color==night && night.a==tint.nightColor.a && clock.Hour==20 && bag.SelectedHotbar==3 && Time.timeScale==1 && !transition.inventoryUI.IsOpen);
            bag.SelectHotbar(0);foreach(var _ in Go(new Vector2(164,2)))yield return null;
            foreach(var _ in Tap(Key.G,true))yield return null;var drop=World().FirstOrDefault(w=>w.Item==wood && w.transform.position.x>150);
            Check("Real indoor Shift+G drops whole selected4 stack with no loss",BagCount(wood)==0 && drop!=null && drop.Count==4 && drop.gameObject.scene.path==Step12Setup.Game);
            foreach(var _ in Go(new Vector2(168,3)))yield return null;foreach(var _ in Go(new Vector2(164,2)))yield return null;foreach(var _ in Wait(.3f))yield return null;
            Check("Real indoor owner lock permits whole-stack pickup only after leaving/returning",BagCount(wood)==4 && (drop==null || drop.Count==0));
            foreach(var _ in Photo("Farmhouse_Night_Play"))yield return null;
            foreach(var _ in Exit())yield return null;
            Check("Night exit restores original camera background and current-time tint",transition.cameraFollow.GetComponent<Camera>().backgroundColor==outdoorColor && tint.shade.color==night && clock.Hour==20 && bag.SelectedHotbar==0);
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0?1:3);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
