using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Rewarded ads only: the player chooses to watch a short video for a reward (an extra minute after running out of
    /// time, or double the coins after a win). No ad network is configured yet, so until one is plugged in through
    /// <see cref="Provider"/> the reward is simply given. In the Editor and development builds a short stand-in screen
    /// plays first, so the flow can be tried end to end.
    ///
    /// To plug in a network later (LevelPlay or AdMob): write a class implementing <see cref="IRewardedProvider"/> that
    /// loads and shows the network's rewarded ad, and set <c>Ads.Provider</c> to it at start-up. Nothing else changes.
    /// </summary>
    public static class Ads
    {
        public interface IRewardedProvider
        {
            /// <summary>An ad is loaded and can be shown now.</summary>
            bool Ready { get; }
            /// <summary>Shows the ad; calls done(true) only if the player watched it to the end.</summary>
            void Show(string placement, Action<bool> done);
        }

        /// <summary>The ad network, or null while none is configured.</summary>
        public static IRewardedProvider Provider;

        public static bool Configured => Provider != null;

        /// <summary>Whether a reward button should be offered now (always, while no network is configured).</summary>
        public static bool RewardedReady => Provider == null || Provider.Ready;

        /// <summary>Placements, named so the ad network's dashboard can tell them apart.</summary>
        public const string ExtraMinute = "extra_minute", DoubleCoins = "double_coins";

        static bool _showing;

        /// <summary>Plays a rewarded ad for <paramref name="placement"/>; <paramref name="rewarded"/> runs only if the player earned the reward.</summary>
        public static void ShowRewarded(string placement, Action rewarded, Action skipped = null)
        {
            if (_showing) return;
            Diagnostics.Breadcrumb("ad " + placement);
            if (Provider != null)
            {
                _showing = true;
                Provider.Show(placement, ok =>
                {
                    _showing = false;
                    if (ok) rewarded?.Invoke(); else skipped?.Invoke();
                });
                return;
            }
            if (Debug.isDebugBuild && Application.isPlaying) { _showing = true; StandIn.Play(() => { _showing = false; rewarded?.Invoke(); }); }
            else rewarded?.Invoke();
        }

        /// <summary>A dark screen with a countdown, standing in for the video in the Editor and development builds.</summary>
        sealed class StandIn : MonoBehaviour
        {
            Action _done;
            float _t;
            GUIStyle _style;

            public static void Play(Action done)
            {
                var go = new GameObject("AdStandIn");
                var s = go.AddComponent<StandIn>();
                s._done = done;
                s._t = 1.5f;
            }

            void Update()
            {
                _t -= Time.unscaledDeltaTime;
                if (_t > 0f) return;
                var d = _done;
                Destroy(gameObject);
                d?.Invoke();
            }

            void OnGUI()
            {
                if (_style == null) _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Screen.height / 14 };
                GUI.color = new Color(0f, 0f, 0f, 0.85f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), $"AD ({Mathf.CeilToInt(_t)})", _style);
            }
        }
    }
}
