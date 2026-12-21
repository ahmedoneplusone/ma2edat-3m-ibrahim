using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>Runs Maeda.SelfTest and writes Logs/selftest.txt; exits 1 if any check fails.</summary>
    public static class Tests
    {
        [MenuItem("Maeda/Debug/Self Tests", priority = 62)]
        public static void Run()
        {
            foreach (string path in new[] { "Assets/_Game/Resources/Audio/Music/bayati1.ogg", "Assets/_Game/Resources/Audio/Music/bayati2.ogg",
                "Assets/_Game/Resources/Audio/Ambience/khan.ogg", "Assets/_Game/Resources/Audio/Ambience/garden.ogg" })
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null || importer.defaultSampleSettings.loadType != AudioClipLoadType.Streaming || importer.forceToMono)
                    throw new InvalidOperationException("Expected streamed, non-forced-mono audio: " + path);
            }
            var footstep = AssetImporter.GetAtPath("Assets/_Game/Resources/Audio/Sfx/step0.ogg") as AudioImporter;
            if (footstep == null || footstep.defaultSampleSettings.loadType != AudioClipLoadType.DecompressOnLoad || !footstep.forceToMono)
                throw new InvalidOperationException("Expected a low-latency mono footstep clip.");
            var type = Type.GetType("Maeda.SelfTest, Assembly-CSharp");
            string report = (string)type.GetMethod("Run").Invoke(null, null);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/selftest.txt", report);
            Debug.Log("[Maeda] self tests: " + report.Split('\n')[0]);
        }

        public static void CommandLine()
        {
            int code = 0;
            try
            {
                Run();
                if (!File.ReadAllText("Logs/selftest.txt").Contains(" 0 failed")) code = 1;
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
