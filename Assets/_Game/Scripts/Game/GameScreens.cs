using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    // The screens around cooking (lessons, the order card, the recipe book, help, the receipt, the expansion, the shop)
    // on the menu kit, and the motions shared by every sheet.
    public sealed partial class Game
    {
        // ---------------------------------------------------------------- sheets arrive and leave

        /// <summary>Kills the pictures a panel made for itself when the panel goes, wherever it is closed from.</summary>
        sealed class KillWith : MonoBehaviour
        {
            public UnityEngine.Object first, second;
            void OnDestroy() { Kill(first); Kill(second); }
        }

        /// <summary>
        /// The sheet springs up from its middle while the street behind it dims. Only the sheet moves: the backdrop is
        /// scaled back by the same amount, so it stays put. Over another popup (over) the street is dimmed already and
        /// stays as it is: fading it again showed the sharp menu for a moment between two popups.
        /// </summary>
        void SheetIn(Transform p, bool over = false)
        {
            if (p == null) return;
            var centre = D(W / 2f, H / 2f);
            var back = new List<(Transform tr, Vector3 at, Vector3 scale, SpriteRenderer sr, Color c)>();
            for (int i = 0; i < p.childCount; i++)
            {
                var ch = p.GetChild(i);
                if (ch.name != "dim" && ch.name != "blurred backdrop") continue;
                var sr = ch.GetComponent<SpriteRenderer>();
                back.Add((ch, ch.localPosition, ch.localScale, sr, sr.color));
            }
            float t = 0f;
            void Set(float s, float shade)
            {
                p.localScale = new Vector3(s, s, 1f);
                p.localPosition = centre * (1f - s);
                foreach (var b in back)
                {
                    if (b.tr == null) continue;
                    b.tr.localScale = new Vector3(b.scale.x / s, b.scale.y / s, 1f);
                    b.tr.localPosition = (b.at - centre * (1f - s)) / s;
                    b.sr.color = new Color(b.c.r, b.c.g, b.c.b, b.c.a * (over ? 1f : shade));
                }
            }
            Set(.84f, 0f);
            Fx.Run(dt =>
            {
                if (p == null) return false;
                t += dt;
                Set(Mathf.LerpUnclamped(.84f, 1f, Fx.EaseOutBack(Mathf.Clamp01(t / .26f))), Mathf.Clamp01(t / .14f));
                if (t < .26f) return true;
                Set(1f, 1f); return false;
            });
        }

        /// <summary>Takes the sheet off the screen with a quick tuck and fade instead of a cut. Taps are free at once.</summary>
        void SheetOut()
        {
            EndVolumeDrag();
            var p = _panel;
            _panel = null; _panelBody = null;
            _hits.RemoveAll(h => h.layer == Layer.Panel);
            if (p == null) { ClearCardFaces(); return; }
            var parts = p.GetComponentsInChildren<SpriteRenderer>();
            var alpha = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) alpha[i] = parts[i].color.a;
            var centre = D(W / 2f, H / 2f); float t = 0f;
            Fx.Run(dt =>
            {
                if (p == null) return false;
                t += dt; float k = Mathf.Clamp01(t / .15f), s = 1f - .08f * k;
                p.localScale = new Vector3(s, s, 1f); p.localPosition = centre * (1f - s);
                for (int i = 0; i < parts.Length; i++) if (parts[i] != null) { var c = parts[i].color; c.a = alpha[i] * (1f - k); parts[i].color = c; }
                if (k < 1f) return true;
                Kill(p.gameObject); return false;
            });
        }

        // ---------------------------------------------------------------- notices

        readonly List<Transform> _notices = new List<Transform>();

        /// <summary>
        /// A finished task or achievement. It sits on the cart's front board: the old strip dropped over the customers'
        /// orders and hid them for two seconds in the middle of a shift.
        /// </summary>
        void Notice(string word, string sound)
        {
            _notices.RemoveAll(n => n == null);
            var g = new GameObject("notice").transform;
            g.SetParent(_overlayRoot, false);
            float cy = 368f - 36f * _notices.Count;
            _notices.Add(g);
            var text = Word(g, word, W / 2f - 11f, cy, OPanelItem + 9, 230f);
            float w = WidthOf(text) + 62f;
            Slice(g, "chip", W / 2f, cy, w + 6f, 33f, OPanelItem + 7);
            Slice(g, "card", W / 2f, cy, w - 6f, 25f, OPanelItem + 8);
            Center(Spr(g, "UI/timer_done", OPanelItem + 9), W / 2f + w / 2f - 20f, cy, 20f);
            Fx.SpringIn(g, .35f, .4f);
            Sound.Play(sound, .65f, 0f);
            Later(2.1f, () => { if (g != null) Fx.ShrinkAway(g, .2f); });
        }

        void AchToast(Extras.Achievement a) => Notice("ach_" + a.id, "combo_4");

        void TaskToast(int i)
        {
            if (_mode == Mode.Playing || _mode == Mode.Won) Notice("task_" + Extras.TodayTasks[i].id, "unlock");
        }

        // ---------------------------------------------------------------- recipe pieces

        /// <summary>The steps of an order from right to left, ending in the finished dish.</summary>
        void StepRow(Transform p, Item item, float cy, float size, float maxW = 580f)
        {
            var steps = Recipes.Steps(item);
            bool result = item.kind == Kind.Half || (item.kind == Kind.Dish && steps.Count > 1);
            int n = steps.Count + (result ? 1 : 0);
            float gap = Mathf.Min(size * 1.75f, maxW / n);
            for (int i = 0; i < n; i++)
            {
                float x = W / 2f + (n - 1 - 2f * i) * gap / 2f;
                if (i < steps.Count)
                {
                    string step = steps[i];
                    bool bottle = step == "tahini" || step == "shatta";
                    Fit(Spr(p, Recipes.Art(step), OPanelItem + 1), x, cy, gap - 26f, bottle ? size * .9f : size);
                    Word(p, "st_" + (step.StartsWith("special:") ? step.Substring(8) : step), x, cy + size / 2f + 10f, OPanelItem + 2, gap - 8f);
                }
                else FitFood(Spr(p, item.kind == Kind.Half ? item.HalfSprite() : item.OrderSprite(), OPanelItem + 1), x, cy, gap - 14f, size * 1.05f);
                if (i + 1 < n) Fit(Spr(p, "Web/book-arrow", OPanelItem + 2), x - gap / 2f, cy, 11f, 19f);
            }
        }

        /// <summary>Some sandwich pictures were exported with wide empty margins and drew at half size beside the rest.</summary>
        internal static float FoodZoom(string name)
            => name == null || !name.Contains("foulEgg") ? 1f : name.EndsWith("foulEgg") || name.StartsWith("plate_") ? 1.38f : 1.14f;

        static SpriteRenderer FitFood(SpriteRenderer sr, float cx, float cy, float maxW, float maxH)
        {
            float k = FoodZoom(sr.sprite != null ? sr.sprite.name : null);
            return Fit(sr, cx, cy, maxW * k, maxH * k);
        }

        /// <summary>An order's name put together from its base and its toppings, centred.</summary>
        void OrderName(Transform p, Item item, float cy)
        {
            var words = new List<string> { "nm_" + (item.kind == Kind.Bread ? "loaf" : Recipes.BaseKey(item) ?? "foul") };
            if (item.kind == Kind.Half)
                foreach (var top in new[] { (Topping.Lettuce, "L"), (Topping.Tomato, "T"), (Topping.Tahini, "A"), (Topping.Shatta, "H") })
                    if ((item.top & top.Item1) != 0) words.Add("nm_" + top.Item2);
            var parts = new List<SpriteRenderer>(); float total = 6f;
            foreach (var w in words) { var sr = Word(p, w, 0f, cy, OPanelItem + 1); parts.Add(sr); total += WidthOf(sr) - 6f; }
            float right = W / 2f + total / 2f;
            foreach (var sr in parts) { sr.transform.localPosition += new Vector3((right - WidthOf(sr) / 2f) * U, 0f, 0f); right -= WidthOf(sr) - 6f; }
        }

        // ---------------------------------------------------------------- the lesson that opens a day

        internal static bool HasLesson(int day) => Array.IndexOf(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 20, 21, 22, 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 }, day) >= 0;

        void ShowIntro()
        {
            _mode = Mode.Intro;
            bool lesson = _variant == PlayVariant.Story && PlayerPrefs.GetInt("maeda.lesson." + _level, 0) == 0 && HasLesson(_level);
            if (!lesson) { StartAfterIntro(false, false); return; }
            ClosePanel();
            var p = OpenSheet("web lesson", "t_day_" + _level, 650f, 296f, 212f, () => StartAfterIntro(false, true), false);
            Sound.Street(false);
            Slice(p, "card", W / 2f, 176f, 606f, 164f, OPanelItem);
            Word(p, "les_" + _level, W / 2f, 114f, OPanelItem + 1, 570f);
            StepRow(p, _def.PreviewOrder(_level == 8 || _level == 10 ? 1 : 0), 178f, 72f);
            KitButton(p, "green", "b_try", W / 2f + 78f, 306f, 210f, 46f, () => StartAfterIntro(true, false));
            KitButton(p, "blue", "b_skip", W / 2f - 118f, 306f, 130f, 42f, () => StartAfterIntro(false, true));
            // The simulator cannot tap; start it without marking the lesson as seen.
            if (AutoPlay) Later(1f, () => { if (_mode == Mode.Intro && _panel == p) StartAfterIntro(false, false); });
        }

        // ---------------------------------------------------------------- a customer's order, explained

        string OrderNote(Item item)
        {
            if (item.kind == Kind.Tea) return "note_tea_" + (TeaOnItsWay ? "wait" : Cups > 0 ? "ready" : "empty");
            return "note_" + Recipes.BookNote(item);
        }

        void ShowRecipe(Customer customer)
        {
            if (_mode != Mode.Playing || customer == null || customer.leaving || !customer.here) return;
            var items = new List<Item>();
            for (int i = 0; i < customer.items.Count; i++) if (!customer.served[i]) items.Add(customer.items[i]);
            if (items.Count == 0) return;
            _mode = Mode.Paused;
            StopSpeech();
            Sound.Street(false);
            void Back() { SheetOut(); _layer = Layer.Play; _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true); }
            string title = customer.gift ? "t_gift" : "t_order";
            if (items.Count == 1)
            {
                var one = OpenSheet("web order help", title, 600f, 268f, 210f, Back);
                Slice(one, "card", W / 2f, 187f, 556f, 160f, OPanelItem);
                OrderName(one, items[0], 124f);
                StepRow(one, items[0], 177f, 60f, 530f);
                Word(one, OrderNote(items[0]), W / 2f, 250f, OPanelItem + 1, 530f);
                KitButton(one, "green", "b_resume", W / 2f, 302f, 170f, 42f, Back);
                return;
            }
            var p = OpenSheet("web order help", title, 600f, 326f, 212f, Back);
            for (int row = 0; row < 2; row++)
            {
                float cy = 128f + row * 124f;
                Slice(p, "card", W / 2f, cy, 556f, 116f, OPanelItem);
                OrderName(p, items[row], cy - 44f);
                StepRow(p, items[row], cy + 1f, 50f, 530f);
            }
            KitButton(p, "green", "b_resume", W / 2f, 344f, 170f, 36f, Back);
        }

        // ---------------------------------------------------------------- the recipe book

        void ShowBook(int index, bool fromPause = false, bool fromSettings = false)
        {
            var entries = Recipes.Book(Save.Unlocked);
            if (fromPause)
                foreach (var customer in _slots)
                {
                    if (customer == null || customer.leaving) continue;
                    for (int i = 0; i < customer.items.Count; i++)
                    {
                        string wanted = customer.served[i] ? null : customer.items[i].BookCode();
                        if (wanted != null && !entries.Contains(wanted)) entries.Insert(0, wanted);
                    }
                }
            index = (index % entries.Count + entries.Count) % entries.Count;
            var item = Recipes.BookItem(entries[index]);
            void Back() { if (fromSettings) ShowSettings(fromPause); else if (fromPause) Pause(); else ShowNotebook(_noteTab); }
            var p = OpenSheet("web book", "t_book", 650f, 322f, 212f, Back, true, _panel == null || _panel.name != "web book");

            string key = Recipes.BaseKey(item);
            int count = Recipes.Count(key), rank = Recipes.Rank(count);
            var medal = Center(Spr(p, rank > 0 ? "UI/icon_star" : "UI/icon_star_empty", OPanelItem), 684f, 85f, 24f);
            medal.color = rank == 0 ? new Color(1f, 1f, 1f, .75f) : Color.white;
            var name = WordRight(p, "mst_" + rank, 667f, 84f, OPanelItem + 1);
            float barRight = 655f - WidthOf(name);
            KitBar(p, barRight - 190f, 85f, 190f, (float)count / Recipes.Target(count));
            SheetNumber(p, Recipes.Progress(count), barRight - 222f, 84f, OPanelItem + 1, 15f);

            Slice(p, "card", W / 2f, 200f, 606f, 184f, OPanelItem);
            OrderName(p, item, 126f);
            StepRow(p, item, 187f, 70f);
            Word(p, "note_" + Recipes.BookNote(item), W / 2f, 268f, OPanelItem + 1, 570f);
            int current = index;
            KitButton(p, "blue", "b_prev", W / 2f + 128f, 332f, 140f, 40f, () => ShowBook(current - 1, fromPause, fromSettings));
            SheetNumber(p, (index + 1) + "/" + entries.Count, W / 2f, 332f, OPanelItem + 1, 18f);
            KitButton(p, "green", "b_next", W / 2f - 128f, 332f, 140f, 40f, () => ShowBook(current + 1, fromPause, fromSettings));
        }

        // ---------------------------------------------------------------- how to play

        void ShowHelp(bool fromPause, bool fromSettings = false)
        {
            void Back() { if (fromPause || fromSettings || _mode == Mode.Paused) ShowSettings(fromPause || _mode == Mode.Paused); else BackHome(); }
            var p = OpenSheet("web help", "t_help", 620f, 326f, 212f, Back);
            string[] pictures = { "Web/basket", "Web/friestwo", "Web/pot", "Web/kettle", "Web/greens", "Web/tomatoes", "Text/recipe_badge" };
            for (int i = 0; i < pictures.Length; i++)
            {
                float cy = 91f + i * 42f;
                Slice(p, "card", W / 2f, cy, 580f, 37f, OPanelItem);
                Fit(Spr(p, pictures[i], OPanelItem + 1), 680f, cy, 42f, 32f);
                WordRight(p, "help_" + i, 648f, cy, OPanelItem + 1, 500f);
            }
        }

        // ---------------------------------------------------------------- the shift's account

        void ShowReceipt()
        {
            if (_panel == null || (_mode != Mode.Won && _mode != Mode.Lost)) return;
            var result = _panel; var body = _panelBody;
            var hits = _hits.FindAll(hit => hit.layer == Layer.Panel);
            result.gameObject.SetActive(false);
            _hits.RemoveAll(hit => hit.layer == Layer.Panel);
            _panel = null;          // kept aside, not taken down: the result comes back exactly as it was
            var p = OpenSheet("web receipt", "t_receipt", 660f, 258f, 193f, () =>
            {
                ClosePanel();
                if (result == null) return;
                _panel = result; _panelBody = body; _layer = Layer.Panel;
                result.gameObject.SetActive(true); _hits.AddRange(hits);
            });
            SaleEntry best = null;
            foreach (var entry in _sales) if (best == null || entry.count > best.count) best = entry;
            Slice(p, "card", W / 2f, 116f, 612f, 62f, OPanelItem);
            if (best == null) Word(p, "rc_empty", W / 2f, 116f, OPanelItem + 1);
            else
            {
                WordRight(p, "rc_top", 714f, 116f, OPanelItem + 1);
                FitFood(Spr(p, best.item.kind == Kind.Half ? best.item.HalfSprite() : best.item.OrderSprite(), OPanelItem + 1), 520f, 116f, 92f, 50f);
                var name = new GameObject("name").transform; name.SetParent(p, false);
                OrderName(name, best.item, 116f); name.localPosition = new Vector3(-104f * U, 0f, 0f);
                float w = SheetNumber(p, best.count.ToString(), 148f, 116f, OPanelItem + 1, 20f);
            }
            string average = _fed > 0 ? (_serviceTime / _fed).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "0";
            string[] values = { _fed.ToString(), average, _wasted.ToString(), _tips.ToString(), _perfect.ToString(), _coins.ToString() };
            for (int i = 0; i < 6; i++)
            {
                float cx = i % 2 == 0 ? 579f : 265f, cy = 180f + i / 2 * 48f;
                Slice(p, "card", cx, cy, 298f, 40f, OPanelItem);
                WordRight(p, "rc_" + i, cx + 138f, cy, OPanelItem + 1, 190f);
                bool coins = i == 3 || i == 5;
                var number = Number(p, values[i], cx - (i == 1 ? 78f : coins ? 100f : 116f), cy, OPanelItem + 1, 17f);
                foreach (var digit in number.GetComponentsInChildren<SpriteRenderer>()) digit.color = SheetInk;
                if (i == 1) Word(p, "rc_sec", cx - 122f, cy, OPanelItem + 1);
                if (coins) Center(Spr(p, "UI/icon_coin", OPanelItem + 1), cx - 130f, cy, 19f);
            }
        }

        // ---------------------------------------------------------------- the bigger cart

        void ShowExpansion()
        {
            var p = OpenSheet("web cart expansion", "t_expand", 600f, 262f, 212f, ShowShop);
            Slice(p, "card", W / 2f, 176f, 556f, 128f, OPanelItem);
            for (int i = 0; i < 4; i++) Fit(Spr(p, "Web/plate", OPanelItem + 1), 624f - i * 92f, 152f, 86f, 50f);
            Fit(Spr(p, "Web/kettle", OPanelItem + 1), 224f, 152f, 70f, 70f);
            Word(p, "x_what", W / 2f, 200f, OPanelItem + 1);
            Word(p, "x_how", W / 2f, 223f, OPanelItem + 1);
            if (Save.CanExpand)
            {
                if (!Save.Expanded) PricedButton(p, "green", "b_expand", 400, W / 2f, 294f, 220f, 44f, () => BuyExpansion(null));
                return;
            }
            var need = WordRight(p, "need", W / 2f + 128f, 294f, OPanelItem + 1);
            float x = W / 2f + 118f - WidthOf(need);
            float w = SheetNumber(p, "24", x - 14f, 294f, OPanelItem + 1, 18f);
            Center(Spr(p, "UI/icon_star", OPanelItem + 1), x - 14f - w / 2f - 15f, 293f, 21f);
            var have = WordRight(p, "have", W / 2f - 34f, 294f, OPanelItem + 1);
            x = W / 2f - 44f - WidthOf(have);
            w = SheetNumber(p, Save.TotalStars.ToString(), x - 14f, 294f, OPanelItem + 1, 18f);
            Center(Spr(p, "UI/icon_star", OPanelItem + 1), x - 14f - w / 2f - 15f, 293f, 21f);
        }

        /// <summary>A button carrying a word (or none), a price and the coin.</summary>
        SpriteRenderer PricedButton(Transform p, string colour, string word, int price, float cx, float cy, float w, float h, Action tap)
        {
            var face = KitButton(p, colour, null, cx, cy, w, h, tap);
            var label = word == null ? null : Word(p, word, cx, cy - 1f, OPanelItem + 2, w - 84f);
            var number = Number(p, price.ToString(), 0f, cy, OPanelItem + 2, Mathf.Min(20f, h * .56f));
            float lw = label == null ? 0f : WidthOf(label) + 10f, nw = GroupWidth(number), coin = Mathf.Min(19f, h * .56f), total = lw + nw + 5f + coin;
            if (label != null) label.transform.localPosition += new Vector3((total / 2f - (lw - 10f) / 2f) * U, 0f, 0f);
            float right = cx + total / 2f - lw;
            Center(Spr(p, "UI/icon_coin", OPanelItem + 2), right - coin / 2f, cy, coin);
            number.localPosition += new Vector3((right - coin - 5f - nw / 2f) * U, 0f, 0f);
            return face;
        }

        // ---------------------------------------------------------------- the shop

        void ShowShop()
        {
            Upgrades.CompleteAll();
            // Keep the existing home behind the sheet when refreshing after a purchase or a tab change.
            if (!_homeActive || _mode != Mode.Map || !_mapRoot.gameObject.activeSelf) ShowHome();
            _shopPage = Mathf.Clamp(_shopPage, 0, 1);
            int revision = ++_shopRevision;
            var panel = OpenSheet("web upgrade shop", "t_shop", 780f, 334f, 204f, BackHome, true, _panel == null || _panel.name != "web upgrade shop");
            // the balance, and beside it the bigger cart: bought from this row, never from a screen of its own (Ahmed)
            var wallet = Slice(panel, "chip", 121f, 71f, 104f, 28f, OPanel + 3);
            Center(Spr(panel, "Kit/round_plus", OPanel + 5), 64f, 70f, 32f);
            AddHit(Layer.Panel, 45f, 49f, 130f, 40f, () => { Sound.Play("button", ClickVolume); Fx.Pop(wallet.transform, -.06f, .12f); ShowCoins(ShowShop); }, null, 5);
            Center(Spr(panel, "UI/icon_coin", OPanel + 4), 156f, 71f, 19f);
            Number(panel, Save.Coins.ToString(), 111f, 71f, OPanel + 4, 21f);
            if (!Save.Expanded)
            {
                SpriteRenderer face = null;
                face = PricedButton(panel, Save.CanExpand && Save.Coins >= 400 ? "orange" : "grey", "b_expand", 400, 274f, 71f, 176f, 28f, () => BuyExpansion(face));
                Center(Spr(panel, "Web/plate", OPanelItem), 408f, 74f, 19f);
                Center(Spr(panel, "Web/kettle", OPanelItem), 387f, 73f, 24f);
            }
            for (int i = 0; i < 2; i++)
            {
                int page = i; bool on = i == _shopPage; float cx = i == 0 ? 609f : 235f;
                Slice(panel, on ? "tab_on" : "tab_off", cx, 108f, 366f, 30f, OPanelItem);
                Word(panel, (on ? "tw_" : "tb_") + (i == 0 ? "basic" : "more"), cx, 107f, OPanelItem + 1);
                if (!on) AddHit(Layer.Panel, cx - 183f, 90f, 366f, 38f, () => { _shopPage = page; Sound.Play("button", ClickVolume); ShowShop(); }, null, 3);
            }

            float[] cardX = { 678.25f, 422.05f, 166.35f };
            for (int slot = 0; slot < 3; slot++)
            {
                int index = _shopPage * 3 + slot;
                var def = Array.Find(Upgrades.All, item => item.key == ShopKeys[index]);
                if (def == null) continue;
                string key = ShopArtKeys[index];
                float cx = cardX[slot];
                int rank = Upgrades.Level(def.key);
                Stretch(Spr(panel, "Web/store-base-" + key, OPanel + 2), cx, 241.5f, 229f, 222f);      // ends above the sheet's own rim
                Word(panel, "st_up_" + key + "_" + rank, cx, 246f, OPanel + 3, 190f);      // what the next step gives, Tools/art/gen_upgrade_steps.py
                Center(Spr(panel, "Kit/steps_" + rank, OPanel + 3), cx, 269f, 21f);
                if (!Upgrades.Open(def))
                {
                    // nothing to sell before its food comes to the cart: a beginner's first coins go to a pan that is already there
                    KitButton(panel, "grey", null, cx, 303f, 198f, 32f, null);
                    WordRight(panel, "st_from_day", cx + 34f, 301.8f, OPanelItem + 2);
                    Number(panel, def.openAt.ToString(), cx - 22f, 303f, OPanelItem + 2, 19f);
                    Center(Spr(panel, "Kit/lock", OPanelItem + 2), cx + 58f, 302f, 20f);
                    continue;
                }
                if (rank >= def.prices.Length) { KitButton(panel, "grey", "b_max", cx, 303f, 198f, 32f, null); continue; }
                if (Upgrades.Pending(def))
                {
                    KitButton(panel, "orange", null, cx, 303f, 198f, 32f, () => ShowUpgradeSkip(def));
                    var timer = new GameObject("shop timer").transform; timer.SetParent(panel, false);
                    int shown = -1;
                    Fx.Run(dt =>
                    {
                        if (revision != _shopRevision || panel == null || _panel != panel) return false;
                        int left = Upgrades.Remaining(def);
                        if (!Upgrades.Pending(def) || left == 0)
                        {
                            if (Upgrades.Complete(def)) Sound.Play("unlock", .9f);
                            ShowShop(); return false;
                        }
                        if (left != shown) { shown = left; Clear(timer); Number(timer, $"{left / 60}:{left % 60:00}", cx, 303f, OPanelItem + 2, 19f); }
                        return true;
                    });
                    Fit(Spr(panel, "Web/store-chip-rush", OPanel + 4), cx, 334.5f, 71.7f, 20.9f);
                    continue;
                }
                SpriteRenderer buy = null;
                buy = PricedButton(panel, Save.Coins >= def.prices[rank] ? "green" : "grey", null, def.prices[rank], cx, 303f, 198f, 32f, () =>
                {
                    if (Time.unscaledTime - _lastShopPurchase < .5f) return;
                    if (!Upgrades.Buy(def)) { ShopNotice(buy); return; }
                    _lastShopPurchase = Time.unscaledTime;
                    Sound.Play(Upgrades.Pending(def) ? "button" : "unlock", .9f);
                    Sound.Play("coin", .6f); Haptics.Play(Haptics.Kind.Success);
                    RefreshHomeCoins();
                    ShowShop();
                    if (_panel != null) Fx.Confetti(_panel, _panel.TransformPoint(D(cx, 200f)), 16, OPanelItem + 5);
                });
                // The build time is not shown before the upgrade is bought (Ahmed): only the instant step gets its chip.
                if (rank == 0) Fit(Spr(panel, "Web/store-chip-instant", OPanel + 4), cx, 334.5f, 71.7f, 20.9f);
            }
        }

        // ---------------------------------------------------------------- the coin store

        const string CoinSheet = "coin store";
        Action _coinBack;
        SpriteRenderer _coinNote;

        /// <summary>
        /// Coins and "no ads" for real money, opened from every coin counter in the menus and from the settings. Every button
        /// carries the store's own price; what the player can earn by playing is written under them.
        /// </summary>
        void ShowCoins(Action back)
        {
            _coinBack = back;
            Purchases.Refresh();
            DrawCoins(true);
        }

        void DrawCoins(bool arriving, string note = null)
        {
            var p = OpenSheet(CoinSheet, "t_coins", 780f, 334f, 204f, _coinBack, true, arriving);
            Slice(p, "chip", 121f, 71f, 104f, 28f, OPanelItem);
            Center(Spr(p, "UI/icon_coin", OPanelItem + 1), 156f, 71f, 19f);
            Number(p, Save.Coins.ToString(), 111f, 71f, OPanelItem + 1, 21f);

            var packs = CoinStore.OnSale; int n = packs.Count;
            const float Across = 748f, Gap = 8f;
            float wide = Mathf.Min(192f, (Across - Gap * (n - 1)) / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var pack = packs[i]; float cx = W / 2f + ((n - 1) / 2f - i) * (wide + Gap);
                Slice(p, "card", cx, 171f, wide, 154f, OPanelItem);
                // each pack is a taller pile of the game's own coin; the tallest still ends below the "best" tag, all inside the card
                int size = Array.IndexOf(CoinStore.Packs, pack); int[] rows = size == 0 ? new[] { 2 } : size == 1 ? new[] { 3 } : size == 2 ? new[] { 3, 2 } : size == 3 ? new[] { 4, 3 } : new[] { 5, 4, 3 };
                for (int row = 0; row < rows.Length; row++)
                    for (int k = 0; k < rows[row]; k++)
                        Center(Spr(p, "UI/icon_coin", OPanelItem + 1 + row), cx + (k - (rows[row] - 1) / 2f) * 23f, 158f - row * 13f, 32f);
                float w = SheetNumber(p, pack.coins.ToString(), cx - 11f, 192f, OPanelItem + 2, 24f);
                Center(Spr(p, "UI/icon_coin", OPanelItem + 2), cx - 11f + w / 2f + 16f, 192f, 21f);
                if (n > 1 && i == n - 1) { Slice(p, "btn_red", cx, 107f, 58f, 21f, OPanelItem + 6); Word(p, "c_best", cx, 106f, OPanelItem + 7, 42f); }
                BuyButton(p, "green", pack.id, cx, 224f, wide - 22f, 34f);
            }

            Slice(p, "card", W / 2f, 286f, Across, 64f, OPanelItem);
            Fit(Spr(p, "Kit/no_ads", OPanelItem + 1), 764f, 286f, 46f, 46f);
            WordRight(p, "na_title", 736f, 273f, OPanelItem + 1);
            WordRight(p, Paid.NoAds ? "na_have" : "na_what", 736f, 298f, OPanelItem + 1, 470f);
            if (Paid.NoAds) Center(Spr(p, "UI/timer_done", OPanelItem + 1), 146f, 286f, 40f);
            else BuyButton(p, "orange", CoinStore.NoAds, 146f, 286f, 168f, 42f);

            KitButton(p, "blue", "b_restore", 129f, 343f, 142f, 30f, () =>
            {
                CoinNote("c_ask");
                Purchases.Restore(answer => StoreSaid(answer, answer == StoreAnswer.Done ? "c_back" : null, W / 2f, 286f, false));
            });
            // Android, not signed in: what he buys should follow him to a new phone
            if (CloudSave.CanSignIn) KitButton(p, "blue", "b_google", 265f, 343f, 116f, 30f, () => { CloudSave.Switch = true; if (!CloudSave.CanSignIn) DrawCoins(false); });
            CoinNote(note ?? (CloudSave.CanSignIn ? "c_google" : "c_free"), note != null);
        }

        /// <summary>A price and what a tap on it does.</summary>
        void BuyButton(Transform p, string colour, string id, float cx, float cy, float w, float h)
        {
            SpriteRenderer face = null;
            bool priced = CoinStore.Price(id, out string amount, out string currency);
            if (!priced) { face = KitButton(p, "grey", "b_off", cx, cy, w, h, Ask); return; }
            face = KitButton(p, colour, null, cx, cy, w, h, Ask);
            Money(p, amount, currency, cx, cy, Mathf.Min(19f, h * .54f), w - 18f);
            void Ask()
            {
                if (!Purchases.Has(id))
                {
                    Kick(face); Purchases.Refresh();
                    CoinNote(CoinStore.Planned ? "c_soon" : "c_off");
                    return;
                }
                CoinNote("c_ask");
                Purchases.Buy(id, answer => StoreSaid(answer, answer == StoreAnswer.Done ? "c_thanks" : null, cx, cy - 50f, true));
            }
        }

        /// <summary>«19.99 ج.م», centred: the digits, and to their left the currency, in words for Egypt and by its letters for the rest.</summary>
        void Money(Transform p, string amount, string currency, float cx, float cy, float height, float maxW)
        {
            var number = Number(p, amount, 0f, cy, OPanelItem + 2, height);
            var unit = new GameObject("currency").transform; unit.SetParent(p, false);
            float x = 0f; const float Tall = 1.8f;      // the currency's pictures are that much taller than the digits' (Tools/art/gen_store.py)
            foreach (string part in currency == "EGP" ? new[] { "EGP" } : Array.ConvertAll(currency.ToCharArray(), c => c.ToString()))
            {
                if (part.Length == 1 && (part[0] < 'A' || part[0] > 'Z')) continue;
                var sr = Center(Spr(unit, "Kit/cur_" + part, OPanelItem + 2), 0f, cy, height * Tall);
                float w = WidthOf(sr); sr.transform.localPosition += new Vector3((x + w / 2f) * U, 0f, 0f); x += w;
            }
            float digits = GroupWidth(number), gap = height * .34f, total = digits + gap + x, fit = Mathf.Min(1f, maxW / total);
            // both groups were laid out around x = 0 (the unit from 0 on); a price that is too long shrinks around the button's middle
            Place(number, total / 2f - digits / 2f); Place(unit, -total / 2f);
            void Place(Transform g, float at)
            {
                g.localScale = new Vector3(fit, fit, 1f);
                g.localPosition = new Vector3((cx + at * fit) * U, D(0f, cy).y * (1f - fit), 0f);
            }
        }

        /// <summary>The line under the packs: what the store is doing, or that the same coins are there for playing.</summary>
        void CoinNote(string word, bool pop = true)
        {
            if (_panel == null || _panel.name != CoinSheet) return;
            if (_coinNote != null) Kill(_coinNote.gameObject);
            _coinNote = CloudSave.CanSignIn ? Word(_panel, word, 555f, 342f, OPanelItem + 1, 440f) : Word(_panel, word, 504f, 342f, OPanelItem + 1, 540f);
            if (pop) Fx.Pop(_coinNote.transform, .12f, .25f);
        }

        /// <summary>The store has answered: the page shows it, if it is still open, and what was paid for is there.</summary>
        void StoreSaid(StoreAnswer answer, string good, float cx, float cy, bool party)
        {
            string word = answer == StoreAnswer.Done ? good : answer == StoreAnswer.Waiting ? "c_wait" : answer == StoreAnswer.NothingToRestore ? "c_none"
                : answer == StoreAnswer.NoStore ? CoinStore.Planned ? "c_soon" : "c_off" : answer == StoreAnswer.Failed ? "c_fail" : null;
            bool open = _panel != null && _panel.name == CoinSheet;
            if (open) DrawCoins(false, word);
            RefreshHomeCoins();
            if (answer != StoreAnswer.Done || !party) return;
            Sound.Play("coin", .8f); Haptics.Play(Haptics.Kind.Success);
            if (open) Fx.Confetti(_panel, _panel.TransformPoint(D(cx, cy)), 24, OPanelItem + 8);
        }

        /// <summary>Prices arrived, or (true) something paid for came by itself, as a purchase that a parent approved does.</summary>
        void StoreChanged(bool arrived)
        {
            if (_panel != null && _panel.name == CoinSheet) DrawCoins(false, arrived ? "c_thanks" : null);
            RefreshHomeCoins();
            if (arrived) Sound.Play("coin", .8f);
        }

        // ---------------------------------------------------------------- rewards for a video, on the result

        /// <summary>
        /// One optional video under the result: the day's coins once more after a win, once a day, or a minute more after a loss,
        /// once in a day's shift. The button says what it gives, and is only there while a video is waiting.
        /// </summary>
        void ResultReward(Transform p, bool won, float centre, Action<int> showCoins)
        {
            bool minute = !won && !_broken && !_extraUsed && _variant == PlayVariant.Story;
            if (!Ads.RewardedReady || (won ? _coins <= 0 || !Extras.DoubleWaiting : !minute)) return;
            var g = new GameObject("reward").transform; g.SetParent(p, false);
            bool used = false; int earned = _coins;
            // the result is one picture; a drawer of the same sheet comes out under it, so the button has a box of its own
            Slice(g, "sheet", centre, 340f, won ? 300f : 264f, 76f, OPanel - 1);
            KitButton(g, "orange", null, centre, 351f, won ? 262f : 220f, 36f, () =>
            {
                if (used || Ads.Busy) return;
                used = true;
                Ads.ShowRewarded(won ? Ads.DoubleCoins : Ads.ExtraMinute, () =>
                {
                    _watched = true;
                    if (won) Extras.TakeDouble(earned);         // the first share was banked in Win()
                }, got =>
                {
                    if (!got) { used = false; return; }         // he closed it, or it never came: the offer is still there
                    if (p == null) return;
                    if (won)
                    {
                        Kill(g.gameObject); showCoins(earned * 2);
                        Sound.Play("combo_4", .8f, 0f); Sound.Play("coin", .7f);
                        Fx.Confetti(p, p.TransformPoint(D(centre, 191f)), 24, OPanelItem + 3);
                        return;
                    }
                    _extraUsed = _bonus = true; _timeLeft = 60f; _endAt = -1f; _nextText = null;
                    SheetOut(); _layer = Layer.Play;
                    // after a video the day counts back in, as it does after a pause
                    if (Application.isPlaying) { _mode = Mode.Paused; StartCountdown(); }
                    else { _mode = Mode.Playing; Sound.Street(true); }
                    Sound.Uncle("yalla", "ya_waly");
                });
            });
            // from the right: the little television, what it gives, and for the coins how many
            float right = centre + (won ? 112f : 78f);
            Fit(Spr(g, "UI/icon_ad", OPanelItem + 3), right - 14f, 350f, 28f, 24f);
            var label = WordRight(g, won ? "b_double" : "b_minute", right - 34f, 349.8f, OPanelItem + 3);
            if (won)
            {
                float left = right - 34f - WidthOf(label) - 8f;
                var more = Number(g, "+" + earned, 0f, 351f, OPanelItem + 3, 19f); float w = GroupWidth(more);
                more.localPosition += new Vector3((left - 19f - w / 2f) * U, 0f, 0f);
                Center(Spr(g, "UI/icon_coin", OPanelItem + 3), left - 8f, 351f, 18f);
            }
            // nothing else on the card answers while the video is on its way
            AddHit(Layer.Panel, -400f, -400f, W + 800f, H + 800f, () => { }, () => Ads.Busy, 99);
        }
    }
}
