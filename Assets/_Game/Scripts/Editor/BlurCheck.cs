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
    /// down lives to the end of its frame, and in the editor it does not. Writes Logs/blur.txt and Logs/Review/blur.
    /// </summary>
    public static class BlurCheck
    {
        static Action<bool> _done;
        static double _from;
        static int _frames;
        static Type _game;

        public static void Run(Action<bool> done)
        {
            if (!Application.isBatchMode) { Debug.LogWarning("[Maeda] the blur check is for the cloud check only"); done(true); return; }
            _done = done; _from = EditorApplication.timeSinceStartup; _frames = 0;
            _game = Type.GetType("Maeda.Game, Assembly-CSharp");
            PlayerPrefs.DeleteAll();
            Review.ForgetPictures(_game.Assembly);
            _game.GetMethod("BlurProgress").Invoke(null, null);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;      // so that this class is still here to read the answer
            EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.isPlaying && ++_frames == 30)
                    _game.GetMethod("BlurStart").Invoke(UnityEngine.Object.FindAnyObjectByType(_game), new object[] { "Logs/Review/blur" });
                if ((bool)_game.GetField("BlurDone").GetValue(null)) Finish((string)_game.GetField("BlurReport").GetValue(null));
                else if (EditorApplication.timeSinceStartup - _from > 420) Finish("1 problems: the walk did not finish, " + _frames + " frames played");
            }
            catch (Exception e) { Finish("1 problems: " + e); }
        }

        static void Finish(string report)
        {
            EditorApplication.update -= Tick;
            File.WriteAllText("Logs/blur.txt", report);
            Debug.Log("[Maeda] blur check: " + report);
            PlayerPrefs.DeleteAll();
            _done(report.StartsWith("0 problems", StringComparison.Ordinal));
        }
    }
}
