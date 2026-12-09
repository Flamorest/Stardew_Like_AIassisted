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
    public static class Step09PlayCheck
    {
        const string Running="FarmLab.Step09.Check", Pass="FarmLab.Step09.Pass", Failures="FarmLab.Step09.Failures";
        const string Report="Assets/Docs/Step09/PLAYMODE_VALIDATION.md";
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
        static Step09PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 09 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step09Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 09 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 09 lighting supplement")]
        public static void RunLightingCheck()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step09Setup.ScenePath);
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,4); SessionState.SetInt(Failures,0);
            File.AppendAllText(Report,"\n补充：日夜 UI 分层，日期边界由公开时钟 API 准备；开店和关闭仍用真实 E/Esc。\n");
            EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step09CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step09CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetInt(Pass,0)==4 ? Lighting() : SessionState.GetInt(Pass,0)==0 ? Exercise() : Restart();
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
                    Debug.Log("STEP09_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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

        static ShopStation shop;
        static ShopUI market;
        static PlayerWallet wallet;
        static IEnumerable<int> Door()
        {
            foreach(var _ in FaceAt(new Vector2(73.5f,23.9f),Key.W))yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;
        }
        static IEnumerable<int> SelectSale(ItemDefinition item)
        {
            if(market.Buying)foreach(var _ in ClickButton(market.sellTab))yield return 0;
            while(market.previousPage.interactable)foreach(var _ in ClickButton(market.previousPage))yield return 0;
            for(int page=0;page<3;page++)
            {
                int row=Array.FindIndex(market.rowLabels,l=>l.gameObject.activeInHierarchy && l.text.StartsWith(item.displayName+"\n"));
                if(row>=0){foreach(var _ in ClickButton(market.rowButtons[row]))yield return 0;yield break;}
                if(!market.nextPage.interactable)break;
                foreach(var _ in ClickButton(market.nextPage))yield return 0;
            }
            throw new InvalidOperationException("Sale row missing: "+item.id);
        }
        static IEnumerator Exercise()
        {
            shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();market=shop.shopUI;wallet=shop.wallet;
            var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();clock.IsPaused=true;
            var body=bag.GetComponent<Rigidbody2D>();var tools=bag.GetComponent<PlayerToolController>();
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            var hud=UnityEngine.Object.FindFirstObjectByType<TimeHUD>();var craft=ui.craftingUI;var bench=UnityEngine.Object.FindFirstObjectByType<CraftingStation>();
            var storage=ui.storageUI;var farm=GameObject.Find("StorageChest_Farm").GetComponent<StorageChest>();var beach=GameObject.Find("StorageChest_Beach").GetComponent<StorageChest>();
            var seed=Step09Setup.Item("parsnip_seed");var wood=Step09Setup.Item("wood");var stone=Step09Setup.Item("stone");var crystal=Step09Setup.Item("test_crystal");
            var plank=Step09Setup.Item("plank");var brick=Step09Setup.Item("stone_brick");var produce=Step09Setup.Item("parsnip");
            string layout=EditorJsonUtility.ToJson(ui.panel.transform);
            Check("Initial Play starts300G with empty bag/boxes and closed shop",wallet.Coins==300 && Empty() && !market.IsOpen && !ui.IsOpen &&
                Enumerable.Range(0,24).All(i=>farm.Slots.GetSlot(i).IsEmpty && beach.Slots.GetSlot(i).IsEmpty));
            foreach(var _ in ResetAt(new Vector2(31,63)))yield return null;
            var route=FindRoute(Vector2Int.FloorToInt(body.position),new Vector2Int(73,23));
            Check("Original collision map provides farm-to-fish-shop route",route.Count>0);
            foreach(var point in route)foreach(var _ in WalkTo(point))yield return null;
            foreach(var _ in WalkTo(new Vector2(73.5f,23.9f)))yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Actual farm-to-beach keyboard walk and original E opens fish-shop door",market.IsOpen && market.Current==shop && ui.IsOpen && !storage.IsOpen && !craft.IsOpen && body.position.y<25);
            Canvas.ForceUpdateCanvases();
            Check("Original SATCHEL and four-row shop/page/buttons fit actual Game view",Visible((RectTransform)market.panel.transform) && Visible((RectTransform)ui.panel.transform) &&
                market.rowButtons.All(b=>b.gameObject.activeSelf) && market.pageText.text=="1 / 1" && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            int events=0,coins=0;bag.OnChanged+=()=>events++;wallet.CoinsChanged+=()=>coins++;
            foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Real Buy1 mouse click turns300G into280G plus1 seed and refreshes hotbar",wallet.Coins==280 && BagCount(seed)==1 && market.goldText.text=="280 G" && events==1 && coins==1 && bag.GetSlot(0).Item==seed);
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Real Buy5 is one100G commit, gives exactly5 more seeds",wallet.Coins==180 && BagCount(seed)==6 && events==2 && coins==2);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step09/Shop_Buy_Play.png");yield return null;
            foreach(var _ in ClickButton(market.rowButtons[1]))yield return null;
            Check("Buy5 unavailable with insufficient gold, reason displayed",!market.tradeFive.interactable && market.reasonText.text.Contains("Not enough gold"));
            string state=Snapshot(bag.Slots);int before=events,oldCoins=wallet.Coins;
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Disabled gold button changes neither balance nor slots/events",wallet.Coins==oldCoins && Snapshot(bag.Slots)==state && events==before);
            foreach(var _ in ClickButton(market.rowButtons[0]))yield return null;
            bag.Clear();bag.AddItem(crystal,24);state=Snapshot(bag.Slots);before=events;int coinBefore=coins;
            Check("Full bag disables both buy buttons with capacity reason",!market.tradeOne.interactable && !market.tradeFive.interactable && market.reasonText.text.Contains("Inventory full"));
            foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Full-bag mouse click keeps all24 items/coins/events",Snapshot(bag.Slots)==state && wallet.Coins==180 && events==before && coins==coinBefore);
            bag.Clear();bag.AddItem(seed,98);bag.AddItem(crystal,23);state=Snapshot(bag.Slots);before=events;
            Check("Partial capacity enables Buy1 but disables whole Buy5",market.tradeOne.interactable && !market.tradeFive.interactable);
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Partial-capacity Buy5 never buys only the1 that fits",Snapshot(bag.Slots)==state && events==before && wallet.Coins==180);
            foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Real Buy1 merges98 to99 in a full bag and disables next buy",BagCount(seed)==99 && wallet.Coins==160 && !market.tradeOne.interactable);
            bag.Clear();foreach(var entry in shop.catalog.entries.Where(e=>e.sellPrice>0))bag.AddItem(entry.item,5);
            foreach(var _ in ClickButton(market.sellTab))yield return null;
            Check("Owned sale items show3 pages with names/owned counts/unit prices",market.pageText.text=="1 / 3" && market.nextPage.interactable && market.rowLabels.All(l=>l.text.Contains("Owned 5") && l.text.Contains("G each")));
            foreach(var _ in ClickButton(market.nextPage))yield return null;foreach(var _ in ClickButton(market.nextPage))yield return null;
            Check("Real page buttons reach last crafted-product page",market.pageText.text=="3 / 3" && !market.nextPage.interactable && market.rowLabels[3].text.Contains("Simple Toolbox"));
            foreach(var _ in ClickButton(market.rowButtons[3]))yield return null;oldCoins=wallet.Coins;
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Actual Sell5 toolbox credits200G and removes row when stock is zero",BagCount(Step09Setup.Item("simple_toolbox"))==0 && wallet.Coins==oldCoins+200 && market.SelectedItem!=Step09Setup.Item("simple_toolbox"));
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step09/Shop_Sell_Play.png");yield return null;
            bag.Clear();bag.AddItem(wood,6);bag.Transfer(0,23,true);oldCoins=wallet.Coins;before=events;coinBefore=coins;
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Real Sell5 spans two3 stacks with one content/gold event",BagCount(wood)==1 && wallet.Coins==oldCoins+10 && events==before+1 && coins==coinBefore+1 && !market.tradeFive.interactable);
            state=Snapshot(bag.Slots);before=events;oldCoins=wallet.Coins;
            foreach(var _ in ClickButton(market.tradeFive))yield return null;
            Check("Not-enough5 disabled sale cannot partially sell1",Snapshot(bag.Slots)==state && wallet.Coins==oldCoins && events==before && market.reasonText.text.Contains("Not enough items"));
            bag.Clear();bag.AddItem(wood,1);bag.AddItem(crystal,23);oldCoins=wallet.Coins;
            foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Full bag can Sell1 and immediately frees source slot",bag.GetSlot(0).IsEmpty && BagCount(crystal)==23 && wallet.Coins==oldCoins+2 && !market.tradeOne.interactable);
            bag.Clear();bag.AddItem(seed,1);bag.AddItem(Step09Setup.Item("axe"),1);bag.AddItem(crystal,1);
            Check("Seeds/tools/unlisted crystal never appear in sale list",market.rowButtons.All(b=>!b.gameObject.activeSelf) && !market.tradeOne.interactable && market.detailsText.text.Contains("No sale items"));
            farm.Slots.AddItem(wood,99);beach.Slots.AddItem(stone,99);string fs=Snapshot(farm.Slots),bs=Snapshot(beach.Slots);
            Check("Two independent chest stocks do not appear in player sale UI",market.rowButtons.All(b=>!b.gameObject.activeSelf) && Snapshot(farm.Slots)==fs && Snapshot(beach.Slots)==bs);
            bag.Clear();wallet.TryChangeCoins(100-wallet.Coins);foreach(var _ in ClickButton(market.buyTab))yield return null;before=events;coinBefore=coins;walking=true;
            for(int i=0;i<9;i++)foreach(var _ in ClickButton(market.tradeOne))yield return null;walking=false;
            Check("9 rapid actual clicks buy only affordable5 seeds, no duplicates/negative gold",wallet.Coins==0 && BagCount(seed)==5 && events==before+5 && coins==coinBefore+5 && !market.tradeOne.interactable && Snapshot(farm.Slots)==fs && Snapshot(beach.Slots)==bs);
            int toolHits=0,primary=0;tools.GridToolHit+=(k,c)=>toolHits++;tools.GridPrimaryAction+=(i,c)=>primary++;
            bag.Clear();foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9))yield return null;
            for(int i=0;i<5;i++){foreach(var _ in Tap((Key)((int)Key.Digit1+i)))yield return null;foreach(var _ in MouseAt(new Vector2(Screen.width/2,Screen.height-30)))yield return null;}
            bag.Transfer(0,8);foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in MouseAt(new Vector2(Screen.width/2,Screen.height-30)))yield return null;
            Check("Shop blocks4 tools/seed/empty-hand world input even in panel gap",toolHits==0 && primary==0 && !tools.IsActing && field.soilTilemap.GetUsedTilesCount()==0);
            int minute=clock.MinuteOfDay;clock.IsPaused=false;foreach(var _ in Wait(1.05f))yield return null;clock.IsPaused=true;
            Check("Clock/HUD continue ticking while shop remains open",market.IsOpen && clock.MinuteOfDay>minute && hud.timeText.text.Contains(":"));
            state=Snapshot(bag.Slots);
            foreach(var key in new[]{Key.Escape,Key.I,Key.Tab})
            {
                foreach(var _ in Tap(key))yield return null;
                Check(key+" closes whole shop/bag without changing contents/layout",!market.IsOpen && !ui.IsOpen && Snapshot(bag.Slots)==state && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
                foreach(var _ in Tap(Key.E))yield return null;
            }
            // API lifecycle switch, intentionally checked before the next distance Update.
            storage.Open(beach);Check("API Shop-to-storage switch closes shop",storage.IsOpen && !market.IsOpen && !craft.IsOpen);
            market.Open(shop);Check("API storage-to-Shop restores original SATCHEL transform",market.IsOpen && !storage.IsOpen && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            craft.Open(bench);Check("API Shop-to-crafting switch is exclusive",craft.IsOpen && !market.IsOpen && !storage.IsOpen);
            market.Open(shop);Check("API crafting-to-Shop switch is exclusive",market.IsOpen && !craft.IsOpen && !storage.IsOpen);
            foreach(var _ in WalkTo(new Vector2(73.5f,20.5f)))yield return null;
            Check("Actual walk beyond editable3.5 range closes shop and bag",!market.IsOpen && !ui.IsOpen && Snapshot(bag.Slots)==state && EditorJsonUtility.ToJson(ui.panel.transform)==layout);
            // Fresh fixture for economic loop. Only seed source below is the real Buy button.
            bag.Clear();wallet.TryChangeCoins(300-wallet.Coins);foreach(var _ in Door())yield return null;
            foreach(var _ in ClickButton(market.tradeOne))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            Check("Economic loop starts with real purchased seed at280G",wallet.Coins==280 && BagCount(seed)==1);
            bag.Transfer(0,4);foreach(var _ in Tap(Key.F8))yield return null;
            foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
            var cell=new Vector3Int(40,64,0);field.TryGetCell(cell,out var planted);
            Check("Purchased seed is consumed by actual Hoe/plant/Can input",planted.tilled && planted.watered && planted.crop==field.crops[0] && BagCount(seed)==0);
            foreach(var _ in WalkTo(new Vector2(35.5f,63.5f)))yield return null;foreach(var _ in WalkTo(new Vector2(26,63.6f)))yield return null;
            SetKey(Key.W);yield return null;SetKey();yield return null;int day=clock.Day;
            foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;field.TryGetCell(cell,out planted);
            Check("Actual farmhouse E sleeps one day and grows purchased crop once",clock.Day==day+1 && planted.growthDays==1 && !planted.watered && !fade.IsTransitioning);
            fade.enabled=false;for(int i=0;i<3;i++){field.Water(cell);clock.AdvanceToNextDay();}fade.enabled=true;
            foreach(var _ in FaceAt(new Vector2(40.5f,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            foreach(var _ in WalkTo(new Vector2(40.5f,64.5f)))yield return null;yield return null;
            Check("Actual empty-hand harvest/drop/physical pickup produces1 parsnip",BagCount(produce)==1 && WorldCount(produce)==0);
            foreach(var _ in Door())yield return null;foreach(var _ in ClickButton(market.sellTab))yield return null;oldCoins=wallet.Coins;
            foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Actual crop sale closes grow/harvest economic loop, +35G",BagCount(produce)==0 && wallet.Coins==oldCoins+35 && wallet.Coins==315);
            foreach(var _ in ClickButton(market.buyTab))yield return null;foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Sale proceeds buy another seed through actual UI",wallet.Coins==295 && BagCount(seed)==1 && Snapshot(farm.Slots)==fs && Snapshot(beach.Slots)==bs);
            foreach(var _ in ResetAt(new Vector2(20,62.9f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;
            foreach(var _ in Tap(Key.Digit1))yield return null;
            for(int i=0;i<4;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Actual axe gathers original oak wood",BagCount(wood)>=4 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Any(r=>r.Stage==ResourceStage.Stump));
            foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;
            for(int i=0;i<2;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            foreach(var _ in FaceAt(new Vector2(22,56.9f),Key.W))yield return null;
            for(int i=0;i<3;i++){foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;}
            Check("Actual pickaxe gathers stone and ore through old world pickup",BagCount(stone)>=3 && BagCount(Step09Setup.Item("ore"))>=1);
            foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            int woods=BagCount(wood),stones=BagCount(stone);
            foreach(var _ in ClickButton(craft.craftButton))yield return null;foreach(var _ in ClickButton(craft.recipeButtons[1]))yield return null;foreach(var _ in ClickButton(craft.craftButton))yield return null;
            Check("Original real workbench crafts gathered wood3/stone3 into plank/brick",craft.IsOpen && BagCount(wood)==woods-3 && BagCount(stone)==stones-3 && BagCount(plank)==1 && BagCount(brick)==1 && !market.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Door())yield return null;oldCoins=wallet.Coins;
            foreach(var _ in SelectSale(plank))yield return null;foreach(var _ in ClickButton(market.tradeOne))yield return null;
            foreach(var _ in SelectSale(brick))yield return null;foreach(var _ in ClickButton(market.tradeOne))yield return null;
            Check("Actual Shop sells both real crafted products for20G",BagCount(plank)==0 && BagCount(brick)==0 && wallet.Coins==oldCoins+20 && Snapshot(farm.Slots)==fs && Snapshot(beach.Slots)==bs);
            foreach(var _ in Tap(Key.Escape))yield return null;
            // Physical G/Shift+G owner lock and pickup with an actual crafted product fixture.
            foreach(var _ in ResetAt(new Vector2(42.5f,63.5f)))yield return null;bag.AddItem(plank,2);foreach(var _ in Tap(Key.Digit1))yield return null;
            foreach(var _ in Tap(Key.G))yield return null;foreach(var _ in Tap(Key.G,true))yield return null;
            Check("G/ShiftG retain old owner-lock and exact product quantities",BagCount(plank)==0 && WorldCount(plank)==2);
            Vector2 here=body.position;foreach(var _ in WalkTo(here+Vector2.right*2.5f))yield return null;foreach(var _ in WalkTo(here))yield return null;yield return null;
            Check("Actual leave/return picks dropped products back up",BagCount(plank)==2 && WorldCount(plank)==0);
            foreach(var _ in FaceAt(new Vector2(23,62.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Original farm chest E retains its independent stored99wood",storage.IsOpen && storage.Current==farm && Snapshot(farm.Slots)==fs && !market.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in FaceAt(new Vector2(69,23.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;
            Check("Original beach chest E retains its independent stored99stone",storage.IsOpen && storage.Current==beach && Snapshot(beach.Slots)==bs && !market.IsOpen);
            foreach(var _ in Tap(Key.Escape))yield return null;
            var dialogue=ui.GetComponent<InteractionUI>();
            foreach(string name in new[]{"NPC_Grandpa","NPC_Grandma","NPC_Granddaughter_A","NPC_Granddaughter_B"})
            {
                var npc=GameObject.Find(name).GetComponent<NpcInteractable>();foreach(var _ in FaceAt((Vector2)npc.transform.position+Vector2.down*1.1f,Key.W))yield return null;
                foreach(var _ in Tap(Key.E))yield return null;Check("Original NPC E remains distinct: "+name,dialogue.panel.activeSelf && dialogue.message.text.Contains(npc.line) && !market.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            // Existing movement/animator directions; tool hit timings are unchanged and historically covered.
            foreach(var _ in ResetAt(new Vector2(42.5f,60.5f)))yield return null;foreach(var _ in Tap(Key.F8))yield return null;
            foreach(var pair in new[]{(Key.S,0),(Key.D,1),(Key.W,2),(Key.A,3)})
            {
                foreach(var _ in Tap(pair.Item1))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Wait(.36f))yield return null;
                Check("Original facing/hoe action returns unlocked: "+pair.Item2,bag.GetComponent<PlayerMovement2D>().Facing==pair.Item2 && !tools.IsActing && !bag.GetComponent<PlayerMovement2D>().ActionLocked);
            }
            File.AppendAllText(Report,"\n农场至海滩首次使用原碰撞地图 BFS 路线 + 实际 WASD 行走（不移动建筑）。开店、买卖、翻地/播种/浇水、一次睡觉、收获拾取、采集、合成、箱子与 NPC 使用实际 Input System/Collider/uGUI。容量/快速点击/多页商品和箱子存量由 API 夹具准备；核心循环其余站位由 Editor 辅助，额外三天用正常 Water + AdvanceToNextDay。API lifecycle 项直接 Open，未冒充 E。截图为实际 Game View；未进行独立构建、多分辨率或用户人工连续体验。\n");
        }
        static IEnumerator Restart()
        {
            yield return null;shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();
            var field=UnityEngine.Object.FindFirstObjectByType<FarmField>();var time=UnityEngine.Object.FindFirstObjectByType<GameTime>();
            Check("Second Play restores300G, empty bag/independent boxes and all panels closed",shop.wallet.Coins==300 && Empty() && !ui.shopUI.IsOpen && !ui.storageUI.IsOpen && !ui.craftingUI.IsOpen && !ui.IsOpen &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).All(c=>Enumerable.Range(0,24).All(i=>c.Slots.GetSlot(i).IsEmpty)) && ui.panel.transform.parent==ui.transform);
            Check("Second Play resets field/date/presets/resources and retains one Shop/Wallet",field.soilTilemap.GetUsedTilesCount()==0 && field.cropVisuals.childCount==0 && time.Day==1 && time.Season==Season.Spring && World().Length==3 &&
                UnityEngine.Object.FindObjectsByType<ShopStation>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.Stage==ResourceStage.Whole && r.RemainingHits==r.maxHits));
        }
        static IEnumerator Lighting()
        {
            shop=UnityEngine.Object.FindFirstObjectByType<ShopStation>();market=shop.shopUI;wallet=shop.wallet;
            var clock=UnityEngine.Object.FindFirstObjectByType<GameTime>();clock.IsPaused=true;
            var tint=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();
            foreach(var _ in Door())yield return null;
            var gold=market.goldText.color;var satchel=ui.statusLabel.color;
            Step05Validation.SetState(clock,1,Season.Spring,1,1190);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;yield return null;
            Check("Night API boundary keeps real E shop/bag text bright above world-only shade",market.IsOpen && clock.MinuteOfDay==1200 && tint.shade.color==tint.nightColor &&
                market.goldText.color==gold && ui.statusLabel.color==satchel && market.GetComponent<Canvas>().sortingOrder>tint.shade.GetComponentInParent<Canvas>().sortingOrder);
            ScreenCapture.CaptureScreenshot("Assets/Docs/Step09/Shop_Night_Play.png");yield return null;
            foreach(var _ in Tap(Key.Escape))yield return null;clock.AdvanceToNextDay();foreach(var _ in Wait(.85f))yield return null;
            Check("Morning/day transition clears night shade and leaves shop/bag closed",clock.Day==2 && clock.MinuteOfDay==360 && tint.shade.color==Color.clear && !market.IsOpen && !ui.IsOpen &&
                !UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>().IsTransitioning && wallet.Coins==300);
        }
        static void Finish()
        {
            SessionState.SetInt(Pass,SessionState.GetInt(Pass,0)==0 && SessionState.GetInt(Failures,0)==0 ? 1 : 3);
            EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
