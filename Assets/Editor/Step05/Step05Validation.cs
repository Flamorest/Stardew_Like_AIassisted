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
    public static class Step05Validation
    {
        static StringBuilder report;
        const string Report = "Assets/Docs/Step05/VALIDATION.md";
        [MenuItem("Tools/Farm Lab/Validate Step 05")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            Step05Setup.Setup();
            report = new StringBuilder("# Step 05 原生 Editor / 数据验证\n\nUnity " + Application.unityVersion + " / " + DateTime.UtcNow.ToString("u") + " UTC\n\n");
            var clock = UnityEngine.Object.FindFirstObjectByType<GameTime>();
            var hud = UnityEngine.Object.FindFirstObjectByType<TimeHUD>();
            var sleep = UnityEngine.Object.FindFirstObjectByType<SleepInteractable>();
            var fade = UnityEngine.Object.FindFirstObjectByType<DayTransitionUI>();
            var tint = UnityEngine.Object.FindFirstObjectByType<DayNightTint>();
            Check("Unique clock and five configured components", UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length == 1 &&
                clock.ConfigurationError() == null && hud.clock == clock && sleep.clock == clock && fade.clock == clock && tint.clock == clock && sleep.transition == fade);
            var ui = UnityEngine.Object.FindFirstObjectByType<InventoryUI>(); string oldUI = EditorJsonUtility.ToJson(ui);
            var mainCanvas = ui.GetComponent<Canvas>(); var nightCanvas = tint.GetComponent<Canvas>();
            Check("One original EventSystem and only one additional Canvas for world tint", UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1 &&
                UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length == 2 && nightCanvas.sortingOrder < mainCanvas.sortingOrder);
            Check("HUD is behind backpack; all new graphics pass pointer input", hud.transform.GetSiblingIndex() < ui.panel.transform.GetSiblingIndex() &&
                hud.GetComponentsInChildren<UnityEngine.UI.Graphic>().All(g => !g.raycastTarget) && !tint.shade.raycastTarget && !fade.overlay.blocksRaycasts);
            Check("Sleep reuses IInteractable with a nonblocking trigger near measured front door", sleep.GetComponent<Collider2D>().isTrigger && sleep is IInteractable &&
                Mathf.Abs(sleep.transform.position.y - Step05Setup.Farmhouse().GetComponent<Collider2D>().bounds.min.y) < .5f);
            Vector2 approach = Step05Setup.SleepApproach(sleep);
            Check("Door has a clear reachable player stance", Physics2D.OverlapBoxAll(approach + Vector2.up*.2f,new Vector2(.67f,.42f),0).All(c => c.isTrigger));
            Check("Valid fade/tint parameters", fade.fadeSeconds > 0 && fade.holdSeconds >= 0 && tint.sunsetMinute < tint.nightMinute && tint.nightMinute <= 1440 && tint.nightColor.a <= .5f);
            CalendarChecks();

            int count = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            float speed = clock.secondsPerTick, duration = fade.fadeSeconds;
            var hudRect = (RectTransform)hud.transform; Vector2 hudPosition = hudRect.anchoredPosition;
            Vector3 sleepPosition = sleep.transform.position;
            clock.secondsPerTick = 2; fade.fadeSeconds = .3f; hudRect.anchoredPosition += Vector2.left*7; sleep.transform.position += Vector3.right*.125f;
            try
            {
                Step05Setup.Setup(); Step05Setup.Setup();
                Check("Repeated Setup preserves edited speed, fade, HUD and sleep position without duplicates", clock.secondsPerTick == 2 && fade.fadeSeconds == .3f &&
                    hudRect.anchoredPosition == hudPosition+Vector2.left*7 && sleep.transform.position == sleepPosition+Vector3.right*.125f &&
                    count == UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length);
            }
            finally
            {
                clock.secondsPerTick = speed; fade.fadeSeconds = duration; hudRect.anchoredPosition = hudPosition; sleep.transform.position = sleepPosition;
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Check("Inventory references and all 58 gatherable resources retained", EditorJsonUtility.ToJson(ui) == oldUI &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length == 58);
            File.WriteAllText("Logs/Step05-SleepPoint.txt", "Measured Farmhouse door source x=24; position="+sleepPosition+"; reachable foot="+approach);
            Debug.Log("STEP05_DATA_CHECK_COMPLETE");
        }
        static void Check(string label, bool passed)
        {
            report.AppendLine("- " + (passed ? "PASS" : "FAIL") + ": " + label); File.WriteAllText(Report,report.ToString());
            if (!passed) throw new InvalidOperationException(label);
        }
        // Set only an owned Editor test object's private state; production has no date-cheat input.
        public static void SetState(GameTime clock, int year, Season season, int day, int minutes)
        {
            var state = new SerializedObject(clock);
            state.FindProperty("year").intValue = year; state.FindProperty("season").enumValueIndex = (int)season;
            state.FindProperty("day").intValue = day; state.FindProperty("minuteOfDay").intValue = minutes;
            state.ApplyModifiedPropertiesWithoutUndo();
        }
        static void CalendarChecks()
        {
            var owned = new List<GameObject>();
            GameTime Clock(int minutes=360, int day=1, Season season=Season.Spring)
            {
                var go = new GameObject("Step05_EditorCheck_Owned"); go.SetActive(false); owned.Add(go);
                var c = go.AddComponent<GameTime>(); SetState(c,1,season,day,minutes); return c;
            }
            try
            {
                var c = Clock(); int ticks=0, hours=0, days=0, seasons=0;
                c.TimeChanged += ()=>ticks++; c.HourChanged += ()=>hours++; c.DayChanged += ()=>days++; c.SeasonChanged += ()=>seasons++;
                c.AdvanceTime(.4f); Check("Fractional real-second remainder does not tick early",c.MinuteOfDay==360 && ticks==0);
                c.AdvanceTime(.6f); Check("Default one real second = ten minutes; ordinary tick has no day/season event",c.MinuteOfDay==370 && ticks==1 && hours==0 && days==0 && seasons==0);
                c = Clock(); c.secondsPerTick=.25f; c.AdvanceTime(1); Check("Inspector speed .25 seconds produces four ten-minute ticks",c.MinuteOfDay==400);
                c = Clock(590); ticks=0; hours=0; c.TimeChanged+=()=>ticks++; c.HourChanged+=()=>hours++;
                c.AdvanceTime(1); Check("09:50 -> 10:00 emits TimeChanged and one HourChanged",c.Hour==10 && c.Minute==0 && ticks==1 && hours==1);
                c = Clock(1430,7); days=0; c.DayChanged+=()=>days++; c.AdvanceTime(1);
                Check("23:50 -> 00:00 stays on current Day 7",c.Hour==0 && c.Minute==0 && c.MinuteOfDay==1440 && c.Day==7 && days==0);
                c = Clock(1550,7); ticks=0; hours=0; days=0;
                c.TimeChanged+=()=>ticks++; c.HourChanged+=()=>hours++; c.DayChanged+=()=>days++;
                c.AdvanceTime(50);
                Check("01:50 -> next day 06:00 exactly once even after a long frame",c.Day==8 && c.MinuteOfDay==360 && ticks==1 && hours==1 && days==1);
                c.AdvanceTime(.5f); Check("Next day clears accumulated remainder",c.MinuteOfDay==360);
                c = Clock(1550,28); seasons=0; days=0; bool complete=false; var order=new List<string>();
                c.SeasonChanged+=()=>{seasons++;order.Add("Season");};
                c.DayChanged+=()=>{days++;complete=c.Day==1 && c.Season==Season.Summer && c.Hour==6;order.Add("Day");};
                c.TimeChanged+=()=>order.Add("Time"); c.HourChanged+=()=>order.Add("Hour");
                c.AdvanceToNextDay();
                Check("Spring 28 -> Summer 1; completed date visible; Season/Day/Time/Hour order",complete && seasons==1 && days==1 && order.SequenceEqual(new[]{"Season","Day","Time","Hour"}));
                c = Clock(1550,28,Season.Winter); c.AdvanceToNextDay();
                Check("Winter 28 Year 1 -> Spring 1 Year 2",c.Year==2 && c.Season==Season.Spring && c.Day==1 && c.Hour==6);
                c = Clock(); days=0; c.DayChanged+=()=>{days++;c.AdvanceToNextDay();}; c.AdvanceToNextDay();
                Check("Reentrant day callback cannot advance twice",c.Day==2 && days==1);
                c = Clock(); c.IsPaused=true; c.AdvanceTime(100); c.IsPaused=false; c.AdvanceTime(1);
                Check("Paused seconds are not banked for catch-up",c.MinuteOfDay==370);
                c = Clock(); c.daysPerSeason=2; for(int i=0;i<8;i++)c.AdvanceToNextDay();
                Check("Configurable season length completes four seasons and one year",c.Year==2 && c.Season==Season.Spring && c.Day==1);
                c.secondsPerTick=0; Check("Invalid clock speed reports a clear configuration error",c.ConfigurationError()!=null);
            }
            finally { foreach(var go in owned) UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
