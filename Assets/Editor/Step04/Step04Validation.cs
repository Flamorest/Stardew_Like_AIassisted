using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FarmLab.Editor
{
    public static class Step04Validation
    {
        [MenuItem("Tools/Farm Lab/Validate Step 04")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Step04Setup.Setup(); Directory.CreateDirectory("Assets/Docs/Step04");
            var report = new StringBuilder("# Step 04 原生 Unity 数据与接线验证\n\nUnity " + Application.unityVersion + " / " + DateTime.UtcNow.ToString("u") + " UTC\n\n");
            void Check(string message, bool passed)
            {
                report.AppendLine("- " + (passed ? "PASS" : "FAIL") + ": " + message);
                File.WriteAllText("Assets/Docs/Step04/VALIDATION.md", report.ToString());
                if (!passed) throw new InvalidOperationException(message);
            }
            var resources = UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None);
            foreach (string kind in Step04Setup.Kinds)
                Check(kind + " configured on existing scene instances: " + resources.Count(r => Step04Setup.Kind(r.gameObject) == kind),
                    resources.Any(r => Step04Setup.Kind(r.gameObject) == kind));
            Check("Every resource has one IToolTarget, valid configuration and existing spawner", resources.All(r =>
                r.GetComponents<MonoBehaviour>().OfType<IToolTarget>().Count() == 1 && r.ConfigurationError() == null &&
                r.spawner == UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>()));
            Check("Step03 tree/stone probes removed from Game scene", UnityEngine.Object.FindObjectsByType<ToolTargetProbe>(FindObjectsSortMode.None).Length == 0);
            Physics2D.SyncTransforms();
            Check("All configured drop positions have .4-unit clear margin, including deep water collision", resources.All(r =>
                Physics2D.OverlapCircleAll(r.transform.TransformPoint(r.dropOffset), .4f).All(c => c.isTrigger)));
            Check("Weeds use nonblocking trigger colliders", resources.Where(r => Step04Setup.Kind(r.gameObject) == "Weed").All(r => r.GetComponent<BoxCollider2D>().isTrigger));
            Check("Tree stumps use existing sprites and smaller collider area", resources.Where(r => r.stumpSprite != null).All(r => {
                var shape = r.GetComponent<BoxCollider2D>();
                return r.stumpSprite == AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Step00/" + Step04Setup.Kind(r.gameObject) + "Stump.prefab").GetComponent<SpriteRenderer>().sprite &&
                    r.stumpColliderSize.x * r.stumpColliderSize.y < shape.size.x * shape.size.y;
            }));
            Check("Existing wood/stone/ore/fiber assets are referenced directly", resources.SelectMany(r => r.drops.Concat(r.stumpDrops)).All(d =>
                new[] { "wood", "stone", "ore", "fiber" }.Contains(d.item.id) && AssetDatabase.GetAssetPath(d.item) == "Assets/Data/Items/" + d.item.id + ".asset"));
            var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .ToDictionary(t => t, t => (t.localPosition, t.localRotation, t.localScale));
            var sample = resources.First();
            int oldHits = sample.maxHits; float oldProbability = sample.drops[0].probability;
            sample.maxHits += 2; sample.drops[0].probability = .37f;
            Vector3 position = sample.transform.position; sample.transform.position += Vector3.right * .125f;
            string edited = EditorJsonUtility.ToJson(sample);
            try
            {
                Step04Setup.Setup(); Step04Setup.Setup();
                Check("Repeated setup preserves edited HP, drop probability, position and component count", EditorJsonUtility.ToJson(sample) == edited &&
                    sample.transform.position == position + Vector3.right * .125f && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length == resources.Length);
            }
            finally
            {
                sample.maxHits = oldHits; sample.drops[0].probability = oldProbability; sample.transform.position = position;
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Check("Validation restores all required object references", resources.All(r => r.ConfigurationError() == null));
            Check("All original transform data preserved after reruns", transforms.All(p => p.Key != null && (p.Key.localPosition, p.Key.localRotation, p.Key.localScale) == p.Value));
            int minimum = sample.drops[0].minCount; sample.drops[0].minCount = sample.drops[0].maxCount + 1;
            Check("Invalid inclusive drop range produces explicit configuration error", sample.ConfigurationError() != null);
            sample.drops[0].minCount = minimum;
            SessionState.SetInt("FarmLab.Step04.ResourceCount", resources.Length);
            File.WriteAllText("Logs/Step04-Resources.csv", "kind,name,x,y,maxHits,dropX,dropY\n" + string.Join("\n", resources.OrderBy(r => Step04Setup.Kind(r.gameObject)).ThenBy(r => r.transform.position.x).Select(r =>
                Step04Setup.Kind(r.gameObject) + "," + r.name + "," + r.transform.position.x + "," + r.transform.position.y + "," + r.maxHits + "," + r.dropOffset.x + "," + r.dropOffset.y)));
            Debug.Log("STEP04_DATA_CHECK_COMPLETE resources=" + resources.Length);
        }
    }
}
