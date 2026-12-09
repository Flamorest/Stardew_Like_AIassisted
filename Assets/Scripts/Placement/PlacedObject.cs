using System.Linq;
using UnityEngine;
namespace FarmLab
{
    public sealed class PlacedObject : MonoBehaviour
    {
        public PlaceableDefinition definition;
        public string sceneId;
        public Vector3Int cell;
        public RectInt Cells=>new RectInt((Vector2Int)cell,definition.footprint);
        public StorageChest Chest=>GetComponent<StorageChest>();
        public void Bind(PlacementController owner)
        {
            if(TryGetComponent<ProcessingMachine>(out var machine))machine.Bind(owner.game);
            if(definition.storage){var chest=Chest;chest.chestId="placed_"+sceneId+"_"+cell.x+"_"+cell.y;chest.displayName=definition.item.displayName;chest.storageUI=owner.game.inventoryUI.storageUI;}
            if(definition.workbench){var station=GetComponent<CraftingStation>();station.inventory=owner.game.inventory;station.craftingUI=owner.game.inventoryUI.craftingUI;station.recipes=owner.workbench.recipes;station.Crafted+=owner.workbench.NotifyCrafted;}
        }
        public bool ChestEmpty=>!definition.storage||Enumerable.Range(0,24).All(i=>Chest.Slots.GetSlot(i).IsEmpty);
        public PlacedRecord Capture()
        {
            var record=new PlacedRecord{sceneId=sceneId,itemId=definition.item.id,cellX=cell.x,cellY=cell.y,layer=(int)definition.kind};
            if(definition.storage)record.chestItems=Enumerable.Range(0,24).Select(i=>{var s=Chest.Slots.GetSlot(i);return new SlotSave{itemId=s.IsEmpty?"":s.Item.id,count=s.Count};}).ToList();
            if(TryGetComponent<ProcessingMachine>(out var machine))machine.Capture(record);
            return record;
        }
    }
}
