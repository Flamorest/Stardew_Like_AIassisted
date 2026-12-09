using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step19Setup
    {
        [MenuItem("Tools/Farm Lab/Step19/Setup incrementally")]
        public static void Menu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Setup();}
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new Exception("Exit Play first");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=Step11Setup.ScenePath)EditorSceneManager.OpenScene(Step11Setup.ScenePath);
            var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();
            var nav=UnityEngine.Object.FindFirstObjectByType<GridPathfinder>();
            if(nav!=null){Debug.Log("STEP19 already applied; manual settings retained");return;}
            var first=game.npcs[0];var shape=first.GetComponent<CapsuleCollider2D>();
            foreach(var m in game.npcs)
            {
                var s=m.GetComponent<CapsuleCollider2D>();
                if(s.size!=shape.size||s.offset!=shape.offset||s.transform.lossyScale!=shape.transform.lossyScale||m.grid!=first.grid||m.searchBounds!=first.searchBounds)throw new Exception("Shared footprint/grid mismatch; audit before configuring");
            }
            nav=new GameObject("Step19_OutdoorNavigation").AddComponent<GridPathfinder>();nav.grid=first.grid;nav.ground=first.ground;nav.details=first.details;nav.boardTile=first.boardTile;nav.bounds=first.searchBounds;nav.footprint=shape;nav.obstacleMask=first.obstacleMask;nav.placement=game.placement;nav.resources=game.resources;
            foreach(var m in game.npcs){m.navigation=nav;EditorUtility.SetDirty(m);}
            EditorUtility.SetDirty(nav);EditorSceneManager.MarkSceneDirty(game.gameObject.scene);EditorSceneManager.SaveScene(game.gameObject.scene);
            Debug.Log("STEP19_SETUP_COMPLETE shared navigation / four unchanged .65x.4 footprint offset(0,.2)");
        }
        public static void Api()
        {
            Setup();var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var nav=game.npcs[0].navigation;Physics2D.SyncTransforms();
            Directory.CreateDirectory(Path.Combine(Step19Input.Root,"Logs/Step19"));int checks=0;
            void Check(string label,bool ok){File.AppendAllText(Path.Combine(Step19Input.Root,"Logs/Step19/API.md"),"- "+(ok?"PASS ":"FAIL ")+label+"\n");if(!ok)throw new Exception(label);checks++;}
            File.WriteAllText(Path.Combine(Step19Input.Root,"Logs/Step19/API.md"),"# Actual-map A* API assertions\n\n");
            Check("One shared instance and original4 IDs",game.npcs.Length==4&&game.npcs.All(n=>n.navigation==nav)&&game.npcs.Select(n=>n.npc.profile.id).Distinct().Count()==4);
            var map=new System.Text.StringBuilder();for(int y=nav.bounds.yMax-1;y>=nav.bounds.yMin;y--){for(int x=nav.bounds.xMin;x<nav.bounds.xMax;x++)map.Append(nav.CanWalk(new Vector3Int(x,y))?'.':'#');map.AppendLine();}File.WriteAllText(Path.Combine(Step19Input.Root,"Logs/Step19/Grid.txt"),map.ToString());
            foreach(var m in game.npcs)
            {
                Vector3Int from=m.grid.WorldToCell(m.transform.position);
                foreach(var goal in m.schedule.Select(e=>e.targetCell).Concat(new[]{m.shelter.targetCell}))
                {
                    var route=nav.FindPath(from,goal,3);
                    Check(m.npc.profile.id+" schedule "+from+" -> "+goal,route.Count>0&&route[0]==from&&GridPathfinder.Manhattan(route.Last(),goal)<=3&&route.All(nav.CanWalk));
                    Check("Every edge cardinal, unit cost",route.Skip(1).Select((c,i)=>GridPathfinder.Manhattan(route[i],c)==1).All(v=>v));from=route.Last();
                }
            }
            Check("Sea and empty/out-of-bounds not walkable",!nav.CanWalk(new Vector3Int(80,3))&&!nav.CanWalk(new Vector3Int(-1,0))&&!nav.CanWalk(new Vector3Int(96,80))&&!nav.CanWalk(new Vector3Int(1,1,1)));
            Check("No route into sea / far unreachable goal",nav.FindPath(new Vector3Int(65,18),new Vector3Int(80,3)).Count==0&&nav.FindPath(new Vector3Int(65,18),new Vector3Int(0,0),3).Count==0);
            var start=new Vector3Int(65,18);var same=nav.FindPath(start,start);Check("Start equals goal returns1",same.Count==1&&same[0]==start);
            bool Walk(Vector3Int c)=>c.z==0&&c.x>=0&&c.x<5&&c.y>=0&&c.y<5&&!(c.x==2&&c.y<4);
            var detour=GridPathfinder.Search(Vector3Int.zero,new Vector3Int(4,0),Walk,out _);Check("4-neighbour Manhattan optimal U detour cost12",detour.Count==13);
            var blocked=GridPathfinder.Search(Vector3Int.zero,new Vector3Int(4,0),c=>Walk(c)&&c.y<4,out _);Check("Disconnected free target safely empty",blocked.Count==0);
            var candidates=new System.Collections.Generic.List<Vector3Int>();foreach(var c in nav.bounds.allPositionsWithin)candidates.Add((Vector3Int)c);
            var candidate=candidates.OrderBy(c=>GridPathfinder.Manhattan(c,start)).ToArray().First(c=>!nav.CanWalk(c)&&nav.FindPath(start,c,3).Count>0);
            var fallback=nav.FindPath(start,candidate,3);File.AppendAllText(Path.Combine(Step19Input.Root,"Logs/Step19/API.md"),$"Fallback example: {candidate} -> {fallback.Last()}\n");Check("Blocked actual map goal finite nearby reachable stand",fallback.Count>0&&fallback.Last()!=candidate&&GridPathfinder.Manhattan(candidate,fallback.Last())<=3);
            Check("Queries use a single static build",nav.StaticBuilds==1);
            File.AppendAllText(Path.Combine(Step19Input.Root,"Logs/Step19/API.md"),$"\nchecks={checks}; queries={nav.Queries}; worstMs={nav.WorstQueryMilliseconds:F3}; staticBuilds={nav.StaticBuilds}\n");Debug.Log("STEP19_API_COMPLETE checks="+checks);
        }
        public static void Play(){EditorSceneManager.OpenScene(Step11Setup.ScenePath);Step19Check.Run();}
        public static void Regression(){Step17Input.Start("PlacementBoundary");}
        public static void Fishing(){Step17Input.Start("Fishing");}
        public static void ApiBuild(){Api();Build();}
        public static void Final()
        {
            EditorSceneManager.OpenScene(Step11Setup.ScenePath);var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var nav=game.npcs[0].navigation;
            if(game.npcs.Length!=4||game.resources.Length!=58||game.items.Length!=43||game.chests.Length!=2||game.placement.definitions.Length!=12||game.npcs.Any(n=>n.ConfigurationError()!=null||n.navigation!=nav))throw new Exception("Step19 configuration invalid");
            var bounds=nav.bounds;float speed=game.npcs[0].moveSpeed;nav.bounds=new RectInt(1,2,90,75);game.npcs[0].moveSpeed=1.75f;Setup();if(nav.bounds.x!=1||game.npcs[0].moveSpeed!=1.75f)throw new Exception("Repeat Setup overwrites edits");nav.bounds=bounds;game.npcs[0].moveSpeed=speed;
            foreach(var room in game.rooms)EditorSceneManager.OpenScene(room.scenePath,OpenSceneMode.Additive);
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g=>g.scene.IsValid()))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0)throw new Exception("Missing script "+go.name);
            Debug.Log("STEP19_FINAL_COMPLETE 4IDs/43items/58resources/2fixedchests/12placeables/4scenes/Setup idempotent");
        }
        public static void Build()
        {
            string output=Path.Combine(Step19Input.Root,"Builds/Step19-Windows/Step19.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Step11Setup.ScenePath,"Assets/Scenes/Interiors/Farmhouse_Interior.unity","Assets/Scenes/Interiors/BeachShop_Interior.unity","Assets/Scenes/Interiors/BeachFamily_Interior.unity"},target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.None,extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText(Path.Combine(Step19Input.Root,"Logs/Step19/Build.txt"),report.summary.result+"\nerrors="+report.summary.totalErrors+"\nbytes="+report.summary.totalSize+"\nBuildOptions=None\n");if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Step19 build failed");Debug.Log("STEP19_BUILD_COMPLETE");
        }
    }
}
