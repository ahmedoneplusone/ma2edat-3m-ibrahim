using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Tea. The kettle boils on the hob and whistles when it is done, then it is poured: glasses fly over and land on their
    /// own two places on the table, between the bread and the bottles. A tap on a glass hands it to the first customer who
    /// asked for tea. The bigger cart may boil the next round while there are still glasses on the table.
    /// </summary>
    public sealed partial class Game
    {
        const float TeaX = 796.4f;
        const float GlassY = 254f, GlassH = 41f, GlassW = GlassH * 389f / 404f;
        const float GlassFlight = .3f, PourDelay = .26f, PourGap = .17f;      // the whistle is heard first, then the glasses come

        /// <summary>One place on the table for a glass of tea.</summary>
        sealed class TeaGlass
        {
            public SpriteRenderer art, shade;
            public float x, air;               // air: seconds until it stands on the table
            public bool there;
        }
        readonly TeaGlass[] _glasses = new TeaGlass[2];
        SpriteRenderer _lid;
        float _whistle;
        string _kettleShown;

        /// <summary>The glasses on the table, those still in the air too.</summary>
        int Cups { get { int n = 0; foreach (var g in _glasses) if (g != null && g.there) n++; return n; } }
        TeaGlass ReadyGlass() { foreach (var g in _glasses) if (g.there && g.air <= 0f) return g; return null; }
        /// <summary>The kettle boils or is being poured: there is nothing to tap yet.</summary>
        bool TeaOnItsWay => ReadyGlass() == null && (KettleBoils || _reserve.Full || Cups > 0);
        bool KettleBoils => _heat > 0f || _reserve.Remaining > 0f;
        bool KettleSteams => _whistle > 0f || _reserve.Full || (_heat > 0f && _heat < Upgrades.TeaTime * .55f)
            || (_reserve.Remaining > 0f && _reserve.Remaining < Upgrades.TeaTime * .55f);

        // the second upgrade brings the bigger kettle that pours two
        bool BigKettle => Upgrades.TeaBatch > 1;
        float TeaHeight => (BigKettle ? 71f : 63f) * HobFrontK;
        float TeaY => HobFront + 11f * HobFrontK - TeaHeight * .47f;
        float TeaScale => TeaHeight / 89.09f;

        void BuildTea()
        {
            _lid = Spr(_kit, "Web/kettle_lidOnly", OStation + Front + 2);
            _kettle = Stretch(Spr(_kit, "Web/kettle", OStation + Front + 1), TeaX, TeaY, TeaHeight, TeaHeight);
            AddHit(Layer.Play, TeaX - 42f, HobFront - 58f, 84f, 82f, TapKettle, () => _def != null && _def.tea, 1);
            for (int i = 0; i < _glasses.Length; i++)
            {
                var g = _glasses[i] = new TeaGlass { x = i == 0 ? 230f : 273f };
                g.art = Fit(Spr(_kit, "Web/tea", OStation + 1), g.x, GlassY, GlassW, GlassH);
                g.shade = Stretch(Spr(_kit, "Kit/shade", OStation), g.x, GlassY + GlassH * .42f, GlassW * 1.05f, GlassW * .26f);
                AddHit(Layer.Play, g.art, () => TapGlass(g), () => g.there && g.air <= 0f, 2, 1.5f);
            }
        }

        void ResetTea()
        {
            _reserve = new ReserveKettle();
            _whistle = 0f; _kettleShown = null;
            SetCups(0);
        }

        /// <summary>Puts glasses straight on the table, with no kettle and no flight.</summary>
        void SetCups(int cups)
        {
            for (int i = 0; i < _glasses.Length; i++) { _glasses[i].there = i < cups; _glasses[i].air = 0f; }
            DrawGlasses();
        }

        /// <summary>The kettle whistles, and its tea lands on the table glass by glass.</summary>
        void Pour(int cups)
        {
            for (int i = 0; i < _glasses.Length; i++) { _glasses[i].there = i < cups; _glasses[i].air = PourDelay + GlassFlight + i * PourGap; }
            _whistle = .75f;
            Sound.Play("whistle", .3f, 0f);
            RefreshSupplies();
            Fx.Pop(_kettle.transform, .1f);
            DrawGlasses();
        }

        void DrawGlasses()
        {
            foreach (var g in _glasses)
            {
                bool shown = g.there && g.air < GlassFlight;
                g.art.gameObject.SetActive(shown);
                g.shade.gameObject.SetActive(g.there && g.air <= 0f);
                if (!shown) continue;
                g.art.sortingOrder = g.air > 0f ? OBubble - 3 : OStation + 1;
                if (g.air <= 0f) continue;
                float k = 1f - g.air / GlassFlight, size = Mathf.Lerp(.45f, 1f, k);
                Fit(g.art, Mathf.Lerp(TeaX - 24f, g.x, k), Mathf.Lerp(TeaY - 4f, GlassY, k) - 62f * Mathf.Sin(k * Mathf.PI), GlassW * size, GlassH * size);
            }
        }

        void TickTea(float dt)
        {
            if (_reserve.Remaining > 0f)
            {
                bool ready = _reserve.Tick(dt);
                _teaBar.Set(1f - _reserve.Remaining / Upgrades.TeaTime, Cooked);
                if (ready) { RefreshSupplies(); Sound.Play("ready", .5f); }
            }
            if (_heat > 0f)
            {
                _heat = Mathf.Max(0f, _heat - dt);
                _teaBar.Set(1f - _heat / Upgrades.TeaTime, Cooked);
                if (_heat == 0f) Pour(Upgrades.TeaBatch);
            }
            int cups = Cups;
            if (_reserve.Transfer(ref cups, _heat, Upgrades.TeaBatch)) Pour(cups);
            bool air = false;
            foreach (var g in _glasses)
            {
                if (!g.there || g.air <= 0f) continue;
                air = true;
                float before = g.air;
                g.air = Mathf.Max(0f, g.air - dt);
                if (before >= GlassFlight && g.air < GlassFlight) Sound.Play("pour", .3f, 0f);
                if (g.air > 0f) continue;
                Fit(g.art, g.x, GlassY, GlassW, GlassH);
                Sound.Play("glass", .6f, 0f); Haptics.Play(Haptics.Kind.Light);
                Fx.Pop(g.art.transform, .22f, .3f);
                BeginTeaCoach();
            }
            if (air) DrawGlasses();
            _whistle = Mathf.Max(0f, _whistle - dt);
            AnimateKettle();
        }

        /// <summary>The kettle, its dial and its note, whenever something about the tea changed.</summary>
        void RefreshTea()
        {
            _teaBar.Place(TeaX - 37f * HobFrontK, HobFront - 39f * HobFrontK);
            _teaBar.Show(KettleBoils);
            _tagTea.gameObject.SetActive(_def.tea && !_coaching && !KettleBoils && Cups == 0 && _def.n <= 6);      // the first days only: boil the water
            _tagTea.sprite = Art("Text/tag_tea");
            FitCenter(_tagTea, TeaX, HobFront + 14f, 74f);
            DrawGlasses();
            AnimateKettle();
        }

        static readonly AnimationCurve LidAngle = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.19f, 7),
            new Keyframe(.32f, 1), new Keyframe(.5f, 0), new Keyframe(.72f, -8), new Keyframe(.88f, -2), new Keyframe(1, 0));

        /// <summary>The lid rattles once the water boils.</summary>
        void AnimateKettle()
        {
            bool hot = KettleSteams;
            string shown = hot + " " + TeaHeight;
            if (_kettleShown != shown)
            {
                _kettleShown = shown;
                _kettle.sprite = Art(hot ? "Web/kettle_bodyOnly" : "Web/kettle");
                Stretch(_kettle, TeaX, TeaY, TeaHeight * .95f, hot ? TeaHeight : TeaHeight * .95f);
                _lid.enabled = hot;
                Stretch(_lid, TeaX, TeaY, TeaHeight * .95f, TeaHeight);
            }
            if (!hot) return;
            float angle = LidAngle.Evaluate(Mathf.Repeat(_clock / (_whistle > 0f ? .3f : .62f), 1));
            var rot = Quaternion.Euler(0, 0, angle);
            var pivot = new Vector3(.057f, -.01f, 0) * (TeaHeight * U);
            _lid.transform.localRotation = rot;
            _lid.transform.localPosition = D(TeaX - angle * .15f, TeaY - Mathf.Abs(angle) * .38f) + pivot - rot * pivot;
        }

        void TapKettle()
        {
            if (!_def.tea || KettleBoils) return;
            if (Cups == 0)
            {
                _heat = Upgrades.TeaTime; _teaBar.Set(0, Cooked); RefreshSupplies();
                Sound.Play("kettle", .38f, 0f);
                Fx.Pop(_kettle.transform, .08f);
                return;
            }
            // tea still waits on the table: only the bigger cart boils the next round now
            if (_expanded && _reserve.Start(Upgrades.TeaTime))
            {
                _teaBar.Set(0, Cooked); RefreshSupplies();
                Sound.Play("kettle", .38f, 0f);
                Fx.Pop(_kettle.transform, .08f);
                return;
            }
            Kick(_kettle);
            foreach (var g in _glasses) if (g.there && g.air <= 0f) Fx.Pop(g.art.transform, .16f);
            Say("no_boil");
        }

        void TapGlass(TeaGlass g)
        {
            if (ServeTea(null, g)) return;
            Refuse(g.art); Say("no_tea");
        }

        /// <summary>The glass leaves the table: it is on its way to the customer.</summary>
        void TakeGlass(TeaGlass g)
        {
            g.there = false; g.air = 0f;
            RefreshSupplies();
        }

        /// <summary>Boils, pours, hands out and boils ahead by tapping only, for the cloud check. "ok" or what went wrong.</summary>
        public string TeaCheck()
        {
            var bad = new List<string>();
            void Must(bool good, string what) { if (!good) bad.Add(what); }
            PlayerPrefs.SetInt("maeda.up_plates", 2);
            Init(); StartLevel(28); ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; _shiftStarted = true;
            void Run(float seconds) { for (float t = 0f; t < seconds; t += 1f / 30f) { Fx.Step(1f / 30f); TickKitchen(1f / 30f); } }
            bool Tap(float x, float y)
            {
                Hit best = null; var w = new Vector2(x * U, (H - y) * U);
                foreach (var h in _hits) if (h.layer == Layer.Play && h.active() && h.rect().Contains(w) && (best == null || h.priority > best.priority)) best = h;
                best?.tap(); return best != null;
            }
            if (_slots[0] == null) Spawn(0);
            var guest = _slots[0]; PutAtCounter(guest);
            guest.items = new List<Item> { Item.Teas(1), LevelDef.Code("foul") }; guest.served = new bool[2]; BuildTicket(guest);
            for (int i = 1; i < _slots.Length; i++) if (_slots[i] != null) { _slots[i].items = new List<Item> { LevelDef.Code("foul") }; _slots[i].served = new bool[1]; BuildTicket(_slots[i]); }
            Must(!Tap(_glasses[0].x, GlassY) || Cups == 0, "a glass before the kettle");
            Tap(TeaX, HobFront - 10f); Must(_heat > 0f, "the kettle does not start");
            Run(Upgrades.TeaTime * .5f); Must(Cups == 0 && KettleBoils, "poured too early");
            Run(Upgrades.TeaTime * .5f + 1f);
            Must(Cups == 2 && ReadyGlass() != null && _glasses[1].air <= 0f, "two glasses do not land: " + Cups);
            Tap(TeaX, HobFront - 10f); Must(!KettleBoils && Cups == 2, "the kettle boils under waiting glasses");
            Tap(_glasses[1].x, GlassY); Must(Cups == 1 && !_glasses[1].there && guest.served[0], "the second glass is not served");
            Tap(_glasses[0].x, GlassY); Must(Cups == 1, "a glass nobody asked for leaves the table");
            _expanded = true;
            Tap(TeaX, HobFront - 10f); Must(_reserve.Remaining > 0f, "the bigger cart does not boil ahead");
            Run(Upgrades.TeaTime + .1f); Must(_reserve.Full && Cups == 1, "the next round does not wait");
            _glasses[0].there = false; Run(1f); Must(Cups == 2 && !_reserve.Full && ReadyGlass() != null, "the next round does not land");
            foreach (var g in _glasses)
                foreach (var h in _hits)
                    if (h.layer == Layer.Play && h.active() && h.priority > 2 && h.rect().Contains(new Vector2(g.x * U, (H - GlassY) * U))) bad.Add("something lies over a glass");
            return bad.Count == 0 ? "ok" : string.Join("; ", bad);
        }

        // ---------------------------------------------------------------- the lesson for the glasses

        const string TeaLessonKey = "maeda.lesson.tea";
        bool _teaCoach;                // a lesson of one step, for a player who learned tea before there were glasses
        int _teaGuest = -1;
        internal bool _reviewTeaCoach;

        void RememberTea() { PlayerPrefs.SetInt(TeaLessonKey, 1); PlayerPrefs.Save(); }

        /// <summary>The customer the running lesson is about.</summary>
        bool LessonGuest(Customer c) => c != null && c.arrivalId == (_teaCoach ? _teaGuest : LessonTargetArrival(_level));

        /// <summary>
        /// The second day teaches tea from the kettle to the customer. Whoever is past that day sees the glass once, the
        /// first time one lands while somebody waits for it.
        /// </summary>
        void BeginTeaCoach()
        {
            if (!Application.isPlaying && !_reviewTeaCoach) return;
            if (_coaching || _mode != Mode.Playing || _layer != Layer.Play || PlayerPrefs.GetInt(TeaLessonKey, 0) == 1) return;
            var guest = OldestWanting(o => o.kind == Kind.Tea, out _);
            if (guest == null) return;
            _teaCoach = true; _teaGuest = guest.arrivalId;
            BeginCoach();
        }
    }
}
