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
    public static class Step13PlayCheck
    {
        const string Running="FarmLab.Step13.Check", Pass="FarmLab.Step13.Pass", Failures="FarmLab.Step13.Failures";
        const string Report="Assets/Docs/Step13/PLAYMODE_VALIDATION.md";
        const string DataReport="Assets/Docs/Step13/VALIDATION.md";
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
        static Step13PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 13 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            SessionState.SetBool("FarmLab.Step13.ApiOnly",false);
            Step13Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 13 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 13 parallel quest API followup")]
        public static void RunApiFollowup()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step13Setup.ScenePath);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,0);SessionState.SetInt(Failures,0);SessionState.SetBool("FarmLab.Step13.ApiOnly",true);EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step13CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step13CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetInt(Pass,0)==0 ? Api() : SessionState.GetInt(Pass,0)==1 ? Exercise() : Restart();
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
                if (SessionState.GetInt(Pass,0)==1 || SessionState.GetInt(Pass,0)==2)
                {
                    EditorApplication.delayCall+=()=>EditorApplication.isPlaying=true;
                }
                else
                {
                    SessionState.SetBool(Running,false); AssetDatabase.Refresh();
                    Debug.Log("STEP13_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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
            File.AppendAllText(SessionState.GetInt(Pass,0)==0 ? DataReport : Report,"- "+(passed ? "PASS" : "FAIL")+": "+label+" (frame "+Time.frameCount+")\n");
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
            var position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)slot.transform).TransformPoint(((RectTransform)slot.transform).rect.center));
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



        static QuestJournal journal=>bag.GetComponent<QuestJournal>();
        static NpcDialogueUI talk=>ui.dialogueUI;
        static GameTime clock=>UnityEngine.Object.FindFirstObjectByType<GameTime>();
        static NpcInteractable Npc(int i)=>journal.givers[i];
        static ItemDefinition Item(string id)=>Step09Setup.Item(id);
        static void PlayerAt(Vector2 p){var body=bag.GetComponent<Rigidbody2D>();body.position=p;body.linearVelocity=Vector2.zero;bag.transform.position=p;Physics2D.SyncTransforms();}
        static void AtomicTurnIn(int i)
        {
            var q=journal.definitions[i];var npc=Npc(i);int oldCoins=journal.wallet.Coins;var friends=journal.givers.Select(n=>n.Friendship).ToArray();var costs=q.requiredItems.Select(c=>BagCount(c.item)-c.count).ToArray();
            int b=0,w=0,f=0,j=0;bool atomic=true,reentryRejected=true;
            Action view=()=>{atomic &= journal.GetState(q.id)==QuestState.Completed && journal.wallet.Coins==oldCoins+q.rewardCoins && journal.givers.Select((n,x)=>n.Friendship==(x==i?Mathf.Min(100,friends[x]+q.rewardFriendship):friends[x])).All(v=>v) && q.requiredItems.Select((c,x)=>BagCount(c.item)==costs[x]).All(v=>v);};
            Action bagEvent=()=>{b++;view();};Action walletEvent=()=>{w++;view();reentryRejected &= !journal.TryTurnIn(q.id,npc,out _);};Action friendEvent=()=>{f++;view();};Action questEvent=()=>{j++;view();};
            bag.OnChanged+=bagEvent;journal.wallet.CoinsChanged+=walletEvent;npc.FriendshipChanged+=friendEvent;journal.Changed+=questEvent;
            bool success=journal.TryTurnIn(q.id,npc,out _);
            Check("API atomic "+q.id+": exact material/reward/state, final observer views and event counts",success && atomic && reentryRejected && b==(q.objectiveKind==QuestObjectiveKind.DeliverItems?1:0) && w==1 && f==(q.rewardFriendship>0 && friends[i]<100?1:0) && j==1);
            Check("API duplicate submission changes nothing and emits no events: "+q.id,!journal.TryTurnIn(q.id,npc,out _) && b==(q.objectiveKind==QuestObjectiveKind.DeliverItems?1:0) && w==1 && j==1);
            bag.OnChanged-=bagEvent;journal.wallet.CoinsChanged-=walletEvent;npc.FriendshipChanged-=friendEvent;journal.Changed-=questEvent;
        }
        static IEnumerator Api()
        {
            clock.IsPaused=true;File.AppendAllText(DataReport,"\n## Play内运行的API数据边界（不是玩家输入）\n\n");
            int changes=0;journal.Changed+=()=>changes++;
            Check("API starts four NotStarted states and no exploration history",journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted && !journal.HasVisited(q.id)));
            journal.VisitArea("farm_forest");Check("API pre-accept area visit is ignored",!journal.HasVisited("forest_trip") && changes==0);
            Check("API wrong original NPC cannot accept/turn in another giver quest",!journal.TryAccept("repair_pier",Npc(1),out _) && !journal.TryTurnIn("repair_pier",Npc(1),out _) && changes==0);
            Check("API accept once, independent other quests",journal.TryAccept("repair_pier",Npc(0),out _) && !journal.TryAccept("repair_pier",Npc(0),out _) && changes==1 && journal.definitions.Skip(1).All(q=>journal.GetState(q.id)==QuestState.NotStarted));
            bool accepted=true;for(int n=1;n<4;n++)accepted &= journal.TryAccept(journal.definitions[n].id,Npc(n),out _);
            Check("API all4 quests can be simultaneously Active without awarding anything",accepted && journal.definitions.All(q=>journal.GetState(q.id)==QuestState.Active) && journal.wallet.Coins==300);
            var chest=UnityEngine.Object.FindFirstObjectByType<StorageChest>();chest.Slots.AddItem(Item("wood"),10);chest.Slots.AddItem(Item("stone"),5);
            Check("API chest-only materials cannot turn in",!journal.CanTurnIn("repair_pier",Npc(0),out _) && !journal.TryTurnIn("repair_pier",Npc(0),out _) && Empty() && chest.Slots.GetSlot(0).Count==10);
            bag.AddItem(Item("wood"),10);string before=Snapshot(bag.Slots);int coins=journal.wallet.Coins;int notifications=0;Action notified=()=>notifications++;bag.OnChanged+=notified;journal.wallet.CoinsChanged+=notified;journal.Changed+=notified;Npc(0).FriendshipChanged+=notified;
            Check("API insufficient second material preserves bag/coins/state with no events",!journal.TryTurnIn("repair_pier",Npc(0),out _) && Snapshot(bag.Slots)==before && journal.wallet.Coins==coins && notifications==0 && journal.GetState("repair_pier")==QuestState.Active);
            bag.OnChanged-=notified;journal.wallet.CoinsChanged-=notified;journal.Changed-=notified;Npc(0).FriendshipChanged-=notified;
            bag.AddItem(Item("stone"),5);Check("API real inventory is currently ready",journal.CanTurnIn("repair_pier",Npc(0),out _));
            var shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();shop.Sell(Item("wood"),1);
            Check("API selling one material immediately removes eligibility",BagCount(Item("wood"))==9 && !journal.CanTurnIn("repair_pier",Npc(0),out _));
            bag.AddItem(Item("wood"),1);bag.SelectHotbar(0);bag.GetComponent<PlayerDropInput>().DropSelected(false);
            Check("API original drop removes eligibility without consuming quest",BagCount(Item("wood"))==9 && !journal.CanTurnIn("repair_pier",Npc(0),out _) && journal.GetState("repair_pier")==QuestState.Active);
            bag.Clear();bag.AddItem(Item("wood"),6);bag.Transfer(0,5,true);bag.AddItem(Item("wood"),4);bag.AddItem(Item("stone"),5);bag.Transfer(1,6,true);
            Check("API fixture materials really span multiple slots",Enumerable.Range(0,24).Count(s=>bag.GetSlot(s).Item==Item("wood"))==2 && Enumerable.Range(0,24).Count(s=>bag.GetSlot(s).Item==Item("stone"))==2 && BagCount(Item("wood"))==10 && BagCount(Item("stone"))==5);
            journal.wallet.TryChangeCoins((long)int.MaxValue-50-journal.wallet.Coins);before=Snapshot(bag.Slots);notifications=0;bag.OnChanged+=notified;journal.wallet.CoinsChanged+=notified;journal.Changed+=notified;
            Check("API reward overflow leaves materials/wallet/state unchanged and no events",!journal.CanTurnIn("repair_pier",Npc(0),out _) && !journal.TryTurnIn("repair_pier",Npc(0),out _) && journal.wallet.Coins==int.MaxValue-50 && Snapshot(bag.Slots)==before && notifications==0 && journal.GetState("repair_pier")==QuestState.Active);
            bag.OnChanged-=notified;journal.wallet.CoinsChanged-=notified;journal.Changed-=notified;journal.wallet.TryChangeCoins(300L-journal.wallet.Coins);AtomicTurnIn(0);
            journal.TryAccept("family_dinner",Npc(1),out _);bag.AddItem(Item("parsnip"),3);AtomicTurnIn(1);
            Check("API Grandma task friendship reward keeps daily gift available",Npc(1).Friendship==10 && !Npc(1).GiftedToday);bag.AddItem(Item("parsnip"),1);bag.SelectHotbar(0);
            Check("API original gift still independently consumes one and daily cap",Npc(1).TryGiveGift(out _) && Npc(1).GiftedToday && Npc(1).Friendship==20 && BagCount(Item("parsnip"))==0);
            journal.TryAccept("little_crafter",Npc(3),out _);bag.AddItem(Item("rope"),2);AtomicTurnIn(3);Check("API only B gets10 friendship and remains gift eligible",Npc(3).Friendship==10 && !Npc(3).GiftedToday && Npc(0).Friendship==0 && Npc(2).Friendship==0);
            journal.TryAccept("forest_trip",Npc(2),out _);changes=0;journal.VisitArea("not_the_forest");Check("API acceptance does not inherit earlier visit and wrong region ignored",!journal.HasVisited("forest_trip") && changes==0);
            coins=journal.wallet.Coins;journal.VisitArea("farm_forest");journal.VisitArea("farm_forest");Check("API post-accept visit records once and never auto-rewards",journal.HasVisited("forest_trip") && journal.GetState("forest_trip")==QuestState.Active && changes==1 && journal.wallet.Coins==coins);AtomicTurnIn(2);
            int cb=0;Npc(1).ChangeFriendship(int.MaxValue);Npc(1).ChangeFriendship(10,()=>cb++);Check("API friendship clamp still executes paired commit at cap without consuming gift cap",Npc(1).Friendship==100 && cb==1 && Npc(1).GiftedToday);Npc(1).ChangeFriendship(int.MinValue);Check("API friendship accepts negative delta safely without int overflow",Npc(1).Friendship==0);
            var states=string.Join(",",journal.definitions.Select(q=>journal.GetState(q.id)));clock.AdvanceToNextDay();yield return null;
            Check("API ordinary day keeps all quest completion state",string.Join(",",journal.definitions.Select(q=>journal.GetState(q.id)))==states);
        }
        static IEnumerable<int> Catch(int i)
        {
            foreach(var _ in Tap(Key.W))yield return 0;PlayerAt((Vector2)Npc(i).GetComponent<Rigidbody2D>().position+Vector2.down*1.1f);yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
            Check("Real E opens original moving NPC: "+Npc(i).profile.id,talk.IsOpen && talk.Current==Npc(i));
            if(!talk.IsOpen)throw new InvalidOperationException("NPC catch failed "+i);
        }
        static IEnumerable<int> Hit(int times)
        {for(int i=0;i<times;i++){foreach(var _ in WorldClick())yield return 0;foreach(var _ in Wait(.36f))yield return 0;}}
        static IEnumerable<int> Photo(string name)
        {yield return 0;yield return 0;ScreenCapture.CaptureScreenshot("Assets/Docs/Step13/"+name+".png");yield return 0;}
        static string States()=>string.Join(",",journal.definitions.Select(q=>journal.GetState(q.id)));
        static IEnumerable<int> IndoorGo(Vector2 target)
        {
            var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();var path=Step12Validation.Route(t.CurrentRoom,bag.transform.position,target);
            if(path.Count==0 && Vector2Int.FloorToInt(bag.transform.position)!=Vector2Int.FloorToInt(target))throw new InvalidOperationException("No interior route");
            foreach(var p in path)foreach(var _ in WalkTo(p))yield return 0;foreach(var _ in WalkTo(target))yield return 0;
        }
        static IEnumerator Exercise()
        {
            clock.IsPaused=true;var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();int journalId=journal.GetInstanceID();
            Check("Fresh Play after API restores NotStarted quests,300G,empty bag and original NPC state",journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted && !journal.HasVisited(q.id)) && journal.wallet.Coins==300 && Empty() && journal.givers.All(n=>n.Friendship==0 && !n.GiftedToday));
            bag.AddItem(Item("stone"),1);bag.SelectHotbar(0);bool moving=Npc(0).GetComponent<NpcScheduleMover>().State==NpcMotionState.Walking;
            foreach(var _ in Catch(0))yield return null;foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;Check("Original moving Grandpa topics still work",moving && talk.bodyText.text==Npc(0).profile.topics[0].response);foreach(var _ in ClickButton(talk.backButton))yield return null;
            foreach(var _ in ClickButton(talk.giftButton))yield return null;Check("Original Grandpa gift remains independent",Npc(0).Friendship==10 && Npc(0).GiftedToday && Empty());
            foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real quest ACCEPT activates only repair_pier",journal.GetState("repair_pier")==QuestState.Active && journal.definitions.Skip(1).All(q=>journal.GetState(q.id)==QuestState.NotStarted));foreach(var _ in Photo("Quest_Accept_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;
            var tree=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>Vector2.Distance(r.transform.position,new Vector2(20,64))<.1f);int hp=tree.RemainingHits;var snapshot=Snapshot(bag.Slots);int drops=World().Length;
            foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Tap(Key.G))yield return null;foreach(var _ in Tap(Key.G,true))yield return null;
            Check("J modal blocks axe and G/ShiftG without touching items or resource",ui.IsQuestOpen && tree.RemainingHits==hp && Snapshot(bag.Slots)==snapshot && World().Length==drops && !bag.GetComponent<PlayerToolController>().IsActing);
            Check("Journal fits Game View and avoids original HUD/hotbar",Visible((RectTransform)ui.questUI.panel.transform));foreach(var _ in Photo("Quest_Journal_Active_Play"))yield return null;foreach(var _ in Tap(Key.J))yield return null;Check("J closes modal",!ui.IsQuestOpen);
            foreach(var _ in Hit(1))yield return null;Check("World tool resumes immediately after closing J",tree.RemainingHits==hp-1);foreach(var _ in Hit(5))yield return null;
            foreach(var _ in FaceAt(new Vector2(18,57.9f),Key.W))yield return null;foreach(var _ in Hit(6))yield return null;
            Check("Real axe destroys two trees/stumps and auto-picks at least10 wood",BagCount(Item("wood"))>=10);
            foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Hit(2))yield return null;
            foreach(var _ in Catch(0))yield return null;Check("Insufficient gathered stone dynamically disables TURN IN",BagCount(Item("stone"))<5 && !talk.questButton.interactable && talk.questProgress.text.Contains("/5"));foreach(var _ in Photo("Quest_Progress_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var p in new[]{new Vector2(17.24f,68),new Vector2(50.36f,53)}){foreach(var _ in FaceAt(p+Vector2.down*1.1f,Key.W))yield return null;foreach(var _ in Hit(2))yield return null;}
            Check("Real pickaxe and pickups supply at least5 stone",BagCount(Item("stone"))>=5);
            foreach(var _ in Catch(0))yield return null;int wood=BagCount(Item("wood")),stone=BagCount(Item("stone")),coins=journal.wallet.Coins;
            foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real Grandpa turn-in removes exactly10wood/5stone and pays100G once",journal.GetState("repair_pier")==QuestState.Completed && BagCount(Item("wood"))==wood-10 && BagCount(Item("stone"))==stone-5 && journal.wallet.Coins==coins+100 && Npc(0).Friendship==10 && Npc(0).GiftedToday);
            foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Completed button cannot repeat reward",journal.wallet.Coins==coins+100 && !talk.questButton.interactable);foreach(var _ in Photo("Quest_Completed_Dialogue_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(1))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;bag.AddItem(Item("parsnip"),3);coins=journal.wallet.Coins;
            foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real Grandma turn-in with declared3parsnip fixture gives80G/+10 without gift cap",journal.GetState("family_dinner")==QuestState.Completed && BagCount(Item("parsnip"))==0 && journal.wallet.Coins==coins+80 && Npc(1).Friendship==10 && !Npc(1).GiftedToday);
            bag.AddItem(Item("parsnip"),1);int giftSlot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==Item("parsnip"));foreach(var _ in Tap((Key)((int)Key.Digit1+giftSlot)))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;Check("Real gift after quest reward still works exactly once",Npc(1).GiftedToday && Npc(1).Friendship==20 && BagCount(Item("parsnip"))==0);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(3))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;bag.AddItem(Item("fiber"),8);
            foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(ui.craftingUI.recipeButtons[2]))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;
            Check("Real workbench clicks turn declared8fiber fixture into2rope",BagCount(Item("fiber"))==0 && BagCount(Item("rope"))==2);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(3))yield return null;coins=journal.wallet.Coins;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real B turn-in consumes2rope and gives60G/+10 only to B",journal.GetState("little_crafter")==QuestState.Completed && BagCount(Item("rope"))==0 && journal.wallet.Coins==coins+60 && Npc(3).Friendship==10 && !Npc(3).GiftedToday && Npc(2).Friendship==0);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(2))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;PlayerAt(new Vector2(32,57));yield return null;coins=journal.wallet.Coins;
            foreach(var _ in WalkTo(new Vector2(32,54)))yield return null;Check("Real WASD physically enters forest trigger, marks visited without auto-reward",journal.HasVisited("forest_trip") && journal.GetState("forest_trip")==QuestState.Active && journal.wallet.Coins==coins);foreach(var _ in Photo("Quest_Forest_Play"))yield return null;
            foreach(var _ in Tap(Key.J))yield return null;Check("J shows exploration Ready after actual trigger",ui.IsQuestOpen && ui.questUI.rows[2].text.Contains("Ready"));foreach(var _ in Photo("Quest_Journal_Ready_Play"))yield return null;foreach(var _ in Tap(Key.Tab))yield return null;Check("Tab closes J",!ui.IsQuestOpen);
            foreach(var _ in Catch(2))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real A turn-in awards50G with no material cost",journal.GetState("forest_trip")==QuestState.Completed && journal.wallet.Coins==coins+50);foreach(var _ in Tap(Key.Escape))yield return null;
            Check("Four parallel quests now completed exactly once for total290G",journal.definitions.All(q=>journal.GetState(q.id)==QuestState.Completed) && journal.wallet.Coins==590);foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in Photo("Quest_Journal_Completed_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;Check("Esc closes J",!ui.IsQuestOpen);
            // Explicit agriculture fixture prepares maturity; input below tests only modal protection/resume.
            var cell=new Vector3Int(38,62);var crop=field.crops.First(c=>c.seedItem==Item("parsnip_seed"));bag.AddItem(crop.seedItem,1);field.Till(cell);field.TryPlant(cell,crop);var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();fade.enabled=false;
            for(int day=0;day<4;day++){field.Water(cell);clock.AdvanceToNextDay();}fade.enabled=true;bag.SelectHotbar(7);
            foreach(var _ in FaceAt(new Vector2(38.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in WorldClick())yield return null;field.TryGetCell(cell,out var mature);Check("J modal blocks mature-crop harvest",mature.IsMature && mature.crop==crop);foreach(var _ in Tap(Key.I))yield return null;Check("I closes J without opening bag",!ui.IsQuestOpen && !ui.IsOpen);foreach(var _ in WorldClick())yield return null;field.TryGetCell(cell,out mature);Check("Original harvest resumes after J closes",mature.crop==null);
            var plantCell=new Vector3Int(39,62);field.Till(plantCell);bag.AddItem(crop.seedItem,2);int seedSlot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==crop.seedItem);bag.SelectHotbar(seedSlot);
            foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;int seeds=BagCount(crop.seedItem);foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in WorldClick())yield return null;field.TryGetCell(plantCell,out var fresh);Check("J modal blocks planting and seed cost",fresh.crop==null && BagCount(crop.seedItem)==seeds);foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;field.TryGetCell(plantCell,out fresh);Check("Original planting/Can resume after J closes",fresh.crop==crop && fresh.watered);
            string state=States();
            for(int i=0;i<3;i++)
            {
                foreach(var _ in Tap(Key.W))yield return null;PlayerAt(Step12Setup.Approaches[i]+Vector2.up*.4f);yield return null;foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;
                Check("Room entry closes J and preserves original journal/state: "+Step12Setup.Rooms[i],t.CurrentRoom!=null && !ui.IsQuestOpen && journal.GetInstanceID()==journalId && States()==state && SceneManager.sceneCount==2);
                if(t.CurrentRoom==null)throw new InvalidOperationException("Door failed "+i);
                if(i==0){foreach(var _ in IndoorGo(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;int day=clock.Day;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;Check("Real interior bedside E keeps quests across day",clock.Day==day+1 && States()==state);}
                if(i==1){foreach(var _ in IndoorGo(new Vector2(235,9.3f)))yield return null;foreach(var _ in Tap(Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;coins=journal.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Indoor original shop BUY remains valid with quests",ui.shopUI.IsOpen && journal.wallet.Coins==coins-20);foreach(var _ in ClickButton(ui.shopUI.sellTab))yield return null;int woodRow=Array.FindIndex(ui.shopUI.rowIcons,icon=>icon.sprite==Item("wood").icon);foreach(var _ in ClickButton(ui.shopUI.rowButtons[woodRow]))yield return null;coins=journal.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Indoor original shop SELL remains valid",journal.wallet.Coins==coins+2);foreach(var _ in Tap(Key.J))yield return null;Check("J mutually closes shop and bag",ui.IsQuestOpen && !ui.shopUI.IsOpen && !ui.IsOpen);foreach(var _ in Tap(Key.J))yield return null;}
                foreach(var _ in IndoorGo(new Vector2(t.CurrentRoom.entry.position.x,1.8f)))yield return null;foreach(var _ in Tap(Key.S))yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;Check("Room exit unloads without losing quests: "+i,t.CurrentRoom==null && SceneManager.sceneCount==1 && States()==state);
            }
            foreach(var position in new[]{new Vector2(23,62.8f),new Vector2(69,23.8f)})
            {
                foreach(var _ in FaceAt(position,Key.W))yield return null;foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Storage E closes J and opens original box",ui.storageUI.IsOpen && !ui.IsQuestOpen);
                int index=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==Item("wood"));int count=BagCount(Item("wood"));foreach(var _ in Click(ui.bagSlots[index],false,true))yield return null;Check("Real Shift click stores original wood stack",BagCount(Item("wood"))==0 && Count(ui.storageUI.Current.Slots,Item("wood"))==count);foreach(var _ in Click(ui.storageUI.chestSlots[0],false,true))yield return null;Check("Real Shift click withdraws original wood stack",BagCount(Item("wood"))==count && Count(ui.storageUI.Current.Slots,Item("wood"))==0);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;Check("02:00 auto-day retains all quests and unique NPC/player systems",States()==state && UnityEngine.Object.FindObjectsByType<QuestJournal>(FindObjectsSortMode.None).Length==1 && journal.givers.Length==4 && UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4 && UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length==1);
            File.AppendAllText(Report,"\n真实输入：NPC接交/话题/送礼、工具采集自动拾取、工作台制作、区域直线WASD、J模态/关闭/种植收获恢复、三屋/床/店/两箱。Fixture：户外远程站位，礼物石1、防风草3+礼物1、fiber8、成熟田/种子和时间边界；未将站位传送或API成长当成全程走路或自然等待。Windows Build/人工多分辨率/长期手动：NOT TESTED。\n");
        }
        static IEnumerator Restart()
        {
            clock.IsPaused=true;yield return null;
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            Check("Third Play restores all4 NotStarted quests/visited flags and original world defaults",journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted && !journal.HasVisited(q.id)) && Empty() && journal.wallet.Coins==300 && clock.Day==1 && clock.Hour==6 && field.soilTilemap.GetUsedTilesCount()==0 && journal.givers.All(n=>n.Friendship==0 && !n.GiftedToday) && SceneManager.sceneCount==1 && World().Length==3 && Vector2.Distance(bag.transform.position,new Vector2(31,63))<.01f && UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(s=>c.Slots.GetSlot(s).IsEmpty)) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.RemainingHits==r.maxHits));
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;
            var tree=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>Vector2.Distance(r.transform.position,new Vector2(20,64))<.1f);var tools=bag.GetComponent<PlayerToolController>();int hp=tree.RemainingHits;
            walking=true;var pointer=new Vector2(20,Screen.height-20);SetMouse(new MouseState{position=pointer});yield return null;SetMouse(new MouseState{position=pointer}.WithButton(MouseButton.Left));yield return null;bool began=tools.IsActing;SetKey(Key.J);yield return null;SetKey();SetMouse(new MouseState{position=pointer});yield return null;walking=false;
            foreach(var _ in Wait(.4f))yield return null;Check("Opening J mid-swing cancels pending hit and clears movement/action lock",began && ui.IsQuestOpen && !tools.IsActing && !bag.GetComponent<PlayerMovement2D>().ActionLocked && tree.RemainingHits==hp);foreach(var _ in Tap(Key.Escape))yield return null;
            journal.TryAccept("forest_trip",Npc(2),out _);journal.VisitArea("farm_forest");var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();int id=journal.GetInstanceID();
            foreach(var _ in Tap(Key.W))yield return null;PlayerAt(Step12Setup.Approaches[0]+Vector2.up*.4f);yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;
            Check("Unfinished visited quest keeps same journal on additive entrance",t.CurrentRoom!=null && journal.GetInstanceID()==id && journal.GetState("forest_trip")==QuestState.Active && journal.HasVisited("forest_trip"));
            foreach(var _ in IndoorGo(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;int day=clock.Day;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            Check("Real sleep retains Active state and visited instead of auto-reward/reset",clock.Day==day+1 && journal.GetState("forest_trip")==QuestState.Active && journal.HasVisited("forest_trip") && journal.wallet.Coins==300);
            foreach(var _ in IndoorGo(new Vector2(168,1.8f)))yield return null;foreach(var _ in Tap(Key.S))yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;Check("Unfinished quest survives room unload",t.CurrentRoom==null && SceneManager.sceneCount==1 && journal.GetState("forest_trip")==QuestState.Active && journal.HasVisited("forest_trip"));
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;Check("02:00 also preserves unfinished visited quest",journal.GetState("forest_trip")==QuestState.Active && journal.HasVisited("forest_trip") && journal.wallet.Coins==300);
        }
        static void Finish()
        {SessionState.SetInt(Pass,SessionState.GetInt(Failures,0)==0 && !SessionState.GetBool("FarmLab.Step13.ApiOnly",false)?SessionState.GetInt(Pass,0)+1:3);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}

