using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step06Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity", Art = "Assets/Art/Farming/";
        public static readonly string[] Names = { "parsnip", "strawberry", "blueberry", "pumpkin" };
        [MenuItem("Tools/Farm Lab/Setup Step 06")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (EditorApplication.isPlaying || !File.Exists(ScenePath)) throw new InvalidOperationException("Existing Game scene in Edit Mode required.");
            if (!File.Exists(Art + "Soil_Dry.png")) throw new InvalidOperationException("Run Tools/Step06/prepare_art.py from project root first.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Assets/Data/Crops"); Directory.CreateDirectory("Assets/Docs/Step06"); AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(Art, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.userData == "FarmLab.Step06.v1") continue; // Preserve subsequent user import edits.
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16; importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
                string name = Path.GetFileNameWithoutExtension(path);
                float pivot = name.StartsWith("parsnip_") ? 3f/32 : name.StartsWith("strawberry_") ? 1f/32 :
                    name.StartsWith("blueberry_") ? 4f/32 : 3f/32;
                if (name.Contains("icon") || name.Contains("placeholder") || name.StartsWith("Soil_")) pivot = .5f;
                var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(.5f, pivot);
                settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings); importer.userData = "FarmLab.Step06.v1"; importer.SaveAndReimport();
            }
            var definitions = Names.Select(CreateCrop).ToArray();
            Tile dry = Soil("Soil_Dry"), wet = Soil("Soil_Wet");
            var tools = UnityEngine.Object.FindFirstObjectByType<PlayerToolController>();
            var farm = UnityEngine.Object.FindFirstObjectByType<FarmField>();
            if (farm == null)
            {
                var root = new GameObject("Farmland"); root.transform.SetParent(tools.grid.transform, false);
                farm = root.AddComponent<FarmField>();
            }
            if (farm.grid == null) farm.grid = tools.grid;
            if (farm.tools == null) farm.tools = tools;
            if (farm.inventory == null) farm.inventory = tools.GetComponent<PlayerInventory>();
            if (farm.clock == null) farm.clock = UnityEngine.Object.FindFirstObjectByType<GameTime>();
            if (farm.spawner == null) farm.spawner = UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
            if (farm.crops == null || farm.crops.Length == 0) farm.crops = definitions;
            if (farm.dryTile == null) farm.dryTile = dry;
            if (farm.wetTile == null) farm.wetTile = wet;
            if (farm.cropMaterial == null) farm.cropMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
            if (farm.soilTilemap == null)
            {
                var soil = new GameObject("SoilTilemap", typeof(Tilemap), typeof(TilemapRenderer)); soil.transform.SetParent(farm.transform, false);
                farm.soilTilemap = soil.GetComponent<Tilemap>();
                var renderer = soil.GetComponent<TilemapRenderer>(); renderer.sortingOrder = -150; renderer.sharedMaterial = farm.cropMaterial;
            }
            if (farm.cropVisuals == null)
            {
                var crops = new GameObject("CropVisuals"); crops.transform.SetParent(farm.transform, false); farm.cropVisuals = crops.transform;
            }
            var debug = tools.inventoryUI.GetComponent<InventoryDebugInput>();
            if (debug.seeds == null || debug.seeds.Length == 0) debug.seeds = definitions.Select(c => c.seedItem).ToArray();
            var hint = debug.editorHint.GetComponent<Text>();
            if (!hint.text.Contains("F9")) { hint.text += "   F9: seeds"; EditorUtility.SetDirty(hint); }
            EditorUtility.SetDirty(debug); EditorUtility.SetDirty(farm);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP06_SETUP_COMPLETE: incremental Farmland, existing world retained.");
        }
        public static CropDefinition Crop(string name) => AssetDatabase.LoadAssetAtPath<CropDefinition>("Assets/Data/Crops/" + name + ".asset");
        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        static ItemDefinition Item(string id, string icon, string display)
        {
            string path = "Assets/Data/Items/" + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path); if (item != null) return item;
            item = ScriptableObject.CreateInstance<ItemDefinition>(); item.id = id; item.displayName = display; item.maxStack = 99; item.icon = Sprite(icon);
            AssetDatabase.CreateAsset(item, path); return item;
        }
        static CropDefinition CreateCrop(string name)
        {
            var crop = Crop(name); if (crop != null) return crop;
            crop = ScriptableObject.CreateInstance<CropDefinition>();
            string title = char.ToUpperInvariant(name[0]) + name.Substring(1);
            crop.seedItem = Item(name + "_seed", name + "_seed_icon", title + " Seeds*");
            crop.harvestItem = Item(name, name + "_produce_placeholder", title + "*");
            crop.stages = Enumerable.Range(0, name == "parsnip" ? 6 : 7).Select(i => Sprite(name + "_" + i)).ToArray();
            crop.matureDays = name == "parsnip" ? 4 : name == "strawberry" ? 8 : 13;
            crop.regrowDays = name == "strawberry" || name == "blueberry" ? 4 : 0;
            crop.harvestCount = name == "blueberry" ? 3 : 1;
            crop.allowedSeasons = new[] { name == "blueberry" ? Season.Summer : name == "pumpkin" ? Season.Fall : Season.Spring };
            if (crop.regrowDays > 0) crop.regrowSprite = Sprite(name + "_regrow");
            AssetDatabase.CreateAsset(crop, "Assets/Data/Crops/" + name + ".asset"); return crop;
        }
        static Tile Soil(string name)
        {
            string path = Art + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path); if (tile != null) return tile;
            tile = ScriptableObject.CreateInstance<Tile>(); tile.sprite = Sprite(name); tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path); return tile;
        }
    }
}
