using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The street's people, ported from walker() in src/neighborhood.ts and streetCat() in src/cairo.ts.
    ///
    /// The web draws them as SVG groups inside #street with SMIL animations on them, so nothing here is a still:
    /// walker(-1, 4.2, true) is the shopper with a scarf crossing right to left in 22 seconds, walker(1, 11.65, false)
    /// is the neighbour crossing left to right in 17, and streetCat() walks the near edge on a 26 second cycle.
    /// Each carrier carries seven animations: the crossing translate, a leg path whose d is a 25 keyframe function of
    /// a foot travelling backwards at street speed, the same function on the foot group, a 3 unit body bob, and the
    /// tray arm rocking plus or minus 14 degrees. This port runs those formulas on one clock, the same way
    /// StreetTraffic runs the bike's, rather than baking a pose.
    ///
    /// Coordinates: the SVG's own user units, mapped into design units with StreetTraffic's measured SX and SY. A
    /// carrier's origin is the point between its feet on the ground at y 359, a cat's is its shadow centre at y 372.
    /// </summary>
    public sealed class StreetActors : MonoBehaviour
    {
        const float U = StreetTraffic.U, H = StreetTraffic.H;

        // The SVG's mapping into design units, read off the live page: #street svg is 860.88 by 230.71 at -8.44,
        // -2.26 for a 1500 by 450 viewBox, and the lane <image> inside it is 860.88 by 198.92 for 388 user units,
        // so one user unit is 0.573920 across and 0.512692 down. Both numbers are the browser's. The same two
        // numbers come out of the carriers themselves: the shopper's own box is 42.47 by 89.91 for 74 by 175.37
        // user units. StreetTraffic carries a different SY, 0.556959, which stretches the bike by 8.6 per cent;
        // that is reported rather than quietly changed here, because the bike is signed off.
        const float SX = 0.573920f, SY = 0.512692f, OX = -8.44f, OY = -2.26f;
        const float Tau = Mathf.PI * 2f;

        static Vector3 D(float x, float y) => new Vector3(x * U, (H - y) * U, 0f);
        static Vector3 L(float u, float v) => new Vector3(SX * u * U, -SY * v * U, 0f);

        /// <summary>One carrier: its own clock values from the web, and the parts that move inside it.</summary>
        sealed class Walker
        {
            public Transform Root, Mirror, Bob, Tray;
            public SpriteRenderer BackThigh, BackCalf, BackFoot, FrontThigh, FrontCalf, FrontFoot;
            public float Step, Dur, Phase, FromX, ToX, Span;
        }

        Transform _root;
        Walker _shopper, _neighbour;

        Transform _cat, _bus;
        SpriteRenderer _busBody;
        readonly Transform[] _catLegs = new Transform[4];
        readonly SpriteRenderer[] _tailBones = new SpriteRenderer[8];
        readonly Transform[] _tailPivots = new Transform[8];

        float _t0;
        static StreetActors _live;

        static Sprite _shadow, _foot, _scarf, _tunic, _basket, _catShadow, _catBody, _catHead, _catLeg, _busShadow;

        /// <summary>The web builds its street SVG when the day opens, so every one of these cycles starts there.</summary>
        public static void Restart()
        {
            if (_live != null) _live._t0 = Time.time;
        }

        public static StreetActors Build(Transform parent, int order)
        {
            var have = parent.Find("street actors");
            if (have != null && have.TryGetComponent(out StreetActors old)) return old;
            var go = new GameObject("street actors");
            go.transform.SetParent(parent, false);
            var st = go.AddComponent<StreetActors>();
            st.Make(order);
            _live = st;
            return st;
        }

        // ------------------------------------------------------------------ build

        void Make(int order)
        {
            _t0 = Time.time;
            var pin = Environment.GetEnvironmentVariable("MAEDA_ACTORS_T");
            if (!string.IsNullOrEmpty(pin) && float.TryParse(pin, out float ft)) _frozenT = ft;
            _root = new GameObject("carriers").transform;
            _root.SetParent(transform, false);

            // The web's DOM order is the shopper, the neighbour, the bread bike, then the cat, and in this port's
            // street range the bunting is 3 and the bike is 1..8, so 4..9 is all that is left between the flags and
            // the customer row at 10. The three of them share it, layered inside each one, which means where two of
            // them happen to cross the tie breaks arbitrarily: they meet about once every few minutes and pass in a
            // fraction of a second. Every one of them is above the flags and below the counter, as on the web.
            _shopper = MakeWalker(true, -1f, 0.95f, 22f, 4.2f, order);
            _neighbour = MakeWalker(false, 1f, 0.81f, 17f, 11.65f, order);
            MakeBus(order);
            MakeCat(order);
            Tick(0f);
        }

        Walker MakeWalker(bool scarf, float dir, float step, float dur, float phase, int order)
        {
            var w = new Walker
            {
                Step = step, Dur = dur, Phase = phase,
                FromX = dir > 0f ? -130f : 1630f, ToX = dir > 0f ? 1630f : -130f,
                Span = 1760f / dur * step / 4f
            };
            w.Root = new GameObject(scarf ? "shopper" : "neighbour").transform;
            w.Root.SetParent(_root, false);
            w.Mirror = new GameObject("mirror").transform;
            w.Mirror.SetParent(w.Root, false);
            w.Mirror.localScale = new Vector3(dir, 1f, 1f);

            // the web's order inside the group: shadow, back leg, front leg, then the bobbing group holding the
            // torso, the picture and the tray
            Put(w.Mirror, Shadow(), order, 0f, 0f, 74f, 12f);
            var back = Hex(0x27203d);
            var front = Hex(0x40426b);
            w.BackThigh = Bone(order + 1, back, w.Mirror);
            w.BackCalf = Bone(order + 1, back, w.Mirror);
            w.BackFoot = Put(w.Mirror, Foot(), order + 1, 0f, -5f, 27f, 14f);
            w.FrontThigh = Bone(order + 2, front, w.Mirror);
            w.FrontCalf = Bone(order + 2, front, w.Mirror);
            w.FrontFoot = Put(w.Mirror, Foot(), order + 2, 0f, -5f, 27f, 14f);

            w.Bob = new GameObject("bob").transform;
            w.Bob.SetParent(w.Mirror, false);
            if (scarf) Put(w.Bob, Scarf(), order + 3, -1f, -43f, 60f, 60f);
            else Put(w.Bob, Tunic(), order + 3, 0.5f, -59.5f, 47f, 25f);
            Put(w.Bob, Load(scarf ? "Art/Web/shopper" : "Art/Web/neighbor"), order + 4, -0.5f, -112.5f, 57f, 111f);

            // the arm: a group at (-5,-59) whose inner group rocks -14 to 14 degrees, with the hand outside the rock
            w.Tray = new GameObject("tray arm").transform;
            w.Tray.SetParent(w.Bob, false);
            w.Tray.localPosition = L(-5f, -59f);
            var rock = new GameObject("rock").transform;
            rock.SetParent(w.Tray, false);
            Put(rock, Basket(), order + 5, 0f, 20.5f, 38f, 45f);
            return w;
        }

        /// <summary>
        /// The microbus, the group cairo.ts marks data-secret="bus": translate 1750 351 to 1080, hold, then off to
        /// -160 and hold, at keyTimes 0;.15;.33;.58;1 over 22 seconds, carrying /art/microbus.webp 214 by 112 at
        /// (-107,-111) mirrored by scale(-1 1) over a 206 by 12 shadow at 40 per cent.
        /// </summary>
        void MakeBus(int order)
        {
            _bus = new GameObject("microbus").transform;
            _bus.SetParent(_root, false);
            Put(_bus, BusShadow(), order - 1, 0f, 0f, 206f, 12f);
            var mirror = new GameObject("mirror").transform;
            mirror.SetParent(_bus, false);
            mirror.localScale = new Vector3(-1f, 1f, 1f);
            _busBody = Put(mirror, Load("Art/Web/microbus"), order, 0f, -55f, 214f, 112f);
            if (_busBody != null) _busBody.color = new Color(1f, 1f, 1f, 0.96f);
        }

        void MakeCat(int order)
        {
            _cat = new GameObject("street cat").transform;
            _cat.SetParent(_root, false);
            Put(_cat, CatShadow(), order, 0f, 0f, 84f, 12f);

            // the tail is a stroked 10 unit curve whose d the web animates through three values; it is drawn as
            // bones sampled along the two quadratics so any phase of that animation can be posed
            for (int i = 0; i < _tailBones.Length; i++)
            {
                var pivot = new GameObject("tail").transform;
                pivot.SetParent(_cat, false);
                _tailPivots[i] = pivot;
                _tailBones[i] = Bone(order + 1, Hex(0xe38a23), _cat);
                _tailBones[i].transform.SetParent(pivot, false);
            }

            // four legs in two pairs, each pair rocking plus or minus 28 degrees half a turn apart
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("leg").transform;
                pivot.SetParent(_cat, false);
                pivot.localPosition = L(i < 2 ? -17f : 14f, -19f);
                Put(pivot, CatLeg(), order + 2, 1.5f, 10f, 15f, 24f);
                _catLegs[i] = pivot;
            }

            Put(_cat, CatBody(), order + 3, 0f, -22f, 55f, 29f);
            Put(_cat, CatHead(), order + 4, 25.5f, -36f, 37f, 40f);
        }

        // ------------------------------------------------------------------ animation

        void Update() => Tick(Time.time - _t0);

        static float _frozenT = float.NaN;
        float _loggedAt = -1f;

        void Tick(float elapsed)
        {
            if (_root == null) return;
            float t = float.IsNaN(_frozenT) ? elapsed : _frozenT;
            PoseWalker(_shopper, t);
            PoseWalker(_neighbour, t);
            PoseCat(t);
            PoseBus(t);
            if (elapsed < 30f && elapsed - _loggedAt > 1f)
            {
                _loggedAt = elapsed;
                // the boxes the carriers occupy in design units, read off the sprites that were actually placed,
                // so the build itself says where and how big they are and the browser's own box can be put beside it
                Debug.Log("[Maeda] carriers: t " + t.ToString("0.00") + " shopper " + Box(_shopper) + " neighbour " + Box(_neighbour)
                    + " bus " + (BusBox()) + " trayS " + TrayBox(_shopper) + " trayN " + TrayBox(_neighbour));
            }
        }

        void PoseWalker(Walker w, float t)
        {
            if (w == null) return;
            float x = Mathf.Lerp(w.FromX, w.ToX, Mathf.Repeat((t + w.Phase) / w.Dur, 1f));
            w.Root.localPosition = D(OX + SX * x, OY + SY * 359f);

            // the ankle angle: one step a cycle, the back leg half a turn behind the front
            float a = Tau * Mathf.Repeat(t, w.Step) / w.Step;
            Leg(w, a, true, w.BackThigh, w.BackCalf, w.BackFoot);
            Leg(w, a, false, w.FrontThigh, w.FrontCalf, w.FrontFoot);

            // the body bobs 3 units up and back down over half a step
            float bk = Mathf.Repeat(t, w.Step * 0.5f) / (w.Step * 0.5f);
            w.Bob.localPosition = L(0f, -3f * (1f - Mathf.Abs(2f * bk - 1f)));

            // the tray arm rocks -14 to 14 to -14 over a step; SVG's positive rotation runs clockwise on screen
            float k = Mathf.Repeat(t, w.Step) / w.Step;
            float deg = k < 0.5f ? Mathf.Lerp(-14f, 14f, k * 2f) : Mathf.Lerp(14f, -14f, (k - 0.5f) * 2f);
            w.Tray.localRotation = Quaternion.Euler(0f, 0f, -deg);
        }

        /// <summary>
        /// stride() in the web: a planted foot travels backwards at street speed until toe off, then the heel lifts
        /// and it swings forward, and the knee is the forward intersection of a 32 unit thigh and calf.
        /// </summary>
        static Vector2 Foot(float a, bool back, float span)
        {
            float u = Mathf.Repeat(a / Tau + (back ? 0.5f : 0f), 1f) * 2f;
            if (u < 1f) return new Vector2(span * (1f - 2f * u), -5f);
            return new Vector2(-span * Mathf.Cos(Mathf.PI * (u - 1f)), -5f - 15f * Mathf.Sin(Mathf.PI * (u - 1f)));
        }

        void Leg(Walker w, float a, bool back, SpriteRenderer thigh, SpriteRenderer calf, SpriteRenderer foot)
        {
            var f = Foot(a, back, w.Span);
            float dy = f.y + 63f;
            float k = Mathf.Sqrt(Mathf.Max(0f, 32f * 32f / (f.x * f.x + dy * dy) - 0.25f));
            var kn = new Vector2(f.x * 0.5f + dy * k, dy * 0.5f - 63f - f.x * k);
            Bone(thigh, 0f, -63f, kn.x, kn.y, 15f);
            Bone(calf, kn.x, kn.y, f.x, f.y, 15f);
            if (foot != null) foot.transform.localPosition = L(f.x + 3.5f, f.y);
        }

        void PoseCat(float t)
        {
            if (_cat == null) return;
            // values -65;490;490;1590;1590 at keyTimes 0;.16;.3;.78;1 over 26 seconds
            float c = Mathf.Repeat(t, 26f);
            float x = c < 4.16f ? Mathf.Lerp(-65f, 490f, c / 4.16f)
                : c < 7.8f ? 490f
                : c < 20.28f ? Mathf.Lerp(490f, 1590f, (c - 7.8f) / 12.48f)
                : 1590f;
            _cat.localPosition = D(OX + SX * x, OY + SY * 372f);

            float k = Mathf.Repeat(t, 0.55f) / 0.55f;
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                float deg = k < 0.5f ? Mathf.Lerp(s * 28f, -s * 28f, k * 2f) : Mathf.Lerp(-s * 28f, s * 28f, (k - 0.5f) * 2f);
                if (_catLegs[i] != null) _catLegs[i].localRotation = Quaternion.Euler(0f, 0f, -deg);
            }

            // the tail's d: M-18 -20 Q c1 p1 T c2 p2, the T control reflected from the first curve
            float w = 1f - Mathf.Abs(2f * (Mathf.Repeat(t, 1.5f) / 1.5f) - 1f);
            Vector2 c1 = Vector2.Lerp(new Vector2(-44f, -23f), new Vector2(-51f, -18f), w);
            Vector2 p1 = Vector2.Lerp(new Vector2(-39f, -48f), new Vector2(-49f, -42f), w);
            Vector2 p2 = Vector2.Lerp(new Vector2(-51f, -66f), new Vector2(-57f, -50f), w);
            Vector2 c2 = 2f * p1 - c1;
            var start = new Vector2(-18f, -20f);
            var pts = new Vector2[9];
            for (int i = 0; i < 5; i++)
            {
                float s = i / 4f;
                pts[i] = Quad(start, c1, p1, s);
                if (i > 0) pts[4 + i] = Quad(p1, c2, p2, s);
            }
            for (int i = 0; i < _tailBones.Length; i++)
            {
                var a = pts[i];
                var b = pts[i + 1];
                if (_tailPivots[i] == null || _tailBones[i] == null) continue;
                _tailPivots[i].localPosition = L(a.x, a.y);
                Bone(_tailBones[i], 0f, 0f, b.x - a.x, b.y - a.y, 10f);
            }
        }

        /// <summary>The union of a carrier's rendered sprites, in design units, x0,y0..x1,y1.</summary>
        string Box(Walker w)
        {
            if (w == null || w.Root == null) return "none";
            var rs = w.Root.GetComponentsInChildren<SpriteRenderer>();
            if (rs.Length == 0) return "none";
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float x0 = b.min.x / U, x1 = b.max.x / U, y0 = H - b.max.y / U, y1 = H - b.min.y / U;
            return x0.ToString("0.0") + "," + y0.ToString("0.0") + ".." + x1.ToString("0.0") + "," + y1.ToString("0.0");
        }

        void PoseBus(float t)
        {
            if (_bus == null) return;
            // values 1750;1080;1080;-160;-160 at keyTimes 0;.15;.33;.58;1 over 22 seconds
            float c = Mathf.Repeat(t, 22f);
            float x = c < 3.3f ? Mathf.Lerp(1750f, 1080f, c / 3.3f)
                : c < 7.26f ? 1080f
                : c < 12.76f ? Mathf.Lerp(1080f, -160f, (c - 7.26f) / 5.5f)
                : -160f;
            _bus.localPosition = D(OX + SX * x, OY + SY * 351f);
        }

        /// <summary>The union of a carrier's tray sprites, in design units, so its own box can be put beside the web's.</summary>
        string TrayBox(Walker w)
        {
            if (w == null || w.Tray == null) return "none";
            var rs = w.Tray.GetComponentsInChildren<SpriteRenderer>();
            if (rs.Length == 0) return "none";
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return (b.min.x / U).ToString("0.0") + "," + (H - b.max.y / U).ToString("0.0") + ".."
                + (b.max.x / U).ToString("0.0") + "," + (H - b.min.y / U).ToString("0.0");
        }

        string BusBox()
        {
            if (_bus == null) return "none";
            var rs = _bus.GetComponentsInChildren<SpriteRenderer>();
            if (rs.Length == 0) return "none";
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return (b.min.x / U).ToString("0.0") + "," + (H - b.max.y / U).ToString("0.0") + ".."
                + (b.max.x / U).ToString("0.0") + "," + (H - b.min.y / U).ToString("0.0");
        }

        static Vector2 Quad(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            float it = 1f - t;
            return it * it * a + 2f * it * t * c + t * t * b;
        }

        // ------------------------------------------------------------------ placement

        SpriteRenderer Put(Transform parent, Sprite s, int order, float cu, float cv, float uw, float vh)
        {
            var go = new GameObject("part");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            if (s == null) return sr;
            var b = s.bounds;
            go.transform.localPosition = L(cu, cv);
            go.transform.localScale = new Vector3(uw * SX * U / b.size.x, vh * SY * U / b.size.y, 1f);
            return sr;
        }

        SpriteRenderer Bone(int order, Color ink, Transform parent)
        {
            var go = new GameObject("bone");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = StreetTraffic.BarSprite();
            sr.color = ink;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A bone from one point to another, in the walker's own user units; the web's stroke is 15 wide.</summary>
        void Bone(SpriteRenderer sr, float ux, float uy, float vx, float vy, float width)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            float x0 = SX * ux * U, y0 = -SY * uy * U;
            float x1 = SX * vx * U, y1 = -SY * vy * U;
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            sr.transform.localPosition = new Vector3(x0, y0, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(len / b.size.x, width * SX * U / b.size.y, 1f);
        }

        static Sprite Load(string path)
        {
            var s = Resources.Load<Sprite>(path);
            if (s == null) Debug.LogWarning("[Maeda] missing sprite " + path);
            return s;
        }

        // ------------------------------------------------------------------ sprites

        static Sprite Shadow()
        {
            if (_shadow != null) return _shadow;
            const float u0 = -37f, u1 = 37f, v0 = -6f, v1 = 6f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 4f), h = Mathf.RoundToInt((v1 - v0) * SY * 4f);
            _shadow = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                return (u / 37f) * (u / 37f) + (v / 6f) * (v / 6f) <= 1f
                    ? new Color(0.345f, 0.114f, 0.235f, 0.24f) : new Color(0f, 0f, 0f, 0f);
            }, (u1 - u0) * SX);
            return _shadow;
        }

        /// <summary>The web's shoe path, M-8 -5H6Q18 -3 15 5H-8Z, fill #713f33 with a 2 unit #392337 edge.</summary>
        static Sprite Foot()
        {
            if (_foot != null) return _foot;
            const float u0 = -10f, u1 = 17f, v0 = -7f, v1 = 7f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            var poly = new Vector2[12];
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, it = 1f - t;
                poly[i] = new Vector2(it * it * 6f + 2f * it * t * 18f + t * t * 15f, it * it * -5f + 2f * it * t * -3f + t * t * 5f);
            }
            poly[9] = new Vector2(-8f, 5f);
            poly[10] = new Vector2(-8f, -5f);
            poly[11] = poly[10];
            _foot = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (StreetTraffic.InPoly(u, v, poly)) c = Hex(0x713f33);
                if (StreetTraffic.Stroke(u, v, poly, 2f)) c = Hex(0x392337);
                return c;
            }, (u1 - u0) * SX);
            return _foot;
        }

        /// <summary>The shopper's scarf, M-18 -72H19L28 -20Q0 -14 -30 -20Z: #bd3840 inside a 2 unit #742636 edge.</summary>
        static Sprite Scarf()
        {
            if (_scarf != null) return _scarf;
            const float u0 = -31f, u1 = 29f, v0 = -73f, v1 = -13f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            var poly = new Vector2[14];
            poly[0] = new Vector2(-18f, -72f); poly[1] = new Vector2(19f, -72f); poly[2] = new Vector2(28f, -20f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, it = 1f - t;
                poly[3 + i] = new Vector2(it * it * 28f + 2f * it * t * 0f + t * t * -30f, it * it * -20f + 2f * it * t * -14f + t * t * -20f);
            }
            poly[12] = poly[0]; poly[13] = poly[0];
            _scarf = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (StreetTraffic.InPoly(u, v, poly)) c = Hex(0xbd3840);
                if (StreetTraffic.Stroke(u, v, poly, 2f)) c = Hex(0x742636);
                return c;
            }, (u1 - u0) * SX);
            return _scarf;
        }

        /// <summary>The neighbour's tunic: rect x -22..23, y -71..-48, radius 9, #343351, no edge.</summary>
        static Sprite Tunic()
        {
            if (_tunic != null) return _tunic;
            const float u0 = -23f, u1 = 24f, v0 = -72f, v1 = -47f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            _tunic = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                float x0 = -22f, x1 = 23f, y0 = -71f, y1 = -48f, r = 9f;
                float cx = Mathf.Clamp(u, x0 + r, x1 - r), cy = Mathf.Clamp(v, y0 + r, y1 - r);
                float dx = u - cx, dy = v - cy;
                return dx * dx + dy * dy <= r * r ? Hex(0x343351) : new Color(0f, 0f, 0f, 0f);
            }, (u1 - u0) * SX);
            return _tunic;
        }

        /// <summary>
        /// The carried tray, in the arm's own coordinates: the white triangle handle M0 0L-14 19L14 19Z, the basket
        /// M-17 14H17L14 41H-14Z in #eb9c42 with a 3 unit #925027 edge, and three #ffda76 bars 4 wide.
        /// </summary>
        static Sprite Basket()
        {
            if (_basket != null) return _basket;
            const float u0 = -19f, u1 = 19f, v0 = -2f, v1 = 43f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            var handle = new[] { new Vector2(0f, 0f), new Vector2(-14f, 19f), new Vector2(14f, 19f), new Vector2(0f, 0f) };
            var box = new[] { new Vector2(-17f, 14f), new Vector2(17f, 14f), new Vector2(14f, 41f), new Vector2(-14f, 41f) };
            var bars = new[]
            {
                new[] { new Vector2(-11f, 17f), new Vector2(-11f, 38f) },
                new[] { new Vector2(1f, 17f), new Vector2(1f, 38f) },
                new[] { new Vector2(11f, 17f), new Vector2(11f, 38f) }
            };
            _basket = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (StreetTraffic.Stroke(u, v, handle, 3f)) c = Hex(0xfff4c8);
                if (StreetTraffic.InPoly(u, v, box)) c = Hex(0xeb9c42);
                if (StreetTraffic.Stroke(u, v, box, 3f)) c = Hex(0x925027);
                for (int i = 0; i < 3; i++)
                    if (StreetTraffic.SegDist(u, v, bars[i][0].x, bars[i][0].y, bars[i][1].x, bars[i][1].y) <= 2f) c = Hex(0xffda76);
                // the hand does not rock with the arm, but it is a 6 unit disc on the arm's own pivot, so it is
                // baked here rather than given an order of its own
                if (u * u + v * v <= 36f) c = Hex(0xcf7542);
                return c;
            }, (u1 - u0) * SX);
            return _basket;
        }

        /// <summary>The cat's body: ellipse cy -22, rx 26, ry 13, #e99530 inside a 3 unit #753a21 edge.</summary>
        static Sprite CatBody()
        {
            if (_catBody != null) return _catBody;
            const float u0 = -27.5f, u1 = 27.5f, v0 = -36.5f, v1 = -7.5f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            _catBody = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                float e = Mathf.Sqrt((u / 26f) * (u / 26f) + ((v + 22f) / 13f) * ((v + 22f) / 13f));
                Color c = new Color(0f, 0f, 0f, 0f);
                if (e <= 1f + 1.5f / 26f) c = Hex(0x753a21);
                if (e <= 1f) c = Hex(0xe99530);
                return c;
            }, (u1 - u0) * SX);
            return _catBody;
        }

        static Sprite BusShadow()
        {
            if (_busShadow != null) return _busShadow;
            const float u0 = -103f, u1 = 103f, v0 = -6f, v1 = 6f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 4f), h = Mathf.RoundToInt((v1 - v0) * SY * 4f);
            _busShadow = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                return (u / 103f) * (u / 103f) + (v / 6f) * (v / 6f) <= 1f
                    ? new Color(0.314f, 0.149f, 0.251f, 0.40f) : new Color(0f, 0f, 0f, 0f);
            }, (u1 - u0) * SX);
            return _busShadow;
        }

        static Sprite CatShadow()
        {
            if (_catShadow != null) return _catShadow;
            const float u0 = -42f, u1 = 42f, v0 = -6f, v1 = 6f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 4f), h = Mathf.RoundToInt((v1 - v0) * SY * 4f);
            _catShadow = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                return (u / 42f) * (u / 42f) + (v / 6f) * (v / 6f) <= 1f
                    ? new Color(0.275f, 0.106f, 0.125f, 0.333f) : new Color(0f, 0f, 0f, 0f);
            }, (u1 - u0) * SX);
            return _catShadow;
        }

        /// <summary>
        /// The cat's head with its ear, its #fff0cd eye and its three whiskers, all static inside the group: the
        /// path M9 -32L9 -54L19 -47Q25 -50 32 -46L42 -51L39 -28Q23 -13 9 -32 in #e99530 with a 3 unit #753a21 edge.
        /// </summary>
        static Sprite CatHead()
        {
            if (_catHead != null) return _catHead;
            const float u0 = 7f, u1 = 44f, v0 = -56f, v1 = -16f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            var poly = new Vector2[15];
            poly[0] = new Vector2(9f, -32f); poly[1] = new Vector2(9f, -54f); poly[2] = new Vector2(19f, -47f);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, it = 1f - t;
                poly[3 + i] = new Vector2(it * it * 19f + 2f * it * t * 25f + t * t * 32f, it * it * -47f + 2f * it * t * -50f + t * t * -46f);
            }
            poly[8] = new Vector2(42f, -51f); poly[9] = new Vector2(39f, -28f);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, it = 1f - t;
                poly[10 + i] = new Vector2(it * it * 39f + 2f * it * t * 23f + t * t * 9f, it * it * -28f + 2f * it * t * -13f + t * t * -32f);
            }
            _catHead = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (StreetTraffic.InPoly(u, v, poly)) c = Hex(0xe99530);
                if (StreetTraffic.Stroke(u, v, poly, 3f)) c = Hex(0x753a21);
                if ((u - 27f) * (u - 27f) + (v + 31f) * (v + 31f) <= 64f) c = Hex(0xfff0cd);
                if (StreetTraffic.SegDist(u, v, 18f, -40f, 18f, -37f) <= 1.5f) c = Hex(0x753a21);
                if (StreetTraffic.SegDist(u, v, 34f, -40f, 34f, -37f) <= 1.5f) c = Hex(0x753a21);
                if (StreetTraffic.SegDist(u, v, 26f, -34f, 29f, -34f) <= 1.5f) c = Hex(0x753a21);
                return c;
            }, (u1 - u0) * SX);
            return _catHead;
        }

        /// <summary>The cat's leg, M-4 0L-3 18Q7 21 5 15L4 0: #e99530 inside a 3 unit #753a21 edge.</summary>
        static Sprite CatLeg()
        {
            if (_catLeg != null) return _catLeg;
            const float u0 = -6f, u1 = 9f, v0 = -2f, v1 = 22f;
            int w = Mathf.RoundToInt((u1 - u0) * SX * 8f), h = Mathf.RoundToInt((v1 - v0) * SY * 8f);
            var poly = new Vector2[9];
            poly[0] = new Vector2(-4f, 0f); poly[1] = new Vector2(-3f, 18f);
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f, it = 1f - t;
                poly[2 + i] = new Vector2(it * it * -3f + 2f * it * t * 7f + t * t * 5f, it * it * 18f + 2f * it * t * 21f + t * t * 15f);
            }
            poly[7] = new Vector2(4f, 0f); poly[8] = poly[0];
            _catLeg = Bake(w, h, (px, py) =>
            {
                float u = u0 + px / w * (u1 - u0), v = v0 + py / h * (v1 - v0);
                Color c = new Color(0f, 0f, 0f, 0f);
                if (StreetTraffic.InPoly(u, v, poly)) c = Hex(0xe99530);
                if (StreetTraffic.Stroke(u, v, poly, 3f)) c = Hex(0x753a21);
                return c;
            }, (u1 - u0) * SX);
            return _catLeg;
        }

        static Sprite Bake(int w, int h, Func<float, float, Color> shade, float unitsAcross)
            => StreetTraffic.Bake(w, h, shade, unitsAcross);

        static Color Hex(int v) => StreetTraffic.Hex(v);
    }
}
