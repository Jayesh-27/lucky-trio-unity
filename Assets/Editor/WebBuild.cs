using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuckyTrio.Editor
{
    public static class WebBuild
    {
        [MenuItem("Lucky Trio/Build WebGL")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new BuildFailedException("Install Web Build Support for " + Application.unityVersion);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new BuildFailedException("Switch the active build profile to Web first.");

            var levels = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (levels.Length == 0) throw new BuildFailedException("No scenes enabled.");
            // Uncompressed files run on plain HTTP servers without Content-Encoding rules.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template = "PROJECT:LuckyTrio";
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.showDiagnostics = false;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = levels,
                target = BuildTarget.WebGL,
                locationPathName = "Build/WebGL",
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Web build failed: " + report.summary.result);
            Debug.Log($"WebGL build completed in {report.summary.totalTime.TotalSeconds:F1}s, {report.summary.totalSize} bytes");
        }
    }
}
