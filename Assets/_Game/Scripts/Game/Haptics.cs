using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Maeda
{
    /// <summary>
    /// Light taps of the phone's vibration motor (iOS Taptic Engine through Plugins/iOS/MaedaHaptics.mm).
    /// Android and the editor do nothing for now. Can be switched off in the settings.
    /// </summary>
    public static class Haptics
    {
        public enum Kind { Light = 0, Medium = 1, Success = 2, Fail = 3 }

        public static bool On
        {
            get => PlayerPrefs.GetInt("maeda.vibration", 1) == 1;
            set { PlayerPrefs.SetInt("maeda.vibration", value ? 1 : 0); PlayerPrefs.Save(); }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MaedaHaptic(int kind);
#endif

        public static void Play(Kind kind)
        {
            if (!On) return;
#if UNITY_IOS && !UNITY_EDITOR
            MaedaHaptic((int)kind);
#endif
        }
    }
}
