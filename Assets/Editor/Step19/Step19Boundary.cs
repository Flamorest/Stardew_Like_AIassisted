using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static FarmLab.Editor.Step19Input;
namespace FarmLab.Editor
{
    public static class Step19Boundary
    {
        public static void Run()=>Step19Input.Start("AIBoundary");
        static Vector2 Pos(NpcScheduleMover m)=>m.GetComponent<Rigidbody2D>().position;
        static void Goal(NpcScheduleMover m,Vector3Int cell){m.schedule[m.CurrentPeriod]=new NpcScheduleMover.ScheduleEntry{targetCell=cell,idleFacing=m.Facing};m.RefreshSchedule();}
        static void Stage(NpcScheduleMover m,Vector3Int cell){m.RestoreMotion(new NpcSave{position=m.grid.GetCellCenterWorld(cell),facing=1});Physics2D.SyncTransforms();}
        static IEnumerable<int> Load(){foreach(var i in Tap(Key.F9))yield return i;while(game.IsRestoring)yield return 0;Check("F9 completes",game.LastMessage=="Loaded");}
        public static IEnumerator Exercise()
        {
            foreach(var n in game.npcs)n.IsSuspended=false;game.weather.PreviewWeather(WeatherKind.Sunny);game.clock.IsPaused=true;var m=game.npcs[0];var nav=m.navigation;var p=game.placement;var talk=game.inventoryUI.dialogueUI;
            var fresh=game.Capture();var original=(NpcScheduleMover.ScheduleEntry[])m.schedule.Clone();game.inventory.Clear();game.inventory.AddItem(game.Item("wood_fence"),24);game.inventory.SelectHotbar(0);At(new Vector2(30.5f,68.5f));
            // A free goal surrounded by four legal player-owned fences. No navigation/test-only solids.
            Vector3Int enclosed=default;bool found=false;foreach(var c in p.zones[0].bounds.allPositionsWithin)
            {
                var cell=(Vector3Int)c;if(nav.CanWalk(cell)&&GridPathfinder.Steps.All(s=>nav.CanWalk(cell+s)&&p.CanPlace(p.Definition("wood_fence"),"",cell+s,out _))&&nav.FindPath(cell+Vector3Int.left*3,cell).Count==4){enclosed=cell;found=true;break;}
            }
            Check("Legal closed-goal farm fixture found",found);if(!found)throw new Exception("No enclosure fixture");At((Vector2)nav.grid.GetCellCenterWorld(enclosed)+Vector2.up*2.6f);
            foreach(var step in GridPathfinder.Steps)Check("Legal fence gate "+step,p.TryPlace(p.Definition("wood_fence"),"",enclosed+step));
            Goal(m,enclosed);Stage(m,enclosed+Vector3Int.left*3);int plans=m.RoutePlans;var held=Pos(m);foreach(var i in Wait(.8f))yield return i;
            Check("Free target disconnected: Blocked no retry/teleport",m.State==NpcMotionState.Blocked&&m.RoutePlans==plans&&Vector2.Distance(held,Pos(m))<.005f);
            Check("Actual removal opens enclosed goal",p.Remove("",enclosed+Vector3Int.left));float until=Time.time+6;while(Time.time<until&&m.State!=NpcMotionState.Acting)yield return 0;
            Check("Removal alone wakes Blocked and physically arrives",m.RoutePlans==plans+1&&m.State==NpcMotionState.Acting&&Vector2.Distance(Pos(m),nav.grid.GetCellCenterWorld(enclosed))<.02f);
            foreach(var step in GridPathfinder.Steps)p.Remove("",enclosed+step);
            At(new Vector2(30.5f,68.5f));var ground=p.Definition("stone_path");Vector3Int paving=default;foreach(var c in p.zones[0].bounds.allPositionsWithin)if(p.CanPlace(ground,"",(Vector3Int)c,out _)){paving=(Vector3Int)c;break;}
            game.inventory.AddItem(ground.item,1);int version=nav.ObstacleVersion;Check("Ground overlay place no obstacle notification",p.TryPlace(ground,"",paving)&&nav.ObstacleVersion==version&&nav.CanWalk(paving));Check("Ground overlay removal no obstacle notification",p.Remove("",paving)&&nav.ObstacleVersion==version);
            // Square on actual clear land; only initial stage teleports, all four legs are physical.
            var corner=new Vector3Int(36,68);Check("Four-direction square is clear actual land",nav.CanWalk(corner)&&nav.CanWalk(corner+Vector3Int.right)&&nav.CanWalk(corner+Vector3Int.right+Vector3Int.up)&&nav.CanWalk(corner+Vector3Int.up));Stage(m,corner);
            var goals=new[]{corner+Vector3Int.right,corner+Vector3Int.right+Vector3Int.up,corner+Vector3Int.up,corner};var directions=new[]{1,2,3,0};
            for(int j=0;j<4;j++)
            {
                Goal(m,goals[j]);foreach(var i in Wait(.06f))yield return i;var seen=new HashSet<Sprite>();until=Time.time+3;bool direction=true;
                while(Time.time<until&&m.State!=NpcMotionState.Acting){if(m.State==NpcMotionState.Moving&&Vector2.Distance(Pos(m),nav.grid.GetCellCenterWorld(goals[j]))>.02f){seen.Add(m.GetComponent<SpriteRenderer>().sprite);direction &= m.Facing==directions[j];}yield return 0;}
                var frames=directions[j]==0?m.down:directions[j]==1?m.right:directions[j]==2?m.up:m.left;
                Check("Physical direction/animation/foot anchor "+directions[j],m.State==NpcMotionState.Acting&&direction&&seen.Count>=2&&seen.All(frames.Contains)&&Vector2.Distance(Pos(m),nav.grid.GetCellCenterWorld(goals[j]))<.01f);
            }
            plans=m.RoutePlans;foreach(var i in Wait(.6f))yield return i;Check("Acting no idle-frame A* queries",m.RoutePlans==plans);
            foreach(var i in Face(2,Pos(m)+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;held=Pos(m);plans=m.RoutePlans;game.weather.PreviewWeather(WeatherKind.Rain);game.clock.AdvanceToNextDay();yield return 0;
            Check("Talking rain/day keep actual feet/latest target",talk.Current==m.npc&&m.State==NpcMotionState.Talking&&Vector2.Distance(held,Pos(m))<.005f&&m.RoutePlans==plans);
            At(new Vector2(42.5f,65.5f));foreach(var i in Wait(.15f))yield return i;Check("Distance auto-close resumes newest goal once",!talk.IsOpen&&m.RoutePlans==plans+1&&m.TargetCell==m.shelter.targetCell);game.weather.PreviewWeather(WeatherKind.Sunny);
            // Restore original schedule before producing the persistence fixture.
            while(game.dayTransition.IsTransitioning)yield return 0;m.schedule=original;m.RefreshSchedule();Goal(m,new Vector3Int(75,16));Stage(m,new Vector3Int(65,18));At(new Vector2(30.5f,61.5f));Vector3Int fenceCell=default;foreach(var c in p.zones[0].bounds.allPositionsWithin)if(p.CanPlace(p.Definition("wood_fence"),"",(Vector3Int)c,out _)){fenceCell=(Vector3Int)c;break;}
            int unchangedPlans=m.RoutePlans;Check("Saved outdoor obstruction legal",p.TryPlace(p.Definition("wood_fence"),"",fenceCell));foreach(var i in Wait(.2f))yield return i;Check("Valid remote route not forced to replan",m.RoutePlans==unchangedPlans);foreach(var i in Tap(Key.F5))yield return i;Check("Stable F5 writes boundary snapshot",game.LastMessage=="Saved");
            var saved=JsonUtility.FromJson<SaveData>(File.ReadAllText(game.SavePath));Check("Snapshot actual middle feet and fence",saved.version==1&&saved.placedRecords.Count==1&&Vector2.Distance(saved.npcs[0].position,nav.grid.GetCellCenterWorld(m.TargetCell))>2);
            p.Remove("",fenceCell);bool exact=false,obstaclesReady=false;int dayEvents=0;void Day()=>dayEvents++;void Display(){if(!game.IsRestoring)return;exact=saved.npcs.All(s=>Vector2.Distance(Pos(game.npcs.First(n=>n.npc.profile.id==s.id)),s.position)<.0001f);obstaclesReady=!nav.CanWalk(fenceCell)&&p.Objects.Count==1;}
            game.clock.DayChanged+=Day;game.clock.TimeChanged+=Display;int oldBuilds=nav.StaticBuilds;foreach(var i in Load())yield return i;Check("Restore notification exact middle positions BEFORE resume",exact&&obstaclesReady&&nav.StaticBuilds==oldBuilds+1&&dayEvents==0);
            int oldPlans=m.RoutePlans;foreach(var i in Load())yield return i;Check("Repeated F9 exactly one replan/resident",m.RoutePlans==oldPlans+1&&dayEvents==0&&p.Objects.Count==1);
            game.clock.DayChanged-=Day;game.clock.TimeChanged-=Display;
            // Re-enable subscriptions cannot multiply a single placement version notification.
            nav.enabled=false;nav.enabled=true;nav.enabled=false;nav.enabled=true;version=nav.ObstacleVersion;Check("Re-enabled nav one subscription",p.Remove("",fenceCell)&&nav.ObstacleVersion==version+1);
            foreach(string legacy in new[]{"Logs/Step15-SaveFixture/ApiSnapshot.json","Logs/Step17Polish/WindowsFixture/save_01.json"})
            {
                string path=Path.Combine(Root,legacy);var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(path));Check("Old v1 validates /"+legacy,game.ValidateData(data)==null);File.Copy(path,game.SavePath,true);bool same=false;void OldDisplay(){if(!game.IsRestoring)return;var now=game.Capture();now.savedAt=data.savedAt;same=JsonUtility.ToJson(now)==JsonUtility.ToJson(data);}game.clock.TimeChanged+=OldDisplay;foreach(var i in Load())yield return i;game.clock.TimeChanged-=OldDisplay;Check("Old v1 full business snapshot exact before resume /"+legacy,same);
            }
            // Original farming inputs and day settlement, API supplies/position only.
            File.WriteAllText(game.SavePath,JsonUtility.ToJson(fresh));foreach(var i in Load())yield return i;
            game.inventory.Clear();game.inventory.AddItem(game.Item("hoe"),1);game.inventory.AddItem(game.Item("parsnip_seed"),1);game.inventory.AddItem(game.Item("watering_can"),1);game.inventory.SelectHotbar(0);foreach(var i in Face(2,new Vector2(42.5f,65.5f)))yield return i;
            foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.5f))yield return i;foreach(var i in Tap(Key.Digit2))yield return i;foreach(var i in PressWorld())yield return i;foreach(var i in Tap(Key.Digit3))yield return i;foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.9f))yield return i;
            var farmCell=new Vector3Int(42,66);game.farm.TryGetCell(farmCell,out var crop);Check("Original actual hoe/seed/watering still usable",crop.tilled&&crop.crop!=null&&crop.watered);int growth=crop.growthDays;game.clock.AdvanceToNextDay();game.farm.TryGetCell(farmCell,out var nextCrop);Check("Original day grows once",nextCrop.growthDays==growth+1);
            File.WriteAllText(Path.Combine(Root,"Logs/Step19/BoundaryPerformance.txt"),$"NPCs=4\nQueries={nav.Queries}\nWorstQueryMs={nav.WorstQueryMilliseconds:F3}\nStaticBuilds={nav.StaticBuilds}\n");
        }
    }
}
