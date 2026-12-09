using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmLab.Editor
{
    public static class Step07Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        const string Crate = "Assets/Prefabs/Environment/Step00/Crate.prefab";
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f), Gold = new Color(.91f,.75f,.43f);
        static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        [MenuItem("Tools/Farm Lab/Setup Step 07")]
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
            Directory.CreateDirectory("Assets/Docs/Step07");
            var ui = UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            var storage = ui.GetComponent<StorageUI>();
            if (storage == null) storage = BuildUI(ui);
            if (ui.storageUI == null) ui.storageUI = storage;
            AddChest("StorageChest_Farm", new Vector2(23,64), "chest_farm", "FARM CHEST", storage);
            AddChest("StorageChest_Beach", new Vector2(69,25), "chest_beach", "BEACH CHEST", storage);
            EditorUtility.SetDirty(ui); EditorUtility.SetDirty(storage);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP07_SETUP_COMPLETE: two existing Crate instances converted, no props moved.");
        }
        static void AddChest(string name, Vector2 position, string id, string title, StorageUI ui)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                var crate = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Single(r => {
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject);
                    return source != null && AssetDatabase.GetAssetPath(source) == Crate && (Vector2)r.transform.position == position;
                });
                go = crate.gameObject; go.name = name; PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }
            var chest = go.GetComponent<StorageChest>();
            if (chest == null)
            {
                chest = go.AddComponent<StorageChest>(); chest.chestId = id; chest.displayName = title;
            }
            if (chest.storageUI == null) chest.storageUI = ui;
            EditorUtility.SetDirty(chest);
        }
        static StorageUI BuildUI(InventoryUI ui)
        {
            var storage = ui.gameObject.AddComponent<StorageUI>(); storage.inventoryUI = ui;
            var root = Rect("Step07_Storage", ui.transform); Place(root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(1168,420));
            storage.panel = root.gameObject; root.gameObject.SetActive(false);
            var right = Rect("ChestPanel",root); Place(right,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(288,10),new Vector2(558,338));
            right.gameObject.AddComponent<Image>().color = Ink;
            var stripe = Rect("TopAccent",right); Place(stripe,new Vector2(.5f,1),new Vector2(.5f,1),Vector2.zero,new Vector2(558,4));
            var accent = stripe.gameObject.AddComponent<Image>(); accent.color = Gold; accent.raycastTarget = false;
            storage.chestTitle = Label("Title",right,"CHEST",25,new Vector2(24,-20),new Vector2(510,32));
            Label("Subtitle",right,"24 SLOTS  /  LOCAL STORAGE",12,new Vector2(24,-56),new Vector2(510,22));
            var slots = Rect("Slots_8x3",right); Place(slots,new Vector2(0,1),new Vector2(0,1),new Vector2(34,-88),new Vector2(490,180));
            var grid = slots.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(56,56); grid.spacing = new Vector2(6,6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 8;
            storage.chestSlots = new InventorySlotUI[24];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Step01/InventorySlot.prefab");
            for (int i=0;i<24;i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, slots); go.name = "Chest_"+i;
                var view = go.GetComponent<InventorySlotUI>(); view.owner = ui; view.index = i; view.isChest = true; view.indexLabel.text = "";
                PrefabUtility.RecordPrefabInstancePropertyModifications(view); PrefabUtility.RecordPrefabInstancePropertyModifications(view.indexLabel);
                storage.chestSlots[i] = view;
            }
            storage.selectionStatus = Label("SelectionStatus",right,"Select a source slot",13,new Vector2(24,-280),new Vector2(510,46));
            var help = Label("Help",root,"LEFT: move / merge / swap    RIGHT SOURCE: split half    SHIFT+LEFT: quick transfer\nESC / I / TAB: close    |    Walk away to close    |    1-8: player quick slots",16,Vector2.zero,new Vector2(1140,48));
            Place(help.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-185),new Vector2(1140,48)); help.alignment = TextAnchor.MiddleCenter;
            return storage;
        }
        static RectTransform Rect(string name, Transform parent)
        { var go = new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return (RectTransform)go.transform; }
        static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
        { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size; }
        static Text Label(string name,Transform parent,string text,int size,Vector2 position,Vector2 dimensions)
        {
            var r = Rect(name,parent); Place(r,new Vector2(0,1),new Vector2(0,1),position,dimensions);
            var label = r.gameObject.AddComponent<Text>(); label.font = Font; label.text = text; label.fontSize = size; label.color = Gold;
            label.raycastTarget = false; label.alignment = TextAnchor.UpperLeft; return label;
        }
    }
}
