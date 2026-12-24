using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Photographs every screen into Logs/Review, with each screen's tap areas beside it, so the layout and the
    /// buttons can be checked without a phone. It changes PlayerPrefs, so it refuses to run on a person's own machine.
    /// </summary>
    public static class Review
    {
        public static void Render()
        {
            if (!Application.isBatchMode) { Debug.LogWarning("[Maeda] review frames are for the cloud check only"); return; }
            var type = Type.GetType("Maeda.Game, Assembly-CSharp");
            var screens = (string[])type.GetField("ReviewScreens").GetValue(null);
            Directory.CreateDirectory("Logs/Review");
            GameSetup.CreateMainScene();
            foreach (string name in screens)
            {
                try
                {
                    PlayerPrefs.DeleteAll();
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var game = new GameObject("Game").AddComponent(type);
                    type.GetMethod("ReviewSetup").Invoke(game, new object[] { name });
                    var cam = Camera.main;
                    var rt = new RenderTexture(1688, 780, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = rt; cam.Render(); cam.Render();   // the first batch-mode render can bind the wrong textures
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1688, 780, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1688, 780), 0, 0); tex.Apply();
                    File.WriteAllBytes($"Logs/Review/{name}.png", tex.EncodeToPNG());
                    File.WriteAllText($"Logs/Review/{name}.txt", (string)type.GetMethod("ReviewHits").Invoke(game, null));
                    RenderTexture.active = null; cam.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
                }
                catch (Exception e) { File.WriteAllText($"Logs/Review/{name}.error.txt", e.ToString()); Debug.LogWarning("[Maeda] review " + name + ": " + e); }
            }
            PlayerPrefs.DeleteAll();
        }
    }
}
