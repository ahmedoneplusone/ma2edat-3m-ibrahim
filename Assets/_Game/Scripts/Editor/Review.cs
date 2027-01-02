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
        static readonly string[] PhoneSize = { "home", "kitchen_stove", "kitchen_reserve", "kitchen_full", "kitchen_tea", "kitchen_sauces", "coach_glass", "play_2", "tickets", "shop_1", "book" };

        /// <summary>
        /// A push with [quick] in its message leaves this file behind (unity-compile.yml): only the kitchen's pictures and
        /// the tea check, for a look at a change in minutes. A change is not done until the full check has passed too.
        /// </summary>
        static bool Quick => File.Exists("quick-pictures.txt");
        static readonly string[] QuickScreens = { "play_2", "play_20", "play_28", "play_34", "coach_glass", "coach_tea", "coach_tahini", "coach_shatta", "busy", "goal_3", "ipad_play", "ipad_kitchen_sauces", "wide_play" };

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
                if (Quick && !name.StartsWith("kitchen_") && Array.IndexOf(QuickScreens, name) < 0) continue;
                try
                {
                    PlayerPrefs.DeleteAll();
                    ForgetPictures(type.Assembly);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var game = new GameObject("Game").AddComponent(type);
                    type.GetMethod("ReviewSetup").Invoke(game, new object[] { name });
                    type.GetMethod("ReviewSettle").Invoke(game, null);
                    Shoot($"Logs/Review/{name}.jpg", name.StartsWith("ipad_") ? 2080 : 3376, 90, name.StartsWith("wide_") ? 3466 : 0);
                    if (System.Array.IndexOf(PhoneSize, name) >= 0)
                    {
                        Shoot($"Logs/Review/phone_{name}.png", 2532, 100, 0, 1170);
                        Shoot($"Logs/Review/small_{name}.png", 1624, 100, 0, 750);
                    }
                    File.WriteAllText($"Logs/Review/{name}.txt", (string)type.GetMethod("ReviewHits").Invoke(game, null));
                }
                catch (Exception e) { File.WriteAllText($"Logs/Review/{name}.error.txt", e.ToString()); Debug.LogWarning("[Maeda] review " + name + ": " + e); }
            }
            foreach (string motion in (string[])type.GetField("ReviewMotions").GetValue(null))
            {
                var part = motion.Split(' ');
                if (Quick && part[0] != "move_tea" && part[0] != "move_collect" && part[0] != "move_sauce") continue;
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
            if (!Quick) Film(type, 29, 22f);
            WriteScales();
            Play(type);
            Application.logMessageReceived -= watch;
            File.WriteAllText("Logs/Review/missing_art.txt", missing.Count + " missing\n" + string.Join("\n", missing));
            PlayerPrefs.DeleteAll();
        }

        /// <summary>One shift as film frames, thirty to the second, to be put together into a clip outside.</summary>
        static void Film(Type type, int day, float seconds)
        {
            try
            {
                PlayerPrefs.DeleteAll();
                ForgetPictures(type.Assembly);
                UnityEngine.Random.InitState(day);
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                var game = new GameObject("Game").AddComponent(type);
                type.GetMethod("FilmStart").Invoke(game, new object[] { day });
                Directory.CreateDirectory("Logs/Review/film");
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var cam = Camera.main; var rt = new RenderTexture(1920, 888, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
                var tex = new Texture2D(1920, 888, TextureFormat.RGB24, false);
                var heard = new System.Text.StringBuilder(); int frame = 0;
                var ear = type.Assembly.GetType("Maeda.Sound").GetField("Heard");
                ear.SetValue(null, (Action<string, float>)((name, volume) => heard.AppendLine(FormattableString.Invariant($"{frame / 30f:0.000} {name} {volume}"))));
                // the opening and the first rush, then a cut to the last seconds and the result
                int cut = Mathf.RoundToInt(seconds * 30f); bool jumped = false; const float Closing = 11f;
                for (int i = 0; i < cut + Closing * 30f && watch.Elapsed.TotalMinutes < 9; i++)
                {
                    frame = i;
                    if (i >= cut && !jumped)
                    {
                        jumped = true; var keep = ear.GetValue(null); ear.SetValue(null, null);
                        for (int k = 0; k < 3000 && (float)type.GetMethod("FilmLeft").Invoke(game, null) > 4f; k++) type.GetMethod("FilmFrame").Invoke(game, new object[] { 1f / 30f, .5f });
                        ear.SetValue(null, keep);
                    }
                    type.GetMethod("FilmFrame").Invoke(game, new object[] { 1f / 30f, .5f });
                    if (i % 15 == 0) NoteScales("film");
                    cam.Render(); if (i == 0) cam.Render();
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 888), 0, 0); tex.Apply();
                    File.WriteAllBytes($"Logs/Review/film/{i:0000}.jpg", tex.EncodeToJPG(84));
                }
                ear.SetValue(null, null);
                RenderTexture.active = null; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
                File.WriteAllText("Logs/Review/film/sounds.txt", heard.ToString());
            }
            catch (Exception e) { File.WriteAllText("Logs/Review/film.error.txt", e.ToString()); }
        }

        /// <summary>The bot plays a spread of days with no upgrades, so a change to the kitchen's rules shows here first.</summary>
        static void Play(Type type)
        {
            var trace = new System.Text.StringBuilder();
            var log = new System.Text.StringBuilder("day player wins stars seconds progress/target angry\n");
            foreach (int day in Quick ? new int[0] : new[] { 1, 2, 3, 4, 6, 8, 10, 13, 15, 16, 18, 20, 21, 23, 26, 28, 30, 33, 36, 39, 41, 44, 47, 49, 52, 54, 56 })
                foreach (var (who, reaction) in new[] { ("quick", .55f), ("average", .9f) })
                {
                    float wins = 0, stars = 0, left = 0, fed = 0, angry = 0, served = 0, broke = 0; string goal = "";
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
                            wins += int.Parse(p[0]); stars += int.Parse(p[1]); left += float.Parse(p[2]); fed += int.Parse(p[3]); goal = p[4]; angry += int.Parse(p[5]); served += int.Parse(p[6]); broke += int.Parse(p[7]);
                        }
                        type.GetField("SimLog").SetValue(null, null);
                        log.AppendLine($"{day} {who} {wins}/3 {stars / 3:0.0} {left / 3:0} {fed / 3:0.0}/{goal} {angry / 3:0.0} served {served / 3:0.0} broke {broke}");
                    }
                    catch (Exception e) { log.AppendLine($"{day} {who} error {e.InnerException?.Message ?? e.Message}"); }
                }
            log.AppendLine("lessons");
            foreach (int day in Quick ? new[] { 2, 4, 12 } : new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 20, 21, 22, 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 })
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
            string tea;
            try
            {
                PlayerPrefs.DeleteAll(); ForgetPictures(type.Assembly);
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                tea = (string)type.GetMethod("TeaCheck").Invoke(new GameObject("Game").AddComponent(type), null);
            }
            catch (Exception e) { tea = "error " + (e.InnerException ?? e); }
            log.AppendLine("tea " + tea);
            File.WriteAllText("Logs/Review/bot.txt", log.ToString()); File.WriteAllText("Logs/Review/bot_day20.txt", trace.ToString());
        }

        // How small each picture is ever drawn: phone pixels per picture pixel on a 2532 x 1170 iPhone (3 to a design unit).
        static readonly System.Collections.Generic.Dictionary<string, (float scale, string where)> _scales = new System.Collections.Generic.Dictionary<string, (float, string)>();

        static void NoteScales(string where)
        {
            foreach (var r in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
            {
                if (!r.gameObject.scene.IsValid() || !r.gameObject.activeInHierarchy || r.sprite == null || r.sprite.texture == null || !r.enabled || r.color.a < .05f) continue;
                string path = AssetDatabase.GetAssetPath(r.sprite.texture);
                if (!path.StartsWith(ArtImport.Root)) continue;
                var s = r.transform.lossyScale; float k = Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y)) / r.sprite.pixelsPerUnit * 100f * 3f;
                if (k < .02f) continue;      // on its way in or out
                path = path.Substring(ArtImport.Root.Length);
                if (!_scales.TryGetValue(path, out var had) || k < had.scale) _scales[path] = (k, where + " " + r.name);
            }
        }

        static void WriteScales()
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (var p in _scales) lines.Add(FormattableString.Invariant($"{p.Value.scale:0.000} {p.Key} | {p.Value.where}"));
            lines.Sort(StringComparer.Ordinal);
            File.WriteAllLines("Logs/Review/scale.txt", lines);
        }

        static void Shoot(string file, int w, int quality, int wide = 0, int h = 1560)
        {
            if (wide > 0) w = wide;
            NoteScales(Path.GetFileNameWithoutExtension(file));
            var cam = Camera.main;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render(); cam.Render();   // the first batch-mode render can bind the wrong textures
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, file.EndsWith(".png") ? tex.EncodeToPNG() : tex.EncodeToJPG(quality));
            RenderTexture.active = null; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(rt);
        }

        /// <summary>
        /// Opening a scene unloads the pictures the game drew for itself (the HUD pills, the rings), but its static
        /// caches still point at them. The game never changes scene; this tool does, so it empties the caches.
        /// </summary>
        internal static void ForgetPictures(System.Reflection.Assembly game)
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
