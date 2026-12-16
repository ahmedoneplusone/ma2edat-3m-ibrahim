using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Builds the game for the iOS Simulator, so the app can be run and photographed on the machine that builds it.
    /// This exists because a second Unity editor cannot be licensed on a hosted runner (the seat belongs to the process
    /// that activated it), while a build from the licensed process is allowed. The simulator then draws the game for
    /// real, and `xcrun simctl io booted screenshot` captures it without any Unity involvement.
    /// Unity -batchmode -projectPath . -executeMethod Maeda.EditorTools.SimBuild.CommandLine
    /// </summary>
    public static class SimBuild
    {
        const string OutDir = "build/sim";

        public static void CommandLine()
        {
            int code = 0;
            try { code = Build(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        [MenuItem("Maeda/Build iOS Simulator", priority = 40)]
        public static int Build()
        {
            GameSetup.CreateMainScene();
            // the simulator SDK, so the exported Xcode project links against the simulator slices of Unity's libraries
            EditorUserBuildSettings.iOSBuildConfigType = iOSBuildType.Simulator;
            EditorUserBuildSettings.symlinkSources = false;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameSetup.MainScene },
                locationPathName = OutDir,
                target = BuildTarget.iOS,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Maeda] simulator build {summary.result}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/simbuild.txt", summary.result + "\n" + summary.totalErrors + " errors\n");
            return summary.result == BuildResult.Succeeded ? 0 : 1;
        }
    }
}
