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
    public static class Step09Validation
    {
        static StringBuilder report;
        [MenuItem("Tools/Farm Lab/Validate Step 09")]
        public static void Run()
        {
            Step09Setup.Setup();
            report = new StringBuilder("# Step09 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n此报告直接调用公开 API；真实输入另见 PLAYMODE_VALIDATION。\n\n");
            var station = UnityEngine.Object.FindFirstObjectByType<ShopStation>(); var ui = station.shopUI;
            var all = AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/Data/Items"}).Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            Check("One wallet/station/catalog/UI, original 21 unique item IDs",UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<ShopStation>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<ShopUI>(FindObjectsSortMode.None).Length==1 &&
                AssetDatabase.FindAssets("t:ShopCatalog").Length==1 && all.Length==21 && all.Select(i=>i.id).Distinct().Count()==21 && station.ConfigurationError()==null);
            Check("16 original item references and exact 4 buy / 12 sell prices",station.catalog.entries.Select(e=>e.item).SequenceEqual(Step09Setup.Ids.Select(Step09Setup.Item)) &&
                station.catalog.entries.Select(e=>e.buyPrice).SequenceEqual(Step09Setup.BuyPrices) && station.catalog.entries.Select(e=>e.sellPrice).SequenceEqual(Step09Setup.SellPrices));
            Check("300G initial wallet on original player; original Canvas/EventSystem and all panels closed",station.wallet.initialCoins==300 && station.wallet.gameObject==station.inventory.gameObject &&
                ui.inventoryUI.shopUI==ui && !ui.IsOpen && !ui.inventoryUI.IsOpen && !ui.inventoryUI.storageUI.IsOpen && !ui.inventoryUI.craftingUI.IsOpen &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1);
            Physics2D.SyncTransforms(); var building = GameObject.Find("FishShop");
            Vector2 stance = new Vector2(73.5f,23.9f), point = stance+Vector2.up;
            var targets = Physics2D.OverlapCircleAll(point,.55f).Where(c=>c.GetComponent<IInteractable>()!=null).ToArray();
            Check("Original FishShop sprite/solid collider retained, small nonblocking door child at73.5,25",building.transform.position==new Vector3(75,25) &&
                station.transform.parent==building.transform && station.transform.position==new Vector3(73.5f,25) && station.GetComponent<CircleCollider2D>().isTrigger &&
                building.GetComponent<SpriteRenderer>().sprite.name=="FishShop" && building.GetComponent<BoxCollider2D>().size==new Vector2(8.7f,2.8f));
            Check("South door stance walkable and Shop is the only E target; no NPC/chest ambiguity",Physics2D.OverlapBoxAll(stance+Vector2.up*.2f,new Vector2(.67f,.42f),0).All(c=>c.isTrigger) &&
                targets.Length==1 && targets[0].GetComponent<ShopStation>()==station);
            Check("All prior systems retain counts/positions",UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 &&
                UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Count(n=>n.name.StartsWith("NPC_"))==4 &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1 &&
                GameObject.Find("StorageChest_Beach").transform.position==new Vector3(69,25) && UnityEngine.Object.FindFirstObjectByType<FarmField>().width==12);
            DataChecks(station);
            int count=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            var rect=(RectTransform)ui.panel.transform; var pos=station.transform.localPosition;var uiPos=rect.anchoredPosition;float distance=ui.closeDistance;
            int coins=station.wallet.initialCoins;var entry=station.catalog.entries[0];string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(station.catalog));
            string bag=EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform);
            try
            {
                station.transform.localPosition+=Vector3.right*.125f;rect.anchoredPosition+=Vector2.down*4;ui.closeDistance=4;station.wallet.initialCoins=777;
                var modified=entry;modified.buyPrice=23;station.catalog.entries[0]=modified;EditorUtility.SetDirty(station.catalog);
                Step09Setup.Setup();Step09Setup.Setup();
                Check("Setup twice preserves edited door/UI/distance/initial coins/price/GUID",station.transform.localPosition==pos+Vector3.right*.125f && rect.anchoredPosition==uiPos+Vector2.down*4 &&
                    ui.closeDistance==4 && station.wallet.initialCoins==777 && station.catalog.entries[0].buyPrice==23 && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(station.catalog))==guid);
                Check("Setup creates no duplicates and preserves original SATCHEL transform",count==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length &&
                    EditorJsonUtility.ToJson(ui.inventoryUI.panel.transform)==bag);
            }
            finally
            {
                station.transform.localPosition=pos;rect.anchoredPosition=uiPos;ui.closeDistance=distance;station.wallet.initialCoins=coins;station.catalog.entries[0]=entry;
                EditorUtility.SetDirty(station.catalog);EditorUtility.SetDirty(station.wallet);EditorUtility.SetDirty(ui);AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP09_DATA_CHECK_COMPLETE");
        }
        static void Check(string label,bool passed)
        {
            report.AppendLine("- "+(passed?"PASS":"FAIL")+": "+label);File.WriteAllText("Assets/Docs/Step09/VALIDATION.md",report.ToString());
            if(!passed)throw new InvalidOperationException(label);
        }
        static int Count(InventorySlots slots,ItemDefinition item)=>Enumerable.Range(0,24).Where(i=>slots.GetSlot(i).Item==item).Sum(i=>slots.GetSlot(i).Count);
        static string Snapshot(InventorySlots slots)=>string.Join(";",Enumerable.Range(0,24).Select(i=>(slots.GetSlot(i).Item==null?"empty":slots.GetSlot(i).Item.id)+":"+slots.GetSlot(i).Count));
        static void DataChecks(ShopStation source)
        {
            var owned=new GameObject("Step09_OwnedDataCheck");var bag=owned.AddComponent<PlayerInventory>();var wallet=owned.AddComponent<PlayerWallet>();var shop=owned.AddComponent<ShopStation>();
            var catalog=UnityEngine.Object.Instantiate(source.catalog);shop.inventory=bag;shop.wallet=wallet;shop.catalog=catalog;shop.shopUI=source.shopUI;
            try
            {
                var seed=Step09Setup.Item("parsnip_seed");var wood=Step09Setup.Item("wood");var crystal=Step09Setup.Item("test_crystal");var axe=Step09Setup.Item("axe");
                int inventoryEvents=0,coinEvents=0;bag.OnChanged+=()=>inventoryEvents++;wallet.CoinsChanged+=()=>coinEvents++;
                Check("300G buys1 seed for20G and commits one event per data source",shop.Buy(seed,1) && wallet.Coins==280 && Count(bag.Slots,seed)==1 && inventoryEvents==1 && coinEvents==1);
                Check("Buy5 is one whole trade costing100G",shop.Buy(seed,5) && wallet.Coins==180 && Count(bag.Slots,seed)==6 && inventoryEvents==2 && coinEvents==2);
                wallet.TryChangeCoins(-wallet.Coins);string state=Snapshot(bag.Slots);int ie=inventoryEvents,ce=coinEvents;
                Check("Insufficient funds leaves slots/balance/events unchanged",!shop.Buy(seed,1) && wallet.Coins==0 && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                wallet.TryChangeCoins(300);bag.Clear();bag.AddItem(crystal,24);state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Full bag cannot buy; free chest capacity is irrelevant",!shop.Buy(seed,1) && wallet.Coins==300 && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                bag.Clear();bag.AddItem(seed,98);bag.AddItem(crystal,23);state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Only1 space for Buy5 discards partial trial without any real mutation",!shop.Buy(seed,5) && wallet.Coins==300 && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                Check("Buy1 fills existing98 stack to99 without free slot",shop.Buy(seed,1) && Count(bag.Slots,seed)==99 && wallet.Coins==280);
                state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Full matching stack rejects further purchase without events",!shop.Buy(seed,1) && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                bag.Clear();bag.AddItem(seed,97);bag.AddItem(crystal,22);
                Check("Buy5 uses existing stack plus empty slot with no custom stacking",shop.Buy(seed,5) && bag.GetSlot(0).Count==99 && bag.GetSlot(23).Item==seed && bag.GetSlot(23).Count==3 && wallet.Coins==180);
                bag.Clear();bag.AddItem(wood,6);bag.Transfer(0,23,true);ie=inventoryEvents;ce=coinEvents;
                Check("Sell5 removes across two3 stacks, credits10G once",shop.Sell(wood,5) && Count(bag.Slots,wood)==1 && wallet.Coins==190 && inventoryEvents==ie+1 && coinEvents==ce+1);
                state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Sell5 with1 owned is whole failure without events",!shop.Sell(wood,5) && Snapshot(bag.Slots)==state && wallet.Coins==190 && inventoryEvents==ie && coinEvents==ce);
                Check("Sell1 removes last unit and credits exact2G",shop.Sell(wood,1) && Count(bag.Slots,wood)==0 && wallet.Coins==192);
                bag.Clear();bag.AddItem(wood,1);bag.AddItem(crystal,23);
                Check("Full bag can sell and free original slot",shop.Sell(wood,1) && bag.GetSlot(0).IsEmpty && wallet.Coins==194 && Count(bag.Slots,crystal)==23);
                bag.Clear();bag.AddItem(seed,1);bag.AddItem(axe,1);bag.AddItem(crystal,1);state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Seeds/tools/unlisted/zero price/null/nonpositive quantities rejected",!shop.Sell(seed,1) && !shop.Sell(axe,1) && !shop.Sell(crystal,1) && !shop.Buy(wood,1) &&
                    !shop.Buy(null,1) && !shop.Buy(seed,0) && !shop.Buy(seed,-1) && !shop.Sell(wood,0) && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                var original=catalog.entries[0];var invalid=original;invalid.buyPrice=-20;catalog.entries[0]=invalid;
                Check("Negative configured price exposes error and rejects trade",catalog.ConfigurationError()!=null && !shop.Buy(seed,1) && Snapshot(bag.Slots)==state);catalog.entries[0]=original;
                invalid=original;invalid.buyPrice=int.MaxValue;catalog.entries[0]=invalid;
                Check("price times quantity overflow rejected using long",!shop.Buy(seed,5) && Snapshot(bag.Slots)==state && wallet.Coins==194);catalog.entries[0]=original;
                wallet.TryChangeCoins((long)int.MaxValue-wallet.Coins);bag.Clear();bag.AddItem(wood,5);state=Snapshot(bag.Slots);ie=inventoryEvents;ce=coinEvents;
                Check("Sale beyond integer gold limit rejects before removing items",!shop.Sell(wood,1) && wallet.Coins==int.MaxValue && Snapshot(bag.Slots)==state && inventoryEvents==ie && coinEvents==ce);
                Check("Wallet rejects long extremes/negative balance without wrapping or notifications",!wallet.TryChangeCoins(long.MaxValue) && !wallet.TryChangeCoins(long.MinValue) && wallet.Coins==int.MaxValue && coinEvents==ce);
                wallet.TryChangeCoins(-wallet.Coins);wallet.TryChangeCoins(300);bag.Clear();int successes=0;ie=inventoryEvents;ce=coinEvents;
                for(int i=0;i<30;i++)if(shop.Buy(seed,1))successes++;
                Check("30 immediate attempts produce15 seeds for300G and15 events",successes==15 && wallet.Coins==0 && Count(bag.Slots,seed)==15 && inventoryEvents==ie+15 && coinEvents==ce+15);
                bag.Clear();wallet.TryChangeCoins(300);bool consistent=true;int expectedCoins=280,expectedCount=1;
                Action observe=()=>consistent &= wallet.Coins==expectedCoins && Count(bag.Slots,seed)==expectedCount;
                bag.OnChanged+=observe;wallet.CoinsChanged+=observe;
                Check("Both inventory and wallet listeners see final paired values during notifications",shop.Buy(seed,1) && consistent);bag.OnChanged-=observe;wallet.CoinsChanged-=observe;
                var chest=new InventorySlots();chest.AddItem(wood,99);state=Snapshot(chest);ie=inventoryEvents;ce=coinEvents;
                Check("Independent chest stock never supplies sale or changes during it",!shop.Sell(wood,5) && Snapshot(chest)==state && inventoryEvents==ie && coinEvents==ce);
                foreach(var e in catalog.entries.Where(e=>e.sellPrice>0))
                {bag.Clear();bag.AddItem(e.item,5);int before=wallet.Coins;Check("Configured sale5: "+e.item.id,shop.Sell(e.item,5) && wallet.Coins==before+e.sellPrice*5 && Count(bag.Slots,e.item)==0);}
            }
            finally { UnityEngine.Object.DestroyImmediate(owned);UnityEngine.Object.DestroyImmediate(catalog); }
        }
    }
}
