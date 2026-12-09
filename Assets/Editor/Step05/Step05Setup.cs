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
    public static class Step05Setup
    {
        public const string ScenePath = "Assets/Scenes/Peninsula_Game.unity";
        static readonly Color Ink = new Color(.085f,.14f,.14f,.98f), Gold = new Color(.91f,.75f,.43f);
        static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        [MenuItem("Tools/Farm Lab/Setup Step 05")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Setup();
        }
        public static void Setup()
        {
            if (!File.Exists(ScenePath)) throw new InvalidOperationException("Existing Game scene required.");
            if (SceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            Directory.CreateDirectory("Assets/Docs/Step05");
            var inventory = UnityEngine.Object.FindFirstObjectByType<InventoryUI>();
            if (inventory == null) throw new InvalidOperationException("Existing Step01 inventory Canvas required.");
            var clockRoot = GameObject.Find("Step05_GameTime");
            if (clockRoot == null) clockRoot = new GameObject("Step05_GameTime");
            var clock = clockRoot.GetComponent<GameTime>();
            if (clock == null) clock = clockRoot.AddComponent<GameTime>();
            var hud = UnityEngine.Object.FindFirstObjectByType<TimeHUD>(FindObjectsInactive.Include);
            if (hud == null) hud = BuildHUD(inventory.transform, clock);
            var transition = hud.GetComponent<DayTransitionUI>();
            if (transition == null) transition = BuildTransition(hud.gameObject, inventory.transform, clock);
            if (UnityEngine.Object.FindFirstObjectByType<DayNightTint>(FindObjectsInactive.Include) == null) BuildTint(clock);
            var sleepRoot = GameObject.Find("Step05_SleepPoint");
            if (sleepRoot == null)
            {
                var house = Farmhouse();
                // Inspected 128x144 Farmhouse sprite: front door spans x14..33, centre x24.
                float localX = (24 - house.sprite.pivot.x) / house.sprite.pixelsPerUnit;
                var door = house.transform.TransformPoint(new Vector3(localX, 0, 0));
                sleepRoot = new GameObject("Step05_SleepPoint", typeof(CircleCollider2D));
                sleepRoot.transform.position = new Vector3(door.x, house.GetComponent<Collider2D>().bounds.min.y - .3f, door.z);
                var trigger = sleepRoot.GetComponent<CircleCollider2D>(); trigger.isTrigger = true; trigger.radius = .3f;
            }
            var sleep = sleepRoot.GetComponent<SleepInteractable>();
            if (sleep == null) sleep = sleepRoot.AddComponent<SleepInteractable>();
            if (sleep.clock == null) sleep.clock = clock;
            if (sleep.transition == null) sleep.transition = transition;
            EditorUtility.SetDirty(sleep);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("STEP05_SETUP_COMPLETE sleep=" + sleepRoot.transform.position);
        }
        public static SpriteRenderer Farmhouse() => UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Single(r => {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject);
            return source != null && AssetDatabase.GetAssetPath(source) == "Assets/Prefabs/Buildings/Step00/Farmhouse.prefab";
        });
        public static Vector2 SleepApproach(SleepInteractable sleep)
        {
            Physics2D.SyncTransforms();
            foreach (float distance in new[] { 1.2f, 1.4f })
            foreach (float x in new[] { 0f, .5f, -.5f })
            {
                Vector2 foot = (Vector2)sleep.transform.position + new Vector2(x,-distance);
                if (Physics2D.OverlapBoxAll(foot + Vector2.up*.2f, new Vector2(.67f,.42f),0).All(c => c.isTrigger)) return foot;
            }
            throw new InvalidOperationException("No reachable player position outside the farmhouse door.");
        }
        static TimeHUD BuildHUD(Transform canvas, GameTime clock)
        {
            var root = Rect("Step05_UI", canvas); root.gameObject.SetActive(false);
            root.SetSiblingIndex(0); // Existing backpack draws above this HUD when open.
            Place(root, Vector2.one, Vector2.one, new Vector2(-24,-24), new Vector2(240,116));
            var panel = root.gameObject.AddComponent<Image>(); panel.color = Ink; panel.raycastTarget = false;
            var stripe = Rect("GoldAccent",root); Place(stripe,new Vector2(.5f,1),new Vector2(.5f,1),Vector2.zero,new Vector2(240,3));
            var accent = stripe.gameObject.AddComponent<Image>(); accent.color = Gold; accent.raycastTarget = false;
            var hud = root.gameObject.AddComponent<TimeHUD>(); hud.clock = clock;
            hud.yearText = Label("Year",root,14,new Vector2(16,-9),new Vector2(208,19));
            hud.dateText = Label("Date",root,17,new Vector2(16,-29),new Vector2(208,24));
            hud.timeText = Label("Time",root,28,new Vector2(16,-51),new Vector2(208,36));
            var hint = Label("SleepHint",root,11,new Vector2(16,-94),new Vector2(216,18)); hint.text = "FARMHOUSE DOOR: E TO SLEEP";
            root.gameObject.SetActive(true); return hud;
        }
        static DayTransitionUI BuildTransition(GameObject owner, Transform canvas, GameTime clock)
        {
            var panel = Rect("Step05_DayTransition", canvas); Stretch(panel);
            var image = panel.gameObject.AddComponent<Image>(); image.color = Color.black; image.raycastTarget = false;
            var group = panel.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
            var label = Label("NewDate",panel,36,Vector2.zero,new Vector2(900,72));
            Place(label.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(900,72)); label.alignment = TextAnchor.MiddleCenter;
            bool wasActive = owner.activeSelf; owner.SetActive(false);
            var transition = owner.AddComponent<DayTransitionUI>(); transition.clock = clock; transition.overlay = group; transition.dateText = label;
            panel.gameObject.SetActive(false); owner.SetActive(wasActive); return transition;
        }
        static void BuildTint(GameTime clock)
        {
            var root = new GameObject("Step05_NightTone",typeof(RectTransform),typeof(Canvas)); root.SetActive(false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5; canvas.pixelPerfect = true;
            var panel = Rect("WorldShade",root.transform); Stretch(panel);
            var image = panel.gameObject.AddComponent<Image>(); image.color = Color.clear; image.raycastTarget = false;
            var tint = root.AddComponent<DayNightTint>(); tint.clock = clock; tint.shade = image;
            root.SetActive(true);
        }
        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false); return (RectTransform)go.transform;
        }
        static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        { r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = position; r.sizeDelta = size; }
        static void Stretch(RectTransform r)
        { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        static Text Label(string name, Transform parent, int size, Vector2 position, Vector2 dimensions)
        {
            var r = Rect(name,parent); Place(r,new Vector2(0,1),new Vector2(0,1),position,dimensions);
            var text = r.gameObject.AddComponent<Text>(); text.font = Font; text.fontSize = size; text.color = Gold;
            text.raycastTarget = false; text.alignment = TextAnchor.UpperLeft; return text;
        }
    }
}
