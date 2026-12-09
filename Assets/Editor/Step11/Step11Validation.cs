using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;

namespace FarmLab.Editor
{
    public static class Step11Validation
    {
        static StringBuilder report;
        [MenuItem("Tools/Farm Lab/Validate Step 11")]
        public static void Run()
        {
            Step11Setup.Setup();report=new StringBuilder("# Step11 Editor / API 验证\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+" UTC\n\n真实Grid/Tilemap/Collider原生查询和BFS数据，移动/输入另见Play报告。\n\n");
            var movers=Step11Setup.Objects.Select(n=>GameObject.Find(n).GetComponent<NpcScheduleMover>()).ToArray();
            Check("Exactly4 movers on original NPC roots, original interaction/Profile identities",UnityEngine.Object.FindObjectsByType<NpcScheduleMover>(FindObjectsSortMode.None).Length==4 &&
                movers.All(m=>m.ConfigurationError()==null && m.npc.gameObject==m.gameObject && m.GetComponents<SpriteRenderer>().Length==1 && m.GetComponents<CapsuleCollider2D>().Length==1 && m.GetComponents<NpcInteractable>().Length==1) &&
                movers.Select(m=>m.npc.profile.id).SequenceEqual(new[]{"grandpa","grandma","granddaughter_a","granddaughter_b"}));
            Check("Original four spawn poses/foot collider/renderers retained in Edit Mode",movers.Select(m=>m.transform.position).SequenceEqual(new[]{new Vector3(57,24),new Vector3(69,22),new Vector3(63,20),new Vector3(79,17)}) &&
                movers.All(m=>m.transform.localScale==Vector3.one && m.GetComponent<CapsuleCollider2D>().size==new Vector2(.65f,.4f) && m.GetComponent<CapsuleCollider2D>().offset==new Vector2(0,.2f) && !m.GetComponent<CapsuleCollider2D>().isTrigger) &&
                movers.Select(m=>m.GetComponent<SpriteRenderer>().sprite.name).SequenceEqual(Step11Setup.Names));
            Check("Kinematic bodies keep original E collider and existing Default-layer player collisions",movers.All(m=>m.GetComponents<Rigidbody2D>().Length==1 && m.GetComponent<Rigidbody2D>().bodyType==RigidbodyType2D.Kinematic &&
                !m.GetComponent<Rigidbody2D>().useFullKinematicContacts && m.GetComponent<Rigidbody2D>().gravityScale==0 && m.obstacleMask.value==1 && m.gameObject.layer==0) && !Physics2D.GetIgnoreLayerCollision(0,0) &&
                UnityEngine.Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).Where(c=>!c.isTrigger).All(c=>(movers[0].obstacleMask.value & (1<<c.gameObject.layer))!=0));
            Check("Period boundaries include midnight in evening, morning starts06:00",new[]{0,1,2,5,18,20,23}.All(h=>NpcScheduleMover.PeriodAt(h)==2) && new[]{6,7,11}.All(h=>NpcScheduleMover.PeriodAt(h)==0) && new[]{12,13,17}.All(h=>NpcScheduleMover.PeriodAt(h)==1));
            Physics2D.SyncTransforms();
            for(int i=0;i<4;i++)
            {
                var m=movers[i];var path=Step11Setup.PathFor(m.npc);var from=m.grid.WorldToCell(m.transform.position);
                Check("All4 directions have correct-person16x32 frames,16PPU and foot pivot: "+m.npc.profile.id,new[]{m.down,m.right,m.up,m.left}.All(frames=>frames.Length==4 && frames.All(s=>s.rect.size==new Vector2(16,32) && s.pixelsPerUnit==16 && s.pivot==new Vector2(8,0) && AssetDatabase.GetAssetPath(s).Contains("/"+Step11Setup.Names[i]+"/"))) &&
                    m.npc.profile.portrait.rect.size==new Vector2(64,64) && AssetDatabase.GetAssetPath(m.npc.profile.portrait).Contains("/Step10/"));
                Check("Home and3 distinct goals are clear and meaningfully separated: "+m.npc.profile.id,path.CanWalk(m.homeCell) && m.schedule.Select(s=>s.targetCell).Distinct().Count()==3 &&
                    Vector3Int.Distance(m.schedule[0].targetCell,m.schedule[1].targetCell)>=3 && Vector3Int.Distance(m.schedule[1].targetCell,m.schedule[2].targetCell)>=3 && path.FindPath(m.homeCell,m.schedule[0].targetCell).Count>0);
                for(int j=0;j<3;j++)
                {
                    var route=path.FindPath(from,m.schedule[j].targetCell);
                    Check("Reachable footprint-safe4-neighbour route within36s period: "+m.npc.profile.id+" / "+j,route.Count>0 && route.All(path.CanWalk) && route.Skip(1).Select((c,k)=>c-route[k]).All(d=>Mathf.Abs(d.x)+Mathf.Abs(d.y)==1) && (route.Count+2)/m.moveSpeed<36);
                    from=m.schedule[j].targetCell;
                }
            }
            var first=movers[0];var query=Step11Setup.PathFor(first.npc);
            Check("Water/pond and out-of-bounds are never paths",!query.CanWalk(new Vector3Int(0,0)) && !query.CanWalk(new Vector3Int(44,49)) && !query.CanWalk(new Vector3Int(-1,24)) && !query.CanWalk(new Vector3Int(96,24)));
            Check("Actual house/fishshop/farmhouse/fence/trunk/stone/ore solids reject NPC footprint",new[]{new Vector2(58,28),new Vector2(75,26),new Vector2(28,66),new Vector2(38.5f,70.3f),new Vector2(20,64),new Vector2(24,57),new Vector2(22,58)}.All(p=>!query.CanStand(p)));
            Check("Explicit board surface is walkable even where ground tile is absent",!first.ground.HasTile(new Vector3Int(75,10)) && first.details.GetTile(new Vector3Int(75,10))==first.boardTile && query.CanWalk(new Vector3Int(75,10)));
            var deep=first.grid.transform.Find("DeepWaterCollision").GetComponents<Collider2D>();var enabled=deep.Select(c=>c.enabled).ToArray();
            try
            {
                foreach(var c in deep)c.enabled=false;Physics2D.SyncTransforms();
                Check("No-collider sea still rejected by real tile surface rule",!query.CanWalk(new Vector3Int(0,0)) && !query.CanWalk(new Vector3Int(44,49)));
                bool shore=false;
                for(int x=0;x<96 && !shore;x++)for(int y=0;y<80 && !shore;y++)
                {var cell=new Vector3Int(x,y);if(first.ground.HasTile(cell) && !first.ground.HasTile(cell+Vector3Int.right) && first.details.GetTile(cell+Vector3Int.right)!=first.boardTile && query.CanWalk(cell))shore=!query.CanStand((Vector2)first.grid.GetCellCenterWorld(cell)+Vector2.right*.45f);}
                Check("Shore footprint rejects body overhang, not just centre point",shore);
            }
            finally{for(int i=0;i<deep.Length;i++)deep[i].enabled=enabled[i];Physics2D.SyncTransforms();}
            var detour=query.FindPath(new Vector3Int(54,28),new Vector3Int(62,28));
            Check("BFS routes around actual BeachHome instead of straight through it",detour.Count>9 && detour.All(query.CanWalk));
            var blocked=query.FindPath(new Vector3Int(57,24),new Vector3Int(75,26));Check("Blocked goal and isolated water return an empty path",blocked.Count==0 && query.FindPath(new Vector3Int(57,24),new Vector3Int(0,0)).Count==0);
            var tree=UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).First(r=>r.transform.position==new Vector3(20,64)).GetComponent<BoxCollider2D>();
            try{tree.enabled=false;Physics2D.SyncTransforms();Check("Next path query sees a cleared resource collider without map rebake",query.CanStand(new Vector2(20,64)));}finally{tree.enabled=true;Physics2D.SyncTransforms();}
            Check("Business entrances stay clear of all configured standing goals",movers.SelectMany(m=>m.schedule.Select(s=>(Vector2)m.grid.GetCellCenterWorld(s.targetCell))).All(p=>Vector2.Distance(p,new Vector2(73.5f,23.9f))>1.5f && Vector2.Distance(p,new Vector2(69,23.9f))>1.1f));
            Check("Original shared UI/time/economy/field/resources retained",UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<NpcDialogueUI>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<GameTime>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None).Length==2 && UnityEngine.Object.FindObjectsByType<CraftingStation>(FindObjectsSortMode.None).Length==1 && UnityEngine.Object.FindObjectsByType<ShopStation>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<GatherableResource>(FindObjectsSortMode.None).Length==58 && UnityEngine.Object.FindFirstObjectByType<FarmField>().width==12);
            int transforms=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            var oldGoals=first.schedule.ToArray();var oldHome=first.homeCell;float speed=first.moveSpeed,fps=first.framesPerSecond;float mass=first.GetComponent<Rigidbody2D>().mass;
            string pose=EditorJsonUtility.ToJson(first.transform),shape=EditorJsonUtility.ToJson(first.GetComponent<CapsuleCollider2D>()),renderer=EditorJsonUtility.ToJson(first.GetComponent<SpriteRenderer>()),profile=EditorJsonUtility.ToJson(first.npc.profile);
            try
            {
                first.moveSpeed=3.1f;first.framesPerSecond=6;first.homeCell+=Vector3Int.left;var entry=first.schedule[1];entry.targetCell+=Vector3Int.left;first.schedule[1]=entry;first.GetComponent<Rigidbody2D>().mass=2;
                Step11Setup.Setup();Step11Setup.Setup();
                Check("Setup twice preserves edited speed/FPS/home/goal/body settings",first.moveSpeed==3.1f && first.framesPerSecond==6 && first.homeCell==oldHome+Vector3Int.left && first.schedule[1].targetCell==oldGoals[1].targetCell+Vector3Int.left && first.GetComponent<Rigidbody2D>().mass==2);
                Check("Setup adds no duplicates and preserves original pose/collider/renderer/Profile",transforms==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length && pose==EditorJsonUtility.ToJson(first.transform) && shape==EditorJsonUtility.ToJson(first.GetComponent<CapsuleCollider2D>()) && renderer==EditorJsonUtility.ToJson(first.GetComponent<SpriteRenderer>()) && profile==EditorJsonUtility.ToJson(first.npc.profile));
            }
            finally
            {
                first.moveSpeed=speed;first.framesPerSecond=fps;first.homeCell=oldHome;first.schedule=oldGoals;first.GetComponent<Rigidbody2D>().mass=mass;EditorUtility.SetDirty(first);EditorUtility.SetDirty(first.GetComponent<Rigidbody2D>());
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            }
            Debug.Log("STEP11_DATA_CHECK_COMPLETE");
        }
        static void Check(string label,bool passed)
        {report.AppendLine("- "+(passed?"PASS":"FAIL")+": "+label);File.WriteAllText("Assets/Docs/Step11/VALIDATION.md",report.ToString());if(!passed)throw new InvalidOperationException(label);}
    }
}
