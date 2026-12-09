using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step18Boundary
    {
        static PlacementController p=>game.placement;static PlayerInventory bag=>game.inventory;static InventoryUI ui=>game.inventoryUI;
        public static void Run()=>Start("PlacementBoundary");
        static IEnumerable<int> Loaded(){while(game.IsRestoring)yield return 0;yield return 0;}
        static string Fingerprint(SaveData data){var d=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));d.savedAt="";foreach(var n in d.npcs){n.position=Vector2.zero;n.facing=0;}return JsonUtility.ToJson(d);}
        static Vector3Int Free(PlaceableDefinition def){foreach(var cell in p.zones[0].bounds.allPositionsWithin)if(p.CanPlace(def,"",(Vector3Int)cell,out _))return (Vector3Int)cell;throw new Exception("No fixture cell");}
        public static IEnumerator Exercise()
        {
            Step16Capture.Size(640,360);game.clock.IsPaused=true;foreach(var n in game.npcs)n.IsSuspended=true;
            File.Copy("../Logs/Step18/Natural.json",game.SavePath,true);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;
            var solid=p.Objects[0];At((Vector2)solid.transform.position+Vector2.down*1.1f);yield return 0;Keys(Key.W);foreach(var i in Wait(.8f))yield return i;Keys();yield return 0;
            Check("Actual walking collides with placed fence",bag.transform.position.y<solid.transform.position.y&&bag.GetComponent<Collider2D>().IsTouching(solid.GetComponent<Collider2D>()));
            At(new Vector2(30.5f,66.5f));bag.AddItem(game.Item("wood_fence"),20);yield return 0;var fence=p.Definition("wood_fence");var cell=Free(fence);
            foreach(var modal in new[]{"bag","chest","craft","shop","talk","journal"})
            {
                p.SetBuilding(true);float oldCraft=ui.craftingUI.closeDistance,oldChest=ui.storageUI.closeDistance,oldTalk=ui.dialogueUI.closeDistance;ui.craftingUI.closeDistance=ui.storageUI.closeDistance=ui.dialogueUI.closeDistance=200;
                if(modal=="bag")ui.SetOpen(true);if(modal=="chest")ui.storageUI.Open(game.chests[0]);if(modal=="craft")ui.craftingUI.Open(p.workbench);if(modal=="shop")ui.shopUI.Open(game.interiors.originalShop,bag.transform);if(modal=="talk")ui.dialogueUI.Open(game.npcs[0].npc);if(modal=="journal")ui.questUI.Open();yield return 0;
                int count=p.Objects.Count;Check("Modal immediately cancels construction /"+modal,!p.IsBuilding&&!p.ghost.enabled);foreach(var i in PressWorld())yield return i;Check("Modal click cannot place /"+modal,p.Objects.Count==count&&!p.TryPlace(fence,"",cell));foreach(var i in Tap(Key.Escape))yield return i;ui.SetOpen(false);ui.craftingUI.closeDistance=oldCraft;ui.storageUI.closeDistance=oldChest;ui.dialogueUI.closeDistance=oldTalk;
            }
            bag.AddItem(game.Item("placed_chest"),1);var chestDef=p.Definition("placed_chest");var chestCell=Free(chestDef);Check("Dynamic chest fixture placed",p.TryPlace(chestDef,"",chestCell));var chest=p.At("",chestCell);
            foreach(var i in Face(2,(Vector2)chest.transform.position+Vector2.down*1.1f))yield return i;foreach(var i in Tap(Key.E))yield return i;bag.AddItem(game.Item("wood"),3);int wood=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==game.Item("wood"));int amount=bag.GetSlot(wood).Count;
            foreach(var i in ClickSlot(ui.bagSlots[wood],true))yield return i;Check("Actual Shift click stores into placed chest",ui.storageUI.Current==chest.Chest&&chest.Chest.Slots.GetSlot(0).Item==game.Item("wood")&&chest.Chest.Slots.GetSlot(0).Count==amount);
            foreach(var i in ClickSlot(ui.storageUI.chestSlots[0],true))yield return i;Check("Actual Shift click withdraws from placed chest",chest.ChestEmpty&&Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==game.Item("wood")).Sum(i=>bag.GetSlot(i).Count)==amount);foreach(var i in Tap(Key.Escape))yield return i;p.Remove("",chestCell);
            At(new Vector2(30.5f,66.5f));bag.AddItem(game.Item("placed_workbench"),1);var benchDef=p.Definition("placed_workbench");var benchCell=Free(benchDef);p.TryPlace(benchDef,"",benchCell);var bench=p.At("",benchCell);foreach(var i in Face(2,(Vector2)bench.transform.position+Vector2.down*1.1f))yield return i;foreach(var i in Tap(Key.E))yield return i;
            int plank=Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==game.Item("plank")).Sum(i=>bag.GetSlot(i).Count),notifications=0;Action crafted=()=>notifications++;p.workbench.Crafted+=crafted;foreach(var i in Click(ui.craftingUI.craftButton))yield return i;p.workbench.Crafted-=crafted;
            Check("Actual craft at placed bench uses original transaction/audio event",Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==game.Item("plank")).Sum(i=>bag.GetSlot(i).Count)==plank+1&&notifications==1);foreach(var i in Tap(Key.Escape))yield return i;p.Remove("",benchCell);At(new Vector2(30.5f,66.5f));yield return 0;
            foreach(string id in new[]{"stone_path","wood_path"})
            {
                var def=p.Definition(id);var target=Free(def);var originalTile=p.ground.GetTile(target);bag.AddItem(def.item,1);
                Check("Ground overlay leaves original terrain /"+id,p.TryPlace(def,"",target)&&p.zones[0].overlay.HasTile(target)&&p.ground.GetTile(target)==originalTile);
                Check("Ground removal restores exact original appearance /"+id,p.Remove("",target)&&!p.zones[0].overlay.HasTile(target)&&p.ground.GetTile(target)==originalTile);
            }
            foreach(var i in Tap(Key.B))yield return i;Check("Actual B toggles on",p.IsBuilding);Pointer(new MouseState{position=new Vector2(10,200)}.WithButton(MouseButton.Right));yield return 0;Pointer(new MouseState());yield return 0;Check("Actual RMB cancels world preview",!p.IsBuilding&&!p.ghost.enabled);
            foreach(var i in Tap(Key.B))yield return i;foreach(var i in Tap(Key.Escape))yield return i;Check("Actual Esc cancels preview",!p.IsBuilding);
            var invalid=game.Capture();invalid.placedRecords.Add(new PlacedRecord{sceneId="",itemId="wood_fence",cellX=int.MaxValue,cellY=63,layer=1});Check("Extreme saved coordinates rejected before enumeration",game.ValidateData(invalid)!=null);
            var record=game.Capture();int original=p.Objects.Count;bag.AddItem(game.Item("flower_pot"),1);var pot=p.Definition("flower_pot");cell=Free(pot);Check("API extra object after snapshot",p.TryPlace(pot,"",cell)&&p.Objects.Count==original+1);
            File.WriteAllText(game.SavePath,JsonUtility.ToJson(record,true));foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("F9 removes post-snapshot addition without refund",p.Objects.Count==original&&game.Capture().inventory.All(s=>s.itemId!="flower_pot"));
            var overlap=game.Capture();var first=overlap.placedRecords[0];overlap.placedRecords.Add(new PlacedRecord{sceneId=first.sceneId,itemId="placed_workbench",cellX=first.cellX,cellY=first.cellY,layer=1});Check("Multi-cell partial overlap rejected",game.ValidateData(overlap)!=null);
            bag.Clear();bag.AddItem(game.Item("watering_can"),1);bag.SelectHotbar(0);foreach(var i in Face(2,new Vector2(42.5f,65.5f)))yield return i;foreach(var i in PressWorld())yield return i;foreach(var i in Tap(Key.B))yield return i;Check("B cannot interrupt0.8s watering",!p.IsBuilding&&game.tools.IsActing);foreach(var i in Wait(.9f))yield return i;Check("Polished watering releases normally",!game.tools.IsActing&&!game.interiors.player.ActionLocked);
            bag.Clear();bag.AddItem(game.Item("fishing_rod"),1);bag.SelectHotbar(0);foreach(var i in Face(0,new Vector2(78.5f,14.5f)))yield return i;foreach(var i in PressWorld())yield return i;Check("Original fishing starts outside construction",game.fishing.IsActive);foreach(var i in Tap(Key.B))yield return i;Check("B cannot interrupt fishing",!p.IsBuilding&&game.fishing.IsActive);foreach(var i in Tap(Key.F5))yield return i;Check("Fishing F5 still Busy",game.LastMessage.StartsWith("Busy"));foreach(var i in Tap(Key.Escape))yield return i;
            foreach(var room in game.rooms)
            {
                var door=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).First(d=>!d.isExit&&d.scenePath==room.scenePath);door.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
                bool allowed=p.SetBuilding(true);Check("Scene build permission /"+room.id,allowed==(room==game.rooms[0]));p.Cancel();game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;
            }
            foreach(string legacy in new[]{"../Logs/Step15-SaveFixture/ApiSnapshot.json","../Logs/Step17Polish/WindowsFixture/save_01.json"})
            {
                var old=JsonUtility.FromJson<SaveData>(File.ReadAllText(legacy));Check("Legacy validation /"+legacy,game.ValidateData(old)==null);File.Copy(legacy,game.SavePath,true);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("Legacy complete business state exact /"+legacy,Fingerprint(game.Capture())==Fingerprint(old));
            }
        }
    }
}
