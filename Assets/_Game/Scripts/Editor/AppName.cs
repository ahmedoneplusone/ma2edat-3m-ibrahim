using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The name under the icon is Arabic. Unity's product name stays ASCII ("ma2edat 3m ibrahim") on purpose: it
    /// also names files — Xcode's PRODUCT_NAME, the .app and .ipa, and the Editor's save folder — and a non-ASCII
    /// PRODUCT_NAME makes App Store uploads fail (ITMS-90035, invalid signature). So the Arabic name goes only where
    /// phones read the label: Android's app_name string right after Unity writes the Gradle project (here), and iOS's
    /// CFBundleDisplayName (IosPostBuild). Store listings get their own name in Play Console / App Store Connect.
    /// Same arrangement as Save the Dates.
    /// </summary>
    public class AppName : IPostGenerateGradleAndroidProject
    {
        /// <summary>
        /// Provisional name while the port runs: the Unity build installs beside the Capacitor one on the same phone, so
        /// the two icons have to read differently on the home screen. Whichever app ships takes the real name back.
        /// </summary>
        public const string Display = "مائدة Unity";

        public int callbackOrder => 100;

        /// <summary>path is the unityLibrary module; the launcher module next to it owns the app label.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.GetFullPath(Path.Combine(path, "..", "launcher", "src", "main", "res", "values", "strings.xml"));
            if (!File.Exists(file))
            {
                Debug.LogWarning("[Maeda] Android app_name not found at " + file + " — the label stays the product name.");
                return;
            }
            string xml = File.ReadAllText(file, Encoding.UTF8);
            string named = Regex.Replace(xml, "<string name=\"app_name\">[^<]*</string>",
                                         "<string name=\"app_name\">" + Display + "</string>");
            File.WriteAllText(file, named, new UTF8Encoding(false));
            Debug.Log("[Maeda] Android label set to «" + Display + "».");
        }
    }
}
