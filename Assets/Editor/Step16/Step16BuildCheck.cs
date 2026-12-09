using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step16BuildCheck
    {
        public static void Build()
        {
            string output=Path.GetFullPath("../Builds/Step16-Windows/Step16.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            string[] scenes=new[]{"Assets/Scenes/Peninsula_Game.unity","Assets/Scenes/Interiors/Farmhouse_Interior.unity","Assets/Scenes/Interiors/BeachShop_Interior.unity","Assets/Scenes/Interiors/BeachFamily_Interior.unity"};
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,
                // This opt-in fixture path compiles in Release too; no DEVELOPMENT_BUILD dependency.
                extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText("../Logs/Step16-WindowsBuild.txt",report.summary.result+"\nerrors="+report.summary.totalErrors+"\nbytes="+report.summary.totalSize+"\nBuildOptions=None (Release)\nscenes="+string.Join(",",scenes)+"\npath="+output+"\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Step16 Release failed");Debug.Log("STEP16_RELEASE_BUILD_COMPLETE errors=0");
        }
    }
}
