using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Maeda
{
    // TEMP: buys everything in Unity's pretend store and watches both videos, in play mode. Not for the game's branch.
    public sealed partial class Game
    {
        public static bool WalkDone;
        public static string WalkReport = "";

        sealed class WalkAd : DayAds.IProvider
        {
            public int shown; public Action opened, closed;
            public bool Ready => true;
            public void Show(Action o, Action c) { shown++; opened = o; closed = c; }
            public void Tick() { }
        }

        sealed class WalkVideo : Ads.IRewardedProvider
        {
            public bool ready = true; public int shown; public string place; public Action opened, earned, closed;
            public bool Ready => ready;
            public void Show(string placement, Action o, Action e, Action c) { shown++; place = placement; opened = o; earned = e; closed = c; }
            public void Tick() { }
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void WalkBoot()
        {
            if (!Application.isBatchMode || !StoreCheck) return;
            new GameObject("walk").AddComponent<WalkRunner>();
        }

        sealed class WalkRunner : MonoBehaviour
        {
            float _since;
            readonly Stack<IEnumerator> _steps = new Stack<IEnumerator>();
            void Awake() { _since = Time.realtimeSinceStartup; }
            void Update()
            {
                float age = Time.realtimeSinceStartup - _since;
                string stop = WalkDone ? WalkReport : age > 400f ? "1 problems: the walk did not finish\n" + WalkReport : null;
                if (stop == null)
                    try
                    {
                        if (_steps.Count == 0) { if (age > 1f) _steps.Push(FindAnyObjectByType<Game>().StoreWalk()); return; }
                        var top = _steps.Peek();
                        if (!top.MoveNext()) _steps.Pop();
                        else if (top.Current is IEnumerator deeper) _steps.Push(deeper);
                        return;
                    }
                    catch (Exception e) { stop = "1 problems: " + e + "\n" + WalkReport; }
                System.IO.File.WriteAllText("Logs/storewalk.txt", stop);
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

        /// <summary>Presses the pretend store's own sheet as soon as it is up.</summary>
        static IEnumerator WalkSheet(bool buy, Action<bool> seen)
        {
            float until = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < until)
            {
                var sheet = GameObject.Find("UIFakeStoreWindow");
                if (sheet != null)
                {
                    sheet.SendMessage(buy ? "OnOkClicked" : "OnCancelClicked", SendMessageOptions.DontRequireReceiver);
                    seen(true); yield return WalkWait(1f); yield break;
                }
                yield return null;
            }
            seen(false);
        }

        string WalkNote => _coinNote == null || _coinNote.sprite == null ? "none" : _coinNote.sprite.name;

        IEnumerator StoreWalk()
        {
            var log = new StringBuilder(); int problems = 0, checks = 0;
            void Say(string what, bool ok, string more = "")
            {
                checks++; if (!ok) problems++;
                string line = (ok ? "ok       " : "PROBLEM  ") + what + (more == "" ? "" : "  [" + more + "]"); log.AppendLine(line); WalkReport = log.ToString();
                Debug.Log("[Maeda] walk " + Time.realtimeSinceStartup.ToString("0") + " s: " + line);
            }
            string State() => $"mode {_mode}, day {_level}, panel {(_panel == null ? "none" : _panel.name)}, coins {Save.Coins}, noads {Paid.NoAds}, note {WalkNote}, silent {AudioListener.pause}, left {_timeLeft:0.0}";
            _giftShown = true; _cam.enabled = false;
            for (int day = 1; day <= 56; day++) PlayerPrefs.SetInt("maeda.lesson." + day, 1);
            PlayerPrefs.SetInt("maeda.unlocked", 20);
            var ad = new WalkAd(); DayAds.Provider = ad; var video = new WalkVideo(); Ads.Provider = video;
            bool sheet = false; void Seen(bool s) => sheet = s;

            // the store
            float until = Time.realtimeSinceStartup + 30f;
            while (!Purchases.Answered && Time.realtimeSinceStartup < until) yield return null;
            Say("the pretend store answers by itself after the start", Purchases.Answered);
            string prices = string.Join(", ", CoinStore.Packs.Select(p => p.id).Append(CoinStore.NoAds).Select(id => CoinStore.Price(id, out string a, out string c) ? id + " " + a + " " + c : id + " none"));
            Say("all six products have a price", CoinStore.OnSale.Count == 5 && Purchases.Has(CoinStore.NoAds), prices);

            ShowHome(); yield return WalkWait(.6f);
            ShowSettings(); yield return WalkWait(.6f);
            Say("the settings' own button opens the coin page", WalkTap(W / 2f + 219f, 321f) && _panel != null && _panel.name == CoinSheet, State());
            yield return WalkWait(.6f);
            float At(int i) => W / 2f + (2f - i) * (143.2f + 8f);

            int before = Save.Coins;
            WalkTap(At(0), 224f); Say("a tap on a price says that it asks the store", WalkNote == "w_c_ask", State());
            yield return WalkSheet(false, Seen);
            Say("the store's sheet closed without buying: nothing paid, nothing said", sheet && Save.Coins == before && Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Count == 0 && WalkNote == "w_c_free", State());

            for (int i = 0; i < CoinStore.Packs.Length; i++)
            {
                before = Save.Coins;
                WalkTap(At(i), 224f); yield return WalkSheet(true, Seen);
                Say(CoinStore.Packs[i].id + " bought: its coins are there once, with thanks", sheet && Save.Coins == before + CoinStore.Packs[i].coins && Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Count == i + 1 && WalkNote == "w_c_thanks", State());
            }
            before = Save.Coins;
            WalkTap(At(0), 224f); yield return WalkSheet(true, Seen);
            Say("the same pack again is a new purchase", sheet && Save.Coins == before + 300 && Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Count == 6, State());

            // as if the game was killed between paying and closing, and the store hands the same purchase over again
            before = Save.Coins; bool closedAgain = false;
            Purchases.Arrived(new[] { "maeda_coins_3" }, "walk-1", () => { }); int once = Save.Coins;
            Purchases.Arrived(new[] { "maeda_coins_3" }, "walk-1", () => closedAgain = true);
            Say("a purchase handed over twice pays once and is closed", once == before + 1050 && Save.Coins == once && closedAgain, State());

            // restore before anything to restore
            // back from another app: the store is asked again, and nothing is paid a second time
            typeof(Purchases).GetField("_askedAt", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, float.NegativeInfinity);
            before = Save.Coins; OnApplicationPause(false); yield return WalkWait(2f);
            Say("back from another app: no coins twice, no thanks twice", Save.Coins == before && WalkNote != "w_c_ask", State());

            WalkTap(129f, 343f); yield return WalkWait(2f);
            Say("restore with no ads not bought: says so", !Paid.NoAds && WalkNote == "w_c_none", State());

            WalkTap(146f, 286f); yield return WalkSheet(false, Seen);
            Say("no ads, sheet closed: still not bought", sheet && !Paid.NoAds, State());
            WalkTap(146f, 286f); yield return WalkSheet(true, Seen);
            Say("no ads bought", sheet && Paid.NoAds && WalkNote == "w_c_thanks", State());
            before = Save.Coins; WalkTap(146f, 286f); yield return WalkWait(.5f);
            Say("and its price is gone from the page", GameObject.Find("UIFakeStoreWindow") == null && WalkNote != "w_c_ask", State());

            // a reinstall: the save is empty, the store account is not
            PlayerPrefs.DeleteKey(Paid.NoAdsKey); DrawCoins(false);
            WalkTap(129f, 343f); yield return WalkWait(2f);
            Say("reinstalled, restore brings no ads back", Paid.NoAds && WalkNote == "w_c_back", State());
            PlayerPrefs.DeleteKey(Paid.NoAdsKey);
            typeof(Purchases).GetMethod("Reset", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            Purchases.Changed += StoreChanged; before = Save.Coins; int bought = Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Count;
            Purchases.Start(); until = Time.realtimeSinceStartup + 25f; while (!Paid.NoAds && Time.realtimeSinceStartup < until) yield return null; yield return WalkWait(1f); Debug.Log("[Maeda] walk: owned after " + (Time.realtimeSinceStartup - until + 24f));
            Say("reinstalled, no ads is back at the start without a tap", Paid.NoAds, State());
            Say("and the next start pays no coins again", Save.Coins == before && Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Count == bought, State());

            // no connection
            Purchases.PriceForTests = _ => null; before = Save.Coins;
            ShowCoins(ShowHome); yield return WalkWait(.5f); WalkTap(At(1), 224f); yield return WalkWait(.5f);
            Say("no store: nothing paid and the page says why", Save.Coins == before && WalkNote.StartsWith("w_c_so"), State());
            WalkTap(129f, 343f); yield return WalkWait(.5f);
            Say("no store: restore says why too", WalkNote.StartsWith("w_c_so"), State());
            Purchases.PriceForTests = null;

            // no ad after a day for the one who bought it
            ad.shown = 0; StartLevel(9); yield return WalkPlay(); _coins = 50; Win(); yield return WalkWait(1.2f);
            Say("day 9 won: the video is offered to him too", Ads.RewardedReady && Extras.DoubleWaiting, State());
            WalkTap(533f, 276f); yield return WalkWait(2.2f);
            Say("no ads bought: none after day 9, and day 10 opens", ad.shown == 0 && _level == 10 && !_homeActive, State());
            yield return WalkPlay();
            PlayerPrefs.DeleteKey(Paid.NoAdsKey);
            StartLevel(9); yield return WalkPlay(); _coins = 50; Win(); yield return WalkWait(1.2f);
            WalkTap(533f, 276f); yield return WalkWait(2.2f);
            Say("without it: one ad after day 9", ad.shown == 1, State());
            ad.opened?.Invoke(); yield return WalkWait(.5f); ad.closed?.Invoke(); yield return WalkWait(1f); yield return WalkPlay();

            // double coins
            video.shown = 0; ad.shown = 0; StartLevel(9); yield return WalkPlay(); before = Save.Coins; _coins = 77; _bankedCoins = 0; Win(); yield return WalkWait(1.6f);
            int banked = Save.Coins; var card = _panel;
            Say("won with 77: banked before any video", banked >= before + 77, State());
            bool tapped = WalkTap(466.8f, 351f); yield return WalkWait(.3f);
            Say("the double button starts a video; the game is silent", tapped && video.shown == 1 && video.place == Ads.DoubleCoins && AudioListener.pause && Save.Coins == banked, State());
            WalkTap(533f, 276f); yield return WalkWait(.3f);
            Say("nothing else answers under it", _panel == card && ad.shown == 0, State());
            video.opened(); yield return WalkWait(.3f); video.closed(); yield return WalkWait(1.2f);
            Say("closed early: nothing lost, sound back, still offered", Save.Coins == banked && !AudioListener.pause && Extras.DoubleWaiting && !Ads.Busy, State());
            WalkTap(466.8f, 351f); yield return WalkWait(.3f); video.opened(); yield return WalkWait(.3f); video.earned(); int atOnce = Save.Coins; video.earned(); video.closed(); yield return WalkWait(1.2f);
            Say("watched: 77 more, at once and once", atOnce == banked + 77 && Save.Coins == atOnce && !Extras.DoubleWaiting && !AudioListener.pause, State());
            WalkTap(466.8f, 351f); yield return WalkWait(.3f); Say("the offer is gone", video.shown == 2, "shown " + video.shown);
            WalkTap(533f, 276f); yield return WalkWait(2.2f);
            Say("no full-screen ad after a day with a video", ad.shown == 0 && _level == 10, State());
            yield return WalkPlay();
            StartLevel(9); yield return WalkPlay(); _coins = 60; _bankedCoins = 0; Win(); yield return WalkWait(1.2f);
            banked = Save.Coins; WalkTap(466.8f, 351f); yield return WalkWait(.3f);
            Say("a second win on the same day: no second double", video.shown == 2 && Save.Coins == banked, State());
            ClosePanel();

            // the extra minute, on a day with a clock and on one without
            foreach (int day in new[] { 6, 7, 9, 12, 15 })
            {
                video.shown = 0; StartLevel(day); yield return WalkPlay(); bool clock = Timed; _timeLeft = 0f; _fed = 1; Lose(); yield return WalkWait(1.3f);
                tapped = WalkTap(422f, 351f); yield return WalkWait(.3f);
                Say($"day {day} lost (clock {clock}, {_def.aim}, rule {_def.rule}): the minute's button starts a video", tapped && video.shown == 1 && video.place == Ads.ExtraMinute && _mode == Mode.Lost, State());
                video.opened?.Invoke(); yield return WalkWait(.3f); video.earned?.Invoke(); video.closed?.Invoke(); yield return WalkWait(.4f);
                bool counting = _mode == Mode.Paused; yield return WalkWait(4.5f);
                Say($"day {day}: 3, 2, 1 and the day goes on with a minute and what was served", counting && _mode == Mode.Playing && _timeLeft > 45f && _timeLeft <= 60f && _fed >= 1 && !AudioListener.pause && _panel == null, State());
                Lose(); yield return WalkWait(1.3f); int shown = video.shown; WalkTap(422f, 351f); yield return WalkWait(.3f);
                Say($"day {day} lost again: no second minute", video.shown == shown, State());
                ClosePanel();
            }

            // no video waiting: no button
            video.ready = false; StartLevel(6); yield return WalkPlay(); Lose(); yield return WalkWait(1.3f);
            int s0 = video.shown; WalkTap(422f, 351f); yield return WalkWait(.3f);
            Say("no video waiting: no button, and the card works", video.shown == s0 && _mode == Mode.Lost && WalkTap(457f, 276f), State());
            yield return WalkWait(1f); Say("trying again works", _mode == Mode.Intro || _mode == Mode.Playing, State());

            // a video that never comes up
            video.ready = true; yield return WalkPlay(); Lose(); yield return WalkWait(1.3f); WalkTap(422f, 351f); yield return WalkWait(AdBreak.GiveUp + 1.5f);
            Say("a video that never opens is given up: sound back, card still there", !Ads.Busy && !AudioListener.pause && _mode == Mode.Lost && _panel != null, State());

            DayAds.Provider = null; Ads.Provider = null;
            WalkReport = problems + " problems in " + checks + " checks\n" + log;
            WalkDone = true;
        }
    }
}
