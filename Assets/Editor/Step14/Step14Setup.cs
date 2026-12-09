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
    public static class Step14Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity", Art = "Assets/Art/Seasons/Step14/";
        public static readonly string[] Seasons = { "Spring", "Summer", "Fall", "Winter" };
        [Serializable] public class Manifest { public Cut[] rows; }
        [Serializable] public class Cut { public string name; public float[] pivot; public bool tile; public Variant[] variants; }
        [Serializable] public class Variant { public string file; }
        public static Manifest Cuts => JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Editor/Step14/cuts.json"));
        static void Open()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Tools/Farm Lab/Setup Step 14")]
        public static void Menu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Setup(); }
        public static void Setup()
        {
            Open(); AssetDatabase.Refresh();
            var cuts = Cuts.rows;
            foreach (var cut in cuts) foreach (var v in cut.variants) Import(v.file, cut.pivot);
            var clock = UnityEngine.Object.FindFirstObjectByType<GameTime>();
            var weather = UnityEngine.Object.FindFirstObjectByType<WeatherSystem>();
            if (weather == null) weather = new GameObject("Step14_Weather").AddComponent<WeatherSystem>();
            if (weather.clock == null) weather.clock = clock;
            var seasonal = weather.GetComponent<SeasonalVisuals>();
            if (seasonal == null) seasonal = weather.gameObject.AddComponent<SeasonalVisuals>();
            if (seasonal.clock == null) seasonal.clock = clock;
            var grid = GameObject.Find("PeninsulaGrid_16px");
            if (seasonal.tilemaps == null || seasonal.tilemaps.Length == 0)
                seasonal.tilemaps = new[] { grid.transform.Find("Ground").GetComponent<Tilemap>(), grid.transform.Find("Paths").GetComponent<Tilemap>() };
            if (seasonal.tiles == null || seasonal.tiles.Length == 0)
                seasonal.tiles = cuts.Where(c => c.tile).Select(c => new SeasonalVisuals.TileSet {
                    original = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Art/Tiles/Step00/" + c.name + ".asset"),
                    seasons = Enumerable.Range(0, 4).Select(i => (TileBase)SeasonTile(c.name, i)).ToArray()
                }).ToArray();
            if (seasonal.props == null || seasonal.props.Length == 0)
            {
                var names = cuts.Where(c => !c.tile).Select(c => c.name).ToArray();
                seasonal.props = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                    .Where(s => s.sprite != null && names.Contains(s.sprite.name)).Select(s => {
                        string n = s.sprite.name;
                        return new SeasonalVisuals.PropSet { renderer = s, resource = s.GetComponent<GatherableResource>(), seasons = Sprites(n),
                            stumps = n == "Oak" || n == "Pine" ? Sprites(n + "Stump") : Array.Empty<Sprite>() };
                    }).ToArray();
            }
            var field = UnityEngine.Object.FindFirstObjectByType<FarmField>(); if (field.weather == null) field.weather = weather;
            for (int i = 0; i < 4; i++)
            {
                var mover = GameObject.Find(Step11Setup.Objects[i]).GetComponent<NpcScheduleMover>();
                if (mover.weather == null)
                { mover.weather = weather; mover.shelter = new NpcScheduleMover.ScheduleEntry { targetCell = Step11Setup.Goals[i, 2], idleFacing = 2 }; }
                EditorUtility.SetDirty(mover);
            }
            var vfx = weather.GetComponentInChildren<WeatherVFX>();
            if (vfx == null)
            {
                var root = new GameObject("Precipitation"); root.transform.SetParent(weather.transform, false); root.SetActive(false);
                vfx = root.AddComponent<WeatherVFX>(); vfx.weather = weather;
                vfx.worldCamera = UnityEngine.Object.FindFirstObjectByType<Camera>(); vfx.interiors = UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
                vfx.rain = Particles("Rain", root.transform, new Color(.63f, .78f, .90f, .72f), 256);
                vfx.snow = Particles("Snow", root.transform, new Color(.96f, .98f, 1, .9f), 192);
                var hud = UnityEngine.Object.FindFirstObjectByType<TimeHUD>();
                var label = new GameObject("Step14_WeatherText", typeof(RectTransform), typeof(Text));
                var rect = label.GetComponent<RectTransform>(); rect.SetParent(hud.transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(132, -60); rect.sizeDelta = new Vector2(92, 25);
                var text = label.GetComponent<Text>(); text.font = hud.dateText.font; text.fontSize = 16; text.color = hud.dateText.color;
                text.alignment = TextAnchor.MiddleRight; text.raycastTarget = false; text.text = "SUNNY"; vfx.weatherText = text;
                root.SetActive(true);
            }
            EditorUtility.SetDirty(weather); EditorUtility.SetDirty(seasonal); EditorUtility.SetDirty(field);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP14_SETUP_COMPLETE props=" + seasonal.props.Length + " tiles=" + seasonal.tiles.Length);
        }
        static ParticleSystem Particles(string name, Transform parent, Color color, int limit)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main; main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = limit; main.startColor = color; main.startSpeed = 0; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var renderer = go.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat"); renderer.sortingOrder = 4000;
            return p;
        }
        static Sprite[] Sprites(string name) => Seasons.Select(s => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + "_" + s + ".png")).ToArray();
        static Tile SeasonTile(string name, int season)
        {
            string path = Art + name + "_" + Seasons[season] + ".asset"; var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var original = AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tiles/Step00/" + name + ".asset");
            tile = ScriptableObject.CreateInstance<Tile>(); tile.sprite = Sprites(name)[season]; tile.colliderType = original.colliderType;
            tile.color = original.color; tile.transform = original.transform; tile.flags = original.flags; AssetDatabase.CreateAsset(tile, path); return tile;
        }
        static void Import(string path, float[] pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); if (importer.userData == "FarmLab.Step14.v1") return;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(pivot[0], pivot[1]); settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings); importer.userData = "FarmLab.Step14.v1"; importer.SaveAndReimport();
        }
        static void Weather(WeatherKind kind)
        { if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode fixture only."); UnityEngine.Object.FindFirstObjectByType<WeatherSystem>().PreviewWeather(kind); }
        static void SeasonPreview(Season season)
        { if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode visual-only fixture; no calendar change."); UnityEngine.Object.FindFirstObjectByType<SeasonalVisuals>().PreviewSeason(season); }
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Sunny")] public static void Sunny() => Weather(WeatherKind.Sunny);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Rain")] public static void Rain() => Weather(WeatherKind.Rain);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Snow")] public static void Snow() => Weather(WeatherKind.Snow);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Spring visuals only")] public static void Spring() => SeasonPreview(Season.Spring);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Summer visuals only")] public static void Summer() => SeasonPreview(Season.Summer);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Fall visuals only")] public static void Fall() => SeasonPreview(Season.Fall);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Winter visuals only")] public static void Winter() => SeasonPreview(Season.Winter);
        [MenuItem("Tools/Farm Lab/Step 14 Preview/Restore current season")] public static void RestoreSeason() => UnityEngine.Object.FindFirstObjectByType<SeasonalVisuals>().Apply();
    }
}
