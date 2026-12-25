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
        // Reimport existing art when importer policy changes, not just newly added files.
        public override uint GetVersion() => 7;
        const float WorldPerDesignUnit = 0.01f;
        /// <summary>The cook's cut-outs: source pixels per design unit at the size he has on the play screen.</summary>
        const float CookPixelsPerUnit = 2.45f;

        /// <summary>Small detailed pictures under 36 dB in ASTC 4x4 (see OnPreprocessTexture).</summary>
        static readonly HashSet<string> KeepRaw = new HashSet<string>
        {
            "Sandwich/plate_falafelAHLT.png", "Sandwich/ticket_falafelAHL.png", "Sandwich/ticket_falafelAHLT.png",
            "Sandwich/ticket_falafelAL.png", "Sandwich/ticket_falafelALT.png", "Sandwich/ticket_falafelHL.png",
            "Sandwich/ticket_falafelHLT.png", "Sandwich/ticket_falafelL.png", "Sandwich/ticket_falafelLT.png",
            "Sandwich/ticket_foulEggH.png", "Web/journey-stop-3-current.png", "Web/journey-stop-3-past.png",
            "Web/journey-stop-4-current.png", "Web/journey-stop-4-past.png", "Web/journey-stop-5-current.png",
            "Web/journey-stop-5-past.png", "Web/journey-stop-6-current.png", "Web/journey-stop-6-past.png",
        };

        /// <summary>Pictures drawn at about a third of their size or less (Logs/Review/scale.txt), see OnPreprocessTexture.</summary>
        static readonly HashSet<string> Small = new HashSet<string>
        {
            "Web/chili_art.png", "Web/tahini_art.png", "Web/kettle.png", "Web/plate.png", "Web/pot.png", "Web/friestwo.png",
            "Web/basket.png", "Web/greens.png", "Web/tomatoes.png", "Web/tea.png", "Web/bowl.png", "Fx/puff.png", "Fx/dot.png",
            "Fx/gear.png", "Special/cheese.png", "Special/aubergine.png", "Kit/check.png", "Text/recipe_badge.png", "Text/signw_plus.png",
        };
        static bool Shrunk(string rel) => Small.Contains(rel) || rel.StartsWith("UI/") || rel.StartsWith("Kit/mood_")
            || rel.StartsWith("Text/latin_");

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
            // The bread bike's rider and tray are drawn inside the same #street element as the lane, so the same
            // filter lands on them. They are drawn at about 7.9 source pixels per design unit, so 0.82 design units
            // of blur is 6.4 source pixels there.
            if (assetPath.Contains("/Web/rider") || assetPath.Contains("/Web/tray"))
            {
                Blur(texture, 6.4f);
                return;
            }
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

        /// <summary>
        /// A separable Gaussian of any sigma, for the pictures that carry the street's own blur, then the same
        /// saturate(0.86) the lane art gets.
        /// </summary>
        void Blur(Texture2D texture, float sigma)
        {
            var px = texture.GetPixels32();
            int w = texture.width, h = texture.height;
            int r = Mathf.Max(1, Mathf.CeilToInt(sigma * 3f));
            var k = new float[r * 2 + 1];
            float sum = 0f;
            for (int i = -r; i <= r; i++) { k[i + r] = Mathf.Exp(-(i * i) / (2f * sigma * sigma)); sum += k[i + r]; }
            for (int i = 0; i < k.Length; i++) k[i] /= sum;
            var a = new float[w * h * 4];
            for (int i = 0; i < px.Length; i++)
            {
                float al = px[i].a / 255f;
                a[i * 4] = px[i].r * al; a[i * 4 + 1] = px[i].g * al; a[i * 4 + 2] = px[i].b * al; a[i * 4 + 3] = al;
            }
            var t = new float[a.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float rr = 0, gg = 0, bb = 0, aa = 0;
                    for (int i = -r; i <= r; i++)
                    {
                        int sx = Mathf.Clamp(x + i, 0, w - 1);
                        int o = (y * w + sx) * 4;
                        rr += a[o] * k[i + r]; gg += a[o + 1] * k[i + r]; bb += a[o + 2] * k[i + r]; aa += a[o + 3] * k[i + r];
                    }
                    int q = (y * w + x) * 4;
                    t[q] = rr; t[q + 1] = gg; t[q + 2] = bb; t[q + 3] = aa;
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float rr = 0, gg = 0, bb = 0, aa = 0;
                    for (int i = -r; i <= r; i++)
                    {
                        int sy = Mathf.Clamp(y + i, 0, h - 1);
                        int o = (sy * w + x) * 4;
                        rr += t[o] * k[i + r]; gg += t[o + 1] * k[i + r]; bb += t[o + 2] * k[i + r]; aa += t[o + 3] * k[i + r];
                    }
                    int q = (y * w + x) * 4;
                    if (aa <= 0.0005f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    float lum = 0.2126f * rr + 0.7152f * gg + 0.0722f * bb;
                    px[y * w + x] = new Color32(
                        (byte)Mathf.Clamp((lum + 0.86f * (rr - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp((lum + 0.86f * (gg - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp((lum + 0.86f * (bb - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp(aa * 255f, 0f, 255f));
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
            // Unity compresses a picture that has mipmaps only when both its sides are powers of two, and says nothing
            // when they are not: until 0.8.0 all of this art went to the phone as raw RGBA because of that (a probe on
            // the build machine, 25 Dec 2026). Mipmaps only help a picture drawn at well under half its size. The art is
            // authored at 3 to 4 pixels per design unit and phones draw 2 to 3.3, so nearly everything is above that.
            // The ones that Shrunk names are drawn smaller; they keep their mipmaps and stay raw. The review
            // writes what it saw into Logs/Review/scale.txt, so the list can be checked
            // after new art. Side by side on a phone and a small phone the rest looks the same, a little sharper if anything.
            bool shrunk = Shrunk(rel);
            ti.mipmapEnabled = shrunk;
            ti.filterMode = shrunk ? FilterMode.Trilinear : FilterMode.Bilinear;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            // Sandwiches are drawn at about 105 design units wide on the prep counter. 512 source pixels
            // retains detail even on high-density phones and avoids keeping a 1700px RGBA texture for every recipe.
            // The original source files remain full resolution in the repository.
            ti.maxTextureSize = rel.StartsWith("Sandwich/plate_") || rel == "Web/chili_art.png" || rel == "Web/tahini_art.png" ? 512 : 4096;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.crunchedCompression = false;
            // 0.7.0 shipped every picture as raw RGBA with mips: 1.4 GB on the phone and four times the memory per
            // picture. ASTC 4x4 is a quarter of that. Measured over all the art it averages 46 dB against the
            // original, which is not visible at the size it is drawn; the few small pictures that lose the most
            // stay raw, because together they cost about a megabyte.
            var ios = ti.GetPlatformTextureSettings("iOS");
            ios.overridden = true;
            ios.maxTextureSize = ti.maxTextureSize;
            ios.format = shrunk || KeepRaw.Contains(rel) ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_4x4;
            ios.compressionQuality = 100;
            ti.SetPlatformTextureSettings(ios);
            ti.spritePixelsPerUnit = pxPerUnit / WorldPerDesignUnit;

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(s);
            ti.spritePivot = pivot;
            if (rel.StartsWith("Kit/")) ti.spriteBorder = KitBorder(Path.GetFileNameWithoutExtension(rel));
        }

        /// <summary>The nine-slice borders of the menu kit, in pixels at 4 per design unit (padding plus rounded corner).</summary>
        static Vector4 KitBorder(string name)
        {
            if (name == "sheet") return Vector4.one * 42f * 4f;
            if (name == "card" || name == "card_dim") return Vector4.one * 15f * 4f;
            float side = name.StartsWith("btn_") ? 28f : name == "title" ? 32f : name == "tab_on" || name == "tab_off" ? 16f
                : name == "bar" || name == "bar_fill" || name == "pill" ? 8f : name == "hud_fill" ? 11f : name == "chip" ? 17f : name == "ring" ? 24f : 0f;
            return new Vector4(side, 0f, side, 0f) * 4f;
        }

        [MenuItem("Maeda/Reimport Art", priority = 20)]
        public static void ReimportArt()
        {
            _manifest = null;
            AssetDatabase.ImportAsset(Root.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
