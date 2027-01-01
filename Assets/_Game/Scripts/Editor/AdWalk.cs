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
        static double _from; static int _frames; static Type _game;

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
            _from = EditorApplication.timeSinceStartup;
            _game = Type.GetType("Maeda.Game, Assembly-CSharp");
            PlayerPrefs.DeleteAll();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.isPlaying && ++_frames == 30) _game.GetMethod("WalkStart").Invoke(UnityEngine.Object.FindAnyObjectByType(_game), null);
                if ((bool)_game.GetField("WalkDone").GetValue(null)) Finish((string)_game.GetField("WalkReport").GetValue(null));
                else if (EditorApplication.timeSinceStartup - _from > 400) Finish("1 problems: the walk did not finish, " + _frames + " frames played");
            }
            catch (Exception e) { Finish("1 problems: " + e); }
        }

        static void Finish(string report)
        {
            EditorApplication.update -= Tick;
            File.WriteAllText("Logs/adwalk.txt", report);
            Debug.Log("[Maeda] ad walk: " + report);
            EditorApplication.Exit(report.StartsWith("0 problems", StringComparison.Ordinal) ? 0 : 1);
        }
    }
}
