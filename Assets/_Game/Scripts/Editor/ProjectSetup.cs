using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>Menu items under "Maeda" that apply the store settings.</summary>
    public static class ProjectSetup
    {
        /// <summary>Provisional, like the game's name: it can change freely until the first store upload.</summary>
        public const string AppId = "com.aw.ma2edat3mibrahim.unity";

        [MenuItem("Maeda/Apply Project Settings", priority = 2)]
        public static void ApplyProjectSettings()
        {
            // file-safe ASCII name; phones show the Arabic name under the icon (AppName.cs, IosPostBuild.cs)
            PlayerSettings.productName = "ma2edat 3m ibrahim";
            PlayerSettings.companyName = "AW";
            // landscape only, either way round
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.bundleVersion = Version.Number;
            PlayerSettings.Android.bundleVersionCode = Version.Build;         // raise with every upload
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // 64-bit only: Google Play requires it, 32-bit-only phones are rare, and it halves the IL2CPP build
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.buildNumber = Version.Build.ToString();         // CFBundleVersion; raise it with every TestFlight upload
            // the same target as Save the Dates: Android 16 (API 36)
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            // Unity 6 lets every plan turn the Unity splash off
            PlayerSettings.muteOtherAudioSources = false;              // the player's own music keeps playing
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Icon/app_icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else Debug.LogWarning("[Maeda] app icon missing: Assets/_Game/Icon/app_icon.png");
            // iOS launch screen: the cart's name sign on the game's cream, while the engine loads
            var launch = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Icon/launch.png");
            if (launch != null)
            {
                PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
                PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
                PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPhoneLandscapeImage);
                PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPhonePortraitImage);
                PlayerSettings.iOS.SetLaunchScreenImage(launch, iOSLaunchScreenImageType.iPadImage);
            }
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0xFF, 0xF4, 0xDC, 0xFF);
            AssetDatabase.SaveAssets();
            Debug.Log("[Maeda] Player settings: «" + AppName.Display + "» (files: \"ma2edat 3m ibrahim\"), landscape only, IL2CPP ARM64, " + AppId + ".");
        }
    }
}
