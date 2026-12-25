using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// What makes a lesson readable: the screen goes dark except for the one thing to tap and the order it is for, a hand
    /// taps on it, and one big sentence says what to do. Also the short reasons for a refused tap and the count back in
    /// after a pause.
    /// </summary>
    public partial class Game
    {
        const int OLesson = 90;        // over the kitchen and the counters, under every sheet

        Hit _skipHit;
        SpriteRenderer _waitOn;        // what a "wait" step is waiting for
        SpriteRenderer _dim;
        readonly SpriteMask[] _holes = new SpriteMask[2];
        readonly SpriteRenderer[] _rings = new SpriteRenderer[2];
        readonly Rect[] _holeAt = new Rect[2];
        Hit _coachHit;
        Rect _coachArea;
        Transform _banner;
        string _bannerKey = "";
        float _ringKick, _ringT;

        /// <summary>A world rectangle in design units, top-left origin.</summary>
        static Rect Design(UnityEngine.Rect w) => new Rect(w.x / U, H - (w.y + w.height) / U, w.width / U, w.height / U);

        static Rect Grown(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + 2f * by, r.height + 2f * by);

        /// <summary>
        /// In a lesson only the lit thing answers, so a wrong tap can never spoil the step. The pause button and «skip»
        /// always work, and with nothing lit every tap is free.
        /// </summary>
        bool CoachAllows(ref Hit tapped, Vector2 world)
        {
            if (tapped != null && (tapped == _skipHit || tapped.priority == 5)) return true;
            if (_dim == null || !_dim.gameObject.activeSelf) return true;
            var p = new Vector2(world.x / U, H - world.y / U);
            if (_coachHit != null && _coachArea.Contains(p)) { tapped = _coachHit; return true; }
            _ringKick = 1f; Haptics.Play(Haptics.Kind.Light); Sound.Play("tick", .35f, 0f);
            return false;
        }

        void BuildSpotlight()
        {
            _dim = Spr(_playRoot, null, OLesson);
            var tex = Texture2D.whiteTexture;
            _dim.sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            _dim.color = new Color(.05f, .03f, .12f, .72f);
            _dim.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            Stretch(_dim, W / 2f, H / 2f, W + 1200f, H + 1200f);
            for (int i = 0; i < 2; i++)
            {
                var hole = new GameObject("spotlight " + i); hole.transform.SetParent(_playRoot, false);
                _holes[i] = hole.AddComponent<SpriteMask>();
                _holes[i].sprite = Art("Kit/spot"); _holes[i].alphaCutoff = .5f;
                _holes[i].isCustomRangeActive = true; _holes[i].backSortingOrder = OLesson - 1; _holes[i].frontSortingOrder = OLesson;
                _rings[i] = Spr(_playRoot, "Kit/spot_ring", OLesson + 1);
            }
        }

        static void PlaceSpot(Transform t, Sprite sprite, Rect r)
        {
            // the shape is drawn with a margin of 16 in 288, so it covers the rectangle exactly
            var b = sprite.bounds.size; float k = 288f / 256f;
            t.localScale = new Vector3(r.width * k * U / b.x, r.height * k * U / b.y, 1f);
            t.localPosition = D(r.center.x, r.center.y);
        }

        void Spotlight(Vector2? target, float dt)
        {
            bool on = _coaching && (target.HasValue || _waitOn != null) && _layer == Layer.Play;
            if (!on)
            {
                _coachHit = null; Banner("");
                if (_dim == null || !_dim.gameObject.activeSelf) return;
                foreach (Transform part in _hudRoot) part.gameObject.SetActive(true);
                HudParts();
                _dim.gameObject.SetActive(false);
                for (int i = 0; i < 2; i++) { _holes[i].gameObject.SetActive(false); _rings[i].gameObject.SetActive(false); }
                return;
            }
            bool fresh = _dim == null || !_dim.gameObject.activeSelf;      // the first light opens in its place, it does not fly in
            if (_dim == null) BuildSpotlight();
            _dim.gameObject.SetActive(true);
            // the clock stands still in a lesson, so the counters make room for the sentence; the pause button (the first two) stays
            for (int i = 2; i < _hudRoot.childCount; i++) _hudRoot.GetChild(i).gameObject.SetActive(false);
            _coachHit = target.HasValue ? HintHit(target.Value) : null;
            Rect lit = _coachHit != null ? Design(_coachHit.rect())
                : _waitOn != null ? Design(new UnityEngine.Rect(_waitOn.bounds.min.x, _waitOn.bounds.min.y, _waitOn.bounds.size.x, _waitOn.bounds.size.y))
                : new Rect(target.Value.x - 40f, target.Value.y, 80f, 60f);
            lit = Grown(lit, 4f); _coachArea = Grown(lit, 8f);
            Rect order = default; bool hasOrder = false;
            foreach (var guest in _slots)
                if (guest != null && guest.arrivalId == LessonTargetArrival(_level) && guest.ticketHit != null && guest.ticketHit.active())
                { order = Design(guest.ticketHit.rect()); hasOrder = true; }
            _ringT += dt; _ringKick = Mathf.Max(0f, _ringKick - dt * 2.6f);
            for (int i = 0; i < 2; i++)
            {
                bool show = i == 0 || hasOrder;
                _holes[i].gameObject.SetActive(show); _rings[i].gameObject.SetActive(show);
                if (!show) continue;
                Rect to = i == 0 ? lit : order; float k = fresh || dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
                var at = _holeAt[i];
                _holeAt[i] = at = new Rect(Mathf.Lerp(at.x, to.x, k), Mathf.Lerp(at.y, to.y, k), Mathf.Lerp(at.width, to.width, k), Mathf.Lerp(at.height, to.height, k));
                PlaceSpot(_holes[i].transform, _holes[i].sprite, at);
                float breathe = i == 0 ? 1.5f + 1.5f * Mathf.Sin(_ringT * 5f) + 7f * _ringKick * Mathf.Abs(Mathf.Sin(_ringKick * 12f)) : 0f;
                PlaceSpot(_rings[i].transform, _rings[i].sprite, Grown(at, breathe));
                _rings[i].color = i == 0 ? Hex(0xffd93a) : new Color(1f, 1f, 1f, .9f);
            }
            Banner(_hintKey == "wait" && _waitOn == _kettle ? "ls_wait_tea" : "ls_" + _hintKey);
        }

        /// <summary>The lesson's sentence, on a cream board at the top of the screen.</summary>
        void Banner(string key)
        {
            if (key == _bannerKey) return;
            _bannerKey = key;
            if (_banner != null) { Kill(_banner.gameObject); _banner = null; }
            if (key == "" || Art("Kit/w_" + key) == null) return;
            _banner = new GameObject("lesson banner").transform; _banner.SetParent(_playRoot, false);
            var word = Spr(_banner, "Kit/w_" + key, OLesson + 4); FitCenter(word, W / 2f, 24f, 420f);
            Slice(_banner, "sheet", W / 2f, 25f, WidthOf(word) + 54f, 40f, OLesson + 3);
            Fx.Pop(_banner, .12f, .28f);
        }

        // ---------------------------------------------------------------- a word about a refused tap

        Transform _said;
        int _sayId;

        /// <summary>One short line at the foot of the screen, gone by itself.</summary>
        void Say(string key, float seconds = 1.5f)
        {
            if (!Application.isPlaying && !_reviewSay) return;
            if (_said != null) Kill(_said.gameObject);
            var group = _said = new GameObject("say").transform; group.SetParent(_playRoot, false);
            bool light = key.StartsWith("ls_");
            var word = Spr(group, "Kit/w_" + key, OLesson + 8); FitCenter(word, W / 2f, 372f, 320f);
            Slice(group, light ? "sheet" : "chip", W / 2f, 372f, WidthOf(word) + 44f, light ? 42f : 32f, OLesson + 7);
            Fx.Pop(group, .14f, .22f);
            int id = ++_sayId;
            if (!Application.isPlaying) return;       // a review picture keeps it
            Later(seconds, () => { if (_sayId != id || _said == null) return; Kill(_said.gameObject); _said = null; });
        }
        internal bool _reviewSay;

        /// <summary>Why nothing on the plates took it: there is no bread yet, or nobody's sandwich needs it.</summary>
        void SayNoRoom()
        {
            bool bread = false;
            foreach (var p in _plates) if (p.open && p.content != null && p.content.kind == Kind.Half) bread = true;
            Say(bread ? "no_fit" : "no_bread");
        }

        // ---------------------------------------------------------------- 3, 2, 1 after a pause

        float _resumeAt;
        int _countShown;
        Transform _count;

        void StartCountdown() { _resumeAt = Time.unscaledTime + 1.8f; _countShown = 0; }

        void TickCountdown()
        {
            if (_resumeAt <= 0f) return;
            if (_mode != Mode.Paused || _layer != Layer.Play) { _resumeAt = 0f; if (_count != null) Kill(_count.gameObject); return; }
            float left = _resumeAt - Time.unscaledTime;
            if (left <= 0f) { FinishCountdown(); return; }
            int n = Mathf.CeilToInt(left / .6f);
            if (n == _countShown) return;
            _countShown = n;
            if (_count != null) Kill(_count.gameObject);
            _count = Number(_playRoot, n.ToString(), W / 2f, 128f, OLesson + 4, 92f);
            Fx.Pop(_count, .35f, .3f);
            Sound.Play("tick", .6f, 0f); Haptics.Play(Haptics.Kind.Light);
        }

        void FinishCountdown()
        {
            _resumeAt = 0f;
            if (_count != null) { Kill(_count.gameObject); _count = null; }
            if (_mode != Mode.Paused) return;
            _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true);
        }

        bool _awake;
        /// <summary>The phone must not dim or lock in the middle of a shift, even while the player only watches a pan.</summary>
        void KeepAwake(bool on)
        {
            if (_awake == on) return;
            _awake = on; Screen.sleepTimeout = on ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        // ---------------------------------------------------------------- something new can be bought

        static bool CanBuyUpgrade()
        {
            foreach (var def in Upgrades.All)
            {
                int rank = Upgrades.Level(def.key);
                if (System.Array.IndexOf(ShopKeys, def.key) >= 0 && rank < def.prices.Length && !Upgrades.Pending(def) && Save.Coins >= def.prices[rank]) return true;
            }
            return false;
        }
    }
}
