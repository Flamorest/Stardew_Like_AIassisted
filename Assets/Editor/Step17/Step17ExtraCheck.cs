using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step17ExtraCheck
    {
        static FishingController f=>game.fishing;static PlayerInventory bag=>game.inventory;static InventoryUI ui=>game.inventoryUI;
        static int Count(ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==item).Sum(i=>bag.GetSlot(i).Count);
        static int World(ItemDefinition item)=>game.spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==item).Sum(w=>w.Count);
        public static void Run()=>Start("Extra");
        static IEnumerable<int> Loaded(){while(game.IsRestoring)yield return 0;yield return 0;}
        static void Shore(){ui.SetOpen(false);At(new Vector2(78.5f,14.5f));game.interiors.player.SetFacing(0);bag.SelectHotbar(Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==game.Item("fishing_rod")));}
        static IEnumerable<int> Cast(){Shore();yield return 0;foreach(var i in PressWorld())yield return i;if(!f.IsActive)throw new Exception("Extra fixture cast failed");}
        static IEnumerable<int> Bite(){float end=Time.time+10;while(f.State!=FishingState.BiteWindow){if(Time.time>end)throw new Exception("Bite wait failed");yield return 0;}foreach(var i in Tap(Key.Space))yield return i;}
        public static IEnumerator Exercise()
        {
            Step16Capture.Size(640,360);game.clock.IsPaused=true;foreach(var n in game.npcs)n.IsSuspended=true;
            File.Copy("Logs/Step17-FishingFixture/save_01.json",game.SavePath,true);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            var fish=f.fishes[0].item;bag.AddItem(fish,6);int index=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).Item==fish);bag.SelectHotbar(index);At(new Vector2(40.5f,62.5f));yield return 0;
            int amount=Count(fish),outside=World(fish);foreach(var i in Tap(Key.G))yield return i;Check("Real G drops exactly1 fish",Count(fish)==amount-1&&World(fish)==outside+1);
            Keys(Key.LeftShift,Key.G);yield return 0;Keys();yield return 0;Check("Real ShiftG drops remaining fish without instant owner pickup",Count(fish)==0&&World(fish)==outside+amount);
            Keys(Key.D);foreach(var i in Wait(.55f))yield return i;Keys(Key.A);foreach(var i in Wait(.55f))yield return i;Keys();foreach(var i in Wait(.2f))yield return i;Check("Actual leave/return picks all fish back once",Count(fish)==amount&&World(fish)==outside);
            foreach(var chest in game.chests)
            {
                At((Vector2)chest.transform.position+Vector2.down*1.1f);game.interiors.player.SetFacing(2);yield return 0;foreach(var i in Tap(Key.E))yield return i;Check("Real E opens original chest "+chest.chestId,ui.storageUI.IsOpen&&ui.storageUI.Current==chest);
                index=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==fish);int prior=Count(fish);foreach(var i in ClickSlot(ui.bagSlots[index],true))yield return i;
                int slot=Enumerable.Range(0,24).First(i=>chest.Slots.GetSlot(i).Item==fish);Check("Real Shift transfer stores fish "+chest.chestId,Count(fish)==0&&chest.Slots.GetSlot(slot).Count==prior);
                foreach(var i in ClickSlot(ui.storageUI.chestSlots[slot],true))yield return i;Check("Real Shift withdraw preserves fish count "+chest.chestId,Count(fish)==prior&&chest.Slots.GetSlot(slot).IsEmpty);foreach(var i in Tap(Key.Escape))yield return i;
            }
            // Each new definition is sold by the unchanged transaction implementation; one natural UI sale exists above.
            foreach(var def in f.fishes)
            {
                bag.AddItem(def.item,1);int before=Count(def.item),coins=game.wallet.Coins;var station=game.interiors.originalShop;int price=station.catalog.entries.Single(e=>e.item==def.item).sellPrice;
                Check("All9 fish legal sale / exact delta "+def.item.id,station.Sell(def.item,1)&&Count(def.item)==before-1&&game.wallet.Coins==coins+price);
            }
            Check("Rod remains non-sale tool",!game.interiors.originalShop.Sell(game.Item("fishing_rod"),1));
            Shore();float storageRange=ui.storageUI.closeDistance,craftRange=ui.craftingUI.closeDistance,talkRange=ui.dialogueUI.closeDistance;ui.storageUI.closeDistance=ui.craftingUI.closeDistance=ui.dialogueUI.closeDistance=150;
            foreach(string modal in new[]{"bag","chest","craft","shop","talk","journal"})
            {
                ui.SetOpen(false);
                if(modal=="bag")ui.SetOpen(true);else if(modal=="chest")ui.storageUI.Open(game.chests[0]);else if(modal=="craft")ui.craftingUI.Open(UnityEngine.Object.FindFirstObjectByType<CraftingStation>());else if(modal=="shop")ui.shopUI.Open(game.interiors.originalShop,bag.transform);else if(modal=="talk")ui.dialogueUI.Open(game.npcs[0].npc);else ui.questUI.Open();
                yield return 0;foreach(var i in PressWorld())yield return i;Check("Actual world click cannot cast through valid-water modal "+modal,ui.IsWorldInputBlocked&&!f.IsActive);
                foreach(var i in Tap(Key.G))yield return i;Check("Rod cannot drop through modal "+modal,Count(game.Item("fishing_rod"))==1);
            }
            ui.SetOpen(false);ui.storageUI.closeDistance=storageRange;ui.craftingUI.closeDistance=craftRange;ui.dialogueUI.closeDistance=talkRange;
            f.biteDelay=new Vector2(.12f,.12f);
            foreach(var i in Cast())yield return i;Keys(Key.LeftShift,Key.G);yield return 0;Keys();yield return 0;Check("ShiftG blocked during active fishing",Count(game.Item("fishing_rod"))==1&&f.IsActive);foreach(var i in Tap(Key.Escape))yield return i;
            foreach(var i in Cast())yield return i;foreach(var i in Bite())yield return i;int catches=f.CatchCount;Keys(Key.Space);float deadline=Time.time+35;while(f.State==FishingState.Minigame&&Time.time<deadline)yield return 0;Keys();
            Check("Actual always-held input breaks line with reason/no reward",f.State==FishingState.Failed&&f.LastResult.StartsWith("Line broke")&&f.CatchCount==catches);foreach(var i in Photo("Failure-LineBreak"))yield return i;foreach(var i in Wait(.5f))yield return i;
            foreach(var i in Cast())yield return i;foreach(var i in Bite())yield return i;Keys();deadline=Time.time+35;while(f.State==FishingState.Minigame&&Time.time<deadline)yield return 0;
            Check("Actual released input lets fish escape without reward",f.State==FishingState.Failed&&f.LastResult.StartsWith("Fish escaped")&&f.CatchCount==catches);foreach(var i in Photo("Failure-Escaped"))yield return i;foreach(var i in Wait(.5f))yield return i;
            Shore();Keys(Key.S);foreach(var i in Wait(1))yield return i;Keys();yield return 0;Check("Real walking is blocked at water collision",f.water.RegionAt(f.water.grid.WorldToCell(bag.transform.position))==FishingRegion.None);
            Shore();var wall=new GameObject("Step17_TemporaryObstacle",typeof(BoxCollider2D));wall.transform.position=new Vector2(78.5f,13.5f);wall.GetComponent<BoxCollider2D>().size=Vector2.one*.5f;Physics2D.SyncTransforms();
            Check("Solid obstruction blocks front-water cast",!f.water.TryLanding(bag.transform.position,Vector2.down,bag.GetComponent<Collider2D>(),out _,out _));UnityEngine.Object.Destroy(wall);yield return 0;
            bool surf=false,board=false;
            foreach(var p in f.water.details.cellBounds.allPositionsWithin){var tile=f.water.details.GetTile(p);if(tile==f.water.surf)surf|=f.water.RegionAt(p)==FishingRegion.None;if(tile==f.water.board)board|=f.water.RegionAt(p)==FishingRegion.None;}
            Check("Original surf and dock tiles are not landing water",surf&&board);
            foreach(var i in Cast())yield return i;var time=game.Capture().time;time.minute=1550;game.clock.RestoreState(time);game.clock.IsPaused=false;game.clock.AdvanceTime(game.clock.secondsPerTick+.1f);yield return 0;
            Check("02:00 rollover cancels fish/UI/lock exactly once",!f.IsActive&&!f.ui.IsOpen&&!game.interiors.player.ActionLocked&&game.clock.MinuteOfDay==360);while(game.dayTransition.IsTransitioning)yield return 0;game.clock.IsPaused=true;
            foreach(var i in Cast())yield return i;game.interiors.originalSleep.Interact(game.interiors.prompt);yield return 0;Check("Forced original sleep cancels fish and keeps original fade",!f.IsActive&&game.dayTransition.IsTransitioning);while(game.dayTransition.IsTransitioning||game.IsBusy)yield return 0;Check("Bed autosave completes after cancellation with validv1",game.LastMessage=="Saved"&&game.TryRead(out var data,out _)&&data.version==1);
        }
    }
}
