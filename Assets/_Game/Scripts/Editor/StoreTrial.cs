using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    // TEMP: self tests, a few pictures, then Game.StoreWalk in play mode with Unity's pretend store. Not for the game's branch.
    public static class StoreTrial
    {
        const string Flag = "maeda.storewalk";

        public static void Verify()
        {
            Directory.CreateDirectory("Logs/Review");
            try { Tests.Run(); } catch (Exception e) { Debug.LogException(e); File.WriteAllText("Logs/selftest.txt", "died " + e); }
            try { Pictures(); } catch (Exception e) { Debug.LogException(e); }
            PlayerPrefs.DeleteAll();
            SessionState.SetBool(Flag, true);
            Arm();
        }

        public static void Aab()
        {
            int code = 1;
            try { GameSetup.CreateMainScene(); code = BuildTools.Android(true) == null ? 1 : 0; } catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        static void Pictures()
        {
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var type = Type.GetType("Maeda.Game, Assembly-CSharp"); var shoot = typeof(Review).GetMethod("Shoot", Any);
            GameSetup.CreateMainScene();
            string missing = ""; Application.LogCallback watch = (text, stack, kind) => { if (text.Contains("missing sprite") || text.Contains("no atlas at")) missing += text + "\n"; };
            Application.logMessageReceived += watch;
            foreach (string name in new[] { "coins", "coins_soon", "coins_store", "coins_abroad", "settings", "settings_paid", "win_ad", "lose_ad" })
            {
                try
                {
                    PlayerPrefs.DeleteAll();
                    typeof(Review).GetMethod("ForgetPictures", Any).Invoke(null, new object[] { type.Assembly });
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var game = new GameObject("Game").AddComponent(type);
                    type.GetMethod("ReviewSetup").Invoke(game, new object[] { name });
                    type.GetMethod("ReviewSettle").Invoke(game, null);
                    shoot.Invoke(null, new object[] { $"Logs/Review/{name}.jpg", 1300, 72, 0, 600 });
                }
                catch (Exception e) { Debug.LogWarning("[Maeda] review " + name + ": " + e); missing += name + " " + e + "\n"; }
            }
            Application.logMessageReceived -= watch;
            File.WriteAllText("Logs/Review/problems.txt", missing == "" ? "no picture missing" : missing);
        }

        // Unity loads the code again right after this method returns; the game starts only once the editor has been quiet.
        [InitializeOnLoadMethod]
        static void Arm()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            double from = EditorApplication.timeSinceStartup;
            void Tick()
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) from = EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup - from < 8) return;
                EditorApplication.update -= Tick;
                SessionState.SetBool(Flag, false);
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                Type.GetType("Maeda.Game, Assembly-CSharp").GetField("StoreCheck", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
                Debug.Log("[Maeda] entering play mode");
                EditorApplication.EnterPlaymode();
            }
            EditorApplication.update += Tick;
        }
    }
}
