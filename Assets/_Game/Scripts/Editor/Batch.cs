using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The cloud compile check's entry point: runs the self tests and writes Logs/selftest.txt. It builds nothing and
    /// renders nothing, so it can never produce an ipa and it never needs a graphics device: the GameCI runner starts
    /// Unity with -nographics, which replaces the GPU with a null device, and anything that draws a frame fails there.
    /// The screens are rendered by a second, direct editor run in the workflow (Maeda.EditorTools.Shots.CommandLine).
    /// Unity -batchmode -projectPath . -executeMethod Maeda.EditorTools.Batch.Verify
    /// </summary>
    public static class Batch
    {
        public static void Verify()
        {
            int code = 0;
            try
            {
                Directory.CreateDirectory("Logs");
                Tests.Run();
                string report = File.ReadAllText("Logs/selftest.txt");
                if (!report.Split('\n')[0].EndsWith(", 0 failed", StringComparison.Ordinal))
                {
                    foreach (var line in report.Split('\n'))
                        if (line.StartsWith("FAIL", StringComparison.Ordinal)) Debug.LogError(line);
                    code = 1;
                }
                // The runner has a software renderer, so the same licensed process can photograph every screen.
                // A screen that throws is logged and skipped: a picture is evidence, not a gate.
                try { Review.Render(); }
                catch (Exception e) { Debug.LogWarning("[Maeda] review frames failed: " + e); }
            }
            catch (Exception e)
            {
                // no self-test file means the project did not compile or the run died: that is a real failure
                Debug.LogException(e);
                code = 1;
            }
            // last, because it plays the game: it closes the editor itself, with this code when all is well
            BlurCheck.RunThenExit(code);
        }
    }
}
