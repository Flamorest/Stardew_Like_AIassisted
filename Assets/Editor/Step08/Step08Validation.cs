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
    public static class Step08Validation
    {
        static StringBuilder report;
        [MenuItem("Tools/Farm Lab/Validate Step 08")]
        public static void Run()
        {
            Step08Setup.Setup();
            report = new StringBuilder("# Step08 原生 Editor / 数据验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n数据测试调用公开 API；真实 E/鼠标另见 Play 报告。\n\n");
            var station = UnityEngine.Object.FindFirstObjectByType<CraftingStation>(); var ui = station.craftingUI;
            Check("One wired station, four valid unique recipe IDs and non-tool products",UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1 &&
                station.ConfigurationError()==null && station.recipes.Select(r=>r.id).Distinct().Count()==4 && station.recipes.All(r=>r.result.toolKind==ToolKind.None && r.result.maxStack==99));
            var definitions=AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/Data/Items"}).Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Check("21 item IDs unique; existing wood/stone/fiber assets reused",definitions.Length==21 && definitions.Select(i=>i.id).Distinct().Count()==21 &&
                station.recipes.Take(3).Select(r=>r.ingredients[0].item).SequenceEqual(new[]{Step08Setup.Item("wood"),Step08Setup.Item("stone"),Step08Setup.Item("fiber")}));
            Check("Four recipe costs and multilevel toolbox dependencies match specification",station.recipes.Take(3).Select(r=>r.ingredients[0].amount).SequenceEqual(new[]{3,3,4}) &&
                station.recipes[3].ingredients[0].item==station.recipes[0].result && station.recipes[3].ingredients[0].amount==2 &&
                station.recipes[3].ingredients[1].item==station.recipes[1].result && station.recipes[3].ingredients[1].amount==1 && station.recipes.All(r=>r.resultCount==1));
            Check("Original Canvas/EventSystem/bag/hotbar/storage reused; default panels closed",ui.inventoryUI.craftingUI==ui && !ui.IsOpen && !ui.inventoryUI.IsOpen && !ui.inventoryUI.storageUI.IsOpen &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 &&
                ui.inventoryUI.bagSlots.Length==24 && ui.inventoryUI.hotbarSlots.Length==8 && ui.recipeButtons.Length==4);
            Physics2D.SyncTransforms();
            Check("Workbench at inspected clear grass gap, outside 96-cell farm and existing roads",station.transform.position==new Vector3(34,66) &&
                !UnityEngine.Object.FindFirstObjectByType<FarmField>().Contains(new Vector3Int(34,66,0)) && !station.inventory.GetComponent<PlayerToolController>().grid.transform.Find("Paths").GetComponent<Tilemap>().HasTile(new Vector3Int(34,66,0)));
            Vector2 stance=(Vector2)station.transform.position+Vector2.down*1.1f;
            Check("Workbench has clear south approach and original E target collider",Physics2D.OverlapBoxAll(stance+Vector2.up*.2f,new Vector2(.67f,.42f),0).All(c=>c.isTrigger) &&
                Physics2D.OverlapCircleAll(stance+Vector2.up,.55f).Any(c=>c.GetComponent<IInteractable>()==station) && station.GetComponent<StorageChest>()==null);
            var sleep=UnityEngine.Object.FindFirstObjectByType<SleepInteractable>(); Vector2 sleepPoint=Step05Setup.SleepApproach(sleep)+Vector2.up;
            var nearest=Physics2D.OverlapCircleAll(sleepPoint,.55f).Where(c=>c.GetComponent<IInteractable>()!=null).OrderBy(c=>((Vector2)c.transform.position-sleepPoint).sqrMagnitude).First();
            Check("Sleep remains nearest at original door; both storage IDs/positions retained",nearest.GetComponent<SleepInteractable>()==sleep &&
                GameObject.Find("StorageChest_Farm").transform.position==new Vector3(23,64) && GameObject.Find("StorageChest_Beach").transform.position==new Vector3(69,25) &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).Select(c=>c.chestId).OrderBy(x=>x).SequenceEqual(new[]{"chest_beach","chest_farm"}));
            Check("All 58 resources, four NPCs and original 12x8 field retained",UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Count(n=>n.gameObject.name.StartsWith("NPC_"))==4 &&
                UnityEngine.Object.FindFirstObjectByType<FarmField>().width==12 && UnityEngine.Object.FindFirstObjectByType<FarmField>().height==8);
            DataChecks(station);
            int count=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            Vector3 position=station.transform.position;var rect=(RectTransform)ui.panel.transform;Vector2 panelPosition=rect.anchoredPosition;float distance=ui.closeDistance;
            int cost=station.recipes[0].ingredients[0].amount;string oldBag=EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform),oldStorage=EditorJsonUtility.ToJson(ui.inventoryUI.storageUI);
            string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(station.recipes[0]));
            try
            {
                station.transform.position+=Vector3.right*.125f;rect.anchoredPosition+=Vector2.down*4;ui.closeDistance=4;
                var ingredient=station.recipes[0].ingredients[0];ingredient.amount=7;station.recipes[0].ingredients[0]=ingredient;
                Step08Setup.Setup();Step08Setup.Setup();
                Check("Setup twice preserves workbench pose, UI placement/distance, recipe cost and GUID",station.transform.position==position+Vector3.right*.125f &&
                    rect.anchoredPosition==panelPosition+Vector2.down*4 && ui.closeDistance==4 && station.recipes[0].ingredients[0].amount==7 &&
                    AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(station.recipes[0]))==guid);
                Check("Setup adds no duplicates and leaves original bag/storage configuration intact",count==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length &&
                    EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform)==oldBag && EditorJsonUtility.ToJson(ui.inventoryUI.storageUI)==oldStorage);
            }
            finally
            {
                station.transform.position=position;rect.anchoredPosition=panelPosition;ui.closeDistance=distance;
                var ingredient=station.recipes[0].ingredients[0];ingredient.amount=cost;station.recipes[0].ingredients[0]=ingredient;
                PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);EditorUtility.SetDirty(station.recipes[0]);EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP08_DATA_CHECK_COMPLETE");
        }
        static void Check(string label,bool passed)
        {
            report.AppendLine("- "+(passed?"PASS":"FAIL")+": "+label);File.WriteAllText("Assets/Docs/Step08/VALIDATION.md",report.ToString());
            if(!passed)throw new InvalidOperationException(label);
        }
        static int Count(InventorySlots slots,ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>slots.GetSlot(i).Item==item).Sum(i=>slots.GetSlot(i).Count);
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static void DataChecks(CraftingStation source)
        {
            var owned=new GameObject("Step08_OwnedDataCheck");var bag=owned.AddComponent<PlayerInventory>();var station=owned.AddComponent<CraftingStation>();
            station.inventory=bag;station.craftingUI=source.craftingUI;station.recipes=source.recipes;
            var variant=UnityEngine.Object.Instantiate(source.recipes[0]);
            try
            {
                var wood=Step08Setup.Item("wood");var stone=Step08Setup.Item("stone");var fiber=Step08Setup.Item("fiber");var crystal=Step08Setup.Item("test_crystal");
                var plank=source.recipes[0];var brick=source.recipes[1];var rope=source.recipes[2];var toolbox=source.recipes[3];
                var slots=bag.Slots;int events=0;bag.OnChanged+=()=>events++;
                var copy=slots.Clone();copy.AddItem(wood,5);
                Check("Clone has independent slots and no copied UI/event subscriptions",Count(slots,wood)==0 && Count(copy,wood)==5 && events==0);
                slots.CopyFrom(copy);
                Check("CopyFrom preserves original object/subscriptions and notifies once",bag.Slots==slots && Count(slots,wood)==5 && events==1);
                slots.CopyFrom(copy);slots.CopyFrom(slots);Check("Identical/self snapshot commit is a no-op",events==1);
                int before=events;
                Check("5 wood crafts to2 wood +1 plank with exactly one commit event",station.TryCraft(plank) && Count(slots,wood)==2 && Count(slots,plank.result)==1 && events==before+1);
                string state=Snapshot(slots);before=events;
                Check("Second craft fails atomically with insufficient materials and no event",!station.TryCraft(plank) && Snapshot(slots)==state && events==before);
                bag.Clear();bag.AddItem(wood,4);bag.Transfer(0,23,true);before=events;
                Check("Ingredients spread 2+2 across slots combine correctly",station.TryCraft(plank) && Count(slots,wood)==1 && Count(slots,plank.result)==1 && events==before+1);
                bag.Clear();bag.AddItem(wood,6);bag.AddItem(stone,3);
                Check("Multilevel chain makes two planks, one brick, then one toolbox",station.TryCraft(plank) && station.TryCraft(plank) && station.TryCraft(brick) && station.TryCraft(toolbox) &&
                    Count(slots,wood)==0 && Count(slots,stone)==0 && Count(slots,plank.result)==0 && Count(slots,brick.result)==0 && Count(slots,toolbox.result)==1);
                bag.Clear();bag.AddItem(fiber,4);Check("Fiber4 makes exactly one rope",station.TryCraft(rope) && Count(slots,fiber)==0 && Count(slots,rope.result)==1);
                bag.Clear();bag.AddItem(plank.result,2);state=Snapshot(slots);before=events;
                Check("Multi-ingredient failure after trial debit leaves every real slot unchanged",!station.TryCraft(toolbox) && Snapshot(slots)==state && events==before);
                bag.Clear();bag.AddItem(wood,3);bag.AddItem(crystal,23);
                Check("Full bag succeeds by reusing fully consumed ingredient slot",station.TryCraft(plank) && bag.GetSlot(0).Item==plank.result && Count(slots,crystal)==23);
                bag.Clear();bag.AddItem(wood,4);bag.AddItem(plank.result,98);bag.AddItem(crystal,22);
                Check("Full bag succeeds into existing product stack without empty slots",station.TryCraft(plank) && Count(slots,wood)==1 && Count(slots,plank.result)==99 && Count(slots,crystal)==22);
                bag.Clear();bag.AddItem(wood,4);bag.AddItem(plank.result,99);bag.AddItem(crystal,22);state=Snapshot(slots);before=events;
                Check("Full result stack rejects craft without losing ingredients or notifying",!station.TryCraft(plank) && !station.CanCraft(plank,out var reason) && reason=="Not enough bag space" && Snapshot(slots)==state && events==before);
                bag.Clear();bag.AddItem(wood,4);bag.AddItem(plank.result,98);bag.AddItem(crystal,22);variant.resultCount=2;state=Snapshot(slots);before=events;
                Check("Partial result addition in trial is discarded when whole yield cannot fit",!station.TryCraft(variant) && Snapshot(slots)==state && events==before);
                bag.Clear();bag.AddItem(wood,3);variant.resultCount=1;variant.ingredients=new[]{new CraftingRecipe.Ingredient{item=wood,amount=2},new CraftingRecipe.Ingredient{item=wood,amount=2}};state=Snapshot(slots);before=events;
                Check("Repeated ingredient rows aggregate via sequential trial removals, failure atomic",!station.TryCraft(variant) && Snapshot(slots)==state && events==before);
                variant.resultCount=0;Check("Invalid/nonpositive recipe rejected before real mutation",!station.TryCraft(variant) && !station.TryCraft(null) && Snapshot(slots)==state && events==before);
                bag.Clear();bag.AddItem(wood,30);before=events;int successes=0;
                for(int i=0;i<25;i++)if(station.TryCraft(plank))successes++;
                Check("25 rapid synchronous attempts yield exactly10 crafts, no negative/duplicate counts",successes==10 && Count(slots,wood)==0 && Count(slots,plank.result)==10 && events==before+10);
                var chest=new InventorySlots();chest.AddItem(wood,99);bag.Clear();state=Snapshot(chest);
                Check("Separate chest stock never supplies player craft",!station.TryCraft(plank) && Snapshot(chest)==state && Count(slots,plank.result)==0);
            }
            finally { UnityEngine.Object.DestroyImmediate(variant);UnityEngine.Object.DestroyImmediate(owned); }
        }
    }
}
