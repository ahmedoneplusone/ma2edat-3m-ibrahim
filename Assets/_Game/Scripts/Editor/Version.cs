using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The one place the game's version is written. Maeda → Apply Project Settings copies it into the player settings,
    /// and the check below warns the moment the committed ProjectSettings disagree with it, so a build can never ship
    /// a stale number again: the version used to live here and in ProjectSettings.asset, and the two drifted apart
    /// (0.4.0 in code, 0.3.0 committed), which is how a second upload gets refused by the store for a build number
    /// it has already seen.
    ///
    /// Raise both numbers before a build that leaves the PC. Android's versionCode and iOS's CFBundleVersion must go
    /// up with every store upload; the human version is what players and TestFlight show.
    /// </summary>
    public static class Version
    {
        /// <summary>Shown to players, in Diagnostics and on the stores. Raise it with <see cref="Build"/>.</summary>
        public const string Number = "0.6.0";

        /// <summary>Android versionCode and iOS CFBundleVersion.</summary>
        public const int Build = 58;

        [InitializeOnLoadMethod]
        static void CheckProjectSettings()
        {
            bool same = PlayerSettings.bundleVersion == Number
                        && PlayerSettings.Android.bundleVersionCode == Build
                        && PlayerSettings.iOS.buildNumber == Build.ToString();
            if (same) return;
            Debug.LogWarning("[Maeda] ProjectSettings say " + PlayerSettings.bundleVersion
                             + " (Android " + PlayerSettings.Android.bundleVersionCode
                             + ", iOS " + PlayerSettings.iOS.buildNumber + ") but Version.cs says " + Number
                             + " (build " + Build + "). Run Maeda → Apply Project Settings before building.");
        }
    }
}
