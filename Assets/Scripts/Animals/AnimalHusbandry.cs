using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
namespace FarmLab
{
    public sealed class AnimalHusbandry:MonoBehaviour
    {
        public SaveSystem game;
        public AnimalDefinition[] definitions;
        public AnimalBuilding[] buildings;
        public FarmAnimal prefab;
        public Transform animalRoot;
        public ItemDefinition hayItem;
        public GameObject panel;
        public Text title;
        public Button[] buyButtons;
        public Text[] buyLabels;
        public Button feedButton,closeButton;
        public IReadOnlyList<FarmAnimal> Animals=>animals;
        public bool IsOpen=>panel.activeSelf;
        public bool Resting=>game.clock.Hour<6||game.clock.Hour>=20||game.weather.CurrentWeather!=WeatherKind.Sunny;
        public int NavigationVersion=>game.npcs[0].navigation.ObstacleVersion;
        readonly List<FarmAnimal> animals=new List<FarmAnimal>();
        readonly Dictionary<(string,string),HashSet<Vector3Int>> navigation=new Dictionary<(string,string),HashSet<Vector3Int>>();
        int cacheVersion=-1,nextId=1,settledYear,settledDay;Season settledSeason;
        bool initialized;AnimalStation station;
        public AnimalBuilding Building(string id)=>Array.Find(buildings,b=>b.id==id);
        public AnimalDefinition Definition(string id)=>Array.Find(definitions,d=>d.speciesId==id);
        public bool Visible(string room)=>room==(game.interiors.CurrentRoom==null?"":game.interiors.CurrentRoom.gameObject.scene.name);
        void OnEnable(){game.clock.DayChanged+=SettleDay;game.clock.HourChanged+=Locations;game.weather.WeatherChanged+=Locations;game.interiors.RoomChanged+=Views;}
        void OnDisable(){game.clock.DayChanged-=SettleDay;game.clock.HourChanged-=Locations;game.weather.WeatherChanged-=Locations;game.interiors.RoomChanged-=Views;}
        void Start()
        {
            for(int i=0;i<buyButtons.Length;i++){int index=i;buyButtons[i].onClick.AddListener(()=>Buy(definitions[index]));}feedButton.onClick.AddListener(()=>Deposit());closeButton.onClick.AddListener(Close);
            SetDate();foreach(var d in definitions)Spawn(new AnimalSave{animalId=nextId++,speciesId=d.speciesId,buildingId=d.buildingId,ageDays=0,isAdult=d.growDays==0,roomId=Resting?Building(d.buildingId).sceneId:""},true);
            initialized=true;Views();
        }
        void Update()
        {
            if(initialized&&!game.IsRestoring&&cacheVersion!=NavigationVersion){cacheVersion=NavigationVersion;navigation.Clear();Locations();}
            if(IsOpen&&(station==null||game.IsRestoring||game.interiors.IsTransitioning||game.dayTransition.IsTransitioning||Vector2.Distance(station.transform.position,game.inventory.transform.position)>3.5f))Close();
        }
        void SetDate(){settledYear=game.clock.Year;settledSeason=game.clock.Season;settledDay=game.clock.Day;}
        public void SettleDay()
        {
            if(!initialized||game.IsRestoring||settledYear==game.clock.Year&&settledSeason==game.clock.Season&&settledDay==game.clock.Day)return;
            foreach(var a in animals)
            {
                var s=a.data;var def=a.definition;bool adult=def.IsAdult(s.ageDays);
                if(s.fedToday)
                {
                    s.ageDays++;s.isAdult=def.IsAdult(s.ageDays);
                    if(adult&&!s.ready)
                    {
                        if(s.shorn){if(++s.regrowDays>=def.productionDays){s.shorn=false;s.regrowDays=0;s.ready=true;}}
                        else if(s.speciesId=="sheep"||++s.productionProgress>=def.productionDays){s.ready=true;s.productionProgress=0;}
                        if(s.ready)s.productId=def.product.id;
                    }
                }
                s.fedToday=s.pettedToday=false;a.RefreshBody();
            }
            SetDate();AllocateFood();Locations();RefreshPanel();
        }
        void AllocateFood()
        {
            foreach(var a in animals.OrderBy(a=>a.data.animalId))
            {var b=Building(a.data.buildingId);if(a.data.fedToday||b.hay==0)continue;b.hay--;a.data.fedToday=true;a.Eating();}
        }
        public bool Buy(AnimalDefinition def)
        {
            var b=Building(def.buildingId);
            if(!Resting&&Walkable(b.id,"").Count==0){game.interiors.prompt.Show("Animals","No clear outdoor stand cell");return false;}
            if(animals.Count(a=>a.data.buildingId==b.id)>=b.capacity){game.interiors.prompt.Show("Animals","Building full");return false;}
            if(!game.wallet.TryChangeCoins(-def.buyPrice)){game.interiors.prompt.Show("Animals","Not enough gold");return false;}
            Spawn(new AnimalSave{animalId=nextId++,speciesId=def.speciesId,buildingId=b.id,roomId=Resting?b.sceneId:"",isAdult=def.growDays==0},true);AllocateFood();RefreshAnimals();RefreshPanel();return true;
        }
        FarmAnimal Spawn(AnimalSave state,bool fresh)
        {
            state=JsonUtility.FromJson<AnimalSave>(JsonUtility.ToJson(state));
            var a=Instantiate(prefab,animalRoot);a.owner=this;a.definition=Definition(state.speciesId);a.data=state;a.gameObject.SetActive(true);a.RefreshBody();
            if(fresh)
            {
                var area=Building(state.buildingId).Area(state.roomId);int index=animals.Count(n=>n.data.buildingId==state.buildingId);var cells=new List<Vector3Int>();foreach(var p in area.allPositionsWithin)if(!string.IsNullOrEmpty(state.roomId)||Walkable(a).Contains((Vector3Int)p))cells.Add((Vector3Int)p);
                state.position=game.farm.grid.GetCellCenterWorld(cells[index%cells.Count]);
            }
            a.SetPosition(state.position);animals.Add(a);return a;
        }
        void Locations()
        {
            if(!initialized||game.IsRestoring||settledYear!=game.clock.Year||settledSeason!=game.clock.Season||settledDay!=game.clock.Day)return;
            bool changed=false;
            foreach(var a in animals)
            {
                var b=Building(a.data.buildingId);string room=Resting?b.sceneId:"";if(a.data.roomId==room)continue;
                var area=b.Area(room);int index=animals.Where(n=>n.data.buildingId==b.id).OrderBy(n=>n.data.animalId).ToList().IndexOf(a);var cells=new List<Vector3Int>();foreach(var p in area.allPositionsWithin)if(room!=""||Walkable(b.id,room).Contains((Vector3Int)p))cells.Add((Vector3Int)p);if(cells.Count==0)continue;
                a.data.roomId=room;a.SetPosition(game.farm.grid.GetCellCenterWorld(cells[index%cells.Count]));changed=true;
            }
            if(changed)Views();
        }
        void RefreshAnimals(){navigation.Clear();foreach(var a in animals)a.RefreshVisibility();}
        void Views(){if(!initialized||game.IsRestoring)return;RefreshAnimals();Close();}
        public void Open(AnimalStation point)
        {game.inventoryUI.SetOpen(false);station=point;panel.SetActive(true);RefreshPanel();}
        public void Close(){if(panel!=null)panel.SetActive(false);station=null;}
        void RefreshPanel()
        {
            if(!IsOpen||station==null)return;var b=Building(station.buildingId);title.text=(station.market?"ANIMAL MARKET":b.id.ToUpper()+" FEEDER")+" | "+game.wallet.Coins+"G\nCoop "+animals.Count(a=>a.data.buildingId=="coop")+"/"+buildings[0].capacity+" Hay "+buildings[0].hay+" | Barn "+animals.Count(a=>a.data.buildingId=="barn")+"/"+buildings[1].capacity+" Hay "+buildings[1].hay;
            for(int i=0;i<buyButtons.Length;i++){var d=definitions[i];buyButtons[i].gameObject.SetActive(station.market);buyLabels[i].text="BUY "+(d.growDays==0?"adult ":"young ")+d.displayName+"  "+d.buyPrice+"G";buyButtons[i].interactable=game.wallet.Coins>=d.buyPrice&&animals.Count(a=>a.data.buildingId==d.buildingId)<Building(d.buildingId).capacity;}
            feedButton.gameObject.SetActive(!station.market);feedButton.interactable=b.hay<999;
        }
        public bool Deposit()
        {
            if(station==null)return false;var b=Building(station.buildingId);
            if(b.hay>=999){game.interiors.prompt.Show("Feeder","Hay store full");return false;}
            if(!game.inventory.TryRemoveItem(hayItem,1)){game.interiors.prompt.Show("Feeder","Buy or carry Hay first");return false;}
            b.hay++;AllocateFood();RefreshPanel();return true;
        }
        public void Interact(FarmAnimal a,InteractionUI ui)
        {
            if(!Visible(a.data.roomId)||game.IsRestoring)return;var s=a.data;s.pettedToday=true;
            string result="Cared for today";
            if(s.ready)
            {
                var trial=game.inventory.Slots.Clone();
                if(trial.AddItem(a.definition.product,1)==0)
                {
                    game.inventory.Slots.CopyFrom(trial,()=>{s.ready=false;s.productId="";s.productionProgress=0;if(s.speciesId=="sheep"){s.shorn=true;s.regrowDays=0;}});
                    game.inventory.NotifyPickup();result="Collected "+a.definition.product.displayName;
                }
                else result="Bag full; product kept";
            }
            ui.Show(a.definition.displayName,$"{(s.isAdult?"Adult":"Young")} | age {s.ageDays} | {(s.fedToday?"Fed":"Needs hay")} | Cared today\n{result} | {(s.ready?"Product ready":"No product ready")}");
        }
        HashSet<Vector3Int> Walkable(FarmAnimal a)
            =>Walkable(a.data.buildingId,a.data.roomId);
        HashSet<Vector3Int> Walkable(string buildingId,string roomId)
        {
            if(cacheVersion!=NavigationVersion){cacheVersion=NavigationVersion;navigation.Clear();}
            var key=(buildingId,roomId);if(navigation.TryGetValue(key,out var cells))return cells;
            cells=new HashSet<Vector3Int>();var area=Building(key.Item1).Area(key.Item2);var grid=game.farm.grid;
            Tilemap floor=string.IsNullOrEmpty(key.Item2)?game.placement.ground:game.interiors.CurrentRoom.transform.Find("Grid/Floor").GetComponent<Tilemap>();
            foreach(var c in area.allPositionsWithin)
            {
                var world=grid.GetCellCenterWorld((Vector3Int)c);bool land=true;
                foreach(var delta in new[]{new Vector3(-.65f,0),new Vector3(.65f,0),new Vector3(-.65f,.75f),new Vector3(.65f,.75f)})if(!floor.HasTile(floor.WorldToCell(world+delta)))land=false;
                if(!land)continue;
                if(Physics2D.OverlapBoxAll(world+Vector3.up*.35f,new Vector2(1.3f,.75f),0,1).Any(h=>!h.isTrigger&&h.GetComponent<NpcInteractable>()==null&&h.GetComponent<PlayerMovement2D>()==null))continue;
                cells.Add((Vector3Int)c);
            }
            navigation[key]=cells;return cells;
        }
        public bool CanStand(FarmAnimal a,Vector2 feet)=>Walkable(a).Contains(game.farm.grid.WorldToCell(feet));
        public bool CanWalk(FarmAnimal a,Vector3Int cell)=>Walkable(a).Contains(cell);
        public Vector3Int FeedingGoal(FarmAnimal animal)
        {
            var b=Building(animal.data.buildingId);var feeder=game.farm.grid.WorldToCell(b.Feeder(animal.data.roomId));
            int index=animals.Where(a=>a.data.buildingId==b.id).OrderBy(a=>a.data.animalId).ToList().IndexOf(animal);
            var cells=Walkable(animal).OrderBy(c=>GridPathfinder.Manhattan(c,feeder)).ThenBy(c=>c.y).ThenBy(c=>c.x).ToArray();
            return cells.Length==0?game.farm.grid.WorldToCell(animal.Position):cells[index%cells.Length];
        }
        public List<Vector3Int> Route(FarmAnimal a,Vector3Int goal)=>GridPathfinder.Search(game.farm.grid.WorldToCell(a.Position),goal,Walkable(a).Contains,out _);
        public List<AnimalSave> CaptureAnimals()=>animals.Select(a=>{var s=JsonUtility.FromJson<AnimalSave>(JsonUtility.ToJson(a.data));s.position=a.Position;return s;}).ToList();
        public HusbandrySave Capture()=>new HusbandrySave{nextAnimalId=nextId,coopHay=buildings[0].hay,barnHay=buildings[1].hay,year=settledYear,season=settledSeason,day=settledDay};
        public void Restore(SaveData data)
        {
            foreach(var a in animals){a.gameObject.SetActive(false);Destroy(a.gameObject);}animals.Clear();navigation.Clear();
            var h=data.husbandry;nextId=h.nextAnimalId;buildings[0].hay=h.coopHay;buildings[1].hay=h.barnHay;settledYear=h.year;settledSeason=h.season;settledDay=h.day;
            foreach(var s in data.animals){var a=Spawn(s,false);a.RefreshVisibility();}initialized=true;Close();
        }
        public string Validate(SaveData data)
        {
            if(data.animals==null)data.animals=new List<AnimalSave>();
            // JsonUtility may materialize an absent nested reference as a zero-valued object.
            if(data.husbandry==null||data.animals.Count==0&&data.husbandry.nextAnimalId==0&&data.husbandry.year==0&&data.husbandry.day==0&&data.husbandry.coopHay==0&&data.husbandry.barnHay==0)data.husbandry=new HusbandrySave{nextAnimalId=1,year=data.time.year,season=data.time.season,day=data.time.day};
            var h=data.husbandry;if(h.nextAnimalId<1||h.nextAnimalId==int.MaxValue||h.coopHay<0||h.coopHay>999||h.barnHay<0||h.barnHay>999||h.year!=data.time.year||h.season!=data.time.season||h.day!=data.time.day)return "Invalid husbandry date/feed";
            if(data.animals.Count>buildings.Sum(b=>b.capacity)||data.animals.Any(a=>a==null)||data.animals.Select(a=>a.animalId).Distinct().Count()!=data.animals.Count)return "Invalid animal IDs/capacity";
            foreach(var s in data.animals)
            {
                var def=Definition(s.speciesId);if(def==null||s.animalId<1||s.animalId>=h.nextAnimalId||s.buildingId!=def.buildingId||s.ageDays<0||s.ageDays>100000||s.isAdult!=def.IsAdult(s.ageDays)||s.variantId<0||s.variantId>(s.speciesId=="cow"?1:0))return "Invalid animal identity/age";
                if(s.roomId==null)s.roomId="";var b=Building(s.buildingId);if(s.roomId!=""&&s.roomId!=b.sceneId||float.IsNaN(s.position.x)||float.IsNaN(s.position.y)||float.IsInfinity(s.position.x)||float.IsInfinity(s.position.y)||!b.Area(s.roomId).Contains((Vector2Int)game.farm.grid.WorldToCell(s.position)))return "Invalid animal location";
                if(data.animals.Count(a=>a.buildingId==b.id)>b.capacity||s.shorn&&s.speciesId!="sheep"||s.ready&&(!s.isAdult||s.productId!=def.product.id)||!s.ready&&!string.IsNullOrEmpty(s.productId)||s.productionProgress<0||s.productionProgress>=def.productionDays||s.regrowDays<0||s.regrowDays>=def.productionDays||s.shorn&&s.ready)return "Invalid animal production";
            }
            return null;
        }
    }
}
