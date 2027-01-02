using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Maeda.EditorTools
{
    // TEMP: the game for a virtual phone (x86-64). Not for the game's branch.
    public static class BackupTrial
    {
        public static void Apk()
        {
            int code = 1;
            try
            {
                GameSetup.CreateMainScene();
                ProjectSetup.ApplyProjectSettings();
                PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Debug);
                EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.development = false;
                PlayerSettings.Android.useCustomKeystore = false;
                // the virtual phone plays ARM code on a PC: frame pacing's library crashes there, and its Vulkan is not one Unity takes
                PlayerSettings.Android.optimizedFramePacing = false;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
                Directory.CreateDirectory("Builds/Android");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { GameSetup.MainScene }, locationPathName = "Builds/Android/trial.apk", target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None });
                Debug.Log("[Maeda] trial " + report.summary.result);
                code = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        public static void Aab()
        {
            int code = 1;
            try { GameSetup.CreateMainScene(); code = BuildTools.Android(true) == null ? 1 : 0; } catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }
    }
}
