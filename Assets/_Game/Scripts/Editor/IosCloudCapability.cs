using UnityEditor;
using UnityEditor.Callbacks;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace Maeda.EditorTools
{
    /// <summary>
    /// Adds the iCloud key-value storage capability to the exported Xcode project, so CloudSave can sync progress.
    /// Off until the app's identifier has iCloud turned on in Apple's developer settings: a build that asks for a
    /// capability its signing profile does not have fails to sign. Until then CloudSave runs but stores on the phone only.
    /// </summary>
    public static class IosCloudCapability
    {
        public const bool Enabled = false;

        [PostProcessBuild(110)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
#if UNITY_IOS
            if (target != BuildTarget.iOS || !Enabled) return;
            string projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            var caps = new ProjectCapabilityManager(projPath, "Unity-iPhone/ma2edat.entitlements", null, proj.GetUnityMainTargetGuid());
            caps.AddiCloud(true, false, false, false, null);
            caps.WriteToFile();
#endif
        }
    }
}
