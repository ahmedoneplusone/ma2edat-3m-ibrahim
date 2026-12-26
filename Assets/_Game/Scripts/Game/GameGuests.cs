using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Maeda
{
    /// <summary>
    /// The customers: they stroll in from either side of the street, stop at their place, and their order pops out of
    /// their mouth on a tall card to their left. A served plate flies onto its line of the card and is ticked off there;
    /// a finished order gets a smile and a thank-you, leaves coins on the counter and walks on. Everybody is moved every frame (GaitRig).
    /// </summary>
    public sealed partial class Game
    {
        sealed class Customer
        {
            public int slot, gaitId, paid, arrivalId, way = 1;      // way: 1 walks to the right, -1 to the left
            public GaitRig rig;
            public Transform body, ticket;
            public float clock, step, yaw = 1f, effort = 1f, pace, nerves, speechStart;
            public Hit recipeHit, ticketHit;
            public float ticketTop;
            public Vector2 mouth;                 // the tip of the card's tail
            public WaitBar patienceBar;
            public SpriteRenderer like;
            public bool liked = true;
            public List<Item> items;
            public bool[] served, landed;
            public Vector2[] cell;                // where each item sits on the card
            public List<SpriteRenderer>[] food;
            public float patience, patienceMax, x, targetX, leaveT, waiting, reached;
            public bool here, leaving, happy, spoke, gift, driver, ticketGone, pleased;
            public int earned;
            public string voice;
            public int lastFoot = -1;
            public float talkUntil;
            public SpriteRenderer emote;
            public string emoteKind = "";
            public float emoteUntil, emoteBorn;
            public bool Done { get { foreach (bool s in served) if (!s) return false; return true; } }
        }

        // The figure is 112 design units tall and drawn at 1.13, so a head stands about 127 units over the counter line.
        const float CustomerScale = 1.13f;
        const int MaxSlots = 4;
        const float Stroll = 215f, Stride = 118f;      // design units a second, and to one full stride
        const float Flight = .36f;                     // a plate's way to the card
        // The row between عم إبراهيم and the right edge, shared equally by the places. Each place is a card, then its customer.
        const float RowLeft = 168f, RowWidth = 676f, GuestRoom = 90f, TicketFoot = 172f;
        static readonly int[] Faces = { 6, 7, 8, 0, 9, 1, 10, 2, 11, 3, 4, 5 };

        int _arrived, _burnt;
        readonly float[] _freeAt = new float[MaxSlots];
        readonly Customer[] _slots = new Customer[MaxSlots];
        readonly List<Customer> _leaving = new List<Customer>();
        float _nextSpawn;
        float _clock, _streetClock;

        float TicketWidth => _def.slots > 3 ? 74f : 88f;
        float TicketLeft(int slot)
        {
            float cell = RowWidth / _def.slots;
            return RowLeft + cell * slot + (cell - TicketWidth - GuestRoom) / 2f;
        }
        float GuestX(int slot) => TicketLeft(slot) + TicketWidth + 47f;

        /// <summary>The places in the order they fill: the middle of the counter first.</summary>
        internal static int[] FillOrder(int slots) => slots >= 4 ? new[] { 1, 2, 0, 3 } : slots == 3 ? new[] { 1, 0, 2 } : slots == 2 ? new[] { 0, 1 } : new[] { 0 };

        /// <summary>How far past the design's sides a customer must be to be off the screen, on this phone's shape.</summary>
        float OffScreen => _cam == null ? 80f : Mathf.Max(0f, _cam.orthographicSize * _cam.aspect / U - W / 2f) + 80f;

        void Spawn(int slot)
        {
            var c = new Customer { slot = slot, items = _def.RandomOrder() };
            int id = _arrived++;
            c.arrivalId = id;
            var visitor = _def.VisitorAt(id);
            c.gift = visitor == Visitor.Gift;
            c.driver = visitor == Visitor.Driver;
            if (c.gift || c.driver) c.items = new List<Item> { Item.Half(c.gift ? Fill.Foul : Fill.Fries) };
            c.gaitId = c.gift ? 13 : c.driver ? 12 : Faces[(id + _def.n - 1) % Faces.Length];
            // Regulars and special occasions bring familiar orders without replacing a featured-dish ticket.
            if (_def.n >= 25 && id % 5 != 0 && visitor == Visitor.None)
            {
                if (c.gaitId == 6 || c.gaitId == 0) c.items = new List<Item> { Item.Half(Fill.Foul) };
                if (c.gaitId == 8) c.items = new List<Item> { Item.Half(Fill.Fries) };
                if (c.gaitId == 11 || (_def.occasion == Occasion.Workshop && id % 3 == 1))
                    c.items = new List<Item> { Item.Half(Fill.Foul), Item.Half(Fill.Fries) };
                if (_def.occasion == Occasion.Ramadan && id % 3 == 1)
                    c.items = new List<Item> { Item.Half(Fill.Foul | Fill.Egg), Item.Teas(1) };
            }
            c.voice = "v" + c.gaitId;
            c.clock = Random.Range(0f, 6f);
            c.served = new bool[c.items.Count];
            int toppings = (int)c.items[0].top, extras = 0;
            while (toppings > 0) { extras++; toppings &= toppings - 1; }
            float patience = _def.patience * (c.driver ? .78f : 1f) + 4 * (c.items.Count - 1)
                + extras * 1.5f + (_def.n == 1 ? 12 : 0);
            c.patienceMax = c.gift ? 0 : patience * (c.gaitId == 10 ? .92f : c.gaitId == 2 ? 1.16f : 1);
            if (!c.gift && _variant == PlayVariant.Endless) c.patienceMax = Mathf.Max(12f, c.patienceMax - id / 4);
            if (!c.gift && _variant == PlayVariant.Rush)
                c.patienceMax = Mathf.Max(12f, c.patienceMax - (GameModes.Wave(60f - _timeLeft) - 1) * 3f);
            c.patience = c.patienceMax;

            c.targetX = GuestX(slot);
            // mostly from the nearer side, but not always, or the street would look like two queues
            bool left = c.targetX < RowLeft + RowWidth / 2f;
            if (Random.value < .3f) left = !left;
            c.way = left ? 1 : -1;
            c.x = left ? -OffScreen : W + OffScreen;
            c.body = new GameObject("guest " + c.gaitId).transform;
            c.body.SetParent(_playRoot, false);
            c.rig = new GaitRig(c.body, c.gaitId, OCustomer);
            c.ticket = new GameObject("ticket").transform;
            c.ticket.SetParent(_playRoot, false);
            BuildTicket(c);
            c.ticket.gameObject.SetActive(false);   // it pops out when they reach the counter
            Pose(c);
            _slots[slot] = c;
            RefreshKitchen();
        }

        /// <summary>Puts the figure where the customer is, in the pose of this moment.</summary>
        void Pose(Customer c)
        {
            if (c.body == null) return;
            var pose = GaitPose.At(new GaitPose.Input
            {
                id = c.gaitId, clock = c.clock, yaw = c.yaw, step = c.step, effort = c.effort, nerves = c.nerves,
                speech = Now < c.talkUntil ? Mathf.Repeat(c.clock - c.speechStart, 1.1f) : -1f,
                thanks = c.leaving && c.happy && c.leaveT >= 0f ? c.leaveT : -1f,
                anger = c.leaving && !c.happy ? c.leaveT : -1f,
                greet = c.here ? _clock - c.reached : -1f,
            });
            c.rig.Show(pose, c.leaving && !c.happy ? new Color(1f, .82f, .78f, 1f) : Color.white);
            c.rig.Order = !c.here ? OCustomer : c.leaving && c.effort > 0f ? OCustomer + 1 : OCustomer + 2;    // walkers pass behind
            c.body.localPosition = D(c.x, CustomerFeet) + new Vector3(0f, 0f, -GaitRig.Between * (c.arrivalId % 12));
            c.body.localScale = new Vector3(CustomerScale * c.way, CustomerScale, 1f);
        }

        /// <summary>For the picture tool and the tests: this customer is already standing at the counter.</summary>
        void PutAtCounter(Customer c)
        {
            c.x = c.targetX; c.yaw = c.effort = 0f; c.here = true; c.reached = _clock - 2f;
            c.ticket.gameObject.SetActive(true);
            Pose(c);
        }

        /// <summary>A mark over the head: dots while ordering, a heart after a dish, a drop when patience halves, anger near the end.</summary>
        void UpdateEmote(Customer c)
        {
            string want = "";
            if (Now < c.emoteUntil) want = c.emoteKind;
            else if (c.patienceMax > 0f)
            {
                float t = c.patience / c.patienceMax;
                want = t < 0.25f ? "angry" : t < 0.45f ? "sweat" : "";
            }
            if (want != c.emoteKind || (want != "" && c.emote == null))
            {
                if (c.emote != null) Kill(c.emote.gameObject);
                c.emote = null;
                c.emoteKind = want;
                if (want != "")
                {
                    c.emote = Spr(_playRoot, "Kit/mood_" + want, OBubble - 2);
                    c.emoteBorn = Now;
                }
            }
            if (c.emote == null) return;
            // over the shoulder away from the card, clear of the face and of the next customer's card
            float bob = Mathf.Sin(Now * (c.emoteKind == "angry" ? 9f : 4f)) * 1.6f;
            float pop = Mathf.LerpUnclamped(0.3f, 1f, Fx.EaseOutBack(Mathf.Clamp01((Now - c.emoteBorn) / 0.25f)));
            Center(c.emote, c.x + 33f, 78f + bob, 24f * pop);
        }

        void Emote(Customer c, string kind, float seconds)
        {
            c.emoteKind = "";
            c.emoteUntil = Now + seconds;
            if (c.emote != null) Kill(c.emote.gameObject);
            c.emote = Spr(_playRoot, "Kit/mood_" + kind, OBubble - 2);
            c.emoteKind = kind;
            c.emoteBorn = Now;
            UpdateEmote(c);
        }

        void ClearCustomerSpeech()
        {
            foreach (var guest in _slots) if (guest != null) guest.talkUntil = 0f;
            foreach (var guest in _leaving) if (guest != null) guest.talkUntil = 0f;
        }

        void StopSpeech()
        {
            Sound.StopVoices();
            ClearCustomerSpeech();
        }

        void Talk(Customer c, float seconds) { c.speechStart = c.clock; c.talkUntil = Now + seconds; }

        void Arrived(Customer c)
        {
            c.here = true;
            c.reached = _clock;
            c.ticket.gameObject.SetActive(true);
            PopOut(c.ticket, c.mouth, .17f);
            Sound.Play("tap", .45f);
            Talk(c, Sound.Voice(c.voice, "order", c));
            if (Random.value < 0.4f) LaterInShift(0.75f, () =>
            {
                if (_slots[c.slot] == c && Array.Exists(c.served, served => !served)) Sound.Uncle("hader");
            });
            RefreshKitchen();
        }

        /// <summary>Grows a group drawn at its place on the screen out of one point of it, a touch too big and back.</summary>
        static void PopOut(Transform group, Vector2 from, float dur)
        {
            var pivot = D(from.x, from.y);
            void At(float s) { group.localScale = new Vector3(s, s, 1f); group.localPosition = pivot * (1f - s); }
            float t = 0f; At(.1f);
            Fx.Run(dt =>
            {
                if (group == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / dur);
                At(k >= 1f ? 1f : k < .7f ? Mathf.Lerp(.1f, 1.07f, Fx.EaseOut(k / .7f)) : Mathf.Lerp(1.07f, 1f, (k - .7f) / .3f));
                return k < 1f;
            });
        }

        /// <summary>The reverse: a small swell, then gone into the same point.</summary>
        static void PopAway(Transform group, Vector2 into, float dur)
        {
            if (group == null) return;
            var pivot = D(into.x, into.y); float t = 0f;
            Fx.Run(dt =>
            {
                if (group == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / dur), s = k < .3f ? 1f + .06f * k / .3f : Mathf.Lerp(1.06f, 0f, (k - .3f) / .7f);
                group.localScale = new Vector3(s, s, 1f); group.localPosition = pivot * (1f - s);
                if (k < 1f) return true;
                Kill(group.gameObject); return false;
            });
        }

        // ---------------------------------------------------------------- the order card

        void BuildTicket(Customer c)
        {
            if (c.recipeHit != null) { _hits.Remove(c.recipeHit); c.recipeHit = null; }
            if (c.ticketHit != null) { _hits.Remove(c.ticketHit); c.ticketHit = null; }
            Clear(c.ticket);
            c.ticket.localPosition = Vector3.zero; c.ticket.localScale = Vector3.one;
            int n = c.items.Count;
            if (c.landed == null || c.landed.Length != n) c.landed = (bool[])c.served.Clone();
            c.cell = new Vector2[n]; c.food = new List<SpriteRenderer>[n];
            bool note = c.gift || c.driver;
            int rows = n > 1 || note ? 2 : 1;
            float w = TicketWidth, h = rows == 2 ? 112f : 74f, left = TicketLeft(c.slot), top = TicketFoot - h;
            c.ticketTop = top;
            c.mouth = new Vector2(left + w + 10f, TicketFoot - 30f);
            // the picture carries 4 units of margin at the left and the top, 14 at the right for the tail and 10 below
            var card = Center(Spr(c.ticket, "Kit/ticket_" + (w > 80f ? "w" : "s") + rows, OTicket), left - 4f + (w + 18f) / 2f, top - 4f + (h + 14f) / 2f, h + 14f);
            AddHit(Layer.Play, left - 2f, top - 4f, w + 8f, h + 8f, () => TapCustomer(c), () => !c.leaving && c.here, 2);
            c.ticketHit = _hits[_hits.Count - 1];
            c.ticketHit.startsShift = false;

            // the right-hand column: how patient they still are, and the recipe
            float side = left + w - 10.5f;
            Center(Spr(c.ticket, "Text/recipe_badge", OTicketItem + 2), side, TicketFoot - 13.5f, 14.5f);
            AddHit(Layer.Play, side - 13f, TicketFoot - 28f, 28f, 32f, () => ShowRecipe(c), () => !c.leaving && c.here, 4);
            c.recipeHit = _hits[_hits.Count - 1];
            c.recipeHit.startsShift = false;
            c.like = null;
            bool likes = Aims(Aim.Likes) && c.patienceMax > 0f;
            float barTop = top + (likes ? 22f : 9f), barFoot = TicketFoot - 25f;
            if (likes && c.liked) c.like = Center(Spr(c.ticket, "Kit/mood_heart", OTicketItem + 2), side, top + 13.5f, 13f);
            c.patienceBar = null;
            if (c.patienceMax > 0f)
            {
                var upright = new GameObject("patience").transform;      // the bar is drawn lying down and stood up: red at the foot
                upright.SetParent(c.ticket, false);
                upright.localPosition = D(side, barFoot);
                upright.localRotation = Quaternion.Euler(0f, 0f, 90f);
                c.patienceBar = MakeWaitBar(upright, 0f, H - 4.5f, barFoot - barTop, 9f, OTicketItem);
                c.patienceBar.Set(c.patience / c.patienceMax);
            }

            float boxLeft = left + 4f, boxW = w - 22f;
            if (note) FitCenter(Spr(c.ticket, c.gift ? "Text/label_gift" : "Text/label_driver", OTicketItem + 1), boxLeft + boxW / 2f, top + 20f, boxW);
            for (int i = 0; i < n; i++)
            {
                float cy = n > 1 ? top + 30f + 52f * i : note ? top + 71f : top + 37f, ch = n > 1 ? 47f : 60f;
                c.cell[i] = new Vector2(boxLeft + boxW / 2f, cy);
                c.food[i] = DrawOrder(c.ticket, c.items[i], boxLeft, boxW, cy, ch);
                if (c.landed[i]) Tick(c, i, false);
            }
        }

        /// <summary>One line of the order: the food, its sauces beside or under it, and how many when it is more than one.</summary>
        List<SpriteRenderer> DrawOrder(Transform parent, Item it, float left, float w, float cy, float h)
        {
            var drawn = new List<SpriteRenderer>();
            SpriteRenderer Put(string path, int lift = 0) { var sr = Spr(parent, path, OTicketItem + lift); drawn.Add(sr); return sr; }
            float cx = left + w / 2f;
            bool half = it.kind == Kind.Half && it.fills != 0;
            bool tahini = half && (it.top & Topping.Tahini) != 0, shatta = half && (it.top & Topping.Shatta) != 0;
            // the sandwich pictures carry a margin of about a tenth on each side, the card's own margin takes it
            float zoom = half ? 1.17f : it.kind == Kind.Dish && it.dish == DishKind.Foul ? 1.12f : 1f;
            if ((tahini || shatta) && it.HalfSprite().StartsWith("Sandwich/plate_"))
            {
                // plate pictures hold the sandwich without a bottle, so the bottles get a place of their own
                if (h > 52f)
                {
                    FitFood(Put(it.HalfSprite()), cx, cy - 11f, w * zoom, 40f);
                    float gap = tahini && shatta ? 9f : 0f;
                    if (tahini) Fit(Put("Web/tahini_art", 1), cx - gap, cy + 18f, 15f, 25f);
                    if (shatta) Fit(Put("Web/chili_art", 1), cx + gap, cy + 18f, 15f, 25f);
                }
                else
                {
                    float strip = 12f; bool both = tahini && shatta;
                    FitFood(Put(it.HalfSprite()), left + strip + (w - strip) / 2f, cy, (w - strip) * zoom, h);
                    float tall = both ? 22f : 30f;
                    if (tahini) Fit(Put("Web/tahini_art", 1), left + strip / 2f, cy - (both ? 11.5f : 0f), 14f, tall);
                    if (shatta) Fit(Put("Web/chili_art", 1), left + strip / 2f, cy + (both ? 11.5f : 0f), 14f, tall);
                }
            }
            else FitFood(Put(it.OrderSprite()), cx, cy, w * zoom, Mathf.Min(h, 50f));
            int many = it.kind == Kind.Cheese ? it.cheese : it.kind == Kind.Tea ? it.tea : it.kind == Kind.Bread ? it.bread : 0;
            if (many > 1) Badge(parent, many, cx + w * 0.33f, cy - h * 0.3f);
            return drawn;
        }

        /// <summary>The served line goes pale and gets its tick.</summary>
        void Tick(Customer c, int i, bool pop)
        {
            foreach (var sr in c.food[i]) if (sr != null) sr.color = new Color(1f, 1f, 1f, .38f);
            var tick = Center(Spr(c.ticket, "Kit/check", OTicketItem + 4), c.cell[i].x, c.cell[i].y, 31f);
            if (!pop) return;
            Fx.SpringIn(tick.transform, .24f, .3f);
            Fx.Puffs(_playRoot, _playRoot.TransformPoint(D(c.cell[i].x, c.cell[i].y)), new Color(1f, .93f, .45f, .95f), 5, .09f, .28f, .4f, OBubble - 1, .2f);
        }

        /// <summary>Scales a sprite to sit inside a design box without distorting it, centred on (cx, cy).</summary>
        static SpriteRenderer Fit(SpriteRenderer sr, float cx, float cy, float maxW, float maxH)
        {
            if (sr.sprite == null) return sr;
            var size = sr.sprite.bounds.size;
            float k = Mathf.Min(maxW * U / size.x, maxH * U / size.y);
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = D(cx, cy) - sr.sprite.bounds.center * k;
            return sr;
        }

        void Badge(Transform parent, int n, float cx, float cy)
        {
            Center(Spr(parent, "UI/count_badge", OTicketItem + 2), cx, cy, 20f);
            Number(parent, n.ToString(), cx, cy + 0.5f, OTicketItem + 3, 22f);
        }

        // ---------------------------------------------------------------- who wants what

        void UpdateMatches()
        {
            foreach (var p in _plates)
            {
                p.matched = false;
                if (!p.open || p.content == null) continue;
                foreach (var c in _slots)
                {
                    if (c == null || c.leaving || !c.here) continue;
                    for (int i = 0; i < c.items.Count; i++)
                        if (!c.served[i] && c.items[i].Same(p.content)) { p.matched = true; break; }
                    if (p.matched) break;
                }
            }
        }

        static int WantedIndex(Customer customer, Func<Item, bool> wants)
        {
            if (customer == null || customer.leaving || !customer.here) return -1;
            for (int i = 0; i < customer.items.Count; i++)
                if (!customer.served[i] && wants(customer.items[i])) return i;
            return -1;
        }

        Customer OldestWanting(Func<Item, bool> wants, out int index)
        {
            Customer best = null; index = -1;
            foreach (var c in _slots)
            {
                int candidate = WantedIndex(c, wants);
                if (candidate < 0) continue;
                // Charity orders take priority; otherwise serve the customer with least patience, as on the web.
                if (best == null || (c.gift && !best.gift) || (c.gift == best.gift && c.patience < best.patience))
                { best = c; index = candidate; }
            }
            return best;
        }

        void TapCustomer(Customer customer)
        {
            if (_mode != Mode.Playing || customer == null || customer.leaving || !customer.here) return;
            int remaining = 0, tea = -1;
            for (int i = 0; i < customer.items.Count; i++)
            {
                if (customer.served[i]) continue;
                remaining++;
                if (customer.items[i].kind == Kind.Tea) tea = i;
            }
            if (remaining == 1 && tea >= 0 && ServeTea(customer))
            {
                _shiftStarted = true;
                return;
            }
            // Start with the selected plate, then cycle through the others like the web's plateOrder.
            for (int offset = 0; offset < _plates.Count; offset++)
            {
                int plateIndex = (Mathf.Max(0, _selected) + offset) % _plates.Count;
                var plate = _plates[plateIndex];
                if (!plate.open || plate.content == null) continue;
                var content = plate.content;
                if (WantedIndex(customer, item => item.Same(content)) < 0) continue;
                if (Serve(plate, customer)) { _shiftStarted = true; return; }
            }
            ShowRecipe(customer);
        }

        // ---------------------------------------------------------------- serving

        /// <summary>A copy of what is on the worktop, as one thing that can fly.</summary>
        Transform Lift(Vector3 centre, params SpriteRenderer[] parts)
        {
            var g = new GameObject("served").transform;
            g.SetParent(_playRoot, false);
            g.position = new Vector3(centre.x, centre.y, 0f);
            for (int i = 0; i < parts.Length; i++)
            {
                var from = parts[i];
                if (from == null || from.sprite == null) continue;
                var sr = new GameObject(from.name).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(g, false);
                sr.sprite = from.sprite; sr.sortingOrder = OBubble + i;
                sr.transform.localScale = from.transform.lossyScale;
                sr.transform.position = from.transform.position;
            }
            return g;
        }

        /// <summary>Flies it to its line on the customer's card, shrinking to the card's size; the tick appears when it lands.</summary>
        void Send(Customer c, int item, Transform g, float endScale)
        {
            Vector3 from = g.position, to = _playRoot.TransformPoint(D(c.cell[item].x, c.cell[item].y));
            float t = 0f, lift = Mathf.Clamp((to - from).magnitude * .16f, .12f, .5f);
            if (Aims(Aim.Dishes)) _goalAir++;
            Fx.Run(dt =>
            {
                if (g == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / Flight), e = k * k * (3f - 2f * k);
                g.position = Vector3.Lerp(from, to, e) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * lift, 0f);
                float s = k < .2f ? 1f + .1f * k / .2f : Mathf.Lerp(1.1f, endScale, (k - .2f) / .8f);
                g.localScale = new Vector3(s, s, 1f);
                if (k < 1f) return true;
                Kill(g.gameObject);
                Landed(c, item);
                return false;
            });
        }

        void Landed(Customer c, int item)
        {
            if (Aims(Aim.Dishes)) _goalAir = Mathf.Max(0, _goalAir - 1);
            if (c.ticket == null || c.landed == null || item >= c.landed.Length) { RefreshHud(); return; }
            if (c.served[item]) { c.landed[item] = true; Tick(c, item, true); Sound.Play("place", .5f, 0f); Haptics.Play(Haptics.Kind.Light); }
            else BuildTicket(c);      // one glass of two: the card counts down
            if (!c.leaving) Emote(c, "heart", .9f);
            RefreshHud();
        }

        bool Serve(PrepPlate p, Customer target = null)
        {
            if (p.hold != null || p.empty) { Land(p); RefreshKitchen(); }
            var it = p.content;
            // A plain loaf on a plate is the web's 'loaf': it answers a bread order one loaf at a time.
            bool loaf = it.kind == Kind.Half && it.fills == 0;
            Func<Item, bool> wants = o => loaf ? o.kind == Kind.Bread : o.Same(it);
            int i = -1;
            var c = target == null ? OldestWanting(wants, out i) : target;
            if (target != null) i = WantedIndex(target, wants);
            if (c == null || i < 0) return false;
            int price = c.gift ? 0 : it.Price();
            if (loaf)
            {
                price = c.gift ? 0 : 1;
                c.items[i].bread--;
                if (c.items[i].bread <= 0) c.served[i] = true;
                Extras.Report("bread", 1);
            }
            else c.served[i] = true;
            c.paid += price;
            if (it.kind == Kind.Half)
            {
                if ((it.fills & Fill.Taameya) != 0) Extras.Report("taameya", 1);
                if ((it.fills & Fill.Egg) != 0) Extras.Report("eggs", 1);
            }
            // the plate goes with the food and a clean one is already in its place
            Send(c, i, Lift(p.plate.bounds.center, p.plate, p.food), .56f);
            Sound.Play("serve", 0.8f);
            Haptics.Play(Haptics.Kind.Light);
            p.content = null;
            Fx.Pop(p.plate.transform, -.08f, .2f);
            var open = new bool[_plates.Count]; var bread = new bool[_plates.Count];
            for (int k = 0; k < _plates.Count; k++)
            {
                open[k] = _plates[k].open;
                var food = _plates[k].content;
                bread[k] = food != null && food.kind == Kind.Half && food.fills == 0;
            }
            _selected = NextBreadSelection(open, bread);
            AfterServe(c, c.items[i]);
            RefreshKitchen();
            return true;
        }

        void TapCheese()
        {
            if (!_def.cheese) return;
            var c = OldestWanting(o => o.kind == Kind.Cheese, out int i);
            if (c == null) { Kick(_cheese); return; }
            c.items[i].cheese--;
            if (!c.gift) c.paid += 3;
            if (c.items[i].cheese <= 0) c.served[i] = true;
            Send(c, i, Lift(_cheese.bounds.center, _cheese), .8f);
            Fx.Pop(_cheese.transform, 0.08f);
            Sound.Play("serve", 0.6f);
            Haptics.Play(Haptics.Kind.Light);
            Extras.Report("cheese", 1);
            AfterServe(c, c.items[i]);
        }

        void TapFeature()
        {
            string key = _def.featured;
            if (key == null) return;
            if (Specials.Base(key) == "tea")
            {
                // a glass from the table becomes the drink of the day
                if (Cups == 0) { TapKettle(); return; }
                var glass = ReadyGlass();
                if (glass == null) return;
                var customer = OldestWanting(o => o.kind == Kind.Special && o.special == key, out int index);
                if (customer == null) { Kick(_feature); return; }
                TakeGlass(glass);
                int price = customer.gift ? 0 : customer.items[index].Price();
                customer.paid += price;
                customer.served[index] = true;
                var drink = Fit(Spr(_playRoot, "Special/" + key, OBubble), glass.x, GlassY, 48f, 44f);
                Send(customer, index, Lift(drink.bounds.center, drink), .9f);
                Kill(drink.gameObject);
                Fx.Pop(_feature.transform, .06f);
                Extras.Report("tea", 1);
                Sound.Play("serve", .8f);
                Haptics.Play(Haptics.Kind.Light);
                AfterServe(customer, customer.items[index]);
                return;
            }
            var plate = Selected;
            if (plate == null || !Specials.Accepts(key, plate.content)) { Kick(_feature); return; }
            plate.content = Item.Featured(key);
            Sound.Play("place", .8f);
            Fx.Pop(_feature.transform, .06f);
            Changed(plate);
        }

        /// <summary>A glass of tea from the table for the first customer waiting for one.</summary>
        bool ServeTea(Customer target = null, TeaGlass from = null)
        {
            from = from ?? ReadyGlass();
            if (from == null) return false;
            int i = -1;
            var c = target == null ? OldestWanting(o => o.kind == Kind.Tea, out i) : target;
            if (target != null) i = WantedIndex(target, o => o.kind == Kind.Tea);
            if (c == null || i < 0) return false;
            c.items[i].tea--;
            if (!c.gift) c.paid += 4;
            if (c.items[i].tea <= 0) c.served[i] = true;
            Fit(from.art, from.x, GlassY, GlassW, GlassH);
            Send(c, i, Lift(from.art.bounds.center, from.art), 1f);
            TakeGlass(from);
            Sound.Play("glass", .58f, 0f);
            Haptics.Play(Haptics.Kind.Light);
            Extras.Report("tea", 1);
            AfterServe(c, c.items[i]);
            if (_teaCoach) { EndCoach(); Say("ls_done", 2.2f); }
            return true;
        }

        void AfterServe(Customer c, Item delivered)
        {
            Sound.FinishCustomerVoice(c);
            c.talkUntil = 0f;
            Recipes.Record(delivered);
            _dishes++;
            if (!c.gift) RecordSale(delivered);
            if (c.Done)
            {
                _fed++;
                _serviceTime += c.waiting;
                Friends.RecordVisit(c.gaitId);
                if (_coaching && !_teaCoach && LessonGuest(c)) { EndCoach(); Say("ls_done", 2.2f); }
                if (_level == 1 && _fed == 1 && Application.isPlaying) { GuideFlash("done", 1.8f); Sound.Uncle("ya_waly"); }
                Extras.Report("serve", 1);
                float ratio = c.patienceMax > 0f ? c.patience / c.patienceMax : 1f;
                if (Liked(ratio)) { _likes++; c.pleased = true; if (Aims(Aim.Likes)) _goalAir++; }
                if (!c.gift)
                {
                    Combo(c);
                    bool fastEligible = _level > 1 || _variant != PlayVariant.Story;
                    if (fastEligible && ratio > .87f) _perfect++;
                    _tips += ShiftEconomy.Tip(ratio, c.gaitId == 11);
                    c.earned = ShiftEconomy.Payout(c.paid, ratio, fastEligible, c.gaitId == 11, _streak);
                    _coins += c.earned; _coinsAir += c.earned;
                }
                Leave(c, true);
            }
            else c.patience = Mathf.Min(c.patienceMax, c.patience + 3f);
            RefreshHud();
        }

        /// <summary>A customer is pleased when the order is complete before half the bar has run out.</summary>
        internal static bool Liked(float ratio) => ratio >= .5f;

        void RecordSale(Item delivered)
        {
            if (delivered == null) return;
            foreach (var entry in _sales)
                if (entry.item.Same(delivered)) { entry.count++; return; }
            _sales.Add(new SaleEntry { item = delivered.Clone(), count = 1 });
        }

        // ---------------------------------------------------------------- back to back

        const float ComboGap = 7f;
        int _streak;
        float _lastServe = -99f;

        void Combo(Customer c)
        {
            _streak = _clock - _lastServe <= ComboGap ? Mathf.Min(5, _streak + 1) : 1;
            _lastServe = _clock;
            ShowCombo();
            if (_streak < 2) return;
            Extras.Report("combo", _streak);
            int n = Mathf.Min(_streak, 5);
            LaterInShift(Flight + .1f, () =>
            {
                var g = new GameObject("combo").transform;
                g.SetParent(_playRoot, false);
                var badge = Center(Spr(g, "Text/combo_" + n, OBubble + 6), c.x, 74f, 1f);
                float wide = badge.sprite == null ? 1f : badge.sprite.bounds.size.x / badge.sprite.bounds.size.y;
                Center(badge, c.x, 74f, Mathf.Min(34f + n * 3f, 90f / wide));
                badge.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f));
                Fx.SpringIn(g, 0.3f, 0.3f);
                Later(0.6f, () => { if (g != null) Fx.FloatAway(g, 0.3f, 0.6f); });
                Sound.Play("combo_" + n, 0.75f, 0.01f);
                Haptics.Play(n >= 4 ? Haptics.Kind.Success : Haptics.Kind.Light);
                if (n >= 4) Fx.Confetti(_playRoot, _playRoot.TransformPoint(D(c.x, 90f)), 18 + n * 4, OBubble + 5);
            });
            if (n >= 3) { Cheer(); _cheerUntil = Now + 1.4f; }
        }

        // ---------------------------------------------------------------- leaving

        void Leave(Customer c, bool happy)
        {
            if (!happy && Cups == 0)
                for (int i = 0; i < c.items.Count; i++)
                    if (!c.served[i] && c.items[i].kind == Kind.Tea) { _missedTea++; break; }
            c.leaving = true;
            c.happy = happy;
            c.nerves = 0f;
            if (c.emote != null) { Kill(c.emote.gameObject); c.emote = null; }
            c.leaveT = happy ? -Flight : 0f;       // the thank-you waits for the plate to land
            c.lastFoot = -1;
            _slots[c.slot] = null;
            if (c.recipeHit != null) { _hits.Remove(c.recipeHit); c.recipeHit = null; }
            if (c.ticketHit != null) { _hits.Remove(c.ticketHit); c.ticketHit = null; }
            if (happy)
            {
                Haptics.Play(Haptics.Kind.Medium);
            }
            else
            {
                DropTicket(c);
                Sound.FinishCustomerVoice(c);
                c.talkUntil = 0f;
                Talk(c, Sound.Voice(c.voice, "angry", c));
                Sound.Play("huff", 0.6f);
                Haptics.Play(Haptics.Kind.Fail);
                LaterInShift(0.5f, () => Sound.Uncle("maalesh"));
                _streak = 0; ShowCombo();
                Upset();
                Fx.Puffs(_playRoot, _playRoot.TransformPoint(D(c.x, 90f)), new Color(0.35f, 0.3f, 0.28f, 0.6f), 4, 0.14f, 0.4f, 0.9f, OBubble - 1, 0.2f);
            }
            _leaving.Add(c);
            _freeAt[c.slot] = _clock + (_variant == PlayVariant.Rush ? GameModes.RushGap(60f - _timeLeft)
                : _variant == PlayVariant.Endless ? 1.2f : _def.ReturnGap(_fed));
            RefreshKitchen();
        }

        void DropTicket(Customer c)
        {
            if (c.ticketGone) return;
            c.ticketGone = true;
            PopAway(c.ticket, c.mouth, .2f);
        }

        /// <summary>The finished order: the card goes, the heart (if it is still there) flies to the goal, coins drop on the counter.</summary>
        void Settle(Customer c)
        {
            if (c.pleased && Aims(Aim.Likes))
            {
                var at = c.like != null ? c.like.transform.position : _playRoot.TransformPoint(D(c.x, 110f));
                var heart = Center(Spr(_playRoot, "Kit/mood_heart", OHud + 5), 0f, 0f, 20f); heart.transform.position = at;
                Fx.Fly(heart, HudGoalAt(), .55f, .4f, 1f, () => { _goalAir = Mathf.Max(0, _goalAir - 1); GoalPop(); });
            }
            DropTicket(c);
            Fx.Puffs(_playRoot, _playRoot.TransformPoint(D(c.cell[0].x, c.cell[0].y)), new Color(1f, .95f, .6f, .9f), 6, .1f, .35f, .5f, OBubble - 1, .3f);
            if (c.earned > 0) DropCoins(c.earned, c.targetX);
        }

        void TickCustomers(float dt)
        {
            void Steps(Customer c, float moved)
            {
                c.step += moved / Stride;
                int foot = Mathf.FloorToInt(c.step * 2f);
                if (c.yaw > .8f && foot != c.lastFoot) { c.lastFoot = foot; if ((foot & 1) == 0) Sound.Footstep(); }
            }
            foreach (var c in _slots)
            {
                if (c == null) continue;
                c.clock += dt;
                if (!c.here)
                {
                    float gap = Mathf.Abs(c.targetX - c.x), pace = Stroll * Mathf.Clamp(gap / 44f, .4f, 1f);
                    c.x = Mathf.MoveTowards(c.x, c.targetX, pace * dt);
                    c.yaw = Mathf.MoveTowards(c.yaw, gap > 40f ? 1f : 0f, dt / .24f);
                    c.effort = Mathf.MoveTowards(c.effort, gap > 16f ? 1f : .3f, dt / .15f);
                    Steps(c, pace * dt);
                    if (Mathf.Abs(c.targetX - c.x) < .01f) Arrived(c);
                    Pose(c);
                    continue;
                }
                c.yaw = Mathf.MoveTowards(c.yaw, 0f, dt / .24f);
                c.effort = Mathf.MoveTowards(c.effort, 0f, dt / .15f);
                float left = c.patienceMax > 0f ? c.patience / c.patienceMax : 1f;
                c.nerves = Mathf.MoveTowards(c.nerves, left < .25f ? 1f : 0f, dt * 1.5f);
                Pose(c);
                UpdateEmote(c);
                if (!_shiftStarted || _coaching || _endAt >= 0f) continue;
                c.waiting += dt;
                if (c.patienceMax <= 0f) continue;
                c.patience -= dt;
                float t = c.patience / c.patienceMax;
                c.patienceBar?.Set(t);
                if (c.liked && !Liked(t))
                {
                    c.liked = false;
                    if (c.like != null) { Fx.ShrinkAway(c.like.transform, .25f); c.like = null; }
                }
                if (c.patience <= 0f) { _angry++; Leave(c, false); Break(Rule.NoLoss); }
            }
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var c = _leaving[i];
                c.clock += dt;
                float before = c.leaveT;
                c.leaveT += dt;
                if (c.happy && c.leaveT >= 0f && !c.spoke)
                {
                    // their thank-you goes before anybody's order, and waits a moment if عم إبراهيم is still talking
                    float said = Sound.Thanks(c.voice, c);
                    c.spoke = said > 0f || c.leaveT > 1.8f;
                    if (said > 0f)
                    {
                        ClearCustomerSpeech();
                        Talk(c, said);
                        if (Random.value < .35f) { float r = Random.value; LaterInShift(said + .15f, () => Sound.Uncle(r < 0.4f ? "ya_waly" : r < 0.7f ? "bilhana" : "kol_elneam")); }
                    }
                }
                if (c.happy && before < .45f && c.leaveT >= .45f) Settle(c);
                bool walking = c.leaveT >= (c.happy ? GaitPose.ThanksTime : GaitPose.AngerTime);
                c.yaw = Mathf.MoveTowards(c.yaw, walking ? 1f : 0f, dt / .24f);
                c.effort = Mathf.MoveTowards(c.effort, walking ? 1f : 0f, dt / .15f);
                c.pace = Mathf.MoveTowards(c.pace, walking ? Stroll * (c.happy ? 1f : 1.3f) : 0f, dt * 900f);
                c.x += c.way * c.pace * dt;
                Steps(c, c.pace * dt);
                Pose(c);
                if (c.x > W + OffScreen || c.x < -OffScreen)
                {
                    ReleaseFigure(c);
                    _leaving.RemoveAt(i);
                }
            }
            TickCoins(dt);
            if ((_variant == PlayVariant.Story && !Timed && _arrived >= _def.total) || _endAt >= 0f || _clock < _nextSpawn) return;
            foreach (int s in FillOrder(_def.slots))
            {
                if (_slots[s] != null || _clock < _freeAt[s]) continue;
                bool occupied = false;
                foreach (var guest in _leaving)
                    if (guest.slot == s && Mathf.Abs(guest.x - guest.targetX) < 70f) { occupied = true; break; }
                if (occupied) continue;
                Spawn(s);
                float gap = _def.n < 4 ? 2.4f : 1.3f;
                _nextSpawn = _clock + (_variant == PlayVariant.Rush ? Mathf.Min(gap, GameModes.RushGap(60f - _timeLeft)) : gap);
                break;
            }
        }

        int Waiting() { int n = 0; foreach (var c in _slots) if (c != null) n++; return n; }

        static void ReleaseFigure(Customer c) { if (c.body != null) Kill(c.body.gameObject); }

        void ClearCustomers()
        {
            void Clean(Customer c)
            {
                if (c.recipeHit != null) _hits.Remove(c.recipeHit);
                if (c.ticketHit != null) _hits.Remove(c.ticketHit);
                if (c.emote != null) Kill(c.emote.gameObject);
                if (c.ticket != null) Kill(c.ticket.gameObject);
                ReleaseFigure(c);
            }
            for (int s = 0; s < _slots.Length; s++) { if (_slots[s] != null) Clean(_slots[s]); _slots[s] = null; }
            foreach (var c in _leaving) Clean(c);
            _leaving.Clear();
            ClearCoins();
        }

        // ---------------------------------------------------------------- the money on the counter

        sealed class Pile
        {
            public Transform group;
            public SpriteRenderer[] coins;
            public int amount;
            public float age, x;
            public Hit hit;
        }
        readonly List<Pile> _piles = new List<Pile>();
        const float PileY = 177f, PileWait = 2.4f;

        /// <summary>A little heap of coins in front of where the customer stood. A tap takes it, and so does a short wait.</summary>
        void DropCoins(int amount, float x)
        {
            var p = new Pile { amount = amount, x = x, group = new GameObject("coins").transform };
            p.group.SetParent(_playRoot, false);
            int n = Mathf.Clamp(2 + amount / 5, 3, 6);
            p.coins = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                int row = i < 3 ? 0 : i < 5 ? 1 : 2, inRow = Mathf.Min(row == 0 ? 3 : row == 1 ? 2 : 1, n - (row == 0 ? 0 : row == 1 ? 3 : 5)), at = i - (row == 0 ? 0 : row == 1 ? 3 : 5);
                var coin = p.coins[i] = Spr(p.group, "UI/icon_coin", OCook + 1 + i);
                float cx = x + (at - (inRow - 1) / 2f) * 15.5f, cy = PileY - row * 9.5f, t = -i * .035f;
                Center(coin, cx, cy, 21.5f); coin.enabled = false;
                var home = coin.transform.localPosition;
                Fx.Run(dt =>
                {
                    if (coin == null) return false;
                    t += dt; if (t < 0f) return true;
                    coin.enabled = true;
                    float k = Mathf.Clamp01(t / .3f), bounce = k < .6f ? 1f - k / .6f : -.0f;
                    coin.transform.localPosition = home + new Vector3(0f, (bounce * bounce * 34f + (k > .6f ? Mathf.Sin((k - .6f) / .4f * Mathf.PI) * 4f : 0f)) * U, 0f);
                    return k < 1f;
                });
            }
            var flash = Center(Spr(_playRoot, "UI/icon_star", OBubble), x, PileY - 6f, 34f);
            float f = 0f; var size = flash.transform.localScale;
            Fx.Run(dt =>
            {
                if (flash == null) return false;
                f += dt; float k = Mathf.Clamp01(f / .28f);
                flash.transform.localScale = size * (.4f + 1f * Fx.EaseOut(k)); flash.color = new Color(1f, 1f, .8f, 1f - k);
                flash.transform.localRotation = Quaternion.Euler(0f, 0f, 50f * k);
                if (k < 1f) return true;
                Kill(flash.gameObject); return false;
            });
            LaterInShift(.12f, () => Sound.Play("coin", .5f));
            AddHit(Layer.Play, x - 34f, PileY - 26f, 68f, 38f, () => Collect(p), () => p.group != null, 3);
            p.hit = _hits[_hits.Count - 1];
            _piles.Add(p);
        }

        void TickCoins(float dt)
        {
            for (int i = _piles.Count - 1; i >= 0; i--) { _piles[i].age += dt; if (_piles[i].age >= PileWait) Collect(_piles[i]); }
        }

        /// <summary>The coins fly to the bar one after the other, and the total counts up as each one lands.</summary>
        void Collect(Pile p)
        {
            if (!_piles.Remove(p)) return;
            _hits.Remove(p.hit);
            int n = p.coins.Length, left = p.amount;
            var to = HudCoinsAt();
            for (int i = 0; i < n; i++)
            {
                int share = i == n - 1 ? left : Mathf.Max(1, p.amount / n); share = Mathf.Min(share, left); left -= share;
                var coin = p.coins[n - 1 - i];
                if (coin == null) { _coinsAir = Mathf.Max(0, _coinsAir - share); continue; }
                coin.enabled = true;
                coin.transform.SetParent(_playRoot, true); coin.sortingOrder = OHud + 5;
                float wait = i * .06f; bool last = i == n - 1;
                FlyCoin(coin, to, wait, () => { _coinsAir = Mathf.Max(0, _coinsAir - share); CoinsPop(last); });
            }
            Later(.58f, () => Worth(p.amount));       // said where the money goes, never over the next customer's face
            Kill(p.group.gameObject);
        }

        void FlyCoin(SpriteRenderer coin, Vector3 to, float wait, Action landed)
        {
            var tr = coin.transform; Vector3 from = tr.position, size = tr.localScale; float t = -wait, puff = 0f;
            var bend = Vector3.Lerp(from, to, .35f) + new Vector3((from.x < to.x ? -1f : 1f) * .55f, .25f, 0f);
            Fx.Run(dt =>
            {
                if (tr == null) return false;
                t += dt; if (t < 0f) return true;
                float k = Mathf.Clamp01(t / .58f), e = k * k * (3f - 2f * k), u = 1f - e;
                tr.position = u * u * from + 2f * u * e * bend + e * e * to;
                tr.localScale = size * (1f + .25f * Mathf.Sin(k * Mathf.PI));
                puff += dt;
                if (puff > .045f) { puff = 0f; Fx.Puffs(_playRoot, tr.position, new Color(1f, .87f, .35f, .55f), 1, .1f, 0f, .28f, OHud + 4, 0f); }
                if (k < 1f) return true;
                Kill(tr.gameObject); landed(); return false;
            });
        }

        void ClearCoins()
        {
            foreach (var p in _piles) { _hits.Remove(p.hit); if (p.group != null) Kill(p.group.gameObject); }
            _piles.Clear(); _coinsAir = 0; _goalAir = 0;
        }
    }
}
