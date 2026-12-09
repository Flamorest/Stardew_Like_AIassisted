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
    public static class Step14PlayCheck
    {
        const string Running="FarmLab.Step14.Check", Pass="FarmLab.Step14.Pass", Failures="FarmLab.Step14.Failures";
        const string Report="Assets/Docs/Step14/PLAYMODE_VALIDATION.md";
        const string DataReport="Assets/Docs/Step14/VALIDATION.md";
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
        static Step14PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Step 14 complete acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            SessionState.SetBool("FarmLab.Step14.VisualOnly",false);
            Step14Validation.Run();
            SessionState.SetBool(Running,true); SessionState.SetInt(Pass,0); SessionState.SetInt(Failures,0);
            File.WriteAllText(Report,"# Step 14 Play Mode 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n合成 Keyboard / Mouse 经过真实 Input System 和 uGUI EventSystem，不直接调用点击处理函数。\n\n");
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Farm Lab/Run Step 14 snow visual followup")]
        public static void RunVisualFollowup()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Step14Setup.ScenePath);
            SessionState.SetBool("FarmLab.Step14.VisualOnly",true);SessionState.SetBool(Running,true);SessionState.SetInt(Pass,4);SessionState.SetInt(Failures,0);
            File.AppendAllText(Report,"\n## 雪花全视野与进出屋定向复核\n\n");EditorApplication.isPlaying=true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
            {
                ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); bag=ui.inventory;
                spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
                keyboard=InputSystem.AddDevice<Keyboard>("Step14CheckKeyboard"); mouse=InputSystem.AddDevice<Mouse>("Step14CheckMouse");
                previousBackground=InputSystem.settings.backgroundBehavior;
                previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground=true;
                EditorApplication.isPaused=false;
                InputSystem.onBeforeUpdate+=QueueForGameUpdate;
                next=Time.realtimeSinceStartup+.1f; started=Time.realtimeSinceStartup;
                routine=SessionState.GetBool("FarmLab.Step14.VisualOnly",false) ? VisualFollowup() : SessionState.GetInt(Pass,0)==0 ? Api() : SessionState.GetInt(Pass,0)==1 ? Exercise() : Restart();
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
                    Debug.Log("STEP14_PLAY_CHECK_COMPLETE failures="+SessionState.GetInt(Failures,0));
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

        static QuestJournal journal=>bag.GetComponent<QuestJournal>();
        static NpcDialogueUI talk=>ui.dialogueUI;
        static GameTime clock=>UnityEngine.Object.FindFirstObjectByType<GameTime>();
        static WeatherSystem weather=>UnityEngine.Object.FindFirstObjectByType<WeatherSystem>();
        static SeasonalVisuals seasons=>weather.GetComponent<SeasonalVisuals>();
        static WeatherVFX vfx=>weather.GetComponentInChildren<WeatherVFX>();
        static FarmField field=>UnityEngine.Object.FindFirstObjectByType<FarmField>();
        static NpcInteractable Npc(int i)=>journal.givers[i];
        static NpcScheduleMover Mover(int i)=>Npc(i).GetComponent<NpcScheduleMover>();
        static ItemDefinition Item(string id)=>Step09Setup.Item(id);
        static void PlayerAt(Vector2 p){var body=bag.GetComponent<Rigidbody2D>();body.position=p;body.linearVelocity=Vector2.zero;bag.transform.position=p;Physics2D.SyncTransforms();}
        static FarmCell Cell(Vector3Int p){field.TryGetCell(p,out var state);return state;}
        static string Topology()
        {
            var rows=new List<string>();foreach(var map in seasons.tilemaps)foreach(var p in map.cellBounds.allPositionsWithin)
                if(map.HasTile(p))rows.Add(map.name+":"+p+":"+map.GetColor(p)+":"+map.GetTransformMatrix(p));
            return string.Join(";",rows);
        }
        static IEnumerator Api()
        {
            clock.IsPaused=true;var fade=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();fade.enabled=false;
            File.AppendAllText(DataReport,"\n## Play 内运行的 API / Editor 日期夹具（不是玩家输入）\n\n");
            int events=0;weather.WeatherChanged+=()=>events++;
            int count=weather.ResolutionCount;var first=weather.CurrentWeather;for(int i=0;i<50;i++)weather.EnsureWeatherForDate();
            Check("API initial date resolved once;50 same-date requests are idempotent with no event",count==1 && weather.ResolutionCount==count && weather.CurrentWeather==first && events==0);
            bool valid=true,repeat=true;int rainy=0,snowy=0;
            for(int s=0;s<4;s++)for(int y=1;y<=30;y++)for(int d=1;d<=28;d++)
            {var w=weather.WeatherFor(y,(Season)s,d);valid&=s==3?w!=WeatherKind.Rain:w!=WeatherKind.Snow;repeat&=w==weather.WeatherFor(y,(Season)s,d);if(w==WeatherKind.Rain)rainy++;if(w==WeatherKind.Snow)snowy++;}
            Check("API3360 numeric dates repeat exactly; seasonal allowed weather, nontrivial rain/snow",valid && repeat && rainy>100 && snowy>100);
            weather.springRain=weather.summerRain=weather.fallRain=weather.winterSnow=0;
            Check("API Inspector probability0 produces all sunny",Enumerable.Range(0,4).All(s=>weather.WeatherFor(1,(Season)s,1)==WeatherKind.Sunny));
            weather.springRain=weather.summerRain=weather.fallRain=weather.winterSnow=1;
            Check("API Inspector probability1 produces rain in3 seasons and snow in winter",Enumerable.Range(0,4).All(s=>weather.WeatherFor(1,(Season)s,1)==(s==3?WeatherKind.Snow:WeatherKind.Rain)));
            int seed=weather.seed;weather.springRain=.5f;var sample=Enumerable.Range(1,28).Select(d=>weather.WeatherFor(2,Season.Spring,d)).ToArray();weather.seed++;
            Check("API seed changes daily sequence while remaining repeatable",!sample.SequenceEqual(Enumerable.Range(1,28).Select(d=>weather.WeatherFor(2,Season.Spring,d))));weather.seed=seed;
            weather.springRain=weather.summerRain=weather.fallRain=weather.winterSnow=0;weather.PreviewWeather(WeatherKind.Sunny);
            foreach(var before in new[]{Season.Spring,Season.Fall,Season.Winter})
            {
                Step05Validation.SetState(clock,3,before,28,1550);weather.EnsureWeatherForDate();seasons.Apply();foreach(var m in Enumerable.Range(0,4).Select(Mover))m.RefreshSchedule();
                var plans=Enumerable.Range(0,4).Select(i=>Mover(i).RoutePlans).ToArray();count=weather.ResolutionCount;int e=events,applied=seasons.ApplyCount;
                clock.AdvanceToNextDay();weather.EnsureWeatherForDate();
                Check("API boundary "+before+"28: one date resolution, zero Sunny->Sunny events, one seasonal apply and one plan/NPC",weather.ResolutionCount==count+1 && events==e && seasons.ApplyCount==applied+1 && Enumerable.Range(0,4).All(i=>Mover(i).RoutePlans==plans[i]+1) && clock.Day==1 && clock.Season==(Season)(((int)before+1)%4) && clock.Year==(before==Season.Winter?4:3));
            }
            var crop=field.crops.First(c=>c.seedItem==Item("parsnip_seed"));
            for(int order=0;order<2;order++)
            {
                weather.springRain=0;Step05Validation.SetState(clock,10+order,Season.Spring,1,360);weather.EnsureWeatherForDate();weather.PreviewWeather(WeatherKind.Sunny);
                if(order==0){field.enabled=false;field.enabled=true;}else{weather.enabled=false;weather.enabled=true;}
                var p=field.originCell+Vector3Int.right*order;bag.AddItem(crop.seedItem,1);field.Till(p);field.TryPlant(p,crop);
                weather.springRain=1;count=weather.ResolutionCount;clock.AdvanceToNextDay();
                Check("API order"+order+": dry yesterday gets NO growth from today's rain; settles wet once",Cell(p).growthDays==0 && Cell(p).watered && weather.ResolutionCount==count+1);
                var fresh=field.originCell+new Vector3Int(4+order,0);field.Till(fresh);Check("API order"+order+": new till in rain wets immediately without growth",Cell(fresh).watered && Cell(p).growthDays==0);
                count=weather.ResolutionCount;int e=events;clock.AdvanceToNextDay();
                Check("API order"+order+": yesterday rain grows once, Rain->Rain emits no event and remains wet",Cell(p).growthDays==1 && Cell(p).watered && weather.ResolutionCount==count+1 && events==e);
                weather.springRain=0;clock.AdvanceToNextDay();Check("API order"+order+": rain yesterday grows once then Sunny dries",Cell(p).growthDays==2 && !Cell(p).watered);
                clock.AdvanceToNextDay();Check("API order"+order+": sunny dry day has no growth",Cell(p).growthDays==2 && !Cell(p).watered);
            }
            weather.winterSnow=1;Step05Validation.SetState(clock,12,Season.Fall,28,1550);weather.EnsureWeatherForDate();count=weather.ResolutionCount;var planBefore=Enumerable.Range(0,4).Select(i=>Mover(i).RoutePlans).ToArray();clock.AdvanceToNextDay();
            Check("API snow new day never waters; original off-season crops cleared; one resolution/plan",weather.CurrentWeather==WeatherKind.Snow && !Cell(field.originCell).watered && Cell(field.originCell).crop==null && weather.ResolutionCount==count+1 && Enumerable.Range(0,4).All(i=>Mover(i).RoutePlans==planBefore[i]+1));
            var snowCell=field.originCell+new Vector3Int(7,0);field.Till(snowCell);Check("API new winter till stays dry under snow",!Cell(snowCell).watered);
            string topology=Topology();var transforms=seasons.props.Select(p=>p.renderer.transform.position).ToArray();
            var tree=seasons.props.First(p=>p.stumps.Length==4).resource;for(int i=0;i<tree.maxHits;i++)tree.OnToolHit(ToolKind.Axe);
            var stumpShape=tree.GetComponent<BoxCollider2D>().size;var removed=seasons.props.Last(p=>p.stumps.Length==4).resource;for(int i=0;i<removed.maxHits+removed.stumpHits;i++)removed.OnToolHit(ToolKind.Axe);yield return null;
            int resources=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length;bool sprites=true;
            for(int s=0;s<4;s++)
            {
                seasons.PreviewSeason((Season)s);
                sprites &= tree.Stage==ResourceStage.Stump && tree.GetComponent<SpriteRenderer>().sprite==seasons.props.First(p=>p.resource==tree).stumps[s] && tree.GetComponent<BoxCollider2D>().size==stumpShape;
                sprites &= seasons.props.Where(p=>p.renderer!=null && p.resource!=tree).All(p=>p.renderer.sprite==p.seasons[s]);
            }
            Check("API four real swaps preserve all tile coordinates/colors/transforms and prop positions",Topology()==topology && seasons.props.Where(p=>p.renderer!=null).All(p=>p.renderer.transform.position==transforms[Array.FindIndex(seasons.props,x=>x.renderer==p.renderer)]));
            Check("API stump stays stump and removed resource never respawns across4 seasons",sprites && removed==null && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==resources);
            int a=seasons.ApplyCount;seasons.PreviewSeason(Season.Winter);Check("API repeated same season does no work",seasons.ApplyCount==a);
            Step05Validation.SetState(clock,1,Season.Spring,1,360);weather.PreviewWeather(WeatherKind.Sunny);foreach(var m in Enumerable.Range(0,4).Select(Mover)){m.enabled=false;m.enabled=true;}
            var sunny=Enumerable.Range(0,4).Select(i=>Mover(i).RoutePlans).ToArray();weather.PreviewWeather(WeatherKind.Rain);
            Check("API current-day weather change replans once to4 shelters",Enumerable.Range(0,4).All(i=>Mover(i).TargetCell==Mover(i).shelter.targetCell && Mover(i).RoutePlans==sunny[i]+1));
            weather.PreviewWeather(WeatherKind.Snow);Check("API Rain->Snow same destinations do not redundantly BFS",Enumerable.Range(0,4).All(i=>Mover(i).RoutePlans==sunny[i]+1));
            Step05Validation.SetState(clock,1,Season.Spring,1,1070);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;
            Check("API bad-weather evening uses original evening schedule",Enumerable.Range(0,4).All(i=>Mover(i).CurrentPeriod==2 && Mover(i).TargetCell==Mover(i).schedule[2].targetCell));
            yield return null;
        }
        static IEnumerable<int> Catch(int i)
        {
            foreach(var _ in Tap(Key.W))yield return 0;PlayerAt((Vector2)Npc(i).GetComponent<Rigidbody2D>().position+Vector2.down*1.1f);yield return 0;
            foreach(var _ in Tap(Key.E))yield return 0;Check("Real E opens original NPC in bad weather: "+Npc(i).profile.id,talk.IsOpen && talk.Current==Npc(i));
            if(!talk.IsOpen)throw new InvalidOperationException("NPC catch failed "+i);
        }
        static IEnumerable<int> Hit(int times)
        {for(int i=0;i<times;i++){foreach(var _ in WorldClick())yield return 0;foreach(var _ in Wait(.36f))yield return 0;}}
        static IEnumerable<int> Photo(string name)
        {yield return 0;yield return 0;ScreenCapture.CaptureScreenshot("Assets/Docs/Step14/"+name+".png");yield return 0;}
        static IEnumerable<int> IndoorGo(Vector2 target)
        {
            var room=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>().CurrentRoom;var path=Step12Validation.Route(room,bag.transform.position,target);
            if(path.Count==0 && Vector2Int.FloorToInt(bag.transform.position)!=Vector2Int.FloorToInt(target))throw new InvalidOperationException("No interior route");
            foreach(var p in path)foreach(var _ in WalkTo(p))yield return 0;foreach(var _ in WalkTo(target))yield return 0;
        }
        static IEnumerator Exercise()
        {
            clock.IsPaused=true;var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
            var playerId=bag.GetInstanceID();var npcIds=journal.givers.Select(n=>n.GetInstanceID()).ToArray();var journalId=journal.GetInstanceID();
            Check("Fresh Play after API restores calendar/bag/300G/quests/resources",clock.Day==1 && clock.Season==Season.Spring && Empty() && journal.wallet.Coins==300 && journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted) && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.RemainingHits==r.maxHits));
            PlayerAt(new Vector2(31,63));weather.PreviewWeather(WeatherKind.Sunny);
            foreach(var s in new[]{Season.Spring,Season.Summer,Season.Fall,Season.Winter})
            {seasons.PreviewSeason(s);foreach(var _ in Wait(.5f))yield return null;foreach(var _ in Photo("Season_"+s+"_Play"))yield return null;}
            seasons.Apply();weather.PreviewWeather(WeatherKind.Rain);foreach(var _ in Wait(2))yield return null;
            Check("Native rain particles alive outdoors; snow absent; HUD RAIN",vfx.ShowingPrecipitation && vfx.rain.particleCount>0 && vfx.snow.particleCount==0 && vfx.weatherText.text=="RAIN");foreach(var _ in Photo("Rain_Outdoor_Play"))yield return null;
            PlayerAt(new Vector2(45,46));foreach(var _ in Wait(19))yield return null;
            Check("All4 original NPCs physically reach distinct rain shelters",Enumerable.Range(0,4).All(i=>Vector2.Distance(Mover(i).GetComponent<Rigidbody2D>().position,Mover(i).grid.GetCellCenterWorld(Mover(i).shelter.targetCell))<.05f && Mover(i).State==NpcMotionState.Idle));
            weather.PreviewWeather(WeatherKind.Sunny);foreach(var _ in Wait(17))yield return null;
            Check("Sunny returns all4 morning routes and actual arrivals",Enumerable.Range(0,4).All(i=>Mover(i).TargetCell==Mover(i).schedule[0].targetCell && Vector2.Distance(Mover(i).transform.position,Mover(i).grid.GetCellCenterWorld(Mover(i).TargetCell))<.05f) && vfx.rain.particleCount==0 && vfx.snow.particleCount==0);
            weather.PreviewWeather(WeatherKind.Snow);foreach(var _ in Wait(17))yield return null;
            Check("All4 reach snow shelters; slower snow alive, rain absent",Enumerable.Range(0,4).All(i=>Vector2.Distance(Mover(i).transform.position,Mover(i).grid.GetCellCenterWorld(Mover(i).shelter.targetCell))<.05f) && vfx.snow.particleCount>0 && vfx.rain.particleCount==0 && vfx.snowSpeed<vfx.rainSpeed);
            seasons.PreviewSeason(Season.Winter);PlayerAt(new Vector2(31,63));foreach(var _ in Wait(2))yield return null;foreach(var _ in Photo("Snow_Outdoor_Play"))yield return null;seasons.Apply();weather.PreviewWeather(WeatherKind.Rain);
            bag.AddItem(Item("stone"),1);bag.SelectHotbar(0);foreach(var _ in Catch(0))yield return null;foreach(var _ in ClickButton(talk.topicButtons[0]))yield return null;Check("Rain NPC topic and Talking pause intact",talk.bodyText.text==Npc(0).profile.topics[0].response && Mover(0).State==NpcMotionState.Talking);foreach(var _ in ClickButton(talk.backButton))yield return null;foreach(var _ in ClickButton(talk.giftButton))yield return null;
            Check("Rain gift consumes original item once with same relationship",Npc(0).Friendship==10 && Npc(0).GiftedToday && Empty());foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Rain quest accepts on original giver",journal.GetState("repair_pier")==QuestState.Active);foreach(var _ in Tap(Key.Escape))yield return null;
            for(int i=1;i<4;i++){foreach(var _ in Catch(i))yield return null;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Original bad-weather quest giver "+i,journal.GetState(journal.definitions[i].id)==QuestState.Active);foreach(var _ in Tap(Key.Escape))yield return null;}
            bag.AddItem(Item("wood"),10);bag.AddItem(Item("stone"),5);foreach(var _ in Catch(0))yield return null;int coins=journal.wallet.Coins;foreach(var _ in ClickButton(talk.questButton))yield return null;Check("Rain real turn-in consumes10wood5stone, +100G once, preserves friendship/gift flag",journal.GetState("repair_pier")==QuestState.Completed && journal.wallet.Coins==coins+100 && Npc(0).Friendship==10 && Npc(0).GiftedToday);foreach(var _ in Photo("Rain_Quest_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Tap(Key.F8))yield return null;foreach(var _ in Tap(Key.Digit1))yield return null;foreach(var _ in FaceAt(new Vector2(20,62.9f),Key.W))yield return null;
            var tree=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>Vector2.Distance(r.transform.position,new Vector2(20,64))<.1f);int hp=tree.RemainingHits;foreach(var _ in Tap(Key.J))yield return null;foreach(var _ in WorldClick())yield return null;foreach(var _ in Tap(Key.G))yield return null;Check("Rain J modal blocks tool/G above particles",ui.IsQuestOpen && tree.RemainingHits==hp && bag.GetSlot(0).Item==Item("axe"));foreach(var _ in Photo("Rain_Journal_Play"))yield return null;foreach(var _ in Tap(Key.Escape))yield return null;
            foreach(var _ in Hit(4))yield return null;Check("Real axe hits create original stump",tree.Stage==ResourceStage.Stump);seasons.PreviewSeason(Season.Winter);Check("Harvested stump stays stump under winter appearance",tree.GetComponent<SpriteRenderer>().sprite==seasons.props.First(p=>p.resource==tree).stumps[3]);foreach(var _ in Hit(2))yield return null;foreach(var _ in WalkTo(new Vector2(20,63.7f)))yield return null;foreach(var _ in Wait(.5f))yield return null;Check("Resource drops auto-pick and tree remains removed",tree==null && BagCount(Item("wood"))>=5);seasons.Apply();
            foreach(var _ in Tap(Key.Digit2))yield return null;foreach(var _ in FaceAt(new Vector2(24,55.9f),Key.W))yield return null;var stone=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>Vector2.Distance(r.transform.position,new Vector2(24,57))<.1f);foreach(var _ in Hit(2))yield return null;foreach(var _ in WalkTo(new Vector2(24,56.7f)))yield return null;Check("Real pickaxe and pickup work in rain",stone==null && BagCount(Item("stone"))>0);
            foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;var p=new Vector3Int(39,62);Check("Real hoe tills and rain immediately wets",Cell(p).tilled && Cell(p).watered);
            bag.AddItem(Item("parsnip_seed"),2);int slot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==Item("parsnip_seed"));foreach(var _ in Tap((Key)((int)Key.Digit1+slot)))yield return null;foreach(var _ in WorldClick())yield return null;Check("Real sow in rain consumes1seed without instant growth",Cell(p).crop!=null && Cell(p).growthDays==0 && BagCount(Item("parsnip_seed"))==1);
            weather.springRain=1;
            for(int i=0;i<3;i++)
            {
                weather.PreviewWeather(i==2?WeatherKind.Snow:WeatherKind.Rain);
                foreach(var _ in Tap(Key.W))yield return null;PlayerAt(Step12Setup.Approaches[i]+Vector2.up*.4f);yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;yield return null;
                Check("Real E room entry hides/clears particles "+i,t.CurrentRoom!=null && !vfx.ShowingPrecipitation && vfx.rain.particleCount==0 && vfx.snow.particleCount==0 && SceneManager.sceneCount==2);
                if(t.CurrentRoom==null)throw new InvalidOperationException("Door failed "+i);
                foreach(var _ in Photo(i==2?"Snow_Interior_Play":"Rain_Interior_"+i+"_Play"))yield return null;
                if(i==0)
                {
                    weather.PreviewWeather(WeatherKind.Sunny);foreach(var _ in IndoorGo(new Vector2(168.3f,8)))yield return null;foreach(var _ in Tap(Key.D))yield return null;int day=clock.Day;int resolutions=weather.ResolutionCount;var plans=Enumerable.Range(0,4).Select(n=>Mover(n).RoutePlans).ToArray();
                    foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;
                    Check("Real bed E: one day/weather/plan, yesterday growth then today rain, particles hidden",clock.Day==day+1 && weather.ResolutionCount==resolutions+1 && weather.CurrentWeather==WeatherKind.Rain && Cell(p).growthDays==1 && Cell(p).watered && !vfx.ShowingPrecipitation && Enumerable.Range(0,4).All(n=>Mover(n).RoutePlans==plans[n]+1));
                }
                if(i==1)
                {
                    foreach(var _ in IndoorGo(new Vector2(235,9.3f)))yield return null;foreach(var _ in Tap(Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;coins=journal.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Indoor original shop BUY/wallet in rain",ui.shopUI.IsOpen && journal.wallet.Coins==coins-20);foreach(var _ in ClickButton(ui.shopUI.sellTab))yield return null;int woodRow=Array.FindIndex(ui.shopUI.rowIcons,icon=>icon.sprite==Item("wood").icon);foreach(var _ in ClickButton(ui.shopUI.rowButtons[woodRow]))yield return null;coins=journal.wallet.Coins;foreach(var _ in ClickButton(ui.shopUI.tradeOne))yield return null;Check("Indoor original SELL wood +2G",journal.wallet.Coins==coins+2);foreach(var _ in Tap(Key.J))yield return null;Check("J exclusive with shop/bag indoors",ui.IsQuestOpen && !ui.IsOpen && !ui.shopUI.IsOpen);foreach(var _ in Tap(Key.Escape))yield return null;
                }
                foreach(var _ in IndoorGo(new Vector2(t.CurrentRoom.entry.position.x,1.8f)))yield return null;foreach(var _ in Tap(Key.S))yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;foreach(var _ in Wait(1))yield return null;
                Check("Real exit restores current precipitation and original identities "+i,t.CurrentRoom==null && vfx.ShowingPrecipitation && (i==2?vfx.snow.particleCount>0:vfx.rain.particleCount>0) && SceneManager.sceneCount==1 && bag.GetInstanceID()==playerId && journal.GetInstanceID()==journalId && journal.givers.Select(n=>n.GetInstanceID()).SequenceEqual(npcIds));
                foreach(var _ in Photo(i==2?"Snow_Exit_Play":"Rain_Exit_"+i+"_Play"))yield return null;
            }
            weather.PreviewWeather(WeatherKind.Sunny);
            foreach(var _ in FaceAt(new Vector2(40.5f,60.9f),Key.W))yield return null;foreach(var _ in Tap(Key.Digit3))yield return null;foreach(var _ in Hit(1))yield return null;var dry=new Vector3Int(40,62);bool wasDry=!Cell(dry).watered;foreach(var _ in Tap(Key.Digit4))yield return null;foreach(var _ in Hit(1))yield return null;Check("Sunny original can wets new dry tilled cell",wasDry && Cell(dry).watered);
            foreach(var position in new[]{new Vector2(23,62.8f),new Vector2(69,23.8f)})
            {
                foreach(var _ in FaceAt(position,Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;Check("Original chest E works",ui.storageUI.IsOpen);
                int index=Enumerable.Range(0,24).First(n=>bag.GetSlot(n).Item==Item("wood"));int wood=BagCount(Item("wood"));foreach(var _ in Click(ui.bagSlots[index],false,true))yield return null;Check("Shift click stores wood in original chest",BagCount(Item("wood"))==0 && Count(ui.storageUI.Current.Slots,Item("wood"))==wood);foreach(var _ in Click(ui.storageUI.chestSlots[0],false,true))yield return null;Check("Shift click withdraws original stack",BagCount(Item("wood"))==wood);foreach(var _ in Tap(Key.Escape))yield return null;
            }
            bag.AddItem(Item("fiber"),4);foreach(var _ in FaceAt(new Vector2(34,64.9f),Key.W))yield return null;foreach(var _ in Tap(Key.E))yield return null;foreach(var _ in ClickButton(ui.craftingUI.recipeButtons[2]))yield return null;foreach(var _ in ClickButton(ui.craftingUI.craftButton))yield return null;Check("Workbench real click consumes4fiber into1rope",BagCount(Item("fiber"))==0 && BagCount(Item("rope"))==1);foreach(var _ in Tap(Key.Escape))yield return null;
            int woodSlot=Enumerable.Range(0,8).First(n=>bag.GetSlot(n).Item==Item("wood"));bag.SelectHotbar(woodSlot);PlayerAt(new Vector2(44,59));yield return null;int oldWood=BagCount(Item("wood"));foreach(var _ in Tap(Key.G))yield return null;Check("Real G drops exactly1",BagCount(Item("wood"))==oldWood-1);foreach(var _ in Tap(Key.G,true))yield return null;Check("Real ShiftG drops remaining stack",BagCount(Item("wood"))==0);foreach(var _ in WalkTo(new Vector2(44,56)))yield return null;foreach(var _ in WalkTo(new Vector2(44,59)))yield return null;Check("Dropped stack reacquires after actual leave/return",BagCount(Item("wood"))==oldWood);
            Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1190);clock.IsPaused=false;clock.AdvanceTime(1);clock.IsPaused=true;yield return null;var shade=UnityEngine.Object.FindFirstObjectByType<DayNightTint>();Check("Night tint translucent beneath business UI",Mathf.Abs(shade.shade.color.a-.28f)<.001f && shade.shade.canvas.sortingOrder<ui.GetComponent<Canvas>().sortingOrder);
            var transition=UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();int dayBefore=clock.Day,rc=weather.ResolutionCount;Step05Validation.SetState(clock,clock.Year,clock.Season,clock.Day,1550);clock.IsPaused=false;clock.AdvanceTime(1);yield return null;bool black=transition.overlay.gameObject.activeSelf;foreach(var _ in Wait(.85f))yield return null;clock.IsPaused=true;
            Check("02:00 API tick uses actual fade, one day/weather and unchanged quests",clock.Day==dayBefore+1 && weather.ResolutionCount==rc+1 && black && journal.GetState("repair_pier")==QuestState.Completed && journal.definitions.Skip(1).All(q=>journal.GetState(q.id)==QuestState.Active));
            transition.enabled=false;for(int i=0;i<2;i++){field.Water(p);clock.AdvanceToNextDay();}transition.enabled=true;if(!bag.GetSlot(7).IsEmpty)bag.Transfer(7,23);bag.SelectHotbar(7);
            foreach(var _ in FaceAt(new Vector2(39.5f,60.9f),Key.W))yield return null;bool mature=Cell(p).IsMature;foreach(var _ in WorldClick())yield return null;foreach(var _ in WalkTo(new Vector2(39.5f,62.1f)))yield return null;Check("Real harvest and pickup after API growth fixture",mature && Cell(p).crop==null && BagCount(Item("parsnip"))==1);
            File.AppendAllText(Report,"\n输入为合成Keyboard/Mouse经原Input System、uGUI、物理；远程站位、礼物/任务材料/种子/fiber、强制天气/视觉季节、时间边界/成长加速均为fixture。四季同视角图只改外观，HUD仍Spring1。Windows Build / 人工多分辨率 / 长期手动：NOT TESTED。\n");
        }
        static IEnumerator Restart()
        {
            clock.IsPaused=true;yield return null;
            Check("Third Play restores original world and resolves initial weather once",Empty() && journal.wallet.Coins==300 && clock.Year==1 && clock.Season==Season.Spring && clock.Day==1 && weather.ResolutionCount==1 && weather.CurrentWeather==weather.WeatherFor(1,Season.Spring,1) && seasons.AppliedSeason==0 && field.soilTilemap.GetUsedTilesCount()==0 && journal.givers.All(n=>n.Friendship==0 && !n.GiftedToday) && journal.definitions.All(q=>journal.GetState(q.id)==QuestState.NotStarted) && SceneManager.sceneCount==1 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).All(r=>r.RemainingHits==r.maxHits));
        }
        static IEnumerator VisualFollowup()
        {
            clock.IsPaused=true;seasons.PreviewSeason(Season.Winter);weather.PreviewWeather(WeatherKind.Snow);
            PlayerAt(new Vector2(68,20));foreach(var _ in Wait(9))yield return null;
            Check("Snow covers actual beach camera view after9s with bounded live particles",vfx.snow.particleCount>70 && vfx.snow.particleCount<=192 && vfx.rain.particleCount==0);foreach(var _ in Photo("Snow_Beach_Play"))yield return null;
            PlayerAt(new Vector2(31,63));foreach(var _ in Wait(9))yield return null;foreach(var _ in Photo("Snow_Outdoor_Play"))yield return null;
            var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();foreach(var _ in Tap(Key.W))yield return null;PlayerAt(Step12Setup.Approaches[2]+Vector2.up*.4f);yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;yield return null;
            Check("Actual snowy family entry clears all native snow particles",t.CurrentRoom!=null && vfx.snow.particleCount==0 && !vfx.ShowingPrecipitation);foreach(var _ in Photo("Snow_Interior_Play"))yield return null;
            foreach(var _ in IndoorGo(new Vector2(t.CurrentRoom.entry.position.x,1.8f)))yield return null;foreach(var _ in Tap(Key.S))yield return null;foreach(var _ in Tap(Key.E))yield return null;while(t.IsTransitioning)yield return null;foreach(var _ in Wait(9))yield return null;
            Check("Actual snowy exit restores filled world view and current HUD",t.CurrentRoom==null && vfx.snow.particleCount>70 && vfx.weatherText.text=="SNOW");foreach(var _ in Photo("Snow_Exit_Play"))yield return null;
        }
        static void Finish()
        {SessionState.SetInt(Pass,SessionState.GetInt(Failures,0)==0?SessionState.GetInt(Pass,0)+1:3);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}



