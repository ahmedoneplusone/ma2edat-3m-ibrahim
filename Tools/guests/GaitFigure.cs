using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// One customer, composed the way the web game composes it.
    ///
    /// Source of truth: src/gait.ts on balance/skip-cost. The web has no customer pictures: it draws a waist-up
    /// figure into a 110 x 112 space from the five atlases and the tables in <see cref="GaitData"/>, then animates it
    /// on four clocks. This is that drawing, call for call, through <see cref="GaitCanvas"/>: the same transform stack,
    /// the same contour, the same gradients, the same clip paths, in the same order.
    ///
    /// What is here: the torso with the web's cloth gradient and outline, the neckline and scarf details, the head with
    /// the eyes, the blink, the mouth and the turn and reaction frames, the two relaxed sleeves, and the reaction
    /// sparkle.
    /// The game supplies stride, yaw, eating and reaction clocks. Grip targets follow the rotated mouth.
    /// </summary>
    public static class GaitFigure
    {
        public const int W = 110, H = 112;      // the web's drawing space
        const int S = GaitCanvas.Supersample;
        static int _paintCount;
        // Device pixels per design unit before the supersample. The web's canvas is 330 wide because it is drawn at
        // 3x, but a customer is only about 260 device pixels wide on the phone, so 2.4 keeps the sharpness where it
        // is seen and throws away a third of the pixels that would never be displayed.
        public const float Px = 2.4f;
        public static int OutW { get { return Mathf.RoundToInt(W * Px); } }
        public static int OutH { get { return Mathf.RoundToInt(H * Px); } }
        static GaitCanvas _canvas;
        const float Chin = 42f, HeadH = 41f;
        const float Pi = Mathf.PI;

        static Color32[] _front, _turn, _joy, _anger, _profiles;
        static int _frontW, _frontH, _turnW, _turnH, _profW, _profH;

        static readonly Color32 Ink = Hex("#462133");

        static Color32 Hex(string hex)
        {
            byte a = hex.Length >= 9 ? (byte)System.Convert.ToInt32(hex.Substring(7, 2), 16) : (byte)255;
            return new Color32(
                (byte)System.Convert.ToInt32(hex.Substring(1, 2), 16),
                (byte)System.Convert.ToInt32(hex.Substring(3, 2), 16),
                (byte)System.Convert.ToInt32(hex.Substring(5, 2), 16), a);
        }

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        static float Clamp01(float x) { return Mathf.Clamp01(x); }
        static float Ramp(float a, float b, float t) { float f = Clamp01((t - a) / (b - a)); return f * f * (3f - 2f * f); }
        static float Pulse(float t, float a, float b, float c, float d) { return Ramp(a, b, t) * (1f - Ramp(c, d, t)); }

        static bool Long(int id) { return id == 0 || id == 1 || id == 3 || id == 5 || id == 6 || id == 7 || id == 9 || id == 10 || id == 13; }
        static bool Wide(int id) { return id == 2 || id == 3 || id == 7 || id == 11 || id == 12; }
        static float Breadth(int id) { return Wide(id) ? 16f : (id == 1 || id == 4 || id == 5 || id == 10) ? 12f : 14f; }

        // Atlases are read back from the GPU on the main thread. Warm them after the home screen appears, one per
        // frame, so the first customer does not incur the entire readback during an active shift.
        static readonly bool[] Loaded = new bool[5];
        static void LoadOne(int index)
        {
            if (Loaded[index]) return;
            switch (index)
            {
                case 0: _front = Load("Web/front", out _frontW, out _frontH); break;
                case 1: _turn = Load("Web/turn", out _turnW, out _turnH); break;
                case 2: _joy = Load("Web/satisfied", out _, out _); break;
                case 3: _anger = Load("Web/annoyed", out _, out _); break;
                case 4: _profiles = Load("Web/profiles", out _profW, out _profH); break;
            }
            Loaded[index] = true;
        }

        internal static bool Warmed
        {
            get { for (int i = 0; i < Loaded.Length; i++) if (!Loaded[i]) return false; return true; }
        }

        internal static bool WarmupPending { get; private set; } = true;

        public static IEnumerator WarmUp()
        {
            // Let Unity present the home screen before doing any of the synchronous texture readbacks.
            yield return null;
            for (int i = 0; i < Loaded.Length; i++)
            {
                try { LoadOne(i); }
                catch (System.Exception error) { Debug.LogException(error); break; }
                yield return null;
            }
            // A failed readback must not leave the shift permanently waiting for customers.
            WarmupPending = false;
        }

        static void Load()
        {
            // A player can enter a level before warmup finishes; complete the remaining atlases before drawing.
            for (int i = 0; i < Loaded.Length; i++) LoadOne(i);
        }

        static Color32[] Load(string path, out int w, out int h)
        {
            // The art importer brings these in as sprites, so the texture is the sprite's texture, not the main asset:
            // Resources.Load<Texture2D> comes back null on a sprite-imported PNG, which is why the first frame still
            // showed the old sprites.
            var sprite = Game.Load(path);
            var tex = sprite != null ? sprite.texture : Resources.Load<Texture2D>("Art/" + path);
            if (tex == null)
            {
                Debug.LogWarning("[Maeda] gait: no atlas at Art/" + path);
                w = 0; h = 0;
                return null;
            }
            return GaitCanvas.Readable(tex, out w, out h);
        }

        /// <summary>
        /// Draws one customer and returns it as a texture of the web's own 110 x 112 space.
        /// <paramref name="clock"/> drives the idle sway and the blink; the rest are the web's pose inputs.
        /// </summary>
        public static Texture2D Render(int id, float clock, float gaze = 0f, float yaw = 0f, float distance = 0f,
            float step = 0f, float effort = 0f, float speech = -1f, float eat = 0f, float reactionIn = 0f, bool angry = false,
            Texture2D into = null, Item meal = null, float breath = 0f)
        {
            Load();
            if (_front == null) return null;
            id = Mathf.Clamp(id, 0, GaitData.Rects.Length - 1);

            // The web's canvas is 110 x 112 design units at 3x, so 330 x 336 device pixels, and the supersample
            // multiplies that again. Every coordinate below is then in the web's own design units.
            int cw = Mathf.RoundToInt(W * Px * S), chh = Mathf.RoundToInt(H * Px * S);
            if (_canvas == null || _canvas.Width != cw || _canvas.Height != chh) _canvas = new GaitCanvas(cw, chh);
            var cv = _canvas;
            cv.Clear();
            cv.SetMatrix(Px * S, 0f, 0f, Px * S, 0f, 0f);
            cv.Translate(55f, 6f - distance * 3f);

            float side = Mathf.Abs(yaw), face = 1f - side, dir = Mathf.Sign(yaw) == 0f ? 1f : Mathf.Sign(yaw);
            float z = Lerp(1.52f, 1.58f, distance);
            cv.Scale(z, z);

            // the web's eat clock, for the head lift and the chew
            float t = eat;
            bool reaching = meal != null && t > 0 && t < 2.06f;
            bool singleEgg = reaching && meal.kind == Kind.Dish && meal.dish == DishKind.Eggs && meal.eggs == 1;
            if (singleEgg && t > 1.08f) t = 1.08f;
            float one = Pulse(t, 0.32f, 0.65f, 0.75f, 1.05f), two = Pulse(t, 1.1f, 1.41f, 1.51f, 1.84f);
            float lift = one + two;
            float mouthOpen = Pulse(t, 0.43f, 0.6f, 0.64f, 0.74f) + Pulse(t, 1.2f, 1.36f, 1.4f, 1.5f);
            float chew = (Pulse(t, 0.74f, 0.8f, 1.08f, 1.23f) + Pulse(t, 1.51f, 1.58f, 1.87f, 2.04f))
                         * (0.5f + 0.5f * Mathf.Cos(t * 34f));
            float reaction = Pulse(reactionIn, 0f, 0.16f, 0.7f, 0.91f);

            // the web's bob and tilt, and the head's place over the shoulders
            // The breathing bob is a pure vertical translate, so the caller can leave it out of the drawing and move
            // the sprite instead: an idle customer then never needs a repaint and still breathes at the frame rate.
            float bob = effort * (0.72f * Mathf.Cos(step * 4f * Pi - 0.42f) + 0.23f * Mathf.Sin(step * 2f * Pi))
                        + (0.45f * Mathf.Sin(clock * 3f) * face - breath)
                        - (angry ? -1.2f : 2f) * reaction;
            float watch = (id == 10 || id == 12) && !angry && side < 0.01f && speech > 1.3f
                ? Pulse(speech % 5f, 1.5f, 1.96f, 2.62f, 3.1f) : 0f;
            float headY = watch * 1.6f + bob + lift * 1.2f + chew * 0.7f + reaction * Mathf.Sin(reactionIn * 17f);
            float headX = gaze * 0.68f + yaw * 1.4f + reaction * (angry ? Mathf.Sin(reactionIn * 21f) * 1.15f : 0f);
            float tilt = gaze * 0.043f - watch * 0.12f + effort * 0.04f * Mathf.Sin(step * 2f * Pi)
                         + face * (0.033f * Mathf.Sin(clock * 2.3f) + reaction * (angry ? 0.1f : -0.13f) + lift * 0.045f);

            float lean = yaw * 2.3f + Mathf.Sin(step * 2f * Pi - 0.45f) * effort * 0.55f;

            // the web's order for a resting customer: the near sleeve, the torso, the outer edge of the near sleeve
            // again through a clip, the far sleeve, then the head on top of everything
            float projection = Mathf.Cos(side * Pi / 2f);
            float breadth = Breadth(id);
            // Where a paint's milliseconds actually go: the body paths, the head, or the texture upload. Logged
            // every sixtieth paint so the compositor work is aimed at the part that costs.
            var bodyWatch = System.Diagnostics.Stopwatch.StartNew();
            Sleeve(cv, id, dir, dir, side, step, effort, bob, clock, lean, reaching);
            Torso(cv, id, dir, side, lean, bob, z);
            float seamX = Lerp(breadth + 7f, breadth - 6f, Ramp(0.64f, 1f, projection));
            cv.Save();
            cv.ClipPolygon(new List<Vector2>
            {
                new Vector2(dir * seamX, 34f), new Vector2(dir * (seamX + 30f), 34f),
                new Vector2(dir * (seamX + 30f), 79f), new Vector2(dir * seamX, 79f),
            });
            Sleeve(cv, id, dir, dir, side, step, effort, bob, clock, lean, reaching);
            cv.Restore();
            Sleeve(cv, id, -dir, dir, side, step, effort, bob, clock, lean, reaching);
            bodyWatch.Stop();
            var headWatch = System.Diagnostics.Stopwatch.StartNew();
            Head(cv, id, clock, gaze, side, dir, headX, headY, tilt, reaction, angry, speech, mouthOpen, chew, lift, watch);

            if (reaching) Serve(cv, id, meal, eat, headX, headY, tilt, bob, one, two);

            // the sparkle over a happy customer, the cross over an angry one
            if (reaction > 0.12f)
            {
                cv.Save();
                cv.Translate(20f, -4f * reaction + 11f);
                cv.Scale(reaction, reaction);
                if (angry) Path(cv, "M-7 -1L-2 -2L-1 -7L1 -7L2 -2L7 -1L7 1L2 2L1 7H-1L-2 2L-7 1Z", Hex("#ff390a"), new Color32(255, 255, 255, 255), 1f);
                else Path(cv, "M0 6C-16 -4 -3 -11 0 -4C4 -11 15 -3 0 6Z", Hex("#ff3764"), new Color32(255, 255, 255, 255), 0.9f);
                cv.Restore();
            }

            headWatch.Stop();
            var upWatch = System.Diagnostics.Stopwatch.StartNew();
            var tex = cv.ToTexture(OutW, OutH, into);
            upWatch.Stop();
            _paintCount++;
            if (_paintCount % 60 == 0)
                Debug.Log("[Maeda] paint split: body " + (bodyWatch.Elapsed.TotalMilliseconds + headWatch.Elapsed.TotalMilliseconds).ToString("0.0")
                    + " ms of which head/serve " + headWatch.Elapsed.TotalMilliseconds.ToString("0.0")
                    + ", texture " + upWatch.Elapsed.TotalMilliseconds.ToString("0.0") + " ms");
            return tex;
        }

        /// <summary>The web's torso(): the contour, the cloth gradient, the ink outline, and the neckline details.</summary>
        // ---------------------------------------------------------------- the parts, for GaitRig

        public enum Part { BackArm, Torso, FrontArm, Head, Joy, Anger, Lids, Mouth }

        /// <summary>Pixels per box unit of a part: sharper than the old whole figure, because it is drawn once.</summary>
        public const float PartPx = 4f;
        const float PartZ = 1.52f, PartDown = 32f;
        const float Waist = 77f, PartWaist = 88f;     // a jump must not show where the shirt ends
        static float _waist = Waist;
        static GaitCanvas _partCanvas;

        /// <summary>A part's joint, in the 110 by 112 box: the shoulder, the hip or the neck it turns about.</summary>
        public static Vector2 Joint(int id, Part part, int view)
        {
            float side = view * .5f, projection = Mathf.Cos(side * Pi / 2f), breadth = Breadth(id), lean = side * 2.3f;
            switch (part)
            {
                case Part.BackArm: return Box(lean + breadth * projection - 3f * side, 47f);
                case Part.FrontArm: return Box(lean - breadth * projection - 2f * side, 47f);
                case Part.Torso: return Box(lean, 70f);
                case Part.Mouth:
                {
                    var f = GaitData.Faces[id];
                    return Box((f[4] - f[0] - f[2] / 2f) * HeadH / f[3], Chin - (f[1] + f[3] - f[5]) / (float)f[3] * HeadH);
                }
                default: return Box(side * 1.4f, Chin);
            }
        }

        static Vector2 Box(float x, float y) => new Vector2(55f + x * PartZ, 6f + y * PartZ);

        /// <summary>
        /// Draws one part at rest, cropped to its ink. <paramref name="corner"/> is where the crop's top left corner sits
        /// in the box. View 0 faces us, 1 is half turned, 2 is from the side.
        /// </summary>
        public static Texture2D RenderPart(int id, Part part, int view, out Vector2 corner)
        {
            corner = Vector2.zero;
            Load();
            if (_front == null) return null;
            id = Mathf.Clamp(id, 0, GaitData.Rects.Length - 1);
            int cw = Mathf.RoundToInt(W * PartPx * S), ch = Mathf.RoundToInt(H * PartPx * S);
            if (_partCanvas == null) _partCanvas = new GaitCanvas(cw, ch);
            var cv = _partCanvas;
            cv.Clear();
            cv.SetMatrix(PartPx * S, 0f, 0f, PartPx * S, 0f, 0f);
            bool body = part == Part.BackArm || part == Part.Torso || part == Part.FrontArm;
            float down = body ? PartDown : 0f, side = view * .5f, lean = side * 2.3f;
            cv.Translate(55f, 6f - down);
            cv.Scale(PartZ, PartZ);
            switch (part)
            {
                case Part.BackArm: ArmPart(cv, id, 1f, side, lean); break;
                case Part.FrontArm: ArmPart(cv, id, -1f, side, lean); break;
                case Part.Torso: _waist = PartWaist; Torso(cv, id, 1f, side, lean, 0f, PartZ); _waist = Waist; break;
                default: HeadPart(cv, id, part, view); break;
            }
            int ow = Mathf.RoundToInt(W * PartPx), oh = Mathf.RoundToInt(H * PartPx);
            var whole = cv.ToTexture(ow, oh);
            var px = whole.GetPixels32();
            Kill(whole);
            int x0 = ow, x1 = -1, y0 = oh, y1 = -1;
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                    if (px[y * ow + x].a > 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return null;
            // a clear edge all round, or the picture is cut hard where it touches the texture's end
            x0 = Mathf.Max(0, x0 - 1); y0 = Mathf.Max(0, y0 - 1); x1 = Mathf.Min(ow - 1, x1 + 1); y1 = Mathf.Min(oh - 1, y1 + 1);
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var cut = new Color32[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(px, (y0 + y) * ow + x0, cut, y * w, w);
            Bleed(cut, w, h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(cut);
            tex.Apply(false, false);
            corner = new Vector2(x0 / PartPx, (oh - 1 - y1) / PartPx + down);
            return tex;
        }

        static void Kill(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        /// <summary>Clear pixels beside the ink take its colour, so a turned part does not get a dark rim.</summary>
        static void Bleed(Color32[] px, int w, int h)
        {
            var src = (Color32[])px.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                            var c = src[yy * w + xx];
                            if (c.a == 0) continue;
                            r += c.r; g += c.g; b += c.b; n++;
                        }
                    if (n > 0) px[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                }
        }

        /// <summary>An arm that can be raised: round at the shoulder, and with a hand on every sleeve length.</summary>
        static void ArmPart(GaitCanvas cv, int id, float s, float side, float lean)
        {
            float projection = Mathf.Cos(side * Pi / 2f), breadth = Breadth(id), shoulder = breadth * projection;
            bool near = s < 0f, sleeve = Long(id);
            float x = shoulder + (near ? 2f : -3f) * side;
            float elbow = Lerp(near ? 3f : -4f, breadth + 3.4f, projection), wrist = Lerp(near ? 1f : -4f, breadth + 3f, projection);
            var shirt = Hex(GaitData.Shirt[id]); var shade = Hex(GaitData.Seam[id]); var skin = Hex(GaitData.Skin[id]);
            var skinShade = Color32.Lerp(skin, Hex("#8a3a1c"), .38f);
            var mid = Color32.Lerp(shade, shirt, .45f);
            Vector2 a = new Vector2(x, 47f), b = new Vector2(elbow, 57f), c = new Vector2(wrist, sleeve ? 70f : 71f);
            cv.Save();
            cv.Translate(lean, 0f);
            cv.Scale(s, 1f);
            void Limb(Vector2 from, Vector2 to, float width, Color32 col)
            {
                cv.Line(from, to, width, col);
                cv.FillEllipse(from.x, from.y, width / 2f, width / 2f, col);
                cv.FillEllipse(to.x, to.y, width / 2f, width / 2f, col);
            }
            // an open hand: palm, three fingers and a thumb, inked all round
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? .75f : 0f;
                var ink = pass == 0 ? Ink : skin;
                for (int k = -1; k <= 1; k++) Limb(new Vector2(c.x + k * 2.7f, 77f), new Vector2(c.x + k * 3.3f, 81f - Mathf.Abs(k) * .9f), 2.9f + g * 2f, ink);
                Limb(new Vector2(c.x - 3f, 75.5f), new Vector2(c.x - 6f, 76.8f), 2.7f + g * 2f, ink);
                cv.FillEllipse(c.x, 75.6f, 4.3f + g, 4f + g, ink);
            }
            for (int k = -1; k <= 1; k += 2) cv.Line(new Vector2(c.x + k * 1.4f, 78.4f), new Vector2(c.x + k * 1.6f, 80.6f), .5f, skinShade);
            // one soft shadow down the outer side, no rings
            void Cloth(Vector2 from, Vector2 to, float width, Color32 dark, Color32 light)
            {
                Limb(from, to, width, dark);
                Vector2 toLight = new Vector2(-width * .085f, 0f);
                Limb(from + toLight, to + toLight, width * .83f, light);
            }
            if (!sleeve) { Limb(b, c, 8f, Ink); Cloth(b, c, 6.7f, skinShade, skin); cv.FillEllipse(c.x, 74.8f, 3.4f, 3f, skin); }
            Limb(a, b, 11.8f, Ink);
            if (sleeve) Limb(b, c, 10.4f, Ink);
            Cloth(a, b, 10.5f, mid, shirt);
            if (sleeve) Cloth(b, c, 9.1f, mid, shirt);
            Vector2 end = sleeve ? c : b;
            // the cuff's edge
            float half = sleeve ? 3.7f : 4.2f, ey = end.y + (sleeve ? 2.6f : 3.4f);
            cv.Line(new Vector2(end.x - half, ey - .6f), new Vector2(end.x + half, ey - .6f), .55f, shade);
            cv.Restore();
        }

        static void HeadPart(GaitCanvas cv, int id, Part part, int view)
        {
            var f = GaitData.Faces[id];
            int sx = f[0], sy = f[1], sw = f[2], sh = f[3];
            float headW = HeadH * sw / sh, ratio = _frontW / 840f;
            cv.Translate(view * .5f * 1.4f, Chin);
            if (part == Part.Head && view > 0)
            {
                var r = view == 2 ? GaitData.Rects[id] : GaitData.Turns[id];
                float w = HeadH * r[2] / r[3];
                cv.DrawImage(view == 2 ? _profiles : _turn, view == 2 ? _profW : _turnW, view == 2 ? _profH : _turnH,
                    new RectInt(r[0], r[1], r[2], r[3]), -w * .48f, -HeadH, w, HeadH);
                return;
            }
            if (part == Part.Lids)
            {
                var e = GaitData.Eyes[id];
                for (int eye = 0; eye < 2; eye++)
                {
                    cv.Save();
                    cv.Translate((e[eye] * ratio - sx - sw / 2f) * HeadH / sh, (e[2] * ratio - sy - sh) * HeadH / sh);
                    cv.Scale(e[3] * ratio * HeadH / sh, e[4] * ratio * HeadH / sh);
                    cv.FillEllipse(0f, 0f, 1.04f, 1.02f, Hex(GaitData.Skin[id]));
                    var lash = new List<Vector2>();
                    Quad(lash, -1f, -0.07f, 0f, 0.62f, 1f, -0.07f);
                    cv.StrokePolyline(lash, 0.2f, Hex("#59281b"));
                    cv.Restore();
                }
                return;
            }
            if (part == Part.Mouth)
            {
                cv.Translate((f[4] - sx - sw / 2f) * headW / sw, -(sy + sh - f[5]) / (float)sh * HeadH);
                OpenMouth(cv);
                return;
            }
            cv.DrawImage(part == Part.Joy ? _joy : part == Part.Anger ? _anger : _front, _frontW, _frontH,
                new RectInt(sx, sy, sw, sh), -headW / 2f, -HeadH, headW, HeadH);
        }

        static void OpenMouth(GaitCanvas cv)
        {
            var lip = new List<Vector2>();
            Quad(lip, -5.4f, -1f, 0f, 1f, 5.4f, -1f);
            Cubic(lip, 5.4f, -1f, 4f, 6f, -4f, 6f, -5.4f, -1f);
            cv.FillPolygon(lip, Hex("#57131a"));
            cv.StrokePolyline(lip, 0.46f, Hex("#84311e"), true);
            var teeth = new List<Vector2>();
            Quad(teeth, -4.8f, -0.65f, 0f, 0.95f, 4.8f, -0.65f);
            Quad(teeth, 4.8f, -0.65f, 3f, 1.9f, 0f, 1.55f);
            Quad(teeth, 0f, 1.55f, -3f, 1.9f, -4.8f, -0.65f);
            cv.FillPolygon(teeth, Hex("#fff9db"));
            var tongue = new List<Vector2>();
            Quad(tongue, -2.85f, 3.05f, 0f, 1.5f, 2.85f, 3.05f);
            Quad(tongue, 2.85f, 3.05f, 0f, 5f, -2.85f, 3.05f);
            cv.FillPolygon(tongue, Hex("#ff7975"));
        }

        static void Torso(GaitCanvas cv, int id, float dir, float side, float lean, float bob, float z)
        {
            float projection = Mathf.Cos(side * Pi / 2f);
            float chest = Lerp(Wide(id) ? 13f : 10f, Breadth(id), projection);
            float waist = Wide(id) ? 15f : 11f, belly = Wide(id) ? 19f : 14f;
            var shirtBase = Hex(GaitData.Shirt[id]);
            var shade = Hex(GaitData.Seam[id]);
            var skinBase = Hex(GaitData.Skin[id]);

            cv.Save();
            cv.Translate(lean, bob);
            cv.Transform(1f, 0f, -lean / 27f, 1f, lean * 1.45f, 0f);
            cv.Scale(dir * chest / 15f, 1f);

            var fabric = new GaitCanvas.Gradient(-16f, 48f, 15f, 53f, shade, shirtBase, shirtBase, shirtBase, shade);
            var contour = new List<Vector2>();
            Quad(contour, -6f, 36f, -7f, 39f, -12f, 40f);
            Cubic(contour, -12f, 40f, -20f, 43f, -14f, 54f, -waist, 62f);
            contour.Add(new Vector2(-15f, _waist));
            contour.Add(new Vector2(16f, _waist));
            Quad(contour, 16f, _waist, belly, 63f, belly, 58f);
            Quad(contour, belly, 58f, belly + 1f, 48f, 13f, 43f);
            Quad(contour, 13f, 43f, 11f, 40f, 6f, 38f);
            contour.Add(new Vector2(5f, 35f));
            cv.FillPolygon(contour, fabric);
            cv.StrokePolyline(contour, 0.78f, Ink, true);

            // the creases, painted inside the contour
            cv.Save();
            cv.ClipPolygon(contour);
            var crease = new List<Vector2>();
            Quad(crease, -15f, 46f, -8f, 55f, -2f, 54f);
            Quad(crease, -2f, 54f, -9f, 55f, -12f, 53f);
            Quad(crease, -12f, 53f, -8f, 61f, 3f, 61f);
            Quad(crease, 3f, 61f, -6f, 64f, -12f, 60f);
            crease.Add(new Vector2(-14f, 73f));
            crease.Add(new Vector2(-21f, 73f));
            cv.FillPolygon(crease, Hex("#45163438"));
            var gleam = new List<Vector2>();
            Quad(gleam, -9f, 44f, -2f, 48f, 12f, 44f);
            Quad(gleam, 12f, 44f, 4f, 51f, -9f, 44f);
            cv.FillPolygon(gleam, Hex("#fff4d426"));
            if (id == 2)
                for (int i = 0; i < 3; i++)
                {
                    float y = 46f + 8f * i;
                    cv.FillPolygon(new List<Vector2>
                    {
                        new Vector2(-13f, y), new Vector2(13f, y), new Vector2(13f, y + 2f), new Vector2(-13f, y + 2f),
                    }, Hex("#8ecaff"));
                }
            if (id == 8)
                cv.FillPolygon(new List<Vector2>
                {
                    new Vector2(-12f, 39f), new Vector2(-8f, 39f), new Vector2(-6f, 49f), new Vector2(6f, 49f),
                    new Vector2(8f, 39f), new Vector2(12f, 39f), new Vector2(12f, _waist), new Vector2(-12f, _waist),
                }, Hex("#375896"));
            cv.Restore();

            if (id == 0)
            {
                var collar = new List<Vector2>();
                Quad(collar, -8f, 34f, -22f, 33f, -17f, 50f);
                collar.Add(new Vector2(-6f, 44f));
                cv.FillPolygon(collar, shirtBase);
            }

            var scarfColors = new Dictionary<int, string> { { 1, "#eb5e56" }, { 3, "#bb78d9" }, { 7, "#402c42" }, { 10, "#ffb422" } };
            string scarfHex;
            if (scarfColors.TryGetValue(id, out scarfHex))
            {
                var scarf = new List<Vector2>();
                Quad(scarf, -14f, 35f, -7f, 42f, 14f, 36f);
                Quad(scarf, 14f, 36f, 14f, 44f, 3f, 48f);
                Quad(scarf, 3f, 48f, -12f, 46f, -14f, 35f);
                cv.FillPolygon(scarf, Hex(scarfHex));
                var fold = new List<Vector2>();
                Quad(fold, -12f, 37f, -6f, 44f, 11f, 40f);
                Quad(fold, 11f, 40f, -2f, 46f, -12f, 37f);
                cv.FillPolygon(fold, Hex("#59233560"));
            }
            else
            {
                cv.Save();
                cv.Translate(10f * side, 0f);
                cv.Scale(1f - side * 0.69f, 1f);
                var neck = new List<Vector2> { new Vector2(-6f, 38f), new Vector2(0f, 45f), new Vector2(6f, 38f) };
                cv.FillPolygon(neck, skinBase);
                cv.StrokePolyline(neck, 0.6f, shade, true);
                var left = new List<Vector2> { new Vector2(-10f, 39f), new Vector2(0f, 44f), new Vector2(-6f, 48f) };
                var right = new List<Vector2> { new Vector2(10f, 39f), new Vector2(0f, 44f), new Vector2(6f, 48f) };
                cv.FillPolygon(left, shirtBase);
                cv.StrokePolyline(left, 0.7f, shade, true);
                cv.FillPolygon(right, shirtBase);
                cv.StrokePolyline(right, 0.7f, shade, true);
                if (id == 0)
                {
                    cv.Line(new Vector2(-4f, 44f), new Vector2(-5f, 55f), 1f, Hex("#fff2bf"));
                    cv.Line(new Vector2(4f, 44f), new Vector2(5f, 55f), 1f, Hex("#fff2bf"));
                }
                else
                    for (int i = 0; i < 3; i++) cv.FillEllipse(0f, 48f + 5f * i, 0.8f, 0.8f, Hex("#ffdeaa"));
                cv.Restore();
            }

            cv.Restore();
        }

        /// <summary>The web's head(): the frame registered at the chin, the eyes, the mouth, and the turn and reaction
        /// frames. The mouth's talk, sip and chew shapes need the meal's grip targets and come with serve().</summary>
        static void Head(GaitCanvas cv, int id, float clock, float gaze, float side, float dir, float headX, float headY,
            float tilt, float reaction, bool angry, float speech, float mouthOpen, float chew, float lift, float watch)
        {
            var f = GaitData.Faces[id];
            int sx = f[0], sy = f[1], sw = f[2], sh = f[3], mx = f[4], my = f[5];
            float headW = (HeadH * sw) / sh;
            float lipY = Chin - ((sy + sh - my) / (float)sh) * HeadH;
            float lipX = ((mx - sx - sw / 2f) * headW) / sw;
            float talk = speech >= 0f && speech < 1.12f
                ? Mathf.Abs(Mathf.Sin(speech * 14.1f)) * Pulse(speech, 0f, 0.08f, 0.96f, 1.12f) : 0f;

            cv.Save();
            cv.Translate(headX, headY + Chin);
            cv.Rotate(tilt);
            if (side > 0.27f)
            {
                var r = side > 0.77f ? GaitData.Rects[id] : GaitData.Turns[id];
                var atlas = side > 0.77f ? _profiles : _turn;
                int aw = side > 0.77f ? _profW : _turnW, ah = side > 0.77f ? _profH : _turnH;
                cv.Scale(dir, 1f);
                float w = (HeadH * r[2]) / r[3];
                cv.DrawImage(atlas, aw, ah, new RectInt(r[0], r[1], r[2], r[3]),
                    -w * 0.48f, -HeadH, w, HeadH);
            }
            else
            {
                bool reacting = reaction > 0.44f;
                var atlas = reacting ? (angry ? _anger : _joy) : _front;
                cv.DrawImage(atlas, _frontW, _frontH, new RectInt(sx, sy, sw, sh), -headW / 2f, -HeadH, headW, HeadH);
                if (!reacting)
                {
                    float blink = GaitData.BlinkAt(id, clock);
                    var e = GaitData.Eyes[id];
                    float ratio = _frontW / 840f;
                    for (int eye = 0; eye < 2; eye++)
                    {
                        float cx = e[eye == 0 ? 0 : 1], cy = e[2], rx = e[3], ry = e[4];
                        cv.Save();
                        cv.Translate((cx * ratio - sx - sw / 2f) * HeadH / sh, (cy * ratio - sy - sh) * HeadH / sh);
                        cv.Scale(rx * ratio * HeadH / sh, ry * ratio * HeadH / sh);
                        var lid = new List<Vector2>();
                        for (int i = 0; i < 24; i++)
                        {
                            float a = i / 24f * 2f * Pi;
                            lid.Add(new Vector2(Mathf.Cos(a) * 1.04f, Mathf.Sin(a) * 1.02f));
                        }
                        cv.ClipPolygon(lid);
                        if (blink > 0f)
                            cv.FillPolygon(new List<Vector2>
                            {
                                new Vector2(-1.1f, -1.1f), new Vector2(1.1f, -1.1f), new Vector2(1.1f, 1.1f), new Vector2(-1.1f, 1.1f),
                            }, Hex(GaitData.Skin[id]));
                        float open = 1f - blink;
                        if (open > 0.05f)
                            cv.DrawImage(_front, _frontW, _frontH,
                                new RectInt((int)((cx - rx * 1.26f) * ratio), (int)((cy - ry * 1.25f) * ratio),
                                    Mathf.Max(1, (int)(rx * 2.52f * ratio)), Mathf.Max(1, (int)(ry * 2.5f * ratio))),
                                -1.26f + gaze * 0.145f, -1.25f * open + 0.09f * Mathf.Abs(gaze), 2.52f, 2.5f * open);
                        if (blink > 0.58f)
                        {
                            var lash = new List<Vector2>();
                            Quad(lash, -1f, -0.07f, 0f, 0.62f, 1f, -0.07f);
                            cv.StrokePolyline(lash, 0.2f, Hex("#59281b"));
                        }
                        cv.Restore();
                    }

                    // the mouth, at the lips' place in the frame
                    cv.Translate(lipX, lipY - Chin);
                    float openAmt = Mathf.Max(talk * 0.94f, mouthOpen, chew * 0.42f);
                    if (openAmt > 0.04f)
                    {
                        cv.Rotate(-tilt * 0.15f);
                        cv.Scale(1f - 0.24f * Mathf.Sin(speech * 16f) * Mathf.Sin(speech * 16f) * (talk > 0f ? 1f : 0f), openAmt);
                        var lip = new List<Vector2>();
                        Quad(lip, -5.4f, -1f, 0f, 1f, 5.4f, -1f);
                        Cubic(lip, 5.4f, -1f, 4f, 6f, -4f, 6f, -5.4f, -1f);
                        cv.FillPolygon(lip, Hex("#57131a"));
                        cv.StrokePolyline(lip, 0.46f, Hex("#84311e"), true);
                        var teeth = new List<Vector2>();
                        Quad(teeth, -4.8f, -0.65f, 0f, 0.95f, 4.8f, -0.65f);
                        Quad(teeth, 4.8f, -0.65f, 3f, 1.9f, 0f, 1.55f);
                        Quad(teeth, 0f, 1.55f, -3f, 1.9f, -4.8f, -0.65f);
                        cv.FillPolygon(teeth, Hex("#fff9db"));
                        var tongue = new List<Vector2>();
                        Quad(tongue, -2.85f, 3.05f, 0f, 1.5f, 2.85f, 3.05f);
                        Quad(tongue, 2.85f, 3.05f, 0f, 5f, -2.85f, 3.05f);
                        cv.FillPolygon(tongue, Hex("#ff7975"));
                    }
                    // Nothing at all when the mouth is shut: the web draws no closed mouth, it lets the lips painted
                    // in the atlas show. Drawing an ellipse there put a dark hole over every customer's smile.
                }
            }
            cv.Restore();
        }

        /// <summary>
        /// One relaxed sleeve, the web's relaxed(s): a curved sleeve from the sloping neckline to the cuff with the
        /// hand below it, in the web's own numbers. s is the side: -dir is the near sleeve.
        /// Serve draws the reaching forearm from this elbow to the grip.
        /// </summary>
        static void Sleeve(GaitCanvas cv, int id, float s, float dir, float side, float step, float effort,
            float bob, float clock, float lean, bool reaching)
        {
            float projection = Mathf.Cos(side * Pi / 2f);
            float breadth = Breadth(id);
            float shoulder = breadth * projection;
            float sway = Mathf.Sin(step * 2f * Pi - 0.45f) * effort;
            var shirtBase = Hex(GaitData.Shirt[id]);
            var shade = Hex(GaitData.Seam[id]);
            var skinBase = Hex(GaitData.Skin[id]);
            bool longSleeve = Long(id);
            bool near = Mathf.Approximately(s, -dir);
            float swing = Mathf.Cos(step * 2f * Pi - 0.36f) * effort * s;
            float x = shoulder + (near ? 2f : -3f) * side;
            float elbow = Lerp((near ? 3f : -4f) + swing * 3.5f, breadth + 4f, projection);
            float wrist = Lerp((near ? 1f : -4f) + swing * 8f, breadth + 3f, projection);
            float y = 45f + Mathf.Sin(clock * 2.35f + id) * 0.38f * (1f - side) + 0.8f * side * (near ? 1f : -1f)
                      + sway * s * 0.65f;

            cv.Save();
            cv.Translate(lean, bob);
            cv.Scale(s, 1f);
            var cloth = new GaitCanvas.Gradient(x - 5f, y, x + 6f, y + 2f, shade, shirtBase, shirtBase, shade);
            float cuff = longSleeve && !reaching ? wrist : elbow;
            float h = longSleeve && !reaching ? 72f : 56f;

            if (!longSleeve && !reaching)
            {
                var fore = new List<Vector2>();
                Quad(fore, elbow - 4f, 53f, elbow - 5f, 59f, wrist - 3f, 73f);
                fore.Add(new Vector2(wrist + 4f, 73f));
                Quad(fore, wrist + 4f, 73f, elbow + 6f, 58f, elbow + 4f, 53f);
                cv.FillPolygon(fore, new GaitCanvas.Gradient(elbow - 4f, 53f, elbow + 5f, 54f,
                    Hex("#914224"), skinBase, skinBase, Hex("#a54f28")));
            }

            // the sleeve: one outline from the neckline round the elbow to the cuff and back
            var sleeve = new List<Vector2>();
            Quad(sleeve, x - 6f, y - 6f, x + 3f, y - 5f, x + 6f, y + 4f);
            Quad(sleeve, x + 6f, y + 4f, elbow + 6f, 56f, cuff + 5f, h);
            Quad(sleeve, cuff + 5f, h, cuff, h + 2f, cuff - 5f, h - 1f);
            Quad(sleeve, cuff - 5f, h - 1f, elbow - 4f, 52f, x - 4f, y + 3f);
            cv.FillPolygon(sleeve, cloth);
            // The web strokes only the outer and inner curve, never the closing edge: the outline doubles back over
            // itself, and stroking it closed drew a dark hook straight across the chest.
            cv.StrokePolyline(sleeve, 0.68f, Ink, false);
            Quad(sleeve, x - 4f, y + 3f, x - 6f, y - 1f, x - 6f, y - 6f);

            // the hand below the cuff
            if (!reaching) cv.FillEllipse(cuff, h + 1.2f, 3.4f, 3.6f, skinBase);
            cv.Restore();
        }

        static readonly Dictionary<string, (Color32[] pixels, int width, int height)> Meals =
            new Dictionary<string, (Color32[], int, int)>();

        static void MealImage(GaitCanvas cv, string path, float x, float y, float width)
        {
            if (!Meals.TryGetValue(path, out var image))
            {
                var px = Load(path, out int w, out int h);
                if (px == null) return;
                image = (px, w, h);
                Meals.Add(path, image);
            }
            float height = width * image.height / image.width;
            cv.DrawImage(image.pixels, image.width, image.height, new RectInt(0, 0, image.width, image.height),
                x - width / 2, y - height / 2, width, height);
        }

        static void Serve(GaitCanvas cv, int id, Item meal, float t, float hx, float hy, float tilt,
                          float bob, float one, float two)
        {
            var f = GaitData.Faces[id];
            float dx = (f[4] - f[0] - f[2] * .5f) * HeadH / f[3];
            float dy = (f[5] - f[1] - f[3]) * HeadH / f[3];
            float mx = hx + dx * Mathf.Cos(tilt) - dy * Mathf.Sin(tilt);
            float my = hy + Chin + dx * Mathf.Sin(tilt) + dy * Mathf.Cos(tilt);
            bool sip = meal.kind == Kind.Tea || (meal.kind == Kind.Special && Specials.Base(meal.special) == "tea");
            bool egg = meal.kind == Kind.Dish && meal.dish == DishKind.Eggs;
            bool bowl = !egg && (meal.kind == Kind.Dish || meal.kind == Kind.Cheese
                || (meal.kind == Kind.Special && (Specials.Base(meal.special) == "bowl" || Specials.Base(meal.special) == "" || Specials.Base(meal.special) == "egg")));
            float lift = one + two, reach = Pulse(t, 0, .26f, 1.8f, 2.06f);
            float x = Lerp(sip ? 9 : 0, mx, lift), y = Lerp(56, my + (sip ? 0 : 4), lift);
            float angle = -.92f * lift;
            var spoon = new Vector2(Lerp(-4, mx, lift), Lerp(52, my, lift));
            int bites = t >= 1.467f ? 2 : t >= .707f ? 1 : 0;
            var skin = Hex(GaitData.Skin[id]);

            Vector2 Grip(int side)
            {
                var target = new Vector2(x + side * (10 - bites), y + 2);
                if (sip) target = side < 0 ? new Vector2(-13, 56) :
                    new Vector2(x + 5 * Mathf.Cos(angle) - 8 * Mathf.Sin(angle), y + 5 * Mathf.Sin(angle) + 8 * Mathf.Cos(angle));
                if (bowl) target = side < 0 ? new Vector2(-12, 57) : spoon + new Vector2(16, 2);
                if (egg)
                {
                    float a = side < 0 ? one : two;
                    target = new Vector2(Lerp(side * 9, mx + side * 4, a), Lerp(55, my + 3, a));
                }
                return Vector2.Lerp(new Vector2(side * (Breadth(id) + 3), 71 + bob), target, reach);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var elbow = new Vector2(side * (Breadth(id) + 4), 55 + bob);
                var hand = Grip(side);
                var cuff = Vector2.Lerp(elbow, hand, .8f);
                cv.Line(elbow, hand, 8, Ink);
                cv.Line(elbow, hand, 6.6f, skin);
                if (Long(id))
                {
                    cv.Line(elbow, cuff, 10, Hex(GaitData.Seam[id]));
                    cv.Line(elbow, cuff, 8, Hex(GaitData.Shirt[id]));
                }
                cv.FillEllipse(hand.x, hand.y, 4.4f, 4.1f, Ink);
                cv.FillEllipse(hand.x, hand.y, 3.8f, 3.5f, skin);
            }
            if (t < .242f || t >= 1.91f) return;
            if (sip)
            {
                cv.Save();
                cv.Translate(x, y);
                cv.Rotate(angle);
                Path(cv, "M-5 -1H5L4 13Q0 15 -4 13Z", Hex("#e5fcffb0"), Ink, 1);
                float level = 2 + 5 * Ramp(.68f, .88f, t) + 5 * Ramp(1.44f, 1.61f, t);
                cv.FillPolygon(new List<Vector2> { new Vector2(-4, level), new Vector2(4, level),
                    new Vector2(3, 12), new Vector2(-3, 12) }, Hex("#ac390a"));
                cv.Line(new Vector2(-3, 1), new Vector2(-2.6f, 10), .9f, Hex("#ffffffae"));
                cv.Restore();
            }
            else if (bowl)
            {
                MealImage(cv, meal.kind == Kind.Cheese ? "Dishes/cheese" : meal.kind == Kind.Special ? meal.OrderSprite() : meal.DishSprite("food"), -4, 55, 27);
                cv.Line(spoon, Grip(1), 2.2f, Ink);
                cv.Line(spoon, Grip(1), 1.3f, Hex("#eee9db"));
                cv.FillEllipse(spoon.x, spoon.y, 4, 1.9f, Hex("#aca8b7"));
                if (t < .7f || (t > 1.07f && t < 1.46f))
                    cv.FillEllipse(spoon.x, spoon.y - 1, 3.4f, 1.5f, Hex("#a54d1a"));
            }
            else if (egg)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    if (bites >= (side < 0 ? 1 : 2) || (meal.eggs == 1 && side > 0)) continue;
                    float a = side < 0 ? one : two;
                    float ex = Lerp(side * 9, mx, a), ey = Lerp(52, my, a);
                    cv.FillEllipse(ex, ey, 4, 5, Hex("#fff3cf"));
                    cv.FillEllipse(ex, ey, 2.6f, 2.8f, Hex("#ffb526"));
                }
            }
            else MealImage(cv, meal.kind == Kind.Half ? meal.HalfSprite() : meal.kind == Kind.Special ? meal.OrderSprite() : "Web/loaf", x, y, 26 - bites * 4);
            for (int side = -1; side <= 1; side += 2)
            {
                var h = Grip(side);
                cv.Line(h, h + new Vector2(-side * 2.6f, -2), 3.5f, Hex("#914224"));
                cv.Line(h, h + new Vector2(-side * 2.6f, -2), 2.6f, skin);
            }
        }

        static void Quad(List<Vector2> into, float x0, float y0, float cx, float cy, float x1, float y1)
        {
            if (into.Count == 0) into.Add(new Vector2(x0, y0));
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f, u = 1f - t;
                into.Add(new Vector2(u * u * x0 + 2f * u * t * cx + t * t * x1, u * u * y0 + 2f * u * t * cy + t * t * y1));
            }
        }

        static void Cubic(List<Vector2> into, float x0, float y0, float ax, float ay, float bx, float by, float x1, float y1)
        {
            if (into.Count == 0) into.Add(new Vector2(x0, y0));
            for (int i = 1; i <= 10; i++)
            {
                float t = i / 10f, u = 1f - t;
                into.Add(new Vector2(
                    u * u * u * x0 + 3f * u * u * t * ax + 3f * u * t * t * bx + t * t * t * x1,
                    u * u * u * y0 + 3f * u * u * t * ay + 3f * u * t * t * by + t * t * t * y1));
            }
        }

        /// <summary>A filled shape with an optional outline, from an SVG path made only of the M/L/Q/C/Z moves above.</summary>
        static void Path(GaitCanvas cv, string d, Color32 fill, Color32 stroke, float width)
        {
            var poly = Flatten(d);
            if (poly.Count < 3) return;
            cv.FillPolygon(poly, fill);
            if (width > 0f) cv.StrokePolyline(poly, width, stroke, true);
        }

        /// <summary>Flattens the small subset of SVG path syntax the web uses for the two reaction marks.</summary>
        static List<Vector2> Flatten(string d)
        {
            var pts = new List<Vector2>();
            float cx = 0f, cy = 0f;
            int i = 0;
            while (i < d.Length)
            {
                char cmd = d[i];
                while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++;
                if (i < d.Length && (d[i] == 'M' || d[i] == 'L' || d[i] == 'C' || d[i] == 'Q' || d[i] == 'Z' || d[i] == 'H' || d[i] == 'V'))
                {
                    cmd = d[i];
                    i++;
                }
                if (cmd == 'Z' || cmd == 'z') break;
                if (cmd == 'M' || cmd == 'L')
                {
                    float x = Num(d, ref i), y = Num(d, ref i);
                    cx = x; cy = y;
                    pts.Add(new Vector2(x, y));
                    cmd = 'L';
                }
                else if (cmd == 'C')
                {
                    float ax = Num(d, ref i), ay = Num(d, ref i), bx = Num(d, ref i), by = Num(d, ref i);
                    float x = Num(d, ref i), y = Num(d, ref i);
                    Cubic(pts, cx, cy, ax, ay, bx, by, x, y);
                    cx = x; cy = y;
                }
                else if (cmd == 'Q')
                {
                    float ax = Num(d, ref i), ay = Num(d, ref i);
                    float x = Num(d, ref i), y = Num(d, ref i);
                    Quad(pts, cx, cy, ax, ay, x, y);
                    cx = x; cy = y;
                }
                else if (cmd == 'H')
                {
                    cx = Num(d, ref i);
                    pts.Add(new Vector2(cx, cy));
                }
                else if (cmd == 'V')
                {
                    cy = Num(d, ref i);
                    pts.Add(new Vector2(cx, cy));
                }
                else break;
            }
            return pts;
        }

        static float Num(string d, ref int i)
        {
            while (i < d.Length && (d[i] == ' ' || d[i] == ',')) i++;
            int start = i;
            if (i < d.Length && (d[i] == '-' || d[i] == '+')) i++;
            while (i < d.Length && ((d[i] >= '0' && d[i] <= '9') || d[i] == '.')) i++;
            if (i == start) return 0f;
            return float.Parse(d.Substring(start, i - start), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
