using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The one full-screen ad: after a finished day, won or lost, on the way from its result card to the next day, home or
    /// the market (Game.LeaveDay). Never during a day, never over the result card or عم إبراهيم's words, none on an
    /// instant retry, none in the challenges, none after a day in which the player chose to watch a video, none at all in a
    /// new player's first three days, and never again for one who bought "no ads" (Paid.NoAds). It follows the same idea
    /// as «الحق التمر!». The ads are Google AdMob's (AdMobAds, with its ids in AdIds). With no ad waiting (no internet, or
    /// Google had none that is clean enough) nothing is shown and play simply continues.
    /// </summary>
    public static class DayAds
    {
        /// <summary>Something that can show one full-screen ad.</summary>
        public interface IProvider
        {
            bool Ready { get; }
            /// <summary>opened: the ad covers the game now. closed: it is gone, or it never came up.</summary>
            void Show(Action opened, Action closed);
            /// <summary>Every frame: load the next ad when it is time.</summary>
            void Tick();
        }

        /// <summary>The first day that an ad may follow.</summary>
        public const int FirstDay = 4;

        public static IProvider Provider;
        static bool _started;

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Provider = null; _started = false; }

        /// <summary>May an ad follow this day? unlocked is the newest open day, so a player who goes back to day 1 is not new again.</summary>
        internal static bool Due(int day, int unlocked) => Mathf.Max(day, unlocked - 1) >= FirstDay;

        /// <summary>The same, for this player: he may have bought "no ads", or have watched a video in this day already.</summary>
        internal static bool Allowed(int day, int unlocked, bool watched) => !Paid.NoAds && !watched && Due(day, unlocked);

        public static bool Ready => Provider != null && Provider.Ready;

        /// <summary>
        /// Every frame. The ads and the videos start only once the player is at the first day that can have one, and not in
        /// the middle of a day; until then the game never talks to Google. The Editor has none. A player with "no ads" keeps
        /// the videos, and no ad is loaded for him.
        /// </summary>
        public static void Tick(int unlocked, bool playing)
        {
            if (!_started && !playing && unlocked >= FirstDay) Start();
            if (!Paid.NoAds) Provider?.Tick();
        }

        static void Start()
        {
            _started = true;
            if (Provider != null) return;
            if (Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer) return;
            try
            {
                var admob = new AdMobAds();
                admob.Init();
                Provider = admob;
                Ads.Provider = new AdMobVideos(admob);
            }
            catch (Exception e) { Debug.LogWarning("[Maeda] ads off: " + e.Message); }
        }
    }

    /// <summary>
    /// One ad on its way past the player, while the screen is dark: a short wait, so that a finger still tapping the result
    /// does not land on the ad, then the ad in silence, then on. Step says when the game goes on, and it always does: an ad
    /// that fails, or that never comes up, only costs a moment.
    /// </summary>
    public sealed class AdBreak
    {
        internal const float Settle = .45f, GiveUp = 6f;
        bool _asked, _opened, _over;
        float _t;

        public bool Begun { get; private set; }

        /// <summary>Every frame in the dark; tapped: the game itself was touched, which cannot happen under an ad. True when it is over.</summary>
        public bool Step(float dt, bool tapped)
        {
            Begun = true;
            if (_over) return true;
            _t += dt;
            if (!_asked)
            {
                if (_t < Settle) return false;
                _asked = true; _t = 0f;
                if (!DayAds.Ready) return _over = true;
                Sound.Hush(true);
                Diagnostics.Breadcrumb("ad");
                try { DayAds.Provider.Show(() => _opened = true, End); }
                catch (Exception e) { Debug.LogWarning("[Maeda] ad failed: " + e.Message); End(); }
            }
            else if (_opened ? tapped : _t > GiveUp) End();
            return _over;
        }

        void End()
        {
            if (_over) return;
            _over = true;
            Sound.Hush(false);
        }
    }

    /// <summary>When the next ad is asked for, so one is waiting before a day ends and nothing is asked too often.</summary>
    public static class AdTiming
    {
        /// <summary>Google stops paying for an ad that waited an hour: one older than this is thrown away and loaded again.</summary>
        public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(55);

        /// <summary>Is an ad loaded at this moment still good now? (A clock that was set back makes it stale, never fresh for ever.)</summary>
        public static bool Fresh(DateTime loadedAt, DateTime now) => now >= loadedAt && now - loadedAt < FreshFor;

        /// <summary>Seconds to wait after this many failures in a row: 15, 30, 60 and so on, at most 10 minutes.</summary>
        public static float RetryAfter(int failures)
        {
            float wait = 15f;
            for (int i = 1; i < failures && wait < 600f; i++) wait *= 2f;
            return Math.Min(600f, wait);
        }
    }
}
