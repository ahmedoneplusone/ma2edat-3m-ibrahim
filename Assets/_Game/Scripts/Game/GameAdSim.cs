#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Collections;
using System.Runtime.InteropServices;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Maeda
{
    // TEMP: on the iPhone simulator, wins day 4 and lets a real Google test ad come. Not for the game's branch.
    public sealed partial class Game
    {
        [DllImport("__Internal")] static extern void MaedaTempWatch();
        [DllImport("__Internal")] static extern void MaedaTempControl();
        [DllImport("__Internal")] static extern void MaedaTempNote(string what);

        static bool AdSimOn => Environment.GetEnvironmentVariable("MAEDA_ADSIM") == "1";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AdSimSeed()
        {
            if (!AdSimOn) return;
            PlayerPrefs.SetInt("maeda.unlocked", 4);
            for (int day = 1; day <= 56; day++) PlayerPrefs.SetInt("maeda.lesson." + day, 1);
            MaedaTempWatch();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AdSimBoot() { if (AdSimOn) new GameObject("adsim").AddComponent<AdSimRunner>(); }

        sealed class AdSimRunner : MonoBehaviour
        {
            IEnumerator Start()
            {
                Game game = null;
                while (game == null || !game._ready || game._overlayRoot == null) { game = FindAnyObjectByType<Game>(); yield return null; }
                MaedaTempNote("game: ready");
                yield return game.AdSim();
            }
            void OnApplicationPause(bool paused) => MaedaTempNote("game: paused " + paused);
        }

        IEnumerator AdSim()
        {
            string State() => $"mode {_mode}, day {_level}, panel {(_panel == null ? "none" : _panel.name)}, home {_homeActive}, fading {_fading}, silent {AudioListener.pause}, music {Sound.CurrentMusic}";
            _giftShown = true;
            MaedaTempControl(); yield return new WaitForSecondsRealtime(34f);
            float from = Time.realtimeSinceStartup;
            while (!DayAds.Ready && Time.realtimeSinceStartup - from < 200f) yield return new WaitForSecondsRealtime(.5f);
            MaedaTempNote("game: provider " + (DayAds.Provider == null ? "none" : DayAds.Provider.GetType().Name) + ", ad waiting " + DayAds.Ready + " after " + (Time.realtimeSinceStartup - from).ToString("0") + " s");
            StartLevel(4); yield return new WaitForSecondsRealtime(3f);
            if (_panel != null && _panel.name == "goal card") AdSimTap(W / 2f, H / 2f);
            yield return new WaitForSecondsRealtime(2f);
            Win(); yield return new WaitForSecondsRealtime(3f);
            MaedaTempNote("game: result card, " + State());
            MaedaTempNote("game: next day pressed " + AdSimTap(533f, 276f));
            for (int i = 0; i < 6; i++) { yield return new WaitForSecondsRealtime(1f); MaedaTempNote("game: " + State()); }
            MaedaTempNote("game: next ad waiting " + DayAds.Ready);
            // the same test ad with none of the game's limits on it, to compare
            MobileAds.SetRequestConfiguration(new RequestConfiguration());
            InterstitialAd plain = null; string error = null;
            InterstitialAd.Load(AdIds.Interstitial(false), new AdRequest(), (ad, e) => { plain = ad; if (e != null) error = e.GetMessage(); });
            for (int i = 0; i < 60 && plain == null && error == null; i++) yield return new WaitForSecondsRealtime(.5f);
            MaedaTempNote("game: plain ad " + (plain != null) + " " + error);
            if (plain != null) { plain.Show(); yield return new WaitForSecondsRealtime(4f); }
            MaedaTempNote("finished");
        }

        bool AdSimTap(float x, float y)
        {
            var point = new Vector2(x * U, (H - y) * U); Hit best = null;
            foreach (var hit in _hits)
                if (hit.layer == _layer && hit.active() && hit.rect().Contains(point) && (best == null || hit.priority > best.priority)) best = hit;
            best?.tap();
            return best != null;
        }
    }
}
#endif
