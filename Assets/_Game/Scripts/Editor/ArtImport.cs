using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Import settings for the art under Resources/Art, the same arrangement as Save the Dates: sprites at their
    /// size on the 844 x 390 design screen (0.01 world units per design unit), no mipmaps, clamped, up to 4096 px
    /// for the full-screen layers. Sizes and padding come from manifest.json beside the art.
    ///
    /// Pivots: a sprite drawn in a design box has its pivot on the box's bottom-left corner (the padding around
    /// the box holds shadows and steam), so placing it at (playX, 390 - playBottom) design units puts it where the
    /// play screen has it. Customers stand on their feet (bottom centre), the cook on his bottom centre, and
    /// small icons are centred.
    /// </summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        public const string Root = "Assets/_Game/Resources/Art/";
        const float WorldPerDesignUnit = 0.01f;
        /// <summary>The cook's cut-outs: source pixels per design unit at the size he has on the play screen.</summary>
        const float CookPixelsPerUnit = 2.45f;

        [Serializable] class Entry { public string file; public float designW, designH, pad, scale, pixels; public string viewBox; }
        [Serializable] class ManifestFile { public Entry[] sprites; }

        static Dictionary<string, Entry> _manifest;

        static Dictionary<string, Entry> Manifest()
        {
            if (_manifest != null) return _manifest;
            _manifest = new Dictionary<string, Entry>();
            string path = Root + "manifest.json";
            if (!File.Exists(path)) return _manifest;
            var parsed = JsonUtility.FromJson<ManifestFile>(File.ReadAllText(path));
            if (parsed == null || parsed.sprites == null) return _manifest;
            foreach (var e in parsed.sprites)
                if (!string.IsNullOrEmpty(e.file)) _manifest[e.file] = e;
            return _manifest;
        }

        /// <summary>
        /// The web's play screen draws the street under ".playing #street { filter: saturate(0.86) blur(0.21em) }".
        /// 0.21em is 0.82 design units and the lane art is about 1.49 source pixels per design unit, so the blur is a
        /// Gaussian of 1.2 source pixels. Baking it here keeps the asset the web's own file and still lands the
        /// picture the player sees; the alternative was a blur pass on the GPU every frame for a static image.
        /// </summary>
        void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;
            if (!assetPath.Contains("/Web/lane")) return;
            var px = texture.GetPixels32();
            int w = texture.width, h = texture.height;
            // separable 5-tap Gaussian, sigma 1.2 px
            float[] k = { 0.0855f, 0.2427f, 0.3435f, 0.2427f, 0.0855f };
            var tmp = new Color32[px.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int i = -2; i <= 2; i++)
                    {
                        int sx = Mathf.Clamp(x + i, 0, w - 1);
                        var c = px[y * w + sx];
                        r += c.r * k[i + 2]; g += c.g * k[i + 2]; b += c.b * k[i + 2]; a += c.a * k[i + 2];
                    }
                    tmp[y * w + x] = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f),
                        (byte)Mathf.Clamp(b, 0f, 255f), (byte)Mathf.Clamp(a, 0f, 255f));
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int i = -2; i <= 2; i++)
                    {
                        int sy = Mathf.Clamp(y + i, 0, h - 1);
                        var c = tmp[sy * w + x];
                        r += c.r * k[i + 2]; g += c.g * k[i + 2]; b += c.b * k[i + 2]; a += c.a * k[i + 2];
                    }
                    // saturate(0.86): pull 14% of the way to the luminance
                    float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                    px[y * w + x] = new Color32(
                        (byte)Mathf.Clamp(lum + 0.86f * (r - lum), 0f, 255f),
                        (byte)Mathf.Clamp(lum + 0.86f * (g - lum), 0f, 255f),
                        (byte)Mathf.Clamp(lum + 0.86f * (b - lum), 0f, 255f),
                        (byte)Mathf.Clamp(a, 0f, 255f));
                }
            texture.SetPixels32(px);
            texture.Apply(false, false);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;
            var ti = (TextureImporter)assetImporter;
            string rel = assetPath.Substring(Root.Length);
            Manifest().TryGetValue(rel, out var e);

            float pxPerUnit = 4f;
            var pivot = new Vector2(0.5f, 0.5f);
            if (rel.StartsWith("Characters/AmIbrahim/"))
            {
                pxPerUnit = CookPixelsPerUnit;
                pivot = new Vector2(0.5f, 0f);
            }
            else if (e != null && e.scale > 0 && e.designW > 0 && e.designH > 0)
            {
                pxPerUnit = e.scale;
                if (rel.StartsWith("Characters/Customers/")) pivot = new Vector2(0.5f, 8f / e.designH);     // feet at y = 322 of 330
                else pivot = new Vector2(e.pad / (e.designW + 2f * e.pad), e.pad / (e.designH + 2f * e.pad));
            }
            else if (e != null && e.pixels > 0 && !string.IsNullOrEmpty(e.viewBox))
            {
                string[] vb = e.viewBox.Split(' ');
                if (vb.Length == 4 && float.TryParse(vb[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float vw) && vw > 0)
                    pxPerUnit = e.pixels / vw;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            // Quality, not layout: the art is authored at 3 to 4 source pixels per design unit and a modern phone
            // draws the 844 x 390 design at about 3.1, so most sprites are downscaled a little on screen. Without
            // mipmaps that aliases (the plate's engraving and the background art shimmer worst), and CompressedHQ
            // puts ASTC block artefacts on top of the flat metal. Mips plus trilinear for the downscale,
            // uncompressed so nothing is added on top of the art.
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.crunchedCompression = false;
            ti.spritePixelsPerUnit = pxPerUnit / WorldPerDesignUnit;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(s);
            ti.spritePivot = pivot;
        }

        [MenuItem("Maeda/Reimport Art", priority = 20)]
        public static void ReimportArt()
        {
            _manifest = null;
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
