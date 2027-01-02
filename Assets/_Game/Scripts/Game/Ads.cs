using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The videos a player may choose to watch for something (the full-screen ad between days is DayAds): one more minute for
    /// a day that was lost, or a won day's coins doubled, once a day (Ahmed, 2 January 2027). The button says what the video
    /// gives before it starts, it is only there while a video is waiting, and nothing is ever taken for not watching. They
    /// stay for a player who bought "no ads", because he is the one who asks for them.
    /// </summary>
    public static class Ads
    {
        public interface IRewardedProvider
        {
            /// <summary>A video is loaded and can be shown now.</summary>
            bool Ready { get; }
            /// <summary>opened: it covers the game now. earned: the reward is his. closed: it is gone, or it never came up.</summary>
            void Show(string placement, Action opened, Action earned, Action closed);
            /// <summary>Every frame: load the next one when it is time.</summary>
            void Tick();
        }

        /// <summary>The ad network, or null while none is configured.</summary>
        public static IRewardedProvider Provider;

        /// <summary>Whether a video is waiting for the player to choose it.</summary>
        public static bool RewardedReady => Provider != null && _now == null && Provider.Ready;

        /// <summary>Placements, named so the ad network's dashboard can tell them apart.</summary>
        public const string ExtraMinute = "extra_minute", DoubleCoins = "double_coins";

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Provider = null; _now = null; }

        sealed class Showing
        {
            public Action earned;
            public Action<bool> over;
            public bool opened, paid, closed, done;
            public float t;
        }
        static Showing _now;

        /// <summary>A video is on its way, on the screen, or just closed: the game under it waits.</summary>
        public static bool Busy => _now != null;

        /// <summary>A moment for the reward to arrive after the video has closed: the two come from Google one after the other.</summary>
        internal const float Late = .6f;

        /// <summary>
        /// Plays a video. earned runs once, the moment the reward is the player's, for what has to be saved; over runs once
        /// when the video is gone, and says whether it was earned.
        /// </summary>
        public static void ShowRewarded(string placement, Action earned, Action<bool> over)
        {
            if (_now != null) return;
            if (!RewardedReady) { over?.Invoke(false); return; }
            Diagnostics.Breadcrumb("video " + placement);
            var it = _now = new Showing { earned = earned, over = over };
            Sound.Hush(true);
            try
            {
                Provider.Show(placement, () => it.opened = true, () =>
                {
                    if (it.paid) return;            // a repeated callback must not pay out twice
                    it.paid = true;
                    it.earned?.Invoke();
                }, () => { it.closed = true; it.t = 0f; });
            }
            catch (Exception e) { Debug.LogWarning("[Maeda] video failed: " + e.Message); it.closed = true; it.t = Late; }
        }

        /// <summary>
        /// Every frame; tapped: the game itself was touched, which cannot happen under a video. The game always goes on: a
        /// video that fails, or never comes up, only costs a moment, and the offer is still there.
        /// </summary>
        public static void Tick(float dt, bool tapped)
        {
            Provider?.Tick();
            var it = _now;
            if (it == null) return;
            it.t += Mathf.Min(dt, .1f);             // the first frame after the video counts as one frame, not as the whole video
            if (!it.closed) it.closed = it.opened ? tapped : it.t > AdBreak.GiveUp;
            if (!it.closed || (!it.paid && it.opened && it.t < Late)) return;
            _now = null;
            Sound.Hush(false);
            it.over?.Invoke(it.paid);
        }
    }
}
