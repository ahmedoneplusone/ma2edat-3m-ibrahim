using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Player builds, carried over from Save the Dates. "Android APK" makes a file you can install straight onto a
    /// phone; "Android AAB" makes the bundle Google Play asks for. Both are signed with the upload key in
    /// Tools/_signing when it exists (that folder is kept out of git — back it up: every future update must be
    /// signed with the same key). The two exports feed the manual cloud builds (Tools/cloud/README.md).
    /// Command line: Unity -batchmode -quit -projectPath . -executeMethod Maeda.EditorTools.BuildTools.CommandLine [-aab]
    /// </summary>
    public static class BuildTools
    {
        const string OutDir = "Builds/Android/";
        const string FileName = "Ma2edat3mIbrahim";
        const string SigningDir = "Tools/_signing/";
        const string SigningFile = SigningDir + "signing.json";

        [Serializable]
        class Signing
        {
            public string keystore = "aw-upload.keystore";      // the same file name as the AW key of Save the Dates
            public string alias = "upload";
            public string password;
        }

        [MenuItem("Maeda/Build/Android APK (install on a phone)", priority = 20)]
        public static void AndroidApk() => Android(false);

        [MenuItem("Maeda/Build/Android AAB (Google Play)", priority = 21)]
        public static void AndroidAab() => Android(true);

        [MenuItem("Maeda/Build/iOS Xcode project (finish on a Mac)", priority = 22)]
        public static void IosMenu() => IOS();

        [MenuItem("Maeda/Build/Android Gradle project (build in the cloud)", priority = 23)]
        public static void AndroidExportMenu() => AndroidExport();

        [MenuItem("Maeda/Build/Create Upload Key", priority = 40)]
        public static void CreateUploadKeyMenu() => Debug.Log("[Maeda] " + CreateUploadKey());

        static string[] Scenes()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            return scenes.Length > 0 ? scenes : new[] { "Assets/_Game/Scenes/Main.unity" };
        }

        /// <summary>
        /// Exports the Xcode project to Builds/iOS/Xcode (Unity can do this on Windows; compiling, signing and
        /// uploading it needs Xcode on a Mac or a cloud Mac). Returns the folder, or null when the build failed.
        /// </summary>
        public static string IOS()
        {
            ProjectSetup.ApplyProjectSettings();
            // Simulator validation changes this setting in its own build; the IPA must target real iPhones.
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            EditorUserBuildSettings.development = false;
            const string dir = "Builds/iOS/Xcode";
            SqueezePictures();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = dir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            });
            var s = report.summary;
            WeighPictures(dir);
            Debug.Log($"[Maeda] iOS Xcode project {s.result}: {Path.GetFullPath(dir)} ({s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors)");
            return s.result == BuildResult.Succeeded ? dir : null;
        }

        /// <summary>
        /// The pictures must reach the phone as ASTC 4x4, a quarter of their raw size. 0.7.1 went out raw without a word,
        /// so this says what the importer has, switches compression on if this machine imports without it, and imports
        /// the art again when that made a difference. It never stops a build: a big game is better than none.
        /// </summary>
        static void SqueezePictures()
        {
            const string Pref = "kCompressTexturesOnImport";
            string path = ArtImport.Root + "Kit/counter.png";
            string Format() { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); return t == null ? "missing" : t.format.ToString(); }
            void Say(string when)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                foreach (string name in new[] { "iOS", "iPhone" })
                {
                    var p = ti.GetPlatformTextureSettings(name);
                    Debug.Log($"[Maeda] pictures {when}: {Format()}; {name} -> name {p.name} overridden {p.overridden} format {p.format} max {p.maxTextureSize}");
                }
                Debug.Log($"[Maeda] pictures {when}: on import {EditorPrefs.GetBool(Pref, true)} (set {EditorPrefs.HasKey(Pref)}), build override {EditorUserBuildSettings.overrideTextureCompression}, automatic {ti.GetAutomaticFormat("iOS")}, target {EditorUserBuildSettings.activeBuildTarget}");
            }
            Say("before");
            if (Format() == TextureFormat.ASTC_4x4.ToString()) return;
            EditorPrefs.SetBool(Pref, true);
            EditorUserBuildSettings.overrideTextureCompression = default;       // no override
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Say("after");
            if (Format() != TextureFormat.ASTC_4x4.ToString())
            {
                Debug.LogWarning("[Maeda] the pictures are still not ASTC 4x4 after a second import; the player build may still compress them, see the weight below.");
                return;
            }
            AssetDatabase.ImportAsset(ArtImport.Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        static void WeighPictures(string dir)
        {
            string data = Path.Combine(dir, "Data");
            if (!Directory.Exists(data)) return;
            long all = 0; var big = new System.Text.StringBuilder();
            foreach (var f in new DirectoryInfo(data).GetFiles("*", SearchOption.AllDirectories))
            {
                all += f.Length;
                if (f.Length > 10 << 20) big.Append(' ').Append(f.Name).Append(' ').Append(f.Length >> 20).Append("MB");
            }
            Debug.Log($"[Maeda] game data {all >> 20} MB:{big}");
        }

        /// <summary>
        /// Exports the Android Gradle project to Builds/Android/Gradle for the cloud build (.github/workflows/android-apk.yml).
        /// Unity still writes the C++ that IL2CPP makes from the game's code; compiling it and Gradle's packaging (the
        /// heavy, memory-hungry part) run on a GitHub-hosted Windows machine. The export never uses the upload key, so
        /// no password lands in the exported files. Returns the folder, or null when the export failed.
        /// </summary>
        public static string AndroidExport()
        {
            ProjectSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.Android.useCustomKeystore = false;
            const string dir = "Builds/Android/Gradle";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            bool wasExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Scenes(),
                    locationPathName = dir,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"[Maeda] Android Gradle project {s.result}: {Path.GetFullPath(dir)} ({s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors)");
                return s.result == BuildResult.Succeeded ? dir : null;
            }
            finally
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = wasExport;
            }
        }

        /// <summary>Batch-mode entry point for the iOS Xcode export; exits with 0 when it succeeded.</summary>
        public static void IosCommandLine()
        {
            GameSetup.CreateMainScene();
            string dir = IOS();
            EditorApplication.Exit(dir == null ? 1 : 0);
        }

        /// <summary>Batch-mode entry point; exits with 0 when the build succeeded.</summary>
        public static void CommandLine()
        {
            bool aab = Environment.GetCommandLineArgs().Contains("-aab");
            string file = Android(aab);
            EditorApplication.Exit(file == null ? 1 : 0);
        }

        /// <summary>Builds the Android player and returns the output path, or null when the build failed.</summary>
        public static string Android(bool appBundle)
        {
            ProjectSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.development = false;
            PlayerSettings.Android.splitApplicationBinary = false;

            string[] scenes = Scenes();
            Directory.CreateDirectory(OutDir);
            string file = OutDir + FileName + "-" + PlayerSettings.bundleVersion
                        + (appBundle ? ".aab" : ".apk");

            bool signed = UseUploadKey();
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = file,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                long bytes = File.Exists(file) ? new FileInfo(file).Length : 0;
                Debug.Log($"[Maeda] Android {(appBundle ? "AAB" : "APK")} {s.result}: {Path.GetFullPath(file)} "
                        + $"({bytes / (1024f * 1024f):0.0} MB, {s.totalTime.TotalMinutes:0.0} min, {s.totalErrors} errors, "
                        + $"{(signed ? "signed with the upload key" : "debug key")})");
                return s.result == BuildResult.Succeeded ? file : null;
            }
            finally
            {
                // passwords are never written to ProjectSettings; clear the path too so the settings stay clean
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keyaliasName = "";
            }
        }

        static bool UseUploadKey()
        {
            if (!File.Exists(SigningFile)) return false;
            var s = JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile));
            string ks = Path.GetFullPath(Path.Combine(SigningDir, s.keystore));
            if (!File.Exists(ks) || string.IsNullOrEmpty(s.password)) return false;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = s.password;
            PlayerSettings.Android.keyaliasName = s.alias;
            PlayerSettings.Android.keyaliasPass = s.password;
            return true;
        }

        /// <summary>
        /// Makes the Google Play upload key (RSA 2048, valid ~27 years) with the JDK that ships with Unity's
        /// Android support, and writes its password next to it. Does nothing if a key already exists.
        /// </summary>
        public static string CreateUploadKey()
        {
            var s = File.Exists(SigningFile) ? JsonUtility.FromJson<Signing>(File.ReadAllText(SigningFile)) : new Signing();
            string ks = Path.GetFullPath(Path.Combine(SigningDir, s.keystore));
            if (File.Exists(ks)) return "upload key already exists: " + ks;
            string keytool = FindKeytool();
            if (keytool == null) return "keytool not found — install Android Build Support (it brings OpenJDK)";
            Directory.CreateDirectory(SigningDir);
            s.password = NewPassword(24);
            var psi = new ProcessStartInfo(keytool,
                $"-genkeypair -v -keystore \"{ks}\" -storetype PKCS12 -alias {s.alias} -keyalg RSA -keysize 2048 " +
                $"-validity 10000 -storepass {s.password} -dname \"CN=AW, O=AW, C=SA\"")     // the developer's signing name, as in Save the Dates
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
            };
            using (var p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0 || !File.Exists(ks)) return "keytool failed: " + err;
            }
            File.WriteAllText(SigningFile, JsonUtility.ToJson(s, true));
            return "upload key created: " + ks + " (password in " + Path.GetFullPath(SigningFile) + ")";
        }

        static string FindKeytool()
        {
            string exe = Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool";
            string editorDir = Path.GetDirectoryName(EditorApplication.applicationPath);
            foreach (var root in new[]
            {
                Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "Data/PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "PlaybackEngines/AndroidPlayer/OpenJDK"),
                Path.Combine(editorDir ?? "", "../PlaybackEngines/AndroidPlayer/OpenJDK"),
            })
            {
                string path = Path.Combine(root, "bin", exe);
                if (File.Exists(path)) return Path.GetFullPath(path);
            }
            return null;
        }

        static string NewPassword(int length)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            var bytes = new byte[length];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
        }
    }
}
