using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace NihongoRide.Editor
{
    public static class FirstRideWebBuild
    {
        [MenuItem("Nihongo Ride/Build technical Web baseline")]
        public static void Build()
        {
            const string scene = "Assets/FirstRide/TechnicalBaseline.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                throw new BuildFailedException("Create technical baseline first.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Unity Web Build Support.");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { scene }, locationPathName = "BuildWeb/TechnicalBaseline",
                target = BuildTarget.WebGL, options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new BuildFailedException("Technical Web build failed: " + report.summary.result);
            Debug.Log("Technical Web build succeeded: " + report.summary.totalSize + " bytes");
        }
    }
}
