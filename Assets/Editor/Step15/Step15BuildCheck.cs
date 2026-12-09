using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace FarmLab.Editor
{
    public static class Step15BuildCheck
    {
        // The optional probe exists only in the isolated validation project, never in exported Assets.
        public static void Build()
        {
            string output=Path.GetFullPath("../Builds/Step15-Windows/Step15.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development,extraScriptingDefines=new[]{"FARM_LAB_SAVE_SMOKE"}});
            File.WriteAllText("../Logs/Step15-WindowsBuild.txt",report.summary.result+"\nerrors="+report.summary.totalErrors+"\nbytes="+report.summary.totalSize+"\npath="+output+"\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Windows build failed: "+report.summary.result);
            Debug.Log("STEP15_WINDOWS_BUILD_COMPLETE errors=0");
        }
    }
}
