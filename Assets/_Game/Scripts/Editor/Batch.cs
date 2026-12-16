using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The cloud compile check's one entry point: runs the self tests, writes Logs/selftest.txt, then renders the
    /// screens to Logs/Shots so a change can be looked at without a device. It builds nothing, so it can never produce
    /// or publish an ipa; that is deliberate while the port is in progress.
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
                Tests.Run();                    // writes Logs/selftest.txt
            }
            catch (Exception e)
            {
                // no self-test file means the project did not compile or the run died: that is a real failure
                Debug.LogException(e);
                code = 1;
            }
            try
            {
                Shots.Render();                 // Logs/Shots/*.png
            }
            catch (Exception e)
            {
                // a render problem must not hide a good compile; the shots are evidence, not a gate
                Debug.LogException(e);
            }
            EditorApplication.Exit(code);
        }
    }
}
