using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The one bar at the top of the play screen (today's goal, the customers still to come or the clock, and the
    /// back-to-back lamps), the round cook timers, the goal card a day opens with and the stamp it ends on.
    /// </summary>
    public sealed partial class Game
    {
        // ---------------------------------------------------------------- what the day asks for

        int _dishes, _likes, _coinsAir, _goalAir;      // the last two are on their way to the bar: earned, but not shown yet
        bool _broken, _bonus;                          // today's rule was broken; the extra minute is running

        bool Aims(Aim aim) => _variant == PlayVariant.Story && _def.aim == aim;
        bool Timed => _variant == PlayVariant.Rush || (_variant == PlayVariant.Story && (_def.clock > 0f || _bonus));
        int Progress => _variant != PlayVariant.Story ? _fed : _def.aim == Aim.Coins ? _coins : _def.aim == Aim.Dishes ? _dishes : _likes;
        int Target => _variant == PlayVariant.Rush ? 12 : _variant == PlayVariant.Endless ? 0 : _def.target;
        bool Reached => Progress >= Target;

        /// <summary>Something today's rule forbids has happened: the day ends there.</summary>
        void Break(Rule rule)
        {
            if (_variant != PlayVariant.Story || _def.rule != rule || _broken || _endAt >= 0f || _mode != Mode.Playing) return;
            _broken = true;
            _endAt = _clock + 1.7f;
            if (_ruleBadge != null) { Fx.Pop(_ruleBadge.transform, .5f, .5f); Kick(_ruleBadge); }
            Sound.Play("wrong", .8f, 0f);
            Haptics.Play(Haptics.Kind.Fail);
            LaterInShift(.35f, () => Stamp("end_rule"));
        }

        // ---------------------------------------------------------------- the bar

        const float BarX = 422f, HudY = 30f, BarW = 392f, BarLeft = BarX - BarW / 2f;
        const float GoalX = BarLeft + 21f, SlotLeft = BarLeft + 39.5f, SlotW = 139f, SlotMid = SlotLeft + SlotW / 2f;
        const float NextX = BarLeft + 211f, NextNumX = BarLeft + 247f, DialX = BarLeft + 295f, PipX = BarLeft + 317f, PipGap = 15.5f;
        const float PauseX = 811f, CoinPillX = BarX + BarW / 2f + 58f, RuleX = BarLeft - 26f;

        SpriteRenderer _goalIcon, _goalFill, _nextIcon, _coinPill, _coinPillIcon, _ruleBadge;
        SpriteRenderer[] _pips;
        Dial _comboDial;
        Transform _goalNum, _nextNum, _coinNum;
        string _goalText, _nextText, _coinText;
        float _fillShown, _fillAt;

        void BuildHud()
        {
            // the pause button first: a lesson hides everything after these two
            var pause = Center(Spr(_hudRoot, null, OHud), PauseX, HudY, 1f);
            pause.sprite = RoundButtonSprite();
            Center(pause, PauseX, HudY, (RoundBtnOut + 16f) * .9f);
            Center(Spr(_hudRoot, "UI/icon_pause", OHud + 1), PauseX, HudY, (RoundBtnSize + 2f * RoundBtnBorder) * .54f);
            AddHit(Layer.Play, PauseX - 28f, HudY - 27f, 56f, 54f, Pause, () => _mode == Mode.Playing, 5);

            Center(Spr(_hudRoot, "Kit/hud_bar", OHud), BarX, HudY + 2f, 50f);
            _goalFill = Slice(_hudRoot, "hud_fill", SlotMid, HudY, SlotW, 18f, OHud + 1);
            _goalIcon = Spr(_hudRoot, "UI/icon_coin", OHud + 3);
            _nextIcon = Spr(_hudRoot, "Kit/hud_guest", OHud + 2);
            _comboDial = MakeDial(_hudRoot, DialX, HudY, 23f, OHud + 1);
            _pips = new SpriteRenderer[5];
            for (int i = 0; i < 5; i++) _pips[i] = Center(Spr(_hudRoot, "Kit/hud_pip", OHud + 2), PipX + i * PipGap, HudY, 18f);
            _coinPill = Center(Spr(_hudRoot, "Kit/hud_coins", OHud), CoinPillX, HudY + 2f, 42f);
            _coinPillIcon = Center(Spr(_hudRoot, "UI/icon_coin", OHud + 2), CoinPillX - 28f, HudY, 23.4f);
            _ruleBadge = Spr(_hudRoot, "Kit/rule_burn", OHud);
        }

        static string AimIcon(Aim aim) => aim == Aim.Coins ? "UI/icon_coin" : aim == Aim.Dishes ? "Sandwich/plate_foul" : "Kit/mood_heart";
        static string RuleIcon(Rule rule) => rule == Rule.NoBurn ? "Kit/rule_burn" : rule == Rule.NoBin ? "Kit/rule_bin" : "Kit/rule_loss";

        /// <summary>Lays the bar out for the day that starts: its goal, its rule, its clock.</summary>
        void ResetHud()
        {
            bool story = _variant == PlayVariant.Story;
            _goalIcon.sprite = Art(story ? AimIcon(_def.aim) : "Web/result-smile");
            float tall = story && _def.aim == Aim.Dishes ? 24f : 31f;
            Center(_goalIcon, GoalX, HudY - 1f, tall);
            if (story && _def.aim == Aim.Dishes) FitFood(_goalIcon, GoalX, HudY - 1f, 44f, 26f);
            HudParts();
            if (story && _def.rule != Rule.None) { _ruleBadge.sprite = Art(RuleIcon(_def.rule)); Center(_ruleBadge, RuleX, HudY + 1f, 40f); }
            _goalText = _nextText = _coinText = null; _shownSeconds = -1;
            _fillShown = _fillAt = 0f;
            RefreshHud(); RefreshClock(); ShowCombo(); FillGoal(0f);
        }

        /// <summary>The purse is there only when the goal is something else, the badge only on a day with a rule.</summary>
        void HudParts()
        {
            bool purse = !Aims(Aim.Coins);
            _coinPill.gameObject.SetActive(purse); _coinPillIcon.gameObject.SetActive(purse);
            _ruleBadge.gameObject.SetActive(_variant == PlayVariant.Story && _def.rule != Rule.None);
        }

        void Swap(ref Transform number, ref string shown, string text, float cx, float size, bool pop)
        {
            if (shown == text) return;
            bool first = shown == null;
            shown = text;
            if (number != null) Kill(number.gameObject);
            number = text == "" ? null : Number(_hudRoot, text, cx, HudY, OHud + 3, size, false, true);
            if (pop && !first && number != null) Fx.Pop(number, .22f, .25f);
        }

        void RefreshHud()
        {
            if (_goalFill == null || _def == null) return;
            int air = Aims(Aim.Coins) ? _coinsAir : _goalAir, shown = Mathf.Max(0, Progress - air), target = Target;
            Swap(ref _goalNum, ref _goalText, target > 0 ? shown + "/" + target : shown.ToString(), SlotMid, 17f, true);
            _fillAt = target > 0 ? Mathf.Clamp01((float)shown / target) : 0f;
            Swap(ref _coinNum, ref _coinText, Aims(Aim.Coins) ? "" : Mathf.Max(0, _coins - _coinsAir).ToString(), CoinPillX + 9f, 17f, true);
        }

        void FillGoal(float dt)
        {
            _fillShown = dt <= 0f ? _fillAt : Mathf.Lerp(_fillShown, _fillAt, 1f - Mathf.Exp(-9f * dt));
            bool on = _fillShown > .004f;
            _goalFill.enabled = on;
            if (!on) return;
            float w = Mathf.Max(18f, SlotW * _fillShown);
            _goalFill.size = new Vector2((w + 3f) * U, 21f * U);
            _goalFill.transform.localPosition = D(SlotLeft + w / 2f, HudY);
        }

        Vector3 HudGoalAt() => _hudRoot.TransformPoint(D(GoalX, HudY));
        Vector3 HudCoinsAt() => _hudRoot.TransformPoint(Aims(Aim.Coins) ? D(GoalX, HudY) : D(CoinPillX - 28f, HudY));

        void GoalPop()
        {
            RefreshHud();
            Fx.Pop(_goalIcon.transform, .22f, .22f);
            Sound.Play("tap", .5f);
        }

        void CoinsPop(bool last)
        {
            RefreshHud();
            Fx.Pop((Aims(Aim.Coins) ? _goalIcon : _coinPillIcon).transform, .2f, .2f);
            Sound.Play("coin", last ? .5f : .28f);
            if (last) Haptics.Play(Haptics.Kind.Light);
        }

        /// <summary>"+17" just under the bar, as the coins drop into it.</summary>
        void Worth(int amount)
        {
            if (_hudRoot == null || !_hudRoot.gameObject.activeInHierarchy || _mode != Mode.Playing) return;
            var g = new GameObject("worth").transform; g.SetParent(_hudRoot, false);
            Number(g, "+" + amount, (Aims(Aim.Coins) ? GoalX : CoinPillX - 28f) + 14f, HudY + 27f, OHud + 6, 25f, true);
            Fx.SpringIn(g, .2f, .5f); Fx.FloatAway(g, -.08f, .9f);
        }

        int _shownSeconds = -1;

        /// <summary>The middle of the bar: seconds on a clock day, otherwise how many customers are still to be served.</summary>
        void RefreshClock()
        {
            bool endless = _variant == PlayVariant.Endless;
            int s = Mathf.CeilToInt(Mathf.Max(0f, _timeLeft));
            string icon = endless ? "Kit/mood_heart" : Timed ? "UI/icon_clock" : "Kit/hud_guest";
            string text = endless ? Mathf.Max(0, 3 - _angry).ToString() : Timed ? s / 60 + ":" + (s % 60).ToString("00") : Mathf.Max(0, _def.total - _fed - _angry).ToString();
            if (_nextText != text)
            {
                _nextIcon.sprite = Art(icon);
                Center(_nextIcon, NextX, HudY - .5f, endless ? 22f : Timed ? 28f : 29f);
            }
            Swap(ref _nextNum, ref _nextText, text, NextNumX, 17f, !Timed);
            if (!Timed || s == _shownSeconds) return;
            _shownSeconds = s;
            bool low = _mode == Mode.Playing && s <= 10 && s > 0 && _endAt < 0f;
            if (_nextNum != null) foreach (var digit in _nextNum.GetComponentsInChildren<SpriteRenderer>()) digit.color = low ? new Color(1f, .5f, .4f, 1f) : Color.white;
            if (low) { Sound.Play("tick", 0.6f, 0f); Fx.Pop(_nextIcon.transform, 0.2f, 0.25f); }
        }

        void ShowCombo()
        {
            if (_pips == null) return;
            for (int i = 0; i < 5; i++)
            {
                bool on = i < _streak;
                if (on && !_pips[i].enabled) Fx.Pop(_pips[i].transform, .5f, .3f);
                _pips[i].enabled = on;
            }
            if (_streak == 0) _comboDial.Set(0f, Orange);
        }

        /// <summary>Every frame of play: the fill slides to its value and the combo's time runs down.</summary>
        void TickHud(float dt)
        {
            FillGoal(dt);
            if (_streak <= 0) return;
            float left = 1f - (_clock - _lastServe) / ComboGap;
            if (left <= 0f) { _streak = 0; ShowCombo(); return; }
            _comboDial.Set(left, left < .3f ? Red : Orange);
        }

        // ---------------------------------------------------------------- round timers

        const int DialSteps = 60;
        static readonly System.Collections.Generic.Dictionary<int, Sprite> _slices = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>A white slice of a disc, clockwise from the top, tinted where it is used.</summary>
        static Sprite SliceOf(int step)
        {
            if (_slices.TryGetValue(step, out var have) && have != null) return have;
            const int n = 72; const float r = 33f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float full = step / (float)DialSteps * 2f * Mathf.PI;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int inside = 0;
                    for (int k = 0; k < 9; k++)
                    {
                        float dx = x + (k % 3 + .5f) / 3f - n / 2f, dy = y + (k / 3 + .5f) / 3f - n / 2f;
                        if (dx * dx + dy * dy > r * r) continue;
                        float a = Mathf.Atan2(dx, dy); if (a < 0f) a += 2f * Mathf.PI;
                        if (step >= DialSteps || a <= full) inside++;
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(inside * 255 / 9));
                }
            tex.SetPixels32(px); tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new UnityEngine.Rect(0f, 0f, n, n), new Vector2(.5f, .5f), n / (28f * U), 0, SpriteMeshType.FullRect);
            _slices[step] = sprite;
            return sprite;
        }

        /// <summary>A little clock face that fills while something cooks; ready food turns it orange and red fills it until it burns.</summary>
        sealed class Dial
        {
            public Transform root;
            public SpriteRenderer slice, waiting, flame;    // the last two only on pans whose food can burn
            public float size;
            int _step = -1;
            Color _colour;
            public void Place(float cx, float cy) => root.localPosition = D(cx, cy);
            public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
            public void Set(float t, Color colour)
            {
                int step = Mathf.Clamp(Mathf.RoundToInt(t * DialSteps), 0, DialSteps);
                if (step != _step) { _step = step; slice.enabled = step > 0; if (step > 0) slice.sprite = SliceOf(step); }
                if (colour != _colour) { _colour = colour; slice.color = colour; }
            }
            public void Burning(bool on) { if (waiting != null && waiting.enabled != on) waiting.enabled = flame.enabled = on; }
            public void Beat(float amount) => root.localScale = Vector3.one * (size / 32f * (1f + amount));
        }

        static Dial MakeDial(Transform parent, float cx, float cy, float size, int order, bool burns = false)
        {
            var d = new Dial { size = size, root = new GameObject("dial").transform };
            d.root.SetParent(parent, false);
            // the face is 32 across in its picture and stands half a unit high in it
            SpriteRenderer Part(string art, int lift) { var sr = Spr(d.root, art, order + lift); sr.transform.localPosition = new Vector3(0f, -.5f * U, 0f); return sr; }
            Part("Kit/dial", 0);
            SpriteRenderer Disc(int lift) { var sr = Spr(d.root, null, order + lift); sr.enabled = false; sr.transform.localScale = Vector3.one * .9f; return sr; }
            if (burns) { d.waiting = Disc(1); d.waiting.sprite = SliceOf(DialSteps); d.waiting.color = Hex(0xffb02e); }
            d.slice = Disc(burns ? 2 : 1);
            Part("Kit/dial_top", burns ? 3 : 2);
            if (burns) { d.flame = Part("Kit/dial_fire", 4); d.flame.enabled = false; }
            d.Beat(0f); d.Place(cx, cy);
            return d;
        }

        // ---------------------------------------------------------------- the goal card

        /// <summary>Words with a number between them, read from the right, centred on (cx, cy). Returns the width.</summary>
        float Phrase(Transform p, string before, int number, string after, float cx, float cy, int order, float digits)
        {
            var a = Word(p, before, 0f, cy, order); var b = Word(p, after, 0f, cy, order);
            var n = new GameObject("n").transform; n.SetParent(p, false);
            float wn = SheetNumber(n, number.ToString(), 0f, cy, order, digits), wa = WidthOf(a), wb = WidthOf(b), gap = digits * .34f;
            float right = cx + (wa + wn + wb + 2f * gap) / 2f;
            a.transform.localPosition += new Vector3((right - wa / 2f) * U, 0f, 0f);
            n.localPosition += new Vector3((right - wa - gap - wn / 2f) * U, 0f, 0f);
            b.transform.localPosition += new Vector3((right - wa - wn - 2f * gap - wb / 2f) * U, 0f, 0f);
            return wa + wn + wb + 2f * gap;
        }

        /// <summary>«الحسين، يوم 3» in white, centred.</summary>
        float DayName(Transform p, float cx, float cy, int order)
        {
            var prefix = Spr(p, "Text/day_prefix_" + Mathf.Clamp(_def.hood + 1, 1, LevelDef.Hoods), order);
            var num = Number(p, LevelDef.Local(_level).ToString(), 0f, cy - 1f, order, 19f, false, true);
            float nw = GroupWidth(num), ph = prefix.sprite == null ? 0f : prefix.sprite.rect.height / 4f * 1.08f, pw = prefix.sprite == null ? 0f : prefix.sprite.rect.width / 4f * 1.08f;
            float left = cx - (nw + 5f + pw) / 2f;
            Center(prefix, left + nw + 5f + pw / 2f, cy + 3f, ph);
            num.localPosition += new Vector3((left + nw / 2f) * U, 0f, 0f);
            return nw + 5f + pw;
        }

        /// <summary>
        /// The day opens with what it wants: عم إبراهيم comes up with a card, it stays two seconds and leaves by itself,
        /// or at once with a tap.
        /// </summary>
        void GoalCard(Action then)
        {
            TakeDownPanel();
            _mode = Mode.Intro;
            _panel = new GameObject("goal card").transform; _panel.SetParent(_overlayRoot, false);
            _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            var shade = Spr(p, null, OPanel - 2);
            shade.sprite = Sprite.Create(Texture2D.whiteTexture, new UnityEngine.Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 4f);
            Stretch(shade, W / 2f, H / 2f, W + 1200f, H + 1200f); shade.color = new Color(.05f, .03f, .12f, .62f);

            var card = new GameObject("card").transform; card.SetParent(p, false);
            bool rule = _def.rule != Rule.None, likes = _def.aim == Aim.Likes;
            float more = likes ? 24f : 0f;       // a line on how to please somebody
            const float cx = 492f; float h = (rule ? 216f : 172f) + more, cy = 200f, top = cy - h / 2f;
            Slice(card, "sheet", cx, cy, 428f, h, OPanel);
            var name = new GameObject("day").transform; name.SetParent(card, false);
            float nameW = DayName(name, cx, top - 7f, OPanel + 6);
            Slice(card, "title", cx, top - 6f, nameW + 52f, 45f, OPanel + 5);
            Slice(card, "card", cx, top + 76f + more / 2f, 392f, 92f + more, OPanelItem);
            Word(card, "gl_today", cx, top + 45f, OPanelItem + 1);
            bool few = _def.target <= 10;
            string a = _def.aim == Aim.Coins ? "gl_coins_a" : _def.aim == Aim.Dishes ? "gl_dishes_a" : "gl_likes_a";
            string b = _def.aim == Aim.Coins ? "gl_coins_b" : _def.aim == Aim.Dishes ? (few ? "gl_dishes_few" : "gl_dishes_many") : few ? "gl_likes_few" : "gl_likes_many";
            var big = new GameObject("goal").transform; big.SetParent(card, false);
            float wide = Phrase(big, a, _def.target, b, cx - 24f, top + 86f, OPanelItem + 1, 27f);
            var icon = Spr(card, AimIcon(_def.aim), OPanelItem + 1);
            if (_def.aim == Aim.Dishes) FitFood(icon, cx + wide / 2f + 9f, top + 85f, 62f, 40f); else Center(icon, cx + wide / 2f + 6f, top + 84f, 40f);
            if (likes) Word(card, "gl_likes_how", cx, top + 121f, OPanelItem + 1, 370f);
            var small = new GameObject("how long").transform; small.SetParent(card, false);
            float row = top + 143f + more, w2;
            if (_def.clock > 0f) w2 = Phrase(small, "gl_clock_a", Mathf.RoundToInt(_def.clock), "gl_clock_b", cx - 14f, row, OPanelItem + 1, 16f);
            else w2 = Phrase(small, "gl_guests_a", _def.total, _def.total <= 10 ? "gl_guests_few" : "gl_guests_many", cx - 14f, row, OPanelItem + 1, 16f);
            Center(Spr(card, _def.clock > 0f ? "UI/icon_clock" : "Kit/hud_guest", OPanelItem + 1), cx + w2 / 2f + 4f, row, 27f);
            if (rule)
            {
                var line = Word(card, _def.rule == Rule.NoBurn ? "gl_no_burn" : _def.rule == Rule.NoBin ? "gl_no_bin" : "gl_no_loss", cx - 20f, top + 184f + more, OPanelItem + 1);
                Center(Spr(card, RuleIcon(_def.rule), OPanelItem + 1), cx + WidthOf(line) / 2f + 4f, top + 184f + more, 42f);
            }
            // it is the same man, so the one behind the counter steps out while he holds the card
            var host = Center(Spr(p, "Web/host", OPanel + 8), 176f, 262f, 292f);
            _cook.enabled = _robe.enabled = _ladleFront.enabled = false;

            bool gone = false;
            void Close()
            {
                if (gone || _panel != p) return;
                gone = true;
                _hits.RemoveAll(x => x.layer == Layer.Panel);
                _panel = null; _panelBody = null;
                _layer = Layer.Play; _mode = Mode.Playing;
                Slide(host.transform, 0f, -3.4f, .24f, () => _cook.enabled = _robe.enabled = _ladleFront.enabled = true);      // back behind the counter
                float t = 0f; var from = shade.color;
                Fx.ShrinkAway(card, .2f);
                Fx.Run(dt => { if (p == null) return false; t += dt; shade.color = new Color(from.r, from.g, from.b, from.a * (1f - Mathf.Clamp01(t / .24f))); if (t < .26f) return true; Kill(p.gameObject); return false; });
                then();
            }
            AddHit(Layer.Panel, -600f, -600f, W + 1200f, H + 1200f, () => { Sound.Play("button", ClickVolume); Close(); }, null, 1);
            if (!Application.isPlaying && ReviewNow < 0f) return;       // the picture tool keeps it up
            Slide(host.transform, -3.4f, 0f, .34f, null);
            Fx.SpringIn(card, .38f, .3f);
            Sound.Play("whoosh", .5f);
            Later(2.5f, Close);
        }

        /// <summary>Moves something up or down from one offset to another (world units), with a small overshoot on the way in.</summary>
        static void Slide(Transform tr, float from, float to, float dur, Action done)
        {
            var home = tr.localPosition - new Vector3(0f, 0f, 0f); float t = 0f;
            tr.localPosition = home + new Vector3(0f, from, 0f);
            Fx.Run(dt =>
            {
                if (tr == null) return false;
                t += dt; float k = Mathf.Clamp01(t / dur);
                tr.localPosition = home + new Vector3(0f, Mathf.LerpUnclamped(from, to, to > from ? Fx.EaseOutBack(k) : k * k), 0f);
                if (k < 1f) return true;
                done?.Invoke(); return false;
            });
        }

        Transform _stamp;

        /// <summary>The word a day ends on, stamped over the kitchen before the result comes up.</summary>
        void Stamp(string word)
        {
            if (_stamp != null) Kill(_stamp.gameObject);
            var g = _stamp = new GameObject("stamp").transform; g.SetParent(_playRoot, false);
            var line = Word(g, word, W / 2f, 150f, OLesson + 9);
            Slice(g, "title", W / 2f, 151f, WidthOf(line) + 64f, 52f, OLesson + 8);
            Fx.SpringIn(g, .32f, 1.9f);
            Sound.Play("whoosh", .5f);
            Haptics.Play(Haptics.Kind.Medium);
            if (!Application.isPlaying && ReviewNow < 0f) return;
            Later(1.5f, () => { if (g != null) Fx.ShrinkAway(g, .2f); });
        }
    }
}
