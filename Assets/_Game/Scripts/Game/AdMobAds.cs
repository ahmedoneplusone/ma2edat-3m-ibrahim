using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Google AdMob's full-screen ad, kept clean. Every request carries the two limits set in <see cref="Init"/>: the G
    /// rating (all ages) and child treatment, which also turns off ads chosen from what a person does elsewhere and keeps
    /// the phone's advertising id out of the request, so the game never asks to track. The topics (dating, sex, social
    /// casino, drugs) are blocked on AdMob's website, not here: README, «Ads».
    ///
    /// Google calls back on its own threads; everything that touches the game goes through ExecuteInUpdate.
    /// Carried over from Save the Dates.
    /// </summary>
    public sealed class AdMobAds : DayAds.IProvider
    {
        InterstitialAd _ad;
        DateTime _loadedAt;
        bool _started, _loading, _showing;
        int _failures;
        float _retryAt;

        static bool Android => Application.platform == RuntimePlatform.Android;

        public void Init()
        {
            // before Initialize, so that no request ever goes out without them
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.G,
                AgeRestrictedTreatment = AgeRestrictedTreatment.Child,
                PublisherFirstPartyIdEnabled = false,           // no id of the player for the ads, not even one of our own
            });
            MobileAds.SetiOSAppPauseOnBackground(true);         // the game stops under an ad, as it does on Android
            MobileAds.Initialize(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => _started = true));
        }

        /// <summary>Google is ready for requests, and every one carries the limits above.</summary>
        internal bool Started => _started;

        public bool Ready => _ad != null && !_showing && _ad.CanShowAd() && AdTiming.Fresh(_loadedAt, DateTime.UtcNow);

        /// <summary>Keeps one ad waiting: loads the first, the next after each one shown, and again after a failure or an hour.</summary>
        public void Tick()
        {
            if (!_started || _loading || _showing) return;
            if (_ad != null)
            {
                if (AdTiming.Fresh(_loadedAt, DateTime.UtcNow)) return;
                _ad.Destroy();
                _ad = null;
            }
            if (Time.realtimeSinceStartup >= _retryAt) Load();
        }

        void Load()
        {
            _loading = true;
            InterstitialAd.Load(AdIds.Interstitial(Android), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    _retryAt = Time.realtimeSinceStartup + AdTiming.RetryAfter(++_failures);
                    Debug.Log("[Maeda] no ad this time: " + (error != null ? error.GetMessage() : "nothing came"));
                    return;
                }
                _failures = 0;
                _ad = ad;
                _loadedAt = DateTime.UtcNow;
            }));
        }

        public void Show(Action opened, Action closed)
        {
            var ad = _ad;
            _ad = null;
            _showing = true;
            void Over(bool seen) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (!_showing) return;                          // closed and failed can both come
                if (!seen) AdReport.NotSeen();
                _showing = false;
                ad.Destroy();
                closed?.Invoke();
            });
            ad.OnAdFullScreenContentOpened += opened;
            ad.OnAdFullScreenContentClosed += () => Over(true);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.Log("[Maeda] the ad did not open: " + error.GetMessage());
                Over(false);
            };
            // somebody who turned the game's music and effects off does not want an ad to shout either
            MobileAds.SetApplicationMuted(!Sound.MusicOn && !Sound.SoundOn);
            AdReport.Seen("full-screen ad", Code(ad.GetResponseInfo));
            try { ad.Show(); }
            catch { _showing = false; AdReport.NotSeen(); throw; }      // AdBreak goes on without it, and the next ad still loads
        }

        /// <summary>Google's code for an ad, for a player's report about it (AdReport). An ad without one still shows.</summary>
        internal static string Code(Func<ResponseInfo> info)
        {
            try { return info()?.GetResponseId() ?? ""; }
            catch (Exception e) { Debug.LogWarning("[Maeda] no code for this ad: " + e.Message); return ""; }
        }
    }

    /// <summary>
    /// The videos a player chooses to watch for something (Ads): Google AdMob's rewarded ads, under the same limits as the
    /// full-screen ad, one kept waiting at a time.
    /// </summary>
    public sealed class AdMobVideos : Ads.IRewardedProvider
    {
        readonly AdMobAds _net;
        RewardedAd _ad;
        DateTime _loadedAt;
        bool _loading, _showing;
        int _failures;
        float _retryAt;

        public AdMobVideos(AdMobAds net) { _net = net; }

        public bool Ready => _ad != null && !_showing && _ad.CanShowAd() && AdTiming.Fresh(_loadedAt, DateTime.UtcNow);

        public void Tick()
        {
            if (!_net.Started || _loading || _showing) return;
            if (_ad != null)
            {
                if (AdTiming.Fresh(_loadedAt, DateTime.UtcNow)) return;
                _ad.Destroy();
                _ad = null;
            }
            if (Time.realtimeSinceStartup >= _retryAt) Load();
        }

        void Load()
        {
            _loading = true;
            RewardedAd.Load(AdIds.Video(Application.platform == RuntimePlatform.Android), new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                _loading = false;
                if (error != null || ad == null)
                {
                    _retryAt = Time.realtimeSinceStartup + AdTiming.RetryAfter(++_failures);
                    Debug.Log("[Maeda] no video this time: " + (error != null ? error.GetMessage() : "nothing came"));
                    return;
                }
                _failures = 0;
                _ad = ad;
                _loadedAt = DateTime.UtcNow;
            }));
        }

        public void Show(string placement, Action opened, Action earned, Action closed)
        {
            var ad = _ad;
            _ad = null;
            _showing = true;
            void Over(bool seen) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (!_showing) return;                          // closed and failed can both come
                if (!seen) AdReport.NotSeen();
                _showing = false;
                ad.Destroy();
                closed?.Invoke();
            });
            ad.OnAdFullScreenContentOpened += opened;
            ad.OnAdFullScreenContentClosed += () => Over(true);
            ad.OnAdFullScreenContentFailed += error =>
            {
                Debug.Log("[Maeda] the video did not open: " + error.GetMessage());
                Over(false);
            };
            MobileAds.SetApplicationMuted(!Sound.MusicOn && !Sound.SoundOn);
            AdReport.Seen("video", AdMobAds.Code(ad.GetResponseInfo));
            try { ad.Show(_ => MobileAdsEventExecutor.ExecuteInUpdate(() => earned?.Invoke())); }
            catch { _showing = false; AdReport.NotSeen(); throw; }
        }
    }
}
