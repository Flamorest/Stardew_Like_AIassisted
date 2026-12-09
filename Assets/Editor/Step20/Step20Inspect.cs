using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step20Inspect
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Step11Setup.ScenePath);Physics2D.SyncTransforms();var game=UnityEngine.Object.FindFirstObjectByType<SaveSystem>();var nav=game.npcs[0].navigation;var report=new StringBuilder();
            foreach(var rect in new[]{new RectInt(59,62,6,3),new RectInt(51,65,5,4),new RectInt(59,66,6,2),new RectInt(51,70,7,2)})
            {
                report.AppendLine("REGION "+rect);
                foreach(var cell in rect.allPositionsWithin)
                {
                    var c=(Vector3Int)cell;var pos=nav.grid.GetCellCenterWorld(c);var hits=Physics2D.OverlapBoxAll(pos,new Vector2(.96f,.96f),0).Where(h=>!h.isTrigger&&h.GetComponent<PlayerMovement2D>()==null&&h.GetComponent<NpcInteractable>()==null).Select(h=>h.name).ToArray();
                    report.AppendLine(c+" ground="+nav.ground.HasTile(c)+" path="+game.placement.paths.HasTile(c)+" detail="+nav.details.HasTile(c)+" hits="+string.Join(",",hits));
                }
            }
            string root=Step19Input.Root.EndsWith(".s20")?Path.GetFullPath(".."):Step19Input.Root;Directory.CreateDirectory(Path.Combine(root,"Logs/Step20"));File.WriteAllText(Path.Combine(root,"Logs/Step20/SceneScan.txt"),report.ToString());Debug.Log("STEP20_READONLY_INSPECT_COMPLETE");
        }
    }
}
