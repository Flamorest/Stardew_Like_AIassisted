using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLab.Editor
{
    public static class Step02Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        public const string PrefabPath = "Assets/Prefabs/WorldItems/Step02/WorldItem.prefab";
        public static readonly string[] PresetNames = { "Preset_Wood_3", "Preset_Stone_2", "Preset_Fiber_5" };

        [MenuItem("Tools/Farm Lab/Setup Step 02")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before setup.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (!File.Exists(ScenePath)) throw new InvalidOperationException("Step01 Peninsula_Game.unity must already exist; this setup never copies/rebuilds it.");
            Folder("Assets/Prefabs/WorldItems/Step02"); Folder("Assets/Docs/Step02");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var player = GameObject.Find("Player_Blonde");
            if (player == null || !player.TryGetComponent<PlayerInventory>(out var inventory))
                throw new InvalidOperationException("Existing Player_Blonde with Step01 inventory required.");
            var prefab = AssetDatabase.LoadAssetAtPath<WorldItem>(PrefabPath);
            if (prefab == null) prefab = CreatePrefab();
            var root = GameObject.Find("Step02_WorldItems");
            if (root == null) root = new GameObject("Step02_WorldItems");
            var spawner = root.GetComponent<WorldItemSpawner>();
            if (spawner == null)
            {
                spawner = root.AddComponent<WorldItemSpawner>(); spawner.prefab = prefab; spawner.itemParent = root.transform;
            }
            var input = player.GetComponent<PlayerDropInput>();
            if (input == null)
            {
                input = player.AddComponent<PlayerDropInput>(); input.inventory = inventory; input.spawner = spawner;
            }
            string[] ids = { "wood", "stone", "fiber" }; int[] amounts = { 3, 2, 5 };
            Vector2[] points = { new Vector2(28,61), new Vector2(32,59), new Vector2(27,58) };
            for (int i = 0; i < PresetNames.Length; i++)
            {
                if (root.transform.Find(PresetNames[i]) != null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, root.transform);
                go.name = PresetNames[i]; go.transform.position = points[i];
                var world = go.GetComponent<WorldItem>();
                world.Initialize(Item(ids[i]), amounts[i]);
                PrefabUtility.RecordPrefabInstancePropertyModifications(world);
                PrefabUtility.RecordPrefabInstancePropertyModifications(world.visual);
                PrefabUtility.RecordPrefabInstancePropertyModifications(world.visual.transform);
                EditorUtility.SetDirty(world);
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            Debug.Log("STEP02_SETUP_COMPLETE: incremental Peninsula_Game setup.");
        }
        public static ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + id + ".asset");
        static WorldItem CreatePrefab()
        {
            var root = new GameObject("WorldItem", typeof(CircleCollider2D), typeof(WorldItem));
            var world = root.GetComponent<WorldItem>();
            world.pickupTrigger = root.GetComponent<CircleCollider2D>(); world.pickupTrigger.isTrigger = true; world.pickupTrigger.radius = .85f;
            var icon = new GameObject("Icon", typeof(SpriteRenderer), typeof(FootSorting)); icon.transform.SetParent(root.transform, false);
            world.visual = icon.GetComponent<SpriteRenderer>(); world.visual.spriteSortPoint = SpriteSortPoint.Pivot;
            world.visual.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Sprites/Step00/PixelUnlit.mat");
            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath).GetComponent<WorldItem>();
            UnityEngine.Object.DestroyImmediate(root); return saved;
        }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\','/'); Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
