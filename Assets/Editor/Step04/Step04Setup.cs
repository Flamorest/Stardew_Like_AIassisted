using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmLab.Editor
{
    public static class Step04Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        const string Prefabs = "Assets/Prefabs/Environment/Step00/";
        public static readonly string[] Kinds = { "Oak", "Pine", "OakStump", "PineStump", "Stone", "Ore", "Weed" };

        [MenuItem("Tools/Farm Lab/Setup Step 04")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (!File.Exists(ScenePath)) throw new InvalidOperationException("Existing Peninsula_Game scene required.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var spawner = UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
            if (spawner == null) throw new InvalidOperationException("Existing Step02 spawner required.");
            var environment = GameObject.Find("Environment_PrefabInstances").transform;
            int added = 0;
            foreach (var visual in environment.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string kind = Kind(visual.gameObject);
                if (!Kinds.Contains(kind)) continue;
                var go = visual.gameObject;
                // Replace only the known Step03 probe on confirmed resource instances.
                var probe = go.GetComponent<ToolTargetProbe>();
                if (probe != null) UnityEngine.Object.DestroyImmediate(probe);
                var resource = go.GetComponent<GatherableResource>();
                if (resource != null)
                {
                    if (resource.spawner == null) { resource.spawner = spawner; EditorUtility.SetDirty(resource); }
                    continue;
                }
                if (kind == "Weed" && go.GetComponent<BoxCollider2D>() == null)
                {
                    var trigger = go.AddComponent<BoxCollider2D>(); trigger.isTrigger = true;
                    trigger.size = new Vector2(.65f, .4f); trigger.offset = new Vector2(0, .2f);
                }
                resource = go.AddComponent<GatherableResource>(); resource.spawner = spawner;
                resource.acceptedTool = kind == "Stone" || kind == "Ore" ? ToolKind.Pickaxe : ToolKind.Axe;
                resource.maxHits = kind == "Oak" ? 4 : kind == "Pine" ? 5 : kind == "Ore" ? 3 : kind == "Weed" ? 1 : 2;
                resource.drops = kind == "Oak" ? Drops("wood",4,6) : kind == "Pine" ? Drops("wood",5,7) :
                    kind == "OakStump" ? Drops("wood",1,3) : kind == "PineStump" ? Drops("wood",1,2) :
                    kind == "Stone" ? Drops("stone",2,3) : kind == "Weed" ? Drops("fiber",1,2,.7f) :
                    new[] { Drop("ore",1,2), Drop("stone",1,2) };
                if (kind == "Oak" || kind == "Pine")
                {
                    var stump = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + kind + "Stump.prefab");
                    resource.stumpSprite = stump.GetComponent<SpriteRenderer>().sprite;
                    var stumpShape = stump.GetComponent<BoxCollider2D>();
                    resource.stumpColliderSize = stumpShape.size; resource.stumpColliderOffset = stumpShape.offset;
                    resource.stumpDrops = kind == "Oak" ? Drops("wood",1,3) : Drops("wood",1,2);
                }
                resource.dropOffset = FindDropOffset(go.transform);
                string error = resource.ConfigurationError();
                if (error != null) throw new InvalidOperationException(go.name + ": " + error);
                EditorUtility.SetDirty(resource); added++;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            Debug.Log("STEP04_SETUP_COMPLETE added=" + added);
        }
        public static string Kind(GameObject go)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(go);
            return source != null && AssetDatabase.GetAssetPath(source).StartsWith(Prefabs) ? source.name : "";
        }
        static DropEntry[] Drops(string id, int min, int max, float probability = 1) => new[] { Drop(id,min,max,probability) };
        static DropEntry Drop(string id, int min, int max, float probability = 1) => new DropEntry {
            item = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + id + ".asset"),
            minCount = min, maxCount = max, probability = probability
        };
        static Vector2 FindDropOffset(Transform target)
        {
            Physics2D.SyncTransforms();
            foreach (float distance in new[] { .75f, 1f, 1.25f })
            foreach (var direction in new[] { Vector2.down, Vector2.left, Vector2.right, Vector2.up })
            {
                var offset = direction * distance;
                // Include margin for the existing spawner's <=.25-unit stack offset.
                if (Physics2D.OverlapCircleAll(target.TransformPoint(offset), .4f).All(c => c.isTrigger)) return offset;
            }
            throw new InvalidOperationException("No clear drop position near " + target.name + "; set up a reachable offset before harvesting.");
        }
    }
}
