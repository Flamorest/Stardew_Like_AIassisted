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
    public static class Step07Validation
    {
        static StringBuilder report;
        [MenuItem("Tools/Farm Lab/Validate Step 07")]
        public static void Run()
        {
            Step07Setup.Setup();
            report = new StringBuilder("# Step07 原生 Editor / 数据验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n数据测试调用公开 API；场景检查不冒充真实 E/鼠标输入。\n\n");
            var storage = UnityEngine.Object.FindFirstObjectByType<StorageUI>(); var ui = storage.inventoryUI;
            var chests = UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None);
            Check("Two independent empty 24-slot chests, unique IDs and one StorageUI",chests.Length==2 && chests.Select(c=>c.chestId).Distinct().Count()==2 &&
                chests.All(c=>c.storageUI==storage && Empty(c.Slots)) && chests[0].Slots!=chests[1].Slots && chests.All(c=>c.Slots!=ui.inventory.Slots) && !storage.IsOpen);
            Check("Original Canvas/EventSystem and original bag/hotbar reused",UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2 &&
                UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && storage.chestSlots.Length==24 && ui.bagSlots.Length==24 && ui.hotbarSlots.Length==8 &&
                storage.chestSlots.All(v=>v.isChest && v.owner==ui) && ui.bagSlots.All(v=>!v.isChest));
            Physics2D.SyncTransforms();
            Check("Both converted original Crates retain collider, FootSorting, sprite and scale",chests.All(c=>c.GetComponent<BoxCollider2D>().size==new Vector2(1.4f,.5f) &&
                c.GetComponent<FootSorting>()!=null && c.GetComponent<SpriteRenderer>().sprite!=null && c.transform.localScale==Vector3.one));
            Check("Farm/Beach coordinates match inspected existing Crates",GameObject.Find("StorageChest_Farm").transform.position==new Vector3(23,64) &&
                GameObject.Find("StorageChest_Beach").transform.position==new Vector3(69,25));
            Check("Both chests have a clear reachable south stance and original E target detection",chests.All(c=>{
                Vector2 stance=(Vector2)c.transform.position+Vector2.down*1.1f;
                return Physics2D.OverlapBoxAll(stance+Vector2.up*.2f,new Vector2(.67f,.42f),0).All(b=>b.isTrigger) &&
                    Physics2D.OverlapCircleAll(stance+Vector2.up,.55f).Any(b=>b.GetComponent<IInteractable>()==c);
            }));
            var sleep=UnityEngine.Object.FindFirstObjectByType<SleepInteractable>();Vector2 sleepPoint=Step05Setup.SleepApproach(sleep)+Vector2.up;
            var target=Physics2D.OverlapCircleAll(sleepPoint,.55f).Where(c=>c.GetComponent<IInteractable>()!=null).OrderBy(c=>((Vector2)c.transform.position-sleepPoint).sqrMagnitude).First();
            Check("Original farmhouse sleep target remains nearest interactable",target.GetComponent<SleepInteractable>()==sleep);
            Check("96-cell farmland, clock and all 58 gatherables retained",UnityEngine.Object.FindFirstObjectByType<FarmField>().width==12 &&
                UnityEngine.Object.FindFirstObjectByType<FarmField>().height==8 && UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1);
            DataChecks();
            int count=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            var farm=GameObject.Find("StorageChest_Farm").GetComponent<StorageChest>();string id=farm.chestId;Vector3 position=farm.transform.position;
            var rect=(RectTransform)storage.panel.transform;Vector2 uiPosition=rect.anchoredPosition;float distance=storage.closeDistance;
            string oldBag=EditorJsonUtility.ToJson(ui.panel.transform);
            try
            {
                farm.chestId="manual_farm_id";farm.transform.position+=Vector3.right*.125f;rect.anchoredPosition+=Vector2.up*4;storage.closeDistance=4;
                PrefabUtility.RecordPrefabInstancePropertyModifications(farm.transform);
                Step07Setup.Setup();Step07Setup.Setup();
                Check("Setup twice preserves edited chest ID/position, UI layout and distance",farm.chestId=="manual_farm_id" && farm.transform.position==position+Vector3.right*.125f &&
                    rect.anchoredPosition==uiPosition+Vector2.up*4 && storage.closeDistance==4);
                Check("Setup creates no duplicate UI/chests and never rearranges original bag in Edit Mode",count==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length &&
                    EditorJsonUtility.ToJson(ui.panel.transform)==oldBag);
            }
            finally
            {
                farm.chestId=id;farm.transform.position=position;rect.anchoredPosition=uiPosition;storage.closeDistance=distance;
                PrefabUtility.RecordPrefabInstancePropertyModifications(farm.transform);EditorUtility.SetDirty(farm);EditorUtility.SetDirty(storage);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP07_DATA_CHECK_COMPLETE");
        }
        static void Check(string name,bool passed)
        {
            report.AppendLine("- "+(passed?"PASS":"FAIL")+": "+name);File.WriteAllText("Assets/Docs/Step07/VALIDATION.md",report.ToString());
            if(!passed)throw new InvalidOperationException(name);
        }
        static bool Empty(InventorySlots slots)=>Enumerable.Range(0,24).All(i=>slots.GetSlot(i).IsEmpty);
        static long Total(InventorySlots slots,ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>slots.GetSlot(i).Item==item).Sum(i=>(long)slots.GetSlot(i).Count);
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static void DataChecks()
        {
            var go=new GameObject("Step07_OwnedDataCheck");var bag=go.AddComponent<PlayerInventory>();
            try
            {
                var wood=Step02Setup.Item("wood");var stone=Step02Setup.Item("stone");var crystal=Step02Setup.Item("test_crystal");
                int events=0;bag.OnChanged+=()=>events++;
                Check("Player AddItem preserves 120 -> 99+21, overflow return and one event",bag.AddItem(wood,120)==0 && bag.GetSlot(0).Count==99 && bag.GetSlot(1).Count==21 && events==1);
                Check("Player same-container full merge and whole move retain API",bag.Transfer(0,1) && bag.GetSlot(0).Count==21 && bag.GetSlot(1).Count==99 && bag.Transfer(1,23) && bag.GetSlot(23).Count==99);
                string before=Snapshot(bag.Slots);int changes=events;
                Check("Self/invalid/empty and insufficient removal do not notify or mutate",!bag.Transfer(0,0) && !bag.Transfer(-1,0) && !bag.Transfer(0,24) && !bag.Transfer(2,0) &&
                    !bag.TryRemoveItem(wood,121) && !bag.TryRemoveFromSlot(0,22,out _) && Snapshot(bag.Slots)==before && events==changes);
                Check("SelectedHotbar preserves one notification for change, none for same/invalid",Select());
                bool Select(){int e=events;bag.SelectHotbar(3);bag.SelectHotbar(3);bag.SelectHotbar(8);return bag.SelectedHotbar==3 && events==e+1;}
                Check("Player precise slot removal returns original definition",bag.TryRemoveFromSlot(23,1,out var removed) && removed==wood && bag.GetSlot(23).Count==98);
                bag.Clear();bag.AddItem(wood,5);bag.Transfer(0,23,true);
                Check("Player odd split remains 3+2; cross-slot remove stays atomic",bag.GetSlot(0).Count==3 && bag.GetSlot(23).Count==2 && bag.TryRemoveItem(wood,5) && Empty(bag.Slots));
                bag.Clear();Check("Full capacity and maxStack=1 still report exact remainder",bag.AddItem(crystal,30)==6 && Enumerable.Range(0,24).All(i=>bag.GetSlot(i).Count==1));
                bag.Clear();bag.AddItem(wood,24*99);bag.TryRemoveItem(wood,1);
                Check("Partial AddItem returns exact unaccepted amount",bag.AddItem(wood,3)==2 && Total(bag.Slots,wood)==24*99);
                bag.Clear();changes=events;before=Snapshot(bag.Slots);
                Check("Null/nonpositive operations keep old no-op semantics",bag.AddItem(null,7)==7 && bag.AddItem(wood,-1)==0 && !bag.TryRemoveItem(wood,0) && !bag.TryRemoveFromSlot(-1,1,out _) &&
                    Snapshot(bag.Slots)==before && events==changes);
                var a=bag.Slots;var b=new InventorySlots();var c=new InventorySlots();
                a.AddItem(wood,5);b.AddItem(wood,98);int ae=0,be=0;bool atomic=true;
                a.OnChanged+=WatchA;b.OnChanged+=WatchB;
                void WatchA(){ae++;atomic &= Total(a,wood)+Total(b,wood)==103;}
                void WatchB(){be++;atomic &= Total(a,wood)+Total(b,wood)==103;}
                Check("Cross merge accepts only one and commits both sides before one event each",InventorySlots.Transfer(a,0,b,0) && a.GetSlot(0).Count==4 && b.GetSlot(0).Count==99 && ae==1 && be==1 && atomic);
                a.OnChanged-=WatchA;b.OnChanged-=WatchB;
                a.Clear();b.Clear();a.AddItem(wood,5);b.AddItem(stone,18);
                Check("Whole different-item transfer swaps stacks",InventorySlots.Transfer(a,0,b,0) && a.GetSlot(0).Item==stone && a.GetSlot(0).Count==18 && b.GetSlot(0).Item==wood && b.GetSlot(0).Count==5);
                before=Snapshot(a)+Snapshot(b);
                Check("Half split cannot swap different items",!InventorySlots.Transfer(a,0,b,0,true) && before==Snapshot(a)+Snapshot(b));
                a.Clear();b.Clear();a.AddItem(wood,5);InventorySlots.Transfer(a,0,b,0,true);
                Check("Cross odd split gives source3/target2",a.GetSlot(0).Count==3 && b.GetSlot(0).Count==2);
                a.Clear();b.Clear();a.AddItem(wood,5);b.AddItem(wood,98);InventorySlots.Transfer(a,0,b,0,true);
                Check("Half split into one remaining capacity moves only one",a.GetSlot(0).Count==4 && b.GetSlot(0).Count==99);
                a.Clear();b.Clear();a.AddItem(wood,120);b.AddItem(wood,98);
                Check("Quick transfer fills matching stack before new empty slot",InventorySlots.QuickTransfer(a,0,b)==99 && a.GetSlot(0).IsEmpty && b.GetSlot(0).Count==99 && b.GetSlot(1).Count==98);
                b.Clear();b.AddItem(crystal,23);b.AddItem(wood,98);before=Snapshot(a)+Snapshot(b);
                Check("Quick transfer partial capacity leaves exact surplus",InventorySlots.QuickTransfer(a,1,b)==1 && a.GetSlot(1).Count==20 && b.GetSlot(23).Count==99);
                before=Snapshot(a)+Snapshot(b);changes=events;
                Check("Full target / same-container quick / single-item half are no-ops",InventorySlots.QuickTransfer(a,1,b)==0 && InventorySlots.QuickTransfer(a,1,a)==0 &&
                    !InventorySlots.Transfer(b,0,a,2,true) && before==Snapshot(a)+Snapshot(b) && changes==events);
                a.Clear();b.Clear();var random=new System.Random(707);var all=new[]{a,b,c};bool invariant=true;
                for(int n=0;n<500;n++)
                {
                    var item=random.Next(2)==0?wood:stone;long total=all.Sum(s=>Total(s,item));var source=all[random.Next(3)];var target=all[random.Next(3)];int amount=random.Next(1,160);
                    switch(random.Next(4))
                    {
                        case 0:total+=amount-source.AddItem(item,amount);break;
                        case 1:if(source.TryRemoveItem(item,amount))total-=amount;break;
                        case 2:InventorySlots.Transfer(source,random.Next(24),target,random.Next(24),random.Next(2)==0);break;
                        default:InventorySlots.QuickTransfer(source,random.Next(24),target);break;
                    }
                    invariant &= total==all.Sum(s=>Total(s,item)) && all.All(s=>Enumerable.Range(0,24).All(i=>{
                        var slot=s.GetSlot(i);return slot.IsEmpty ? slot.Count==0 && slot.Item==null : slot.Count>0 && slot.Count<=slot.Item.maxStack;
                    }));
                }
                Check("500 deterministic operations across three independent containers conserve totals and limits",invariant);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
