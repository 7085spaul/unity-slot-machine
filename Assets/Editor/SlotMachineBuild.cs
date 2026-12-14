using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Editor-only helper that produces the WebGL build required for submission.
/// Run it from the Unity menu after opening the project.
/// </summary>
public static class SlotMachineBuild
{
    [MenuItem("Slot Machine/Build WebGL")]
    public static void BuildWebGL()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Build/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };

        // The documented local HTTP server serves ordinary files without custom headers.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new UnityEditor.Build.BuildFailedException($"WebGL build failed: {report.summary.result}");
        }

        Debug.Log($"WebGL build completed at {options.locationPathName}");
    }
}
