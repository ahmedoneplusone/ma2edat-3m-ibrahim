using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Plays the real game for a couple of minutes and presses the buttons of every popup the home opens, to see that
    /// the menu behind them keeps one level of blur (Game.BlurWalk). Play mode, because there a popup that was taken
    /// down lives to the end of its frame, and in the editor it does not. Writes Logs/blur.txt and Logs/Review/blur,
    /// then closes the editor: 0 when all was well and the code it was given was 0.
    /// The editor may reload its scripts on the way in, which forgets every static field, so what has to last is kept in
    /// SessionState and the walk starts over.
    /// </summary>
    [InitializeOnLoad]
    public static class BlurCheck
    {
        const string On = "maeda.blur.on", Code = "maeda.blur.code", From = "maeda.blur.from";
        static int _frames;
        static bool _walking;

        static BlurCheck() { if (SessionState.GetBool(On, false)) EditorApplication.update += Tick; }

        static Type GameType => Type.GetType("Maeda.Game, Assembly-CSharp");

        public static void RunThenExit(int code)
        {
            if (!Application.isBatchMode) { Debug.LogWarning("[Maeda] the blur check is for the cloud check only"); return; }
            PlayerPrefs.DeleteAll();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            SessionState.SetBool(On, true); SessionState.SetInt(Code, code); SessionState.SetFloat(From, (float)EditorApplication.timeSinceStartup);
            _walking = false; _frames = 0;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - SessionState.GetFloat(From, 0f) > 480) { Finish("1 problems: the walk did not finish"); return; }
                var type = GameType;
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    _walking = false; _frames = 0;
                    Review.ForgetPictures(type.Assembly);
                    type.GetMethod("BlurProgress").Invoke(null, null);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (!EditorApplication.isPlaying || ++_frames < 60) return;
                if (!_walking)
                {
                    // scripts reloaded while it was playing leave a game without its fields: leave, and come back in
                    if (!(bool)type.GetMethod("BlurReady").Invoke(null, null)) { Debug.Log("[Maeda] blur check: starting over"); EditorApplication.ExitPlaymode(); return; }
                    _walking = true; Debug.Log("[Maeda] blur check: walking");
                    type.GetMethod("BlurStart").Invoke(UnityEngine.Object.FindAnyObjectByType(type), new object[] { "Logs/Review/blur" });
                }
                else if ((bool)type.GetField("BlurDone").GetValue(null)) Finish((string)type.GetField("BlurReport").GetValue(null));
            }
            catch (Exception e) { Finish("1 problems: " + e); }
        }

        static void Finish(string report)
        {
            EditorApplication.update -= Tick; SessionState.SetBool(On, false);
            File.WriteAllText("Logs/blur.txt", report);
            Debug.Log("[Maeda] blur check: " + report);
            PlayerPrefs.DeleteAll();
            EditorApplication.Exit(report.StartsWith("0 problems", StringComparison.Ordinal) ? SessionState.GetInt(Code, 0) : 1);
        }
    }
}
