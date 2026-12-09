using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step09Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Ids = { "parsnip_seed", "strawberry_seed", "blueberry_seed", "pumpkin_seed", "parsnip", "strawberry", "blueberry", "pumpkin", "wood", "stone", "ore", "fiber", "plank", "stone_brick", "rope", "simple_toolbox" };
        public static readonly int[] BuyPrices = { 20,100,80,100,0,0,0,0,0,0,0,0,0,0,0,0 };
        public static readonly int[] SellPrices = { 0,0,0,0,35,120,50,160,2,2,15,1,10,10,8,40 };
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f), Gold = new Color(.91f,.75f,.43f);
        static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        [MenuItem("Tools/Farm Lab/Setup Step 09")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (EditorApplication.isPlaying || !File.Exists(ScenePath)) throw new InvalidOperationException("Existing Game scene in Edit Mode required.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Assets/Data/Shops"); Directory.CreateDirectory("Assets/Docs/Step09"); AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>("Assets/Data/Shops/BeachShop.asset");
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ShopCatalog>(); catalog.entries = new ShopEntry[Ids.Length];
                for (int i = 0; i < Ids.Length; i++) catalog.entries[i] = new ShopEntry { item = Item(Ids[i]), buyPrice = BuyPrices[i], sellPrice = SellPrices[i] };
                if (catalog.ConfigurationError() != null) throw new InvalidOperationException(catalog.ConfigurationError());
                AssetDatabase.CreateAsset(catalog,"Assets/Data/Shops/BeachShop.asset");
            }
            var inventoryUI = UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            var wallet = inventoryUI.inventory.GetComponent<PlayerWallet>(); if (wallet == null) wallet = inventoryUI.inventory.gameObject.AddComponent<PlayerWallet>();
            var ui = inventoryUI.GetComponent<ShopUI>(); if (ui == null) ui = BuildUI(inventoryUI);
            if (inventoryUI.shopUI == null) inventoryUI.shopUI = ui;
            var building = GameObject.Find("FishShop");
            var door = building.transform.Find("Step09_ShopDoor");
            if (door == null)
            {
                door = new GameObject("Step09_ShopDoor").transform; door.SetParent(building.transform,false);
                // Original sprite: 160x160, pivot (80,4), door center x56. South edge is walkable.
                door.localPosition = new Vector3(-1.5f,0,0);
                var trigger = door.gameObject.AddComponent<CircleCollider2D>(); trigger.isTrigger = true; trigger.radius = .3f;
            }
            var station = door.GetComponent<ShopStation>(); if (station == null) station = door.gameObject.AddComponent<ShopStation>();
            if (station.inventory == null) station.inventory = inventoryUI.inventory;
            if (station.wallet == null) station.wallet = wallet;
            if (station.catalog == null) station.catalog = catalog;
            if (station.shopUI == null) station.shopUI = ui;
            EditorUtility.SetDirty(inventoryUI); EditorUtility.SetDirty(station); EditorUtility.SetDirty(wallet); EditorUtility.SetDirty(ui);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP09_SETUP_COMPLETE: original FishShop, one wallet/catalog/UI; existing world preserved.");
        }
        public static ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/"+id+".asset");
        static ShopUI BuildUI(InventoryUI inventoryUI)
        {
            var ui = inventoryUI.gameObject.AddComponent<ShopUI>(); ui.inventoryUI = inventoryUI;
            var panel = Rect("Step09_Shop",inventoryUI.transform,new Vector2(24,-24),new Vector2(558,504)); ui.panel = panel.gameObject;
            panel.gameObject.AddComponent<Image>().color = Ink; panel.gameObject.SetActive(false);
            var accent = Rect("Accent",panel,Vector2.zero,new Vector2(558,4)); var line = accent.gameObject.AddComponent<Image>(); line.color = Gold; line.raycastTarget = false;
            Label("Title",panel,"BEACH SHOP",27,new Vector2(20,-16),new Vector2(350,34));
            ui.goldText = Label("Gold",panel,"300 G",27,new Vector2(370,-16),new Vector2(168,34)); ui.goldText.alignment = TextAnchor.UpperRight;
            ui.buyTab = MakeButton("BuyTab",panel,"BUY",new Vector2(20,-62),new Vector2(252,36),out _);
            ui.sellTab = MakeButton("SellTab",panel,"SELL",new Vector2(286,-62),new Vector2(252,36),out _);
            ui.rowButtons = new Button[4]; ui.rowIcons = new Image[4]; ui.rowLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var button = MakeButton("Item_"+i,panel,"",new Vector2(20,-110-i*52),new Vector2(518,48),out var label); ui.rowButtons[i] = button;
                label.rectTransform.anchoredPosition = new Vector2(52,-2); label.rectTransform.sizeDelta = new Vector2(460,44); label.fontSize = 17; label.alignment = TextAnchor.UpperLeft; ui.rowLabels[i] = label;
                var icon = Rect("Icon",button.transform,new Vector2(8,-8),new Vector2(32,32)); var image = icon.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false; ui.rowIcons[i] = image;
            }
            ui.previousPage = MakeButton("Previous",panel,"< PREV",new Vector2(20,-324),new Vector2(160,30),out _);
            ui.pageText = Label("Page",panel,"1 / 1",17,new Vector2(194,-328),new Vector2(170,24)); ui.pageText.alignment = TextAnchor.UpperCenter;
            ui.nextPage = MakeButton("Next",panel,"NEXT >",new Vector2(378,-324),new Vector2(160,30),out _);
            ui.detailsText = Label("Selected",panel,"Select an item",18,new Vector2(20,-362),new Vector2(518,24));
            ui.reasonText = Label("Reason",panel,"",15,new Vector2(20,-389),new Vector2(518,36));
            ui.tradeOne = MakeButton("Trade1",panel,"BUY x1",new Vector2(20,-428),new Vector2(252,38),out ui.oneLabel);
            ui.tradeFive = MakeButton("Trade5",panel,"BUY x5",new Vector2(286,-428),new Vector2(252,38),out ui.fiveLabel);
            Label("Help",panel,"ESC / I / TAB: close   |   Walk away to close",14,new Vector2(20,-477),new Vector2(518,24));
            return ui;
        }
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var go = new GameObject(name,typeof(RectTransform)); var rect = (RectTransform)go.transform; rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1); rect.anchoredPosition = pos; rect.sizeDelta = size; return rect;
        }
        static Text Label(string name,Transform parent,string text,int size,Vector2 pos,Vector2 dimensions)
        {
            var r = Rect(name,parent,pos,dimensions); var label = r.gameObject.AddComponent<Text>(); label.font = Font; label.text = text;
            label.fontSize = size; label.color = Gold; label.raycastTarget = false; return label;
        }
        static Button MakeButton(string name,Transform parent,string text,Vector2 pos,Vector2 dimensions,out Text label)
        {
            var rect = Rect(name,parent,pos,dimensions); var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.15f,.22f,.22f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.9f,1,.9f); colors.pressedColor = new Color(.65f,.8f,.65f); colors.disabledColor = new Color(.4f,.4f,.4f,.7f); button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            label = Label("Label",rect,text,19,new Vector2(0,-2),dimensions-new Vector2(0,4)); label.alignment = TextAnchor.MiddleCenter; return button;
        }
    }
}
