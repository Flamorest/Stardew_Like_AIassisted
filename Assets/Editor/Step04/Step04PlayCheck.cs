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
    public static class Step04PlayCheck
    {
        const string Running="FarmLab.Step04.Check", Pass="FarmLab.Step04.Pass", Failures="FarmLab.Step04.Failures";
        const string Report="Assets/Docs/Step04/PLAYMODE_VALIDATION.md";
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
        static Step04PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 04 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step04Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 04 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step04CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step04CheckMouse");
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
                    Debug.Log("STEP04_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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
        static GatherableResource Resource(string kind) => UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None)
            .Where(r=>r.name==kind && r.Stage==ResourceStage.Whole).OrderBy(r=>Vector2.Distance(r.transform.position,new Vector2(31,63))).First();
        static int Total(string id) { var item=Step02Setup.Item(id); return BagCount(item)+WorldCount(item); }
        static IEnumerable<int> AimAt(GatherableResource target)
        {
            var point=(Vector2)target.transform.position+Vector2.down*1.15f;
            foreach(var _ in FaceAt(point,Key.W)) yield return 0;
        }
        static IEnumerable<int> Swing()
        {
            foreach(var _ in WorldClick()) yield return 0;
            foreach(var _ in Wait(.38f)) yield return 0;
        }
        static IEnumerator Exercise()
        {
            var body=bag.GetComponent<Rigidbody2D>(); var tool=bag.GetComponent<PlayerToolController>();
            var movement=bag.GetComponent<PlayerMovement2D>(); var renderer=bag.GetComponent<SpriteRenderer>();
            var wood=Step02Setup.Item("wood"); var stone=Step02Setup.Item("stone"); var ore=Step02Setup.Item("ore");
            var crystal=Step02Setup.Item("test_crystal");
            Check("Initial empty bag, original presets and intact resources",Empty() && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
            foreach(var _ in ResetAt(new Vector2(20,62.9f))) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;
            Check("F8 retains ordinary four-tool hotbar",Enumerable.Range(0,4).All(i=>bag.GetSlot(i).Item.id==Step03Setup.ToolIds[i]));
            var oak=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Single(r=>(Vector2)r.transform.position==new Vector2(20,64));
            var oakShape=oak.GetComponent<BoxCollider2D>(); var oakVisual=oak.GetComponent<SpriteRenderer>();
            Sprite wholeSprite=oakVisual.sprite; Vector2 wholeSize=oakShape.size; Vector3 foot=oak.transform.position;
            foreach(var _ in AimAt(oak)) yield return null;
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            foreach(var _ in Swing()) yield return null;
            Check("Wrong Pickaxe does not change Oak HP or drop anything",oak.RemainingHits==4 && Total("wood")==0 && oakVisual.color==Color.white);
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            walking=true;
            foreach(var _ in WorldClick()) yield return null;
            Check("Oak unchanged before native animation hit frame",oak.RemainingHits==4 && tool.IsActing);
            var locked=body.position; int facing=movement.Facing; SetKey(Key.D);
            // Two presses inside one active swing must still deliver just one hit.
            foreach(var _ in WorldClick()) yield return null;
            bool flash=false, stopped=true; float end=Time.time+.4f;
            while(Time.time<end)
            {
                if(tool.IsActing) { stopped &= Vector2.Distance(body.position,locked)<.03f && movement.Facing==facing; flash |= oakVisual.color!=Color.white; }
                else SetKey();
                yield return null;
            }
            SetKey(); walking=false;
            Check("Native third-frame callback decrements exactly once; movement/facing locked; flash visible",oak.RemainingHits==3 && stopped && flash && !tool.IsActing && !movement.ActionLocked);
            Check("Oak first hit keeps original tree sprite/collider and gives no loot",oakVisual.sprite==wholeSprite && oakShape.size==wholeSize && Total("wood")==0);
            foreach(var _ in AimAt(oak)) yield return null;
            for(int i=2;i<=3;i++)
            {
                foreach(var _ in Swing()) yield return null;
                Check("Oak hit "+i+" keeps full tree without loot",oak.RemainingHits==4-i && oak.Stage==ResourceStage.Whole && oakVisual.sprite==wholeSprite && Total("wood")==0);
            }
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step04/Tree_Before_Play.png"); yield return null;
            foreach(var _ in Swing()) yield return null;
            int treeWood=Total("wood");
            Check("Oak fourth hit -> same-foot stump, HP=2 and wood 4-6",oak.Stage==ResourceStage.Stump && oak.RemainingHits==2 && oak.transform.position==foot &&
                oakVisual.sprite==oak.stumpSprite && oakShape.size==oak.stumpColliderSize && oakShape.size.x*oakShape.size.y<wholeSize.x*wholeSize.y && treeWood>=4 && treeWood<=6);
            Check("Harvest drops use unlocked Step02 world items and can auto-enter bag",World().All(w=>w.BlockedOwner==null) && BagCount(wood)>0);
            body.position=(Vector2)foot+Vector2.down*2.25f; body.linearVelocity=Vector2.zero;
            Physics2D.SyncTransforms(); yield return null;
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step04/Tree_Stump_Play.png"); yield return null;
            foreach(var _ in AimAt(oak)) yield return null;
            foreach(var _ in Swing()) yield return null;
            Check("Stump first hit keeps stump and emits no new loot",oak.RemainingHits==1 && Total("wood")==treeWood);
            foreach(var _ in Swing()) yield return null;
            Check("Stump second hit removes object/collider and drops wood 1-3",oak==null && Total("wood")>=treeWood+1 && Total("wood")<=treeWood+3 &&
                Physics2D.OverlapCircleAll(foot+Vector3.up*.15f,.1f).All(c=>c.isTrigger || c.gameObject==bag.gameObject));
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step04/Tree_Cleared_Play.png"); yield return null;
            foreach(var _ in WalkTo((Vector2)foot+Vector2.up*.5f)) yield return null;
            Check("Player really walks through removed trunk",body.position.y>foot.y+.3f);

            var pine=Resource("Pine"); foreach(var _ in AimAt(pine)) yield return null;
            int pineBefore=Total("wood");
            for(int i=1;i<=5;i++)
            {
                foreach(var _ in Swing()) yield return null;
                Check("Pine hit "+i+" follows configured HP",i<5 ? pine.Stage==ResourceStage.Whole && pine.RemainingHits==5-i && Total("wood")==pineBefore :
                    pine.Stage==ResourceStage.Stump && pine.RemainingHits==2 && Total("wood")>=pineBefore+5 && Total("wood")<=pineBefore+7);
            }
            int pineWood=Total("wood");
            foreach(var _ in Swing()) yield return null; foreach(var _ in Swing()) yield return null;
            Check("Pine stump two hits remove it and drop 1-2 wood",pine==null && Total("wood")>=pineWood+1 && Total("wood")<=pineWood+2);
            foreach(string kind in new[]{"OakStump","PineStump"})
            {
                var stump=Resource(kind); foreach(var _ in AimAt(stump)) yield return null; int before=Total("wood");
                foreach(var _ in Swing()) yield return null;
                Check("Existing "+kind+" survives first hit",stump!=null && stump.RemainingHits==1 && Total("wood")==before);
                foreach(var _ in Swing()) yield return null;
                Check("Existing "+kind+" clears after second hit",stump==null && Total("wood")>=before+1 && Total("wood")<=before+(kind=="OakStump" ? 3 : 2));
            }
            var rock=Resource("Stone"); foreach(var _ in AimAt(rock)) yield return null;
            Vector2 rockFoot=rock.transform.position; int stoneBefore=Total("stone");
            foreach(var _ in Swing()) yield return null;
            Check("Wrong Axe cannot damage Stone",rock.RemainingHits==2 && Total("stone")==stoneBefore);
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            foreach(var _ in Swing()) yield return null;
            Check("Stone first hit preserves collision, no loot",rock.RemainingHits==1 && rock.GetComponent<Collider2D>().enabled && Total("stone")==stoneBefore);
            foreach(var _ in Swing()) yield return null;
            Check("Stone second hit removes collision and yields 2-3 stone",rock==null && Total("stone")>=stoneBefore+2 && Total("stone")<=stoneBefore+3);
            foreach(var _ in WalkTo(rockFoot+Vector2.up*.5f)) yield return null;
            Check("Player really walks through broken stone",body.position.y>rockFoot.y+.3f);
            var mineral=Resource("Ore"); foreach(var _ in AimAt(mineral)) yield return null;
            stoneBefore=Total("stone"); int oreBefore=Total("ore");
            for(int i=1;i<=3;i++)
            {
                foreach(var _ in Swing()) yield return null;
                Check("Ore hit "+i+" follows configured three-hit threshold",i<3 ? mineral.RemainingHits==3-i && Total("ore")==oreBefore && Total("stone")==stoneBefore :
                    mineral==null && Total("ore")>=oreBefore+1 && Total("ore")<=oreBefore+2 && Total("stone")>=stoneBefore+1 && Total("stone")<=stoneBefore+2);
            }
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            var weed=Resource("Weed"); foreach(var _ in AimAt(weed)) yield return null;
            weed.drops[0].probability=1; int fiberBefore=Total("fiber");
            foreach(var _ in Swing()) yield return null;
            Check("Weed real Axe swing clears trigger and drops 1-2 fiber at test probability=1",weed==null && Total("fiber")>=fiberBefore+1 && Total("fiber")<=fiberBefore+2);
            weed=Resource("Weed"); foreach(var _ in AimAt(weed)) yield return null; weed.drops[0].probability=0; fiberBefore=Total("fiber");
            foreach(var _ in Swing()) yield return null;
            Check("Weed probability=0 clears with no fiber",weed==null && Total("fiber")==fiberBefore);

            // Exercise final-settlement guard before deferred Destroy can run; ordinary play uses Swing above.
            var guard=Resource("Stone"); int oldStone=Total("stone");
            guard.drops[0].minCount=guard.drops[0].maxCount=3;
            guard.OnToolHit(ToolKind.Pickaxe); guard.OnToolHit(ToolKind.Pickaxe);
            Check("Final settlement disables target/visual/collider synchronously",guard.Stage==ResourceStage.Removed && !guard.Accepts(ToolKind.Pickaxe) &&
                !guard.GetComponent<Collider2D>().enabled && !guard.GetComponent<SpriteRenderer>().enabled);
            guard.OnToolHit(ToolKind.Pickaxe); guard.OnToolHit(ToolKind.Pickaxe);
            Check("Repeated same-frame calls cannot duplicate final loot",Total("stone")==oldStone+3);
            yield return null;

            // Existing resource, actual animation + actual pickup triggers: full then one free capacity.
            var full=Resource("Stone"); foreach(var _ in AimAt(full)) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null;
            bag.AddItem(Step02Setup.Item("pickaxe"),1); bag.AddItem(stone,98); bag.AddItem(crystal,22);
            full.drops[0].minCount=full.drops[0].maxCount=3;
            foreach(var _ in Tap(Key.Digit1)) yield return null;
            foreach(var _ in Swing()) yield return null; foreach(var _ in Swing()) yield return null;
            foreach(var _ in Wait(.3f)) yield return null;
            Check("Partial real harvest pickup fills 98->99 and leaves exactly two on ground",full==null && BagCount(stone)==99 && World().Any(w=>w.Item==stone && w.Count==2));
            var remainder=World().First(w=>w.Item==stone && w.Count==2); Vector2 pickup=remainder.transform.position;
            bag.TryRemoveItem(crystal,1);
            foreach(var _ in WalkTo(pickup)) yield return null;
            foreach(var _ in Wait(.2f)) yield return null;
            Check("Freed slot automatically collects remaining harvest",BagCount(stone)==101 && !World().Any(w=>w.Item==stone && w.Count==2));
            full=Resource("Stone"); foreach(var _ in AimAt(full)) yield return null;
            bag.Clear(); bag.AddItem(Step02Setup.Item("pickaxe"),1); bag.AddItem(crystal,23);
            full.drops[0].minCount=full.drops[0].maxCount=3;
            foreach(var _ in Swing()) yield return null; foreach(var _ in Swing()) yield return null;
            foreach(var _ in Wait(.2f)) yield return null;
            Check("Full inventory retains all three harvested stone in world",BagCount(stone)==0 && World().Any(w=>w.Item==stone && w.Count==3));
            bag.TryRemoveItem(crystal,1);
            foreach(var _ in Wait(.3f)) yield return null;
            Check("Stationary full-bag retry picks loot when capacity opens",BagCount(stone)==3);
            foreach(var _ in Tap(Key.Digit2)) yield return null;
            int acquired=BagCount(stone),worldBefore=WorldCount(stone);
            foreach(var _ in Tap(Key.G)) yield return null;
            Check("G re-drops gathered stone and locks immediate repick",BagCount(stone)==acquired-1 && WorldCount(stone)==worldBefore+1);
            foreach(var _ in Tap(Key.G,true)) yield return null;
            Check("Shift+G drops the rest of the selected gathered stack",BagCount(stone)==0 && WorldCount(stone)==worldBefore+acquired);
            var here=body.position;
            foreach(var _ in WalkTo(here+Vector2.right*2.5f)) yield return null;
            foreach(var _ in WalkTo(here)) yield return null;
            yield return null;
            Check("Leave-return physics picks gathered materials back up once",BagCount(stone)==acquired);

            foreach(var _ in ResetAt(new Vector2(40.5f,64.5f))) yield return null;
            foreach(var _ in Tap(Key.F8)) yield return null;
            int cells=0; tool.GridToolHit+=(kind,cell)=>cells++;
            foreach(var _ in Tap(Key.Digit3)) yield return null;
            foreach(var _ in Swing()) yield return null;
            foreach(var _ in Tap(Key.Digit4)) yield return null;
            foreach(var _ in Swing()) yield return null;
            Check("Hoe/WateringCan retain exactly one GridToolHit each",cells==2);
            foreach(var _ in Tap(Key.I)) yield return null;
            foreach(var _ in Click(ui.bagSlots[0])) yield return null;
            foreach(var _ in Click(ui.bagSlots[8])) yield return null;
            Check("Real inventory UI moves tools without starting a swing",bag.GetSlot(0).IsEmpty && bag.GetSlot(8).Item.id=="axe" && !tool.IsActing);
            var old=body.position; foreach(var _ in Hold(Key.D,2)) yield return null;
            Check("Backpack-open movement still works",body.position.x>old.x+.1f);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null; foreach(var _ in Tap(Key.F6)) yield return null;
            foreach(var _ in Tap(Key.I)) yield return null;
            foreach(var _ in Click(ui.bagSlots[3],true)) yield return null;
            foreach(var _ in Click(ui.bagSlots[23])) yield return null;
            Check("F6 and real UI odd split keep old 3+2 ore semantics",bag.GetSlot(3).Count==3 && bag.GetSlot(23).Count==2);
            foreach(var _ in Tap(Key.Tab)) yield return null;
            foreach(var _ in Tap(Key.F7)) yield return null;
            Key[] movementKeys={Key.S,Key.D,Key.W,Key.A};
            for(int d=0;d<4;d++)
            {
                old=body.position; foreach(var _ in Tap(movementKeys[d])) yield return null;
                Check("New character movement/idle direction preserved "+d,movement.Facing==d && Vector2.Distance(body.position,old)>.1f && renderer.sprite.texture.name.StartsWith("Walk_"+Step03Setup.Directions[d]));
            }
            var untouched=Resource("Oak"); foreach(var _ in AimAt(untouched)) yield return null;
            foreach(var _ in Hold(Key.W,5)) yield return null;
            Check("Intact tree trunk still blocks player",body.position.y<untouched.transform.position.y-.3f);
            Check("Existing FootSorting draws southern player in front of tree",untouched.GetComponent<SpriteRenderer>().sortingOrder<renderer.sortingOrder);
            foreach(var _ in FaceAt((Vector2)untouched.transform.position+Vector2.up*1.5f,Key.S)) yield return null;
            Check("Existing FootSorting draws tree canopy in front of northern player",untouched.GetComponent<SpriteRenderer>().sortingOrder>renderer.sortingOrder);
            foreach(var _ in ResetAt(new Vector2(76.5f,8.5f))) yield return null;
            foreach(var _ in Hold(Key.S)) yield return null;
            Check("Existing deep water still blocks pier exit",body.position.y>=7.98f && body.position.y<8.3f);
            foreach(var _ in ResetAt(new Vector2(31.5f,63.5f))) yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(57,23));
            Check("Farm to beach collision route remains",route.Count>0);
            foreach(var point in route) foreach(var _ in WalkTo(point)) yield return null;
            Check("Actual movement reaches beach and camera follows",Vector2.Distance(body.position,new Vector2(57.5f,23.5f))<.8f && Vector2.Distance(Camera.main.transform.position,body.position)<3);
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();
                foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W)) yield return null;
                foreach(var _ in Tap(Key.E)) yield return null;
                Check("E dialogue still works "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line));
                foreach(var _ in Tap(Key.Escape)) yield return null;
            }
        }
        static IEnumerator Restart()
        {
            yield return null;
            var resources=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None);
            Check("Second Play restores all resources, HP, initial sprites and colliders without persistence",resources.Length==SessionState.GetInt("FarmLab.Step04.ResourceCount",0) &&
                resources.All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits && r.GetComponent<Collider2D>().enabled && r.GetComponent<SpriteRenderer>().enabled));
            Check("Second Play resets bag, retains exactly three preset stacks and zero owner locks",Empty() && World().Length==3 && World().All(w=>w.BlockedOwner==null));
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
