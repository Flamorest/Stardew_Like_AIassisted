using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FarmLab
{
    // GetCell returns a value copy. Only FarmField writes the authoritative runtime array.
    public struct FarmCell
    {
        public bool tilled, watered, regrowing;
        public CropDefinition crop;
        public int growthDays, regrowProgress;
        public bool IsMature => crop != null && (regrowing ? regrowProgress >= crop.regrowDays : growthDays >= crop.matureDays);
    }

    public sealed class FarmField : MonoBehaviour
    {
        public Grid grid;
        public Vector3Int originCell = new Vector3Int(38, 62, 0);
        [Min(1)] public int width = 12, height = 8;
        public Tilemap soilTilemap;
        public TileBase dryTile, wetTile;
        public Transform cropVisuals;
        public Material cropMaterial;
        public CropDefinition[] crops;
        public PlayerToolController tools;
        public PlayerInventory inventory;
        public GameTime clock;
        public WeatherSystem weather;
        public WorldItemSpawner spawner;

        FarmCell[] cells;
        SpriteRenderer[] visuals;
        bool subscribed;
        public event Action<ToolKind> ToolSucceeded;
        int settledYear, settledDay;
        Season settledSeason;

        void RememberDate() { settledYear = clock.Year; settledSeason = clock.Season; settledDay = clock.Day; }
        public FarmSave CaptureState()
        {
            var data=new FarmSave {settledYear=settledYear,settledSeason=settledSeason,settledDay=settledDay};
            for(int i=0;i<cells.Length;i++)
            {
                var c=cells[i];var p=Position(i);data.cells.Add(new FarmCellSave {x=p.x,y=p.y,tilled=c.tilled,watered=c.watered,
                    cropId=c.crop==null?"":c.crop.seedItem.id,growthDays=c.growthDays,regrowing=c.regrowing,regrowProgress=c.regrowProgress});
            }
            return data;
        }
        public void RestoreState(FarmSave data, Func<string,CropDefinition> resolve)
        {
            foreach(var c in data.cells)
            {
                int i=Index(new Vector3Int(c.x,c.y));cells[i]=new FarmCell {tilled=c.tilled,watered=c.watered,crop=string.IsNullOrEmpty(c.cropId)?null:resolve(c.cropId),
                    growthDays=c.growthDays,regrowing=c.regrowing,regrowProgress=c.regrowProgress};Refresh(i);
            }
            settledYear=data.settledYear;settledSeason=data.settledSeason;settledDay=data.settledDay;
        }
        void ApplyRain()
        {
            if (weather == null || weather.CurrentWeather != WeatherKind.Rain) return;
            for (int i = 0; i < cells.Length; i++) if (cells[i].tilled && !cells[i].watered) Water(Position(i));
        }
        void OnWeatherChanged()
        {
            // A new date's weather event must never write into yesterday's unsettled moisture.
            if (settledYear == clock.Year && settledSeason == clock.Season && settledDay == clock.Day) ApplyRain();
        }

        public string ConfigurationError()
        {
            if (grid == null || soilTilemap == null || dryTile == null || wetTile == null || cropVisuals == null ||
                cropMaterial == null || tools == null || inventory == null || clock == null || spawner == null || width < 1 || height < 1)
                return "FarmField: assign grid, visuals, tiles, player, clock, spawner and positive dimensions.";
            if (crops == null || crops.Length == 0 || crops.Any(c => c == null)) return "FarmField: assign crop definitions.";
            foreach (var crop in crops) if (crop.ConfigurationError() != null) return crop.ConfigurationError();
            if (crops.Select(c => c.seedItem).Distinct().Count() != crops.Length) return "FarmField: crops must have unique seed items.";
            return null;
        }
        void Awake()
        {
            string error = ConfigurationError();
            if (error != null) { Debug.LogError(error, this); enabled = false; return; }
            cells = new FarmCell[width * height]; visuals = new SpriteRenderer[cells.Length];
            soilTilemap.ClearAllTiles(); // Presentation is reconstructed from runtime state, initially empty.
            RememberDate();
        }
        void OnEnable()
        {
            if (cells == null) return;
            tools.GridToolHit += OnToolHit;
            tools.GridPrimaryAction += OnPrimaryAction;
            clock.DayChanged += OnDayChanged;
            if (weather != null) { weather.WeatherChanged += OnWeatherChanged; weather.EnsureWeatherForDate(); ApplyRain(); }
            subscribed = true;
        }
        void OnDisable()
        {
            if (!subscribed) return;
            tools.GridToolHit -= OnToolHit;
            tools.GridPrimaryAction -= OnPrimaryAction;
            clock.DayChanged -= OnDayChanged;
            if (weather != null) weather.WeatherChanged -= OnWeatherChanged;
            subscribed = false;
        }
        public bool Contains(Vector3Int cell) => cell.z == originCell.z && cell.x >= originCell.x && cell.y >= originCell.y &&
            cell.x < originCell.x + width && cell.y < originCell.y + height;
        int Index(Vector3Int cell) => (cell.y - originCell.y) * width + cell.x - originCell.x;
        Vector3Int Position(int index) => originCell + new Vector3Int(index % width, index / width, 0);
        public bool TryGetCell(Vector3Int cell, out FarmCell state)
        {
            state = Contains(cell) ? cells[Index(cell)] : default;
            return Contains(cell);
        }
        public bool Till(Vector3Int cell)
        {
            if (!Contains(cell)) return false;
            int i = Index(cell); if (cells[i].tilled) return false;
            cells[i].tilled = true;
            cells[i].watered = weather != null && weather.CurrentWeather == WeatherKind.Rain;
            Refresh(i); return true;
        }
        public bool Water(Vector3Int cell)
        {
            if (!Contains(cell)) return false;
            int i = Index(cell); if (!cells[i].tilled || cells[i].watered) return false;
            cells[i].watered = true; Refresh(i); return true;
        }
        void OnToolHit(ToolKind tool, Vector3Int cell)
        {
            bool changed = tool == ToolKind.Hoe ? Till(cell) : tool == ToolKind.WateringCan && Water(cell);
            if (changed) ToolSucceeded?.Invoke(tool);
        }
        void OnPrimaryAction(ItemDefinition selected, Vector3Int cell)
        {
            if (selected == null) { TryHarvest(cell); return; }
            var crop = Array.Find(crops, c => c.seedItem == selected);
            if (crop != null) TryPlant(cell, crop);
        }
        public bool TryPlant(Vector3Int cell, CropDefinition crop)
        {
            if (!Contains(cell) || crop == null || !crop.Allows(clock.Season)) return false;
            int i = Index(cell);
            if (!cells[i].tilled || cells[i].crop != null || !inventory.TryRemoveItem(crop.seedItem, 1)) return false;
            cells[i].crop = crop; cells[i].growthDays = cells[i].regrowProgress = 0; cells[i].regrowing = false;
            Refresh(i); return true;
        }
        public bool TryHarvest(Vector3Int cell)
        {
            if (!Contains(cell)) return false;
            int i = Index(cell); var state = cells[i];
            if (!state.IsMature) return false;
            var crop = state.crop;
            if (!spawner.CanSpawn(crop.harvestItem))
            { Debug.LogError("FarmField: cannot spawn harvest for " + crop.name + "; check WorldItemSpawner/item icon.", this); return false; }
            // Consume maturity before spawning, including callbacks from inventory pickup.
            if (crop.regrowDays == 0) { state.crop = null; state.growthDays = 0; }
            else { state.regrowing = true; state.regrowProgress = 0; }
            cells[i] = state; Refresh(i);
            spawner.Spawn(crop.harvestItem, crop.harvestCount, grid.GetCellCenterWorld(cell));
            return true;
        }
        void OnDayChanged()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                var state = cells[i];
                if (state.crop != null)
                {
                    // Water belongs to yesterday. Evaluate it before drying the field.
                    if (state.watered && !state.IsMature)
                    {
                        if (state.regrowing) state.regrowProgress++;
                        else state.growthDays++;
                    }
                    if (!state.crop.Allows(clock.Season))
                    { state.crop = null; state.growthDays = state.regrowProgress = 0; state.regrowing = false; }
                }
                state.watered = false; cells[i] = state; Refresh(i);
            }
            // Settle yesterday -> dry -> resolve today's date once -> apply today's rain.
            if (weather != null) weather.EnsureWeatherForDate();
            RememberDate(); ApplyRain();
        }
        void Refresh(int index)
        {
            var state = cells[index]; var cell = Position(index);
            soilTilemap.SetTile(cell, !state.tilled ? null : state.watered ? wetTile : dryTile);
            if (state.crop == null)
            {
                if (visuals[index] != null) Destroy(visuals[index].gameObject);
                visuals[index] = null; return;
            }
            if (visuals[index] == null)
            {
                var go = new GameObject("Crop_" + cell.x + "_" + cell.y, typeof(SpriteRenderer));
                go.transform.SetParent(cropVisuals, false); go.transform.position = grid.GetCellCenterWorld(cell);
                var visual = go.GetComponent<SpriteRenderer>(); visuals[index] = visual;
                visual.sharedMaterial = cropMaterial; visual.spriteSortPoint = SpriteSortPoint.Pivot;
                // Static crop roots share the existing character/prop foot-order formula; no per-cell Update.
                visual.sortingOrder = FootSorting.Order(go.transform.position.y);
            }
            var crop = state.crop;
            int stage = Mathf.Min(crop.stages.Length - 1, state.growthDays * (crop.stages.Length - 1) / crop.matureDays);
            visuals[index].sprite = state.regrowing && !state.IsMature ? crop.regrowSprite : crop.stages[stage];
        }
    }
}
