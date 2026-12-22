using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// The launch screen is a flat fill of the home art's wood, edge to edge, at whatever aspect the phone has.
    ///
    /// Unity's ImageAndBackgroundRelative does not do that: it puts the launch picture on screen at its own size
    /// in the middle, so a 1024 square came out as a yellow box on black - the box Ahmed saw on the phone. A
    /// picture cannot fill every aspect without either being cropped or leaving an edge, so the picture goes and
    /// the fill does the work: this rewrites the exported storyboards to one full-bleed view with the wood colour
    /// as its background and no image view at all.
    ///
    /// It throws if it cannot find a storyboard to rewrite, so the build fails loudly rather than shipping a
    /// launch screen nobody has looked at.
    /// </summary>
    public static class LaunchScreenFill
    {
        /// <summary>The home art's wood, the same colour the launch picture was filled with: #F5AD3D.</summary>
        const float Red = 245f / 255f, Green = 173f / 255f, Blue = 61f / 255f;

        [PostProcessBuild(90)]
        public static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string xml = Storyboard();
            string[] found = Directory.GetFiles(path, "LaunchScreen*.storyboard", SearchOption.AllDirectories);
            if (found.Length == 0)
                throw new BuildFailedException("[Maeda] launch screen: no LaunchScreen*.storyboard in the exported "
                    + "project under " + path + ", so the launch fill was not written");
            foreach (string f in found)
            {
                File.WriteAllText(f, xml);
                Debug.Log("[Maeda] launch screen: flat wood fill written to " + f + " (" + xml.Length + " bytes)");
            }
        }

        static string Storyboard()
        {
            string r = Red.ToString("0.000000", CultureInfo.InvariantCulture);
            string g = Green.ToString("0.000000", CultureInfo.InvariantCulture);
            string b = Blue.ToString("0.000000", CultureInfo.InvariantCulture);
            return string.Format(CultureInfo.InvariantCulture, Template, r, g, b);
        }

        const string Template = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<document type=""com.apple.InterfaceBuilder3.CocoaTouch.Storyboard.XIB"" version=""3.0"" toolsVersion=""21701"" targetRuntime=""iOS.CocoaTouch"" propertyAccessControl=""none"" useAutolayout=""YES"" launchScreen=""YES"" useTraitCollections=""YES"" useSafeAreas=""YES"" colorMatched=""YES"" initialViewController=""01J-lp-oVM"">
    <dependencies>
        <plugIn identifier=""com.apple.InterfaceBuilder.IBCocoaTouchPlugin"" version=""21678""/>
        <capability name=""Safe area layout guides"" minToolsVersion=""9.0""/>
        <capability name=""documents saved in the Xcode 8 format"" minToolsVersion=""8.0""/>
    </dependencies>
    <scenes>
        <scene sceneID=""EHf-IW-A2E"">
            <objects>
                <viewController id=""01J-lp-oVM"" sceneMemberID=""viewController"">
                    <view key=""view"" contentMode=""scaleToFill"" id=""Ze5-6b-2t3"">
                        <rect key=""frame"" x=""0.0"" y=""0.0"" width=""844"" height=""390""/>
                        <autoresizingMask key=""autoresizingMask"" widthSizable=""YES"" heightSizable=""YES""/>
                        <color key=""backgroundColor"" red=""{0}"" green=""{1}"" blue=""{2}"" alpha=""1"" colorSpace=""custom"" customColorSpace=""sRGB""/>
                        <viewLayoutGuide key=""safeArea"" id=""6Tk-OE-BBY""/>
                    </view>
                </viewController>
                <placeholder placeholderIdentifier=""IBFirstResponder"" id=""iYj-Kq-Ea1"" userLabel=""First Responder"" sceneMemberID=""firstResponder""/>
            </objects>
            <point key=""canvasLocation"" x=""53"" y=""375""/>
        </scene>
    </scenes>
</document>
";
    }
}
