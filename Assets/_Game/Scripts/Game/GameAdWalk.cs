using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Maeda
{
    // TEMP: plays the ways out of a finished day in play mode, with a stand-in for AdMob. Not for the game's branch.
    public sealed partial class Game
    {
        public static bool WalkDone;
        public static string WalkReport = "";

        sealed class WalkAd : DayAds.IProvider
        {
            public bool ready = true; public int shown; public Action opened, closed;
            public bool Ready => ready;
            public void Show(Action o, Action c) { shown++; opened = o; closed = c; }
            public void Tick() { }
        }

#if UNITY_EDITOR
        // started from inside the game: the editor's own update no longer calls back once play mode is on
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void WalkBoot()
        {
            if (!Application.isBatchMode) return;
            var go = new GameObject("walk"); go.AddComponent<WalkRunner>();
        }

        sealed class WalkRunner : MonoBehaviour
        {
            float _since;
            readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
            void Awake() { _since = Time.realtimeSinceStartup; Debug.Log("[Maeda] walk: waiting for the game"); }
            void Update()
            {
                // stepped by hand: in the cloud's batch mode coroutines do not move either
                float age = Time.realtimeSinceStartup - _since;
                string stop = WalkDone ? WalkReport : age > 240f ? "1 problems: the walk did not finish" : null;
                if (stop == null)
                    try
                    {
                        if (_steps.Count == 0) { if (age > 1f) { Debug.Log("[Maeda] walk: begin"); _steps.Push(FindAnyObjectByType<Game>().AdWalk()); } return; }
                        var top = _steps.Peek();
                        if (!top.MoveNext()) _steps.Pop();
                        else if (top.Current is IEnumerator deeper) _steps.Push(deeper);
                        return;
                    }
                    catch (Exception e) { stop = "1 problems: " + e; }
                System.IO.File.WriteAllText("Logs/adwalk.txt", stop);
                Debug.Log("[Maeda] ad walk: " + stop);
                enabled = false;
                UnityEditor.EditorApplication.Exit(stop.StartsWith("0 problems") ? 0 : 1);
            }
        }
#endif

        static IEnumerator WalkWait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds; int frames = 10;
            while (Time.realtimeSinceStartup < until || frames-- > 0) yield return null;
        }

        bool WalkTap(float x, float y)
        {
            var point = new Vector2(x * U, (H - y) * U); Hit best = null;
            foreach (var hit in _hits)
                if (hit.layer == _layer && hit.active() && hit.rect().Contains(point) && (best == null || hit.priority > best.priority)) best = hit;
            best?.tap();
            return best != null;
        }

        IEnumerator WalkPlay()
        {
            yield return WalkWait(.5f);
            if (_panel != null && _panel.name == "goal card") WalkTap(W / 2f, H / 2f);
            yield return WalkWait(.5f);
        }

        IEnumerator AdWalk()
        {
            var log = new StringBuilder(); int problems = 0, checks = 0;
            void Say(string what, bool ok, string more = "") { checks++; if (!ok) problems++; string line = (ok ? "ok       " : "PROBLEM  ") + what + (more == "" ? "" : "  [" + more + "]"); log.AppendLine(line); Debug.Log("[Maeda] walk " + Time.realtimeSinceStartup.ToString("0") + " s, frame " + Time.frameCount + ": " + line); }
            string State() => $"mode {_mode}, day {_level}, panel {(_panel == null ? "none" : _panel.name)}, home {_homeActive}, fading {_fading}, silent {AudioListener.pause}, music {Sound.CurrentMusic}";
            _giftShown = true;
            _cam.enabled = false;           // nothing to look at here: the cloud machine draws very slowly
            Debug.Log("[Maeda] walk starts at frame " + Time.frameCount);
            for (int day = 1; day <= 56; day++) PlayerPrefs.SetInt("maeda.lesson." + day, 1);
            var ad = new WalkAd(); DayAds.Provider = ad;

            // (name, day, newest open day before it, won, tap x, tap y, ad expected, ad ready, where it must end)
            var ways = new List<(string name, int day, int open, bool won, float x, float y, bool due, bool ready, string end)>
            {
                ("new player wins day 1, next day", 1, 1, true, 533f, 276f, false, true, "day 2"),
                ("new player wins day 3, next day", 3, 3, true, 533f, 276f, false, true, "day 4"),
                ("new player loses day 3, home", 3, 3, false, 345f, 276f, false, true, "home"),
                ("wins day 4, next day", 4, 4, true, 533f, 276f, true, true, "day 5"),
                ("wins day 9, home", 9, 9, true, 351f, 276f, true, true, "home"),
                ("loses day 6, home", 6, 6, false, 345f, 276f, true, true, "home"),
                ("loses day 6, tries again at once", 6, 6, false, 457f, 276f, false, true, "day 6"),
                ("wins day 7, plays it again at once", 7, 7, true, 417f, 276f, false, true, "day 7"),
                ("wins day 8, next day, no ad waiting", 8, 8, true, 533f, 276f, false, false, "day 9"),
                ("plays old day 2 on day 20, next day", 2, 20, true, 533f, 276f, true, true, "day 3"),
                ("wins day 10 with coins to spend, the market", 10, 10, true, 291f, 93f, true, true, "market"),
                ("loses day 10 with coins to spend, the market", 10, 10, false, 243f, 93f, true, true, "market"),
                ("wins day 56, the journey", 56, 56, true, 533f, 276f, true, true, "journey"),
            };
            foreach (var w in ways)
            {
                PlayerPrefs.SetInt("maeda.unlocked", w.open);
                ad.ready = w.ready; ad.shown = 0;
                PlayerPrefs.SetInt("maeda.coins", w.end == "market" ? 5000 : 0);
                StartLevel(w.day); yield return WalkPlay();
                bool heard = !AudioListener.pause && _mode == Mode.Playing;
                if (w.won) Win(); else Lose();
                yield return WalkWait(.5f);
                Say(w.name + ": no ad over the result card", heard && ad.shown == 0 && _panel != null && !AudioListener.pause, State());
                if (!WalkTap(w.x, w.y)) { Say(w.name + ": the button", false, State()); continue; }
                yield return WalkWait(1.6f);
                Say(w.name + (w.due ? ": one ad" : ": no ad"), ad.shown == (w.due ? 1 : 0), "shown " + ad.shown);
                if (w.due)
                {
                    ad.opened?.Invoke();
                    yield return WalkWait(1.2f);
                    Say(w.name + ": dark, silent and waiting under the ad, nobody talks", _fading && _panel == null && AudioListener.pause && _fader.color.a > .99f && !Sound.VoiceActive && _mode != Mode.Playing, State());
                    ad.closed?.Invoke();
                    yield return WalkWait(.9f);
                }
                bool there = w.end == "home" ? _homeActive && _mode == Mode.Map && Sound.CurrentMusic == "menu"
                    : w.end == "market" ? _homeActive && _mode == Mode.Map && _panel != null && _panel.name.Contains("upgrade")
                    : w.end == "journey" ? _homeActive && _panel != null && _panel.name == "journey"
                    : !_homeActive && _level == int.Parse(w.end.Substring(4)) && (_mode == Mode.Intro || _mode == Mode.Playing) && Sound.CurrentMusic.StartsWith("day");
                Say(w.name + ": then " + w.end + ", with sound", there && !_fading && !AudioListener.pause && ad.shown == (w.due ? 1 : 0), State());
                yield return WalkPlay();
            }

            // the minute of rush: no ads in the challenges
            PlayerPrefs.SetInt("maeda.unlocked", 20); ad.ready = true; ad.shown = 0;
            StartLevel(20, PlayVariant.Rush); yield return WalkPlay();
            _fed = 5; FinishVariant();
            yield return WalkWait(.8f);
            Say("rush minute: its home button", WalkTap(W / 2f - 92f, 294f), State());
            yield return WalkWait(1.6f);
            Say("rush minute, home: no ad", ad.shown == 0 && _homeActive, State());

            // leaving in the middle of a day: none either
            StartLevel(20); yield return WalkPlay();
            Go(ShowHome);
            yield return WalkWait(1.6f);
            Say("leaves in the middle of a day: no ad", ad.shown == 0 && _homeActive, State());

            // an ad that never comes up
            PlayerPrefs.SetInt("maeda.unlocked", 12); ad.shown = 0;
            StartLevel(12); yield return WalkPlay();
            Win();
            yield return WalkWait(.5f); WalkTap(533f, 276f);
            yield return WalkWait(9f);
            Say("an ad that never opens: the next day comes anyway", ad.shown == 1 && _level == 13 && !_fading && !AudioListener.pause, State());

            DayAds.Provider = null;
            WalkReport = problems + " problems in " + checks + " checks\n" + log;
            WalkDone = true;
        }
    }
}
