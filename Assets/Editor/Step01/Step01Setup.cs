using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step01Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        public const string ItemFolder = "Assets/Data/Items/";
        public static readonly string[] ItemIds = { "wood", "stone", "ore", "fiber", "parsnip_seed", "parsnip", "test_crystal" };
        static readonly string[] DisplayNames = { "Wood", "Stone", "Ore", "Fiber", "Parsnip Seeds*", "Parsnip", "Test Crystal" };
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f);
        static readonly Color Gold = new Color(.91f,.75f,.43f);
        static Font font;

        [MenuItem("Tools/Farm Lab/Setup Step 01")]
        public static void SetupMenu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before setup.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }

        public static void Setup()
        {
            foreach (string folder in new[] { "Assets/Data/Items", "Assets/Prefabs/UI/Step01", "Assets/Docs/Step01" })
                Step00Art.EnsureFolder(folder);
            var icons = ImportIcons();
            var items = new ItemDefinition[ItemIds.Length];
            for (int i = 0; i < items.Length; i++)
            {
                string path = ItemFolder + ItemIds[i] + ".asset";
                items[i] = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (items[i] != null) continue; // Preserve the user's Inspector configuration on rerun.
                items[i] = ScriptableObject.CreateInstance<ItemDefinition>();
                items[i].id = ItemIds[i]; items[i].displayName = DisplayNames[i];
                items[i].maxStack = i == 6 ? 1 : 99; items[i].icon = icons[i];
                AssetDatabase.CreateAsset(items[i],path);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                if (!AssetDatabase.CopyAsset(Step00Builder.ScenePath,ScenePath)) throw new InvalidOperationException("Cannot copy Step00 scene.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            var player = GameObject.Find("Player_Blonde");
            if (player == null) throw new InvalidOperationException("Player_Blonde is missing in Peninsula_Game.");
            var inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null) inventory = player.AddComponent<PlayerInventory>();
            var ui = UnityEngine.Object.FindFirstObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (ui == null) ui = BuildUI(inventory);
            var debug = ui.GetComponent<InventoryDebugInput>();
            if (debug == null)
            {
                debug = ui.gameObject.AddComponent<InventoryDebugInput>();
                debug.inventory = inventory; debug.ui = ui; debug.items = items;
            }
            var eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null) eventSystem = new GameObject("EventSystem_Step01",typeof(EventSystem)).GetComponent<EventSystem>();
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacy != null) legacy.enabled = false;
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes = scenes.ToArray();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("STEP01_SETUP_COMPLETE: " + ScenePath);
        }

        struct IconSlice
        {
            public string file, name;
            public RectInt rect;
            public IconSlice(string file, string name, int x, int y, int w, int h)
            { this.file = "Assets/素材/" + file + ".png"; this.name = "ItemIcon_" + name; rect = new RectInt(x,y,w,h); }
        }
        static Sprite[] ImportIcons()
        {
            var specs = new[] {
                new IconSlice("Forage","Wood",64,184,24,28), new IconSlice("Forage","Stone",108,184,20,28),
                new IconSlice("Mines","Ore",32,112,16,16), new IconSlice("Forage","Fiber",32,184,24,28),
                new IconSlice("Forage","SeedPlaceholder",130,184,26,32), new IconSlice("Crops","Parsnip",80,16,16,16),
                new IconSlice("Mines","Crystal",32,80,16,16)
            };
            var factories = new SpriteDataProviderFactories(); factories.Init();
            foreach (string file in specs.Select(s => s.file).Distinct())
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                // Already configured by Step00; do not change PPU, pivots or existing Sprite IDs.
                if (importer.spriteImportMode != SpriteImportMode.Multiple) throw new InvalidOperationException("Expected existing multiple-sprite import: " + file);
                importer.GetSourceTextureWidthAndHeight(out int width,out int height);
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                var rects = provider.GetSpriteRects().ToList();
                foreach (var spec in specs.Where(s => s.file == file))
                {
                    if (spec.rect.xMax > width || spec.rect.yMax > height) throw new InvalidOperationException("Icon bounds: " + spec.name);
                    var rect = rects.FirstOrDefault(r => r.name == spec.name);
                    if (rect == null) { rect = new SpriteRect { name = spec.name, spriteID = GUID.Generate() }; rects.Add(rect); }
                    rect.rect = new Rect(spec.rect.x,height-spec.rect.yMax,spec.rect.width,spec.rect.height);
                    rect.pivot = new Vector2(.5f,.5f); rect.alignment = SpriteAlignment.Custom;
                }
                provider.SetSpriteRects(rects.ToArray());
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name,r.spriteID)));
                provider.Apply(); importer.SaveAndReimport();
            }
            return specs.Select(s => AssetDatabase.LoadAllAssetsAtPath(s.file).OfType<Sprite>().Single(sprite => sprite.name == s.name)).ToArray();
        }

        static InventoryUI BuildUI(PlayerInventory inventory)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Step01_InventoryUI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10; canvas.pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = .5f;
            // Disable until all explicit references are connected, avoiding OnEnable during assembly.
            root.SetActive(false);
            var ui = root.AddComponent<InventoryUI>(); ui.inventory = inventory;
            var panel = Image("BackpackPanel",root.transform,Ink);
            Rect(panel.rectTransform,new Vector2(1,1),new Vector2(1,1),new Vector2(-24,-24),new Vector2(558,338));
            ui.panel = panel.gameObject;
            var stripe = Image("TopAccent",panel.transform,Gold,false); Rect(stripe.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),Vector2.zero,new Vector2(558,4));
            Label("Title",panel.transform,"SATCHEL",25,Gold,new Vector2(24,-20),new Vector2(510,32));
            Label("Subtitle",panel.transform,"24 SLOTS  /  FIRST ROW SHARES YOUR QUICK SLOTS",12,new Color(.66f,.77f,.69f),new Vector2(24,-56),new Vector2(510,22));
            var bag = RectObject("Slots_8x3",panel.transform);
            Rect(bag,new Vector2(0,1),new Vector2(0,1),new Vector2(34,-88),new Vector2(490,180));
            var grid = bag.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(56,56); grid.spacing = new Vector2(6,6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 8;
            var prefab = SlotPrefab();
            ui.bagSlots = CreateSlots(prefab,bag,24,ui,false);
            ui.statusLabel = Label("SelectionStatus",panel.transform,"",13,new Color(.9f,.91f,.81f),new Vector2(24,-280),new Vector2(510,46));
            ui.statusLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            var hotbar = Image("Hotbar",root.transform,Ink);
            Rect(hotbar.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,20),new Vector2(538,106));
            var quick = RectObject("SharedSlots_0to7",hotbar.transform);
            Rect(quick,new Vector2(0,1),new Vector2(0,1),new Vector2(24,-12),new Vector2(490,56));
            var row = quick.gameObject.AddComponent<GridLayoutGroup>(); row.cellSize = new Vector2(56,56); row.spacing = new Vector2(6,0);
            row.constraint = GridLayoutGroup.Constraint.FixedColumnCount; row.constraintCount = 8;
            ui.hotbarSlots = CreateSlots(prefab,quick,8,ui,true);
            Label("Controls",hotbar.transform,"I / TAB  INVENTORY     |     1 - 8  SELECT",12,Gold,new Vector2(24,-77),new Vector2(490,20));
            var hint = Label("EditorHint",root.transform,"EDITOR  F6: add test items   F7: clear",13,Gold,Vector2.zero,new Vector2(490,22));
            Rect(hint.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,130),new Vector2(490,22)); hint.alignment = TextAnchor.MiddleCenter;
            var debug = root.AddComponent<InventoryDebugInput>(); debug.inventory = inventory; debug.ui = ui;
            debug.items = ItemIds.Select(id => AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemFolder + id + ".asset")).ToArray();
            debug.editorHint = hint.gameObject;
            ui.panel.SetActive(false); root.SetActive(true);
            return ui;
        }
        static InventorySlotUI[] CreateSlots(GameObject prefab, Transform parent, int count, InventoryUI ui, bool hotbar)
        {
            var result = new InventorySlotUI[count];
            for (int i = 0; i < count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
                go.name = (hotbar ? "Hotbar_" : "Bag_") + i;
                var view = go.GetComponent<InventorySlotUI>(); view.owner = ui; view.index = i; view.isHotbar = hotbar;
                view.indexLabel.text = hotbar || i < 8 ? (i % 8 + 1).ToString() : "";
                result[i] = view;
            }
            return result;
        }
        static GameObject SlotPrefab()
        {
            const string path = "Assets/Prefabs/UI/Step01/InventorySlot.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var root = Image("InventorySlot",null,new Color(.32f,.4f,.34f));
            root.rectTransform.sizeDelta = new Vector2(56,56);
            var view = root.gameObject.AddComponent<InventorySlotUI>();
            view.highlight = Image("Highlight",root.transform,Gold,false); Stretch(view.highlight.rectTransform,0);
            view.background = Image("Background",root.transform,Ink,false); Stretch(view.background.rectTransform,3);
            view.icon = Image("Icon",root.transform,Color.white,false);
            Rect(view.icon.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(36,36));
            view.icon.preserveAspect = true;
            view.countLabel = Label("Count",root.transform,"",15,Color.white,new Vector2(0,-31),new Vector2(50,20)); view.countLabel.alignment = TextAnchor.MiddleRight;
            view.countLabel.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-1);
            view.indexLabel = Label("Key",root.transform,"",11,Gold,new Vector2(6,-3),new Vector2(22,16));
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject,path); UnityEngine.Object.DestroyImmediate(root.gameObject); return saved;
        }
        static RectTransform RectObject(string name, Transform parent)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return (RectTransform)go.transform;
        }
        static Image Image(string name, Transform parent, Color color, bool raycast = true)
        {
            var rect = RectObject(name,parent); var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return image;
        }
        static Text Label(string name, Transform parent, string value, int size, Color color, Vector2 position, Vector2 dimensions)
        {
            var rect = RectObject(name,parent); Rect(rect,new Vector2(0,1),new Vector2(0,1),position,dimensions);
            var text = rect.gameObject.AddComponent<Text>(); text.font = font; text.text = value; text.fontSize = size; text.color = color;
            text.raycastTarget = false; text.alignment = TextAnchor.UpperLeft; text.verticalOverflow = VerticalWrapMode.Truncate; return text;
        }
        static void Rect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot; rect.anchoredPosition = position; rect.sizeDelta = size; }
        static void Stretch(RectTransform rect, float inset)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.one * inset; rect.offsetMax = -Vector2.one * inset; }
    }
}
