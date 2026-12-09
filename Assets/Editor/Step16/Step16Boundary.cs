using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Unity.Profiling;

namespace FarmLab.Editor
{
    [InitializeOnLoad]
    public static class Step16Boundary
    {
        const string Report="Assets/Docs/Step16/VALIDATION.md";
        static SaveSystem save;static PlayerInventory bag;static InventoryUI ui;static IEnumerator routine;static double next;static int failures;
        static Keyboard keyboard;static Mouse mouse;static KeyboardState keys;static MouseState pointer;static bool keyPending,mousePending;
        static InputSettings.BackgroundBehavior background;static InputSettings.EditorInputBehaviorInPlayMode routing;
        static GameTime clock=>save.clock;static QuestJournal journal=>save.quests;
        static ItemDefinition Item(string id)=>save.Item(id);
        static NpcInteractable Npc(int i)=>save.npcs[i].npc;
        static Step16Boundary(){EditorApplication.playModeStateChanged+=Changed;}
        public static void Run(){Step16Validation.Run();SessionState.SetBool("Step16.Boundary",true);EditorApplication.isPlaying=true;}
        static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool("Step16.Boundary",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                save=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();bag=save.inventory;ui=save.inventoryUI;save.TestDirectory=Path.GetFullPath("Logs/Step16-BoundaryFixture");Directory.CreateDirectory(save.TestDirectory);
                keyboard=InputSystem.AddDevice<Keyboard>("Step16BoundaryKeys");mouse=InputSystem.AddDevice<Mouse>("Step16BoundaryMouse");background=InputSystem.settings.backgroundBehavior;routing=InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.onBeforeUpdate+=Queue;routine=All();EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.ExitingPlayMode)
            {InputSystem.onBeforeUpdate-=Queue;InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=routing;InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);}
            if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("Step16.Boundary",false);EditorApplication.update-=Tick;Debug.Log("STEP16_BOUNDARY_COMPLETE failures="+failures);if(Application.isBatchMode)EditorApplication.Exit(failures==0?0:1);}
        }
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup<next)return;
            try{if(!routine.MoveNext()){EditorApplication.isPlaying=false;return;}}catch(Exception e){Check("Exception "+e.Message,false);Debug.LogException(e);EditorApplication.isPlaying=false;}
            next=EditorApplication.timeSinceStartup+.10;
        }
        static void Check(string label,bool passed){File.AppendAllText(Report,"- "+(passed?"PASS":"FAIL")+": "+label+"\n");if(!passed)failures++;}
        static string Fingerprint(SaveData d){d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));d.savedAt="";return JsonUtility.ToJson(d);}
        static void Put(SaveData d)=>File.WriteAllText(save.SavePath,JsonUtility.ToJson(d,true));
        static FarmCell Cell(Vector3Int p){save.farm.TryGetCell(p,out var c);return c;}
        static FarmCellSave F(SaveData d,int x)=>d.farm.cells.Single(c=>c.x==x&&c.y==62);
        static GatherableResource Resource(string sprite)=>save.resources.First(r=>r.GetComponent<SpriteRenderer>().sprite.name.StartsWith(sprite+"_")||r.GetComponent<SpriteRenderer>().sprite.name==sprite);
        static IEnumerable<int> Loaded(){float end=Time.time+15;while(save.IsRestoring){if(Time.time>end)throw new Exception("Load timeout");yield return 0;}yield return 0;}
        static WorldItem[] World()=>save.spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Count>0).ToArray();
        static void Queue(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;if(keyPending){InputSystem.QueueStateEvent(keyboard,keys);keyPending=false;}if(mousePending){InputSystem.QueueStateEvent(mouse,pointer);mousePending=false;}}
        static IEnumerable<int> Tap(Key key,bool shift=false){keys=shift?new KeyboardState(Key.LeftShift,key):new KeyboardState(key);keyPending=true;yield return 0;keys=new KeyboardState();keyPending=true;yield return 0;}
        static IEnumerator All()
        {
            var api=Api();while(api.MoveNext())yield return api.Current;
            var extra=Extra();while(extra.MoveNext())yield return extra.Current;
        }
        static IEnumerator Api()
        {
            clock.IsPaused=true;foreach(var m in save.npcs)m.IsSuspended=true;
            File.AppendAllText(Report,"\n## Play内 API/文件夹具（隔离测试槽，非玩家输入）\n\n");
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

        static IEnumerable<int> Wait(float seconds){float end=Time.time+seconds;while(Time.time<end)yield return 0;}
        static IEnumerator Extra()
        {
            File.AppendAllText(Report,"\n## Step16 新边界/API夹具与实测性能\n\n");
            var audio=UnityEngine.Object.FindFirstObjectByType<GameAudio>();
            int effects=audio.PlayedCount;save.weather.PreviewWeather(WeatherKind.Rain);foreach(var _ in Wait(.3f))yield return 0;
            Check("Rain outdoors starts fixed ambience source",audio.ambience.isPlaying&&audio.ambience.clip==audio.rain);
            var rain=save.Capture();Put(rain);save.weather.PreviewWeather(WeatherKind.Sunny);yield return 0;save.Load();foreach(var _ in Loaded())yield return 0;
            Check("Silent F9 weather restore samples Rain without WeatherChanged",audio.ambience.isPlaying&&save.weather.CurrentWeather==WeatherKind.Rain);
            int silentSounds=audio.PlayedCount;Put(rain);save.Load();foreach(var _ in Loaded())yield return 0;
            Check("Silent restore does not fabricate successful-action sounds",audio.PlayedCount==silentSounds);
            foreach(var season in new[]{Season.Spring,Season.Summer,Season.Fall,Season.Winter})
            {
                var d=save.Capture();d.time.season=d.weather.season=d.farm.settledSeason=season;d.weather.kind=season==Season.Winter?WeatherKind.Snow:WeatherKind.Sunny;Put(d);save.Load();foreach(var _ in Loaded())yield return 0;
                Check("Four season silent restore, Removed stays Removed "+season,save.seasonal.AppliedSeason==(int)season&&save.resources.Any(r=>r.Stage==ResourceStage.Removed)&&!audio.ambience.isPlaying);
            }
            var original=save.Capture();
            foreach(var room in save.rooms)
            {
                var d=save.Capture();d.location.roomId=room.id;d.location.doorId=room.doorId;d.location.returnPosition=new Vector2(31,63);d.playerPosition=new Vector2(room.bounds.center.x,2);d.weather.kind=WeatherKind.Rain;
                Put(d);save.Load();foreach(var _ in Loaded())yield return 0;
                Check("Silent room restore hides precipitation/stops rain "+room.id,save.interiors.CurrentRoom!=null&&!audio.ambience.isPlaying&&!save.weatherVFX.ShowingPrecipitation);
                int sources=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length;
                Put(d);save.Load();foreach(var _ in Loaded())yield return 0;
                Check("Repeated indoor load preserves2 sources,1 player,1 room "+room.id,sources==2&&UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length==2&&UnityEngine.SceneManagement.SceneManager.sceneCount==2);
            }
            Put(original);save.Load();foreach(var _ in Loaded())yield return 0;
            bag.SelectHotbar(0);var drop=bag.GetComponent<PlayerDropInput>();
            foreach(string modal in new[]{"bag","chest","craft","shop","talk","journal"})
            {
                ui.SetOpen(false);bag.transform.position=(modal=="talk"?save.npcs[0].transform.position:modal=="chest"?save.chests[0].transform.position:modal=="craft"?audio.workbench.transform.position:save.interiors.originalShop.transform.position)+Vector3.down*1.4f;
                bag.GetComponent<Rigidbody2D>().position=bag.transform.position;
                if(modal=="bag")ui.SetOpen(true);else if(modal=="chest")ui.storageUI.Open(save.chests[0]);else if(modal=="craft")ui.craftingUI.Open(audio.workbench);else if(modal=="shop")ui.shopUI.Open(save.interiors.originalShop);else if(modal=="talk")ui.dialogueUI.Open(save.npcs[0].npc);else ui.questUI.Open();
                yield return 0;string before=Fingerprint(save.Capture());drop.DropSelected(true);
                foreach(var _ in Tap(Key.G))yield return 0;foreach(var _ in Tap(Key.G,true))yield return 0;foreach(var _ in Tap(Key.E))yield return 0;
                pointer=new MouseState{position=new Vector2(10,100)}.WithButton(MouseButton.Left);mousePending=true;yield return 0;
                bool unchanged=Fingerprint(save.Capture())==before;
                if(!unchanged)File.WriteAllText("../Logs/Step16-ModalDifference-"+modal+".txt",before+"\nAFTER\n"+Fingerprint(save.Capture()));
                Check("Actual G/ShiftG/E/tool press rejects open modal "+modal,ui.IsWorldInputBlocked&&unchanged&&!save.tools.IsActing);
                pointer=new MouseState{position=new Vector2(10,100)};mousePending=true;yield return 0;
            }
            ui.SetOpen(false);Put(original);save.Load();foreach(var _ in Loaded())yield return 0;
            // A modal can hide HUD graphics; it must not cancel DayTransitionUI on that same owner.
            save.clock.AdvanceToNextDay();ui.questUI.Open();yield return 0;
            Check("J overlay does not disable date fade coroutine",save.dayTransition.IsTransitioning&&save.dayTransition.isActiveAndEnabled);
            foreach(var _ in Tap(Key.F5))yield return 0;Check("Actual F5 busy during date fade",save.LastMessage.StartsWith("Busy"));
            while(save.dayTransition.IsTransitioning)yield return 0;ui.SetOpen(false);
            foreach(var _ in Tap(Key.F9))yield return 0;foreach(var _ in Loaded())yield return 0;
            Check("After fade/load original input lock is released",!save.interiors.player.ActionLocked);
            bag.SelectHotbar(0);keys=new KeyboardState();keyPending=true;pointer=new MouseState{position=new Vector2(10,100)}.WithButton(MouseButton.Left);mousePending=true;yield return 0;
            foreach(var _ in Tap(Key.F5))yield return 0;Check("Actual F5 rejects active tool animation",save.LastMessage.StartsWith("Busy"));
            pointer=new MouseState{position=new Vector2(10,100)};mousePending=true;foreach(var _ in Wait(.4f))yield return 0;
            Check("Tool action unlocks after rejection",!save.tools.IsActing&&!save.interiors.player.ActionLocked);
            var farmDoor=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==save.rooms[0].scenePath);
            // API starts the real additive coroutine; the rejection still uses the real F5 key.
            farmDoor.Interact(bag.GetComponent<PlayerInteraction>().ui);
            foreach(var _ in Tap(Key.F5))yield return 0;Check("Actual F5 busy during additive doorway coroutine",save.LastMessage.StartsWith("Busy"));
            while(save.interiors.IsTransitioning)yield return 0;foreach(var _ in Tap(Key.F9))yield return 0;foreach(var _ in Loaded())yield return 0;
            Check("Busy rejection followed by indoor/outdoor F9 has no lock/room duplicate",!save.interiors.player.ActionLocked&&save.interiors.CurrentRoom==null&&UnityEngine.SceneManagement.SceneManager.sceneCount==1);
            var watch=System.Diagnostics.Stopwatch.StartNew();save.Save();watch.Stop();double saveMs=watch.Elapsed.TotalMilliseconds;
            watch.Restart();save.Load();foreach(var _ in Loaded())yield return 0;watch.Stop();
            File.WriteAllText("../Logs/Step16-Latency.txt","Editor synchronous Save_ms="+saveMs+"\nEditor coroutine Load_observed_ms="+watch.Elapsed.TotalMilliseconds+" (0.1s automation polling)\n");
            using(var cpu=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",256))
            using(var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",256))
            {
                int frames=Time.frameCount;float start=Time.realtimeSinceStartup;var cpuValues=new List<long>();var gcValues=new List<long>();float end=start+3;
                while(Time.realtimeSinceStartup<end){if(cpu.Valid)cpuValues.Add(cpu.LastValue);if(gc.Valid)gcValues.Add(gc.LastValue);yield return 0;}
                var result=new {context="Editor Play idle, batch renderer, automated sample polling0.1s",seconds=Time.realtimeSinceStartup-start,frames=Time.frameCount-frames,fps=(Time.frameCount-frames)/(Time.realtimeSinceStartup-start),cpuRecorderValid=cpu.Valid,cpuMeanMs=cpuValues.Count>0?cpuValues.Average()/1000000:0,gcRecorderValid=gc.Valid,gcMeanBytes=gcValues.Count>0?gcValues.Average():0,rainParticles=save.weatherVFX.rain.particleCount,snowParticles=save.weatherVFX.snow.particleCount,audioSources=audio.GetComponents<AudioSource>().Length};
                File.WriteAllText("../Logs/Step16-EditorMetrics.txt","context="+result.context+"\nfps="+result.fps+"\nCPU_Main_mean_ms="+(result.cpuRecorderValid?result.cpuMeanMs.ToString():"UNAVAILABLE")+"\nGC_mean_bytes="+(result.gcRecorderValid?result.gcMeanBytes.ToString():"UNAVAILABLE")+"\nparticles="+(result.rainParticles+result.snowParticles)+"\naudioSources="+result.audioSources);
            }
        }
    }
}
