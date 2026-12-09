using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FarmLab.Editor
{
    public static class Step03Validation
    {
        [MenuItem("Tools/Farm Lab/Validate Step 03 data")]
        public static void Run()
        {
            Step03Setup.Setup();
            var report=new StringBuilder("# Step 03 Native Unity validation\n\nUnity "+Application.unityVersion+" / "+DateTime.UtcNow.ToString("u")+"\n\n");
            void Check(string message,bool passed)
            {
                report.AppendLine("- "+(passed ? "PASS" : "FAIL")+": "+message);
                File.WriteAllText("Assets/Docs/Step03/VALIDATION.md",report.ToString());
                if(!passed) throw new InvalidOperationException(message);
            }
            var player=GameObject.Find("Player_Blonde");
            int count=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
            Vector3 position=player.transform.position,scale=player.transform.localScale;
            var controller=player.GetComponent<Animator>().runtimeAnimatorController;
            var clips=controller.animationClips;
            Check("24 new clips; 80 new source-derived sprites; no Rival animation references",clips.Length==24 &&
                Directory.GetFiles(Step03Setup.Art,"*.png").Length==80 && clips.All(c=>AnimationUtility.GetObjectReferenceCurveBindings(c).All(b=>
                    AnimationUtility.GetObjectReferenceCurve(c,b).All(k=>AssetDatabase.GetAssetPath(k.value).StartsWith(Step03Setup.Art)))));
            foreach(var clip in clips.Where(c=>!c.name.StartsWith("Idle") && !c.name.StartsWith("Walk")))
            {
                var events=AnimationUtility.GetAnimationEvents(clip);
                Check(clip.name+" hit at .16s, end .32s",events.Length==2 && Mathf.Approximately(events[0].time,.16f) && Mathf.Approximately(events[1].time,.32f));
            }
            Check("All sprites have 180 PPU, foot pivot (192,40), Point/uncompressed/no mipmap",Directory.GetFiles(Step03Setup.Art,"*.png").All(path=>{
                var s=AssetDatabase.LoadAssetAtPath<Sprite>(path); var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                return s!=null && s.pixelsPerUnit==180 && Vector2.Distance(s.pivot,new Vector2(192,40))<.001f &&
                    importer.filterMode==FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression==TextureImporterCompression.Uncompressed;
            }));
            for(int i=0;i<4;i++)
            {
                var item=Step02Setup.Item(Step03Setup.ToolIds[i]);
                Check(item.id+" native Tools.png icon and maxStack=1",item.toolKind==(ToolKind)(i+1) && item.maxStack==1 &&
                    item.icon.name=="ToolIcon_"+item.id && AssetDatabase.GetAssetPath(item.icon)=="Assets/素材/Tools.png");
            }
            Check("Same player physics, sorting, camera reference and scale=1",player.GetComponent<Rigidbody2D>()!=null && player.GetComponent<Collider2D>()!=null &&
                player.GetComponent<FootSorting>()!=null && UnityEngine.Object.FindFirstObjectByType<PixelCameraFollow>().target==player.transform && scale==Vector3.one);
            Check("One Canvas/EventSystem; dialogue reuses existing inventory Canvas",UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length==1 &&
                UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1 && player.GetComponent<PlayerInteraction>().ui.GetComponent<InventoryUI>()!=null);
            Check("Four NPCs + sign, two trees + two rock probes",UnityEngine.Object.FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None).Length==5 &&
                UnityEngine.Object.FindObjectsByType<ToolTargetProbe>(FindObjectsSortMode.None).Count(p=>p.acceptedTool==ToolKind.Axe)==2 &&
                UnityEngine.Object.FindObjectsByType<ToolTargetProbe>(FindObjectsSortMode.None).Count(p=>p.acceptedTool==ToolKind.Pickaxe)==2);
            Step03Setup.Setup();
            Check("Rerun retains object count, player transform and controller reference",count==UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length &&
                player.transform.position==position && player.transform.localScale==scale && player.GetComponent<Animator>().runtimeAnimatorController==controller);
            Debug.Log("STEP03_DATA_CHECK_COMPLETE");
        }
    }
}
