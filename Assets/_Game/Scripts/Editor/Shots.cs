using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Renders a few screens of the game to Logs/Shots without entering play mode, to check the layout from the
    /// command line: Unity -batchmode -projectPath . -executeMethod Maeda.EditorTools.Shots.CommandLine
    /// (no -nographics: it needs the GPU). The game lives in Assembly-CSharp, so it is reached by name.
    /// </summary>
    public static class Shots
    {
        static readonly (int level, int screen, string name)[] Plan =
        {
            (1, 0, "map"), (1, 2, "intro_1"), (4, 1, "play_4"), (12, 1, "play_12"), (22, 1, "play_22"), (5, 3, "win"), (1, 4, "settings"), (1, 5, "shop"), (1, 0, "map2"), (1, 6, "shop_early"), (1, 7, "map_stars"), (6, 8, "lose"), (1, 9, "gift"), (1, 10, "tasks"), (1, 11, "looks"), (12, 12, "play_looks"), (1, 13, "map_zeinab"), (25, 2, "intro_25"), (30, 1, "play_30"), (49, 2, "intro_49"), (56, 1, "play_56"), (1, 14, "achievements"), (49, 15, "entrance_ataba"), (1, 16, "guide_1"), (8, 0, "aspect_43"),
        };

        [MenuItem("Maeda/Debug/Render Screenshots", priority = 60)]
        public static void Render()
        {
            var type = Type.GetType("Maeda.Game, Assembly-CSharp");
            if (type == null) { Debug.LogError("[Maeda] Maeda.Game not found"); return; }
            Directory.CreateDirectory("Logs/Shots");
            // the plan names screens of the finished game, which is longer than the ladder this branch holds: a level
            // past the last one is skipped rather than photographed, so the rest of the set still comes out
            var levelDef = Type.GetType("Maeda.LevelDef, Assembly-CSharp");
            int total = levelDef == null ? int.MaxValue : (int)levelDef.GetField("Total").GetValue(null);
            foreach (var (level, screen, name) in Plan)
            {
                if (level > total)
                {
                    Debug.Log($"[Maeda] shot {name} skipped: level {level} is past this build's {total}");
                    continue;
                }
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                var go = new GameObject("Game");
                var game = go.AddComponent(type);
                type.GetMethod("DebugSetup").Invoke(game, new object[] { level, screen });
                var cam = Camera.main;
                // one shot is taken on a 4:3 screen, to check the art still runs to every edge there
                bool wide = name != "aspect_43";
                var rt = new RenderTexture(wide ? 1688 : 1200, wide ? 780 : 900, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();   // the first render in batch mode can bind the wrong textures; the second is right
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes($"Logs/Shots/{name}.png", tex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                Debug.Log($"[Maeda] shot {name}");
            }
            EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);   // drop the unsaved objects
        }

        public static void CommandLine()
        {
            int code = 0;
            try { GameSetup.CreateMainScene(); Render(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
