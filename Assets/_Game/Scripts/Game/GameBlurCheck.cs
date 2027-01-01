using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Maeda
{
    // Ahmed, 2027-01-01: every button inside a popup made the menu behind it blurrier. This opens each popup the home
    // leads to, presses its buttons one after another as a player would, and compares the picture behind it each time
    // with the one it opened with (Maeda.EditorTools.BlurCheck runs it in play mode, in the cloud check only).
    public sealed partial class Game
    {
        static readonly string[] BlurPopups = { "settings", "today", "notebook", "coins", "decorate", "shop", "journey" };
        public static bool BlurDone;
        public static string BlurReport = "";

        /// <summary>A player some days in, with coins to spend and something to collect.</summary>
        public static void BlurProgress() { ReviewProgress(20, 3000, 0, 9); PlayerPrefs.SetInt("maeda.life.serve", 64); _blurSet = true; BlurDone = false; BlurReport = ""; }

        public static bool TrialOld;
        static bool _blurSet;
        public static bool BlurReady() { var game = Object.FindAnyObjectByType<Game>(); return _blurSet && game != null && game._ready && game._overlayRoot != null; }

        public void BlurStart(string folder) => StartCoroutine(Both(folder));
        // ---- trial, on the simulator: what the screen itself shows, frame by frame, with the old backdrop and the new one
        IEnumerator Both(string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (bool old in new[] { true, false })
            {
                TrialOld = old; string who = old ? "old" : "new";
                foreach (string popup in new[] { "decorate", "shop", "notebook", "settings" })
                {
                    ShowHome(); _giftShown = true; yield return BlurWait(1.5f);
                    yield return Grab(folder + "/" + who + "_" + popup + "_home.jpg"); string line = "home " + _strip;
                    BlurOpen(popup); yield return BlurWait(1.2f);
                    yield return Grab(folder + "/" + who + "_" + popup + "_00.jpg"); line += " | open " + _strip;
                    for (int press = 1; press <= 10; press++)
                    {
                        var buttons = _hits.FindAll(h => h.layer == Layer.Panel && h.priority >= 2 && h.priority < 9 && h.tap != null && (h.active == null || h.active()));
                        // in the settings the ones that open another popup are the last ones
                        var hit = popup == "settings" ? (_panel.name == "web settings" ? buttons[buttons.Count - 1 - press / 2 % 2] : _hits.Find(h => h.layer == Layer.Panel && h.priority == 9)) : buttons[(press * 5 + 1) % buttons.Count];
                        hit.tap();
                        string frames = "";
                        if (press <= 3) for (int f = 0; f < 8; f++) { yield return Grab(press == 1 && f < 3 && old ? folder + "/" + who + "_" + popup + "_" + press.ToString("00") + "f" + f + ".jpg" : null); frames += " " + _strip; }
                        yield return BlurWait(1f);
                        if (_mode != Mode.Map || _panel == null) { line += " | " + press + " left"; ShowHome(); yield return BlurWait(1f); BlurOpen(popup); yield return BlurWait(1f); continue; }
                        yield return Grab(press <= 2 || press == 10 ? folder + "/" + who + "_" + popup + "_" + press.ToString("00") + ".jpg" : null);
                        line += " | " + press + " " + _panel.name + (frames == "" ? "" : " (" + frames.Trim() + ")") + " " + _strip;
                    }
                    Debug.Log("[Maeda] blur " + who + " " + popup + ": " + line);
                }
            }
            Debug.Log("[Maeda] blur walk done");
            BlurDone = true;
        }

        string _strip = "";
        IEnumerator Grab(string file)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            int w = tex.width, h = tex.height, side = Mathf.RoundToInt(w * .035f);      // what the widest popup leaves free on each side
            var px = tex.GetPixels32(); float sum = 0f; int n = 0;
            for (int y = 0; y < h; y++)
                for (int x = 1; x < w; x++)
                {
                    if (x >= side && x < w - side) continue;
                    if (x == w - side) continue;
                    int i = y * w + x; sum += Mathf.Abs(px[i].r + px[i].g + px[i].b - px[i - 1].r - px[i - 1].g - px[i - 1].b) / 3f; n++;
                }
            _strip = (sum / n).ToString("0.000", CultureInfo.InvariantCulture);
            if (file != null)
            {
                int cw = w / 5; var cut = new Texture2D(cw, h, TextureFormat.RGB24, false); cut.SetPixels(tex.GetPixels(0, 0, cw, h)); cut.Apply();
                File.WriteAllBytes(file, cut.EncodeToJPG(80)); Kill(cut);
                if (file.EndsWith("_00.jpg")) Debug.Log("[Maeda] blur screen " + w + "x" + h + " quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]);
            }
            Kill(tex);
        }

        void BlurOpen(string popup)
        {
            switch (popup)
            {
                case "settings": ShowSettings(); break;
                case "today": ShowToday(); break;
                case "notebook": _noteTab = 0; ShowModes(); break;
                case "coins": ShowCoins(BackHome); break;
                case "decorate": ShowFinish(Weekly.Finish, true); break;
                case "shop": _marketFromHome = true; _shopPage = 0; ShowShop(); break;
                default: _journeyHood = LevelDef.HoodOf(Save.Unlocked); ShowJourney(false); break;
            }
        }

        IEnumerator BlurWalk(string folder)
        {
            var log = new StringBuilder(); int problems = 0, presses = 0;
            Directory.CreateDirectory(folder);
            _giftShown = true;
            _cam.aspect = W / H; _cam.orthographicSize = H * U / 2f; LayoutBleed();
            foreach (string popup in BlurPopups)
            {
                Color32[] first = null; float firstDetail = 0f;
                for (int press = 0; press <= 12; press++)
                {
                    bool opening = first == null;
                    if (opening)
                    {
                        ShowHome(); yield return BlurWait(1f);
                        if (press == 0) BlurPhoto(folder + "/" + popup + "_home.jpg");
                        BlurOpen(popup);
                    }
                    else
                    {
                        var buttons = _hits.FindAll(h => h.layer == Layer.Panel && h.priority >= 2 && h.tap != null && (h.active == null || h.active()));
                        if (buttons.Count == 0) { first = null; continue; }
                        presses++; buttons[(press * 5 + 1) % buttons.Count].tap();
                    }
                    yield return BlurWait(.9f);
                    // a button that starts a day or closes the popup ends this visit: the next one opens it again
                    if (_fading || _mode != Mode.Map || !_homeActive || _panel == null) { log.AppendLine(popup + " " + press + " left the popup"); first = null; yield return BlurWait(1f); continue; }
                    int backs = 0, dims = 0; Texture2D behind = null;
                    foreach (var sr in _root.GetComponentsInChildren<SpriteRenderer>())
                    {
                        if (sr.name == "blurred backdrop") { backs++; behind = sr.sprite == null ? null : sr.sprite.texture; }
                        else if (sr.name == "dim") dims++;
                    }
                    if (behind == null) { problems++; log.AppendLine(popup + " " + press + " PROBLEM: nothing behind " + _panel.name); continue; }
                    var px = behind.GetPixels32(); float detail = BlurDetail(px, behind.width), differ = 0f;
                    if (opening) { first = px; firstDetail = detail; }
                    else for (int i = 0; i < px.Length; i++) differ += Mathf.Abs(px[i].r - first[i].r) + Mathf.Abs(px[i].g - first[i].g) + Mathf.Abs(px[i].b - first[i].b);
                    differ /= px.Length * 3f;
                    bool good = backs == 1 && dims == 1 && differ <= .01f;
                    if (!good) problems++;
                    log.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}{3}: detail {4:0.00} of {5:0.00}, moved {6:0.00}, backs {7}, dims {8}", popup, press, good ? "" : "PROBLEM ", _panel.name, detail, firstDetail, differ, backs, dims));
                    if (press < 4 || press == 12)
                    {
                        File.WriteAllBytes($"{folder}/{popup}_{press}_behind.jpg", behind.EncodeToJPG(85));
                        BlurPhoto($"{folder}/{popup}_{press}.jpg");
                    }
                }
            }
            BlurReport = problems + " problems in " + presses + " presses\n" + log;
        }

        static IEnumerator BlurWait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds; int frames = 12;
            while (Time.realtimeSinceStartup < until || frames-- > 0) yield return null;
        }

        /// <summary>How much is going on from one pixel to the next: the sharper the picture, the higher.</summary>
        static float BlurDetail(Color32[] px, int width)
        {
            float sum = 0f; int n = 0;
            for (int i = 1; i < px.Length; i++)
            {
                if (i % width == 0) continue;
                sum += Mathf.Abs(px[i].r + px[i].g + px[i].b - px[i - 1].r - px[i - 1].g - px[i - 1].b) / 3f; n++;
            }
            return sum / Mathf.Max(1, n);
        }

        void BlurPhoto(string file)
        {
            var rt = new RenderTexture(844, 390, 24, RenderTextureFormat.ARGB32); var before = RenderTexture.active;
            _cam.targetTexture = rt; _cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(844, 390, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 844, 390), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(80));
            RenderTexture.active = before; _cam.targetTexture = null; Kill(tex); Kill(rt);
        }
    }
}
