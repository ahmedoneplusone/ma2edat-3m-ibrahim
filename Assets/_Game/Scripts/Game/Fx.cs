using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Small motions that make the cart feel alive: pops, flights from plate to paper, steam and smoke puffs,
    /// floating numbers and panels that spring in. Each one is a function run every frame until it says it is done.
    /// </summary>
    public sealed class Fx : MonoBehaviour
    {
        static Fx _i;
        readonly List<Func<float, bool>> _running = new List<Func<float, bool>>();
        readonly List<Func<float, bool>> _adding = new List<Func<float, bool>>();

        static Fx I
        {
            get
            {
                if (_i == null) _i = new GameObject("Fx").AddComponent<Fx>();
                return _i;
            }
        }

        /// <summary>Removes an object, in play and in the editor (where Destroy is refused).</summary>
        public static void Kill(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        /// <summary>Runs step(dt) every frame until it returns false.</summary>
        public static void Run(Func<float, bool> step) => I._adding.Add(step);

        void Update() => Tick(Mathf.Min(Time.unscaledDeltaTime, 0.05f));

        /// <summary>Advances every running motion by dt (the balance bot calls this to run time faster than real).</summary>
        public static void Step(float dt) => I.Tick(dt);

        void Tick(float dt)
        {
            _running.AddRange(_adding);
            _adding.Clear();
            for (int k = _running.Count - 1; k >= 0; k--)
            {
                bool keep;
                try { keep = _running[k](dt); }
                catch (MissingReferenceException) { keep = false; }
                catch (NullReferenceException) { keep = false; }
                if (!keep) _running.RemoveAt(k);
            }
        }

        public static float EaseOutBack(float t) { const float c = 1.70158f; t -= 1f; return 1f + (c + 1f) * t * t * t + c * t * t; }
        public static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        /// <summary>
        /// A group is a bare transform at the screen's corner with its pictures placed by their own positions, so scaling
        /// it slid everything out of that corner. This moves the group's origin to the middle of what it draws, and the
        /// pictures stay exactly where they were.
        /// </summary>
        static void Recentre(Transform tr)
        {
            if (tr.TryGetComponent<SpriteRenderer>(out _) || tr.childCount == 0) return;
            var parts = tr.GetComponentsInChildren<SpriteRenderer>();
            Bounds b = default; bool any = false;
            foreach (var p in parts) { if (p.sprite == null) continue; if (any) b.Encapsulate(p.bounds); else { b = p.bounds; any = true; } }
            if (!any) return;
            var at = new Vector3[tr.childCount];
            for (int i = 0; i < at.Length; i++) at[i] = tr.GetChild(i).position;
            tr.position = new Vector3(b.center.x, b.center.y, tr.position.z);
            for (int i = 0; i < at.Length; i++) tr.GetChild(i).position = at[i];
        }

        /// <summary>A quick bounce in size around the object's current scale.</summary>
        public static void Pop(Transform tr, float amount = 0.14f, float dur = 0.26f)
        {
            if (tr == null) return;
            if (!tr.TryGetComponent<PopBase>(out var holder)) holder = tr.gameObject.AddComponent<PopBase>();
            if (!holder.busy) { Recentre(tr); holder.baseScale = tr.localScale; }
            holder.busy = true;
            holder.token++;
            int token = holder.token;
            Vector3 b = holder.baseScale;
            float t = 0f;
            Run(dt =>
            {
                if (tr == null || holder.token != token) return false;
                t += dt;
                float k = t >= dur ? 0f : Mathf.Sin(t / dur * Mathf.PI) * (1f - t / dur * 0.5f);
                tr.localScale = b * (1f + amount * k);
                if (t >= dur) { holder.busy = false; return false; }
                return true;
            });
        }

        sealed class PopBase : MonoBehaviour { public Vector3 baseScale; public bool busy; public int token; }

        /// <summary>Springs a panel in from 70% size.</summary>
        public static void SpringIn(Transform tr, float dur = 0.32f, float from = 0.7f)
        {
            if (tr == null) return;
            Recentre(tr);
            Vector3 b = tr.localScale;
            float t = 0f;
            tr.localScale = b * from;
            Run(dt =>
            {
                if (tr == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / dur);
                tr.localScale = b * Mathf.LerpUnclamped(from, 1f, EaseOutBack(k));
                return k < 1f;
            });
        }

        /// <summary>Moves a sprite along an arc to a point, shrinking, then destroys it.</summary>
        public static void Fly(SpriteRenderer sr, Vector3 to, float dur, float lift, float endScale, Action done = null)
        {
            if (sr == null) return;
            var tr = sr.transform;
            Vector3 from = tr.position, s0 = tr.localScale;
            float t = 0f;
            Run(dt =>
            {
                if (tr == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / dur);
                float e = EaseOut(k);
                Vector3 p = Vector3.Lerp(from, to, e);
                p.y += Mathf.Sin(k * Mathf.PI) * lift;
                tr.position = p;
                tr.localScale = Vector3.Lerp(s0, s0 * endScale, k);
                if (k >= 1f) { Kill(tr.gameObject); done?.Invoke(); return false; }
                return true;
            });
        }

        /// <summary>Floats a group up and fades its sprites out, then destroys it.</summary>
        public static void FloatAway(Transform tr, float rise, float dur)
        {
            if (tr == null) return;
            var srs = tr.GetComponentsInChildren<SpriteRenderer>();
            Vector3 p0 = tr.localPosition;
            float t = 0f;
            Run(dt =>
            {
                if (tr == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / dur);
                tr.localPosition = p0 + new Vector3(0f, rise * EaseOut(k), 0f);
                float a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
                foreach (var s in srs) if (s != null) { var c = s.color; c.a = a; s.color = c; }
                if (k >= 1f) { Kill(tr.gameObject); return false; }
                return true;
            });
        }

        /// <summary>Tucks a group or picture away to nothing around its middle, then removes it.</summary>
        public static void ShrinkAway(Transform tr, float dur = .16f)
        {
            if (tr == null) return;
            Recentre(tr);
            Vector3 b = tr.localScale; float t = 0f;
            Run(dt =>
            {
                if (tr == null) return false;
                t += dt; float k = Mathf.Clamp01(t / dur);
                tr.localScale = b * Mathf.Max(.001f, 1f - k * k);
                if (k >= 1f) { Kill(tr.gameObject); return false; }
                return true;
            });
        }

        /// <summary>A few drops of colour thrown along an arc: food going from its station onto a plate.</summary>
        public static void Drops(Transform parent, Vector3 from, Vector3 to, Color color, int count, float size, int order, float dur = .2f)
        {
            for (int i = 0; i < count; i++)
            {
                var sr = new GameObject("drop").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(parent, false);
                sr.sprite = Dot(); sr.sortingOrder = order;
                sr.color = Color.Lerp(color, Color.white, UnityEngine.Random.value * .25f);
                float s = size * UnityEngine.Random.Range(.6f, 1.15f) / Mathf.Max(.01f, sr.sprite != null ? sr.sprite.bounds.size.x : 1f);
                sr.transform.localScale = new Vector3(s, s, 1f);
                sr.transform.position = from;
                var end = to + (Vector3)(UnityEngine.Random.insideUnitCircle * .16f);
                var tr = sr.transform; float t = -i * .012f, lift = UnityEngine.Random.Range(.25f, .5f);
                Run(dt =>
                {
                    if (tr == null) return false;
                    t += dt; float k = Mathf.Clamp01(t / dur);
                    tr.position = Vector3.Lerp(from, end, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * lift, 0f);
                    if (k >= 1f) { Kill(tr.gameObject); return false; }
                    return true;
                });
            }
        }

        static Sprite _puff, _dot;

        static Sprite Puff()
        {
            if (_puff == null) _puff = Game.Load("Fx/puff");
            return _puff;
        }

        public static Sprite Dot()
        {
            if (_dot == null) _dot = Game.Load("Fx/dot");
            return _dot;
        }

        /// <summary>Soft puffs rising from a point: steam (white), smoke (grey), sparkle (yellow, faster).</summary>
        public static void Puffs(Transform parent, Vector3 world, Color color, int count, float size, float rise, float dur, int order, float spread = 0.12f)
        {
            for (int k = 0; k < count; k++)
            {
                var go = new GameObject("puff");
                go.transform.SetParent(parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Puff();
                sr.sortingOrder = order;
                sr.color = color;
                float delay = k * dur / Mathf.Max(1, count) * 0.6f;
                Vector3 start = world + new Vector3(UnityEngine.Random.Range(-spread, spread), 0f, 0f);
                float drift = UnityEngine.Random.Range(-0.15f, 0.15f);
                float s0 = size * UnityEngine.Random.Range(0.7f, 1.1f);
                go.transform.position = start;
                go.transform.localScale = Vector3.zero;
                float t = -delay;
                Run(dt =>
                {
                    if (go == null) return false;
                    t += dt;
                    if (t < 0f) return true;
                    float k2 = Mathf.Clamp01(t / dur);
                    go.transform.position = start + new Vector3(drift * k2, rise * EaseOut(k2), 0f);
                    float sc = s0 * (0.5f + k2) / Mathf.Max(0.01f, sr.sprite != null ? sr.sprite.bounds.size.x : 1f);   // size is a world diameter
                    go.transform.localScale = new Vector3(sc, sc, 1f);
                    var c = color;
                    c.a = color.a * (k2 < 0.2f ? k2 / 0.2f : 1f - (k2 - 0.2f) / 0.8f);
                    sr.color = c;
                    if (k2 >= 1f) { Kill(go); return false; }
                    return true;
                });
            }
        }

        /// <summary>Confetti burst for the win card.</summary>
        public static void Confetti(Transform parent, Vector3 world, int count, int order)
        {
            Color[] cols = { new Color(1f, 0.79f, 0.29f), new Color(0.72f, 0.2f, 0.12f), new Color(0.06f, 0.56f, 0.54f), new Color(0.18f, 0.62f, 0.36f), Color.white };
            for (int k = 0; k < count; k++)
            {
                var go = new GameObject("confetti");
                go.transform.SetParent(parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Dot();
                sr.sortingOrder = order;
                sr.color = cols[k % cols.Length];
                go.transform.position = world;
                float s = UnityEngine.Random.Range(0.05f, 0.1f) / Mathf.Max(0.01f, sr.sprite != null ? sr.sprite.bounds.size.x : 1f);
                go.transform.localScale = new Vector3(s, s * UnityEngine.Random.Range(0.5f, 1.4f), 1f);
                Vector2 v = new Vector2(UnityEngine.Random.Range(-3.2f, 3.2f), UnityEngine.Random.Range(2.5f, 5.5f));
                float spin = UnityEngine.Random.Range(-720f, 720f);
                float t = 0f;
                Run(dt =>
                {
                    if (go == null) return false;
                    t += dt;
                    v.y -= 7.5f * dt;
                    go.transform.position += (Vector3)(v * dt);
                    go.transform.Rotate(0f, 0f, spin * dt);
                    if (t > 1.6f) { var c = sr.color; c.a = Mathf.Max(0f, 1f - (t - 1.6f) / 0.4f); sr.color = c; }
                    if (t > 2f) { Kill(go); return false; }
                    return true;
                });
            }
        }
    }
}
