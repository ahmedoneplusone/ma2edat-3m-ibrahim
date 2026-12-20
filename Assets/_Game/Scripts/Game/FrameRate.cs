using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Frame rate: as smooth as the screen allows while playing (120 on ProMotion iPhones and 120 Hz Android phones,
    /// 90 on 90 Hz screens, 60 everywhere else), and 60 on the map, market and menus, which barely move, to save battery.
    /// If a phone cannot keep up (it is old, or hot and throttling), play drops to 60 for the rest of the session
    /// rather than stutter. On iOS a 120 Hz rate also needs CADisableMinimumFrameDurationOnPhone in Info.plist,
    /// which IosPostBuild adds.
    /// </summary>
    public static class FrameRate
    {
        public static float DisplayHz
        {
            get
            {
#if UNITY_2022_2_OR_NEWER
                float hz = (float)Screen.currentResolution.refreshRateRatio.value;
#else
                float hz = Screen.currentResolution.refreshRate;
#endif
                return hz > 1f ? hz : 60f;
            }
        }

        public static bool Battery
        {
            get => PlayerPrefs.GetInt("maeda.battery", 0) == 1;
            set { PlayerPrefs.SetInt("maeda.battery", value ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        }

        static bool _play, _capped;
        static float _slow;     // seconds spent below pace

        /// <summary>Called when entering play (true) or a menu screen (false).</summary>
        public static void Mode(bool play)
        {
            _play = play;
            Apply();
        }

        internal static int TargetFor(bool playing, bool capped, float hz, bool battery)
        {
            if (battery) return 30;
            if (!playing || capped) return 60;
            return hz >= 110f ? 120 : hz >= 85f ? 90 : 60;
        }

        static int Target() => TargetFor(_play, _capped, DisplayHz, Battery);

        static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Target();
            Diagnostics.Set("fps_target", Application.targetFrameRate.ToString());
        }

        /// <summary>Called every frame: watches whether the phone keeps up with a high rate.</summary>
        public static void Tick(float unscaledDt)
        {
            int target = Application.targetFrameRate;
            if (!_play || _capped || target <= 60) { _slow = 0f; return; }
            // more than 30% over the frame budget counts as slow; 3 seconds of it caps play at 60
            if (unscaledDt > 1.3f / target) _slow += unscaledDt; else _slow = Mathf.Max(0f, _slow - unscaledDt * 0.5f);
            if (_slow > 3f)
            {
                _capped = true;
                Apply();
                Diagnostics.Breadcrumb("fps capped to 60");
            }
        }
    }
}
