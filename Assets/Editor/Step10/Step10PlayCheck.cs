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
    public static class Step10PlayCheck
    {
        const string Running="FarmLab.Step10.Check", Pass="FarmLab.Step10.Pass", Failures="FarmLab.Step10.Failures";
        const string Report="Assets/Docs/Step10/PLAYMODE_VALIDATION.md";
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
        static Step10PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 10 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step10Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 10 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 10 reset and legacy prompt check")]
        public static void RunRestartCheck()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step10Setup.ScenePath);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,2);SessionState.SetInt(Failures,0);
            File.AppendAllText(Report,"\n定向复测：只统计有Profile的四位居民，原农场告示牌仍是旧计时提示。\n");EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step10CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step10CheckMouse");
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
                    Debug.Log("STEP10_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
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


        static NpcInteractable[] npcs;
        static NpcDialogueUI talk;
        static IEnumerable<int> OpenNpc(int index)
        {
            foreach(var _ in FaceAt((Vector2)npcs[index].transform.position+Vector2.down*1.1f,Key.W))yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
        }
        static IEnumerable<int> Hit(int times)
        {for(int i=0;i<times;i++){foreach(var _ in WorldClick())yield return 0;foreach(var _ in Wait(.36f))yield return 0;}}
        static bool Overlap(RectTransform a,RectTransform b)
        {
            var ac=new Vector3[4];var bc=new Vector3[4];a.GetWorldCorners(ac);b.GetWorldCorners(bc);
            return ac[0].x<bc[2].x && ac[2].x>bc[0].x && ac[0].y<bc[2].y && ac[2].y>bc[0].y;
        }
        static IEnumerator Exercise()
        {
            npcs=Step10Setup.Objects.Select(n=>GameObject.Find(n).GetComponent<NpcInteractable>()).ToArray();talk=ui.dialogueUI;
            var clock=npcs[0].clock;clock.IsPaused=true;var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();var tools=bag.GetComponent<PlayerToolController>();var body=bag.GetComponent<Rigidbody2D>();
            var wallet=bag.GetComponent<PlayerWallet>();var farm=GameObject.Find("StorageChest_Farm").GetComponent<StorageChest>();var beach=GameObject.Find("StorageChest_Beach").GetComponent<StorageChest>();
            var shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();var bench=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            var parsnip=Step10Setup.Item("parsnip");var stone=Step10Setup.Item("stone");var wood=Step10Setup.Item("wood");var seed=Step10Setup.Item("parsnip_seed");
            string bagLayout=EditorJsonUtility.ToJson(ui.panel.transform);
            Check("Initial Play has4 independent0 relationships/no gifts,300G and closed dialogue",npcs.All(n=>n.Friendship==0 && !n.GiftedToday) && !talk.IsOpen && !ui.IsOpen && wallet.Coins==300 && Empty());
            foreach(var _ in ResetAt(new Vector2(31,63)))yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(57,22));
            Check("Original colliders still provide farm-to-beach NPC route",route.Count>0);
            foreach(var point in route)foreach(var _ in WalkTo(point))yield return null;
            foreach(var _ in WalkTo(new Vector2(57,22.9f)))yield return null;SetKey(Key.W);yield return null;SetKey();yield return null;
            foreach(var _ in Tap(Key.E))yield return null;
            Check("Real WASD peninsula walk and original E opens Grandpa only",talk.IsOpen && talk.Current==npcs[0] && !ui.IsOpen && !talk.promptUI.panel.activeSelf);
            Canvas.ForceUpdateCanvases();var hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>();
            Check("Dialogue fits actual screen and avoids time HUD/old hotbar",Visible((RectTransform)talk.panel.transform) && !Overlap((RectTransform)talk.panel.transform,(RectTransform)hud.transform) &&
                !Overlap((RectTransform)talk.panel.transform,(RectTransform)ui.hotbarSlots[0].transform.parent.parent));
            for(int i=0;i<4;i++)
            {
                if(i>0)foreach(var _ in OpenNpc(i))yield return null;
                var npc=npcs[i];
                Check("Real E shows correct name/portrait/normal opening: "+npc.profile.id,talk.Current==npc && talk.nameText.text==npc.profile.displayName && talk.portrait.sprite==npc.profile.portrait && talk.bodyText.text==npc.profile.greeting && talk.topicButtons.All(b=>b.gameObject.activeSelf));
                ScreenCapture.CaptureScreenshot("Assets/Docs/Step10/Dialogue_"+Step10Setup.Names[i]+"_Play.png");yield return null;
                foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;
                Check("Actual topic0 response and Back view: "+npc.profile.id,talk.bodyText.text==npc.profile.topics[0].response && talk.backButton.gameObject.activeSelf && talk.topicButtons.All(b=>!b.gameObject.activeSelf));
                foreach(var _ in ClickButton(talk.backButton))yield return null;
                foreach(var _ in ClickButton(talk.topicButtons[1]))yield return null;
                Check("Actual topic1 has distinct response: "+npc.profile.id,talk.bodyText.text==npc.profile.topics[1].response && talk.bodyText.text!=npc.profile.topics[0].response);
                foreach(var _ in ClickButton(talk.closeButton))yield return null;
                Check("Actual Close clears current/options without opening bag: "+npc.profile.id,!talk.IsOpen && talk.Current==null && !ui.IsOpen);
            }
            // Gift stock fixture, then choose the exact source using the real bag UI/hotbar.
            bag.Clear();bag.AddItem(wood,2);bag.AddItem(parsnip,3);foreach(var _ in Tap(Key.I))yield return null;
            foreach(var _ in Click(ui.bagSlots[1]))yield return null;foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Tap(Key.I))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in OpenNpc(1))yield return null;
            int be=0,ne=0;bag.OnChanged+=()=>be++;npcs[1].FriendshipChanged+=()=>ne++;
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Real GiveGift removes exact selected parsnip1, Grandma+10 with one event each",bag.GetSlot(0).Item==parsnip && bag.GetSlot(0).Count==2 && BagCount(wood)==2 && npcs[1].Friendship==10 && npcs[1].GiftedToday && be==1 && ne==1 && talk.feedbackText.text.Contains("+10") && !talk.giftButton.interactable);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step10/Gift_Success_Play.png");yield return null;
            string state=Snapshot(bag.Slots);int before=be;
            walking=true;for(int i=0;i<6;i++)foreach(var _ in ClickButton(talk.giftButton))yield return null;walking=false;
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Repeated rapid gift clicks and E reopening never consume second daily item",Snapshot(bag.Slots)==state && be==before && npcs[1].Friendship==10 && ne==1 && !talk.giftButton.interactable && talk.feedbackText.text.Contains("Already gifted"));
            int minute=clock.MinuteOfDay;clock.IsPaused=false;foreach(var _ in Wait(4.3f))yield return null;clock.IsPaused=true;
            Check("NPC dialogue persists beyond old4-second timeout while clock keeps running",talk.IsOpen && clock.MinuteOfDay>minute && !talk.promptUI.panel.activeSelf);
            foreach(var _ in OpenNpc(0))yield return null;before=be;
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Another NPC independently accepts neutral parsnip+3 on same day",npcs[0].Friendship==3 && npcs[0].GiftedToday && npcs[1].Friendship==10 && BagCount(parsnip)==1 && be==before+1 && talk.feedbackText.text.Contains("+3"));
            bag.Clear();bag.AddItem(Step10Setup.Item("blueberry"),1);foreach(var _ in OpenNpc(2))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            bag.AddItem(Step10Setup.Item("rope"),1);foreach(var _ in OpenNpc(3))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("A and B accept their own liked gifts without sharing relationships",npcs.Select(n=>n.Friendship).SequenceEqual(new[]{3,10,10,10}) && npcs.All(n=>n.GiftedToday) && Empty() && wallet.Coins==300);
            // Actual sleep E via original farmhouse; long return position is an Editor fixture.
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(26,63.6f),Key.W))yield return null;int day=clock.Day;
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            Check("Real farmhouse E advances day and resets all4 daily flags, preserving friendship",clock.Day==day+1 && npcs.All(n=>!n.GiftedToday) && npcs.Select(n=>n.Friendship).SequenceEqual(new[]{3,10,10,10}) && !fade.IsTransitioning);
            bag.AddItem(stone,2);foreach(var _ in OpenNpc(1))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Next-day disliked stone gift is accepted1 and Grandma10 becomes5",BagCount(stone)==1 && npcs[1].Friendship==5 && talk.feedbackText.text.Contains("-5"));
            foreach(var _ in OpenNpc(0))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Next-day Grandpa likes same stone,3 becomes13",BagCount(stone)==0 && npcs[0].Friendship==13 && npcs[0].GiftedToday);
            // Grow familiarity through normal day events and actual gift clicks, no relationship setter.
            bag.AddItem(parsnip,5);foreach(var _ in OpenNpc(1))yield return null;fade.enabled=false;
            for(int i=0;i<4;i++){clock.AdvanceToNextDay();yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;}
            Check("Four API day events + four real gift clicks reach45 and familiar opening",npcs[1].Friendship==45 && talk.bodyText.text==npcs[1].profile.friendlyGreeting && BagCount(parsnip)==1);
            foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;
            Check("High friendship changes actual topic response too",talk.bodyText.text==npcs[1].profile.topics[0].friendlyResponse);
            foreach(var _ in ClickButton(talk.backButton))yield return null;
            var textColor=talk.bodyText.color;Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1190);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;yield return null;
            var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();
            Check("20:00 night greeting takes priority over45 friendship; dialogue text stays bright",clock.Hour==20 && talk.bodyText.text==npcs[1].profile.nightGreeting && tint.shade.color==tint.nightColor && talk.bodyText.color==textColor && talk.GetComponent<Canvas>().sortingOrder>tint.shade.GetComponentInParent<Canvas>().sortingOrder);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step10/Night_Dialogue_Play.png");yield return null;
            day=clock.Day;Step05Validation.SetState(clock,clock.Year,clock.Season,day,1440);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;yield return null;
            Check("00:10 remains night on same game day and does not reset daily gift",clock.Hour==0 && clock.Day==day && npcs[1].GiftedToday && talk.bodyText.text==npcs[1].profile.nightGreeting);
            foreach(var _ in Tap(Key.Escape))yield return null;clock.AdvanceToNextDay();yield return null;bag.Clear();bag.AddItem(stone,3);foreach(var _ in OpenNpc(0))yield return null;
            foreach(var _ in ClickButton(talk.giftButton))yield return null;int friendship=npcs[0].Friendship,changes=0;npcs[0].FriendshipChanged+=()=>changes++;
            for(int i=0;i<3;i++){npcs[0].enabled=false;npcs[0].enabled=true;}
            Check("Disable/re-enable same day preserves gift cap and closes current dialogue",npcs[0].GiftedToday && npcs[0].Friendship==friendship && !talk.IsOpen && changes==0);
            clock.AdvanceToNextDay();yield return null;
            Check("Re-enable never duplicates DayChanged reset notification",!npcs[0].GiftedToday && npcs[0].Friendship==friendship && changes==1);
            foreach(var _ in OpenNpc(0))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            npcs[0].enabled=false;clock.AdvanceToNextDay();npcs[0].enabled=true;yield return null;
            Check("Disabled across a day catches up gift eligibility on re-enable",!npcs[0].GiftedToday && npcs[0].Friendship==friendship+10 && changes==3);fade.enabled=true;
            // No player stock: neither independent chest can supply gift.
            bag.Clear();farm.Slots.AddItem(parsnip,99);beach.Slots.AddItem(wood,99);string fs=Snapshot(farm.Slots),bs=Snapshot(beach.Slots);
            foreach(var _ in OpenNpc(1))yield return null;before=be;friendship=npcs[1].Friendship;
            Check("Empty hotbar disables gift despite99 items in each chest",!talk.giftButton.interactable && talk.giftText.text.Contains("empty") && talk.feedbackText.text.Contains("Select"));
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Unavailable gift never touches bag/chests/gold/relationship",be==before && npcs[1].Friendship==friendship && Snapshot(farm.Slots)==fs && Snapshot(beach.Slots)==bs && wallet.Coins==300);
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            int hits=0,primary=0;tools.GridToolHit+=(k,c)=>hits++;tools.GridPrimaryAction+=(it,c)=>primary++;
            foreach(var _ in Tap(Key.Digit1))yield return null;state=Snapshot(bag.Slots);before=be;
            Check("Tool preview is visible but GiveGift is disabled with reason",talk.giftIcon.sprite==bag.GetSlot(0).Item.icon && !talk.giftButton.interactable && talk.feedbackText.text.Contains("Tools"));
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            for(int i=0;i<5;i++){foreach(var _ in Tap((Key)((int)Key.Digit1+i)))yield return null;foreach(var _ in WorldClick())yield return null;}
            bag.Transfer(0,8);foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;state=Snapshot(bag.Slots);before=World().Sum(w=>w.Count);
            foreach(var _ in Tap(Key.G))yield return null;foreach(var _ in Tap(Key.G,true))yield return null;
            Check("Dialogue blocks4 tools/seed/empty-hand world clicks and G/ShiftG",hits==0 && primary==0 && !tools.IsActing && Snapshot(bag.Slots)==state && World().Sum(w=>w.Count)==before && field.soilTilemap.GetUsedTilesCount()==0 && !ui.IsOpen);
            foreach(var key in new[]{Key.Escape,Key.I,Key.Tab})
            {
                foreach(var _ in Tap(key))yield return null;
                Check(key+" closes NPC dialogue without simultaneously opening backpack",!talk.IsOpen && !ui.IsOpen && !ui.storageUI.IsOpen && !ui.craftingUI.IsOpen && !ui.shopUI.IsOpen);
                foreach(var _ in Tap(Key.E))yield return null;
            }
            // API lifecycle checks only: close original business mode and restore original bag layout.
            ui.storageUI.Open(beach);Check("API NPC-to-storage switch closes dialogue",ui.storageUI.IsOpen && !talk.IsOpen);
            talk.Open(npcs[1]);Check("API storage-to-NPC restores original hidden SATCHEL layout",talk.IsOpen && !ui.storageUI.IsOpen && !ui.IsOpen && EditorJsonUtility.ToJson(ui.panel.transform)==bagLayout);
            ui.craftingUI.Open(bench);Check("API NPC-to-crafting switch closes dialogue",ui.craftingUI.IsOpen && !talk.IsOpen);
            talk.Open(npcs[1]);Check("API crafting-to-NPC closes recipe panel",talk.IsOpen && !ui.craftingUI.IsOpen && !ui.IsOpen);
            body.position=new Vector2(71.25f,23.5f);Physics2D.SyncTransforms();ui.shopUI.Open(shop);Check("API NPC-to-Shop switch closes dialogue",ui.shopUI.IsOpen && !talk.IsOpen);
            talk.Open(npcs[1]);Check("API Shop-to-NPC closes Shop and bag",talk.IsOpen && !ui.shopUI.IsOpen && !ui.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;bag.Clear();bag.AddItem(parsnip,2);foreach(var _ in OpenNpc(1))yield return null;
            friendship=npcs[1].Friendship;state=Snapshot(bag.Slots);
            foreach(var _ in WalkTo(new Vector2(73,21.5f)))yield return null;
            Check("Actual walk beyond3.5 closes dialogue without using a gift",!talk.IsOpen && !ui.IsOpen && npcs[1].Friendship==friendship && Snapshot(bag.Slots)==state);
            foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Click at old inactive gift location cannot gift after distance close",npcs[1].Friendship==friendship && Snapshot(bag.Slots)==state);
            // Compact Step01-09 smoke checks, not a replay of their full suites.
            bag.Clear();foreach(var _ in FaceAt(new Vector2(73.5f,23.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;
            Check("Original fish-shop E/real Buy still costs20 and gives1 seed",ui.shopUI.IsOpen && !talk.IsOpen && wallet.Coins==280 && BagCount(seed)==1);
            foreach(var _ in OpenNpc(1))yield return null;Check("Real NPC E after Shop opens correct shared dialogue",talk.Current==npcs[1] && !ui.shopUI.IsOpen && !ui.IsOpen);
            foreach(var _ in ResetAt(new Vector2(42.5f,60.5f)))yield return null;bag.AddItem(wood,4);foreach(var _ in Tap(Key.Digit1))yield return null;
            foreach(var _ in Tap(Key.I))yield return null;foreach(var _ in Click(ui.bagSlots[0],true))yield return null;foreach(var _ in Click(ui.bagSlots[1]))yield return null;
            Check("Original bag right-click split still yields2+2 after dialogue",bag.GetSlot(0).Count==2 && bag.GetSlot(1).Count==2);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Tap(Key.G))yield return null;foreach(var _ in Tap(Key.G,true))yield return null;
            Check("After close G/ShiftG restore old exact drop with owner lock",BagCount(wood)==2 && WorldCount(wood)==2);
            Vector2 here=body.position;foreach(var _ in WalkTo(here+Vector2.right*2.5f))yield return null;foreach(var _ in WalkTo(here))yield return null;yield return null;
            Check("Old physical drop pickup restores total4",BagCount(wood)==4 && WorldCount(wood)==0);
            foreach(var _ in ResetAt(new Vector2(20,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in Hit(4))yield return null;
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in Hit(2))yield return null;
            foreach(var _ in FaceAt(new Vector2(22,56.9f),Key.W))yield return null;foreach(var _ in Hit(3))yield return null;
            Check("Old actual axe/pickaxe harvest resource materials after dialogue",BagCount(wood)>=4 && BagCount(stone)>=3 && BagCount(Step10Setup.Item("ore"))>=1);
            foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;
            var plank=Step10Setup.Item("plank");Check("Original workbench E and real Craft produce1 plank",ui.craftingUI.IsOpen && !talk.IsOpen && BagCount(plank)==1);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(23,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            int plankIndex=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==plank);foreach(var _ in Click(ui.bagSlots[plankIndex],false,true))yield return null;
            Check("Original farm chest E/Shift transfer still stores crafted product",ui.storageUI.Current==farm && BagCount(plank)==0 && Count(farm.Slots,plank)==1 && !talk.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(69,23.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Original beach chest E keeps its own stock independent",ui.storageUI.Current==beach && Snapshot(beach.Slots)==bs && Count(farm.Slots,plank)==1 && !talk.IsOpen);
            foreach(var _ in ResetAt(new Vector2(40.5f,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;
            var cell=new Vector3Int(40,64,0);field.TryGetCell(cell,out var planted);Check("Original Hoe/seed/Can restore real wet crop after dialogue",planted.tilled && planted.watered && planted.crop==field.crops[0]);
            fade.enabled=false;clock.AdvanceToNextDay();fade.enabled=true;field.TryGetCell(cell,out planted);Check("Original DayChanged grows crop once and retains NPC friendship",planted.growthDays==1 && !planted.watered && npcs[1].Friendship==45);
            foreach(var _ in ResetAt(new Vector2(42.5f,60.5f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;
            foreach(var key in new[]{Key.S,Key.D,Key.W,Key.A}){foreach(var _ in Tap(key))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;}
            var view=Camera.main.WorldToViewportPoint(bag.transform.position);
            Check("Four-direction tool actions unlock and original camera follows player",!tools.IsActing && !bag.GetComponent<PlayerMovement2D>().ActionLocked && bag.GetComponent<PlayerMovement2D>().Facing==3 && view.x>.3f && view.x<.7f && view.y>.2f && view.y<.7f && wallet.Coins==280);
            File.AppendAllText(Report,"\n首次农场至Grandpa由原碰撞BFS路线和真实WASD完成。四NPC的E、话题/Back/Close、送礼、快捷栏、一次原农舍E睡觉及精简旧系统回归均为Input System/Collider/uGUI实际操作；未直接调用按钮处理函数。礼物数量、箱子库存用公开背包API准备；后续站位用Editor辅助。高好感通过正常API跨日和真实送礼积累，夜间/午夜用Editor设置时钟边界后正常推进。API lifecycle项明确仅检查Open互斥。没有重跑/复制前九步全部测试；独立构建、多分辨率与用户连续手玩未验证。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;var all=UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Where(n=>n.profile!=null).ToArray();var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();
            Check("Second Play restores all4 initial0 relationships/unused daily gift and closed panels",all.Length==4 && all.All(n=>n.Friendship==0 && !n.GiftedToday) && !ui.dialogueUI.IsOpen && !ui.IsOpen && !ui.shopUI.IsOpen && !ui.storageUI.IsOpen && !ui.craftingUI.IsOpen);
            Check("Second Play restores empty bag/boxes,300G,date/field/presets/resources",Empty() && bag.GetComponent<PlayerWallet>().Coins==300 && clock.Day==1 && clock.Season==Season.Spring && field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
            foreach(var _ in ResetAt(new Vector2(36,58.9f)))yield return null;foreach(var _ in FaceAt(new Vector2(36,58.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            var sign=GameObject.Find("Farm_NoTurnipsInTheSea").GetComponent<NpcInteractable>();var prompt=ui.GetComponent<InteractionUI>();
            Check("Original farm sign E still uses unchanged legacy timed prompt",sign.profile==null && prompt.panel.activeSelf && prompt.message.text.Contains(sign.line) && !ui.dialogueUI.IsOpen);
            foreach(var _ in Wait(4.2f))yield return null;
            Check("Legacy prompt still auto-closes after4 seconds",!prompt.panel.activeSelf && !ui.dialogueUI.IsOpen);
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
