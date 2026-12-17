using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The handful of things the web game's customer renderer asks of a canvas, on a plain colour buffer.
    ///
    /// src/gait.ts draws a customer with fillEllipse, filled and stroked bezier paths, round-capped lines and
    /// drawImage with a source crop, all under a translate/scale/rotate transform. Unity has no such canvas, so this
    /// is that surface: the same calls, in the same order, into a buffer that becomes a Texture2D.
    ///
    /// Everything is rasterised at <see cref="Supersample"/> times the requested size and box-filtered down, because a
    /// hard-edged scanline fill next to the web's antialiased canvas is obvious at once.
    /// </summary>
    public sealed class GaitCanvas
    {
        public const int Supersample = 2;

        public readonly int Width, Height;
        readonly Color32[] _px;

        // the current transform, as the canvas has it: x' = a*x + c*y + e, y' = b*x + d*y + f
        float _a = 1f, _b, _c, _d = 1f, _e, _f;

        public GaitCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _px = new Color32[width * height];
        }

        /// <summary>Sets the transform to translate(x, y), scale(sx, sy), then rotate by radians - the order the web's
        /// canvas calls them in, applied as one matrix.</summary>
        public void SetTransform(float x, float y, float sx, float sy, float radians = 0f)
        {
            float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            _a = cos * sx; _b = sin * sx;
            _c = -sin * sy; _d = cos * sy;
            _e = x; _f = y;
        }

        public void ResetTransform() { _a = 1f; _b = 0f; _c = 0f; _d = 1f; _e = 0f; _f = 0f; }

        public void Clear()
        {
            for (int i = 0; i < _px.Length; i++) _px[i] = new Color32(0, 0, 0, 0);
        }

        Vector2 Map(float x, float y)
        {
            return new Vector2(_a * x + _c * y + _e, _b * x + _d * y + _f);
        }

        /// <summary>Fills an ellipse, as canvas's ellipse() plus fill().</summary>
        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 col)
        {
            if (rx <= 0f || ry <= 0f || col.a == 0) return;
            // bounding box in device pixels
            var p0 = Map(cx - rx, cy - ry);
            var p1 = Map(cx + rx, cy + ry);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, p1.x)) - 1);
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(p0.x, p1.x)) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, p1.y)) - 1);
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(p0.y, p1.y)) + 1);
            // the inverse transform, so a device pixel can be asked whether it is inside the ellipse
            float det = _a * _d - _b * _c;
            if (Mathf.Abs(det) < 1e-6f) return;
            float ia = _d / det, ib = -_b / det, ic = -_c / det, id = _a / det;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - _e, dy = y + 0.5f - _f;
                    float lx = ia * dx + ic * dy, ly = ib * dx + id * dy;
                    float u = (lx - cx) / rx, v = (ly - cy) / ry;
                    if (u * u + v * v <= 1f) Blend(x, y, col);
                }
            }
        }

        /// <summary>Fills a closed polygon given in local coordinates, as a flattened path plus fill().</summary>
        public void FillPolygon(IList<Vector2> local, Color32 col)
        {
            if (local == null || local.Count < 3 || col.a == 0) return;
            var pts = new Vector2[local.Count];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < local.Count; i++)
            {
                pts[i] = Map(local[i].x, local[i].y);
                minX = Mathf.Min(minX, pts[i].x); maxX = Mathf.Max(maxX, pts[i].x);
                minY = Mathf.Min(minY, pts[i].y); maxY = Mathf.Max(maxY, pts[i].y);
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX)), x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(maxX));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY)), y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(maxY));
            var xs = new List<float>(8);
            for (int y = y0; y <= y1; y++)
            {
                float sy = y + 0.5f;
                xs.Clear();
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    float ay = pts[j].y, by = pts[i].y;
                    if ((ay > sy) == (by > sy)) continue;
                    float t = (sy - ay) / (by - ay);
                    xs.Add(pts[j].x + (pts[i].x - pts[j].x) * t);
                }
                if (xs.Count < 2) continue;
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int sx0 = Mathf.Max(x0, Mathf.CeilToInt(xs[k] - 0.5f));
                    int sx1 = Mathf.Min(x1, Mathf.FloorToInt(xs[k + 1] - 0.5f));
                    for (int x = sx0; x <= sx1; x++) Blend(x, y, col);
                }
            }
        }

        /// <summary>A round-capped line, as canvas's lineTo with lineCap round.</summary>
        public void Line(Vector2 aLocal, Vector2 bLocal, float width, Color32 col)
        {
            var a = Map(aLocal.x, aLocal.y);
            var b = Map(bLocal.x, bLocal.y);
            float r = Mathf.Max(0.5f, width * 0.5f * Mathf.Abs(_a));
            float dx = b.x - a.x, dy = b.y - a.y;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.0001f) { FillEllipse(aLocal.x, aLocal.y, width * 0.5f, width * 0.5f, col); return; }
            // the capsule: two half circles plus the quad between them
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1));
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1));
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1));
            float ux = dx / len, uy = dy / len;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - a.x, py = y + 0.5f - a.y;
                    float along = px * ux + py * uy;
                    along = Mathf.Clamp(along, 0f, len);
                    float ox = px - ux * along, oy = py - uy * along;
                    if (ox * ox + oy * oy <= r * r) Blend(x, y, col);
                }
            }
        }

        /// <summary>Copies a crop of a texture into the canvas under the current transform, as drawImage does.
        /// The source is read from a readable copy of the atlas, prepared once by <see cref="Readable"/>.</summary>
        public void DrawImage(Color32[] src, int srcW, int srcH, RectInt crop, float dx, float dy, float dw, float dh)
        {
            if (src == null || crop.width <= 0 || crop.height <= 0) return;
            var p0 = Map(dx, dy);
            var p1 = Map(dx + dw, dy + dh);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, p1.x)));
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(p0.x, p1.x)));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, p1.y)));
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(p0.y, p1.y)));
            float det = _a * _d - _b * _c;
            if (Mathf.Abs(det) < 1e-6f) return;
            float ia = _d / det, ib = -_b / det, ic = -_c / det, id = _a / det;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - _e, py = y + 0.5f - _f;
                    float lx = ia * px + ic * py, ly = ib * px + id * py;
                    float u = (lx - dx) / dw, v = (ly - dy) / dh;
                    if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
                    int sx = crop.x + Mathf.Clamp((int)(u * crop.width), 0, crop.width - 1);
                    int sy = crop.y + Mathf.Clamp((int)(v * crop.height), 0, crop.height - 1);
                    var col = src[sy * srcW + sx];
                    if (col.a == 0) continue;
                    Blend(x, y, col);
                }
            }
        }

        void Blend(int x, int y, Color32 col)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            int i = y * Width + x;
            var dst = _px[i];
            if (col.a == 255) { _px[i] = col; return; }
            float a = col.a / 255f;
            float outA = a + dst.a / 255f * (1f - a);
            if (outA <= 0.0001f) { _px[i] = new Color32(0, 0, 0, 0); return; }
            float r = (col.r * a + dst.r / 255f * (dst.a / 255f) * (1f - a)) / outA;
            float g = (col.g * a + dst.g / 255f * (dst.a / 255f) * (1f - a)) / outA;
            float b = (col.b * a + dst.b / 255f * (dst.a / 255f) * (1f - a)) / outA;
            _px[i] = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f),
                (byte)Mathf.Clamp(b, 0f, 255f), (byte)Mathf.Clamp(outA * 255f, 0f, 255f));
        }

        /// <summary>Box-filters the buffer down to the size the caller asked for and uploads it.</summary>
        public Texture2D ToTexture(int outW, int outH)
        {
            var tex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            var dst = new Color32[outW * outH];
            int fx = Mathf.Max(1, Width / outW), fy = Mathf.Max(1, Height / outH);
            for (int y = 0; y < outH; y++)
            {
                for (int x = 0; x < outW; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    int n = 0;
                    for (int sy = 0; sy < fy; sy++)
                    {
                        int yy = y * fy + sy;
                        if (yy >= Height) break;
                        for (int sx = 0; sx < fx; sx++)
                        {
                            int xx = x * fx + sx;
                            if (xx >= Width) break;
                            var c = _px[yy * Width + xx];
                            float ca = c.a / 255f;
                            r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca; n++;
                        }
                    }
                    // The buffer is a canvas: row 0 is the top. A Texture2D's row 0 is the bottom, so the rows are
                    // written back the other way round. Without this the whole figure lands upside down - the body
                    // over the head - while an atlas crop looks upright, because it is flipped once on the way in
                    // and once on the way out.
                    int row = (outH - 1 - y) * outW + x;
                    if (n == 0 || a <= 0.0001f) { dst[row] = new Color32(0, 0, 0, 0); continue; }
                    dst[row] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / n * 255f));
                }
            }
            tex.SetPixels32(dst);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>A readable copy of an atlas's pixels, made once and cached by the caller, in the atlas's own
        /// order: row 0 is the top row, so a crop rectangle taken from the web's drawImage call indexes it directly.</summary>
        public static Color32[] Readable(Texture2D tex, out int w, out int h)
        {
            w = tex.width; h = tex.height;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            UnityEngine.Object.Destroy(copy);
            // GetPixels32 hands back the bottom row first; turn it round so callers can index from the top.
            var top = new Color32[px.Length];
            for (int y = 0; y < h; y++) System.Array.Copy(px, (h - 1 - y) * w, top, y * w, w);
            return top;
        }
    }
}
