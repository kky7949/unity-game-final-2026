using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class HungryGuestsBuildTools
{
    private const string ScenePath = "Assets/01.Scene/HungryGuests.unity";

    [MenuItem("Tools/HungryGuests/Build Windows")]
    private static void BuildWindows()
    {
        string output = Path.GetFullPath(Path.Combine("..", "Builds/HungryGuests/HungryGuests.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string problem = BuildPipeline.BuildPlayer(new[] { ScenePath }, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (!string.IsNullOrEmpty(problem) || !File.Exists(output))
            throw new IOException("Windows build failed. " + problem);
        Debug.Log("Windows build saved to " + output);
    }
}
