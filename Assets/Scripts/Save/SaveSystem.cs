using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class SaveSystem : MonoBehaviour
    {
        public MineSave mine=new MineSave();
        public PlayerInventory inventory;
        public PlayerWallet wallet;
        public GameTime clock;
        public WeatherSystem weather;
        public SeasonalVisuals seasonal;
        public WeatherVFX weatherVFX;
        public FarmField farm;
        public StorageChest[] chests;
        public GatherableResource[] resources;
        public NpcScheduleMover[] npcs;
        public QuestJournal quests;
        public InteriorTransition interiors;
        public DayTransitionUI dayTransition;
        public PlayerToolController tools;
        public FishingController fishing;
        public PlacementController placement;
        public AnimalHusbandry husbandry;
        public InventoryUI inventoryUI;
        public WorldItemSpawner spawner;
        public ItemDefinition[] items;
        public SaveRoom[] rooms;
        public Behaviour[] blockedInputs;
        public Text feedback;
        [Min(1)] public float feedbackSeconds = 4;
        public bool IsRestoring { get; private set; }
        public bool IsBusy => IsRestoring || autoSavePending;
        public string LastMessage { get; private set; }
        bool autoSavePending;
        float feedbackUntil;
#if UNITY_EDITOR || FARM_LAB_SAVE_SMOKE
        // Automation sets a separate directory before input; never overwrites a user's real slot.
        public string TestDirectory { get; set; }
#endif
        public string SavePath
        {
            get
            {
#if UNITY_EDITOR || FARM_LAB_SAVE_SMOKE
                if (!string.IsNullOrEmpty(TestDirectory)) return Path.Combine(TestDirectory,"save_01.json");
#endif
                return Path.Combine(Application.persistentDataPath,"StardewVal_Like","save_01.json");
            }
        }
        void OnEnable() => interiors.originalSleep.Slept += AfterSleep;
        void OnDisable() => interiors.originalSleep.Slept -= AfterSleep;
        void Start() => Debug.Log("Save slot: "+SavePath,this);
        void Update()
        {
            var strip=feedback.transform.parent.gameObject;bool show=!inventoryUI.IsWorldInputBlocked;
            if(strip.activeSelf!=show)strip.SetActive(show);
            if(feedbackUntil>0 && Time.unscaledTime>=feedbackUntil){feedback.text="F5 SAVE  |  F9 LOAD";feedbackUntil=0;}
            var keys=Keyboard.current;if(keys==null)return;
            if(keys.f5Key.wasPressedThisFrame)Save();
            if(keys.f9Key.wasPressedThisFrame && !keys.leftShiftKey.isPressed && !keys.rightShiftKey.isPressed)Load();
        }
        void Message(string value)
        { LastMessage=value;feedback.text=value;feedbackUntil=Time.unscaledTime+feedbackSeconds; }
        bool Stable()
        {
            if(placement!=null)placement.Cancel();
            if(IsBusy || interiors.IsTransitioning || dayTransition.IsTransitioning || tools.IsActing || (fishing!=null && fishing.IsActive))
            {Message("Busy - finish the current action");return false;}return true;
        }
        void AfterSleep()
        { if(!autoSavePending && !IsRestoring)StartCoroutine(SaveAfterSleep()); }
        IEnumerator SaveAfterSleep()
        {
            autoSavePending=true;
            while(dayTransition.IsTransitioning || interiors.IsTransitioning || tools.IsActing)yield return null;
            autoSavePending=false;Save();
        }
        public ItemDefinition Item(string id) => Array.Find(items,i=>i.id==id);
        public CropDefinition Crop(string id) => Array.Find(farm.crops,c=>c.seedItem.id==id);
        SaveRoom Room(string id) => Array.Find(rooms,r=>r.id==id);
        public string RoomAt(Vector2 p) => Array.Find(rooms,r=>r.bounds.Contains(p))?.id ?? "";
        static List<SlotSave> CaptureSlots(InventorySlots slots)
        {
            var result=new List<SlotSave>();for(int i=0;i<InventorySlots.Capacity;i++)
            {var s=slots.GetSlot(i);result.Add(new SlotSave{itemId=s.IsEmpty?"":s.Item.id,count=s.Count});}return result;
        }
        InventorySlot[] ReadSlots(List<SlotSave> data) => data.Select(s=>s.count==0?default:new InventorySlot(Item(s.itemId),s.count)).ToArray();
        public SaveData Capture()
        {
            var body=inventory.GetComponent<Rigidbody2D>();var data=new SaveData {savedAt=DateTime.UtcNow.ToString("o"),playerPosition=body.position,
                playerFacing=interiors.player.Facing,selectedHotbar=inventory.SelectedHotbar,coins=wallet.Coins,
                time=new TimeSave{year=clock.Year,season=clock.Season,day=clock.Day,minute=clock.MinuteOfDay},weather=weather.CaptureState(),
                inventory=CaptureSlots(inventory.Slots),farm=farm.CaptureState(),quests=quests.CaptureState(),
                location=interiors.CaptureLocation(interiors.CurrentRoom==null?"":interiors.CurrentRoom.gameObject.scene.name)};
            foreach(var c in chests)data.chests.Add(new ChestSave{id=c.chestId,slots=CaptureSlots(c.Slots)});
            foreach(var r in resources)data.resources.Add(r.CaptureState());
            foreach(var w in spawner.itemParent.GetComponentsInChildren<WorldItem>())
                if(w.Count>0)data.drops.Add(new DropSave{itemId=w.Item.id,count=w.Count,position=w.transform.position,roomId=RoomAt(w.transform.position),ownerLocked=w.BlockedOwner==inventory});
            foreach(var m in npcs)
            {var n=new NpcSave{id=m.npc.profile.id,position=m.GetComponent<Rigidbody2D>().position,facing=m.Facing};m.npc.CaptureRelationship(n);data.npcs.Add(n);}
            if(placement!=null)data.placedRecords=placement.Capture();
            if(husbandry!=null){data.animals=husbandry.CaptureAnimals();data.husbandry=husbandry.Capture();}
            data.mine=JsonUtility.FromJson<MineSave>(JsonUtility.ToJson(mine));
            return data;
        }
        public bool Save()
        {
            if(!Stable())return false;
            var data=Capture();string error=ValidateData(data);if(error!=null){Message("Save failed: "+error);return false;}
            try
            {
                string path=SavePath;Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(data,true));
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
                Message("Saved");return true;
            }
            catch(IOException errorIO){Message("Save failed: "+errorIO.Message);return false;}
            catch(UnauthorizedAccessException errorAccess){Message("Save failed: "+errorAccess.Message);return false;}
        }
        public bool TryRead(out SaveData data,out string error)
        {
            data=null;error=null;
            try
            {
                if(!File.Exists(SavePath)){error="No save";return false;}
                if(new FileInfo(SavePath).Length>4*1024*1024){error="Save file is too large";return false;}
                data=JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));error=ValidateData(data);return error==null;
            }
            catch(IOException e){error=e.Message;return false;}
            catch(UnauthorizedAccessException e){error=e.Message;return false;}
            catch(ArgumentException e){error="Invalid JSON: "+e.Message;return false;}
        }
        public bool Load()
        {
            if(!Stable())return false;
            if(!TryRead(out var data,out string error)){Message(error=="No save"?error:"Load failed: "+error);return false;}
            StartCoroutine(Restore(data));return true;
        }
        IEnumerator Restore(SaveData data)
        {
            IsRestoring=true;quests.IsRestoring=true;bool previousPause=clock.IsPaused;clock.IsPaused=true;
            inventoryUI.SetOpen(false);inventoryUI.CancelSelection();tools.OnToolAnimationEnd();interiors.prompt.panel.SetActive(false);
            var before=blockedInputs.Select(b=>b.enabled).ToArray();foreach(var b in blockedInputs)b.enabled=false;
            var npcPause=npcs.Select(n=>n.IsSuspended).ToArray();foreach(var n in npcs)n.IsSuspended=true;
            interiors.player.SetActionLocked(true);bool complete=false;
            var restoredDrops=new List<WorldItem>();
            try
            {
                clock.RestoreState(data.time);weather.RestoreState(data.weather);
                wallet.RestoreCoins(data.coins);inventory.Slots.RestoreSlots(ReadSlots(data.inventory));inventory.RestoreSelectedHotbar(data.selectedHotbar);
                foreach(var c in data.chests)Array.Find(chests,x=>x.chestId==c.id).Slots.RestoreSlots(ReadSlots(c.slots));
                quests.RestoreState(data.quests);
                foreach(var n in data.npcs)Array.Find(npcs,m=>m.npc.profile.id==n.id).npc.RestoreRelationship(n);
                farm.RestoreState(data.farm,Crop);
                foreach(var state in data.resources)Array.Find(resources,r=>r.persistentId==state.id).RestoreState(state);
                foreach(var w in spawner.itemParent.GetComponentsInChildren<WorldItem>())
                {w.gameObject.SetActive(false);Destroy(w.gameObject);}
                if(placement!=null)placement.Clear();
                mine=data.mine;
                yield return interiors.RestoreLocation(string.IsNullOrEmpty(data.location.roomId)?null:Room(data.location.roomId),data.location,data.playerPosition,data.playerFacing);
                if(placement!=null)placement.Restore(data.placedRecords);
                if(husbandry!=null)husbandry.Restore(data);
                foreach(var w in data.drops)restoredDrops.Add(spawner.RestoreStack(Item(w.itemId),w.count,w.position,w.ownerLocked?inventory:null));
                seasonal.RefreshVisuals();weatherVFX.RefreshVisuals();
                // Resources and logical outdoor placements are complete before any resident replans.
                if(npcs.Length>0&&npcs[0].navigation!=null)npcs[0].navigation.RefreshAfterRestore();
                foreach(var n in data.npcs)Array.Find(npcs,m=>m.npc.profile.id==n.id).RestoreMotion(n);
                Physics2D.SyncTransforms();yield return new WaitForFixedUpdate(); // Ignore any synthetic area enter caused by teleporting to the saved location.
                clock.RefreshDisplay();inventory.Slots.NotifyChanged();foreach(var c in chests)c.Slots.NotifyChanged();
                wallet.NotifyRestored();foreach(var n in npcs)n.npc.NotifyRestored();quests.NotifyRestored();
                complete=true;
            }
            finally
            {
                foreach(var w in restoredDrops){w.enabled=true;w.pickupTrigger.enabled=true;}
                for(int i=0;i<blockedInputs.Length;i++)blockedInputs[i].enabled=before[i];
                for(int i=0;i<npcs.Length;i++)npcs[i].IsSuspended=npcPause[i];
                interiors.player.SetActionLocked(false);clock.IsPaused=previousPause;quests.IsRestoring=false;IsRestoring=false;
                Message(complete?"Loaded":"Load failed - see Console");
            }
        }
        static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        static bool Position(Vector2 p) => Finite(p.x) && Finite(p.y);
        static bool Facing(int f) => f>=0 && f<4;
        static bool Probability(float n) => Finite(n) && n>=0 && n<=1;
        static bool Exact<T>(List<T> rows,IEnumerable<string> ids,Func<T,string> id) where T:class => rows!=null && rows.All(x=>x!=null) && rows.Select(id).OrderBy(x=>x).SequenceEqual(ids.OrderBy(x=>x));
        public bool SlotsValid(List<SlotSave> rows) => rows!=null && rows.Count==24 && rows.All(s=>s!=null &&
            (s.count==0?string.IsNullOrEmpty(s.itemId):Item(s.itemId)!=null && s.count>0 && s.count<=Item(s.itemId).maxStack));
        public string ValidateData(SaveData d)
        {
            if(d==null)return "Missing snapshot";
            if(d.mine==null)d.mine=new MineSave();
            if(!d.mine.active&&d.mine.seed==0&&d.mine.floor==0&&d.mine.hp==0)d.mine=new MineSave();
            if(d.mine.changes==null)d.mine.changes=new List<MineChange>();
            if(d.mine.width<44||d.mine.width>48||d.mine.height<28||d.mine.height>32)return "Invalid mine dimensions";
            if(d.mine.changes.Any(c=>c==null))return "Missing mine change";
            foreach(var group in d.mine.changes.GroupBy(c=>c.floor)){if(group.Key<1||group.Key>5)return "Invalid mine floor";var layout=new MineGenerator(d.mine.seed,group.Key,d.mine.width,d.mine.height);if(group.Any(c=>!layout.spawns.Any(s=>s.Id(layout.width)==c.id&&s.enemy==c.enemy)))return "Unknown mine entity";}
            if(d.mine.active&&!new MineGenerator(d.mine.seed,d.mine.floor,d.mine.width,d.mine.height).Walk(new Vector2Int(Mathf.FloorToInt(d.playerPosition.x-512),Mathf.FloorToInt(d.playerPosition.y))))return "Invalid mine player cell";
            if(d.mine.active!=(d.location!=null&&d.location.roomId=="Mine_Interior")||d.mine.floor<1||d.mine.floor>5||d.mine.hp<1||d.mine.hp>100||d.mine.changes.Count>2048||d.mine.changes.Any(c=>c==null||c.floor<1||c.floor>5||c.id<0||c.id>=d.mine.width*d.mine.height||c.hp<0||c.hp>100)||d.mine.changes.Select(c=>(c.floor,c.id,c.enemy)).Distinct().Count()!=d.mine.changes.Count)return "Invalid mine state";if(d.version!=1)return "Unsupported save version "+d.version;
            var t=d.time;var w=d.weather;var f=d.farm;var l=d.location;var outdoors=new Rect(0,0,96,80);
            if(t==null || w==null || f==null || l==null)return "Missing state group";
            if(t.year<1 || t.day<1 || t.day>clock.daysPerSeason || (int)t.season<0 || (int)t.season>3 || t.minute<clock.wakeMinuteOfDay || t.minute>=clock.endMinuteOfDay || t.minute%10!=0)return "Invalid calendar";
            if(w.year!=t.year || w.season!=t.season || w.day!=t.day || (int)w.kind<0 || (int)w.kind>2 || !Probability(w.springRain) || !Probability(w.summerRain) || !Probability(w.fallRain) || !Probability(w.winterSnow))return "Invalid weather cache";
            if(!Position(d.playerPosition) || !Facing(d.playerFacing) || d.selectedHotbar<0 || d.selectedHotbar>7 || d.coins<0 || !SlotsValid(d.inventory))return "Invalid player/inventory";
            if(!Exact(d.chests,chests.Select(c=>c.chestId),c=>c.id) || d.chests.Any(c=>!SlotsValid(c.slots)))return "Unknown chest or invalid slots";
            if(f.settledYear!=t.year || f.settledSeason!=t.season || f.settledDay!=t.day || f.cells==null || f.cells.Count!=farm.width*farm.height || f.cells.Any(c=>c==null) || f.cells.Select(c=>(c.x,c.y)).Distinct().Count()!=f.cells.Count)return "Invalid farm/date";
            foreach(var c in f.cells)
            {
                if(!farm.Contains(new Vector3Int(c.x,c.y)) || c.watered && !c.tilled || !string.IsNullOrEmpty(c.cropId) && !c.tilled)return "Invalid farm cell";
                var crop=string.IsNullOrEmpty(c.cropId)?null:Crop(c.cropId);
                if(!string.IsNullOrEmpty(c.cropId) && crop==null)return "Unknown crop ID";
                if(c.growthDays<0 || c.regrowProgress<0 || crop!=null && (c.growthDays>crop.matureDays || c.regrowProgress>crop.regrowDays || c.regrowing && crop.regrowDays==0))return "Invalid crop progress";
            }
            if(!Exact(d.resources,resources.Select(r=>r.persistentId),r=>r.id))return "Unknown resource ID";
            foreach(var state in d.resources)
            {
                var r=Array.Find(resources,x=>x.persistentId==state.id);
                if((int)state.stage<0 || (int)state.stage>2 || (state.stage==ResourceStage.Removed?state.hp!=0:state.hp<1 || state.hp>(state.stage==ResourceStage.Stump?r.stumpHits:r.maxHits)) || state.stage==ResourceStage.Stump && r.stumpSprite==null)return "Invalid resource HP/stage";
            }
            if(d.drops==null || d.drops.Count>4096 || d.drops.Any(a=>a==null || Item(a.itemId)==null || a.count<1 || a.count>Item(a.itemId).maxStack || !Position(a.position) || RoomAt(a.position)!=(a.roomId??"") || string.IsNullOrEmpty(a.roomId) && !outdoors.Contains(a.position)))return "Invalid drop/item/room ID";
            if(!Exact(d.npcs,npcs.Select(n=>n.npc.profile.id),n=>n.id) || d.npcs.Any(n=>!Position(n.position) || !outdoors.Contains(n.position) || !Facing(n.facing) || n.friendship<0 || n.friendship>100 || n.giftedToday && (n.giftYear!=t.year || n.giftSeason!=t.season || n.giftDay!=t.day)))return "Invalid NPC/gift date";
            if(!Exact(d.quests,quests.definitions.Select(q=>q.id),q=>q.id) || d.quests.Any(q=>(int)q.state<0 || (int)q.state>2))return "Unknown quest ID/state";
            if(!Position(l.returnPosition) || !outdoors.Contains(l.returnPosition) || !Facing(l.returnFacing))return "Invalid return location";
            if(string.IsNullOrEmpty(l.roomId))
            {if(!string.IsNullOrEmpty(l.doorId) || !outdoors.Contains(d.playerPosition))return "Invalid outdoor location";}
            else
            {var room=Room(l.roomId);if(room==null || l.doorId!=room.doorId || !room.bounds.Contains(d.playerPosition) || !Application.CanStreamedLevelBeLoaded(room.scenePath))return "Unknown room/door ID or position";}
            if(d.placedRecords==null)d.placedRecords=new List<PlacedRecord>();
            if(placement!=null){var error=placement.ValidateRecords(d.placedRecords,ProcessingRecipe.AbsoluteMinute(t.year,t.season,t.day,t.minute,clock.daysPerSeason));if(error!=null)return error;}
            if(husbandry!=null){var error=husbandry.Validate(d);if(error!=null)return error;}
            return null;
        }
    }
}
