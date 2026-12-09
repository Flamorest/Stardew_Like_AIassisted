using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static FarmLab.Editor.Step19Input;
namespace FarmLab.Editor
{
    public static class Step19Check
    {
        static NpcScheduleMover[] movers;static GridPathfinder nav;
        static Vector2 Pos(NpcScheduleMover m)=>m.GetComponent<Rigidbody2D>().position;
        [MenuItem("Tools/Farm Lab/Step19/Run isolated Play verification")]
        public static void Run()=>Step19Input.Start("AI");
        static IEnumerable<int> Catch(NpcScheduleMover m)
        {foreach(var i in Face(2,Pos(m)+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;}
        static IEnumerable<int> Arrive(string label,float timeout=35)
        {
            float until=Time.time+timeout;bool safe=true,sorting=true;var frames=movers.Select(_=>new HashSet<Sprite>()).ToArray();
            while(Time.time<until&&movers.Any(m=>m.State!=NpcMotionState.Acting))
            {
                for(int i=0;i<movers.Length;i++){var m=movers[i];safe &= nav.CanStand(Pos(m));sorting &= m.GetComponent<SpriteRenderer>().sortingOrder==FootSorting.Order(m.transform.position.y);if(m.State==NpcMotionState.Moving)frames[i].Add(m.GetComponent<SpriteRenderer>().sprite);}yield return 0;
            }
            Check(label+" all4 actual feet reach original targets",movers.All(m=>m.State==NpcMotionState.Acting&&Vector2.Distance(Pos(m),m.grid.GetCellCenterWorld(m.TargetCell))<.02f));
            Check(label+" sampled ground/solid clearance and FootSorting",safe&&sorting);
            Check(label+" original stand frame0",movers.All(m=>m.GetComponent<SpriteRenderer>().sprite==(m.Facing==0?m.down:m.Facing==1?m.right:m.Facing==2?m.up:m.left)[0]));
            File.AppendAllText(Report,label+" moving unique sprites="+string.Join(",",frames.Select(s=>s.Count))+"\n");
        }
        static void Boundary(int minute)
        {var t=game.clock;t.RestoreState(new TimeSave{year=t.Year,season=t.Season,day=t.Day,minute=minute-10});t.IsPaused=false;t.AdvanceTime(t.secondsPerTick);t.IsPaused=true;}
        static void TestRoute(NpcScheduleMover m,Vector3Int from,Vector3Int goal)
        {m.schedule[m.CurrentPeriod]=new NpcScheduleMover.ScheduleEntry{targetCell=goal,idleFacing=0};m.RestoreMotion(new NpcSave{position=m.grid.GetCellCenterWorld(from),facing=1});Physics2D.SyncTransforms();}
        static IEnumerable<int> Point(Vector3Int cell,bool click=false,bool shift=false)
        {
            Vector2 screen=game.interiors.cameraFollow.GetComponent<Camera>().WorldToScreenPoint(nav.grid.GetCellCenterWorld(cell));Pointer(new MouseState{position=screen});Keys(shift?new[]{Key.LeftShift}:Array.Empty<Key>());yield return 0;
            if(click){Pointer(new MouseState{position=screen}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=screen});yield return 0;Keys();yield return 0;}
        }
        static IEnumerable<int> Loaded(){float until=Time.time+15;while(game.IsRestoring&&Time.time<until)yield return 0;Check("Load completes",!game.IsRestoring&&game.LastMessage=="Loaded");}
        static GameObject DrawRoute(NpcScheduleMover m)
        {
            var root=new GameObject("Step19_QA_PathOnly");var pixel=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);
            for(int i=1;i<m.Route.Count;i++)
            {
                var a=nav.grid.GetCellCenterWorld(m.Route[i-1]);var b=nav.grid.GetCellCenterWorld(m.Route[i]);var go=new GameObject("Edge");go.transform.SetParent(root.transform,false);go.transform.position=(a+b)*.5f;
                go.transform.localScale=new Vector3(Mathf.Abs(a.x-b.x)>.1f?1.05f:.05f,Mathf.Abs(a.y-b.y)>.1f?1.05f:.05f,1);var r=go.AddComponent<SpriteRenderer>();r.sprite=pixel;r.sharedMaterial=game.farm.cropMaterial;r.color=Color.cyan;r.sortingOrder=3200;
            }
            return root;
        }
        public static IEnumerator Exercise()
        {
            game.clock.IsPaused=true;game.weather.PreviewWeather(WeatherKind.Sunny);movers=game.npcs;nav=movers[0].navigation;var m=movers[0];var talk=game.inventoryUI.dialogueUI;var ids=movers.Select(n=>n.GetInstanceID()).ToArray();
            Check("One shared A* and4 original IDs /43items",UnityEngine.Object.FindObjectsByType<GridPathfinder>(FindObjectsSortMode.None).Length==1&&movers.All(n=>n.navigation==nav)&&game.items.Length==43);
            m.IsSuspended=false;var one=Pos(m);foreach(var i in Wait(.6f))yield return i;File.AppendAllText(Report,$"First NPC {one} -> {Pos(m)} {m.State}, clear={nav.CanStand(Pos(m))}\n");Check("First NPC physically walks original morning route",m.State==NpcMotionState.Moving&&Vector2.Distance(one,Pos(m))>.2f&&nav.CanStand(Pos(m)));foreach(var other in movers.Skip(1))other.IsSuspended=false;
            game.inventory.AddItem(game.Item("stone"),3);game.inventory.SelectHotbar(0);foreach(var i in Catch(m))yield return i;Check("Real E opens original moving resident dialogue",talk.IsOpen&&talk.Current==m.npc&&m.State==NpcMotionState.Talking);
            var held=Pos(m);var others=movers.Skip(1).Select(Pos).ToArray();var last=(Vector2[])others.Clone();var traveled=new float[3];float talkUntil=Time.time+.35f;
            while(Time.time<talkUntil){for(int j=0;j<3;j++){var position=Pos(movers[j+1]);traveled[j]+=Vector2.Distance(last[j],position);last[j]=position;}yield return 0;}
            File.AppendAllText(Report,"Other residents: "+string.Join("; ",movers.Skip(1).Select((n,i)=>$"{n.npc.profile.id} {others[i]} -> {Pos(n)} {n.State}"))+"\n");
            Check("Talking holds feet; other3 continue or finish their routes",Vector2.Distance(held,Pos(m))<.005f&&movers.Skip(1).Select((n,i)=>traveled[i]>.1f||n.State==NpcMotionState.Acting&&Vector2.Distance(Pos(n),nav.grid.GetCellCenterWorld(n.TargetCell))<.02f).All(v=>v));
            Check("Talking faces player original idle frame",m.Facing==NpcScheduleMover.Direction((Vector2)game.inventory.transform.position-Pos(m))&&m.GetComponent<SpriteRenderer>().sprite==m.down[0]);
            foreach(var i in Click(talk.topicButtons[0]))yield return i;Check("Original topic text",talk.bodyText.text==m.npc.profile.topics[0].response);
            foreach(var i in Click(talk.giftButton))yield return i;Check("Real gift retains original transaction",m.npc.Friendship==10&&m.npc.GiftedToday&&game.inventory.GetSlot(0).Count==2);foreach(var i in Click(talk.giftButton))yield return i;Check("Second gift cannot consume",game.inventory.GetSlot(0).Count==2);
            foreach(var i in Click(talk.questButton))yield return i;var quest=game.quests.ForNpc(m.npc);Check("Original quest accept",game.quests.GetState(quest.id)==QuestState.Active);
            int plans=m.RoutePlans;Boundary(720);yield return 0;Check("12:00 stores latest talker target without movement/replan",m.CurrentPeriod==1&&m.TargetCell==m.schedule[1].targetCell&&m.RoutePlans==plans&&Vector2.Distance(held,Pos(m))<.005f);
            foreach(var i in Photo("Talking"))yield return i;foreach(var i in Tap(Key.Escape))yield return i;At(new Vector2(42.5f,65.5f));foreach(var i in Wait(.3f))yield return i;Check("Close replans latest period from actual feet",m.RoutePlans==plans+1&&m.State==NpcMotionState.Moving&&Vector2.Distance(held,Pos(m))>.1f);
            foreach(var i in Arrive("Afternoon"))yield return i;
            for(int j=1;j<4;j++){foreach(var i in Catch(movers[j]))yield return i;Check("Original E identity /"+movers[j].npc.profile.id,talk.Current==movers[j].npc&&talk.portrait.sprite==movers[j].npc.profile.portrait);foreach(var i in Tap(Key.Escape))yield return i;}
            At(new Vector2(42.5f,65.5f));Boundary(1080);foreach(var i in Arrive("Evening"))yield return i;
            var beforeDay=movers.Select(Pos).ToArray();int days=0;void CountDay()=>days++;game.clock.DayChanged+=CountDay;game.clock.AdvanceToNextDay();yield return 0;
            Check("New day targets without home teleport",days==1&&movers.Select((n,i)=>Vector2.Distance(beforeDay[i],Pos(n))<.6f).All(v=>v)&&movers.All(n=>n.CurrentPeriod==0));Check("Daily gift resets; friendship preserved",!m.npc.GiftedToday&&m.npc.Friendship==10);
            game.weather.PreviewWeather(WeatherKind.Sunny);foreach(var i in Arrive("Morning"))yield return i;
            game.weather.PreviewWeather(WeatherKind.Rain);Check("Rain uses original4 shelter targets",movers.All(n=>n.TargetCell==n.shelter.targetCell));foreach(var i in Arrive("Rain"))yield return i;
            var count=movers.Select(n=>n.RoutePlans).ToArray();game.weather.PreviewWeather(WeatherKind.Snow);yield return 0;Check("Snow same shelter no duplicate plans",movers.Select((n,i)=>n.RoutePlans==count[i]).All(v=>v));game.weather.PreviewWeather(WeatherKind.Sunny);foreach(var i in Arrive("Sunny"))yield return i;
            File.AppendAllText(Report,"\nFIXTURE: temporary farm target / supplies below; original schedules do not naturally cross build zone. No schedule data saved.\n");
            var savedSchedule=(NpcScheduleMover.ScheduleEntry[])m.schedule.Clone();var p=game.placement;At(new Vector2(30.5f,61.5f));game.inventory.Clear();game.inventory.AddItem(game.Item("wood_fence"),12);game.inventory.SelectHotbar(0);
            Vector3Int center=default;bool found=false;foreach(var c in p.zones[0].bounds.allPositionsWithin){var cell=(Vector3Int)c;if(p.CanPlace(p.Definition("wood_fence"),"",cell,out _)&&nav.FindPath(cell+Vector3Int.left*3,cell+Vector3Int.right*3).Count==7){center=cell;found=true;break;}}
            Check("Unmodified legal farm zone has straight temporary route",found);if(!found)throw new Exception("No farm test route");var start=center+Vector3Int.left*3;var end=center+Vector3Int.right*3;
            File.AppendAllText(Report,$"Farm fixture start={start} fence={center} goal={end}\n");TestRoute(m,start,end);Check("Before fence route crosses future cell",m.Route.Contains(center));foreach(var i in Wait(.15f))yield return i;
            At((Vector2)nav.grid.GetCellCenterWorld(center)+Vector2.down*2.5f);foreach(var i in Wait(.1f))yield return i;
            var debug=DrawRoute(m);foreach(var i in Photo("BeforeFence"))yield return i;
            foreach(var i in Tap(Key.B))yield return i;foreach(var i in Point(center,true))yield return i;Check("Real B/click legally places future fence",p.At("",center)!=null&&!nav.CanWalk(center));p.Cancel();
            foreach(var i in Wait(.4f))yield return i;Check("Moving NPC replans around fence",m.Route.Contains(end)&&!m.Route.Contains(center)&&m.Route.Any(c=>c.y!=center.y));UnityEngine.Object.Destroy(debug);debug=DrawRoute(m);File.AppendAllText(Report,"Detour: "+string.Join(" -> ",m.Route)+"\n");foreach(var i in Photo("FenceDetour"))yield return i;UnityEngine.Object.Destroy(debug);
            float until=Time.time+12;bool touching=false;var solid=p.At("",center).GetComponent<Collider2D>();while(Time.time<until&&m.State!=NpcMotionState.Acting){touching|=m.GetComponent<Collider2D>().IsTouching(solid);yield return 0;}Check("Actual detour arrives without fence contact",m.State==NpcMotionState.Acting&&Vector2.Distance(Pos(m),nav.grid.GetCellCenterWorld(end))<.02f&&!touching);
            foreach(var i in Tap(Key.B))yield return i;foreach(var i in Point(center,true,true))yield return i;p.Cancel();Check("Real Shift removal clears occupancy",p.At("",center)==null&&nav.CanWalk(center));TestRoute(m,end,start);Check("Removal permits straight7 cells",m.Route.Count==7&&m.Route.Contains(center));
            TestRoute(m,start,new Vector3Int(0,0));int blockedPlans=m.RoutePlans;var blockedPosition=Pos(m);foreach(var i in Wait(.8f))yield return i;Check("Unreachable Blocked stable without frame retries",m.State==NpcMotionState.Blocked&&m.RoutePlans==blockedPlans&&Vector2.Distance(blockedPosition,Pos(m))<.005f);
            At((Vector2)nav.grid.GetCellCenterWorld(center)+Vector2.up*2.5f);Check("Successful obstacle commit for retry",p.TryPlace(p.Definition("wood_fence"),"",center));foreach(var i in Wait(.4f))yield return i;Check("Blocked retries once on obstacle change",m.RoutePlans==blockedPlans+1);p.Remove("",center);
            TestRoute(m,start,end);foreach(var i in Wait(.2f))yield return i;foreach(var i in Tap(Key.F5))yield return i;Check("Real F5 saves intermediate feet/v1",game.LastMessage=="Saved"&&game.TryRead(out var snapshot,out _)&&snapshot.version==1);
            var snapshotData=JsonUtility.FromJson<SaveData>(File.ReadAllText(game.SavePath));var savedPosition=snapshotData.npcs.First(n=>n.id==m.npc.profile.id).position;foreach(var i in Wait(.6f))yield return i;foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            Check("F9 restores middle position and replans, not endpoint",Vector2.Distance(Pos(m),savedPosition)<.65f&&Vector2.Distance(Pos(m),nav.grid.GetCellCenterWorld(end))>.5f);foreach(var i in Photo("Loaded"))yield return i;int builds=nav.StaticBuilds;
            foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("Repeated F9 one rebuild/same4 instances",nav.StaticBuilds==builds+1&&movers.Select(n=>n.GetInstanceID()).SequenceEqual(ids)&&UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4);
            Check("Load never replays day/gift/quest",days==1&&m.npc.Friendship==10&&!m.npc.GiftedToday&&game.quests.GetState(quest.id)==QuestState.Active);m.schedule=savedSchedule;m.RefreshSchedule();
            foreach(var room in game.rooms)
            {
                var door=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==room.scenePath);door.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
                Check("Additive keeps4 residents/one nav /"+room.id,movers.Select(n=>n.GetInstanceID()).SequenceEqual(ids)&&UnityEngine.Object.FindObjectsByType<GridPathfinder>(FindObjectsSortMode.None).Length==1);
                if(room==game.rooms[0]){int version=nav.ObstacleVersion;game.inventory.AddItem(game.Item("wood_chair"),1);At(new Vector2(164.5f,4.5f));bool placed=p.TryPlace(p.Definition("wood_chair"),room.id,new Vector3Int(3,4));Check("Indoor furniture never changes outdoor obstacles",placed&&nav.ObstacleVersion==version);if(placed)p.Remove(room.id,new Vector3Int(3,4));}
                game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
            }
            var resource=game.resources.First(r=>r.Stage==ResourceStage.Whole);int oldVersion=nav.ObstacleVersion;for(int i=0;i<resource.maxHits;i++)resource.OnToolHit(resource.acceptedTool);Check("Resource stage refreshes cache once",nav.ObstacleVersion==oldVersion+1);
            var live=new NpcGridPath(m.grid,m.ground,m.details,m.boardTile,m.searchBounds,m.GetComponent<CapsuleCollider2D>(),m.obstacleMask);var near=nav.grid.WorldToCell(resource.transform.position);bool same=true;for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){var c=near+new Vector3Int(x,y);same &= nav.CanWalk(c)==live.CanWalk(c);}Check("Resource local cache equals live geometry",same);
            Check("Isolated save never formal LocalLow",game.SavePath.Contains("Step19")&&!game.SavePath.Contains("LocalLow"));
            File.WriteAllText(Path.Combine(Root,"Logs/Step19/Performance.txt"),$"NPCs=4\nQueries={nav.Queries}\nWorstQueryMs={nav.WorstQueryMilliseconds:F3}\nStaticBuilds={nav.StaticBuilds}\nPerNpcPlans={string.Join(",",movers.Select(n=>n.RoutePlans))}\n");game.clock.DayChanged-=CountDay;
        }
    }
}
