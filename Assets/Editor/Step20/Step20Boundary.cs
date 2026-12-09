using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static FarmLab.Editor.Step20Input;
namespace FarmLab.Editor
{
    public static class Step20Boundary
    {
        public static void Run()=>Step20Input.Start("AnimalBoundary");
        static IEnumerable<int> Day(){game.clock.AdvanceToNextDay();while(game.dayTransition.IsTransitioning)yield return 0;}
        static IEnumerable<int> Load(){foreach(var i in Tap(Key.F9))yield return i;while(game.IsRestoring)yield return 0;Check("F9 completes",game.LastMessage=="Loaded");}
        static SaveData Copy(SaveData s)=>JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(s));
        public static IEnumerator Exercise()
        {
            yield return 0;var h=game.husbandry;game.clock.IsPaused=true;game.weather.PreviewWeather(WeatherKind.Sunny);var fresh=game.Capture();var ids=h.Animals.Select(a=>a.data.animalId).ToArray();var instances=h.Animals.Select(a=>a.GetInstanceID()).ToArray();
            foreach(var i in Day())yield return i;Check("Unfed day no age/product/feed",h.Animals.All(a=>a.data.ageDays==0&&!a.data.ready&&!a.data.fedToday)&&h.Capture().coopHay==0&&h.Capture().barnHay==0);game.weather.PreviewWeather(WeatherKind.Sunny);
            game.inventory.AddItem(game.Item("hay"),6);var trough=UnityEngine.Object.FindObjectsByType<AnimalStation>(FindObjectsSortMode.None).First(s=>s.buildingId=="barn"&&!s.market&&s.gameObject.scene==game.inventory.gameObject.scene);At(trough.transform.position+Vector3.down);h.Open(trough);
            for(int i=0;i<4;i++)Check("Late deposit succeeds "+i,h.Deposit());Check("Late deposits feed each Barn animal once only",h.Animals.Where(a=>a.data.buildingId=="barn").All(a=>a.data.fedToday)&&h.Building("barn").hay==1&&!h.Animals.First(a=>a.data.buildingId=="coop").data.fedToday);h.Close();
            game.inventory.Clear();h.Open(trough);Check("Empty bag deposit no stock loss",!h.Deposit()&&h.Building("barn").hay==1);h.Close();
            int stock=h.Building("barn").hay;h.SettleDay();h.SettleDay();Check("Same-date settlement no repeated feeding",h.Building("barn").hay==stock);
            // Save reconstruction order and business equality before AI resumes.
            foreach(var i in Tap(Key.F5))yield return i;Check("F5 late-fed state valid",game.LastMessage=="Saved");var saved=JsonUtility.FromJson<SaveData>(File.ReadAllText(game.SavePath));bool exact=false;int days=0;void DayEvent()=>days++;void Display(){if(game.IsRestoring)exact=JsonUtility.ToJson(h.CaptureAnimals())==JsonUtility.ToJson(saved.animals)&&JsonUtility.ToJson(h.Capture())==JsonUtility.ToJson(saved.husbandry);}
            game.clock.TimeChanged+=Display;game.clock.DayChanged+=DayEvent;foreach(var i in Load())yield return i;Check("Restore animals/feed/positions exact before resume",exact&&days==0);foreach(var i in Load())yield return i;Check("Repeated F9 no duplicate IDs/no day",h.Animals.Select(a=>a.data.animalId).SequenceEqual(ids)&&days==0&&UnityEngine.Object.FindObjectsByType<FarmAnimal>(FindObjectsSortMode.None).Length==4);game.clock.TimeChanged-=Display;game.clock.DayChanged-=DayEvent;
            void Invalid(string label,Action<SaveData> edit){var bad=Copy(game.Capture());edit(bad);Check("Reject malformed "+label,game.ValidateData(bad)!=null);}
            Invalid("duplicate IDs",s=>s.animals[1].animalId=s.animals[0].animalId);Invalid("next ID",s=>s.husbandry.nextAnimalId=1);Invalid("unknown species",s=>s.animals[0].speciesId="unknown");Invalid("wrong building",s=>s.animals[0].buildingId="barn");Invalid("age/adult mismatch",s=>s.animals[0].isAdult=true);Invalid("NaN coordinates",s=>s.animals[0].position=new Vector2(float.NaN,0));Invalid("wrong room",s=>s.animals[0].roomId="Farmhouse_Interior");Invalid("negative hay",s=>s.husbandry.barnHay=-1);Invalid("wrong settled date",s=>s.husbandry.day++);Invalid("young product",s=>{s.animals[0].ready=true;s.animals[0].productId="egg_brown";});Invalid("cow shorn",s=>s.animals.First(a=>a.speciesId=="cow").shorn=true);
            // Empty-business API fixture then actual E/uGUI buys each species.
            var empty=game.Capture();empty.animals.Clear();empty.husbandry.nextAnimalId=1;h.Restore(empty);game.wallet.RestoreCoins(1000);var market=UnityEngine.Object.FindObjectsByType<AnimalStation>(FindObjectsSortMode.None).First(s=>s.market);foreach(var i in Face(2,(Vector2)market.transform.position+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;
            for(int i=0;i<4;i++){foreach(var k in Click(h.buyButtons[i]))yield return k;Check("uGUI purchase own species /"+Step20Setup.Species[i],h.Animals.Count==i+1&&h.Animals.Last().data.speciesId==Step20Setup.Species[i]&&h.Animals.Last().data.buildingId==h.definitions[i].buildingId);}Check("Four purchase prices single deduction",game.wallet.Coins==220&&h.Animals.Select(a=>a.data.animalId).Distinct().Count()==4);foreach(var i in Tap(Key.Escape))yield return i;
            var cow=h.Animals.First(a=>a.data.speciesId=="cow");cow.data.variantId=1;yield return 0;Check("White cow shares adult logic and true white frames",cow.definition.Frames(cow.data)==cow.definition.whiteAdult&&cow.data.isAdult);
            // Real clock hour boundary, not a weather polling loop.
            game.clock.RestoreState(new TimeSave{year=game.clock.Year,season=game.clock.Season,day=game.clock.Day,minute=1190});game.clock.IsPaused=false;game.clock.AdvanceTime(game.clock.secondsPerTick);game.clock.IsPaused=true;yield return 0;
            Check("20:00 moves same instances indoors",h.Animals.All(a=>a.data.roomId==h.Building(a.data.buildingId).sceneId));foreach(var i in Tap(Key.F5))yield return i;foreach(var i in Load())yield return i;Check("Night white-cow F9 preserves appearance/age",h.Animals.First(a=>a.data.speciesId=="cow").data.variantId==1&&h.Animals.All(a=>a.data.ageDays==0));
            game.clock.RestoreState(new TimeSave{year=game.clock.Year,season=game.clock.Season,day=game.clock.Day,minute=360});game.weather.PreviewWeather(WeatherKind.Rain);game.weather.PreviewWeather(WeatherKind.Sunny);yield return 0;Check("Sunny return uses legal large-animal cells",h.Animals.All(a=>a.data.roomId==""&&h.CanStand(a,a.Position)));
            // Isolated dynamic-route fixture in the EXISTING Step18 legal build zone. No zone expansion.
            File.AppendAllText(Report,"\nFIXTURE: temporarily assign chicken arena to existing farm build zone solely for obstacle integration; original outdoor pens do not intersect that zone. No test target saved.\n");
            var original=h.CaptureAnimals();var meta=h.Capture();var originalArea=h.Building("coop").outdoors;var stage=game.Capture();stage.animals=stage.animals.Where(a=>a.speciesId=="chicken").ToList();h.Building("coop").outdoors=new RectInt(24,60,13,5);stage.animals[0].roomId="";stage.animals[0].position=new Vector2(25.5f,62.5f);h.Restore(stage);var chick=h.Animals[0];var p=game.placement;At(new Vector2(30.5f,61.5f));game.inventory.Clear();game.inventory.AddItem(game.Item("wood_fence"),1);game.inventory.SelectHotbar(0);
            Vector3Int center=default;bool found=false;foreach(var c in p.zones[0].bounds.allPositionsWithin){var cell=(Vector3Int)c;var start=cell+Vector3Int.left*2;var goal=cell+Vector3Int.right*2;chick.SetPosition(game.farm.grid.GetCellCenterWorld(start));if(p.CanPlace(p.Definition("wood_fence"),"",cell,out _)&&h.Route(chick,goal).Count==5){center=cell;found=true;break;}}
            Check("Legal fence plus bounded animal route fixture",found);if(!found)throw new Exception("No dynamic fixture");var from=center+Vector3Int.left*2;var to=center+Vector3Int.right*2;chick.SetPosition(game.farm.grid.GetCellCenterWorld(from));chick.WalkTo(to);At((Vector2)game.farm.grid.GetCellCenterWorld(center)+Vector2.down*2.5f);yield return 0;foreach(var i in Tap(Key.B))yield return i;
            Vector2 pointer=game.interiors.cameraFollow.GetComponent<Camera>().WorldToScreenPoint(game.farm.grid.GetCellCenterWorld(center));Pointer(new MouseState{position=pointer});yield return 0;Pointer(new MouseState{position=pointer}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=pointer});yield return 0;p.Cancel();Check("Actual B/click placed original fence",p.At("",center)!=null&&!h.CanWalk(chick,center));
            float until=Time.time+10;bool detour=false;while(Time.time<until&&Vector2.Distance(chick.Position,game.farm.grid.GetCellCenterWorld(to))>.05f){detour|=game.farm.grid.WorldToCell(chick.Position).y!=center.y;yield return 0;}Check("Animal physically reroutes to same target",detour&&Vector2.Distance(chick.Position,game.farm.grid.GetCellCenterWorld(to))<.05f);foreach(var i in Photo("AnimalFenceDetour"))yield return i;Check("Original removal restores clear cell",p.Remove("",center)&&h.CanWalk(chick,center));
            h.Building("coop").outdoors=originalArea;var restored=game.Capture();restored.animals=original;restored.husbandry=meta;h.Restore(restored);
            // Actual bed E -> autosave; animal fed-day outcome is computed once.
            var house=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==game.rooms[0].scenePath);foreach(var i in Face(2,(Vector2)house.transform.position+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;
            foreach(var i in Face(1,new Vector2(168.3f,8)))yield return i;int dayBefore=game.clock.Day;foreach(var i in Tap(Key.E))yield return i;while(game.dayTransition.IsTransitioning||game.IsBusy)yield return 0;Check("Real bed sleep auto-saves one new animal day",game.clock.Day==dayBefore+1&&game.LastMessage=="Saved"&&game.TryRead(out var slept,out _)&&slept.husbandry.day==game.clock.Day);foreach(var i in Load())yield return i;Check("Sleep F9 does not re-run animal settlement",h.Capture().day==game.clock.Day);
            Check("Original4 NPCs still share A*",game.npcs.Length==4&&game.npcs.All(n=>n.navigation==game.npcs[0].navigation&&n.ConfigurationError()==null));
        }
    }
}
