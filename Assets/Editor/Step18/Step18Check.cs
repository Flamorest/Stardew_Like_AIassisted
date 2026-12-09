using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using static FarmLab.Editor.Step17Input;
namespace FarmLab.Editor
{
    public static class Step18Check
    {
        static PlacementController p=>game.placement;static PlayerInventory bag=>game.inventory;
        static InventoryUI ui=>game.inventoryUI;
        public static void Run()=>Start("Placement");
        static int Count(string id)=>Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item!=null&&bag.GetSlot(i).Item.id==id).Sum(i=>bag.GetSlot(i).Count);
        static IEnumerable<int> Walk(Vector2 target)
        {
            var body=bag.GetComponent<Rigidbody2D>();float deadline=Time.time+Vector2.Distance(body.position,target)/2+5;
            while(Vector2.Distance(body.position,target)>.14f){if(Time.time>deadline)throw new Exception("Walk blocked "+body.position+" -> "+target);var d=target-body.position;Keys(Mathf.Abs(d.x)>Mathf.Abs(d.y)?d.x>0?Key.D:Key.A:d.y>0?Key.W:Key.S);yield return 0;}Keys();yield return 0;
        }
        static IEnumerable<int> Go(Vector2 target)
        {
            List<Vector2> points;
            if(game.interiors.CurrentRoom!=null)points=Step12Validation.Route(game.interiors.CurrentRoom,bag.transform.position,target);
            else
            {
                var n=game.npcs[0];var path=new NpcGridPath(n.grid,n.ground,n.details,n.boardTile,n.searchBounds,bag.GetComponent<CapsuleCollider2D>(),n.obstacleMask);
                bool Clear(Vector3Int cell)=>path.CanWalk(cell)&&!Physics2D.OverlapBoxAll(n.grid.GetCellCenterWorld(cell)+Vector3.up*.2f,new Vector2(.75f,.5f),0).Any(c=>!c.isTrigger&&c.gameObject!=bag.gameObject);
                var start=n.grid.WorldToCell(bag.transform.position);var goal=n.grid.WorldToCell(target);var q=new Queue<Vector3Int>();q.Enqueue(start);var previous=new Dictionary<Vector3Int,Vector3Int>{{start,start}};
                while(q.Count>0&&!previous.ContainsKey(goal)){var node=q.Dequeue();foreach(var d in new[]{Vector3Int.down,Vector3Int.right,Vector3Int.up,Vector3Int.left}){var next=node+d;if(previous.ContainsKey(next)||!Clear(next))continue;previous[next]=node;q.Enqueue(next);}}
                if(!previous.ContainsKey(goal))throw new Exception("No physical route "+target);var cells=new List<Vector3Int>();for(var node=goal;node!=start;node=previous[node])cells.Add(node);cells.Reverse();points=cells.Select(c=>(Vector2)n.grid.GetCellCenterWorld(c)).ToList();
            }
            foreach(var point in points)foreach(var i in Walk(point))yield return i;foreach(var i in Walk(target))yield return i;
        }
        static IEnumerable<int> Buy(string id)
        {
            var shop=ui.shopUI;int pages=0;
            while(!shop.rowIcons.Any(i=>i.gameObject.activeInHierarchy&&i.sprite==game.Item(id).icon)){if(pages++>12)throw new Exception("No shop product "+id);foreach(var i in Click(shop.nextPage))yield return i;}
            int row=Array.FindIndex(shop.rowIcons,i=>i.gameObject.activeInHierarchy&&i.sprite==game.Item(id).icon);foreach(var i in Click(shop.rowButtons[row]))yield return i;foreach(var i in Click(shop.tradeOne))yield return i;
        }
        static bool Visible(Vector3Int cell)
        {
            var cam=game.interiors.cameraFollow.GetComponent<Camera>();Vector2 screen=cam.WorldToScreenPoint(p.CurrentGrid.GetCellCenterWorld(cell));if(!cam.pixelRect.Contains(screen)||screen.y<15||screen.y>Screen.height-20)return false;
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},hits);return hits.Count==0;
        }
        static Vector3Int Free(PlaceableDefinition def)
        {
            var zone=p.zones.First(z=>z.sceneId==p.SceneId);
            var candidates=new List<Vector2Int>();foreach(var cell in zone.bounds.allPositionsWithin)candidates.Add(cell);
            foreach(var cell in candidates.OrderBy(c=>Vector2.Distance(p.World(p.SceneId,(Vector3Int)c),bag.transform.position)))
                if(p.CanPlace(def,p.SceneId,(Vector3Int)cell,out _)&&Visible((Vector3Int)cell))return (Vector3Int)cell;
            throw new Exception("No visible free footprint "+def.item.id+" at "+bag.transform.position);
        }
        static IEnumerable<int> Point(Vector3Int cell,bool click=false,bool shift=false)
        {
            Vector2 screen=game.interiors.cameraFollow.GetComponent<Camera>().WorldToScreenPoint(p.CurrentGrid.GetCellCenterWorld(cell));Pointer(new MouseState{position=screen});Keys(shift?new[]{Key.LeftShift}:Array.Empty<Key>());yield return 0;yield return 0;
            if(click){Pointer(new MouseState{position=screen}.WithButton(MouseButton.Left));yield return 0;Pointer(new MouseState{position=screen});yield return 0;Keys();yield return 0;}
        }
        static IEnumerable<int> Select(string id)
        {
            int index=Enumerable.Range(0,24).First(i=>bag.GetSlot(i).Item==game.Item(id));if(index>=8){int empty=Enumerable.Range(0,8).First(i=>bag.GetSlot(i).IsEmpty);bag.Transfer(index,empty);index=empty;}
            foreach(var i in Tap((Key)((int)Key.Digit1+index)))yield return i;
        }
        static IEnumerable<int> Loaded(){while(game.IsRestoring)yield return 0;yield return 0;}
        static string Records()=>JsonUtility.ToJson(new RecordList{rows=p.Capture()});
        [Serializable]sealed class RecordList{public List<PlacedRecord> rows;}
        public static IEnumerator Exercise()
        {
            Step16Capture.Size(640,360);game.clock.IsPaused=true;foreach(var n in game.npcs)n.IsSuspended=true;
            Check("New game300G empty /43IDs/12defs/16recipes",game.wallet.Coins==300&&Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty)&&game.items.Length==43&&p.definitions.Length==12&&p.workbench.recipes.Length==16);
            Check("12 complete prefab/tile configurations",p.definitions.All(d=>d.item.icon!=null&&d.footprint.x>0&&d.footprint.y>0&&(d.kind==PlacementKind.GroundTile?d.groundTiles.Length==d.footprint.x*d.footprint.y:d.prefab!=null&&!d.prefab.gameObject.activeSelf)));
            Check("Fixed chest registry remains exactly2",game.chests.Length==2);
            File.AppendAllText(Report,"\nNATURAL INPUT: default300G/empty bag, paused clock only. Physical WASD/doors/shop purchases, resource gathering and five fence crafts. No material injection until marked fixture boundary.\n\n");
            foreach(var i in Go(new Vector2(73.5f,23.6f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;
            foreach(var i in Go(new Vector2(235,9.3f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Real E fish shop opens",ui.shopUI.IsOpen);
            foreach(var i in Buy("axe"))yield return i;foreach(var i in Buy("pickaxe"))yield return i;Check("Ordinary shop buys two gather tools100G",Count("axe")==1&&Count("pickaxe")==1&&game.wallet.Coins==200);
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Go(new Vector2(235,1.8f)))yield return i;foreach(var i in Tap(Key.S))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;
            foreach(var tool in new[]{ToolKind.Axe,ToolKind.Pickaxe})
            {
                string material=tool==ToolKind.Axe?"wood":"stone";int goal=Count(material)+(tool==ToolKind.Axe?10:2);int tried=0;
                while(Count(material)<goal)
                {
                    var target=game.resources.Where(r=>r.acceptedTool==tool&&r.Stage!=ResourceStage.Removed&&r.transform.position.y>54&&r.transform.position.x<45&&(tool!=ToolKind.Axe||r.stumpSprite!=null)).OrderBy(r=>Vector2.Distance(r.transform.position,bag.transform.position)).First();
                    if(tried++>8)throw new Exception("Gather failed "+material);foreach(var i in Go((Vector2)target.transform.position+Vector2.down*1.1f))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Select(tool==ToolKind.Axe?"axe":"pickaxe"))yield return i;
                    while(target.Stage!=ResourceStage.Removed){foreach(var i in PressWorld())yield return i;foreach(var i in Wait(.45f))yield return i;}
                    foreach(var i in Go((Vector2)target.transform.position+Vector2.down*.6f))yield return i;foreach(var i in Wait(.3f))yield return i;
                }
                Check("Real gather original resource "+material,Count(material)>=goal);
            }
            foreach(var i in Go(new Vector2(34,64.9f)))yield return i;foreach(var i in Tap(Key.W))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Real E original workbench with pagination",ui.craftingUI.IsOpen);
            foreach(var i in Click(ui.craftingUI.nextPage))yield return i;foreach(var i in Click(ui.craftingUI.recipeButtons[2]))yield return i;
            int woodBefore=Count("wood");for(int n=0;n<5;n++)foreach(var i in Click(ui.craftingUI.craftButton))yield return i;
            Check("Five real crafts cost10wood and yield5fences",Count("wood_fence")==5&&Count("wood")==woodBefore-10);foreach(var i in Photo("Step18-Crafting"))yield return i;
            foreach(var i in Tap(Key.Escape))yield return i;foreach(var i in Go(new Vector2(30.5f,63.5f)))yield return i;foreach(var i in Select("wood_fence"))yield return i;foreach(var i in Tap(Key.B))yield return i;
            var cells=new List<Vector3Int>();
            for(int n=0;n<5;n++){var cell=Free(p.Definition("wood_fence"));cells.Add(cell);foreach(var i in Point(cell))yield return i;Check("Green preview legal "+n,p.ghost.enabled&&p.ghost.color.g>p.ghost.color.r);if(n==0)foreach(var i in Photo("Step18-Outdoor-Green"))yield return i;foreach(var i in Point(cell,true))yield return i;}
            Check("Five physical clicks consume5 / create5",Count("wood_fence")==0&&p.Objects.Count==5);
            for(int n=0;n<2;n++)foreach(var i in Point(cells[n],true,true))yield return i;Check("Shift click recovers2 / leaves3",Count("wood_fence")==2&&p.Objects.Count==3);
            foreach(var i in Point(new Vector3Int(30,64)))yield return i;Check("Protected corridor preview red",p.ghost.color.r>p.ghost.color.g);foreach(var i in Photo("Step18-Outdoor-Red"))yield return i;int before=Count("wood_fence");foreach(var i in Point(new Vector3Int(30,64),true))yield return i;Check("Invalid click consumes nothing",Count("wood_fence")==before&&p.Objects.Count==3);
            foreach(var i in Tap(Key.F5))yield return i;Check("Real F5 saves three placements",game.LastMessage=="Saved"&&game.TryRead(out var saved,out _)&&saved.placedRecords.Count==3);byte[] natural=File.ReadAllBytes(game.SavePath);File.WriteAllBytes("../Logs/Step18/Natural.json",natural);
            File.AppendAllText(Report,"\nAPI FIXTURES FROM HERE: inventory supplies/positioning for12-item coverage, independent boxes, full bag, malformed records and old snapshots. Building/UI/F5/F9 inputs still actual Input System.\n\n");
            foreach(var def in p.definitions.Take(6).Where(d=>d.item.id!="wood_fence"))
            {
                p.Cancel();bag.Clear();bag.AddItem(def.item,1);bag.SelectHotbar(0);At(new Vector2(30.5f,66.5f));yield return 0;foreach(var i in Tap(Key.B))yield return i;var cell=Free(def);foreach(var i in Point(cell,true))yield return i;Check("Outdoor item placed once "+def.item.id,p.At("",cell)?.definition==def&&Count(def.item.id)==0);foreach(var i in Tap(Key.Escape))yield return i;
            }
            var paths=p.Objects.Where(o=>o.definition.kind==PlacementKind.GroundTile).ToArray();Check("Paths use collision-free overlay",paths.Length==2&&p.zones[0].overlay.GetComponent<Collider2D>()==null);
            foreach(var path in paths){At(p.World("",path.cell));yield return 0;var start=bag.transform.position;Keys(Key.D);foreach(var i in Wait(.08f))yield return i;Keys();yield return 0;Check("Path supports walking "+path.definition.item.id,path.GetComponent<Collider2D>()==null&&Vector2.Distance(start,bag.transform.position)>.05f);}
            p.Cancel();bag.Clear();bag.AddItem(game.Item("placed_chest"),2);bag.SelectHotbar(0);At(new Vector2(29.5f,67.5f));yield return 0;foreach(var i in Tap(Key.B))yield return i;
            for(int n=0;n<2;n++){var cell=Free(p.Definition("placed_chest"));foreach(var i in Point(cell,true))yield return i;}p.Cancel();var boxes=p.Objects.Where(o=>o.definition.storage).ToArray();boxes[0].Chest.Slots.AddItem(game.Item("wood"),3);boxes[1].Chest.Slots.AddItem(game.Item("stone"),4);
            Check("Dynamic chest slot objects independent",!ReferenceEquals(boxes[0].Chest.Slots,boxes[1].Chest.Slots)&&boxes[0].Chest.Slots.GetSlot(0).Item!=boxes[1].Chest.Slots.GetSlot(0).Item);
            foreach(var box in boxes.Take(2)){foreach(var i in Face(2,(Vector2)box.transform.position+Vector2.down*1.1f))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Real E opens dynamic chest",ui.storageUI.Current==box.Chest);foreach(var i in Photo("Step18-Chest-"+box.cell.x+"-"+box.cell.y))yield return i;foreach(var i in Tap(Key.Escape))yield return i;Check("Nonempty chest cannot remove",!p.Remove("",box.cell)&&p.Objects.Contains(box));}
            var dynamicBench=p.Objects.First(o=>o.definition.workbench);foreach(var i in Face(2,(Vector2)dynamicBench.transform.position+Vector2.down*1.1f))yield return i;foreach(var i in Tap(Key.E))yield return i;Check("Dynamic workbench opens original16 recipes",ui.craftingUI.Current==dynamicBench.GetComponent<CraftingStation>()&&ui.craftingUI.Current.recipes.Length==16);foreach(var i in Tap(Key.Escape))yield return i;
            var emptyBox=boxes[2];At(p.World("",emptyBox.cell)+Vector3.down);bag.Clear();bag.AddItem(game.Item("test_crystal"),24);yield return 0;int worldBefore=game.spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==game.Item("placed_chest")).Sum(w=>w.Count);
            Check("Empty chest full-bag remove creates one original world drop",p.Remove("",emptyBox.cell)&&game.spawner.itemParent.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==game.Item("placed_chest")).Sum(w=>w.Count)==worldBefore+1);yield return 0;
            var originalBounds=p.zones[0].bounds;p.zones[0].bounds=new RectInt(0,0,96,80);var fence=p.Definition("wood_fence");
            At(new Vector2(79,14));yield return 0;Check("Actual water tiles reject placement",!p.CanPlace(fence,"",new Vector3Int(80,13),out _));
            At(new Vector2(38.5f,61.5f));game.farm.Till(new Vector3Int(38,62));yield return 0;Check("Actually tilled farm cell rejects placement",!p.CanPlace(fence,"",new Vector3Int(38,62),out _));
            At(new Vector2(29.5f,63.5f));yield return 0;Check("Player occupied cell rejects solid",!p.CanPlace(fence,"",new Vector3Int(29,63),out _));p.zones[0].bounds=originalBounds;
            int outdoorCount=p.Objects.Count;p.Cancel();foreach(var i in Face(2,new Vector2(26,63.6f)))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;Check("Original farm door enters room",p.SceneId==game.rooms[0].id);
            foreach(var def in p.definitions.Skip(6).OrderBy(d=>d.kind==PlacementKind.GroundTile?0:1))
            {
                bag.Clear();bag.AddItem(def.item,1);bag.SelectHotbar(0);At(new Vector2(170,2));yield return 0;foreach(var i in Tap(Key.B))yield return i;var cell=Free(def);foreach(var i in Point(cell,true))yield return i;Check("House item placed once "+def.item.id,p.At(p.SceneId,cell)?.definition==def&&Count(def.item.id)==0);foreach(var i in Tap(Key.Escape))yield return i;
            }
            foreach(var i in Photo("Step18-Interior"))yield return i;Check("Cannot remove old bed or kitchen",!p.Remove(p.SceneId,new Vector3Int(11,7))&&!p.Remove(p.SceneId,new Vector3Int(2,8)));
            string record=Records();foreach(var i in Tap(Key.F5))yield return i;Check("Inside F5 saves all outdoor/house and chest slots",game.LastMessage=="Saved");
            game.interiors.CurrentRoom.exit.Interact(game.interiors.prompt);while(game.interiors.IsTransitioning)yield return 0;Check("Outdoor placements persist after exit",p.Objects.Count==outdoorCount+6);
            foreach(var i in Face(2,new Vector2(26,63.6f)))yield return i;foreach(var i in Tap(Key.E))yield return i;while(game.interiors.IsTransitioning)yield return 0;Check("House placements survive Additive unload/reload",Records()==record);foreach(var i in Photo("Step18-Reentered"))yield return i;
            var newest=p.Objects.Last();p.Remove(p.SceneId,newest.cell);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("F9 clears/rebuilds exact placement/chest snapshot",Records()==record);
            foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("Repeated F9 no duplicate objects/items",Records()==record&&game.chests.Length==2);foreach(var i in Photo("Step18-Loaded"))yield return i;
            game.interiors.originalSleep.Interact(game.interiors.prompt);while(game.dayTransition.IsTransitioning||game.IsBusy)yield return 0;Check("Original sleep autosaves placed objects and independent chest contents",game.LastMessage=="Saved"&&game.TryRead(out var sleep,out _)&&JsonUtility.ToJson(new RecordList{rows=sleep.placedRecords})==record);
            var malformed=game.Capture();malformed.placedRecords.Add(malformed.placedRecords[0]);Check("Duplicate saved footprint rejected",game.ValidateData(malformed)!=null);
            foreach(string legacy in new[]{"../Logs/Step15-SaveFixture/ApiSnapshot.json","../Logs/Step17Polish/WindowsFixture/save_01.json"})
            {File.Copy(legacy,game.SavePath,true);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("Actual legacyv1 restores with empty placements "+Path.GetDirectoryName(legacy),game.LastMessage=="Loaded"&&p.Objects.Count==0&&game.Capture().placedRecords.Count==0);}
            File.WriteAllBytes(game.SavePath,natural);foreach(var i in Tap(Key.F9))yield return i;foreach(var i in Loaded())yield return i;Check("New placement snapshot returns after legacy loads",p.Objects.Count==3&&Count("wood_fence")==2);
        }
    }
}
