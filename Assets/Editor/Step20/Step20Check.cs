using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static FarmLab.Editor.Step20Input;
namespace FarmLab.Editor
{
    public static class Step20Check
    {
        static AnimalHusbandry owner;static PlayerInventory bag;
        [MenuItem("Tools/Farm Lab/Step20/Run isolated Play verification")]
        public static void Run()=>Step20Input.Start("Animals");
        static int Count(string id)=>Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==game.Item(id)).Sum(i=>bag.GetSlot(i).Count);
        static FarmAnimal Animal(string id)=>owner.Animals.First(a=>a.data.speciesId==id);
        static IEnumerable<int> TravelDone(){while(game.interiors.IsTransitioning||game.dayTransition.IsTransitioning)yield return 0;}
        static IEnumerable<int> Door(int index)
        {if(game.interiors.CurrentRoom!=null){if(game.interiors.CurrentRoom.gameObject.scene.name==Step20Setup.Rooms[index])yield break;foreach(var i in Exit())yield return i;}var door=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==Step20Setup.RoomPath(index));foreach(var i in Face(2,(Vector2)door.transform.position+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;}
        static IEnumerable<int> Exit()
        {foreach(var i in Face(0,(Vector2)game.interiors.CurrentRoom.exit.transform.position+Vector2.up*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;}
        static IEnumerable<int> Feed(string building,int times)
        {
            var station=UnityEngine.Object.FindObjectsByType<AnimalStation>(FindObjectsSortMode.None).First(s=>!s.market&&s.buildingId==building&&s.gameObject.scene==game.inventory.gameObject.scene);
            foreach(var i in Face(2,(Vector2)station.transform.position+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Real E feeder /"+building,owner.IsOpen);
            for(int n=0;n<times;n++)foreach(var i in Click(owner.feedButton))yield return i;foreach(var i in Tap(Key.Escape))yield return i;
        }
        static IEnumerable<int> Focus(FarmAnimal a)
        {
            string room=game.interiors.CurrentRoom==null?"":game.interiors.CurrentRoom.gameObject.scene.name;
            if(a.data.roomId!=room){if(room!="")foreach(var i in Exit())yield return i;if(a.data.roomId!="")foreach(var i in Door(a.data.buildingId=="coop"?0:1))yield return i;}
            var shape=bag.GetComponent<CapsuleCollider2D>();var size=Vector2.Scale(shape.size,shape.transform.lossyScale);var offset=Vector2.Scale(shape.offset,shape.transform.lossyScale);var vectors=new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left};var facing=new[]{2,3,0,1};Vector2 stance=a.Position+Vector2.down*1.1f;int direction=2;bool found=false;
            foreach(float distance in new[]{1.1f,1.35f}){for(int j=0;j<4;j++){var candidate=a.Position+vectors[j]*distance;if(Physics2D.OverlapBoxAll(candidate+offset,size,0).Any(c=>!c.isTrigger&&c.gameObject!=bag.gameObject))continue;stance=candidate;direction=facing[j];found=true;break;}if(found)break;}
            foreach(var i in Face(direction,stance))yield return i;
        }
        static IEnumerable<int> Care(FarmAnimal a)
        {
            bool product=a.data.ready;for(int attempt=0;attempt<3;attempt++){foreach(var i in Focus(a))yield return i;foreach(var i in Tap(Key.E))yield return i;if(a.data.pettedToday&&(!product||!a.data.ready||bag.Slots.Clone().AddItem(a.definition.product,1)>0))break;}
            File.AppendAllText(Report,$"Care id={a.data.animalId} {a.data.speciesId}: petted={a.data.pettedToday}, ready={a.data.ready}, bag={Count(a.definition.product.id)}\n");
        }
        static IEnumerable<int> NextDay()
        {game.clock.AdvanceToNextDay();foreach(var i in TravelDone())yield return i;}
        static IEnumerable<int> Load()
        {foreach(var i in Tap(Key.F9))yield return i;while(game.IsRestoring)yield return 0;Check("F9 complete",game.LastMessage=="Loaded");}
        static IEnumerable<int> Sell(params string[] ids)
        {
            if(game.interiors.CurrentRoom!=null)foreach(var i in Exit())yield return i;
            foreach(var i in Face(2,new Vector2(73.5f,23.9f)))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;foreach(var i in Face(2,new Vector2(235,9.9f)))yield return i;foreach(var i in Tap(Key.E))yield return i;
            var shop=game.inventoryUI.shopUI;foreach(var i in Click(shop.sellTab))yield return i;
            foreach(string id in ids)
            {
                while(shop.Page>0)foreach(var i in Click(shop.previousPage))yield return i;int pages=0;
                while(!shop.rowIcons.Any(im=>im.gameObject.activeInHierarchy&&im.sprite==game.Item(id).icon)){if(pages++>20)throw new Exception("Sale entry absent "+id);foreach(var i in Click(shop.nextPage))yield return i;}
                int row=Array.FindIndex(shop.rowIcons,im=>im.gameObject.activeInHierarchy&&im.sprite==game.Item(id).icon);int count=Count(id),coins=game.wallet.Coins;int price=game.interiors.originalShop.catalog.entries.First(e=>e.item.id==id).sellPrice;foreach(var i in Click(shop.rowButtons[row]))yield return i;foreach(var i in Click(shop.tradeOne))yield return i;
                Check("Real original-shop sale exact1 /"+id,Count(id)==count-1&&game.wallet.Coins==coins+price);
            }
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Face(0,new Vector2(235,1.7f)))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;
        }
        public static IEnumerator Exercise()
        {
            owner=game.husbandry;bag=game.inventory;game.clock.IsPaused=true;yield return 0;game.weather.PreviewWeather(WeatherKind.Sunny);
            Check("Default300G/empty bag/49 IDs/four free distinct species",game.wallet.Coins==300&&Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty)&&game.items.Length==49&&owner.Animals.Count==4&&owner.Animals.Select(a=>a.data.speciesId).Distinct().Count()==4&&owner.Animals.Select(a=>a.data.animalId).Distinct().Count()==4);
            Check("Cow starts adult; other3 young",Animal("cow").data.isAdult&&owner.Animals.Where(a=>a.data.speciesId!="cow").All(a=>!a.data.isAdult));
            Check("All starts valid bounded cells / no visual stretching",owner.Animals.All(a=>owner.CanStand(a,a.Position)&&a.transform.localScale==Vector3.one&&a.GetComponent<SpriteRenderer>().sprite!=null));
            var ids=game.npcs.Select(n=>n.GetInstanceID()).ToArray();var original=game.Capture();At(new Vector2(58,69));foreach(var i in Wait(.3f))yield return i;foreach(var i in Photo("Buildings"))yield return i;
            var positions=owner.Animals.Select(a=>a.Position).ToArray();var seen=new HashSet<Sprite>();float until=Time.time+5;bool inside=true;
            while(Time.time<until){foreach(var a in owner.Animals){inside &= owner.Building(a.data.buildingId).outdoors.Contains((Vector2Int)game.farm.grid.WorldToCell(a.Position));if(a.State==AnimalState.Wander)seen.Add(a.GetComponent<SpriteRenderer>().sprite);}yield return 0;}
            Check("Actual bounded autonomous wander with original frames",inside&&owner.Animals.Select((a,i)=>Vector2.Distance(positions[i],a.Position)>.1f).Any(v=>v)&&seen.Count>=2);
            foreach(var i in Door(0))yield return i;Check("Real Coop door/room/feeder",game.interiors.CurrentRoom!=null&&game.interiors.CurrentRoom.gameObject.scene.name==Step20Setup.Rooms[0]);foreach(var i in Photo("CoopInterior"))yield return i;foreach(var i in Exit())yield return i;
            foreach(var i in Door(1))yield return i;Check("Real Barn door/room/feeder",game.interiors.CurrentRoom!=null&&game.interiors.CurrentRoom.gameObject.scene.name==Step20Setup.Rooms[1]);foreach(var i in Photo("BarnInterior"))yield return i;foreach(var i in Exit())yield return i;
            // Ordinary purchase in existing shop. Position staging only, no item/coin injection.
            foreach(var i in Face(2,new Vector2(73.5f,23.9f)))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;foreach(var i in Face(2,new Vector2(235,9.9f)))yield return i;foreach(var i in Tap(Key.E))yield return i;var shop=game.inventoryUI.shopUI;Check("Original fish shop opens",shop.IsOpen);
            int pages=0;while(!shop.rowIcons.Any(im=>im.gameObject.activeInHierarchy&&im.sprite==game.Item("hay").icon)){if(pages++>20)throw new Exception("Hay not in original shop");foreach(var i in Click(shop.nextPage))yield return i;}
            int row=Array.FindIndex(shop.rowIcons,im=>im.gameObject.activeInHierarchy&&im.sprite==game.Item("hay").icon);foreach(var i in Click(shop.rowButtons[row]))yield return i;for(int n=0;n<4;n++)foreach(var i in Click(shop.tradeFive))yield return i;Check("Real hay purchase20 costs100G",Count("hay")==20&&game.wallet.Coins==200);foreach(var i in Tap(Key.Escape))yield return i;
            foreach(var i in Face(0,new Vector2(235,1.7f)))yield return i;foreach(var i in Tap(Key.E))yield return i;foreach(var i in TravelDone())yield return i;
            foreach(var i in Feed("coop",4))yield return i;foreach(var i in Feed("barn",12))yield return i;
            Check("Four animals consume exactly1/day and independent troughs",owner.Animals.All(a=>a.data.fedToday)&&owner.Building("coop").hay==3&&owner.Building("barn").hay==9&&Count("hay")==4);
            foreach(var i in Care(Animal("cow")))yield return i;Check("Real E care marked once",Animal("cow").data.pettedToday);foreach(var i in Care(Animal("cow")))yield return i;Check("Repeated care consumes/produces nothing",Count("cow_milk")==0&&Animal("cow").data.pettedToday);
            foreach(var i in NextDay())yield return i;Check("First fed day cow milk ready; babies grow1",Animal("cow").data.ready&&owner.Animals.Where(a=>a.data.speciesId!="cow").All(a=>a.data.ageDays==1&&!a.data.ready));
            int hayBefore=owner.Building("barn").hay,age=Animal("sheep").data.ageDays;owner.SettleDay();owner.SettleDay();Check("Repeated daily entry idempotent",owner.Building("barn").hay==hayBefore&&Animal("sheep").data.ageDays==age);
            foreach(var i in Care(Animal("cow")))yield return i;Check("Actual E collects exactly1 normal cow milk",Count("cow_milk")==1&&!Animal("cow").data.ready);foreach(var i in Photo("MilkCollected"))yield return i;
            foreach(var i in Tap(Key.F5))yield return i;File.AppendAllText(Report,"F5: "+game.LastMessage+"\n");Check("Actual F5 writes husbandry v1",game.LastMessage=="Saved"&&game.TryRead(out var saved,out _)&&saved.version==1&&saved.animals.Count==4);
            var snapshot=JsonUtility.FromJson<SaveData>(File.ReadAllText(game.SavePath));foreach(var i in Wait(1))yield return i;foreach(var i in Load())yield return i;Check("F9 exact business/feed/day markers",owner.Animals.Count==4&&owner.Capture().coopHay==snapshot.husbandry.coopHay&&owner.Capture().barnHay==snapshot.husbandry.barnHay&&owner.Animals.All(a=>a.data.ageDays==snapshot.animals.First(s=>s.animalId==a.data.animalId).ageDays));
            foreach(var i in Load())yield return i;Check("Repeated F9 no animal/NPC duplication",owner.Animals.Count==4&&UnityEngine.Object.FindObjectsByType<FarmAnimal>(FindObjectsSortMode.None).Length==4&&game.npcs.Select(n=>n.GetInstanceID()).SequenceEqual(ids));
            foreach(var i in Sell("cow_milk"))yield return i;
            // Explicit fixture boundary for exhaustive growth/capacity/save states.
            File.AppendAllText(Report,"\nAPI FIXTURES BELOW: hay supplies/date advance/position and bag fill; prior workflow used ordinary300G.\n");
            owner.Building("coop").hay=30;owner.Building("barn").hay=90;
            for(int day=0;day<5;day++){foreach(var i in NextDay())yield return i;if(Animal("chicken").data.ageDays==3)Check("Exactly3 fed days chicken adult, sheep/goat young",Animal("chicken").data.isAdult&&!Animal("sheep").data.isAdult&&!Animal("goat").data.isAdult);if(Animal("sheep").data.ageDays==4)Check("Exactly4 fed days sheep/goat adult",Animal("sheep").data.isAdult&&Animal("goat").data.isAdult);}
            Check("Chicken3/sheep4/goat4 growth reached adult",owner.Animals.All(a=>a.data.isAdult));Check("All four products ready after fed adult days",owner.Animals.All(a=>a.data.ready));
            for(int day=0;day<3;day++)foreach(var i in NextDay())yield return i;Check("Uncollected products stay single ready state over3 days",owner.Animals.All(a=>a.data.ready&&a.data.productionProgress==0));
            game.weather.PreviewWeather(WeatherKind.Rain);var sheep=Animal("sheep");foreach(var i in Focus(sheep))yield return i;foreach(var i in Photo("BeforeShear"))yield return i;foreach(var i in Care(sheep))yield return i;Check("Sheep wool collected and switches sheared frames",Count("wool")==1&&sheep.data.shorn&&sheep.definition.Frames(sheep.data)==sheep.definition.sheared);foreach(var i in Photo("Sheared"))yield return i;game.weather.PreviewWeather(WeatherKind.Sunny);
            foreach(var a in owner.Animals.Where(a=>a!=sheep).ToArray()){foreach(var i in Care(a))yield return i;}Check("Egg/milk/goatmilk enter original inventory",Count("egg_brown")>0&&Count("cow_milk")>0&&Count("goat_milk")>0);
            foreach(var i in Sell("egg_brown","cow_milk","goat_milk","wool"))yield return i;
            for(int day=0;day<3;day++)foreach(var i in NextDay())yield return i;Check("Wool regrows after3 fed days",!sheep.data.shorn&&sheep.data.ready&&sheep.data.regrowDays==0);
            bag.Clear();for(int n=0;n<24;n++)bag.AddItem(game.Item("stone"),99);foreach(var i in Care(sheep))yield return i;Check("Full bag retains wool and unshorn appearance",sheep.data.ready&&!sheep.data.shorn);bag.Clear();foreach(var i in Care(sheep))yield return i;Check("Free slot permits one wool recovery",Count("wool")==1&&sheep.data.shorn);
            game.weather.PreviewWeather(WeatherKind.Rain);yield return 0;Check("Rain switches same animal IDs to own indoor region",owner.Animals.All(a=>a.data.roomId==owner.Building(a.data.buildingId).sceneId));foreach(var i in Door(1))yield return i;foreach(var i in Wait(.3f))yield return i;Check("Indoor Barn visible3 / Coop hidden1",owner.Animals.Count(a=>a.GetComponent<SpriteRenderer>().enabled)==3);foreach(var i in Photo("BarnAnimalsRain"))yield return i;
            foreach(var i in Tap(Key.F5))yield return i;Check("Rain indoor F5 writes actual current state",game.LastMessage=="Saved");foreach(var i in Load())yield return i;Check("Rain indoor F9 preserves sheared and region",Animal("sheep").data.shorn&&owner.Animals.All(a=>a.data.roomId==owner.Building(a.data.buildingId).sceneId));foreach(var i in Exit())yield return i;
            game.weather.PreviewWeather(WeatherKind.Snow);yield return 0;Check("Snow indoor ownership stable",owner.Animals.Select(a=>a.data.animalId).Distinct().Count()==4&&owner.Animals.All(a=>a.data.roomId!=""));game.weather.PreviewWeather(WeatherKind.Sunny);yield return 0;Check("Sunny returns same animals outdoors",owner.Animals.All(a=>a.data.roomId==""));
            game.wallet.RestoreCoins(10);var noFunds=game.wallet.Coins;Check("Insufficient gold does not purchase adult cow",!owner.Buy(owner.definitions[1])&&game.wallet.Coins==noFunds&&owner.Animals.Count==4);
            game.wallet.RestoreCoins(1000);if(game.interiors.CurrentRoom!=null)foreach(var i in Exit())yield return i;var market=UnityEngine.Object.FindObjectsByType<AnimalStation>(FindObjectsSortMode.None).First(s=>s.market);foreach(var i in Face(2,(Vector2)market.transform.position+Vector2.down*1.05f))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Real E animal market uses modal input",owner.IsOpen&&game.inventoryUI.IsWorldInputBlocked);foreach(var i in Click(owner.buyButtons[2]))yield return i;Check("Actual purchase new unique persistent ID",owner.Animals.Count==5&&owner.Animals.Select(a=>a.data.animalId).Distinct().Count()==5&&game.wallet.Coins==820);foreach(var i in Tap(Key.Escape))yield return i;int coins=game.wallet.Coins;Check("Full Barn rejects purchase without charge",!owner.Buy(owner.definitions[3])&&game.wallet.Coins==coins);
            foreach(string file in new[]{"Logs/Step15-SaveFixture/ApiSnapshot.json","Logs/Step19/WindowsFixture/save_01.json"})
            {var legacy=JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(Root,file)));var error=game.ValidateData(legacy);File.AppendAllText(Report,"Legacy validation reason="+(error??"none")+"\n");Check("Legacy no-animals v1 validates /"+file,error==null);File.WriteAllText(game.SavePath,JsonUtility.ToJson(legacy));foreach(var i in Load())yield return i;Check("Legacy stays empty, business preserved /"+file,owner.Animals.Count==0&&game.wallet.Coins==legacy.coins&&owner.Capture().nextAnimalId==1);foreach(var i in Load())yield return i;Check("Old repeated F9 never grants starter animals",owner.Animals.Count==0);}
            Check("Formal slot untouched",game.SavePath.Contains("Step20")&&!game.SavePath.Contains("LocalLow"));
        }
    }
}
