using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLab.Editor
{
    public static class Step01Validation
    {
        [MenuItem("Tools/Farm Lab/Validate Step 01 data + setup")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Run the data checks outside Play Mode.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Step01Setup.Setup();
            var report = new StringBuilder("# Step 01 Unity 数据与配置验证\n\nUnity " + Application.unityVersion + " / " + DateTime.UtcNow.ToString("u") + " UTC\n\n");
            int failures = 0;
            void Check(string label, bool result)
            { report.AppendLine("- " + (result ? "PASS" : "FAIL") + ": " + label); if (!result) failures++; }
            var items = Step01Setup.ItemIds.Select(id => AssetDatabase.LoadAssetAtPath<ItemDefinition>(Step01Setup.ItemFolder+id+".asset")).ToArray();
            Check("Seven configured unique stable IDs and icons",items.All(i=>i!=null && i.icon!=null && i.maxStack>=1) && items.Select(i=>i.id).Distinct().Count()==7);
            var temporary = new GameObject("Step01_DataCheck_Temporary");
            var bag = temporary.AddComponent<PlayerInventory>();
            var wood = items[0]; var stone = items[1]; var crystal = items[6];
            int events = 0; bag.OnChanged += () => events++;
            Check("Starts empty", Enumerable.Range(0,24).All(i=>bag.GetSlot(i).IsEmpty));
            Check("120 wood -> 99 + 21; one event",bag.AddItem(wood,120)==0 && bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==21 && events==1);
            Check("Full target merge retains surplus",bag.Transfer(0,1) && bag.GetSlot(0).Count==21 && bag.GetSlot(1).Count==99);
            Check("Whole stack moves to empty cell 23",bag.Transfer(1,23) && bag.GetSlot(1).IsEmpty && bag.GetSlot(23).Count==99);
            bag.AddItem(stone,18);
            Check("Different items swap",bag.Transfer(0,1) && bag.GetSlot(0).Item==stone && bag.GetSlot(1).Item==wood);
            string snapshot = Snapshot(bag); int before = events;
            Check("Self/out-of-range/empty source are no-ops",!bag.Transfer(0,0) && !bag.Transfer(-1,0) && !bag.Transfer(0,24) && !bag.Transfer(10,0) && Snapshot(bag)==snapshot && events==before);
            bag.Clear(); bag.AddItem(wood,5);
            Check("Odd half split -> 3 + 2",bag.Transfer(0,23,true) && bag.GetSlot(0).Count==3 && bag.GetSlot(23).Count==2);
            Check("Half split merges into matching stack",bag.Transfer(23,0,true) && bag.GetSlot(0).Count==4 && bag.GetSlot(23).Count==1);
            snapshot=Snapshot(bag); before=events;
            Check("Count one does not split",!bag.Transfer(23,1,true) && Snapshot(bag)==snapshot && events==before);
            bag.AddItem(stone,2); snapshot=Snapshot(bag);
            Check("Half split never swaps different items",!bag.Transfer(0,1,true) && Snapshot(bag)==snapshot);
            Check("Sufficient remove succeeds",bag.TryRemoveItem(wood,5) && Enumerable.Range(0,24).All(i=>bag.GetSlot(i).Item!=wood));
            snapshot=Snapshot(bag); before=events;
            Check("Insufficient remove is atomic",!bag.TryRemoveItem(stone,3) && Snapshot(bag)==snapshot && events==before);
            Check("Nonpositive/null input has no effect",bag.AddItem(wood,-1)==0 && bag.AddItem(null,7)==7 && !bag.TryRemoveItem(stone,0) && Snapshot(bag)==snapshot);
            bag.Clear(); bag.AddItem(wood,10); bag.Transfer(0,5); bag.AddItem(wood,100);
            Check("Existing stack filled before empty slot",bag.GetSlot(5).Count==99 && bag.GetSlot(0).Count==11);
            bag.Clear();
            Check("Full bag returns overflow",bag.AddItem(wood,24*99+7)==7 && Enumerable.Range(0,24).All(i=>bag.GetSlot(i).Count==99));
            snapshot=Snapshot(bag); before=events;
            Check("Full stack merge/split and full add preserve state",!bag.Transfer(0,1) && !bag.Transfer(0,1,true) && bag.AddItem(wood,5)==5 && Snapshot(bag)==snapshot && events==before);
            bag.TryRemoveItem(wood,1);
            Check("Partial capacity returns precise remaining",bag.AddItem(wood,3)==2 && bag.GetSlot(0).Count==99);
            bag.Clear();
            Check("maxStack=1 uses 24 independent cells",bag.AddItem(crystal,30)==6 && Enumerable.Range(0,24).All(i=>bag.GetSlot(i).Item==crystal && bag.GetSlot(i).Count==1));
            bag.Clear();
            var random = new System.Random(101);
            bool invariant = true;
            for (int n=0;n<400;n++)
            {
                var item = random.Next(2)==0 ? wood : stone;
                int count = random.Next(1,160); long a=Total(bag,wood), b=Total(bag,stone);
                switch (random.Next(3))
                {
                    case 0: int left=bag.AddItem(item,count); if (item==wood) a+=count-left; else b+=count-left; break;
                    case 1: if (bag.TryRemoveItem(item,count)) { if (item==wood) a-=count; else b-=count; } break;
                    default: bag.Transfer(random.Next(24),random.Next(24),random.Next(2)==0); break;
                }
                invariant &= a==Total(bag,wood) && b==Total(bag,stone) && Enumerable.Range(0,24).All(i=>{
                    var slot=bag.GetSlot(i); return slot.IsEmpty ? slot.Item==null && slot.Count==0 : slot.Count>0 && slot.Count<=slot.Item.maxStack;
                });
            }
            Check("400 deterministic mixed operations conserve counts and stack limits",invariant);
            UnityEngine.Object.DestroyImmediate(temporary);

            // Probe is test-owned; repeated setup must preserve unrelated layout objects and asset GUIDs.
            var probe = new GameObject("Step01_Validation_LayoutProbe"); probe.transform.position=new Vector3(7,8,9);
            var guids=Step01Setup.ItemIds.Select(id=>AssetDatabase.AssetPathToGUID(Step01Setup.ItemFolder+id+".asset")).ToArray();
            Step01Setup.Setup(); Step01Setup.Setup();
            Check("Repeated setup preserves manual layout",probe!=null && probe.transform.position==new Vector3(7,8,9));
            Check("Repeated setup retains ItemDefinition GUIDs",guids.SequenceEqual(Step01Setup.ItemIds.Select(id=>AssetDatabase.AssetPathToGUID(Step01Setup.ItemFolder+id+".asset"))));
            Check("One player inventory / Canvas / EventSystem",UnityEngine.Object.FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1);
            var ui=UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            Check("24 bag + 8 hotbar views share a single inventory",ui.bagSlots.Length==24 && ui.hotbarSlots.Length==8 && ui.inventory==GameObject.Find("Player_Blonde").GetComponent<PlayerInventory>());
            Check("Game scene is first; Step00 scene remains",EditorBuildSettings.scenes[0].path==Step01Setup.ScenePath && EditorBuildSettings.scenes.Any(s=>s.path==Step00Builder.ScenePath));
            UnityEngine.Object.DestroyImmediate(probe);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            File.WriteAllText("Assets/Docs/Step01/VALIDATION.md",report.ToString()); AssetDatabase.Refresh();
            if (failures>0) throw new InvalidOperationException("Step01 validation failures="+failures);
            Debug.Log("STEP01_DATA_VALIDATION_PASSED");
        }
        static long Total(PlayerInventory bag, ItemDefinition item) => Enumerable.Range(0,24).Where(i=>bag.GetSlot(i).Item==item).Sum(i=>(long)bag.GetSlot(i).Count);
        static string Snapshot(PlayerInventory bag) => string.Join(";",Enumerable.Range(0,24).Select(i=>(bag.GetSlot(i).Item==null ? "empty" : bag.GetSlot(i).Item.id)+":"+bag.GetSlot(i).Count));
    }
}
