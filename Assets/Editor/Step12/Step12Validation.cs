using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
namespace FarmLab.Editor
{
    public static class Step12Validation
    {
        static StringBuilder report;static int failures;
        [MenuItem("Tools/Farm Lab/Validate Step 12")]
        public static void Run()
        {
            Step12Setup.Setup();report=new StringBuilder("# Step12 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n此文件为原生资源/场景/物理路径检查，真实输入另见 PLAYMODE_VALIDATION。\n\n");failures=0;
            var t=UnityEngine.Object.FindFirstObjectByType<InteriorTransition>();
            Check("One original player, camera, clock, wallet, EventSystem, inventory UI",UnityEngine.Object.FindObjectsByType<PlayerMovement2D>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<PlayerWallet>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<InventoryUI>(FindObjectsSortMode.None).Length==1);
            Check("Three outdoor E doors, original sleep/shop components retained with retired colliders",UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Length==3 && t.originalSleep!=null && t.originalShop.ConfigurationError()==null && !t.originalSleep.GetComponent<Collider2D>().enabled && !t.originalShop.GetComponent<Collider2D>().enabled);
            Check("Four original NPC profiles and schedule movers, no indoor clones",UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4 && UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Count(n=>n.profile!=null)==4);
            Check("Transition explicit references and one existing UI curtain",t.blockedInputs.All(b=>b!=null) && t.curtain.transform.parent==t.inventoryUI.transform && !t.curtain.gameObject.activeSelf && t.cameraFollow.mapBounds==new Rect(0,0,96,80));
            foreach(var door in UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None))Check("Build scene enabled and target configured: "+door.doorId,EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==door.scenePath) && !door.isExit && door.transition==t);
            foreach(var file in Directory.GetFiles(Step12Setup.Art,"*.png"))
            {
                var im=(TextureImporter)AssetImporter.GetAtPath(file);var s=AssetDatabase.LoadAssetAtPath<Sprite>(file);
                Check("Derived sprite import: "+s.name,s.pixelsPerUnit==16 && im.filterMode==FilterMode.Point && !im.mipmapEnabled && im.textureCompression==TextureImporterCompression.Uncompressed);
            }
            for(int i=0;i<3;i++)
            {
                var scene=EditorSceneManager.OpenScene(Step12Setup.ScenePath(i),OpenSceneMode.Additive);var room=scene.GetRootGameObjects().Single().GetComponent<InteriorRoom>();Physics2D.SyncTransforms();
                Check("No player/UI/time/wallet/NPC/camera duplicates: "+scene.name,scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<MonoBehaviour>(true)).All(b=>b is not PlayerInventory && b is not GameTime && b is not NpcInteractable && b is not PlayerWallet) && room.GetComponentsInChildren<Canvas>(true).Length==0 && room.GetComponentsInChildren<Camera>(true).Length==0);
                Check("Entry and E exit clear, room outside actual96x80 island: "+scene.name,room.cameraBounds.xMin>96+32 && Stand(room,room.entry.position) && room.exit.isExit && room.exit.transition==null && room.entry.position.y>room.exit.transform.position.y);
                var goals=i==0?new[]{new Vector2(168.5f,8.5f),new Vector2(162.5f,6.5f)}:i==1?new[]{new Vector2(235.5f,9.5f),new Vector2(226.5f,9.5f),new Vector2(243.5f,9.5f)}:new[]{new Vector2(302.5f,4.5f),new Vector2(311.5f,6.5f),new Vector2(310.5f,10.5f),new Vector2(290.5f,7.5f),new Vector2(291.5f,14.5f),new Vector2(308.5f,14.5f)};
                foreach(var goal in goals)Check("Footprint BFS from entrance: "+scene.name+" -> "+goal,Route(room,room.entry.position,goal).Count>0);
                Check("Walls block escape and furniture has solid foot colliders: "+scene.name,!Stand(room,new Vector2(room.cameraBounds.xMin+.5f,4.5f)) && room.transform.Find("Furniture").GetComponentsInChildren<BoxCollider2D>().All(c=>!c.isTrigger && c.size.x>0));
                if(i==2)Check("Front living/side dining+kitchen/rear double+two singles and5 stable-ID anchors",room.transform.Find("Furniture/Grandparents_DoubleBed")!=null && room.transform.Find("Furniture/GranddaughterA_Bed")!=null && room.transform.Find("Furniture/GranddaughterB_Bed")!=null && room.npcAnchors.Length==5 && room.GetComponentsInChildren<NpcInteractable>().Length==0);
                EditorSceneManager.CloseScene(scene,true);
            }
            var hashes=Enumerable.Range(0,3).Select(i=>File.ReadAllText(Step12Setup.ScenePath(i))).ToArray();var oldDoors=UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Select(d=>d.transform.position).ToArray();Step12Setup.Setup();Step12Setup.Setup();
            Check("Repeated Setup preserves all room bytes and outdoor door poses, no duplicates",Enumerable.Range(0,3).All(i=>hashes[i]==File.ReadAllText(Step12Setup.ScenePath(i))) && UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Length==3 && UnityEngine.Object.FindObjectsByType<InteriorTransition>(FindObjectsSortMode.None).Length==1 && oldDoors.OrderBy(p=>p.x).SequenceEqual(UnityEngine.Object.FindObjectsByType<InteriorDoor>(FindObjectsSortMode.None).Select(d=>d.transform.position).OrderBy(p=>p.x)));
            report.Append("\nWindows Build / 人工多分辨率 / 长期手动：NOT TESTED。\n");File.WriteAllText("Assets/Docs/Step12/VALIDATION.md",report.ToString());AssetDatabase.Refresh();if(failures>0)throw new InvalidOperationException("Step12 Editor failures="+failures);Debug.Log("STEP12_EDITOR_COMPLETE failures=0");
        }
        static void Check(string label,bool ok){report.Append("- "+(ok?"PASS":"FAIL")+": "+label+"\n");if(!ok)failures++;}
        public static bool Stand(InteriorRoom room,Vector2 position)
        {
            var grid=room.GetComponentInChildren<Grid>();var floor=grid.transform.Find("Floor").GetComponent<Tilemap>();
            if(!floor.HasTile(grid.WorldToCell(position)))return false;
            return !Physics2D.OverlapBoxAll(position+new Vector2(0,.2f),new Vector2(.75f,.5f),0).Any(c=>!c.isTrigger && c.GetComponent<PlayerMovement2D>()==null);
        }
        public static List<Vector2> Route(InteriorRoom room,Vector2 from,Vector2 to)
        {
            var start=Vector2Int.FloorToInt(from);var goal=Vector2Int.FloorToInt(to);var previous=new Dictionary<Vector2Int,Vector2Int>{{start,start}};var q=new Queue<Vector2Int>();q.Enqueue(start);
            while(q.Count>0 && !previous.ContainsKey(goal))
            {
                var cell=q.Dequeue();foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left})
                {var next=cell+step;if(previous.ContainsKey(next) || !Stand(room,next+Vector2.one*.5f))continue;previous[next]=cell;q.Enqueue(next);}
            }
            var path=new List<Vector2>();if(!previous.ContainsKey(goal))return path;for(var cell=goal;cell!=start;cell=previous[cell])path.Add(cell+Vector2.one*.5f);path.Reverse();return path;
        }
    }
}
