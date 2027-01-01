using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    // TEMP: runs Game.AdWalk in play mode in the cloud check. Not for the game's branch.
    public static class AdWalk
    {
        public static void Verify()
        {
            Directory.CreateDirectory("Logs");
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType("Google.IOSResolver"); if (t == null) continue;
                foreach (string name in new[] { "CocoapodsIntegrationMethodPref", "CocoapodsIntegrationEnabled", "SwiftPackageManagerEnabled", "PodfileGenerationEnabled" })
                    Debug.Log("[Maeda] pods " + name + " = " + t.GetProperty(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(null));
            }
            try { Tests.Run(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
            PlayerPrefs.DeleteAll();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
            Debug.Log("[Maeda] entering play mode");
            EditorApplication.EnterPlaymode();
        }
    }
}
