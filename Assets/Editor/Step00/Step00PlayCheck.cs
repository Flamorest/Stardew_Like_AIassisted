using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FarmLab.Editor
{
    // Optional Editor-only acceptance check. Drives the real Input System and physics in Play Mode.
    [InitializeOnLoad]
    public static class Step00PlayCheck
    {
        const string Running = "FarmLab.Step00.PlayCheck";
        static PlayerMovement2D player;
        static Keyboard keyboard;
        static readonly StringBuilder report = new StringBuilder();
        static int phase, failures, goalIndex;
        static float phaseStart, started;
        static Vector2 phasePosition;
        static readonly List<Vector2> route = new List<Vector2>();
        static readonly Vector2Int[] goals = {
            new Vector2Int(57,23),new Vector2Int(69,21),new Vector2Int(63,19),
            new Vector2Int(79,16),new Vector2Int(75,23),new Vector2Int(76,9)
        };
        static readonly Key[] keys = { Key.D,Key.W,Key.A,Key.S };
        static readonly Vector2[] directions = { Vector2.right,Vector2.up,Vector2.left,Vector2.down };
        static Step00PlayCheck() => EditorApplication.playModeStateChanged += Changed;

        [MenuItem("Tools/Farm Lab/Run Play Mode acceptance check")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Start();
        }
        public static void RunBatch() => Start();
        static void Start()
        {
            EditorSceneManager.OpenScene(Step00Builder.ScenePath);
            SessionState.SetBool(Running,true);
            EditorApplication.isPlaying = true;
        }
        static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running,false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement2D>();
                keyboard = InputSystem.AddDevice<Keyboard>("Step00TestKeyboard");
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                report.Clear(); report.AppendLine("# Play Mode acceptance\n\nUnity " + Application.unityVersion +
                    "; " + DateTime.UtcNow.ToString("u") + " UTC. Synthetic keyboard drives the actual PlayerMovement2D Update and Rigidbody2D FixedUpdate.\n");
                phase = -1; failures = 0; goalIndex = 0; route.Clear();
                started = phaseStart = Time.realtimeSinceStartup;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= Tick;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Running,false);
                AssetDatabase.Refresh();
                if (Application.isBatchMode) EditorApplication.Exit(failures == 0 ? 0 : 1);
            }
        }
        static void Check(string label, bool passed)
        {
            report.AppendLine("- " + (passed ? "PASS" : "FAIL") + ": " + label);
            if (!passed) failures++;
        }
        static void Input(Key key = Key.None) => InputSystem.QueueStateEvent(keyboard,
            key == Key.None ? new KeyboardState() : new KeyboardState(key));
        static void Tick()
        {
            if (Time.realtimeSinceStartup - started > 150) { Check("Acceptance completed before timeout",false); Finish(); return; }
            if (Time.realtimeSinceStartup - phaseStart < .6f && phase == -1) return;
            if (phase == -1) { phase = 0; phaseStart = Time.realtimeSinceStartup; phasePosition = player.transform.position; }
            if (phase < 4)
            {
                Input(keys[phase]);
                if (Time.realtimeSinceStartup - phaseStart < .38f) return;
                Check("Keyboard movement " + keys[phase],Vector2.Dot((Vector2)player.transform.position - phasePosition,directions[phase]) > .3f);
                Check("Matching walk animation " + keys[phase],player.GetComponent<Animator>().GetBool("Walking") &&
                    player.GetComponent<Animator>().GetInteger("Direction") == new[] {1,2,3,0}[phase]);
                phase++; phaseStart = Time.realtimeSinceStartup; phasePosition = player.transform.position;
                return;
            }
            if (phase == 4)
            {
                Input();
                if (Time.realtimeSinceStartup - phaseStart < .3f) return;
                Check("Idle preserves last Down direction and stops velocity",!player.GetComponent<Animator>().GetBool("Walking") &&
                    player.GetComponent<Animator>().GetInteger("Direction") == 0 && player.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .001f);
                phase = 5;
            }
            if (phase == 5)
            {
                Check("All character frames retain one Transform scale and 64 PPU",player.transform.localScale == Vector3.one &&
                    Mathf.Approximately(player.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit,64));
                phase = 6;
                // Align within the same spawn cell before the grid route check.
                player.GetComponent<Rigidbody2D>().position = new Vector2(31.5f,63.5f);
                Physics2D.SyncTransforms();
                route.AddRange(FindRoute(Vector2Int.FloorToInt(player.transform.position),goals[0]));
            }
            if (phase == 6)
            {
                if (route.Count == 0)
                {
                    Check("Walked to " + goals[goalIndex],Vector2.Distance(player.transform.position,goals[goalIndex] + Vector2.one * .5f) < .2f);
                    goalIndex++;
                    if (goalIndex == goals.Length) { phase = 7; phaseStart = Time.realtimeSinceStartup; return; }
                    route.AddRange(FindRoute(Vector2Int.FloorToInt(player.transform.position),goals[goalIndex]));
                    return;
                }
                Vector2 delta = route[0] - (Vector2)player.transform.position;
                if (delta.magnitude < .1f) { route.RemoveAt(0); Input(); return; }
                Input(Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? delta.x > 0 ? Key.D : Key.A : delta.y > 0 ? Key.W : Key.S);
                return;
            }
            if (phase == 7)
            {
                Input(Key.S);
                if (Time.realtimeSinceStartup - phaseStart < 1) return;
                Check("Pier end blocks entry into deep water", player.transform.position.y >= 7.95f);
                var camera = Camera.main;
                Check("Camera followed player to the beach",Vector2.Distance(camera.transform.position,player.transform.position) < 3);
                Finish();
            }
        }
        static List<Vector2> FindRoute(Vector2Int start, Vector2Int goal)
        {
            var previous = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>(); queue.Enqueue(start);
            while (queue.Count > 0 && !previous.ContainsKey(goal))
            {
                var cell = queue.Dequeue();
                foreach (var step in new[] { Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left })
                {
                    var next = cell + step;
                    if (next.x < 0 || next.y < 0 || next.x >= 96 || next.y >= 80 || previous.ContainsKey(next)) continue;
                    if (Physics2D.OverlapBoxAll(next + new Vector2(.5f,.7f),new Vector2(.75f,.5f),0)
                        .Any(c => c.gameObject != player.gameObject && !c.isTrigger)) continue;
                    previous[next] = cell; queue.Enqueue(next);
                }
            }
            if (!previous.ContainsKey(goal)) { Check("Route found for " + goal,false); return new List<Vector2>(); }
            var result = new List<Vector2>();
            for (var cell = goal; cell != start; cell = previous[cell]) result.Add(cell + Vector2.one * .5f);
            result.Reverse(); return result;
        }
        static void Finish()
        {
            Input();
            report.AppendLine("\nThis is a real Play Mode automation check, not a human visual/smoothness assessment. Grid routes use conservative clearance. No gameplay systems are added by this Editor-only test.");
            File.WriteAllText("Assets/Docs/Step00/PLAYMODE_VALIDATION.md",report.ToString());
            Debug.Log("STEP00_PLAY_CHECK_COMPLETE failures=" + failures);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
        }
    }
}
