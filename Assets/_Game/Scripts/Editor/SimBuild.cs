using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Builds the game for the iOS Simulator, so the app can be run and photographed on the machine that builds it.
    /// This exists because a second Unity editor cannot be licensed on a hosted runner (the seat belongs to the process
    /// that activated it), while a build from the licensed process is allowed. The simulator then draws the game for
    /// real, and `xcrun simctl io booted screenshot` captures it with no Unity involvement at all.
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

        /// <summary>
        /// Asks Unity for a simulator build. The property and its enum were both renamed in Unity 6 (iOSBuildConfigType
        /// became iOSXcodeBuildConfig, iOSBuildType became XcodeBuildConfig), so this is set by name: a rename then
        /// costs a log line instead of a broken compile, and the build still runs as a device build if it cannot be set.
        /// </summary>
        static void UseSimulator()
        {
            // Unity 6 renamed this enum more than once, and the value is not literally "Simulator" (a build with that
            // name failed with "Requested value 'Simulator' was not found"). So: print every name the property offers,
            // then pick the one that looks like the simulator. If nothing matches, the log says so and the build stays
            // a device build, which is loud rather than silent.
            SetEnumByProperty(typeof(EditorUserBuildSettings), null, "iOSXcodeBuildConfig");

            // The switch that actually decides which il2cpp.a is shipped. PlayerSettings.iOS is a nested class, not a
            // property, which is why the property lookup above missed it: "no iOS on PlayerSettings".
            SetNestedEnumProperty(typeof(PlayerSettings), "iOS", "sdkVersion");
        }

        static void SetNestedEnumProperty(Type owner, string nestedName, string propName)
        {
            var nested = owner.GetNestedType(nestedName, BindingFlags.Public | BindingFlags.NonPublic);
            if (nested == null) { Debug.LogWarning("[Maeda] no nested type " + nestedName + " on " + owner.Name); return; }
            var prop = nested.GetProperty(propName, BindingFlags.Public | BindingFlags.Static);
            if (prop == null) { Debug.LogWarning("[Maeda] no " + propName + " on " + nested.FullName); return; }
            if (!prop.PropertyType.IsEnum) { Debug.LogWarning("[Maeda] " + propName + " is not an enum"); return; }
            var names = Enum.GetNames(prop.PropertyType);
            Debug.Log("[Maeda] " + nestedName + "." + propName + " options: " + string.Join(", ", names));
            foreach (var candidate in names)
            {
                if (candidate.IndexOf("sim", StringComparison.OrdinalIgnoreCase) < 0) continue;
                try
                {
                    prop.SetValue(null, Enum.Parse(prop.PropertyType, candidate));
                    Debug.Log("[Maeda] " + nestedName + "." + propName + " set to " + candidate
                              + " (now " + prop.GetValue(null) + ")");
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Maeda] could not set " + propName + " to " + candidate + ": " + e.Message);
                }
            }
            Debug.LogWarning("[Maeda] no simulator value among " + string.Join(", ", names) + " for " + propName);
        }

        static void SetEnumByProperty(Type owner, string instanceProperty, string name)
        {
            object target = null;
            Type type = owner;
            if (!string.IsNullOrEmpty(instanceProperty))
            {
                var outer = owner.GetProperty(instanceProperty, BindingFlags.Public | BindingFlags.Static);
                if (outer == null) { Debug.LogWarning("[Maeda] no " + instanceProperty + " on " + owner.Name); return; }
                target = outer.GetValue(null);
                if (target == null) { Debug.LogWarning("[Maeda] " + instanceProperty + " is null"); return; }
                type = target.GetType();
            }

            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            if (prop == null || !prop.PropertyType.IsEnum)
            {
                Debug.LogWarning("[Maeda] " + name + " is not an enum property on " + type.Name);
                return;
            }

            var names = Enum.GetNames(prop.PropertyType);
            Debug.Log("[Maeda] " + name + " options: " + string.Join(", ", names));
            foreach (var candidate in names)
            {
                if (candidate.IndexOf("sim", StringComparison.OrdinalIgnoreCase) < 0) continue;
                try
                {
                    prop.SetValue(target, Enum.Parse(prop.PropertyType, candidate));
                    Debug.Log("[Maeda] " + name + " set to " + candidate + " (now " + prop.GetValue(target) + ")");
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Maeda] could not set " + name + " to " + candidate + ": " + e.Message);
                }
            }
            Debug.LogWarning("[Maeda] no simulator value among " + string.Join(", ", names) + " for " + name);
        }

        [MenuItem("Maeda/Build iOS Simulator", priority = 40)]
        public static int Build()
        {
            GameSetup.CreateMainScene();
            UseSimulator();
            // A development build draws the Development Console watermark over the game, which must never be in a
            // frame anyone looks at, and the editor flag wins over BuildOptions.None. Set it off and log the value.
            EditorUserBuildSettings.development = false;
            Debug.Log("[Maeda] development build: " + EditorUserBuildSettings.development);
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
            Debug.Log("[Maeda] simulator build " + summary.result + ", " + (summary.totalSize / (1024 * 1024)) + " MB, "
                      + summary.totalErrors + " errors");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/simbuild.txt",
                summary.result + "\n" + summary.totalErrors + " errors\n" + (summary.outputPath ?? "") + "\n");
            return summary.result == BuildResult.Succeeded ? 0 : 1;
        }
    }
}
