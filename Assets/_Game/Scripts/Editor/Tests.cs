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
