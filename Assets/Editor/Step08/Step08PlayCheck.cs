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
    public static class Step08PlayCheck
    {
        const string Running="FarmLab.Step08.Check", Pass="FarmLab.Step08.Pass", Failures="FarmLab.Step08.Failures";
        const string Report="Assets/Docs/Step08/PLAYMODE_VALIDATION.md";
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
        static Step08PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 08 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step08Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 08 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step08CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step08CheckMouse");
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
                    Debug.Log("STEP08_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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



        static CraftingStation station;
        static CraftingUI craft;
        static StorageChest farm;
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
        static IEnumerable<int> BenchApproach()
        {
            foreach(var _ in WalkTo(new Vector2(34,62.8f)))yield return 0;
            foreach(var _ in WalkTo(new Vector2(34,64.9f)))yield return 0;
            SetKey(Key.W);yield return 0;SetKey();yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
        }
        static IEnumerable<int> FarmApproach()
        {
            foreach(var _ in WalkTo(new Vector2(34,62.8f)))yield return 0;
            foreach(var _ in WalkTo(new Vector2(23,62.9f)))yield return 0;
            SetKey(Key.W);yield return 0;SetKey();yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
        }
        static IEnumerator Exercise()
        {
            station=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();craft=station.craftingUI;farm=GameObject.Find("StorageChest_Farm").GetComponent<StorageChest>();
            var beach=GameObject.Find("StorageChest_Beach").GetComponent<StorageChest>();var storage=ui.storageUI;
            var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();clock.IsPaused=true;var tools=bag.GetComponent<PlayerToolController>();var body=bag.GetComponent<Rigidbody2D>();
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            var wood=Step08Setup.Item("wood");var stone=Step08Setup.Item("stone");var fiber=Step08Setup.Item("fiber");var crystal=Step08Setup.Item("test_crystal");
            var plank=station.recipes[0];var brick=station.recipes[1];var rope=station.recipes[2];var toolbox=station.recipes[3];
            string layout=EditorJsonUtility.ToJson(ui.panel.transform);
            Check("Initial empty inventory/chests, one workbench, no extra products or UI",Empty() && !craft.IsOpen && !storage.IsOpen &&
                Enumerable.Range(0,24).All(i=>farm.Slots.GetSlot(i).IsEmpty && beach.Slots.GetSlot(i).IsEmpty) && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1);
            foreach(var _ in ResetAt(new Vector2(20,62.9f)))yield return null;
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;
            var oak=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(20,64));
            for(int i=0;i<4;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Real Axe harvest supplies picked wood",oak.Stage==ResourceStage.Stump && BagCount(wood)>=4 && BagCount(wood)<=6);
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(24,57));
            for(int i=0;i<2;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            foreach(var _ in FaceAt(new Vector2(22,56.9f),Key.W))yield return null;
            for(int i=0;i<3;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Real Pickaxe stone/ore harvest supplies at least3 picked stone",rock==null && BagCount(stone)>=3);
            foreach(var _ in BenchApproach())yield return null;
            Check("Actual walk to clear workbench stance and E opens recipe UI through old interaction",craft.IsOpen && craft.Current==station && ui.IsOpen && !storage.IsOpen &&
                EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            Canvas.ForceUpdateCanvases();
            Check("Recipe rows/Craft and all24 original bag slots fit actual Game View",craft.recipeButtons.All(b=>Visible((RectTransform)b.transform)) && Visible((RectTransform)craft.craftButton.transform) &&
                ui.bagSlots.All(v=>Visible((RectTransform)v.transform)));
            int minute=clock.MinuteOfDay;clock.IsPaused=false;foreach(var _ in Wait(1.05f))yield return null;clock.IsPaused=true;
            var hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>();
            Check("Workbench keeps normal time Update and HUD running without extra pause",clock.MinuteOfDay>=minute+10 && hud.timeText.text==clock.Hour.ToString("00")+":"+clock.Minute.ToString("00"));
            int events=0;bag.OnChanged+=()=>events++;var originalData=bag.Slots;int woodBefore=BagCount(wood),stoneBefore=BagCount(stone),before=events;
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Real Craft click turns gathered wood3 into plank1 with one event",BagCount(wood)==woodBefore-3 && BagCount(plank.result)==1 && events==before+1 && bag.Slots==originalData);
            int resultSlot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==plank.result);
            Check("Original bag/hotbar immediately display crafted product",ui.bagSlots[resultSlot].icon.sprite==plank.result.icon && (resultSlot>=8 || ui.hotbarSlots[resultSlot].icon.sprite==plank.result.icon));
            foreach(var _ in ClickButton(craft.recipeButtons[1]))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Real Craft click consumes actually mined stone3 for brick1",BagCount(stone)==stoneBefore-3 && BagCount(brick.result)==1);
            foreach(var _ in ClickButton(craft.recipeButtons[2]))yield return null;
            Check("Missing fiber disables Craft and shows current/required count",!craft.craftButton.interactable && craft.reasonText.text=="Not enough materials" && craft.ingredientsText.text.Contains("0 / 4"));
            foreach(var _ in Tap(Key.F6))yield return null;
            Check("F6 changes live recipe availability through existing inventory event",craft.craftButton.interactable && craft.ingredientsText.text.Contains("12 / 4"));
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Actual rope button consumes fiber4 and adds rope1",BagCount(fiber)==8 && BagCount(rope.result)==1);
            foreach(var _ in ClickButton(craft.recipeButtons[0]))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            foreach(var _ in ClickButton(craft.recipeButtons[3]))yield return null;
            Check("Toolbox details read actual two planks/one brick and enable craft",craft.craftButton.interactable && BagCount(plank.result)==2 && BagCount(brick.result)==1 &&
                craft.ingredientsText.text.Contains("2 / 2") && craft.ingredientsText.text.Contains("1 / 1"));
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step08/Crafting_Play.png");yield return null;before=events;
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Real multilevel craft consumes its two prior products exactly once",BagCount(plank.result)==0 && BagCount(brick.result)==0 && BagCount(toolbox.result)==1 && events==before+1 && !craft.craftButton.interactable);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step08/Toolbox_Play.png");yield return null;
            bag.Clear();bag.AddItem(wood,6);foreach(var _ in ClickButton(craft.recipeButtons[0]))yield return null;before=events;walking=true;
            for(int i=0;i<6;i++)foreach(var _ in ClickButton(craft.craftButton))yield return null;
            walking=false;
            Check("Rapid real mouse clicks craft only affordable2, then button disables",BagCount(wood)==0 && BagCount(plank.result)==2 && events==before+2 && !craft.craftButton.interactable);
            bag.Clear();bag.AddItem(wood,3);bag.AddItem(crystal,23);
            Check("Full bag UI permits craft when consuming material frees the result slot",craft.craftButton.interactable);
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Real full-bag craft reuses consumed slot and preserves23 other items",bag.GetSlot(0).Item==plank.result && BagCount(crystal)==23);
            bag.Clear();bag.AddItem(wood,4);bag.AddItem(plank.result,99);bag.AddItem(crystal,22);string state=Snapshot(bag.Slots);before=events;
            Check("Real product stack/capacity limit disables button with clear reason",!craft.craftButton.interactable && craft.reasonText.text=="Not enough bag space");
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Clicking disabled capacity button loses no material and emits no event",Snapshot(bag.Slots)==state && events==before);
            int toolHits=0,primary=0;tools.GridToolHit+=(k,c)=>toolHits++;tools.GridPrimaryAction+=(i,c)=>primary++;
            bag.Clear();foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            for(int i=0;i<5;i++)
            {foreach(var _ in Tap((Key)((int)Key.Digit1+i)))yield return null;foreach(var _ in MouseAt(new Vector2(Screen.width/2,Screen.height-30)))yield return null;}
            bag.Transfer(0,8);foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in MouseAt(new Vector2(Screen.width/2,Screen.height-30)))yield return null;
            Check("Craft UI blocks all four tools, seed and empty-hand world clicks even in panel gap",toolHits==0 && primary==0 && !tools.IsActing && field.soilTilemap.GetUsedTilesCount()==0);
            state=Snapshot(bag.Slots);
            foreach(var key in new[]{Key.Escape,Key.I,Key.Tab})
            {
                foreach(var _ in Tap(key))yield return null;
                Check(key+" closes crafting and bag without consuming items or altering layout",!craft.IsOpen && !ui.IsOpen && !storage.IsOpen && Snapshot(bag.Slots)==state && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
                foreach(var _ in Tap(Key.E))yield return null;
            }
            // Lifecycle API case deliberately separate from real E checks above/below.
            storage.Open(farm);
            Check("API lifecycle crafting-to-storage switch closes recipe panel first",storage.IsOpen && !craft.IsOpen && ui.panel.transform.parent==storage.panel.transform);
            craft.Open(station);
            Check("API lifecycle storage-to-crafting switch restores original bag parent/layout",craft.IsOpen && !storage.IsOpen && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            foreach(var _ in Tap(Key.Escape))yield return null;
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,6);bag.AddItem(stone,3);
            foreach(var _ in FarmApproach())yield return null;
            Check("Real E at farm chest still opens storage after crafting",storage.IsOpen && storage.Current==farm && !craft.IsOpen);
            foreach(var _ in Click(ui.bagSlots[0],false,true))yield return null;foreach(var _ in Click(ui.bagSlots[1],false,true))yield return null;
            Check("Existing real Shift transfer stores materials separately from player",BagCount(wood)==0 && BagCount(stone)==0 && Count(farm.Slots,wood)==6 && Count(farm.Slots,stone)==3);
            string chestState=Snapshot(farm.Slots);foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in BenchApproach())yield return null;
            Check("Nearby farm chest stock does not enable player-only Craft",craft.IsOpen && !craft.craftButton.interactable && craft.reasonText.text=="Not enough materials" && Snapshot(farm.Slots)==chestState);
            foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Unavailable craft leaves chest stock untouched",Snapshot(farm.Slots)==chestState && BagCount(plank.result)==0);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FarmApproach())yield return null;
            foreach(var _ in Click(storage.chestSlots[0],false,true))yield return null;foreach(var _ in Click(storage.chestSlots[1],false,true))yield return null;
            Check("Real chest withdrawal returns exact6 wood and3 stone",BagCount(wood)==6 && BagCount(stone)==3 && Enumerable.Range(0,24).All(i=>farm.Slots.GetSlot(i).IsEmpty));
            chestState=Snapshot(farm.Slots);foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in BenchApproach())yield return null;
            for(int i=0;i<2;i++)foreach(var _ in ClickButton(craft.craftButton))yield return null;
            foreach(var _ in ClickButton(craft.recipeButtons[1]))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            foreach(var _ in ClickButton(craft.recipeButtons[3]))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Withdrawn materials form one toolbox while both chest arrays stay unchanged",BagCount(toolbox.result)==1 && BagCount(wood)==0 && BagCount(stone)==0 && Snapshot(farm.Slots)==chestState &&
                Enumerable.Range(0,24).All(i=>beach.Slots.GetSlot(i).IsEmpty));
            bag.AddItem(fiber,8);foreach(var _ in ClickButton(craft.recipeButtons[2]))yield return null;
            foreach(var _ in ClickButton(craft.craftButton))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Two ordinary rope crafts produce stack2",BagCount(rope.result)==2);
            foreach(var _ in Tap(Key.Escape))yield return null;
            int ropeSlot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==rope.result);
            foreach(var _ in Tap((Key)((int)Key.Digit1+ropeSlot)))yield return null;
            foreach(var _ in Tap(Key.G))yield return null;
            Check("Crafted product G uses old player drop/owner-lock",BagCount(rope.result)==1 && WorldCount(rope.result)==1);
            foreach(var _ in Tap(Key.G,true))yield return null;
            Check("Crafted product Shift+G drops selected remainder exactly",BagCount(rope.result)==0 && WorldCount(rope.result)==2);
            Vector2 here=body.position;foreach(var _ in WalkTo(here+Vector2.right*2.5f))yield return null;foreach(var _ in WalkTo(here))yield return null;yield return null;
            Check("Walking away/return picks original crafted rope stack back up",BagCount(rope.result)==2 && WorldCount(rope.result)==0);
            foreach(var _ in Tap(Key.E))yield return null;state=Snapshot(bag.Slots);
            foreach(var _ in WalkTo(new Vector2(38,64.9f)))yield return null;
            Check("Walking out of station range closes crafting with no item/layout changes",!craft.IsOpen && !ui.IsOpen && Snapshot(bag.Slots)==state && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            foreach(var _ in ResetAt(new Vector2(40.5f,62.9f)))yield return null;
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            var cell=new Vector3Int(40,64,0);field.TryGetCell(cell,out var planted);
            Check("After crafting close, old Hoe/seed/Can inputs restore real wet planting",planted.tilled && planted.watered && planted.crop==field.crops[0] && toolHits==2);
            foreach(var _ in WalkTo(new Vector2(35.5f,63.5f)))yield return null;foreach(var _ in WalkTo(new Vector2(26,63.6f)))yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;int day=clock.Day;
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;field.TryGetCell(cell,out planted);
            Check("Original farmhouse E grows crop once and HUD/fade remain correct",clock.Day==day+1 && planted.growthDays==1 && !planted.watered && !fade.IsTransitioning && hud.dateText.text.Contains("Day "+clock.Day));
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W))yield return null;
                foreach(var _ in Tap(Key.E))yield return null;Check("Original NPC E remains usable: "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line) && !craft.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            File.AppendAllText(Report,"\n采集与工作台开箱/按钮、箱子存取、新产物丢弃拾回均走真实输入/物理。容量/快速点击的初始存量用公开 API 准备。两项标明 API lifecycle 的界面切换直接调用 Open 检查同帧互斥，不冒充真实 E；E 路径另独立覆盖。资源/农业/NPC 准备站位使用 Editor 辅助，走到工作台及往返农场箱为实际行走。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;
            var station=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var time=UnityEngine.Object.FindFirstObjectByType<GameTime>();
            Check("Second Play has one station/UI, no products, empty bag/chests and closed panels",Empty() && !ui.craftingUI.IsOpen && !ui.storageUI.IsOpen && !ui.IsOpen &&
                UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<CraftingUI>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)));
            Check("Second Play retains recipe defaults, resets original field/date/presets/resources",station.recipes.Take(3).Select(r=>r.ingredients[0].amount).SequenceEqual(new[]{3,3,4}) &&
                field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 && time.Day==1 && time.Season==Season.Spring && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
