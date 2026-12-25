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
            // Anything the screens, the bot or the lessons ask for that is not in the project ends up in one file.
            var missing = new System.Collections.Generic.SortedSet<string>();
            Application.LogCallback watch = (text, stack, kind) => { if (text.Contains("missing sprite") || text.Contains("no atlas at")) missing.Add(text); };
            Application.logMessageReceived += watch;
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
                    Shoot($"Logs/Review/{name}.jpg", name.StartsWith("ipad_") ? 2080 : 3376, 90, name.StartsWith("wide_") ? 3466 : 0);
                    File.WriteAllText($"Logs/Review/{name}.txt", (string)type.GetMethod("ReviewHits").Invoke(game, null));
                }
                catch (Exception e) { File.WriteAllText($"Logs/Review/{name}.error.txt", e.ToString()); Debug.LogWarning("[Maeda] review " + name + ": " + e); }
            }
            foreach (string motion in (string[])type.GetField("ReviewMotions").GetValue(null))
            {
                var part = motion.Split(' ');
                float gap = float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture);
                try
                {
                    PlayerPrefs.DeleteAll();
                    ForgetPictures(type.Assembly);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var game = new GameObject("Game").AddComponent(type);
                    type.GetMethod("ReviewSetup").Invoke(game, new object[] { part[0] });
                    for (int i = 0; i < int.Parse(part[1]); i++)
                    {
                        type.GetMethod("ReviewStep").Invoke(game, new object[] { i == 0 ? 1f / 30f : gap });
                        Shoot($"Logs/Review/{part[0]}_{i:00}.jpg", 3376, 60);
                    }
                }
                catch (Exception e) { File.WriteAllText($"Logs/Review/{part[0]}.error.txt", e.ToString()); Debug.LogWarning("[Maeda] review " + motion + ": " + e); }
            }
            Play(type);
            Application.logMessageReceived -= watch;
            File.WriteAllText("Logs/Review/missing_art.txt", missing.Count + " missing\n" + string.Join("\n", missing));
            PlayerPrefs.DeleteAll();
        }

        /// <summary>The bot plays a spread of days with no upgrades, so a change to the kitchen's rules shows here first.</summary>
        static void Play(Type type)
        {
            var trace = new System.Text.StringBuilder();
            var log = new System.Text.StringBuilder("day player wins stars left fed/goal angry\n");
            foreach (int day in new[] { 1, 2, 4, 6, 9, 12, 16, 20, 24, 28, 36, 44, 56 })
                foreach (var (who, reaction) in new[] { ("quick", .55f), ("average", .9f) })
                {
                    float wins = 0, stars = 0, left = 0, fed = 0, angry = 0; string goal = "";
                    try
                    {
                        PlayerPrefs.DeleteAll();
                        ForgetPictures(type.Assembly);
                        EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                        var game = new GameObject("Game").AddComponent(type);
                        if (day == 20 && who == "quick") type.GetField("SimLog").SetValue(null, (Action<string>)(m => trace.AppendLine(m)));
                        for (int run = 0; run < 3; run++)
                        {
                            var p = ((string)type.GetMethod("Simulate").Invoke(game, new object[] { day, reaction, day * 101 + run * 7 })).Split(' ');
                            wins += int.Parse(p[0]); stars += int.Parse(p[1]); left += float.Parse(p[2]); fed += int.Parse(p[3]); goal = p[4]; angry += int.Parse(p[5]);
                        }
                        type.GetField("SimLog").SetValue(null, null);
                        log.AppendLine($"{day} {who} {wins}/3 {stars / 3:0.0} {left / 3:0} {fed / 3:0.0}/{goal} {angry / 3:0.0}");
                    }
                    catch (Exception e) { log.AppendLine($"{day} {who} error {e.InnerException?.Message ?? e.Message}"); }
                }
            log.AppendLine("lessons");
            foreach (int day in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 20, 21, 22, 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 })
            {
                string result;
                try
                {
                    PlayerPrefs.DeleteAll();
                    ForgetPictures(type.Assembly);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    result = (string)type.GetMethod("LessonCheck").Invoke(new GameObject("Game").AddComponent(type), new object[] { day });
                }
                catch (Exception e) { result = "error " + (e.InnerException ?? e); }
                log.AppendLine(day + " " + result);
            }
            File.WriteAllText("Logs/Review/bot.txt", log.ToString()); File.WriteAllText("Logs/Review/bot_day20.txt", trace.ToString());
        }

        static void Shoot(string file, int w, int quality, int wide = 0)
        {
            const int h = 1560;
            if (wide > 0) w = wide;
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render(); cam.Render();   // the first batch-mode render can bind the wrong textures
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(quality));
            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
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
