using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
namespace FarmLab
{
    [DefaultExecutionOrder(-30)]
    public sealed class PlacementController : MonoBehaviour
    {
        public SaveSystem game;
        public Grid outdoorGrid;
        public Tilemap ground,paths,details;
        public PlaceableDefinition[] definitions;
        public PlacementZone[] zones;
        public CraftingStation workbench;
        public Transform placedRoot;
        public SpriteRenderer ghost;
        public LineRenderer footprint;
        public Text help;
        [Min(1)] public float reach=5;
        public bool IsBuilding {get;private set;}
        public string LastMessage {get;private set;}
        public string SceneId=>game.interiors.CurrentRoom==null?"":game.interiors.CurrentRoom.gameObject.scene.name;
        public Grid CurrentGrid=>game.interiors.CurrentRoom==null?outdoorGrid:game.interiors.CurrentRoom.GetComponentInChildren<Grid>();
        public IReadOnlyList<PlacedObject> Objects=>placed;
        public event Action ObstaclesChanged;
        bool restoring;
        void ObstacleChanged(PlacedObject instance){if(!restoring&&string.IsNullOrEmpty(instance.sceneId)&&instance.definition.kind==PlacementKind.SolidPrefab)ObstaclesChanged?.Invoke();}
        readonly List<PlacedObject> placed=new List<PlacedObject>();
        readonly Dictionary<(string,Vector3Int),PlacedObject> occupied=new Dictionary<(string,Vector3Int),PlacedObject>();
        readonly List<RaycastResult> uiHits=new List<RaycastResult>();
        PlacementZone Zone(string id)=>Array.Find(zones,z=>z.sceneId==id);
        public PlaceableDefinition Definition(string id)=>Array.Find(definitions,d=>d.item.id==id);
        public Vector3 World(string id,Vector3Int cell)=>outdoorGrid.GetCellCenterWorld(cell+(Vector3Int)Zone(id).origin);
        bool Busy=>game.inventoryUI.IsWorldInputBlocked||game.tools.IsActing||game.IsBusy||game.interiors.IsTransitioning||game.dayTransition.IsTransitioning||game.interiors.player.ActionLocked;
        public bool SetBuilding(bool open)
        {
            if(open&&(Busy||Zone(SceneId)==null)){LastMessage="Build only at the farm or farmhouse";return false;}
            IsBuilding=open;if(!open){ghost.enabled=footprint.enabled=false;help.transform.parent.gameObject.SetActive(false);}return true;
        }
        public void Cancel()=>SetBuilding(false);
        void OnEnable()=>game.clock.DayChanged+=Cancel;
        void OnDisable(){game.clock.DayChanged-=Cancel;IsBuilding=false;if(help!=null)Cancel();} // Canvas may already be gone during scene shutdown.
        void Update()
        {
            var keys=Keyboard.current;var mouse=Mouse.current;
            if(IsBuilding&&(Busy||keys!=null&&(keys.iKey.wasPressedThisFrame||keys.tabKey.wasPressedThisFrame||keys.jKey.wasPressedThisFrame||keys.eKey.wasPressedThisFrame)))Cancel();
            if(keys!=null&&keys.bKey.wasPressedThisFrame)SetBuilding(!IsBuilding);
            if(!IsBuilding||mouse==null)return;
            if(mouse.rightButton.wasPressedThisFrame||keys!=null&&keys.escapeKey.wasPressedThisFrame){Cancel();return;}
            uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=mouse.position.ReadValue()},uiHits);
            if(uiHits.Count>0||!game.interiors.cameraFollow.GetComponent<Camera>().pixelRect.Contains(mouse.position.ReadValue())){ghost.enabled=footprint.enabled=false;return;}
            var point=game.interiors.cameraFollow.GetComponent<Camera>().ScreenToWorldPoint(mouse.position.ReadValue());point.z=0;var cell=CurrentGrid.WorldToCell(point);
            var selected=game.inventory.GetSlot(game.inventory.SelectedHotbar).Item;var def=Array.Find(definitions,d=>d.item==selected);
            bool remove=keys!=null&&(keys.leftShiftKey.isPressed||keys.rightShiftKey.isPressed);
            var existing=At(SceneId,cell);string reason="Select a placeable (1-8), or Shift-click to remove";
            bool legal=remove?existing!=null&&existing.ChestEmpty&&(!existing.TryGetComponent<ProcessingMachine>(out var previewMachine)||previewMachine.State==ProcessingState.Idle)&&existing.definition.removable: def!=null&&CanPlace(def,SceneId,cell,out reason);
            var shown=remove?existing?.definition:def;var anchor=remove&&existing!=null?existing.cell:cell;
            ghost.enabled=shown!=null;footprint.enabled=true;
            var size=shown==null?Vector2Int.one:shown.footprint;var corner=CurrentGrid.CellToWorld(anchor);var color=legal?new Color(.35f,1,.5f,.65f):new Color(1,.25f,.2f,.65f);
            footprint.SetPositions(new[]{corner,corner+Vector3.right*size.x,corner+new Vector3(size.x,size.y),corner+Vector3.up*size.y});footprint.startColor=footprint.endColor=color;
            if(shown!=null){ghost.sprite=shown.item.icon;ghost.color=color;ghost.transform.position=corner+new Vector3(size.x*.5f,shown.kind==PlacementKind.GroundTile?size.y*.5f:.1f);ghost.transform.localScale=Vector3.one*shown.visualScale;}
            help.transform.parent.gameObject.SetActive(true);help.text="B BUILD | Click place | Shift-click remove\nRight/Esc exit | "+(remove?(existing==null?"No player object":!existing.ChestEmpty?"Empty chest first":existing.TryGetComponent<ProcessingMachine>(out var helpMachine)&&helpMachine.State!=ProcessingState.Idle?"Collect product before removal":"Recover"):legal?selected.displayName:reason);
            if(mouse.leftButton.wasPressedThisFrame){if(remove)Remove(SceneId,cell);else if(def!=null)TryPlace(def,SceneId,cell);}
        }
        string BoundsError(PlaceableDefinition def,PlacementZone zone,Vector3Int cell)
        {
            if(zone==null||zone.sceneType!=def.allowedScene)return "Not allowed in this scene";
            if(!zone.bounds.Contains((Vector2Int)cell))return "Outside build area";
            foreach(var p in new RectInt((Vector2Int)cell,def.footprint).allPositionsWithin)
                if(!zone.bounds.Contains(p)||zone.protectedCells.Any(rect=>rect.Contains(p)))return "Protected corridor or outside build area";
            return null;
        }
        public bool CanPlace(PlaceableDefinition def,string sceneId,Vector3Int cell,out string reason)
        {
            var zone=Zone(sceneId);reason=BoundsError(def,zone,cell);if(reason!=null)return false;
            if(sceneId!=SceneId){reason="Visit this scene first";return false;}
            if(Vector2.Distance(game.inventory.transform.position,World(sceneId,cell))>reach){reason="Move closer";return false;}
            foreach(var p in new RectInt((Vector2Int)cell,def.footprint).allPositionsWithin)
            {
                var c=(Vector3Int)p;
                if(occupied.ContainsKey((sceneId,c))){reason="Already occupied";return false;}
                if(zone.sceneType==PlacementScene.Farm)
                {
                    if(!ground.HasTile(c)||paths.HasTile(c)||details.HasTile(c)){reason="Water, fixed paving or detail";return false;}
                    if(game.farm.TryGetCell(c,out var farmCell)&&farmCell.tilled){reason="Farm soil is protected";return false;}
                }
                else if(!game.interiors.CurrentRoom.transform.Find("Grid/Floor").GetComponent<Tilemap>().HasTile(c)){reason="No room floor";return false;}
                foreach(var hit in Physics2D.OverlapBoxAll(World(sceneId,c),new Vector2(.94f,.94f),0))
                    if(!hit.isTrigger||hit.GetComponent<IInteractable>()!=null){reason="Actor, furniture, resource or doorway";return false;}
            }
            reason="Ready";return true;
        }
        public PlacedObject At(string sceneId,Vector3Int cell)=>occupied.TryGetValue((sceneId,cell),out var value)?value:null;
        public bool TryPlace(PlaceableDefinition def,string sceneId,Vector3Int cell)
        {
            if(Busy){LastMessage="Busy";return false;}
            if(!CanPlace(def,sceneId,cell,out var reason)){LastMessage=reason;return false;}
            if(!game.inventory.TryRemoveItem(def.item,1)){LastMessage="No item in bag";return false;}
            Spawn(def,sceneId,cell);LastMessage="Placed "+def.item.displayName;return true;
        }
        PlacedObject Spawn(PlaceableDefinition def,string sceneId,Vector3Int cell)
        {
            var instance=def.kind==PlacementKind.SolidPrefab?Instantiate(def.prefab,placedRoot):new GameObject("Placed_"+def.item.id).AddComponent<PlacedObject>();
            instance.gameObject.SetActive(false);instance.transform.SetParent(placedRoot,false);instance.definition=def;instance.sceneId=sceneId;instance.cell=cell;
            instance.transform.position=World(sceneId,cell)+new Vector3((def.footprint.x-1)*.5f,-.4f);instance.Bind(this);
            int i=0;foreach(var p in instance.Cells.allPositionsWithin){var c=(Vector3Int)p;occupied.Add((sceneId,c),instance);if(def.kind==PlacementKind.GroundTile)Zone(sceneId).overlay.SetTile(c,def.groundTiles[i++]);}
            placed.Add(instance);instance.gameObject.SetActive(true);Physics2D.SyncTransforms();ObstacleChanged(instance);return instance;
        }
        void Erase(PlacedObject instance)
        {
            foreach(var p in instance.Cells.allPositionsWithin){var cell=(Vector3Int)p;occupied.Remove((instance.sceneId,cell));if(instance.definition.kind==PlacementKind.GroundTile)Zone(instance.sceneId).overlay.SetTile(cell,null);}
            placed.Remove(instance);instance.gameObject.SetActive(false);ObstacleChanged(instance);Destroy(instance.gameObject);
        }
        public bool Remove(string sceneId,Vector3Int cell)
        {
            var instance=At(sceneId,cell);
            if(Busy||sceneId!=SceneId||instance==null||!instance.definition.removable||Vector2.Distance(game.inventory.transform.position,World(sceneId,cell))>reach){LastMessage="Cannot remove here";return false;}
            if(!instance.ChestEmpty){LastMessage="Empty chest first";help.text=LastMessage;return false;}
            if(instance.TryGetComponent<ProcessingMachine>(out var machine)&&machine.State!=ProcessingState.Idle){LastMessage="Collect product before removal";help.text=LastMessage;return false;}
            var item=instance.definition.item;Erase(instance);int remaining=game.inventory.AddItem(item,1);if(remaining>0)game.spawner.Spawn(item,remaining,game.inventory.transform.position);
            LastMessage="Recovered "+item.displayName;return true;
        }
        public List<PlacedRecord> Capture()=>placed.Select(p=>p.Capture()).ToList();
        public void Clear(){Cancel();bool previous=restoring;restoring=true;foreach(var p in placed.ToArray())Erase(p);restoring=previous;if(!restoring)ObstaclesChanged?.Invoke();}
        public void Restore(List<PlacedRecord> records)
        {
            restoring=true;Clear();foreach(var r in records){var p=Spawn(Definition(r.itemId),r.sceneId,new Vector3Int(r.cellX,r.cellY));if(p.TryGetComponent<ProcessingMachine>(out var machine))machine.Restore(r);if(p.definition.storage)p.Chest.Slots.RestoreSlots(r.chestItems.Select(s=>s.count==0?default:new InventorySlot(game.Item(s.itemId),s.count)).ToArray());}restoring=false;ObstaclesChanged?.Invoke();
        }
        public string ValidateRecords(List<PlacedRecord> records,long gameMinute=long.MaxValue)
        {
            if(records.Count>512)return "Too many placements";var cells=new HashSet<(string,Vector2Int)>();
            foreach(var r in records)
            {
                if(r==null)return "Missing placed record";if(r.sceneId==null)r.sceneId="";var def=Definition(r.itemId);var zone=Zone(r.sceneId);
                if(def==null||r.layer!=(int)def.kind||BoundsError(def,zone,new Vector3Int(r.cellX,r.cellY))!=null)return "Unknown placement or footprint";
                foreach(var cell in new RectInt(new Vector2Int(r.cellX,r.cellY),def.footprint).allPositionsWithin)if(!cells.Add((zone.sceneId,cell)))return "Overlapping placements";
                var machine=def.prefab==null?null:def.prefab.GetComponent<ProcessingMachine>();
                if(machine!=null){var error=machine.Validate(r,gameMinute);if(error!=null)return error;}else if(!string.IsNullOrEmpty(r.processingRecipe)||r.processingStart!=0)return "Processing data on non machine";
                if(def.storage&&!game.SlotsValid(r.chestItems))return "Invalid placed chest slots";
                if(!def.storage&&r.chestItems!=null&&r.chestItems.Count>0)return "Unexpected chest data";
            }
            return null;
        }
    }
}
