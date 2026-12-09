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
    public static class Step15PlayCheck
    {
        const string Running="FarmLab.Step15.Check", Pass="FarmLab.Step15.Pass", Failures="FarmLab.Step15.Failures";
        const string Report="Assets/Docs/Step15/PLAYMODE_VALIDATION.md";
        const string DataReport="Assets/Docs/Step15/VALIDATION.md";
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
        static Step15PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 15 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            SessionState.SetBool("FarmLab.Step15.MotionOnly",false);
            SessionState.SetBool("FarmLab.Step15.BusinessOnly",false);
            Step15Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 15 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        public static void RunMotionDiagnostic()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step15Setup.ScenePath);SessionState.SetBool("FarmLab.Step15.MotionOnly",true);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,4);SessionState.SetInt(Failures,0);EditorApplication.isPlaying=true;
        }
        public static void RunBusinessFollowup()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step15Setup.ScenePath);SessionState.SetBool("FarmLab.Step15.MotionOnly",false);SessionState.SetBool("FarmLab.Step15.BusinessOnly",true);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,4);SessionState.SetInt(Failures,0);File.AppendAllText(Report,"\n## 读档后原业务与进屋中拒绝快捷键定向回归\n\n");EditorApplication.isPlaying=true;
        }
        public static void RunHudRestartFollowup()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step15Setup.ScenePath);SessionState.SetBool("FarmLab.Step15.MotionOnly",false);SessionState.SetBool("FarmLab.Step15.BusinessOnly",false);
            SessionState.SetBool(Running,true);SessionState.SetInt(Pass,2);SessionState.SetInt(Failures,0);EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                save.TestDirectory=Path.GetFullPath("Logs/Step15-SaveFixture");Directory.CreateDirectory(save.TestDirectory);
                keyboard=InputSystem.AddDevice<Keyboard>("Step15CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step15CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetBool("FarmLab.Step15.BusinessOnly",false)?BusinessFollowup():SessionState.GetBool("FarmLab.Step15.MotionOnly",false)?MotionDiagnostic():SessionState.GetInt(Pass,0)==0 ? Api() : SessionState.GetInt(Pass,0)==1 ? Exercise() : Restart();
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
                    Debug.Log("STEP15_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetInt(Failures,0)==0 ? 0 : 1);
                }
            }
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.realtimeSinceStartup<next) return;
            if (Time.realtimeSinceStartup-started>600) { Check("Acceptance completed before timeout",false); Finish(); return; }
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
        static SaveSystem save=>UnityEngine.Object.FindFirstObjectByType<SaveSystem>();
        static GameTime clock=>save.clock;
        static QuestJournal journal=>save.quests;
        static NpcDialogueUI talk=>ui.dialogueUI;
        static ItemDefinition Item(string id)=>save.Item(id);
        static NpcInteractable Npc(int i)=>save.npcs[i].npc;
        static FarmCell Cell(Vector3Int p){save.farm.TryGetCell(p,out var c);return c;}
        static void PlayerAt(Vector2 p){var b=bag.GetComponent<Rigidbody2D>();b.position=p;b.linearVelocity=Vector2.zero;bag.transform.position=p;Physics2D.SyncTransforms();}
        static IEnumerable<int> Loaded(){float end=Time.time+15;while(save.IsRestoring){if(Time.time>end)throw new InvalidOperationException("Load timeout");yield return 0;}yield return 0;}
        static string Fingerprint(SaveData d,bool moving=false)
        {
            d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            d.savedAt="";
            if(moving)foreach(var n in d.npcs){n.position=Vector2.zero;n.facing=0;}
            return JsonUtility.ToJson(d);
        }
        static SaveData ReadDisk()=>JsonUtility.FromJson<SaveData>(File.ReadAllText(save.SavePath));
        static void Put(SaveData d)=>File.WriteAllText(save.SavePath,JsonUtility.ToJson(d,true));
        static FarmCellSave F(SaveData d,int x)=>d.farm.cells.Single(c=>c.x==x && c.y==62);
        static GatherableResource Resource(string sprite)=>save.resources.First(r=>r.GetComponent<SpriteRenderer>().sprite.name.StartsWith(sprite+"_") || r.GetComponent<SpriteRenderer>().sprite.name==sprite);
        static IEnumerable<int> Photo(string name){yield return 0;yield return 0;ScreenCapture.CaptureScreenshot("Assets/Docs/Step15/"+name+".png");yield return 0;}
        static IEnumerable<int> Hit(int times){for(int i=0;i<times;i++){foreach(var _ in WorldClick())yield return 0;foreach(var _ in Wait(.36f))yield return 0;}}
        static IEnumerable<int> Catch(int i)
        {
            foreach(var _ in Tap(Key.W))yield return 0;PlayerAt((Vector2)save.npcs[i].GetComponent<Rigidbody2D>().position+Vector2.down*1.1f);yield return 0;foreach(var _ in Tap(Key.E))yield return 0;
            if(!talk.IsOpen || talk.Current!=Npc(i))throw new InvalidOperationException("NPC catch failed "+i);
        }
        static IEnumerable<int> IndoorGo(Vector2 target)
        {
            var room=save.interiors.CurrentRoom;var path=Step12Validation.Route(room,bag.transform.position,target);
            if(path.Count==0 && Vector2Int.FloorToInt(bag.transform.position)!=Vector2Int.FloorToInt(target))throw new InvalidOperationException("Interior route missing");
            foreach(var p in path)foreach(var _ in WalkTo(p))yield return 0;foreach(var _ in WalkTo(target))yield return 0;
        }
        static IEnumerable<int> Enter(int i)
        {
            foreach(var _ in Tap(Key.W))yield return 0;PlayerAt(Step12Setup.Approaches[i]+Vector2.up*.4f);yield return 0;foreach(var _ in Tap(Key.E))yield return 0;
            while(save.interiors.IsTransitioning)yield return 0;
            if(save.interiors.CurrentRoom==null)throw new InvalidOperationException("Enter failed "+i);
        }
        static IEnumerable<int> Exit()
        {
            foreach(var _ in IndoorGo(new Vector2(save.interiors.CurrentRoom.entry.position.x,1.8f)))yield return 0;
            foreach(var _ in Tap(Key.S))yield return 0;foreach(var _ in Tap(Key.E))yield return 0;while(save.interiors.IsTransitioning)yield return 0;
        }
        static IEnumerator Api()
        {
            clock.IsPaused=true;foreach(var m in save.npcs)m.IsSuspended=true;
            File.AppendAllText(DataReport,"\n## Play内 API/文件夹具（隔离测试槽，非玩家输入）\n\n");
            if(File.Exists(save.SavePath))File.Delete(save.SavePath);
            string original=Fingerprint(save.Capture());Check("No save rejects before modifying world",!save.Load() && save.LastMessage=="No save" && Fingerprint(save.Capture())==original);
            var d=save.Capture();string round=JsonUtility.ToJson(d,true);Check("Capture JSON parse roundtrip preserves all fields including24 empty slots",Fingerprint(d)==Fingerprint(JsonUtility.FromJson<SaveData>(round)) && d.inventory.Count==24 && d.farm.cells.Count==96 && d.resources.Count==58);
            foreach(var bad in new[]{"not json", "{}", round.Replace("\"version\": 1","\"version\": 9"), round.Replace("\"roomId\": \"\"","\"roomId\": \"UnknownRoom\"")})
            {File.WriteAllText(save.SavePath,bad);Check("Malformed/unsupported/unknown room rejected before state mutation",!save.Load() && !save.IsRestoring && Fingerprint(save.Capture())==original);}
            d=save.Capture();d.inventory[0]=new SlotSave{itemId="unknown_item",count=1};Put(d);Check("Unknown item ID rejected before mutation",!save.Load() && Fingerprint(save.Capture())==original);
            d=save.Capture();d.resources[0].id="unknown_resource";Put(d);Check("Unknown resource ID rejected before mutation",!save.Load() && Fingerprint(save.Capture())==original);
            d=save.Capture();d.quests[0].id="unknown_quest";Put(d);Check("Unknown quest ID rejected before mutation",!save.Load() && Fingerprint(save.Capture())==original);
            d=save.Capture();d.inventory[1]=new SlotSave{itemId="axe",count=2};Put(d);Check("Invalid stack rejected before mutation",!save.Load() && Fingerprint(save.Capture())==original);
            d=save.Capture();d.time=new TimeSave{year=2,season=Season.Spring,day=7,minute=1490};d.weather.year=2;d.weather.season=Season.Spring;d.weather.day=7;d.weather.kind=WeatherKind.Rain;d.weather.seed=2026;
            d.farm.settledYear=2;d.farm.settledSeason=Season.Spring;d.farm.settledDay=7;d.coins=777;d.selectedHotbar=2;
            d.inventory[0]=new SlotSave{itemId="axe",count=1};d.inventory[1]=new SlotSave{itemId="wood",count=99};d.inventory[2]=new SlotSave{itemId="stone",count=17};d.inventory[3]=new SlotSave{itemId="parsnip_seed",count=6};d.inventory[5]=new SlotSave{itemId="fiber",count=12};d.inventory[23]=new SlotSave{itemId="test_crystal",count=1};
            d.chests[0].slots[0]=new SlotSave{itemId="stone",count=99};d.chests[0].slots[23]=new SlotSave{itemId="blueberry",count=4};d.chests[1].slots[0]=new SlotSave{itemId="wood",count=37};d.chests[1].slots[1]=new SlotSave{itemId="rope",count=2};
            F(d,38).tilled=true;F(d,39).tilled=F(d,39).watered=true;F(d,39).cropId="parsnip_seed";F(d,39).growthDays=2;
            F(d,40).tilled=true;F(d,40).cropId="parsnip_seed";F(d,40).growthDays=4;
            F(d,41).tilled=F(d,41).watered=true;F(d,41).cropId="strawberry_seed";F(d,41).growthDays=8;F(d,41).regrowing=true;F(d,41).regrowProgress=2;
            d.resources.Single(r=>r.id==Resource("Oak").persistentId).hp=2;var pine=d.resources.Single(r=>r.id==Resource("Pine").persistentId);pine.stage=ResourceStage.Stump;pine.hp=1;
            var stone=d.resources.Single(r=>r.id==Resource("Stone").persistentId);stone.stage=ResourceStage.Removed;stone.hp=0;
            d.resources.Single(r=>r.id==Resource("Ore").persistentId).hp=1;
            d.drops.Clear();d.drops.Add(new DropSave{itemId="wood",count=5,position=new Vector2(44,58),roomId=""});d.drops.Add(new DropSave{itemId="wood",count=7,position=new Vector2(44.2f,58),roomId=""});d.drops.Add(new DropSave{itemId="stone",count=8,position=new Vector2(168,4),roomId=save.rooms[0].id});
            d.npcs[0].friendship=35;d.npcs[0].giftedToday=true;d.npcs[0].giftYear=2;d.npcs[0].giftSeason=Season.Spring;d.npcs[0].giftDay=7;d.npcs[1].friendship=40;
            d.quests[0].state=QuestState.Active;d.quests[1].state=QuestState.Completed;d.quests[2].state=QuestState.Active;d.quests[2].visited=true;
            Check("Full finite fixture with farm stages/regrowth/HP/removed/drops/gifts/quests validates",save.ValidateData(d)==null);
            Put(d);int days=0,seasons=0,weathers=0,bagEvents=0,coins=0,questEvents=0;clock.DayChanged+=()=>days++;clock.SeasonChanged+=()=>seasons++;save.weather.WeatherChanged+=()=>weathers++;bag.OnChanged+=()=>bagEvents++;save.wallet.CoinsChanged+=()=>coins++;journal.Changed+=()=>questEvents++;
            int resolutions=save.weather.ResolutionCount;Check("API valid load starts",save.Load());foreach(var _ in Loaded())yield return null;
            Check("All gameplay snapshot fields restore exactly, including midnight and empty slots",Fingerprint(save.Capture())==Fingerprint(d));
            Check("Load causes zero day/season/weather decisions or rewards; one final view refresh",days==0 && seasons==0 && weathers==0 && save.weather.ResolutionCount==resolutions && coins==1 && questEvents==1 && bagEvents==1 && save.wallet.Coins==777);
            Check("Rain restore preserves dry saved soil and exact growth/regrow (no new rain)",!Cell(new Vector3Int(38,62)).watered && Cell(new Vector3Int(39,62)).growthDays==2 && Cell(new Vector3Int(41,62)).regrowProgress==2 && clock.Hour==0 && clock.Day==7);
            Check("Two saved same-item drops stay separate without merge; indoor drop remains logical room",World().Length==3 && World().Count(w=>w.Item==Item("wood"))==2 && save.Capture().drops.Single(w=>w.itemId=="stone").roomId==save.rooms[0].id);
            Check("Original chest instances/Slots independent and exact slot23 retained",save.chests[0].Slots!=save.chests[1].Slots && save.chests[0].Slots.GetSlot(23).Item==Item("blueberry") && save.chests[1].Slots.GetSlot(0).Count==37);
            Check("Mineral partial HP and cleared stone remain distinct",Resource("Ore").RemainingHits==1 && save.resources.Single(r=>r.persistentId==stone.id).Stage==ResourceStage.Removed);
            Check("Gift cap and active/complete/visited/Ready dynamically restored",Npc(0).GiftedToday && !Npc(1).GiftedToday && journal.GetState("family_dinner")==QuestState.Completed && journal.HasVisited("forest_trip") && journal.Status("repair_pier")=="Ready");
            var oak=Resource("Oak");
            while(oak.Stage!=ResourceStage.Removed)oak.OnToolHit(ToolKind.Axe);
            Check("Persistent original resource reaches hidden Removed without Destroy",oak!=null && oak.Stage==ResourceStage.Removed && !oak.GetComponent<SpriteRenderer>().enabled && !oak.GetComponent<BoxCollider2D>().enabled);
            save.Load();foreach(var _ in Loaded())yield return null;Check("Loading earlier Whole snapshot restores same original resource and partial HP",oak.Stage==ResourceStage.Whole && oak.RemainingHits==2 && oak.GetComponent<SpriteRenderer>().enabled && oak.GetComponent<BoxCollider2D>().enabled);
            var late=save.Capture();var rr=late.resources.Single(r=>r.id==oak.persistentId);rr.stage=ResourceStage.Removed;rr.hp=0;Put(late);save.Load();foreach(var _ in Loaded())yield return null;Check("Loading Removed snapshot after earlier Whole does not revive it",oak.Stage==ResourceStage.Removed && !oak.Accepts(ToolKind.Axe));
            Put(d);save.Load();foreach(var _ in Loaded())yield return null;string stable=Fingerprint(save.Capture());
            int b0=bagEvents,c0=coins,q0=questEvents;Check("Save is read-only to gameplay observers",save.Save() && bagEvents==b0 && coins==c0 && questEvents==q0 && Fingerprint(save.Capture())==stable);
            byte[] previous=File.ReadAllBytes(save.SavePath);Directory.CreateDirectory(save.SavePath+".tmp");Check("Write failure retains previous formal slot and reports failure",!save.Save() && File.ReadAllBytes(save.SavePath).SequenceEqual(previous) && save.LastMessage.StartsWith("Save failed"));Directory.Delete(save.SavePath+".tmp");
            var fade=save.dayTransition;fade.enabled=false;clock.AdvanceToNextDay();fade.enabled=true;
            Check("After load next day grows once/regrows once and releases gift cap",Cell(new Vector3Int(39,62)).growthDays==3 && Cell(new Vector3Int(41,62)).regrowProgress==3 && !Npc(0).GiftedToday && clock.Day==8);
            var winter=save.Capture();winter.time.season=Season.Winter;winter.weather.season=Season.Winter;winter.weather.kind=WeatherKind.Snow;winter.farm.settledSeason=Season.Winter;F(winter,38).watered=false;Put(winter);save.Load();foreach(var _ in Loaded())yield return null;Check("Snow/date/season restore exactly without watering saved dry cell",clock.Season==Season.Winter && save.weather.CurrentWeather==WeatherKind.Snow && save.seasonal.AppliedSeason==3 && !Cell(new Vector3Int(38,62)).watered);
            var blue=save.Capture();blue.time.season=blue.weather.season=blue.farm.settledSeason=Season.Summer;blue.weather.kind=WeatherKind.Sunny;F(blue,42).tilled=true;F(blue,42).cropId="blueberry_seed";F(blue,42).growthDays=13;F(blue,42).regrowing=true;F(blue,42).regrowProgress=3;Put(blue);save.Load();foreach(var _ in Loaded())yield return null;Check("Blueberry mature/regrowth counters survive load without harvesting",Cell(new Vector3Int(42,62)).regrowing && Cell(new Vector3Int(42,62)).regrowProgress==3 && Cell(new Vector3Int(42,62)).growthDays==13);
            File.WriteAllText(Path.Combine(save.TestDirectory,"ApiSnapshot.json"),JsonUtility.ToJson(d,true));
        }
        static IEnumerator Exercise()
        {
            clock.IsPaused=true;Check("Fresh Play ignores existing disk slot and retains original defaults",Empty() && save.wallet.Coins==300 && clock.Day==1 && clock.Season==Season.Spring && journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted));
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.F9,true))yield return null;
            Check("Editor ShiftF9 injects seeds without loading; plain F9 reserved",BagCount(Item("parsnip_seed"))==16 && bag.GetSlot(0).Item==Item("axe") && clock.Day==1);
            save.weather.PreviewWeather(WeatherKind.Rain);
            foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;foreach(var _ in Tap(Key.Digit5))yield return null;foreach(var _ in WorldClick())yield return null;
            Check("Real hoe/rain/sow produce wet growing crop",Cell(new Vector3Int(39,62)).crop!=null && Cell(new Vector3Int(39,62)).watered && Cell(new Vector3Int(39,62)).growthDays==0);
            save.weather.PreviewWeather(WeatherKind.Sunny);foreach(var _ in FaceAt(new Vector2(38.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;bool dry=!Cell(new Vector3Int(38,62)).watered;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;Check("Real can waters sunny dry cell",dry && Cell(new Vector3Int(38,62)).watered);
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;var tree=save.resources.First(r=>Vector2.Distance(r.transform.position,new Vector2(20,64))<.1f);foreach(var _ in Hit(4))yield return null;foreach(var _ in WalkTo(new Vector2(20,63.3f)))yield return null;
            Check("Real axe creates stump and wood pickup",tree.Stage==ResourceStage.Stump && BagCount(Item("wood"))>=4);
            foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;var rock=save.resources.First(r=>Vector2.Distance(r.transform.position,new Vector2(24,57))<.1f);foreach(var _ in Hit(1))yield return null;Check("Real pickaxe leaves partial HP for checkpoint",rock.RemainingHits==1);
            bag.SelectHotbar(4);foreach(var _ in Catch(0))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;Check("Real gift sets daily cap before save",Npc(0).GiftedToday && Npc(0).Friendship>0);foreach(var _ in ClickButton(talk.questButton))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            bag.AddItem(Item("wood"),10);bag.AddItem(Item("stone"),5);foreach(var _ in Catch(0))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Real quest turn-in before save gives100G once",journal.GetState("repair_pier")==QuestState.Completed && save.wallet.Coins==400);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(1))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(2))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;PlayerAt(new Vector2(32,57));yield return null;foreach(var _ in WalkTo(new Vector2(32,54)))yield return null;Check("Actual forest walk marks Active visited without reward",journal.HasVisited("forest_trip") && journal.GetState("forest_trip")==QuestState.Active && save.wallet.Coins==400);
            foreach(var p in new[]{new Vector2(23,62.8f),new Vector2(69,23.8f)})
            {
                foreach(var _ in FaceAt(p,Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Real original chest E",ui.storageUI.IsOpen);int slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==Item("wood"));int amount=BagCount(Item("wood"));foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;Check("Real Shift stores original stack",BagCount(Item("wood"))==0);foreach(var _ in Click(ui.storageUI.chestSlots[0],false,true))yield return null;Check("Real Shift withdraws unchanged stack",BagCount(Item("wood"))==amount);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            save.chests[0].Slots.AddItem(Item("stone"),9);save.chests[1].Slots.AddItem(Item("fiber"),6);
            bag.AddItem(Item("fiber"),4);foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(ui.craftingUI.recipeButtons[2]))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;Check("Real craft4fiber produces1rope",BagCount(Item("fiber"))==0 && BagCount(Item("rope"))==1);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Enter(1))yield return null;foreach(var _ in IndoorGo(new Vector2(235,9.3f)))yield return null;foreach(var _ in Tap(Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;int coins=save.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Real indoor BUY before save",save.wallet.Coins==coins-20);foreach(var _ in ClickButton(ui.shopUI.sellTab))yield return null;int row=Array.FindIndex(ui.shopUI.rowIcons,icon=>icon.sprite==Item("wood").icon);foreach(var _ in ClickButton(ui.shopUI.rowButtons[row]))yield return null;coins=save.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Real indoor wood SELL before save",save.wallet.Coins==coins+2);foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Exit())yield return null;
            foreach(var _ in Tap(Key.I))yield return null;int wood=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==Item("wood"));foreach(var _ in Click(ui.bagSlots[wood]))yield return null;foreach(var _ in Click(ui.bagSlots[23]))yield return null;Check("Real bag rearrangement preserves exact slot23",bag.GetSlot(23).Item==Item("wood"));foreach(var _ in Tap(Key.Tab))yield return null;
            PlayerAt(new Vector2(44,59));yield return null;foreach(var _ in Tap(Key.Digit7))yield return null;int seeds=BagCount(Item("blueberry_seed"));foreach(var _ in Tap(Key.G))yield return null;Check("Real G drops1 before save",BagCount(Item("blueberry_seed"))==seeds-1);foreach(var _ in Tap(Key.G,true))yield return null;Check("Real ShiftG drops remaining stack",BagCount(Item("blueberry_seed"))==0);
            // Sunny sends NPCs from shelters back to their original routes; capture while actual motion can continue.
            save.weather.PreviewWeather(WeatherKind.Rain);foreach(var _ in Wait(1))yield return null;save.weather.PreviewWeather(WeatherKind.Sunny);
            foreach(var _ in Tap(Key.F5))yield return null;Check("Real F5 writes readable JSON to separate test slot and Saved feedback",save.LastMessage=="Saved" && File.Exists(save.SavePath) && File.ReadAllText(save.SavePath).Contains("\"resources\""));
            var checkpoint=ReadDisk();File.WriteAllText(Path.Combine(save.TestDirectory,"WholeCheckpoint.json"),JsonUtility.ToJson(checkpoint,true));foreach(var _ in Photo("Saved_Outdoor_Play"))yield return null;
            var other=save.resources.First(r=>Vector2.Distance(r.transform.position,new Vector2(18,59))<.1f);while(other.Stage!=ResourceStage.Removed)other.OnToolHit(ToolKind.Axe);rock.OnToolHit(ToolKind.Pickaxe);
            bag.Clear();save.wallet.TryChangeCoins(-100);journal.TryAccept("little_crafter",Npc(3),out _);Npc(0).ChangeFriendship(60);spawner.Spawn(Item("stone"),33,new Vector2(45,59));
            var fade=save.dayTransition;fade.enabled=false;for(int i=0;i<4;i++){save.farm.Water(new Vector3Int(39,62));clock.AdvanceToNextDay();}fade.enabled=true;save.farm.TryHarvest(new Vector3Int(39,62));
            Step05Validation.SetState(clock,4,Season.Winter,9,1200);save.weather.PreviewWeather(WeatherKind.Snow);save.seasonal.Apply();PlayerAt(new Vector2(50,45));yield return null;
            int decisions=save.weather.ResolutionCount;NpcSave[] notified=null;Action observe=()=>notified=save.Capture().npcs.ToArray();journal.Changed+=observe;
            foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;journal.Changed-=observe;
            Check("Real F9 restores every gameplay field after inventory/coins/crop/resource/quest/weather/date mutations",Fingerprint(save.Capture(),true)==Fingerprint(checkpoint,true));
            Check("Restore closes J/modal, unlocks original inputs and does not reroll weather",!ui.IsQuestOpen && !ui.IsOpen && !save.interiors.player.ActionLocked && save.weather.ResolutionCount==decisions && save.LastMessage=="Loaded");
            Check("NPC position/facing exactly restored at final notification before normal movement resumes",notified!=null && notified.All(n=>Vector2.Distance(n.position,checkpoint.npcs.Single(x=>x.id==n.id).position)<.001f && n.facing==checkpoint.npcs.Single(x=>x.id==n.id).facing));
            Check("Earlier checkpoint restores same Whole tree, partial stone, stump and gift/quest state",other.Stage==ResourceStage.Whole && rock.Stage==ResourceStage.Whole && rock.RemainingHits==1 && tree.Stage==ResourceStage.Stump && Npc(0).GiftedToday && journal.GetState("repair_pier")==QuestState.Completed && journal.HasVisited("forest_trip"));foreach(var _ in Photo("Loaded_Outdoor_Play"))yield return null;
            foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;Check("Repeated F9 neither duplicates drops nor rewards",World().Sum(w=>w.Count)==checkpoint.drops.Sum(d=>d.count) && save.wallet.Coins==checkpoint.coins && save.resources.Length==58 && journal.GetState("little_crafter")==QuestState.NotStarted);
            foreach(var _ in WalkTo(new Vector2(44,56)))yield return null;foreach(var _ in WalkTo(new Vector2(44,59)))yield return null;Check("Loaded owner-locked G stack unlocks after actual leave/return",BagCount(Item("blueberry_seed"))==seeds);
            foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in FaceAt(new Vector2(18,57.9f),Key.W))yield return null;foreach(var _ in Hit(6))yield return null;foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;foreach(var _ in Hit(1))yield return null;
            Check("Real tools remove restored whole tree and partial stone",other.Stage==ResourceStage.Removed && rock.Stage==ResourceStage.Removed);foreach(var _ in Tap(Key.F5))yield return null;var removed=ReadDisk();
            Put(checkpoint);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;bool whole=other.Stage==ResourceStage.Whole;Put(removed);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;Check("Both directions: earlier Whole then later Removed checkpoint restore same original objects",whole && other.Stage==ResourceStage.Removed && rock.Stage==ResourceStage.Removed);
            int[] identities={bag.GetInstanceID(),save.clock.GetInstanceID(),save.wallet.GetInstanceID(),save.quests.GetInstanceID(),save.weather.GetInstanceID()};
            for(int i=0;i<3;i++)
            {
                if(i==2)
                {
                    var winter=save.Capture();winter.time.season=winter.weather.season=winter.farm.settledSeason=Season.Winter;winter.weather.kind=WeatherKind.Snow;
                    foreach(var n in winter.npcs)n.giftedToday=false;foreach(var c in winter.farm.cells){c.watered=false;c.cropId="";c.growthDays=c.regrowProgress=0;c.regrowing=false;}Put(winter);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;
                }
                else save.weather.PreviewWeather(WeatherKind.Rain);
                foreach(var _ in Enter(i))yield return null;foreach(var _ in Tap(Key.Digit5))yield return null;int beforeSeed=BagCount(Item("parsnip_seed"));foreach(var _ in Tap(Key.G))yield return null;foreach(var _ in IndoorGo(new Vector2(save.interiors.CurrentRoom.entry.position.x,3.8f)))yield return null;
                foreach(var _ in Tap(Key.F5))yield return null;var inside=ReadDisk();Check("Real indoor F5 stores room/door/return point and logical room drop "+i,save.LastMessage=="Saved" && inside.location.roomId==save.rooms[i].id && inside.location.doorId==save.rooms[i].doorId && inside.drops.Any(d=>d.roomId==save.rooms[i].id) && BagCount(Item("parsnip_seed"))==beforeSeed-1);
                foreach(var _ in Exit())yield return null;PlayerAt(new Vector2(45,45));yield return null;save.wallet.TryChangeCoins(-1);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;
                Check("Real F9 returns to exact saved room/pose, original objects, hidden particles "+i,save.interiors.CurrentRoom!=null && save.interiors.CurrentRoom.gameObject.scene.name==save.rooms[i].id && Vector2.Distance(bag.transform.position,inside.playerPosition)<.05f && !save.weatherVFX.ShowingPrecipitation && new[]{bag.GetInstanceID(),save.clock.GetInstanceID(),save.wallet.GetInstanceID(),save.quests.GetInstanceID(),save.weather.GetInstanceID()}.SequenceEqual(identities) && SceneManager.sceneCount==2);
                foreach(var _ in Photo("Loaded_Room_"+i+"_Play"))yield return null;
                foreach(var _ in WalkTo(new Vector2(save.interiors.CurrentRoom.entry.position.x,2.1f)))yield return null;Check("Actual indoor restored drop picks up once "+i,BagCount(Item("parsnip_seed"))==beforeSeed);
                foreach(var _ in Exit())yield return null;Check("Original south E exits to saved actual return point "+i,save.interiors.CurrentRoom==null && Vector2.Distance(bag.transform.position,inside.location.returnPosition)<.05f && SceneManager.sceneCount==1 && save.weatherVFX.ShowingPrecipitation);
            }
            // Declare a Spring wet crop fixture for a real bedside sleep + stable post-fade autosave.
            var sleep=save.Capture();sleep.time.season=sleep.weather.season=sleep.farm.settledSeason=Season.Spring;sleep.weather.kind=WeatherKind.Rain;sleep.weather.springRain=1;
            F(sleep,39).tilled=F(sleep,39).watered=true;F(sleep,39).cropId="parsnip_seed";F(sleep,39).growthDays=1;Put(sleep);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;
            foreach(var _ in Enter(0))yield return null;foreach(var _ in IndoorGo(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;int oldDay=clock.Day;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(1))yield return null;clock.IsPaused=true;
            var auto=ReadDisk();Check("Real bed E autosaves only stable next date/crop/rain after fade",save.LastMessage=="Saved" && auto.time.day==oldDay+1 && auto.farm.cells.Single(c=>c.x==39 && c.y==62).growthDays==2 && auto.weather.kind==WeatherKind.Rain && auto.location.roomId==save.rooms[0].id && !save.dayTransition.IsTransitioning && !save.IsBusy);
            foreach(var _ in Photo("Autosaved_Bed_Play"))yield return null;
            foreach(var _ in Tap(Key.Digit4))yield return null;byte[] beforeTool=File.ReadAllBytes(save.SavePath);walking=true;var pointer=new Vector2(20,Screen.height-20);SetMouse(new MouseState{position=pointer});yield return null;SetMouse(new MouseState{position=pointer}.WithButton(MouseButton.Left));yield return null;bool acting=save.tools.IsActing;SetKey(Key.F5);yield return null;SetKey(Key.F9);yield return null;SetKey();SetMouse(new MouseState{position=pointer});yield return null;walking=false;foreach(var _ in Wait(.4f))yield return null;
            Check("Real F5/F9 during unfinished tool action reject without write or persistent input lock",acting && save.LastMessage.StartsWith("Busy") && File.ReadAllBytes(save.SavePath).SequenceEqual(beforeTool) && !save.IsRestoring && !save.interiors.player.ActionLocked);
            foreach(var _ in Exit())yield return null;foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;Check("Loading bed autosave restores once without growing another day",clock.Day==auto.time.day && Cell(new Vector3Int(39,62)).growthDays==2 && save.interiors.CurrentRoom!=null);foreach(var _ in Exit())yield return null;
            byte[] formal=File.ReadAllBytes(save.SavePath);Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);foreach(var _ in Tap(Key.F5))yield return null;bool busy=save.LastMessage.StartsWith("Busy");foreach(var _ in Wait(1))yield return null;clock.IsPaused=true;
            Check("F5 during date fade rejects;02:00 never triggers bed autosave",busy && File.ReadAllBytes(save.SavePath).SequenceEqual(formal) && !save.interiors.player.ActionLocked);
            foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;Check("F9 after rejected busy action restores usable input and saved date",save.LastMessage=="Loaded" && clock.Day==auto.time.day && !save.interiors.player.ActionLocked);
            File.AppendAllText(Report,"\n真实输入经合成Keyboard/Mouse→原Input System/uGUI/物理；API/fixture包括远程站位、额外材料/箱内容、跨日/冬季状态、两份已验证测试JSON切换及床前湿作物。只写Logs/Step15-SaveFixture，不碰用户正式槽。Windows独立验证另见Step15-WindowsBuild/Write/Read报告；人工多分辨率/长期游玩：NOT TESTED。\n");
        }
        static IEnumerator Restart()
        {
            clock.IsPaused=true;var auto=ReadDisk();Check("Third Play retains file but initializes world without autoload",save.wallet.Coins==300 && Empty() && clock.Day==1 && clock.Season==Season.Spring && journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted) && save.interiors.CurrentRoom==null);
            foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;
            Check("Real F9 across separate Play restores actual disk autosave and indoor return metadata",save.LastMessage=="Loaded" && clock.Year==auto.time.year && clock.Day==auto.time.day && save.wallet.Coins==auto.coins && save.interiors.CurrentRoom.gameObject.scene.name==auto.location.roomId && Cell(new Vector3Int(39,62)).growthDays==2 && save.weather.CurrentWeather==auto.weather.kind && journal.GetState("repair_pier")==QuestState.Completed);
            foreach(var _ in Exit())yield return null;foreach(var _ in Tap(Key.I))yield return null;bool bagWorks=ui.IsOpen;foreach(var _ in Tap(Key.Tab))yield return null;foreach(var _ in Tap(Key.J))yield return null;Check("After disk restart: E exit, I/Tab/J remain functional",bagWorks && !ui.IsOpen && ui.IsQuestOpen && save.interiors.CurrentRoom==null && !save.interiors.player.ActionLocked && !save.feedback.transform.parent.gameObject.activeSelf);foreach(var _ in Photo("Reloaded_Next_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
        }
        static IEnumerator MotionDiagnostic()
        {
            clock.IsPaused=true;var d=JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(save.TestDirectory,"WholeCheckpoint.json")));Put(d);
            foreach(var _ in Wait(1))yield return null;NpcSave[] atNotify=null;Action observe=()=>atNotify=save.Capture().npcs.ToArray();journal.Changed+=observe;
            foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;journal.Changed-=observe;
            string detail=string.Join("\n",atNotify.Select(n=>n.id+" saved="+d.npcs.Single(x=>x.id==n.id).position+" notified="+n.position+" later="+save.npcs.Single(m=>m.npc.profile.id==n.id).GetComponent<Rigidbody2D>().position));File.WriteAllText("Logs/Step15-NpcMotion.txt",detail);
            Check("Diagnostic actual F9 restores exact NPC pose before resume",atNotify.All(n=>Vector2.Distance(n.position,d.npcs.Single(x=>x.id==n.id).position)<.001f && n.facing==d.npcs.Single(x=>x.id==n.id).facing));
        }
        static IEnumerator BusinessFollowup()
        {
            clock.IsPaused=true;foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;foreach(var _ in Exit())yield return null;
            Check("Followup loads disk bed snapshot and exits through original E",save.LastMessage=="Loaded" && save.interiors.CurrentRoom==null);
            foreach(var p in new[]{new Vector2(23,62.8f),new Vector2(69,23.8f)})
            {
                foreach(var _ in FaceAt(p,Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;int before=BagCount(Item("wood"));int slot=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==Item("wood"));
                foreach(var _ in Click(ui.bagSlots[slot],false,true))yield return null;Check("After load chest stores original bag stack",ui.storageUI.IsOpen && BagCount(Item("wood"))==0);
                int chestSlot=Enumerable.Range(0,24).First(i=>ui.storageUI.Current.Slots.GetSlot(i).Item==Item("wood"));foreach(var _ in Click(ui.storageUI.chestSlots[chestSlot],false,true))yield return null;Check("After load chest returns wood while preserving other saved contents",BagCount(Item("wood"))==before && ui.storageUI.Current.Slots.GetSlot(0).Count>0);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            int rope=BagCount(Item("rope"));bag.AddItem(Item("fiber"),4);foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(ui.craftingUI.recipeButtons[2]))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;Check("After load workbench consumes fixture4fiber into one additional rope",BagCount(Item("fiber"))==0 && BagCount(Item("rope"))==rope+1);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Enter(1))yield return null;foreach(var _ in IndoorGo(new Vector2(235,9.3f)))yield return null;foreach(var _ in Tap(Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;int coins=save.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("After load indoor shop BUY works",save.wallet.Coins==coins-20);foreach(var _ in ClickButton(ui.shopUI.sellTab))yield return null;int row=Array.FindIndex(ui.shopUI.rowIcons,icon=>icon.sprite==Item("wood").icon);foreach(var _ in ClickButton(ui.shopUI.rowButtons[row]))yield return null;coins=save.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("After load indoor SELL uses restored wallet/inventory",save.wallet.Coins==coins+2);foreach(var _ in Photo("Postload_Shop_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;foreach(var _ in Exit())yield return null;
            bag.SelectHotbar(4);foreach(var _ in Catch(0))yield return null;int friends=Npc(0).Friendship;foreach(var _ in ClickButton(talk.giftButton))yield return null;Check("After load independent new-day gift works with restored date",Npc(0).GiftedToday && Npc(0).Friendship>friends);foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Catch(2))yield return null;coins=save.wallet.Coins;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("After load Ready exploration turn-in awards exactly50G",journal.GetState("forest_trip")==QuestState.Completed && save.wallet.Coins==coins+50);foreach(var _ in Tap(Key.F9))yield return null;foreach(var _ in Loaded())yield return null;Check("F9 from dialogue rolls reward/gift back without duplicate reward",journal.GetState("forest_trip")==QuestState.Active && journal.HasVisited("forest_trip") && !Npc(0).GiftedToday && !talk.IsOpen);foreach(var _ in Exit())yield return null;
            byte[] formal=File.ReadAllBytes(save.SavePath);foreach(var _ in Tap(Key.W))yield return null;PlayerAt(Step12Setup.Approaches[2]+Vector2.up*.4f);yield return null;walking=true;SetKey(Key.E);yield return null;SetKey(Key.F9);yield return null;bool blocked=save.LastMessage.StartsWith("Busy") && !save.IsRestoring;SetKey();yield return null;while(save.interiors.IsTransitioning)yield return null;walking=false;
            Check("Actual F9 during additive entrance rejects and preserves file/one room/input",blocked && save.interiors.CurrentRoom!=null && SceneManager.sceneCount==2 && File.ReadAllBytes(save.SavePath).SequenceEqual(formal) && !save.interiors.player.ActionLocked);foreach(var _ in Exit())yield return null;
            save.weather.PreviewWeather(WeatherKind.Sunny);foreach(var _ in FaceAt(new Vector2(40.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;bool dry=!Cell(new Vector3Int(40,62)).watered;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;Check("After load hoe and can retain correct dry/wet behavior",dry && Cell(new Vector3Int(40,62)).watered);
            var fade=save.dayTransition;fade.enabled=false;for(int i=0;i<2;i++){save.farm.Water(new Vector3Int(39,62));clock.AdvanceToNextDay();}fade.enabled=true;if(!bag.GetSlot(7).IsEmpty)bag.Transfer(7,20);bag.SelectHotbar(7);
            foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;int produce=BagCount(Item("parsnip"));bool mature=Cell(new Vector3Int(39,62)).IsMature;foreach(var _ in WorldClick())yield return null;foreach(var _ in WalkTo(new Vector2(39.5f,62.1f)))yield return null;Check("After load API growth fixture then actual mature harvest/pickup",mature && Cell(new Vector3Int(39,62)).crop==null && BagCount(Item("parsnip"))==produce+1);foreach(var _ in Photo("Postload_Harvest_Play"))yield return null;
        }
        static void Finish(){SessionState.SetInt(Pass,SessionState.GetInt(Failures,0)==0?SessionState.GetInt(Pass,0)+1:3);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}

