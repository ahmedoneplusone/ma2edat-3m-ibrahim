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
        const string Flag = "maeda.adwalk";

        public static void Verify()
        {
            Directory.CreateDirectory("Logs");
            try { Tests.Run(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
            PlayerPrefs.DeleteAll();
            SessionState.SetBool(Flag, true);
            Arm();
        }

        // Unity loads the code again right after this method returns. In play mode that wipes half of the running game, so
        // the game starts only once the editor has been quiet for a few seconds.
        [InitializeOnLoadMethod]
        static void Arm()
        {
            if (!SessionState.GetBool(Flag, false)) return;
            Debug.Log("[Maeda] walk: armed");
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
                Debug.Log("[Maeda] entering play mode");
                EditorApplication.EnterPlaymode();
            }
            EditorApplication.update += Tick;
        }
    }
}
