using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Copied only into the staged project's Editor directory by build_windows.py.
public static class WindowsPlayerBuild
{
    public static void Run()
    {
        if (Application.unityVersion != "6000.3.31f1")
            throw new InvalidOperationException("Expected Unity 6000.3.31f1.");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length != 1 || scenes[0] != "Assets/Scenes/Moonshift.unity")
            throw new InvalidOperationException("Unexpected build scene selection.");
        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "player"));
        if (Directory.Exists(output)) throw new IOException("Player directory already exists.");
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(output, "Moonshift-Whispers.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new InvalidOperationException("Windows build failed: " + report.summary.result);
        Debug.Log("MOONSHIFT WINDOWS BUILD PASS");
    }
}
