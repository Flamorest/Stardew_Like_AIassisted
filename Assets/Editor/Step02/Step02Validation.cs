using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLab.Editor
{
    public static class Step02Validation
    {
        [MenuItem("Tools/Farm Lab/Validate Step 02 data + setup")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != Step02Setup.ScenePath) EditorSceneManager.OpenScene(Step02Setup.ScenePath);
            var oldTransforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .ToDictionary(t=>t,t=>(t.localPosition,t.localRotation,t.localScale));
            var ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            string oldUI=EditorJsonUtility.ToJson(ui);
            Step02Setup.Setup();
            var report=new StringBuilder("# Step 02 Editor / 数据验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n");
            int failures=0;
            void Check(string name,bool passed) { report.AppendLine("- "+(passed ? "PASS" : "FAIL")+": "+name); if(!passed) failures++; }
            Check("Existing transform layout and Step01 UI references preserved",oldTransforms.All(p=>p.Key!=null && (p.Key.localPosition,p.Key.localRotation,p.Key.localScale)==p.Value) && EditorJsonUtility.ToJson(ui)==oldUI);
            var spawner=UnityEngine.Object.FindFirstObjectByType<WorldItemSpawner>();
            var player=GameObject.Find("Player_Blonde");
            Check("Explicit player inventory/spawner links",player.GetComponent<PlayerDropInput>().inventory==ui.inventory && player.GetComponent<PlayerDropInput>().spawner==spawner);
            Check("Prefab uses a trigger, existing icons and FootSorting",spawner.prefab.IsConfigured && spawner.prefab.pickupTrigger.radius>0 && spawner.prefab.visual.GetComponent<FootSorting>()!=null && spawner.prefab.GetComponent<Rigidbody2D>()==null);
            var presets=Step02Setup.PresetNames.Select(name=>spawner.transform.Find(name).GetComponent<WorldItem>()).ToArray();
            Physics2D.SyncTransforms();
            Check("Three valid presets on unobstructed ground outside spawn range",presets.All(w=>w.Item!=null && w.Count>0 && w.Count<=w.Item.maxStack && w.visual.sprite==w.Item.icon &&
                Vector2.Distance(w.transform.position,player.transform.position)>2 && Physics2D.OverlapCircleAll(w.transform.position,.2f).All(c=>c.isTrigger)));

            var temporary=new GameObject("Step02_DataCheck_Owned");
            var bag=temporary.AddComponent<PlayerInventory>(); var wood=Step02Setup.Item("wood"); var stone=Step02Setup.Item("stone");
            bag.AddItem(wood,120); int changes=0; bag.OnChanged+=()=>changes++;
            Check("Exact-slot removal returns definition and never touches first same-kind stack",bag.TryRemoveFromSlot(1,1,out var definition) && definition==wood && bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==20 && changes==1);
            Check("Whole exact-slot removal clears just that slot",bag.TryRemoveFromSlot(1,20,out definition) && definition==wood && bag.GetSlot(1).IsEmpty && bag.GetSlot(0).Count==99 && changes==2);
            Check("Invalid/empty/insufficient/nonpositive removals are atomic",!bag.TryRemoveFromSlot(-1,1,out _) && !bag.TryRemoveFromSlot(24,1,out _) && !bag.TryRemoveFromSlot(1,1,out _) && !bag.TryRemoveFromSlot(0,100,out _) && !bag.TryRemoveFromSlot(0,0,out _) && !bag.TryRemoveFromSlot(0,-1,out _) && bag.GetSlot(0).Count==99 && changes==2);
            var input=temporary.AddComponent<PlayerDropInput>(); input.inventory=bag;
            input.DropSelected(false);
            Check("Missing spawner cannot deduct inventory",bag.GetSlot(0).Count==99 && changes==2);
            var testRoot=new GameObject("Step02_MergeCheck_Owned"); var testSpawner=testRoot.AddComponent<WorldItemSpawner>();
            testSpawner.prefab=spawner.prefab; testSpawner.itemParent=testRoot.transform;
            Vector3 position=new Vector3(40,57,0);
            testSpawner.Spawn(wood,70,position); testSpawner.Spawn(wood,50,position);
            var world=testRoot.GetComponentsInChildren<WorldItem>();
            Check("Same-frame 70 + 50 conserves 120 as 99 + 21",world.Length==2 && world.Sum(w=>w.Count)==120 && world.Select(w=>w.Count).OrderBy(x=>x).SequenceEqual(new[]{21,99}));
            Check("Overflow groups have distinct visible positions",world[0].transform.position!=world[1].transform.position);
            testSpawner.Spawn(stone,2,position);
            Check("Different item definitions do not merge",testRoot.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==wood).Sum(w=>w.Count)==120 && testRoot.GetComponentsInChildren<WorldItem>().Single(w=>w.Item==stone).Count==2);
            testSpawner.Spawn(Step02Setup.Item("test_crystal"),2,position);
            Check("maxStack=1 crystals remain separate",testRoot.GetComponentsInChildren<WorldItem>().Count(w=>w.Item.id=="test_crystal" && w.Count==1)==2);
            Check("World visuals normalize source sizes; root trigger scale stays 1",testRoot.GetComponentsInChildren<WorldItem>().All(w=>w.transform.localScale==Vector3.one && Mathf.Max(w.visual.bounds.size.x,w.visual.bounds.size.y)<=w.visualSize+.01f));
            testSpawner.Spawn(wood,1,position+Vector3.right*1.5f);
            Check("Merge range uses stack centers, not the pickup trigger's larger radius",testRoot.GetComponentsInChildren<WorldItem>().Count(w=>w.Item==wood)==3 && testRoot.GetComponentsInChildren<WorldItem>().Where(w=>w.Item==wood).Sum(w=>w.Count)==121);
            UnityEngine.Object.DestroyImmediate(testRoot); UnityEngine.Object.DestroyImmediate(temporary);

            var probe=new GameObject("Step02_IdempotencyProbe_Owned"); probe.transform.position=new Vector3(6,8,9);
            int originalCount=presets[0].Count;
            presets[0].Initialize(wood,originalCount==99 ? 98 : originalCount+1);
            int editedCount=presets[0].Count;
            string prefabGUID=AssetDatabase.AssetPathToGUID(Step02Setup.PrefabPath);
            Step02Setup.Setup(); Step02Setup.Setup();
            Check("Repeated setup preserves manual object, edited preset count and prefab GUID",probe!=null && probe.transform.position==new Vector3(6,8,9) && presets[0].Count==editedCount && AssetDatabase.AssetPathToGUID(Step02Setup.PrefabPath)==prefabGUID);
            Check("One spawner/input/inventory/EventSystem and exactly three presets",UnityEngine.Object.FindObjectsByType<WorldItemSpawner>(FindObjectsSortMode.None).Length==1 &&
                player.GetComponents<PlayerDropInput>().Length==1 && UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && spawner.GetComponentsInChildren<WorldItem>().Length==3);
            Check("Step01 UI state/configuration remains intact",EditorJsonUtility.ToJson(ui)==oldUI && ui.bagSlots.Length==24 && ui.hotbarSlots.Length==8);
            presets[0].Initialize(wood,originalCount); PrefabUtility.RecordPrefabInstancePropertyModifications(presets[0]);
            UnityEngine.Object.DestroyImmediate(probe);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            File.WriteAllText("Assets/Docs/Step02/VALIDATION.md",report.ToString()); AssetDatabase.Refresh();
            if(failures>0) throw new InvalidOperationException("Step02 data/editor failures="+failures);
            Debug.Log("STEP02_DATA_VALIDATION_PASSED");
        }
    }
}
