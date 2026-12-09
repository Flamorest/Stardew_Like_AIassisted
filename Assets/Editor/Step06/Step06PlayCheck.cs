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
    public static class Step06PlayCheck
    {
        const string Running="FarmLab.Step06.Check", Pass="FarmLab.Step06.Pass", Failures="FarmLab.Step06.Failures";
        const string Report="Assets/Docs/Step06/PLAYMODE_VALIDATION.md";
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
        static Step06PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 06 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step06Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 06 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step06CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step06CheckMouse");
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
                    Debug.Log("STEP06_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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

        static FarmField field;
        static GameTime clock;
        static Vector3Int C(int x,int y) => new Vector3Int(x,y,0);
        static FarmCell S(Vector3Int cell) { field.TryGetCell(cell,out var state); return state; }
        static void Grow(Vector3Int cell,int days)
        {
            for(int i=0;i<days;i++) { field.Water(cell); clock.AdvanceToNextDay(); }
        }
        static SpriteRenderer CropVisual(Vector3Int cell) => field.cropVisuals.Find("Crop_"+cell.x+"_"+cell.y)?.GetComponent<SpriteRenderer>();
        static IEnumerable<int> Aim(Vector3Int cell,Key facing)
        {
            foreach(var _ in Tap(facing)) yield return 0;
            var body=bag.GetComponent<Rigidbody2D>();
            body.position=(Vector2)field.grid.GetCellCenterWorld(cell)-bag.GetComponent<PlayerMovement2D>().FacingVector;
            body.linearVelocity=Vector2.zero; Physics2D.SyncTransforms(); yield return 0;
        }
        static IEnumerable<int> Swing(Vector3Int cell,Key facing,int slot)
        {
            foreach(var _ in Aim(cell,facing)) yield return 0;
            foreach(var _ in Tap((Key)((int)Key.Digit1+slot))) yield return 0;
            foreach(var _ in WorldClick()) yield return 0;
            foreach(var _ in Wait(.36f)) yield return 0;
        }
        static IEnumerator Exercise()
        {
            field=UnityEngine.Object.FindFirstObjectByType<FarmField>(); clock=field.clock; clock.IsPaused=true;
            var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            var hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>(); var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();
            var body=bag.GetComponent<Rigidbody2D>(); var tools=field.tools; var movement=bag.GetComponent<PlayerMovement2D>();
            var parsnip=field.crops[0];var strawberry=field.crops[1];var blueberry=field.crops[2];var pumpkin=field.crops[3];
            Check("Initial field is un-tilled; bag empty; original 3 world items, clock, 58 resources",Empty() && World().Length==3 && field.soilTilemap.GetUsedTilesCount()==0 &&
                field.cropVisuals.childCount==0 && !S(C(38,62)).tilled && clock.Season==Season.Spring && clock.Day==1 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58);
            foreach(var _ in ResetAt(new Vector2(42.5f,63.5f))) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null; foreach(var _ in Tap(Key.F9)) yield return null;
            Check("Actual F8 keeps four tools and F9 adds 16 of each seed in slots 5-8",bag.GetSlot(0).Item.toolKind==ToolKind.Axe && bag.GetSlot(3).Item.toolKind==ToolKind.WateringCan &&
                field.crops.Select((c,i)=>bag.GetSlot(i+4).Item==c.seedItem && bag.GetSlot(i+4).Count==16).All(x=>x));
            bool bounds=true;
            foreach(var cell in new[]{C(37,62),C(50,69),C(38,61),C(49,70),new Vector3Int(40,65,1)})
                bounds &= !field.Contains(cell) && !field.Till(cell) && !field.Water(cell) && !field.TryPlant(cell,parsnip) && !field.TryHarvest(cell);
            Check("All four boundary edges plus wrong Z reject till/water/plant/harvest",bounds);
            Check("Watering un-tilled soil does nothing",!field.Water(C(45,65)) && !S(C(45,65)).watered);
            Key[] faces={Key.S,Key.D,Key.W,Key.A};
            for(int i=0;i<4;i++)
            {
                var cell=C(40+i,65);
                foreach(var _ in Swing(cell,faces[i],2)) yield return null;
                Check("Real Hoe animation hits forward Grid cell, facing "+i,tools.LastGridCell==cell && S(cell).tilled && !S(cell).watered && !tools.IsActing);
                foreach(var _ in Swing(cell,faces[i],3)) yield return null;
                Check("Real Can animation waters same forward Grid cell, facing "+i,tools.LastGridCell==cell && S(cell).watered);
            }
            var timed=C(44,65);int hits=0;tools.GridToolHit+=(kind,cell)=>{if(cell==timed)hits++;};
            foreach(var _ in Aim(timed,Key.W)) yield return null; foreach(var _ in Tap(Key.Digit3)) yield return null;
            walking=true;var press=new Vector2(20,Screen.height-20);
            SetMouse(new MouseState {position=press}.WithButton(MouseButton.Left));yield return null;
            Check("Hoe has not tilled before 0.16s hit; action and movement locked",!S(timed).tilled && tools.IsActing && movement.ActionLocked);
            Vector2 locked=body.position;int direction=movement.Facing;
            SetKey(Key.D);SetMouse(new MouseState {position=press});yield return null;
            SetMouse(new MouseState {position=press}.WithButton(MouseButton.Left));yield return null;
            foreach(var _ in Wait(.07f)) yield return null;
            Check("Rapid second click and movement cannot retarget/re-enter tool action",Vector2.Distance(body.position,locked)<.03f && movement.Facing==direction && !S(timed).tilled);
            SetKey();SetMouse(new MouseState {position=press});
            foreach(var _ in Wait(.35f)) yield return null;walking=false;
            Check("Hit event delivered once at animation frame; action unlocks",hits==1 && S(timed).tilled && !tools.IsActing && !movement.ActionLocked);
            Check("Repeated till/water is idempotent",!field.Till(timed) && field.Water(timed) && !field.Water(timed));
            for(int y=64;y<67;y++)for(int x=40;x<43;x++){field.Till(C(x,y));if((x+y)%2==0)field.Water(C(x,y));}
            foreach(var _ in Aim(C(44,64),Key.W)) yield return null;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step06/Soil_DryWet_Play.png");yield return null;
            Check("Actual 3x3 mixed soil occupies exact grid cells",Enumerable.Range(64,3).All(y=>Enumerable.Range(40,3).All(x=>field.soilTilemap.GetTile(C(x,y))==(S(C(x,y)).watered?field.wetTile:field.dryTile))));

            var plot=C(44,65);int before=BagCount(parsnip.seedItem),primary=0;tools.GridPrimaryAction+=(item,cell)=>primary++;
            foreach(var _ in Aim(plot,Key.W)) yield return null;
            foreach(var _ in Click(ui.hotbarSlots[4])) yield return null;
            Check("Actual hotbar click selects seed without planting through UI",bag.SelectedHotbar==4 && primary==0 && S(plot).crop==null && BagCount(parsnip.seedItem)==before);
            foreach(var _ in Tap(Key.I)) yield return null;foreach(var _ in WorldClick()) yield return null;
            Check("Backpack-open world click blocks farming input",primary==0 && S(plot).crop==null);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in WorldClick()) yield return null;
            Check("Real selected-seed click plants once and removes exactly one seed",S(plot).crop==parsnip && BagCount(parsnip.seedItem)==before-1 && primary==1 && !tools.IsActing);
            foreach(var _ in WorldClick()) yield return null;
            Check("Repeated planting occupied plot consumes no seed",BagCount(parsnip.seedItem)==before-1 && S(plot).growthDays==0);
            var untouched=C(45,65);
            Check("Un-tilled/out-of-season API planting does not consume seeds",!field.TryPlant(untouched,parsnip) && !field.TryPlant(C(40,64),blueberry) && BagCount(parsnip.seedItem)==before-1 && BagCount(blueberry.seedItem)==16);
            field.Till(untouched);bag.TryRemoveItem(parsnip.seedItem,BagCount(parsnip.seedItem));
            Check("Insufficient seed is atomic even on an otherwise valid tilled plot",!field.TryPlant(untouched,parsnip) && S(untouched).crop==null);
            var wood=Step02Setup.Item("wood");bag.AddItem(wood,1);bag.SelectHotbar(4);
            foreach(var _ in Aim(untouched,Key.W)) yield return null;foreach(var _ in WorldClick()) yield return null;
            Check("Ordinary material click cannot plant/harvest or start a tool",S(untouched).crop==null && BagCount(wood)==1 && !tools.IsActing);
            foreach(var _ in Swing(plot,Key.W,2)) yield return null;
            Check("Hoe on planted plot preserves crop and does not harvest",S(plot).crop==parsnip && S(plot).growthDays==0);
            fade.enabled=false;clock.AdvanceToNextDay();
            // plot was wet from the tool check. Verify precisely one day, then a dry day.
            Check("Previously watered plot grows one day then becomes dry",S(plot).growthDays==1 && !S(plot).watered);
            clock.AdvanceToNextDay();
            Check("Un-watered next day does not grow; maturity remains false",S(plot).growthDays==1 && !S(plot).IsMature);
            foreach(var _ in Swing(plot,Key.W,3)) yield return null;
            fade.enabled=true;int day=clock.Day,events=0;clock.DayChanged+=()=>events++;
            foreach(var _ in WalkTo(new Vector2(35.5f,63.6f))) yield return null;
            foreach(var _ in WalkTo(new Vector2(26,63.6f))) yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;
            foreach(var _ in Tap(Key.E)) yield return null;
            Check("Real E sleep uses DayChanged once and grows watered crop once",clock.Day==day+1 && events==1 && S(plot).growthDays==2 && !S(plot).watered && fade.IsTransitioning);
            foreach(var _ in Tap(Key.E)) yield return null;
            Check("Repeated sleep E during transition cannot double-grow",clock.Day==day+1 && S(plot).growthDays==2);
            foreach(var _ in Wait(.7f)) yield return null;
            Check("Sleep fade clears and HUD is refreshed",!fade.IsTransitioning && fade.overlay.alpha==0 && hud.dateText.text.Contains("Day "+clock.Day));
            fade.enabled=false;clock.IsPaused=true;Grow(plot,2);
            Check("Parsnip matures after exactly 4 watered days",S(plot).growthDays==4 && S(plot).IsMature && CropVisual(plot).sprite==parsnip.stages.Last());
            // Staggered spring plots, using normal DayChanged rather than writing farming state.
            var young=C(42,67);var seed=C(43,67);field.Till(young);bag.AddItem(parsnip.seedItem,2);field.TryPlant(young,parsnip);Grow(young,2);field.Till(seed);field.TryPlant(seed,parsnip);
            foreach(var _ in Aim(C(45,65),Key.W)) yield return null;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step06/Crop_Growth_Play.png");yield return null;
            Check("Different real growth ages show distinct full sprites at common foot pivots",CropVisual(seed).sprite!=CropVisual(young).sprite && CropVisual(young).sprite!=CropVisual(plot).sprite &&
                CropVisual(plot).sortingOrder==FootSorting.Order(field.grid.GetCellCenterWorld(plot).y));
            foreach(var _ in Aim(plot,Key.S)) yield return null;
            Check("Player behind a mature crop has lower render order",bag.GetComponent<SpriteRenderer>().sortingOrder<CropVisual(plot).sortingOrder);
            foreach(var _ in Aim(plot,Key.W)) yield return null;
            Check("Player in front of a mature crop has higher render order",bag.GetComponent<SpriteRenderer>().sortingOrder>CropVisual(plot).sortingOrder);
            foreach(var _ in ResetAt(new Vector2(44.5f,64.5f))) yield return null;
            foreach(var _ in Aim(plot,Key.W)) yield return null;foreach(var _ in Tap(Key.Digit1)) yield return null;
            foreach(var _ in WorldClick()) yield return null;foreach(var _ in WorldClick()) yield return null;
            Check("Actual empty-hand click harvests Parsnip once; tilled soil remains",S(plot).crop==null && S(plot).tilled && BagCount(parsnip.harvestItem)+WorldCount(parsnip.harvestItem)==1);
            foreach(var _ in WalkTo(field.grid.GetCellCenterWorld(plot))) yield return null;yield return null;
            Check("Harvest drop enters original inventory through actual physics pickup",BagCount(parsnip.harvestItem)==1 && WorldCount(parsnip.harvestItem)==0);

            var berryCell=C(46,65);field.Till(berryCell);bag.AddItem(strawberry.seedItem,1);field.TryPlant(berryCell,strawberry);
            Grow(berryCell,7);Check("Strawberry not mature at 7 wet days",!S(berryCell).IsMature);Grow(berryCell,1);
            int total=BagCount(strawberry.harvestItem)+WorldCount(strawberry.harvestItem);
            Check("Strawberry day 8 harvest enters fruitless regrowth, rejects repeat harvest",field.TryHarvest(berryCell) && !field.TryHarvest(berryCell) && S(berryCell).crop==strawberry &&
                S(berryCell).regrowing && S(berryCell).regrowProgress==0 && CropVisual(berryCell).sprite==strawberry.regrowSprite && BagCount(strawberry.harvestItem)+WorldCount(strawberry.harvestItem)==total+1);
            clock.AdvanceToNextDay();Check("Un-watered regrowth does not progress",S(berryCell).regrowProgress==0);
            Grow(berryCell,3);Check("Strawberry cannot re-harvest before 4 wet days",!field.TryHarvest(berryCell) && !S(berryCell).IsMature);
            Grow(berryCell,1);Check("Strawberry re-harvests once after 4 wet days",S(berryCell).IsMature && field.TryHarvest(berryCell) && !field.TryHarvest(berryCell));
            // Subscription lifecycle: no processing while disabled, exactly one callback after re-enable.
            field.Water(berryCell);field.enabled=false;clock.AdvanceToNextDay();
            Check("Disabled field unsubscribes from DayChanged",S(berryCell).regrowProgress==0 && S(berryCell).watered);
            field.enabled=true;clock.AdvanceToNextDay();
            Check("Re-enabled field subscribes once without losing runtime array",S(berryCell).regrowProgress==1 && !S(berryCell).watered);
            Step05Validation.SetState(clock,1,Season.Spring,28,1550);field.Water(berryCell);clock.AdvanceToNextDay();
            Check("True Spring-to-Summer rollover clears spring crops once but retains dry tilled soil",clock.Season==Season.Summer && S(berryCell).crop==null && S(berryCell).tilled && !S(berryCell).watered && S(young).crop==null);
            var blueCell=C(47,65);field.Till(blueCell);bag.AddItem(blueberry.seedItem,1);field.TryPlant(blueCell,blueberry);Grow(blueCell,13);
            foreach(var _ in ResetAt(new Vector2(44.5f,63.5f))) yield return null;
            var crystal=Step02Setup.Item("test_crystal");bag.AddItem(crystal,24);
            total=BagCount(blueberry.harvestItem)+WorldCount(blueberry.harvestItem);
            Check("Full-inventory harvest API yields exactly 3 Blueberries and consumes maturity first",field.TryHarvest(blueCell) && !field.TryHarvest(blueCell) &&
                BagCount(blueberry.harvestItem)+WorldCount(blueberry.harvestItem)==total+3 && WorldCount(blueberry.harvestItem)==3);
            // Empty-hotbar input and all-24-slots-full cannot coexist. The full-bag branch is an API check; trigger retry below is real physics.
            foreach(var _ in WalkTo(field.grid.GetCellCenterWorld(blueCell))) yield return null;foreach(var _ in Wait(.4f)) yield return null;
            Check("Actual full bag leaves all 3 produce on ground",BagCount(blueberry.harvestItem)==0 && WorldCount(blueberry.harvestItem)==3);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step06/Harvest_Play.png");yield return null;
            bag.TryRemoveFromSlot(0,1,out _);foreach(var _ in Wait(.4f)) yield return null;
            Check("Freeing a slot while stationary triggers existing pickup retry, conserving 3",BagCount(blueberry.harvestItem)==3 && WorldCount(blueberry.harvestItem)==0);
            Grow(blueCell,3);Check("Blueberry remains fruitless for first 3 regrowth days",!S(blueCell).IsMature && CropVisual(blueCell).sprite==blueberry.regrowSprite);
            Grow(blueCell,1);Check("Blueberry second harvest adds exactly 3 and cannot duplicate",field.TryHarvest(blueCell) && !field.TryHarvest(blueCell) && BagCount(blueberry.harvestItem)+WorldCount(blueberry.harvestItem)==6);
            Step05Validation.SetState(clock,1,Season.Summer,28,1550);clock.AdvanceToNextDay();
            Check("Summer-to-Fall clears Blueberry regrowth plant",clock.Season==Season.Fall && S(blueCell).crop==null);
            var pumpkinCell=C(48,65);field.Till(pumpkinCell);bag.Clear();bag.AddItem(pumpkin.seedItem,1);field.TryPlant(pumpkinCell,pumpkin);Grow(pumpkinCell,12);
            Check("Pumpkin not mature at 12 wet days",!S(pumpkinCell).IsMature);Grow(pumpkinCell,1);
            var savedParent=spawner.itemParent;spawner.itemParent=null;
            bool errorLogged=false;Application.LogCallback observer=(condition,trace,type)=>{if(type==LogType.Error && condition.Contains("cannot spawn harvest"))errorLogged=true;};
            Application.logMessageReceived+=observer;bool rejected=!field.TryHarvest(pumpkinCell);Application.logMessageReceived-=observer;spawner.itemParent=savedParent;
            Check("Broken Spawner logs explicit error and preserves mature crop",rejected && errorLogged && S(pumpkinCell).IsMature);
            Check("Pumpkin harvest clears only crop once; soil remains tilled",field.TryHarvest(pumpkinCell) && !field.TryHarvest(pumpkinCell) && S(pumpkinCell).crop==null && S(pumpkinCell).tilled &&
                BagCount(pumpkin.harvestItem)+WorldCount(pumpkin.harvestItem)==1);
            Step05Validation.SetState(clock,1,Season.Fall,28,1550);clock.AdvanceToNextDay();bag.AddItem(pumpkin.seedItem,1);
            Check("Winter rejects all four species without seed loss",field.crops.All(c=>!c.Allows(clock.Season)) && !field.TryPlant(pumpkinCell,pumpkin) && BagCount(pumpkin.seedItem)==1);

            // Automatic overnight and old systems regression, using existing runtime entry points.
            Step05Validation.SetState(clock,1,Season.Spring,1,1550);fade.enabled=true;clock.IsPaused=false;day=clock.Day;clock.AdvanceTime(1);
            Check("Automatic 02:00 uses same next day and fade",clock.Day==day+1 && clock.Hour==6 && fade.IsTransitioning);
            foreach(var _ in Wait(.85f)) yield return null;clock.IsPaused=true;
            Check("Morning HUD/tint/fade remain correct",hud.timeText.text=="06:00" && tint.shade.color.a==0 && !fade.IsTransitioning);
            foreach(var _ in ResetAt(new Vector2(20,62.9f))) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W)) yield return null;foreach(var _ in Tap(Key.Digit1)) yield return null;
            var oak=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(20,64));
            for(int i=0;i<4;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Old axe harvests Oak to stump, using original wood drops",oak.Stage==ResourceStage.Stump && BagCount(wood)+WorldCount(wood)>=4 && BagCount(wood)+WorldCount(wood)<=6);
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;
            var rock=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(24,57));
            for(int i=0;i<2;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Old pickaxe mining and automatic stone pickup work",rock==null && BagCount(Step02Setup.Item("stone"))>=2);
            foreach(var _ in ResetAt(new Vector2(42.5f,63.5f)))yield return null;foreach(var _ in Tap(Key.F6))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;int woodBefore=BagCount(wood);foreach(var _ in Tap(Key.G))yield return null;
            Check("G still removes exactly one selected material and locks pickup",BagCount(wood)==woodBefore-1 && WorldCount(wood)==1);
            int slotCount=bag.GetSlot(0).Count;foreach(var _ in Tap(Key.G,true))yield return null;
            Check("Shift+G still removes exact selected-slot remainder",bag.GetSlot(0).IsEmpty && WorldCount(wood)==slotCount+1);
            foreach(var _ in Tap(Key.I))yield return null;foreach(var _ in Click(ui.bagSlots[1]))yield return null;foreach(var _ in Click(ui.bagSlots[8]))yield return null;
            Check("Original backpack click transfer remains functional",bag.GetSlot(1).IsEmpty && bag.GetSlot(8).Item==wood && bag.GetSlot(8).Count==21);
            foreach(var _ in Tap(Key.Tab))yield return null;
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W))yield return null;
                foreach(var _ in Tap(Key.E))yield return null;Check("Existing NPC E dialogue: "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line));foreach(var _ in Tap(Key.Escape))yield return null;
            }
            File.AppendAllText(Report,"\n满包收获通过 TryHarvest API 覆盖（24 格占满时不存在可选空快捷栏）；正常空手收获另由真实鼠标验证。满包保留、释放格后拾取均走真实物理。批量生长使用 Water + GameTime.AdvanceToNextDay，未直接改农业数组；正常 E 睡觉路径单独经过真实输入验证。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;
            field=UnityEngine.Object.FindFirstObjectByType<FarmField>();clock=field.clock;
            Check("Second Play restores empty 12x8 un-tilled field and no crop visuals",field.width==12 && field.height==8 && field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 &&
                Enumerable.Range(62,8).All(y=>Enumerable.Range(38,12).All(x=>!S(C(x,y)).tilled && S(C(x,y)).crop==null)));
            Check("Second Play restores empty bag, date, presets, original resources and crop SO values",Empty() && World().Length==3 && clock.Year==1 && clock.Season==Season.Spring && clock.Day==1 &&
                field.crops.Select(c=>c.matureDays).SequenceEqual(new[]{4,8,13,13}) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
