using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Apeirophobia.Editor
{
    public static class DemoBuild
    {
        [MenuItem("Apeirophobia/Build Windows demo")]
        public static void Build()
        {
            const string folder = "Builds/RollCall";
            Directory.CreateDirectory(folder);
            // Keep the graduation game's scene list and build indices intact.
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Scenes/Gameplay/RollCall.unity" },
                locationPathName = folder + "/Apeirophobia.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new UnityEditor.Build.BuildFailedException("Roll Call build " + report.summary.result);
            Debug.Log("Demo built at " + report.summary.outputPath);
        }
    }
}
