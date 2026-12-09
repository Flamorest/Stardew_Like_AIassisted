using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step08Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        public static readonly string[] Ids = { "plank", "stone_brick", "rope", "simple_toolbox" };
        static readonly string[] Titles = { "Plank", "Stone Brick", "Rope", "Simple Toolbox" };
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f), Gold = new Color(.91f,.75f,.43f);
        static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        [MenuItem("Tools/Farm Lab/Setup Step 08")]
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
            Directory.CreateDirectory("Assets/Data/Recipes"); Directory.CreateDirectory("Assets/Docs/Step08"); AssetDatabase.Refresh();
            ImportRope();
            var products = new ItemDefinition[4];
            var crate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Step00/Crate.prefab");
            var icons = new[] { AssetDatabase.LoadAssetAtPath<Tile>("Assets/Art/Tiles/Step00/Board.asset").sprite, Item("stone").icon,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Crafting/RopePlaceholder.png"), crate.GetComponent<SpriteRenderer>().sprite };
            for (int i=0;i<4;i++)
            {
                products[i] = Item(Ids[i]); if (products[i] != null) continue;
                var item = ScriptableObject.CreateInstance<ItemDefinition>(); item.id = Ids[i]; item.displayName = Titles[i]; item.maxStack = 99; item.icon = icons[i];
                AssetDatabase.CreateAsset(item,"Assets/Data/Items/"+Ids[i]+".asset"); products[i] = item;
            }
            var recipes = new CraftingRecipe[4];
            for (int i=0;i<4;i++)
            {
                recipes[i] = Recipe(Ids[i]); if (recipes[i] != null) continue;
                var recipe = ScriptableObject.CreateInstance<CraftingRecipe>(); recipe.id = Ids[i]; recipe.displayName = Titles[i]; recipe.result = products[i]; recipe.resultCount = 1;
                recipe.ingredients = i==3 ? new[] { Ingredient(products[0],2),Ingredient(products[1],1) } :
                    new[] { Ingredient(Item(new[] {"wood","stone","fiber"}[i]),i==2?4:3) };
                AssetDatabase.CreateAsset(recipe,"Assets/Data/Recipes/"+Ids[i]+".asset"); recipes[i] = recipe;
            }
            var inventoryUI = UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            var ui = inventoryUI.GetComponent<CraftingUI>(); if (ui == null) ui = BuildUI(inventoryUI);
            if (inventoryUI.craftingUI == null) inventoryUI.craftingUI = ui;
            var bench = GameObject.Find("Step08_Workbench");
            if (bench == null)
            {
                // Inspected gap east of farmhouse, west of clearing; validate actual colliders before adding.
                Vector2 position = new Vector2(34,66); Physics2D.SyncTransforms();
                if (Physics2D.OverlapBoxAll(position+Vector2.up*.15f,new Vector2(1.4f,.5f),0).Any(c=>!c.isTrigger))
                    throw new InvalidOperationException("Workbench candidate is blocked; inspect the current scene before placement.");
                var paths = inventoryUI.inventory.GetComponent<PlayerToolController>().grid.transform.Find("Paths").GetComponent<Tilemap>();
                if (paths.HasTile(new Vector3Int(34,66,0))) throw new InvalidOperationException("Workbench candidate overlaps an existing path.");
                bench = (GameObject)PrefabUtility.InstantiatePrefab(crate, GameObject.Find("North_Farm").transform); bench.name = "Step08_Workbench"; bench.transform.position = position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bench); PrefabUtility.RecordPrefabInstancePropertyModifications(bench.transform);
            }
            var station = bench.GetComponent<CraftingStation>();
            if (station == null) station = bench.AddComponent<CraftingStation>();
            if (station.inventory == null) station.inventory = inventoryUI.inventory;
            if (station.craftingUI == null) station.craftingUI = ui;
            if (station.recipes == null || station.recipes.Length == 0) station.recipes = recipes;
            EditorUtility.SetDirty(station); EditorUtility.SetDirty(inventoryUI); EditorUtility.SetDirty(ui);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP08_SETUP_COMPLETE: one workbench, existing world preserved.");
        }
        public static ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/"+id+".asset");
        public static CraftingRecipe Recipe(string id) => AssetDatabase.LoadAssetAtPath<CraftingRecipe>("Assets/Data/Recipes/"+id+".asset");
        static CraftingRecipe.Ingredient Ingredient(ItemDefinition item,int amount) => new CraftingRecipe.Ingredient { item=item,amount=amount };
        static void ImportRope()
        {
            const string path = "Assets/Art/Crafting/RopePlaceholder.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.userData == "FarmLab.Step08.v1") return;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center; settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings); importer.userData = "FarmLab.Step08.v1"; importer.SaveAndReimport();
        }
        static CraftingUI BuildUI(InventoryUI inventoryUI)
        {
            var ui = inventoryUI.gameObject.AddComponent<CraftingUI>(); ui.inventoryUI = inventoryUI;
            var panel = Rect("Step08_Crafting",inventoryUI.transform); Place(panel,new Vector2(0,1),new Vector2(0,1),new Vector2(24,-24),new Vector2(558,468));
            panel.gameObject.AddComponent<Image>().color = Ink; panel.gameObject.SetActive(false); ui.panel = panel.gameObject;
            var accent = Rect("TopAccent",panel); Place(accent,new Vector2(.5f,1),new Vector2(.5f,1),Vector2.zero,new Vector2(558,4));
            var line = accent.gameObject.AddComponent<Image>(); line.color = Gold; line.raycastTarget = false;
            Label("Title",panel,"WORKBENCH",27,new Vector2(20,-16),new Vector2(518,34));
            Label("Subtitle",panel,"4 RECIPES  /  MATERIALS FROM YOUR BAG",13,new Vector2(20,-53),new Vector2(518,20));
            ui.recipeButtons = new Button[4]; ui.recipeIcons = new Image[4]; ui.recipeLabels = new Text[4];
            for (int i=0;i<4;i++)
            {
                var row = Rect("Recipe_"+i,panel); Place(row,new Vector2(0,1),new Vector2(0,1),new Vector2(20,-80-i*46),new Vector2(518,42));
                ui.recipeButtons[i] = Button(row);
                var icon = Rect("Icon",row); Place(icon,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(8,0),new Vector2(32,32));
                var image = icon.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false; ui.recipeIcons[i] = image;
                ui.recipeLabels[i] = Label("Name",row,"Recipe",19,new Vector2(52,-8),new Vector2(452,28));
            }
            ui.ingredientsText = Label("Ingredients",panel,"MATERIALS",17,new Vector2(20,-272),new Vector2(518,72));
            ui.reasonText = Label("Reason",panel,"Select a recipe",16,new Vector2(20,-346),new Vector2(518,24));
            var craft = Rect("Craft",panel); Place(craft,new Vector2(0,1),new Vector2(0,1),new Vector2(20,-380),new Vector2(518,44)); ui.craftButton = Button(craft);
            var label = Label("Label",craft,"CRAFT  x1",22,new Vector2(0,-6),new Vector2(518,34)); label.alignment = TextAnchor.MiddleCenter;
            Label("Help",panel,"ESC / I / TAB: close    |    Walk away to close",14,new Vector2(20,-438),new Vector2(518,24));
            return ui;
        }
        static Button Button(RectTransform rect)
        {
            var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.15f,.22f,.22f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.9f,1,.9f); colors.pressedColor = new Color(.65f,.8f,.65f); colors.disabledColor = new Color(.4f,.4f,.4f,.7f); button.colors = colors;
            button.navigation = new Navigation { mode=Navigation.Mode.None }; return button;
        }
        static RectTransform Rect(string name,Transform parent)
        { var go = new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return (RectTransform)go.transform; }
        static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
        { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size; }
        static Text Label(string name,Transform parent,string text,int size,Vector2 position,Vector2 dimensions)
        {
            var r = Rect(name,parent); Place(r,new Vector2(0,1),new Vector2(0,1),position,dimensions);
            var label = r.gameObject.AddComponent<Text>(); label.font = Font; label.text = text; label.fontSize = size; label.color = Gold; label.raycastTarget = false; return label;
        }
    }
}
