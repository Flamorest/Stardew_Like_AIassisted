using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step17FishingCheck
    {
        static FishingController f=>game.fishing;
        static PlayerInventory bag=>game.inventory;
        static InventoryUI ui=>game.inventoryUI;
        static Step17Validation.Shore[] shores;
        public static void Run()=>Start("Fishing");
        static int Count(ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==item).Sum(i=>bag.GetSlot(i).Count);
        static int World(ItemDefinition item)=>game.spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==item).Sum(w=>w.Count);
        static void Note(string value)=>File.AppendAllText(Report,"\n"+value+"\n\n");
        static IEnumerable<int> Walk(Vector2 target)
        {
            var body=bag.GetComponent<Rigidbody2D>();float end=Time.time+Vector2.Distance(body.position,target)/2+4;
            while(Vector2.Distance(body.position,target)>.15f)
            {if(Time.time>end)throw new Exception("Walk blocked "+body.position+" -> "+target);var d=target-body.position;Keys(Mathf.Abs(d.x)>Mathf.Abs(d.y)?d.x>0?Key.D:Key.A:d.y>0?Key.W:Key.S);yield return 0;}
            Keys();yield return 0;
        }
        static IEnumerable<int> Go(Vector2 target)
        {
            List<Vector2> points;
            if(game.interiors.CurrentRoom!=null)points=Step12Validation.Route(game.interiors.CurrentRoom,bag.transform.position,target);
            else
            {
                var n=game.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,bag.GetComponent<CapsuleCollider2D>(),n.obstacleMask);
                bool Clear(Vector3Int cell)=>path.CanWalk(cell)&&!Physics2D.OverlapBoxAll(n.grid.GetCellCenterWorld(cell)+Vector3.up*.2f,new Vector2(.75f,.5f),0).Any(c=>!c.isTrigger&&c.gameObject!=bag.gameObject);
                var start=n.grid.WorldToCell(bag.transform.position);var goal=n.grid.WorldToCell(target);
                if(!Clear(start))
                {var safe=new[]{Vector3Int.down,Vector3Int.left,Vector3Int.right,Vector3Int.up}.Select(v=>start+v).Where(Clear).OrderBy(c=>Vector2.Distance(bag.transform.position,n.grid.GetCellCenterWorld(c))).First();foreach(var i in Walk(n.grid.GetCellCenterWorld(safe)))yield return i;start=safe;}
                var q=new Queue<Vector3Int>();q.Enqueue(start);var previous=new Dictionary<Vector3Int,Vector3Int>{{start,start}};
                while(q.Count>0&&!previous.ContainsKey(goal))
                {var p=q.Dequeue();foreach(var d in new[]{Vector3Int.down,Vector3Int.right,Vector3Int.up,Vector3Int.left}){var next=p+d;if(previous.ContainsKey(next)||!Clear(next))continue;previous[next]=p;q.Enqueue(next);}}
                if(!previous.ContainsKey(goal))throw new Exception("No physical route to "+target);
                var cells=new List<Vector3Int>();for(var p=goal;p!=start;p=previous[p])cells.Add(p);cells.Reverse();points=cells.Select(c=>(Vector2)n.grid.GetCellCenterWorld(c)).ToList();
            }
            foreach(var p in points)foreach(var i in Walk(p))yield return i;foreach(var i in Walk(target))yield return i;
        }
        static IEnumerable<int> Shop()
        {
            foreach(var i in Go(new Vector2(73.5f,23.6f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;
            Check("Physical shoreline shop door E",game.interiors.CurrentRoom!=null&&game.interiors.CurrentRoom.gameObject.scene.name==game.rooms[1].id);
            foreach(var i in Go(new Vector2(235,9.3f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Physical counter E opens original shop",ui.shopUI.IsOpen);
        }
        static IEnumerable<int> ExitShop()
        {
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Go(new Vector2(235,1.8f)))yield return i;foreach(var i in Tap(Key.S))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;
        }
        static IEnumerable<int> State(FishingState state)
        {float end=Time.time+12;while(f.State!=state){if(Time.time>end||f.State==FishingState.Idle)throw new Exception("Expected "+state+" got "+f.State);yield return 0;}}
        static IEnumerable<int> Idle(){float end=Time.time+3;while(f.IsActive){if(Time.time>end)throw new Exception("Fishing failed to unlock");yield return 0;}yield return 0;}
        static IEnumerable<int> Bot(string photoPrefix,bool capture)
        {
            foreach(var i in State(FishingState.BiteWindow))yield return i;
            if(capture)foreach(var i in Photo(photoPrefix+"-Bite"))yield return i;
            foreach(var i in Tap(Key.Space))yield return i;Check("Space edge answers bite and opens tension window",f.State==FishingState.Minigame&&f.ui.IsOpen);
            var seen=new HashSet<FishMood>();float end=Time.time+100;bool busy=false;
            while(f.State==FishingState.Minigame)
            {
                if(Time.time>end)throw new Exception("Smart reel timeout");
                if(!busy)
                {foreach(var i in Tap(Key.F5))yield return i;Check("Actual F5 Busy in minigame",game.LastMessage.StartsWith("Busy"));foreach(var i in Tap(Key.F9))yield return i;Check("Actual F9 Busy in minigame",game.LastMessage.StartsWith("Busy"));busy=true;}
                if(capture&&seen.Add(f.ui.Mood))foreach(var i in Photo(photoPrefix+"-Mini-"+f.ui.Mood))yield return i;
                bool held=(f.ui.Mood==FishMood.Normal||f.ui.Mood==FishMood.Tired)&&f.ui.Tension<.78f;Keys(held?new[]{Key.Space}:Array.Empty<Key>());yield return 0;
            }
            Keys();yield return 0;Check("Observe/slack/reel policy catches fish",f.State==FishingState.Caught);
            if(capture)foreach(var i in Photo(photoPrefix+"-Caught"))yield return i;
        }
        static void StageShore(int index)
        {f.Cancel();ui.SetOpen(false);At(new Vector2(shores[index].x,shores[index].y));game.interiors.player.SetFacing(shores[index].facing);int rod=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==game.Item("fishing_rod"));bag.SelectHotbar(rod);}
        static IEnumerable<int> CastFixture(int index)
        {StageShore(index);yield return 0;foreach(var i in PressWorld())yield return i;Check("Actual left click casts at "+(FishingRegion)shores[index].region,f.State==FishingState.Casting);}
        static IEnumerable<int> Loaded(){float end=Time.time+15;while(game.IsRestoring){if(Time.time>end)throw new Exception("Load timeout");yield return 0;}yield return 0;}
        static string Fingerprint(SaveData d)
        {d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));d.savedAt="";foreach(var n in d.npcs){n.position=Vector2.zero;n.facing=0;}if(d.animals!=null)foreach(var a in d.animals)a.position=Vector2.zero;return JsonUtility.ToJson(d);}
        public static IEnumerator Exercise()
        {
            Step16Capture.Size(640,360);shores=JsonUtility.FromJson<Step17Validation.Shores>(File.ReadAllText("../Logs/Step17-Shores.json")).points;
            Check("Fresh300G/24empty slots; no Editor tool/rod injection",game.wallet.Coins==300&&Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty));
            game.clock.secondsPerTick=10;Note("NATURAL INPUT ROUTE: default spawn/300G/empty bag, physical WASD/doors/counter/normal rod purchase; no teleport/material injection. Clock slowed to10s/tick for this test only.");
            foreach(var i in Shop())yield return i;foreach(var i in Click(ui.shopUI.nextPage))yield return i;
            Check("Rod visible on original buy page2",ui.shopUI.SelectedItem==game.Item("fishing_rod"));foreach(var i in Click(ui.shopUI.tradeOne))yield return i;
            Check("uGUI normal purchase1 rod100G",Count(game.Item("fishing_rod"))==1&&game.wallet.Coins==200);foreach(var i in Photo("Natural-BoughtRod"))yield return i;foreach(var i in ExitShop())yield return i;
            int rodSlot=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==game.Item("fishing_rod"));foreach(var i in Tap((Key)((int)Key.Digit1+rodSlot)))yield return i;
            Note("Existing loose stone was automatically picked up along the real route; rod selected by actual number key at slot "+(rodSlot+1)+", not assumed to be slot1.");
            foreach(var i in Go(new Vector2(shores[0].x,shores[0].y)))yield return i;foreach(var i in Tap(new[]{Key.S,Key.D,Key.W,Key.A}[shores[0].facing]))yield return i;
            foreach(var i in PressWorld())yield return i;Check("Natural physical shore click starts Sea cast",f.State==FishingState.Casting&&f.Region==FishingRegion.Sea);foreach(var i in Photo("Sea-Casting"))yield return i;
            foreach(var i in State(FishingState.Waiting))yield return i;Check("World line/bobber enter real water",f.line.enabled&&f.bobber.enabled&&f.water.RegionAt(f.water.grid.WorldToCell(f.Landing))==FishingRegion.Sea);foreach(var i in Photo("Sea-Waiting"))yield return i;
            int selected=bag.SelectedHotbar;foreach(var i in Tap(Key.Digit8))yield return i;foreach(var i in Tap(Key.I))yield return i;foreach(var i in Tap(Key.J))yield return i;foreach(var i in Tap(Key.G))yield return i;foreach(var i in Tap(Key.E))yield return i;
            Check("Fishing blocks1-8/I/J/G/E and retains rod",f.IsActive&&bag.SelectedHotbar==selected&&!ui.IsOpen&&!ui.IsQuestOpen&&Count(game.Item("fishing_rod"))==1);
            foreach(var i in Bot("Sea",true))yield return i;var caught=f.CurrentFish;Check("Sea success exactly1 actual fish / actual result icon",Count(caught.item)==1&&World(caught.item)==0&&caught.region==FishingRegion.Sea&&f.ui.statusIcon.sprite==caught.item.icon);foreach(var i in Idle())yield return i;
            foreach(var i in Shop())yield return i;foreach(var i in Click(ui.shopUI.sellTab))yield return i;
            while(!ui.shopUI.rowIcons.Any(img=>img.gameObject.activeInHierarchy&&img.sprite==caught.item.icon)){foreach(var i in Click(ui.shopUI.nextPage))yield return i;}
            int row=Array.FindIndex(ui.shopUI.rowIcons,img=>img.sprite==caught.item.icon);foreach(var i in Click(ui.shopUI.rowButtons[row]))yield return i;int coins=game.wallet.Coins;int price=game.interiors.originalShop.catalog.entries.Single(e=>e.item==caught.item).sellPrice;foreach(var i in Click(ui.shopUI.tradeOne))yield return i;
            Check("uGUI fish sale exact configured price, no duplicate fish",game.wallet.Coins==coins+price&&Count(caught.item)==0);foreach(var i in Photo("Natural-SoldFish"))yield return i;foreach(var i in ExitShop())yield return i;
            foreach(var i in Go(new Vector2(shores[1].x,shores[1].y)))yield return i;foreach(var i in Tap(new[]{Key.S,Key.D,Key.W,Key.A}[shores[1].facing]))yield return i;
            foreach(var i in PressWorld())yield return i;Check("Natural pond click selects Freshwater pool",f.Region==FishingRegion.Freshwater&&f.State==FishingState.Casting);foreach(var i in Bot("Pond",true))yield return i;var fresh=f.CurrentFish.item;foreach(var i in Idle())yield return i;
            Check("Natural pond catches exactly1 freshwater fish",Count(fresh)==1&&f.CurrentFish.region==FishingRegion.Freshwater&&f.CatchCount==2);
            foreach(var i in Tap(Key.F5))yield return i;Check("New fish/rod real F5 creates v1 JSON",game.LastMessage=="Saved"&&game.TryRead(out var natural,out _)&&natural.version==1&&natural.inventory.Any(i=>i.itemId=="fishing_rod")&&natural.inventory.Any(i=>i.itemId==fresh.id));
            byte[] naturalFile=File.ReadAllBytes(game.SavePath);game.clock.IsPaused=true;foreach(var n in game.npcs)n.IsSuspended=true;
            Note("BOUNDARY/API FIXTURES from here: safe shore/indoor staging, accelerated bite wait0.12s, full bag, dates/weather, nine-item JSON and copied legacyv1. Tool/space/Escape/F5/F9 inputs still pass through actual Input System.");
            // Nine items use the existing inventory/chest/drop format, including two independent box slots23.
            var data=game.Capture();foreach(var slot in data.inventory){slot.itemId="";slot.count=0;}data.inventory[0]=new SlotSave{itemId="fishing_rod",count=1};
            for(int i=0;i<9;i++)data.inventory[i+1]=new SlotSave{itemId=Step17Setup.Ids[i],count=i+1};data.selectedHotbar=0;
            data.chests[0].slots[23]=new SlotSave{itemId=Step17Setup.Ids[0],count=99};data.chests[1].slots[23]=new SlotSave{itemId=Step17Setup.Ids[8],count=7};data.drops.Clear();data.drops.Add(new DropSave{itemId=Step17Setup.Ids[2],count=3,position=new Vector2(31,60),roomId=""});
            File.WriteAllText(game.SavePath,JsonUtility.ToJson(data,true));foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            Check("Nine fish+rod and two chest slot23 restore through v1",Fingerprint(game.Capture())==Fingerprint(data));
            int decisions=game.weather.ResolutionCount;foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            Check("Repeat F9 neither fish reward/drop nor weather reroll",f.CatchCount==2&&World(game.Item(Step17Setup.Ids[2]))==3&&game.weather.ResolutionCount==decisions);
            string oldPath=Path.GetFullPath("../Logs/Step15-SaveFixture/ApiSnapshot.json");var old=JsonUtility.FromJson<SaveData>(File.ReadAllText(oldPath));if(game.ValidateData(old)!=null)throw new Exception("Legacy snapshot invalid");File.Copy(oldPath,game.SavePath,true);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            Check("Actual Step15 legacyv1 F9 restores without migration/rewards",game.LastMessage=="Loaded"&&Fingerprint(game.Capture())==Fingerprint(old)&&!f.IsActive);
            File.WriteAllBytes(game.SavePath,naturalFile);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("Return from legacy to new fish checkpoint",Count(fresh)==1&&Count(game.Item("fishing_rod"))==1);
            // Full numerical FSM shared with play, sampled at30/120Hz.
            foreach(var def in f.fishes)
            {
                f.ui.Begin(def);ReelResult result=ReelResult.Running;float seconds=0;
                while(result==ReelResult.Running&&seconds<90){bool held=(f.ui.Mood==FishMood.Normal||f.ui.Mood==FishMood.Tired)&&f.ui.Tension<.78f;result=f.ui.Step(1f/60,held);seconds+=1f/60;}
                Check("Config smart policy catches within90s "+def.item.id,result==ReelResult.Caught);File.AppendAllText(Report,"  duration="+seconds.ToString("F2")+"s (pure numeric fixture)\n");
                f.ui.Begin(def);result=ReelResult.Running;for(int t=0;t<1800&&result==ReelResult.Running;t++)result=f.ui.Step(1f/60,true);Check("Always held breaks line "+def.item.id,result==ReelResult.Broken);f.ui.Hide();
            }
            float[] distances=new float[2];for(int n=0;n<2;n++){f.ui.Begin(f.fishes[0]);float dt=n==0?1f/30:1f/120;for(int i=0;i<(n==0?120:480);i++)f.ui.Step(dt,true);distances[n]=f.ui.Distance;f.ui.Hide();}Check("30/120Hz four-second distance within0.02",Mathf.Abs(distances[0]-distances[1])<.02f);
            f.biteDelay=new Vector2(.12f,.12f);
            foreach(var target in new[]{FishingState.Casting,FishingState.Waiting,FishingState.BiteWindow,FishingState.Minigame})
            {
                foreach(var i in CastFixture(0))yield return i;if(target!=FishingState.Casting){foreach(var i in State(target==FishingState.Minigame?FishingState.BiteWindow:target))yield return i;}if(target==FishingState.Minigame)foreach(var i in Tap(Key.Space))yield return i;
                foreach(var i in Tap(Key.Escape))yield return i;Check("Esc cancels/unlocks/clears all transient visuals "+target,!f.IsActive&&!game.interiors.player.ActionLocked&&!f.line.enabled&&!f.bobber.enabled&&!f.ui.panel.activeSelf&&!f.ui.statusPanel.activeSelf);
            }
            foreach(var i in CastFixture(0))yield return i;foreach(var i in State(FishingState.BiteWindow))yield return i;foreach(var i in Wait(1.5f))yield return i;Check("Missed bite fails with reason/no reward",!f.IsActive&&f.LastResult.StartsWith("Too late")&&f.CatchCount==2);
            // Full bag still keeps one selected rod; one fish must fall on original dry shore only.
            bag.Clear();bag.AddItem(game.Item("fishing_rod"),1);bag.AddItem(game.Item("test_crystal"),23);foreach(var i in CastFixture(0))yield return i;int prior=f.CatchCount;var beforeCounts=f.fishes.ToDictionary(d=>d.item,d=>World(d.item));foreach(var i in Bot("FullBag",false))yield return i;var dropped=f.CurrentFish.item;foreach(var i in Idle())yield return i;
            Check("Full bag produces exactly1 shore fish, not bag+drop",Count(dropped)==0&&World(dropped)==beforeCounts[dropped]+1&&f.CatchCount==prior+1);bag.TryRemoveFromSlot(23,1,out _);foreach(var i in Wait(.35f))yield return i;Check("Original stationary pickup retry collects full-bag fish once",Count(dropped)==1&&World(dropped)==beforeCounts[dropped]);
            foreach(var i in CastFixture(0))yield return i;bag.TryRemoveItem(game.Item("fishing_rod"),1);yield return 0;Check("Rod removed by external inventory API cancels safely",!f.IsActive&&!game.interiors.player.ActionLocked);bag.AddItem(game.Item("fishing_rod"),1);
            foreach(var i in CastFixture(0))yield return i;game.clock.AdvanceToNextDay();yield return 0;Check("Day fade cancels fishing without stuck lock",!f.IsActive&&!game.interiors.player.ActionLocked&&!f.ui.IsOpen);while(game.dayTransition.IsTransitioning)yield return 0;
            foreach(var i in CastFixture(0))yield return i;var door=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==game.rooms[0].scenePath);door.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;Check("Additive transition cancels fishing/clears bobber",!f.IsActive&&!f.line.enabled&&game.interiors.CurrentRoom!=null);
            foreach(var i in PressWorld())yield return i;Check("Indoors rejects casting",!f.IsActive);game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
            StageShore(0);game.interiors.player.SetFacing((shores[0].facing+2)%4);foreach(var i in PressWorld())yield return i;Check("Facing land from shoreline rejects cast",!f.IsActive);
            At(new Vector2(31,63));foreach(var i in PressWorld())yield return i;Check("Distant inland rejects cast",!f.IsActive);
            foreach(var season in new[]{Season.Spring,Season.Summer,Season.Fall,Season.Winter})
            {
                var time=game.Capture().time;time.season=season;game.clock.RestoreState(time);var weather=game.weather.CaptureState();weather.season=season;weather.kind=season==Season.Winter?WeatherKind.Snow:season==Season.Summer?WeatherKind.Sunny:WeatherKind.Rain;game.weather.RestoreState(weather);game.seasonal.RefreshVisuals();game.weatherVFX.RefreshVisuals();
                foreach(var i in CastFixture(1))yield return i;Check("Season/weather retains freshwater landing "+season,f.Region==FishingRegion.Freshwater&&game.seasonal.AppliedSeason==(int)season);foreach(var i in Tap(Key.Escape))yield return i;
            }
            Note("Human play/listening NOT TESTED. Actual screenshots include640 native workflow; compact minigame captures at491/640/960 below are staged real Input System rounds.");
            foreach(var size in new[]{new Vector2Int(491,262),new Vector2Int(640,360),new Vector2Int(960,540)})
            {Step16Capture.Size(size.x,size.y);foreach(var i in Wait(.2f))yield return i;foreach(var i in CastFixture(0))yield return i;foreach(var i in State(FishingState.BiteWindow))yield return i;foreach(var i in Tap(Key.Space))yield return i;foreach(var i in Photo("Minigame-"+size.x+"x"+size.y))yield return i;foreach(var i in Tap(Key.Escape))yield return i;}
        }
    }
}
