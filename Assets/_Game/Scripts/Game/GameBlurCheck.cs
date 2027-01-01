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
    // Ahmed, 2027-01-01: the menu behind a popup is blurred once, and pressing the popup's buttons must not touch that
    // blur again. Every press used to photograph the menu anew, and a popup opened from another let the sharp menu through
    // before blurring it once more. This opens each popup, presses its buttons one after another as a player would, and
    // holds what is behind it to the picture it opened with (Maeda.EditorTools.BlurCheck runs it, in the cloud check only).
    public sealed partial class Game
    {
        static readonly string[] BlurPopups = { "settings", "today", "notebook", "coins", "decorate", "shop", "journey", "pause" };
        const int BlurPresses = 14;
        public static bool BlurDone;
        public static string BlurReport = "";
        static bool _blurSet;

        /// <summary>A player some days in, with coins to spend and something to collect.</summary>
        public static void BlurProgress()
        {
            ReviewProgress(20, 3000, 0, 9); PlayerPrefs.SetInt("maeda.life.serve", 64);
            _blurSet = true; BlurDone = false; BlurReport = "";
        }

        public static bool BlurReady() { var game = Object.FindAnyObjectByType<Game>(); return _blurSet && game != null && game._ready && game._overlayRoot != null; }

        public void BlurStart(string folder) => StartCoroutine(BlurWalk(folder));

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
                case "journey": _journeyHood = LevelDef.HoodOf(Save.Unlocked); ShowJourney(false); break;
                default: StartLevel(20); ClosePanel(); _layer = Layer.Play; Pause(); break;
            }
        }

        /// <summary>What lies behind the popups now: how many blurs and washes, the faintest of them, and the blur's picture.</summary>
        (int backs, int dims, float faintest, Texture2D picture) BlurBehind()
        {
            int backs = 0, dims = 0; float faintest = 1f; Texture2D picture = null;
            foreach (var sr in _root.GetComponentsInChildren<SpriteRenderer>())
            {
                bool back = sr.name == "blurred backdrop", dim = sr.name == "dim";
                if (back) { backs++; if (sr.sprite != null) picture = sr.sprite.texture; faintest = Mathf.Min(faintest, sr.color.a); }
                if (dim) { dims++; faintest = Mathf.Min(faintest, sr.color.a / .42f); }
            }
            return (backs, dims, faintest, picture);
        }

        IEnumerator BlurWalk(string folder)
        {
            var log = new StringBuilder(); int problems = 0, presses = 0;
            Directory.CreateDirectory(folder);
            _giftShown = true;
            _cam.aspect = W / H; _cam.orthographicSize = H * U / 2f; LayoutBleed();
            foreach (string popup in BlurPopups)
            {
                Color32[] first = null; var pick = new System.Random(popup.Length * 7); string root = "";
                void Problem(int press, string what) { problems++; log.AppendLine(popup + " " + press + " PROBLEM: " + what); }
                for (int press = 0; press <= BlurPresses; press++)
                {
                    bool opening = first == null, home = popup != "pause";
                    if (opening)
                    {
                        ShowHome(); yield return BlurWait(.8f);
                        if (press == 0) BlurPhoto(folder + "/" + popup + "_home.jpg");
                        BlurOpen(popup); root = _panel.name;
                    }
                    else
                    {
                        // the X of the first popup would only end the visit; the X of one opened from it goes back to it
                        var buttons = _hits.FindAll(h => h.layer == Layer.Panel && h.priority >= (_panel.name == root ? 2 : 1) && (h.priority != 9 || _panel.name != root) && h.tap != null && (h.active == null || h.active()));
                        if (buttons.Count == 0) { first = null; continue; }
                        presses++; buttons[pick.Next(buttons.Count)].tap();
                        yield return null;
                        if (_panel != null && !_fading && _homeActive == home)
                        {
                            var now = BlurBehind();
                            if (now.backs != 1 || now.dims != 1 || now.faintest < .99f)
                                Problem(press, string.Format(CultureInfo.InvariantCulture, "the blur lets go for a moment on the way to {0}: {1} blurs, {2} washes, {3:0.00} of full", _panel.name, now.backs, now.dims, now.faintest));
                        }
                    }
                    yield return BlurWait(.8f);
                    // a button that starts a day or closes the popup ends this visit, and the next one opens it again
                    if (_fading || _panel == null || _homeActive != home) { log.AppendLine(popup + " " + press + " left the popup"); first = null; yield return BlurWait(.8f); continue; }
                    var behind = BlurBehind();
                    if (behind.picture == null) { Problem(press, "nothing behind " + _panel.name); continue; }
                    var px = behind.picture.GetPixels32(); float differ = 0f;
                    if (opening) first = px;
                    else for (int i = 0; i < px.Length; i++) differ += Mathf.Abs(px[i].r - first[i].r) + Mathf.Abs(px[i].g - first[i].g) + Mathf.Abs(px[i].b - first[i].b);
                    differ /= px.Length * 3f;
                    log.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}: {3} blur, {4} wash, moved {5:0.00}", popup, press, _panel.name, behind.backs, behind.dims, differ));
                    if (behind.backs != 1 || behind.dims != 1 || behind.faintest < .99f || differ > .01f) Problem(press, "what is behind " + _panel.name + " is not what it opened with");
                    if (press < 3 || press == BlurPresses) BlurPhoto($"{folder}/{popup}_{press}.jpg");
                }
                // and out again: every X until the last popup is gone leaves the screen sharp
                for (int i = 0; i < 4 && _panel != null; i++)
                {
                    _hits.Find(h => h.layer == Layer.Panel && (h.priority == 9 || (_panel.name == "journey" && h.priority == 5)))?.tap();
                    yield return BlurWait(.6f);
                }
                var left = BlurBehind();
                if (_panel != null || left.backs + left.dims > 0) Problem(BlurPresses, "closing leaves " + left.backs + " blurs and " + left.dims + " washes");
                BlurPhoto($"{folder}/{popup}_closed.jpg");
            }
            BlurReport = problems + " problems in " + presses + " presses\n" + log;
            BlurDone = true;
        }

        static IEnumerator BlurWait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds; int frames = 12;
            while (Time.realtimeSinceStartup < until || frames-- > 0) yield return null;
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
