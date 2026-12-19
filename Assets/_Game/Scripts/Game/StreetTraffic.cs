using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The street's moving layer, ported from src/neighborhood.ts and src/cairo.ts.
    ///
    /// The web's street is not a picture. cairo.ts builds an SVG with a 1500 by 450 viewBox, puts
    /// /art/lane${zone}.webp in it at 1500 by 388 with preserveAspectRatio="none", and then draws everything that
    /// moves on top of that picture in the same coordinate system: the road, the flags, the microbus, traffic()
    /// (two walkers and the bread bike) and the street cat. The lane image itself carries none of them, which is
    /// why a port that only draws lane0.webp leaves the street empty and the one hand-placed rider standing alone.
    ///
    /// This is the bread bike, the group the web marks data-secret="bread": group scale .835, animated translate
    /// at y 343 from x 40 to x 1720 on an 18 second cycle, carrying /art/rider.webp 103 by 133 at (24,-213) and
    /// /art/tray.webp 190 by 60 on a tray that rocks -1.2 to 1 degrees over 1.82 seconds, over a vector frame, two
    /// spoked wheels (0.95 seconds a turn) and two legs whose ankles run a 21 unit circle (0.91 seconds a cycle).
    ///
    /// Coordinates: the SVG's own, mapped into design units with the mapping a headless browser measured off the
    /// web's markup, SX/SY below. Every shape is drawn from the web's own path data and colours, at 4 pixels per
    /// design unit, then placed by its transform.
    /// </summary>
    public sealed class StreetTraffic : MonoBehaviour
    {
        internal const float U = 0.01f, H = 390f;
        static Vector3 D(float x, float y) => new Vector3(x * U, (H - y) * U, 0f);

        // The SVG's mapping into design units, read off the live page: #street svg is 860.88 by 230.71 at -8.44,
        // -2.26 for a 1500 by 450 viewBox, and the lane <image> inside it is 860.88 by 198.92 for its 388 user
        // units, so a user unit is 0.573920 across and 0.512692 down. This file carried 0.556959 for the second
        // number, which is 216.1/388 rather than 198.92/388, and stretched everything it places by 8.6 per cent
        // and dropped it about 15 units: the browser measures the bike group at 139.02 units tall and the old
        // constant drew it at 151.2. Every reader of SY below - the bike's ground y, Part(), Spoke(), Bone(),
        // Joint(), the tray pivot and every bake's aspect - is fixed by this one pair of numbers.
        internal const float SX = 0.573920f, SY = 0.512692f, OX = -8.44f, OY = -2.26f;
        const float GS = 0.835f;                    // the bread bike's own scale inside the SVG
        const float KX = GS * SX, KY = GS * SY;     // one of its user units, in design units

        // The bike's cycle, exactly the web's keyTimes and values.
        const float Cycle = 18f;

        Transform _root, _tray, _spokeL, _spokeR;
        Leg _front, _back;
        float _t0;
        float _loggedAt = -1f;

        static Sprite _body, _spokes, _shoe, _shadow, _disc, _bar;
        static Sprite _rider, _trayArt;

        static StreetTraffic _live;

        /// <summary>The web builds its street SVG when the day opens, so the bike's 18 second cycle starts there.</summary>
        public static void Restart()
        {
            if (_live != null) _live._t0 = Time.time;
        }

        public static StreetTraffic Build(Transform parent, int order)
        {
            var have = parent.Find("street traffic");
            if (have != null && have.TryGetComponent(out StreetTraffic old)) return old;
            var go = new GameObject("street traffic");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<StreetTraffic>();
            st.Make(order);
            _live = st;
            return st;
        }

        sealed class Leg
        {
            public SpriteRenderer Thigh, Calf, Hip, Knee, Ankle, Shoe;
        }

        // ------------------------------------------------------------------ build

        void Make(int order)
        {
            _t0 = Time.time;
            var pin = Environment.GetEnvironmentVariable("MAEDA_BIKE_GX");
            if (!string.IsNullOrEmpty(pin) && float.TryParse(pin, out float gx))
            {
                _frozenGx = gx;
                Debug.Log("[Maeda] bike pinned at gx " + gx);
            }
            _root = new GameObject("bread bike").transform;
            _root.SetParent(transform, false);

            // the web's order inside the group: shadow, wheels, legs, frame, seat, rider, tray, front leg
            Center(New(_root, Shadow(), order - 3), 70f, 48f, 252f, 26f);

            _spokeL = Spoke(_root, order - 1, 0f);
            _spokeR = Spoke(_root, order - 1, 147f);

            _back = MakeLeg(_root, order - 2, Hex(0x252340));
            Center(New(_root, Body(), order), 71.5f, -23f, 255f, 168f);
            _front = MakeLeg(_root, order + 3, Hex(0x264980));

            var rider = New(_root, Rider(), order + 1);
            Part(rider, 75.5f, -146.5f, 103f, 133f);

            var trayPivot = new GameObject("tray").transform;
            trayPivot.SetParent(_root, false);
            trayPivot.localPosition = new Vector3(KX * 70f * U, KY * 210f * U, 0f);
            _tray = trayPivot;
            var tray = New(trayPivot, TrayArt(), order + 2);
            tray.transform.localPosition = new Vector3(0f, KY * 27f * U, 0f);
            if (tray.sprite == null) return;
            var tb = tray.sprite.bounds;
            tray.transform.localScale = new Vector3(190f * KX * U / tb.size.x, 60f * KY * U / tb.size.y, 1f);

            Tick(0f);
        }

        SpriteRenderer New(Transform parent, Sprite s, int order)
        {
            var go = new GameObject("part");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Centres a sprite covering (u,v,w,h) in the bike's user units on that rectangle's middle.</summary>
        static void Part(SpriteRenderer sr, float u, float v, float uw, float vh)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            sr.transform.localPosition = new Vector3(KX * u * U, -KY * v * U, 0f);
            sr.transform.localScale = new Vector3(uw * KX * U / b.size.x, vh * KY * U / b.size.y, 1f);
        }

        void Center(SpriteRenderer sr, float u, float v, float uw, float vh) => Part(sr, u, v, uw, vh);

        Transform Spoke(Transform parent, int order, float cx)
        {
            var go = new GameObject("spokes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(KX * cx * U, 0f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Spokes();
            sr.sortingOrder = order;
            var b = sr.sprite.bounds;
            go.transform.localScale = new Vector3(80f * KX * U / b.size.x, 80f * KX * U / b.size.y, 1f);
            return go.transform;
        }

        Leg MakeLeg(Transform parent, int order, Color ink)
        {
            var leg = new Leg();
            leg.Thigh = Bar(parent, order, ink);
            leg.Calf = Bar(parent, order, ink);
            leg.Hip = Dot(parent, order, ink);
            leg.Knee = Dot(parent, order, ink);
            leg.Ankle = Dot(parent, order, ink);
            leg.Shoe = New(parent, Shoe(), order + 1);
            return leg;
        }

        SpriteRenderer Bar(Transform parent, int order, Color ink)
        {
            var sr = New(parent, BarSprite(), order);
            sr.color = ink;
            return sr;
        }

        SpriteRenderer Dot(Transform parent, int order, Color ink)
        {
            var sr = New(parent, Disc(), order);
            sr.color = ink;
            return sr;
        }

        // ------------------------------------------------------------------ animation

        void Update() => Tick(Time.time - _t0);

        void Tick(float elapsed)
        {
            if (_root == null) return;
            float t = Mathf.Repeat(elapsed, Cycle);
            float gx = Gx(t);
            _root.localPosition = D(OX + SX * gx, OY + SY * 343f);

            // the wheels turn 360 degrees in 0.95 seconds; SVG's positive rotation runs clockwise on screen, so it
            // is a negative angle here, where y points up
            float spin = -360f * Mathf.Repeat(t, 0.95f) / 0.95f;
            if (_spokeL != null) _spokeL.localRotation = Quaternion.Euler(0f, 0f, spin);
            if (_spokeR != null) _spokeR.localRotation = Quaternion.Euler(0f, 0f, spin);

            // the ankles run a 21 unit circle, 0.91 seconds a cycle, the two legs half a turn apart
            float a = 2f * Mathf.PI * Mathf.Repeat(t, 0.91f) / 0.91f;
            Pose(_back, a + Mathf.PI);
            Pose(_front, a);

            // the tray rocks -1.2 to 1 degrees and back over 1.82 seconds
            if (_tray != null)
            {
                float k = Mathf.Repeat(t, 1.82f) / 1.82f;
                float deg = k < 0.5f ? Mathf.Lerp(-1.2f, 1f, k * 2f) : Mathf.Lerp(1f, -1.2f, (k - 0.5f) * 2f);
                _tray.localRotation = Quaternion.Euler(0f, 0f, -deg);
            }

            if (elapsed < 30f && elapsed - _loggedAt > 1f)
            {
                _loggedAt = elapsed;
                // the box the bike occupies in design units, so the build itself says where it is
                float left = OX + SX * (gx + GS * -52f), right = OX + SX * (gx + GS * 196f);
                float top = OY + SY * (343f + GS * -267f), bottom = OY + SY * (343f + GS * 58f);
                Debug.Log("[Maeda] bike: gx " + gx.ToString("0.0") + " box " + left.ToString("0.0") + ","
                    + top.ToString("0.0") + ".." + right.ToString("0.0") + "," + bottom.ToString("0.0"));
            }
        }

        /// <summary>
        /// Screenshot harness hook, the same kind as MAEDA_AUTOPLAY: the bike crosses in the first 6.3 seconds of
        /// each 18 second cycle, so a frame taken half a minute in never catches it, and a periodic element cannot
        /// be compared with the web's without pinning it. Read from the environment only, so nothing ships with it
        /// on and the game's own timing is untouched when it is unset.
        /// </summary>
        static float _frozenGx = float.NaN;

        /// <summary>The web's animateTransform values 40;1720;1720;-290;40 at keyTimes 0;.35;.93;.931;1.</summary>
        static float Gx(float t)
        {
            if (!float.IsNaN(_frozenGx)) return _frozenGx;
            if (t < 6.3f) return Mathf.Lerp(40f, 1720f, t / 6.3f);
            if (t < 16.74f) return 1720f;
            if (t < 16.758f) return Mathf.Lerp(1720f, -290f, (t - 16.74f) / 0.018f);
            return Mathf.Lerp(-290f, 40f, (t - 16.758f) / (Cycle - 16.758f));
        }

        /// <summary>
        /// One leg of the web's breadBike(): a two-link chain from the hip at (47,-86) to an ankle running
        /// 69 + 21 cos(a), -13 + 21 sin(a), with the knee at the intersection of a 54 unit thigh and the calf.
        /// The stroke is 19 wide with round caps and joins, which is a rectangle per bone and a disc per joint.
        /// </summary>
        void Pose(Leg leg, float a)
        {
            if (leg == null) return;
            float ax = 69f + 21f * Mathf.Cos(a), ay = -13f + 21f * Mathf.Sin(a);
            const float hx = 47f, hy = -86f;
            float dx = ax - hx, dy = ay - hy;
            float k = Mathf.Sqrt(54f * 54f / (dx * dx + dy * dy) - 0.25f);
            float kx = hx + dx / 2f + dy * k, ky = hy + dy / 2f - dx * k;
            Bone(leg.Thigh, hx, hy, kx, ky);
            Bone(leg.Calf, kx, ky, ax, ay);
            Joint(leg.Hip, hx, hy);
            Joint(leg.Knee, kx, ky);
            Joint(leg.Ankle, ax, ay);
            // the web's shoe path sits in a group translated to the ankle; its own box runs x -10..22, y -6..7,
            // and the texture adds the 3 wide edge around it
            if (leg.Shoe.sprite == null) return;
            var b = leg.Shoe.sprite.bounds;
            leg.Shoe.transform.localPosition = new Vector3(KX * (ax + 6f) * U, -KY * (ay + 0.5f) * U, 0f);
            leg.Shoe.transform.localScale = new Vector3(40f * KX * U / b.size.x, 21f * KY * U / b.size.y, 1f);
        }

        const float LegW = 19f;      // the web's stroke-width

        void Bone(SpriteRenderer sr, float ux, float uy, float vx, float vy)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            float x0 = KX * ux * U, y0 = -KY * uy * U;
            float x1 = KX * vx * U, y1 = -KY * vy * U;
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            sr.transform.localPosition = new Vector3(x0, y0, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(len / b.size.x, LegW * KX * U / b.size.y, 1f);
        }

        void Joint(SpriteRenderer sr, float ux, float uy)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            sr.transform.localPosition = new Vector3(KX * ux * U, -KY * uy * U, 0f);
            float d = LegW * KX * U;
            sr.transform.localScale = new Vector3(d / b.size.x, d / b.size.y, 1f);
        }

        // ------------------------------------------------------------------ sprites

        static Sprite Rider() => _rider ??= Load("Art/Web/rider");
        static Sprite TrayArt() => _trayArt ??= Load("Art/Web/tray");

        static Sprite Load(string path)
        {
            var s = Resources.Load<Sprite>(path);
            if (s == null) Debug.LogWarning("[Maeda] missing sprite " + path);
            return s;
        }

        internal static Sprite Disc()
        {
            if (_disc != null) return _disc;
            const int n = 64;
            _disc = Bake(n, n, (x, y) =>
            {
                float dx = x - n * 0.5f, dy = y - n * 0.5f;
                return Mathf.Sqrt(dx * dx + dy * dy) <= n * 0.5f - 0.5f ? Color.white : new Color(1f, 1f, 1f, 0f);
            }, LegW * KX);
            return _disc;
        }

        /// <summary>
        /// One bone of a leg: a capsule, which is what a round-capped stroke is, softened the way the street's
        /// blur softens everything drawn in it. Drawn from its left end, so a bone is placed by its start point and
        /// turned towards its end.
        /// </summary>
        internal static Sprite BarSprite()
        {
            if (_bar != null) return _bar;
            const int w = 160, h = 40;
            var made = Bake(w, h, (x, y) =>
            {
                float cy = h * 0.5f, r = h * 0.5f - 0.5f;
                float cx = Mathf.Clamp(x, r, w - r);
                float dx = x - cx, dy = y - cy;
                return Mathf.Sqrt(dx * dx + dy * dy) <= r ? Color.white : new Color(1f, 1f, 1f, 0f);
            }, LegW * KX * (w / (float)h));
            _bar = Sprite.Create(made.texture, new Rect(0f, 0f, w, h), new Vector2(0f, 0.5f), 100f);
            return _bar;
        }

        static Sprite Shadow()
        {
            if (_shadow != null) return _shadow;
            const float u0 = -56f, u1 = 196f, v0 = 35f, v1 = 61f;
            int w = Mathf.RoundToInt((u1 - u0) * KX * 4f), h = Mathf.RoundToInt((v1 - v0) * KY * 4f);
            _shadow = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                float e = (u - 70f) / 122f, f = (v - 48f) / 9f;
                return e * e + f * f <= 1f ? new Color(0.275f, 0.102f, 0.259f, 0.26f) : new Color(0f, 0f, 0f, 0f);
            }, (u1 - u0) * KX);
            return _shadow;
        }

        /// <summary>The bike's frame, seat and wheel rims: everything in the group that does not move inside it.</summary>
        static Sprite Body()
        {
            if (_body != null) return _body;
            const float u0 = -56f, u1 = 199f, v0 = -107f, v1 = 61f;
            int w = Mathf.RoundToInt((u1 - u0) * KX * 4f), h = Mathf.RoundToInt((v1 - v0) * KY * 4f);
            _body = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                for (int i = 0; i < 2; i++)
                {
                    float cx = i == 0 ? 0f : 147f;
                    float d = Mathf.Sqrt((u - cx) * (u - cx) + v * v);
                    if (Mathf.Abs(d - 44f) <= 4.5f) c = Hex(0x33283b);
                    if (Mathf.Abs(d - 39f) <= 1f) c = Hex(0xf3c67f);
                    if (Mathf.Abs(d - 7f) <= 1.5f) c = Hex(0x342438);
                    if (d <= 7f) c = Hex(0xf4c65a);
                }
                if (Stroke(u, v, Frame, 10f)) c = Hex(0x154769);
                if (Stroke(u, v, FrameCyan, 5f)) c = Hex(0x26e2ea);
                if (Stroke(u, v, Seat, 11f)) c = Hex(0x38223d);
                return c;
            }, (u1 - u0) * KX);
            return _body;
        }

        static Sprite Spokes()
        {
            if (_spokes != null) return _spokes;
            const float r = 40f;
            int n = Mathf.RoundToInt(2f * r * KX * 4f);
            _spokes = Bake(n, n, (px, py) =>
            {
                float u = -r + px / n * 2f * r, v = -r + py / n * 2f * r;
                Color c = new Color(0f, 0f, 0f, 0f);
                for (int i = 0; i < 8; i++)
                {
                    float a = 22.5f * i * Mathf.Deg2Rad;
                    float sx = Mathf.Sin(a) * 39f, sy = -Mathf.Cos(a) * 39f;
                    if (SegDist(u, v, -sx, -sy, sx, sy) <= 0.7f) c = Hex(0xe4e4ee);
                }
                if (u >= -4f && u <= 5f && v >= -38f && v <= -32f) c = Hex(0xffb21f);
                return c;
            }, 2f * r * KX);
            return _spokes;
        }

        static Sprite Shoe()
        {
            if (_shoe != null) return _shoe;
            const float u0 = -14f, u1 = 26f, v0 = -10f, v1 = 11f;
            int w = Mathf.RoundToInt((u1 - u0) * KX * 8f), h = Mathf.RoundToInt((v1 - v0) * KY * 8f);
            var poly = new Vector2[14];
            // M-10 -3Q5 -6 21 2L22 7H-10Z, the quadratic sampled into a polygon
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, it = 1f - t;
                poly[i] = new Vector2(it * it * -10f + 2f * it * t * 5f + t * t * 21f,
                    it * it * -3f + 2f * it * t * -6f + t * t * 2f);
            }
            poly[9] = new Vector2(22f, 7f);
            poly[10] = new Vector2(-10f, 7f);
            poly[11] = new Vector2(-10f, -3f);
            poly[12] = poly[11];
            poly[13] = poly[11];
            _shoe = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (InPoly(u, v, poly)) c = Hex(0x372336);
                if (Stroke(u, v, poly, 3f)) c = Hex(0xfff4c9);
                return c;
            }, (u1 - u0) * KX);
            return _shoe;
        }

        // the web's frame path data, segment by segment
        static readonly Vector2[] Frame =
        {
            new Vector2(0f, 0f), new Vector2(45f, -73f), new Vector2(69f, -13f), new Vector2(0f, 0f),
            new Vector2(45f, -65f), new Vector2(124f, -68f), new Vector2(69f, -13f),
            new Vector2(147f, 0f), new Vector2(114f, -88f), new Vector2(102f, -96f), new Vector2(126f, -96f)
        };

        static readonly Vector2[] FrameCyan =
        {
            new Vector2(0f, 0f), new Vector2(45f, -73f), new Vector2(69f, -13f), new Vector2(0f, 0f),
            new Vector2(45f, -65f), new Vector2(124f, -68f), new Vector2(69f, -13f),
            new Vector2(147f, 0f), new Vector2(114f, -88f)
        };

        static readonly Vector2[] Seat = { new Vector2(28f, -78f), new Vector2(62f, -78f), new Vector2(102f, -96f), new Vector2(127f, -96f) };

        // ------------------------------------------------------------------ geometry

        internal static bool Stroke(float x, float y, Vector2[] path, float width)
        {
            float h = width * 0.5f;
            for (int i = 0; i + 1 < path.Length; i++)
                if (SegDist(x, y, path[i].x, path[i].y, path[i + 1].x, path[i + 1].y) <= h) return true;
            return false;
        }

        internal static float SegDist(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float len2 = vx * vx + vy * vy;
            float t = len2 <= 0f ? 0f : Mathf.Clamp01((wx * vx + wy * vy) / len2);
            float dx = wx - vx * t, dy = wy - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        internal static bool InPoly(float x, float y, Vector2[] p)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if ((p[i].y > y) != (p[j].y > y) &&
                    x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            }
            return inside;
        }

        /// <summary>
        /// Paints one texture. The shade function is handed the pixel's centre in image space, x to the right and
        /// y down, so a shape written in the web's own y-down numbers needs no flipping. Each pixel is sampled 3 by
        /// 3 and averaged, which is how the edges come out covered rather than switched on.
        /// </summary>
        // The street carries a filter, and the live page's computed style is "saturate(0.93) blur(0.585px)" at a
        // font size of 3.9px, which is 0.15em. style.css declares the same selector twice, saturate(0.86)
        // blur(0.21em) at line 490 and saturate(0.93) blur(0.15em) at line 1817, and the later one wins; this file
        // had baked the earlier one, so every texture generated here was softened 0.82 design units instead of
        // 0.585 and pulled 14% of the way to its luminance instead of 7%. Both numbers below are the browser's.
        const float BlurDesign = 0.585f, Sat = 0.93f;

        internal static Sprite Bake(int w, int h, Func<float, float, Color> shade, float unitsAcross)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                int row = (h - 1 - j) * w;
                for (int i = 0; i < w; i++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        for (int sx = 0; sx < 3; sx++)
                        {
                            var c = shade(i + (sx + 0.5f) / 3f, j + (sy + 0.5f) / 3f);
                            r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                        }
                    }
                    if (a <= 0.0001f) { px[row + i] = new Color32(0, 0, 0, 0); continue; }
                    px[row + i] = new Color(r / a, g / a, b / a, a / 9f);
                }
            }
            Soften(px, w, h, BlurDesign * w / Mathf.Max(0.001f, unitsAcross));
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// The web's blur and saturate, on a texture that is already drawn: a separable Gaussian of sigmaPx, done on
        /// premultiplied colour so the soft edge does not fringe, then 14% of the way to the luminance.
        /// </summary>
        static void Soften(Color32[] px, int w, int h, float sigmaPx)
        {
            int r = Mathf.Max(1, Mathf.CeilToInt(sigmaPx * 3f));
            var k = new float[r * 2 + 1];
            float sum = 0f;
            for (int i = -r; i <= r; i++) { k[i + r] = Mathf.Exp(-(i * i) / (2f * sigmaPx * sigmaPx)); sum += k[i + r]; }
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
                    int p = (y * w + x) * 4;
                    t[p] = rr; t[p + 1] = gg; t[p + 2] = bb; t[p + 3] = aa;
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
                    int p = (y * w + x) * 4;
                    if (aa <= 0.0005f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                    float lum = 0.2126f * rr + 0.7152f * gg + 0.0722f * bb;
                    px[y * w + x] = new Color32(
                        (byte)Mathf.Clamp((lum + Sat * (rr - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp((lum + Sat * (gg - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp((lum + Sat * (bb - lum)) / aa, 0f, 255f),
                        (byte)Mathf.Clamp(aa * 255f, 0f, 255f));
                }
        }

        internal static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
    }
}
