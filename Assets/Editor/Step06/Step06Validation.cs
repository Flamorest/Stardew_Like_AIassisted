using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;

namespace FarmLab.Editor
{
    public static class Step06Validation
    {
        static StringBuilder report;
        const string Report = "Assets/Docs/Step06/VALIDATION.md";
        [MenuItem("Tools/Farm Lab/Validate Step 06")]
        public static void Run()
        {
            Step06Setup.Setup();
            report = new StringBuilder("# Step06 原生 Editor 验证\n\nUnity " + Application.unityVersion + " / " + DateTime.UtcNow.ToString("u") + " UTC\n\n");
            var farm = UnityEngine.Object.FindFirstObjectByType<FarmField>();
            var ui = UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            Debug.Log("STEP06_WIRING grid="+farm.grid+" soil="+farm.soilTilemap+" dry="+farm.dryTile+" wet="+farm.wetTile+" visuals="+farm.cropVisuals+
                " material="+farm.cropMaterial+" tools="+farm.tools+" bag="+farm.inventory+" clock="+farm.clock+" spawner="+farm.spawner);
            Check("One fully wired FarmField; unique seed definitions; four valid crops (" + (farm.ConfigurationError() ?? "valid") + ")", farm.ConfigurationError() == null && farm.crops.Length == 4 &&
                UnityEngine.Object.FindObjectsByType<FarmField>(FindObjectsSortMode.None).Length == 1);
            Check("Original Grid alignment and measured clearing: x38..49, y62..69", farm.originCell == new Vector3Int(38,62,0) && farm.width == 12 && farm.height == 8 &&
                farm.grid.cellSize == Vector3.one && farm.grid.transform.position == Vector3.zero && farm.soilTilemap.transform.position == Vector3.zero);
            var paths = farm.grid.transform.Find("Paths").GetComponent<Tilemap>(); Physics2D.SyncTransforms();
            int clear = 0;
            for (int y=62;y<70;y++) for (int x=38;x<50;x++)
            {
                var cell = new Vector3Int(x,y,0);
                if (paths.GetTile(cell) != null && Physics2D.OverlapBoxAll(farm.grid.GetCellCenterWorld(cell),new Vector2(.8f,.8f),0).All(c => c.isTrigger)) clear++;
            }
            Check("All 96 actual clearing cells have ground and no blocking prop collider", clear == 96);
            Check("Initially empty soil and lightweight crop visual container; no per-cell behaviour", farm.soilTilemap.GetUsedTilesCount() == 0 && farm.cropVisuals.childCount == 0 &&
                farm.GetComponentsInChildren<MonoBehaviour>().Length == 1);
            Check("Soil overlays paths and stays below foot-sorted actors; no new collider", farm.soilTilemap.GetComponent<TilemapRenderer>().sortingOrder == -150 &&
                farm.GetComponentsInChildren<Collider2D>().Length == 0 && ((Tile)farm.dryTile).colliderType == Tile.ColliderType.None && ((Tile)farm.wetTile).colliderType == Tile.ColliderType.None);
            Check("Dry/wet tiles share 16 PPU, full cell, centre pivot", new[] { (Tile)farm.dryTile, (Tile)farm.wetTile }.All(t => t.sprite.pixelsPerUnit == 16 &&
                t.sprite.rect.size == new Vector2(16,16) && t.sprite.pivot == new Vector2(8,8)));
            Check("Full 16x32 crop stages and regrow plants preserve pixel scale", farm.crops.All(c => c.stages.All(s => s.rect.size == new Vector2(16,32) && s.pixelsPerUnit == 16) &&
                (c.regrowDays == 0 || c.regrowSprite.rect.size == new Vector2(16,32))));
            Check("Native Sprite names match documented slices", farm.crops.All(c => c.stages.Select((s,i) => s.name == c.name+"_"+i).All(ok => ok) &&
                (c.regrowDays == 0 || c.regrowSprite.name == c.name+"_regrow")));
            Check("Parsnip/Strawberry/Blueberry/Pumpkin default days, regrowth and yields", farm.crops.Select(c => c.matureDays).SequenceEqual(new[] {4,8,13,13}) &&
                farm.crops.Select(c => c.regrowDays).SequenceEqual(new[] {0,4,4,0}) && farm.crops.Select(c => c.harvestCount).SequenceEqual(new[] {1,1,3,1}));
            var items = AssetDatabase.FindAssets("t:ItemDefinition",new[] { "Assets/Data/Items" }).Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Check("17 item definitions with unique stable IDs; existing Parsnip assets reused", items.Length == 17 && items.Select(i => i.id).Distinct().Count() == 17 &&
                farm.crops[0].seedItem == Step02Setup.Item("parsnip_seed") && farm.crops[0].harvestItem == Step02Setup.Item("parsnip"));
            var debug = ui.GetComponent<InventoryDebugInput>();
            Check("F6/F8 arrays unchanged and F9 explicitly wired to four seeds", debug.items.Length == 7 && debug.tools.Length == 4 && debug.seeds.SequenceEqual(farm.crops.Select(c => c.seedItem)));
            Check("Original event system, two canvases, time, sleep and 58 gatherables retained", UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1 &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length == 2 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length == 58 &&
                UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length == 1 && UnityEngine.Object.FindObjectsByType<SleepInteractable>(FindObjectsSortMode.None).Length == 1);
            string uiBefore = EditorJsonUtility.ToJson(ui), cropGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(farm.crops[0]));
            int count = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            int days = farm.crops[0].matureDays; Vector3Int origin = farm.originCell; int width = farm.width; Color color = ((Tile)farm.dryTile).color;
            try
            {
                farm.originCell += Vector3Int.right; farm.width = 11; farm.crops[0].matureDays = 6; ((Tile)farm.dryTile).color = Color.gray;
                Step06Setup.Setup(); Step06Setup.Setup();
                Check("Setup twice preserves manually edited origin/dimensions, crop parameters, Tile and GUID", farm.originCell == origin+Vector3Int.right && farm.width == 11 &&
                    farm.crops[0].matureDays == 6 && ((Tile)farm.dryTile).color == Color.gray && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(farm.crops[0])) == cropGuid);
                Check("Setup creates no duplicate objects and preserves inventory UI wiring/layout", count == UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length && EditorJsonUtility.ToJson(ui) == uiBefore);
            }
            finally
            {
                farm.originCell = origin; farm.width = width; farm.crops[0].matureDays = days; ((Tile)farm.dryTile).color = color;
                EditorUtility.SetDirty(farm.crops[0]); EditorUtility.SetDirty(farm.dryTile); AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP06_DATA_CHECK_COMPLETE");
        }
        static void Check(string label, bool passed)
        {
            report.AppendLine("- " + (passed ? "PASS" : "FAIL") + ": " + label); File.WriteAllText(Report,report.ToString());
            if (!passed) throw new InvalidOperationException(label);
        }
    }
}
