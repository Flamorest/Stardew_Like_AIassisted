using System;
using System.Collections.Generic;
using UnityEngine;

namespace FarmLab
{
    [Serializable] public sealed class SaveData
    {
        public MineSave mine;
        public int version = 1;
        public string savedAt;
        public Vector2 playerPosition;
        public int playerFacing, selectedHotbar, coins;
        public TimeSave time;
        public WeatherSave weather;
        public List<SlotSave> inventory = new List<SlotSave>();
        public List<ChestSave> chests = new List<ChestSave>();
        public FarmSave farm;
        public List<ResourceSave> resources = new List<ResourceSave>();
        public List<DropSave> drops = new List<DropSave>();
        public List<NpcSave> npcs = new List<NpcSave>();
        public List<QuestSave> quests = new List<QuestSave>();
        public LocationSave location;
        public List<PlacedRecord> placedRecords=new List<PlacedRecord>();
        public List<AnimalSave> animals;
        public HusbandrySave husbandry;
    }
    [Serializable] public sealed class AnimalSave
    {
        public int animalId,variantId,ageDays,productionProgress,regrowDays;
        public string speciesId,buildingId,roomId,productId;
        public Vector2 position;
        public bool isAdult,fedToday,pettedToday,ready,shorn;
    }
    [Serializable] public sealed class HusbandrySave
    {public int nextAnimalId,coopHay,barnHay,year,day;public Season season;}
    [Serializable] public sealed class PlacedRecord
    {
        public string sceneId,itemId;
        public int cellX,cellY,layer;
        public List<SlotSave> chestItems;
        public string processingRecipe;
        public long processingStart;
    }
    [Serializable] public sealed class TimeSave { public int year, day, minute; public Season season; }
    [Serializable] public sealed class WeatherSave
    {
        public int seed, year, day; public Season season; public WeatherKind kind;
        public float springRain, summerRain, fallRain, winterSnow;
    }
    [Serializable] public sealed class SlotSave { public string itemId; public int count; }
    [Serializable] public sealed class ChestSave { public string id; public List<SlotSave> slots; }
    [Serializable] public sealed class FarmSave
    {
        public int settledYear, settledDay; public Season settledSeason;
        public List<FarmCellSave> cells = new List<FarmCellSave>();
    }
    [Serializable] public sealed class FarmCellSave
    {
        public int x, y, growthDays, regrowProgress; public bool tilled, watered, regrowing; public string cropId;
    }
    [Serializable] public sealed class ResourceSave { public string id; public int hp; public ResourceStage stage; }
    [Serializable] public sealed class DropSave { public string itemId, roomId; public int count; public Vector2 position; public bool ownerLocked; }
    [Serializable] public sealed class NpcSave
    {
        public string id; public Vector2 position; public int facing, friendship, giftYear, giftDay; public Season giftSeason; public bool giftedToday;
    }
    [Serializable] public sealed class QuestSave { public string id; public QuestState state; public bool visited; }
    [Serializable] public sealed class LocationSave { public string roomId, doorId; public Vector2 returnPosition; public int returnFacing; }
    [Serializable] public sealed class SaveRoom { public string id, scenePath, doorId; public Rect bounds; }
}
