using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Maeda.EditorTools
{
    /// <summary>Tries the importer settings one by one and says which of them leaves the picture raw.</summary>
    public static class PictureProbe
    {
        const string Dir = "Assets/_Probe/";
        const string Src = "Assets/_Game/Resources/Art/Kit/counter.png";

        static void Try(string name, Action<TextureImporter, TextureImporterPlatformSettings> tweak, string src = Src)
        {
            try
            {
                string p = Dir + name + ".png";
                File.Copy(src, p, true);
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.crunchedCompression = false;
                var ios = ti.GetPlatformTextureSettings("iOS");
                ios.overridden = true; ios.maxTextureSize = 4096; ios.format = TextureImporterFormat.ASTC_4x4; ios.compressionQuality = 100;
                tweak(ti, ios);
                if (ios.name != "skip") ti.SetPlatformTextureSettings(ios);
                var w = Stopwatch.StartNew();
                ti.SaveAndReimport();
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                var got = ti.GetPlatformTextureSettings("iOS");
                Debug.Log($"[Probe] {name}: {t.format} {t.width}x{t.height} mips {t.mipmapCount} in {w.Elapsed.TotalSeconds:0.0}s; overridden {got.overridden} {got.format} comp {got.textureCompression} q {got.compressionQuality}");
            }
            catch (Exception e) { Debug.Log($"[Probe] {name}: {e.Message}"); }
        }

        public static void CommandLine()
        {
            Directory.CreateDirectory(Dir);
            var real = AssetDatabase.LoadAssetAtPath<Texture2D>(Src);
            Debug.Log($"[Probe] real {real.format} {real.width}x{real.height}; target {EditorUserBuildSettings.activeBuildTarget}; graphics {SystemInfo.graphicsDeviceType}");
            Debug.Log("[Probe] ASTC on this machine " + SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4));
            Try("a_same", (t, i) => { });
            Try("b_platform_hq", (t, i) => i.textureCompression = TextureImporterCompression.CompressedHQ);
            Try("c_all_hq", (t, i) => { t.textureCompression = TextureImporterCompression.CompressedHQ; i.textureCompression = TextureImporterCompression.CompressedHQ; });
            Try("d_default_hq", (t, i) => { t.textureCompression = TextureImporterCompression.CompressedHQ; });
            Try("e_no_override_hq", (t, i) => { t.textureCompression = TextureImporterCompression.CompressedHQ; i.overridden = false; });
            Try("f_no_mips", (t, i) => t.mipmapEnabled = false);
            Try("g_no_alpha", (t, i) => t.alphaIsTransparency = false);
            Try("h_default_type", (t, i) => t.textureType = TextureImporterType.Default);
            Try("i_q50", (t, i) => i.compressionQuality = 50);
            Try("j_6x6", (t, i) => i.format = TextureImporterFormat.ASTC_6x6);
            Try("k_2048", (t, i) => { t.maxTextureSize = 2048; i.maxTextureSize = 2048; });
            Try("l_c_no_mips", (t, i) => { t.textureCompression = TextureImporterCompression.CompressedHQ; i.textureCompression = TextureImporterCompression.CompressedHQ; t.mipmapEnabled = false; });
            Try("m_c_q50", (t, i) => { t.textureCompression = TextureImporterCompression.CompressedHQ; i.textureCompression = TextureImporterCompression.CompressedHQ; i.compressionQuality = 50; });
            // and what the same bytes become when compressed by hand
            try
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); tex.LoadImage(File.ReadAllBytes(Src));
                EditorUtility.CompressTexture(tex, TextureFormat.ASTC_4x4, TextureCompressionQuality.Normal);
                Debug.Log("[Probe] by hand " + tex.format);
            }
            catch (Exception e) { Debug.Log("[Probe] by hand: " + e.Message); }
            Debug.Log("[Probe] meta\n" + File.ReadAllText(Dir + "a_same.png.meta"));
            EditorApplication.Exit(0);
        }
    }
}
