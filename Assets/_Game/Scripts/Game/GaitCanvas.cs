using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The handful of things the web game's customer renderer asks of a canvas, on a plain colour buffer.
    ///
    /// src/gait.ts draws a customer with fillEllipse, filled and stroked bezier paths, round-capped lines, linear
    /// gradients, clip paths and drawImage with a source crop, all under a saved and restored transform. Unity has no
    /// such canvas, so this is that surface: the same calls, in the same order, into a buffer that becomes a Texture2D.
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
        struct Affine
        {
            public float a, b, c, d, e, f;
            public static Affine Id { get { return new Affine { a = 1f, d = 1f }; } }
            public Vector2 Map(float x, float y) { return new Vector2(a * x + c * y + e, b * x + d * y + f); }
            /// <summary>this x m, the canvas's order: m is applied to the point first, then this.</summary>
            public Affine Mul(Affine m)
            {
                return new Affine
                {
                    a = a * m.a + c * m.b,
                    b = b * m.a + d * m.b,
                    c = a * m.c + c * m.d,
                    d = b * m.c + d * m.d,
                    e = a * m.e + c * m.f + e,
                    f = b * m.e + d * m.f + f,
                };
            }
            public bool Inverse(out Affine inv)
            {
                float det = a * d - b * c;
                if (Mathf.Abs(det) < 1e-9f) { inv = Id; return false; }
                inv = new Affine { a = d / det, b = -b / det, c = -c / det, d = a / det };
                inv.e = -(inv.a * e + inv.c * f);
                inv.f = -(inv.b * e + inv.d * f);
                return true;
            }
        }

        Affine _m = Affine.Id;
        readonly Stack<Affine> _saved = new Stack<Affine>();
        readonly Stack<int> _marks = new Stack<int>();
        /// <summary>A clip path kept as the span of each row it covers, so a pixel test is two array reads rather
        /// than a walk round a sixty-point polygon. The shapes the web clips to are convex enough for that to be exact
        /// where it matters: the torso contour and the two eyelids.</summary>
        sealed class Clip
        {
            public int[] Min, Max;
        }
        readonly List<Clip> _clips = new List<Clip>();
        // Drawing is synchronous, so transformed points and scanline crossings can be reused between shapes.
        readonly Stack<Clip> _clipPool = new Stack<Clip>();
        readonly List<float> _crossings = new List<float>(8);
        readonly List<int> _directions = new List<int>(8);
        Vector2[] _points = Array.Empty<Vector2>();

        Vector2[] Points(int count)
        {
            if (_points.Length < count) Array.Resize(ref _points, Mathf.NextPowerOfTwo(count));
            return _points;
        }

        public GaitCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _px = new Color32[width * height];
        }

        /// <summary>A linear gradient in local coordinates, as createLinearGradient plus colour stops.</summary>
        public sealed class Gradient
        {
            readonly float _x0, _y0, _dx, _dy, _len;
            readonly Color32[] _stops;
            public Gradient(float x0, float y0, float x1, float y1, params Color32[] stops)
            {
                _x0 = x0; _y0 = y0; _dx = x1 - x0; _dy = y1 - y0;
                _len = _dx * _dx + _dy * _dy;
                _stops = stops;
            }
            public Color32 At(float x, float y)
            {
                float t = _len <= 1e-6f ? 0f : ((x - _x0) * _dx + (y - _y0) * _dy) / _len;
                t = Mathf.Clamp01(t);
                if (_stops.Length == 1) return _stops[0];
                float f = t * (_stops.Length - 1);
                int i = Mathf.Min((int)f, _stops.Length - 2);
                float u = f - i;
                var p = _stops[i];
                var q = _stops[i + 1];
                return new Color32(
                    (byte)Mathf.Clamp(p.r + (q.r - p.r) * u, 0f, 255f),
                    (byte)Mathf.Clamp(p.g + (q.g - p.g) * u, 0f, 255f),
                    (byte)Mathf.Clamp(p.b + (q.b - p.b) * u, 0f, 255f),
                    (byte)Mathf.Clamp(p.a + (q.a - p.a) * u, 0f, 255f));
            }
        }

        public void SetMatrix(float a, float b, float c, float d, float e, float f)
        {
            _m = new Affine { a = a, b = b, c = c, d = d, e = e, f = f };
        }

        /// <summary>Sets the transform to translate(x, y), scale(sx, sy), then rotate by radians - the order the web's
        /// canvas calls them in, applied as one matrix.</summary>
        public void SetTransform(float x, float y, float sx, float sy, float radians = 0f)
        {
            float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            _m = new Affine { a = cos * sx, b = sin * sx, c = -sin * sy, d = cos * sy, e = x, f = y };
        }

        public void ResetTransform() { _m = Affine.Id; }

        public void Translate(float x, float y) { _m = _m.Mul(new Affine { a = 1f, d = 1f, e = x, f = y }); }
        public void Scale(float sx, float sy) { _m = _m.Mul(new Affine { a = sx, d = sy }); }
        public void Rotate(float radians)
        {
            float cos = Mathf.Cos(radians), sin = Mathf.Sin(radians);
            _m = _m.Mul(new Affine { a = cos, b = sin, c = -sin, d = cos });
        }
        public void Transform(float a, float b, float c, float d, float e, float f)
        {
            _m = _m.Mul(new Affine { a = a, b = b, c = c, d = d, e = e, f = f });
        }

        public void Save()
        {
            _saved.Push(_m);
            _marks.Push(_clips.Count);
        }

        public void Restore()
        {
            if (_saved.Count > 0) _m = _saved.Pop();
            if (_marks.Count > 0)
            {
                int n = _marks.Pop();
                if (_clips.Count > n)
                {
                    for (int i = n; i < _clips.Count; i++) _clipPool.Push(_clips[i]);
                    _clips.RemoveRange(n, _clips.Count - n);
                }
            }
        }

        /// <summary>Clips everything after this to a closed polygon given in local coordinates.</summary>
        public void ClipPolygon(IList<Vector2> local)
        {
            if (local == null || local.Count < 3) return;
            int count = local.Count;
            var pts = Points(count);
            for (int i = 0; i < count; i++) pts[i] = _m.Map(local[i].x, local[i].y);
            var clip = _clipPool.Count > 0 ? _clipPool.Pop() : new Clip { Min = new int[Height], Max = new int[Height] };
            var xs = _crossings;
            for (int y = 0; y < Height; y++)
            {
                float sy = y + 0.5f;
                xs.Clear();
                for (int i = 0, j = count - 1; i < count; j = i++)
                {
                    float ay = pts[j].y, by = pts[i].y;
                    if ((ay > sy) == (by > sy)) continue;
                    float t = (sy - ay) / (by - ay);
                    xs.Add(pts[j].x + (pts[i].x - pts[j].x) * t);
                }
                if (xs.Count < 2) { clip.Min[y] = 1; clip.Max[y] = 0; continue; }
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < xs.Count; k++) { lo = Mathf.Min(lo, xs[k]); hi = Mathf.Max(hi, xs[k]); }
                clip.Min[y] = Mathf.CeilToInt(lo - 0.5f);
                clip.Max[y] = Mathf.FloorToInt(hi - 0.5f);
            }
            _clips.Add(clip);
        }

        public void Clear()
        {
            Array.Clear(_px, 0, _px.Length);
        }

        bool InClip(int x, int y)
        {
            for (int c = 0; c < _clips.Count; c++)
            {
                var clip = _clips[c];
                if (x < clip.Min[y] || x > clip.Max[y]) return false;
            }
            return true;
        }

        /// <summary>Fills an ellipse, as canvas's ellipse() plus fill().</summary>
        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 col)
        {
            if (rx <= 0f || ry <= 0f || col.a == 0) return;
            var p0 = _m.Map(cx - rx, cy - ry);
            var p1 = _m.Map(cx + rx, cy + ry);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, p1.x)) - 1);
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(p0.x, p1.x)) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, p1.y)) - 1);
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(p0.y, p1.y)) + 1);
            Affine inv;
            if (!_m.Inverse(out inv)) return;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var l = inv.Map(x + 0.5f, y + 0.5f);
                    float u = (l.x - cx) / rx, v = (l.y - cy) / ry;
                    if (u * u + v * v <= 1f) Blend(x, y, col);
                }
            }
        }

        /// <summary>Fills a closed polygon given in local coordinates, as a flattened path plus fill().</summary>
        public void FillPolygon(IList<Vector2> local, Color32 col)
        {
            FillPolygon(local, col, null);
        }

        /// <summary>Fills a closed polygon with a linear gradient, as a flattened path plus a gradient fillStyle.</summary>
        public void FillPolygon(IList<Vector2> local, Gradient paint)
        {
            if (paint == null) return;
            FillPolygon(local, new Color32(0, 0, 0, 0), paint);
        }

        void FillPolygon(IList<Vector2> local, Color32 col, Gradient paint)
        {
            if (local == null || local.Count < 3) return;
            int count = local.Count;
            var pts = Points(count);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < local.Count; i++)
            {
                pts[i] = _m.Map(local[i].x, local[i].y);
                minX = Mathf.Min(minX, pts[i].x); maxX = Mathf.Max(maxX, pts[i].x);
                minY = Mathf.Min(minY, pts[i].y); maxY = Mathf.Max(maxY, pts[i].y);
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX)), x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(maxX));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY)), y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(maxY));
            Affine inv;
            bool invertible = _m.Inverse(out inv);
            var xs = _crossings;
            var dirs = _directions;
            for (int y = y0; y <= y1; y++)
            {
                float sy = y + 0.5f;
                xs.Clear();
                dirs.Clear();
                for (int i = 0, j = count - 1; i < count; j = i++)
                {
                    float ay = pts[j].y, by = pts[i].y;
                    if ((ay > sy) == (by > sy)) continue;
                    float t = (sy - ay) / (by - ay);
                    xs.Add(pts[j].x + (pts[i].x - pts[j].x) * t);
                    dirs.Add(by > ay ? 1 : -1);
                }
                if (xs.Count < 2) continue;
                // canvas fills with the nonzero rule, so a shape that doubles back over itself stays filled; sorting
                // crossings and pairing them off (the even-odd rule) turned the torso crease inside out
                for (int a = 1; a < xs.Count; a++)
                {
                    float xv = xs[a];
                    int dv = dirs[a];
                    int b = a - 1;
                    while (b >= 0 && xs[b] > xv) { xs[b + 1] = xs[b]; dirs[b + 1] = dirs[b]; b--; }
                    xs[b + 1] = xv;
                    dirs[b + 1] = dv;
                }
                int winding = 0;
                for (int k = 0; k + 1 < xs.Count; k++)
                {
                    winding += dirs[k];
                    if (winding == 0) continue;
                    int sx0 = Mathf.Max(x0, Mathf.CeilToInt(xs[k] - 0.5f));
                    int sx1 = Mathf.Min(x1, Mathf.FloorToInt(xs[k + 1] - 0.5f));
                    for (int x = sx0; x <= sx1; x++)
                    {
                        if (paint == null) { Blend(x, y, col); continue; }
                        if (!invertible) continue;
                        var l = inv.Map(x + 0.5f, y + 0.5f);
                        Blend(x, y, paint.At(l.x, l.y));
                    }
                }
            }
        }

        /// <summary>Strokes a polyline given in local coordinates with round joins, as a flattened path plus stroke().</summary>
        public void StrokePolyline(IList<Vector2> local, float width, Color32 col, bool closed = false)
        {
            if (local == null || local.Count < 2 || col.a == 0) return;
            for (int i = 0; i + 1 < local.Count; i++) Line(local[i], local[i + 1], width, col);
            if (closed) Line(local[local.Count - 1], local[0], width, col);
        }

        /// <summary>A round-capped line, as canvas's lineTo with lineCap round.</summary>
        public void Line(Vector2 aLocal, Vector2 bLocal, float width, Color32 col)
        {
            var a = _m.Map(aLocal.x, aLocal.y);
            var b = _m.Map(bLocal.x, bLocal.y);
            float r = Mathf.Max(0.5f, width * 0.5f * Mathf.Abs(_m.a));
            float dx = b.x - a.x, dy = b.y - a.y;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.0001f) { FillEllipse(aLocal.x, aLocal.y, width * 0.5f, width * 0.5f, col); return; }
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
                    float along = Mathf.Clamp(px * ux + py * uy, 0f, len);
                    float ox = px - ux * along, oy = py - uy * along;
                    if (ox * ox + oy * oy <= r * r) Blend(x, y, col);
                }
            }
        }

        /// <summary>Copies a crop of a texture into the canvas under the current transform, as drawImage does.
        /// The source is read from a readable copy of the atlas, prepared once by <see cref="Readable"/>, whose row 0
        /// is the atlas's top row.</summary>
        public void DrawImage(Color32[] src, int srcW, int srcH, RectInt crop, float dx, float dy, float dw, float dh)
        {
            if (src == null || crop.width <= 0 || crop.height <= 0) return;
            var p0 = _m.Map(dx, dy);
            var p1 = _m.Map(dx + dw, dy + dh);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, p1.x)));
            int x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(p0.x, p1.x)));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, p1.y)));
            int y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(p0.y, p1.y)));
            Affine inv;
            if (!_m.Inverse(out inv)) return;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var l = inv.Map(x + 0.5f, y + 0.5f);
                    float u = (l.x - dx) / dw, v = (l.y - dy) / dh;
                    if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
                    // bilinear, as drawImage resamples: nearest neighbour picked transparent pixels along the chin and
                    // let the dark collar outline show through the edge as a jagged line
                    float fx = crop.x + u * crop.width - 0.5f, fy = crop.y + v * crop.height - 0.5f;
                    int x0s = Mathf.FloorToInt(fx), y0s = Mathf.FloorToInt(fy);
                    float tx = fx - x0s, ty = fy - y0s;
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        int sx = Mathf.Clamp(x0s + (k & 1), 0, srcW - 1);
                        int sy = Mathf.Clamp(y0s + (k >> 1), 0, srcH - 1);
                        var c4 = src[sy * srcW + sx];
                        float wgt = ((k & 1) == 0 ? 1f - tx : tx) * ((k >> 1) == 0 ? 1f - ty : ty);
                        float ca = c4.a / 255f;
                        // premultiplied, or the fully transparent pixels of the crop drag black into the edge
                        r += c4.r * ca * wgt; g += c4.g * ca * wgt; b += c4.b * ca * wgt; a += ca * wgt;
                    }
                    if (a <= 0.002f) continue;
                    Blend(x, y, new Color32((byte)Mathf.Clamp(r / a, 0f, 255f), (byte)Mathf.Clamp(g / a, 0f, 255f),
                        (byte)Mathf.Clamp(b / a, 0f, 255f), (byte)Mathf.Clamp(a * 255f, 0f, 255f)));
                }
            }
        }

        void Blend(int x, int y, Color32 col)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            if (_clips.Count > 0 && !InClip(x, y)) return;
            int i = y * Width + x;
            var dst = _px[i];
            if (col.a == 255) { _px[i] = col; return; }
            float a = col.a / 255f;
            float da = dst.a / 255f;
            float outA = a + da * (1f - a);
            if (outA <= 0.0001f) { _px[i] = new Color32(0, 0, 0, 0); return; }
            // Both terms are in 0..255. Dividing the destination by 255 as well made every translucent fill come out
            // multiplied by its own alpha: the torso's shadow crease, painted at 22 percent, landed almost black.
            float r = (col.r * a + dst.r * da * (1f - a)) / outA;
            float g = (col.g * a + dst.g * da * (1f - a)) / outA;
            float b = (col.b * a + dst.b * da * (1f - a)) / outA;
            _px[i] = new Color32((byte)Mathf.Clamp(r, 0f, 255f), (byte)Mathf.Clamp(g, 0f, 255f),
                (byte)Mathf.Clamp(b, 0f, 255f), (byte)Mathf.Clamp(outA * 255f, 0f, 255f));
        }

        /// <summary>Box-filters the buffer down to the size the caller asked for and uploads it.</summary>
        Color32[] _output;

        public Texture2D ToTexture(int outW, int outH, Texture2D into = null)
        {
            // a customer repaints many times a second, so the texture it already owns is refilled rather than a new one
            // allocated every paint
            var tex = into != null && into.width == outW && into.height == outH
                ? into : new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            if (_output == null || _output.Length != outW * outH) _output = new Color32[outW * outH];
            var dst = _output;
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
            for (int y = 0; y < h; y++) Array.Copy(px, (h - 1 - y) * w, top, y * w, w);
            return top;
        }
    }
}
