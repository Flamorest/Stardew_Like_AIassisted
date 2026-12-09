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
    public static class Step07PlayCheck
    {
        const string Running="FarmLab.Step07.Check", Pass="FarmLab.Step07.Pass", Failures="FarmLab.Step07.Failures";
        const string Report="Assets/Docs/Step07/PLAYMODE_VALIDATION.md";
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
        static Step07PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 07 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step07Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 07 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step07CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step07CheckMouse");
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
                    Debug.Log("STEP07_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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


        static StorageUI storage;
        static StorageChest farm,beach;
        static GameTime clock;
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static int Count(InventorySlots slots,ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>slots.GetSlot(i).Item==item).Sum(i=>slots.GetSlot(i).Count);
        static IEnumerable<int> OpenAt(StorageChest chest)
        {
            foreach(var _ in FaceAt((Vector2)chest.transform.position+Vector2.down*1.1f,Key.W))yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
        }
        static bool VisibleSlots(InventorySlotUI[] slots)
        {
            var corners=new Vector3[4];
            return slots.All(s=>{((RectTransform)s.transform).GetWorldCorners(corners);return corners.All(c=>c.x>=0 && c.x<=Screen.width && c.y>=0 && c.y<=Screen.height);});
        }
        static IEnumerable<int> MouseAt(Vector2 position)
        {
            SetMouse(new MouseState{position=position});yield return 0;
            SetMouse(new MouseState{position=position}.WithButton(MouseButton.Left));yield return 0;
            SetMouse(new MouseState{position=position});yield return 0;
        }
        static IEnumerator Exercise()
        {
            storage=ui.storageUI;farm=GameObject.Find("StorageChest_Farm").GetComponent<StorageChest>();beach=GameObject.Find("StorageChest_Beach").GetComponent<StorageChest>();
            clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();clock.IsPaused=true;
            var tools=bag.GetComponent<PlayerToolController>();var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var body=bag.GetComponent<Rigidbody2D>();
            var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            var wood=Step02Setup.Item("wood");var stone=Step02Setup.Item("stone");var crystal=Step02Setup.Item("test_crystal");
            Check("Initial empty player/two chests, three presets and original field/resources",Empty() && Snapshot(farm.Slots)==Snapshot(beach.Slots) && Count(farm.Slots,wood)==0 &&
                !storage.IsOpen && World().Length==3 && field.soilTilemap.GetUsedTilesCount()==0 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58);
            string bagLayout=UnityEditor.EditorJsonUtility.ToJson(ui.panel.transform);
            foreach(var _ in WalkTo(new Vector2(23,62.9f)))yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;
            foreach(var _ in Tap(Key.E))yield return null;
            Check("Actual walk from spawn and E opens only farm chest through original Collider/IInteractable",storage.IsOpen && storage.Current==farm && ui.IsOpen && storage.chestTitle.text=="FARM CHEST");
            Canvas.ForceUpdateCanvases();
            Check("All 48 slot rectangles fit actual low resolution Game View",VisibleSlots(ui.bagSlots) && VisibleSlots(storage.chestSlots));
            foreach(var _ in Tap(Key.F6))yield return null;
            Check("Actual F6 still gives 120 wood as 99+21 with original items",bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==21 && BagCount(wood)==120);
            foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Real two-click whole stack moves player99 to chest empty slot, hotbar refreshes",bag.GetSlot(0).IsEmpty && farm.Slots.GetSlot(0).Count==99 && !ui.hotbarSlots[0].icon.enabled);
            foreach(var _ in Click(ui.bagSlots[1],false,true))yield return null;
            Check("Actual Shift-left transfers remaining21 once to next chest slot",BagCount(wood)==0 && farm.Slots.GetSlot(0).Count==99 && farm.Slots.GetSlot(1).Count==21 && storage.SourceIndex==-1);
            string chestBefore=Snapshot(farm.Slots),playerBefore=Snapshot(bag.Slots);
            foreach(var _ in Click(storage.chestSlots[0],true))yield return null;
            Check("Right source visibly highlights chest half selection",storage.SourceIndex==0 && storage.SourceIsChest && storage.IsSplit && storage.chestSlots[0].highlight.enabled);
            foreach(var _ in Tap(Key.Escape))yield return null;
            Check("Esc always closes pending split with no items held; original bag layout restored",!storage.IsOpen && !ui.IsOpen && chestBefore==Snapshot(farm.Slots) && playerBefore==Snapshot(bag.Slots) &&
                UnityEditor.EditorJsonUtility.ToJson(ui.panel.transform)==bagLayout);
            foreach(var _ in Tap(Key.E))yield return null;
            Check("E reopen retains farm contents",storage.Current==farm && Snapshot(farm.Slots)==chestBefore);
            foreach(var key in new[]{Key.I,Key.Tab})
            {
                foreach(var _ in Tap(key))yield return null;
                Check(key+" closes entire storage without opening ordinary bag",!storage.IsOpen && !ui.IsOpen && Snapshot(farm.Slots)==chestBefore);
                foreach(var _ in Tap(Key.E))yield return null;
            }
            // Exact stack fixtures use public data APIs; all operations below use real mouse events.
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,5);farm.Slots.AddItem(wood,98);
            foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Actual cross merge caps at99 and leaves4 in player",bag.GetSlot(0).Count==4 && farm.Slots.GetSlot(0).Count==99);
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,5);farm.Slots.AddItem(stone,18);
            foreach(var _ in Click(ui.bagSlots[0],true))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Actual half into unlike occupied slot is a no-op",bag.GetSlot(0).Item==wood && bag.GetSlot(0).Count==5 && farm.Slots.GetSlot(0).Item==stone && farm.Slots.GetSlot(0).Count==18);
            foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Actual whole unlike stacks exchange item and count",bag.GetSlot(0).Item==stone && bag.GetSlot(0).Count==18 && farm.Slots.GetSlot(0).Item==wood && farm.Slots.GetSlot(0).Count==5);
            foreach(var _ in Click(storage.chestSlots[0],true))yield return null;foreach(var _ in Click(ui.bagSlots[1]))yield return null;
            Check("Actual chest-to-player odd split moves2, leaves3",farm.Slots.GetSlot(0).Count==3 && bag.GetSlot(1).Count==2);
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,5);farm.Slots.AddItem(wood,98);
            foreach(var _ in Click(ui.bagSlots[0],true))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Actual half transfer with one room moves1, leaves4",bag.GetSlot(0).Count==4 && farm.Slots.GetSlot(0).Count==99);
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,120);farm.Slots.AddItem(wood,98);
            foreach(var _ in Click(ui.bagSlots[1],true))yield return null;foreach(var _ in Click(ui.bagSlots[0],false,true))yield return null;
            Check("Shift has priority over pending split; fills same stack before empty",bag.GetSlot(0).IsEmpty && bag.GetSlot(1).Count==21 && farm.Slots.GetSlot(0).Count==99 && farm.Slots.GetSlot(1).Count==98 && storage.SourceIndex==-1);
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,5);farm.Slots.AddItem(crystal,23);farm.Slots.AddItem(wood,98);
            foreach(var _ in Click(ui.bagSlots[0],false,true))yield return null;
            Check("Full chest with only one matching space quick-transfers only1",bag.GetSlot(0).Count==4 && farm.Slots.GetSlot(23).Count==99);
            chestBefore=Snapshot(farm.Slots);playerBefore=Snapshot(bag.Slots);
            foreach(var _ in Click(ui.bagSlots[0],false,true))yield return null;
            Check("Fully full chest quick transfer changes neither side",Snapshot(farm.Slots)==chestBefore && Snapshot(bag.Slots)==playerBefore);
            foreach(var _ in Click(storage.chestSlots[23],false,true))yield return null;
            Check("Actual reverse quick transfer fills player match then next empty",bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==4 && farm.Slots.GetSlot(23).IsEmpty);
            foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(ui.bagSlots[0]))yield return null;
            Check("Clicking same source cancels without moving",storage.SourceIndex==-1 && BagCount(wood)==103);
            int gridHits=0,primary=0;tools.GridToolHit+=(k,c)=>gridHits++;tools.GridPrimaryAction+=(i,c)=>primary++;
            bag.Clear();farm.Slots.Clear();foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            for(int i=0;i<5;i++)
            {
                foreach(var _ in Tap((Key)((int)Key.Digit1+i)))yield return null;
                foreach(var _ in WorldClick())yield return null;
            }
            Check("Storage blocks all four tools and seed primary click even outside panel",gridHits==0 && primary==0 && !tools.IsActing && field.soilTilemap.GetUsedTilesCount()==0);
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in Click(ui.hotbarSlots[0]))yield return null;foreach(var _ in Click(storage.chestSlots[0]))yield return null;
            Check("Hotbar view routes to player side; stored selected tool immediately disappears",bag.GetSlot(0).IsEmpty && farm.Slots.GetSlot(0).Item.toolKind==ToolKind.Axe && !ui.hotbarSlots[0].icon.enabled);
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in Click(ui.bagSlots[4],false,true))yield return null;
            Check("Stored seed immediately disappears from shared hotbar",bag.GetSlot(4).IsEmpty && !ui.hotbarSlots[4].icon.enabled && Count(farm.Slots,field.crops[0].seedItem)==16);
            foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            Check("After close, stored tool/seed hotbar slots act empty and cannot swing or plant",!tools.IsActing && gridHits==0 && primary==2 && field.soilTilemap.GetUsedTilesCount()==0 &&
                Count(farm.Slots,field.crops[0].seedItem)==16);
            foreach(var _ in Tap(Key.E))yield return null;
            // G never uses the chest selection or chest array.
            bag.Clear();farm.Slots.Clear();bag.AddItem(wood,5);farm.Slots.AddItem(stone,18);
            foreach(var _ in Click(storage.chestSlots[0],true))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;
            int groundWoodBefore=WorldCount(wood);
            foreach(var _ in Tap(Key.G))yield return null;
            Check("G during chest selection drops only player's selected hotbar",BagCount(wood)==4 && WorldCount(wood)==groundWoodBefore+1 && Count(farm.Slots,stone)==18);
            foreach(var _ in Tap(Key.G,true))yield return null;
            Check("Shift+G still drops player remainder, never chest stack",BagCount(wood)==0 && WorldCount(wood)==groundWoodBefore+5 && Count(farm.Slots,stone)==18);
            foreach(var _ in WalkTo(new Vector2(28,62.9f)))yield return null;
            Check("Walking away auto-closes storage, cancels selection, restores original layout",!storage.IsOpen && !ui.IsOpen && storage.SourceIndex==-1 && UnityEditor.EditorJsonUtility.ToJson(ui.panel.transform)==bagLayout);
            foreach(var _ in Tap(Key.I))yield return null;foreach(var _ in Tap(Key.F7))yield return null;foreach(var _ in Tap(Key.F6))yield return null;
            foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(ui.bagSlots[8]))yield return null;
            foreach(var _ in Click(ui.bagSlots[3],true))yield return null;foreach(var _ in Click(ui.bagSlots[23]))yield return null;
            Check("Ordinary single bag still moves whole99 and splits odd ore5 to3+2",!storage.IsOpen && bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Count==99 && bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            foreach(var _ in Tap(Key.Tab))yield return null;

            // Actual axe/pickaxe → automatic pickup → real chest mouse transfer.
            farm.Slots.Clear();foreach(var _ in ResetAt(new Vector2(20,62.9f)))yield return null;
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;
            var oak=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(20,64));
            for(int i=0;i<4;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            int gatheredWood=BagCount(wood);
            Check("Actual axe produces picked wood and stump",oak.Stage==ResourceStage.Stump && gatheredWood>=4 && gatheredWood<=6);
            foreach(var _ in WalkTo(new Vector2(23,62.9f)))yield return null;foreach(var _ in OpenAt(farm))yield return null;
            int slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==wood);
            foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;
            Check("Actually gathered wood enters farm chest via Shift mouse",Count(farm.Slots,wood)==gatheredWood && BagCount(wood)==0);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(24,57));
            for(int i=0;i<2;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            int gatheredStone=BagCount(stone);Check("Actual pickaxe mining still picks stone",rock==null && gatheredStone>=2 && gatheredStone<=3);
            foreach(var _ in OpenAt(farm))yield return null;slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==stone);
            foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            Check("Actually mined stone enters farm chest independently of wood",Count(farm.Slots,stone)==gatheredStone && Count(farm.Slots,wood)==gatheredWood);
            // Real farming input, actual E overnight, then crop pickup and mouse deposit.
            foreach(var _ in ResetAt(new Vector2(40.5f,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;
            var cell=new Vector3Int(40,64,0);
            foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            field.TryGetCell(cell,out var planted);
            Check("World input restored: real Hoe/Seed/Can plant wet Parsnip",planted.tilled && planted.watered && planted.crop==field.crops[0] && BagCount(field.crops[0].seedItem)==15);
            foreach(var _ in WalkTo(new Vector2(35.5f,63.5f)))yield return null;foreach(var _ in WalkTo(new Vector2(26,63.6f)))yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;int day=clock.Day;string retained=Snapshot(farm.Slots);
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;
            field.TryGetCell(cell,out planted);
            Check("Original real E sleep advances crop once without clearing farm storage",clock.Day==day+1 && planted.growthDays==1 && !planted.watered && Snapshot(farm.Slots)==retained && !fade.IsTransitioning);
            fade.enabled=false;for(int i=0;i<3;i++){field.Water(cell);clock.AdvanceToNextDay();}fade.enabled=true;
            foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.I))yield return null;foreach(var _ in Click(ui.bagSlots[0]))yield return null;foreach(var _ in Click(ui.bagSlots[8]))yield return null;foreach(var _ in Tap(Key.Tab))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in WalkTo(field.grid.GetCellCenterWorld(cell)))yield return null;yield return null;
            Check("Real empty-hand farm harvest still enters original inventory",BagCount(field.crops[0].harvestItem)==1);
            foreach(var _ in OpenAt(farm))yield return null;slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==field.crops[0].harvestItem);
            foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;
            Check("Actual harvested Parsnip stores alongside gathered materials",Count(farm.Slots,field.crops[0].harvestItem)==1 && Count(farm.Slots,wood)==gatheredWood && Count(farm.Slots,stone)==gatheredStone);
            Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Assets/Docs/Step07/Chest_Open_Play.png");yield return null;
            string farmState=Snapshot(farm.Slots);
            // Walk actual collision route from farm to the existing beach crate; no remote-open helper.
            foreach(var _ in WalkTo(new Vector2(23.5f,62.5f)))yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(69,23));
            Check("Actual collider map retains walkable farm-to-beach route",route.Count>0);
            foreach(var point in route)foreach(var _ in WalkTo(point))yield return null;
            foreach(var _ in WalkTo(new Vector2(69,23.9f)))yield return null;SetKey(Key.W);yield return null;SetKey();yield return null;
            foreach(var _ in Tap(Key.E))yield return null;
            Check("Actual peninsula walk and E opens independent initially empty beach chest",storage.IsOpen && storage.Current==beach && Count(beach.Slots,stone)==0 && Snapshot(farm.Slots)==farmState && body.position.y<26);
            foreach(var _ in Tap(Key.F6))yield return null;slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==stone);int beachStone=BagCount(stone);
            foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;
            Check("Beach chest holds its own stone; farm contents do not change",Count(beach.Slots,stone)==beachStone && beachStone==18 && Snapshot(farm.Slots)==farmState && Count(beach.Slots,wood)==0);
            Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Assets/Docs/Step07/Beach_Chest_Play.png");yield return null;
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Beach reopen retains own contents and title",storage.Current==beach && storage.chestTitle.text=="BEACH CHEST" && Count(beach.Slots,stone)==18 && Snapshot(farm.Slots)==farmState);
            foreach(var _ in Tap(Key.Escape))yield return null;
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W))yield return null;
                foreach(var _ in Tap(Key.E))yield return null;Check("Original NPC E target unaffected: "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line) && !storage.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            // Existing full/partial WorldItem pickup still uses the player, never storage.
            foreach(var _ in ResetAt(new Vector2(42.5f,63.5f)))yield return null;bag.AddItem(crystal,24);spawner.Spawn(wood,5,body.position);
            foreach(var _ in Wait(.4f))yield return null;
            Check("Full player bag leaves world stack despite free chest capacity",WorldCount(wood)==5 && BagCount(wood)==0 && Snapshot(farm.Slots)==farmState);
            bag.TryRemoveFromSlot(0,1,out _);bag.AddItem(wood,98);foreach(var _ in Wait(.4f))yield return null;
            Check("Partial physical pickup takes1 and keeps4, no overflow into chest",BagCount(wood)==99 && WorldCount(wood)==4 && Snapshot(farm.Slots)==farmState);
            bag.TryRemoveFromSlot(1,1,out _);foreach(var _ in Wait(.4f))yield return null;
            Check("Freeing slot retries remaining pickup without movement",BagCount(wood)==103 && WorldCount(wood)==0);
            foreach(var _ in OpenAt(farm))yield return null;
            Check("Farm reopened after beach transit retains all gathered items",Snapshot(farm.Slots)==farmState && storage.Current==farm);
            foreach(var _ in Tap(Key.Escape))yield return null;
            Check("Final close restores single-bag transform exactly",UnityEditor.EditorJsonUtility.ToJson(ui.panel.transform)==bagLayout && !ui.IsOpen);
            File.AppendAllText(Report,"\n精确堆叠边界的初始存量由公开 API 设置；转移检查均经真实合成 Mouse/Keyboard、InputSystemUIInputModule 与 GraphicRaycaster。开箱走原 E/Collider2D，不调用 Interact。农场至海滩走实际碰撞路线；资源/作物回归的准备站位由 Editor 辅助设置。作物额外三天调用正常 GameTime.AdvanceToNextDay，真实 E 睡觉另行验证。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;
            var chests=UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None);var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var time=UnityEngine.Object.FindFirstObjectByType<GameTime>();
            Check("Second Play restores both empty independent chests and closed original UI",chests.Length==2 && chests.All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)) &&
                chests[0].Slots!=chests[1].Slots && !ui.storageUI.IsOpen && !ui.IsOpen && ui.panel.transform.parent==ui.transform);
            Check("Second Play restores empty bag, un-tilled field, date/presets and all resources",Empty() && field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 && time.Day==1 && time.Season==Season.Spring &&
                World().Length==3 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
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
