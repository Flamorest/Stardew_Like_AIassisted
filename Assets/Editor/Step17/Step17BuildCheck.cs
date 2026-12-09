using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step17BuildCheck
    {
        public static void Build()
        {
            int checks=0;
            void Check(string label,bool ok){if(!ok)throw new Exception(label);File.AppendAllText("Assets/Docs/Step17/VALIDATION.md","- PASS: "+label+"\n");checks++;}
            File.AppendAllText("Assets/Docs/Step17/VALIDATION.md","\n## Final production import and contact timing\n\n");
            var frames=Directory.GetFiles(Step17AnimationSetup.Art,"*.png");
            Check("Exactly176 production frames have Point/noMips/uncompressed/180PPU/640canvas/footPivot320,160",frames.Length==176&&System.Linq.Enumerable.All(frames,p=>{
                var i=(TextureImporter)AssetImporter.GetAtPath(p);var s=AssetDatabase.LoadAssetAtPath<Sprite>(p);
                return i.filterMode==FilterMode.Point&&!i.mipmapEnabled&&i.textureCompression==TextureImporterCompression.Uncompressed&&s.pixelsPerUnit==180&&s.rect.size==new Vector2(640,640)&&s.pivot==new Vector2(320,160);
            }));
            foreach(var tool in new[]{"Axe","Pickaxe","Hoe","WateringCan"})foreach(var dir in Step17AnimationSetup.Directions)
            {
                var clip=Step17AnimationSetup.Clip(tool,dir);var events=AnimationUtility.GetAnimationEvents(clip);int frame=tool=="WateringCan"||dir=="Down"?2:3;
                Check(tool+"_"+dir+" exact single contact frame"+frame+" /0.4s end",events.Length==2&&events[0].functionName=="OnToolAnimationHit"&&Mathf.Abs(events[0].time-frame*.08f)<.001f&&events[1].functionName=="OnToolAnimationEnd"&&Mathf.Abs(events[1].time-.4f)<.001f);
            }
            Debug.Log("STEP17_FINAL_ASSET_CHECKS="+checks);
            string output=Path.GetFullPath("../Builds/Step17-Windows/Step17.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var scenes=new[]{Step17AnimationSetup.ScenePath,"Assets/Scenes/Interiors/Farmhouse_Interior.unity","Assets/Scenes/Interiors/BeachShop_Interior.unity","Assets/Scenes/Interiors/BeachFamily_Interior.unity"};
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.StandaloneWindows64,locationPathName=output,options=BuildOptions.None,extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText("../Logs/Step17-WindowsBuild.txt",report.summary.result+"\nerrors="+report.summary.totalErrors+"\nbytes="+report.summary.totalSize+"\nBuildOptions=None\npath="+output+"\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Step17 Release build failed");Debug.Log("STEP17_RELEASE_BUILD_COMPLETE errors=0");
        }
    }
}
