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
                    ForgetPictures(type.Assembly);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var game = new GameObject("Game").AddComponent(type);
                    type.GetMethod("ReviewSetup").Invoke(game, new object[] { name });
                    type.GetMethod("ReviewSettle").Invoke(game, null);
                    var cam = Camera.main;
                    var rt = new RenderTexture(3376, 1560, 24, RenderTextureFormat.ARGB32);
                    cam.targetTexture = rt; cam.Render(); cam.Render();   // the first batch-mode render can bind the wrong textures
                    RenderTexture.active = rt;
                    var tex = new Texture2D(3376, 1560, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 3376, 1560), 0, 0); tex.Apply();
                    File.WriteAllBytes($"Logs/Review/{name}.jpg", tex.EncodeToJPG(90));
                    File.WriteAllText($"Logs/Review/{name}.txt", (string)type.GetMethod("ReviewHits").Invoke(game, null));
                    RenderTexture.active = null; cam.targetTexture = null;
                    UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
                }
                catch (Exception e) { File.WriteAllText($"Logs/Review/{name}.error.txt", e.ToString()); Debug.LogWarning("[Maeda] review " + name + ": " + e); }
            }
            PlayerPrefs.DeleteAll();
        }

        /// <summary>
        /// Opening a scene unloads the pictures the game drew for itself (the HUD pills, the rings), but its static
        /// caches still point at them. The game never changes scene; this tool does, so it empties the caches.
        /// </summary>
        static void ForgetPictures(System.Reflection.Assembly game)
        {
            const System.Reflection.BindingFlags Statics = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (var type in game.GetTypes())
            {
                if (type.Namespace != "Maeda" || type.ContainsGenericParameters) continue;
                foreach (var field in type.GetFields(Statics))
                {
                    if (field.IsLiteral) continue;
                    var kind = field.FieldType;
                    if ((kind == typeof(Sprite) || kind == typeof(Texture2D)) && !field.IsInitOnly) field.SetValue(null, null);
                    else if (kind.IsGenericType && kind.GetGenericTypeDefinition() == typeof(System.Collections.Generic.Dictionary<,>)
                        && (kind.GetGenericArguments()[1] == typeof(Sprite) || kind.GetGenericArguments()[1] == typeof(Texture2D)))
                        (field.GetValue(null) as System.Collections.IDictionary)?.Clear();
                }
            }
        }
    }
}
