using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    // The menus, all built from one kit (Resources/Art/Kit, baked by Tools/art/gen_kit.py from the web game's own CSS):
    // the same sheet, red banner, close button, buttons, tabs and brown numbers everywhere. A screen opens with
    // OpenSheet, closes from the X on the sheet's corner or from the empty area around it, and never leaves the player
    // on a different screen from the one he opened it on.
    public sealed partial class Game
    {
        static readonly Color SheetInk = Hex(0x713212);

        // design padding and natural height of each stretchable piece, as baked
        static readonly Dictionary<string, Vector2> KitBox = new Dictionary<string, Vector2>
        {
            { "sheet", new Vector2(14f, 0f) }, { "card", new Vector2(3f, 0f) }, { "card_dim", new Vector2(3f, 0f) }, { "title", new Vector2(8f, 45f) },
            { "tab_off", new Vector2(3f, 30f) }, { "tab_on", new Vector2(3f, 30f) }, { "bar", new Vector2(2f, 11f) }, { "pill", new Vector2(2f, 11f) }, { "bar_fill", new Vector2(2f, 11f) }, { "hud_fill", new Vector2(1.5f, 18f) },
            { "chip", new Vector2(3f, 26f) }, { "ring", new Vector2(4f, 38f) }, { "btn", new Vector2(8f, 38f) },
        };

        /// <summary>A stretchable kit piece whose visible box is w x h centred on (cx, cy); its ends keep their shape.</summary>
        static SpriteRenderer Slice(Transform p, string name, float cx, float cy, float w, float h, int order)
        {
            var sr = Spr(p, "Kit/" + name, order);
            var box = KitBox[name.StartsWith("btn_") ? "btn" : name];
            float k = box.y > 0f ? h / box.y : 1f;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2((w / k + 2f * box.x) * U, (h / k + 2f * box.x) * U);
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = D(cx, cy);
            return sr;
        }

        /// <summary>A baked line of Arabic at its own size, shrunk only when it is wider than maxW.</summary>
        static SpriteRenderer Word(Transform p, string key, float cx, float cy, int order, float maxW = 999f)
            => FitCenter(Spr(p, "Kit/w_" + key, order), cx, cy + 1.6f, maxW);      // Baloo sits high in its line box

        /// <summary>The same, ending at the right edge given: where an Arabic line starts.</summary>
        static SpriteRenderer WordRight(Transform p, string key, float right, float cy, int order, float maxW = 999f)
            => RightEdge(Word(p, key, right, cy, order, maxW), right, cy + 1.6f);

        /// <summary>A button: kit face, its word, and a tap area at least 44 units tall.</summary>
        SpriteRenderer KitButton(Transform p, string colour, string word, float cx, float cy, float w, float h, Action tap)
        {
            var face = Slice(p, "btn_" + colour, cx, cy, w, h, OPanelItem + 1);     // above the card it may sit on
            var label = word == null ? null : Word(p, word, cx, cy - 1.2f, OPanelItem + 2, w - 18f);
            if (tap == null) return face;
            float hit = Mathf.Max(h + 6f, 44f);
            AddHit(Layer.Panel, cx - w / 2f - 3f, cy - hit / 2f, w + 6f, hit, () =>
            {
                Sound.Play("button", ClickVolume);
                Fx.Pop(face.transform, -.06f, .12f); if (label != null) Fx.Pop(label.transform, -.06f, .12f);
                tap();
            }, () => face != null, 4);      // a button that was taken off a sheet no longer answers
            return face;
        }

        void KitRound(Transform p, string icon, float cx, float cy, Action tap, int priority = 4)
        {
            var face = Center(Spr(p, "Kit/round_" + icon, OPanelItem + 3), cx, cy, 56f);
            AddHit(Layer.Panel, cx - 27f, cy - 27f, 54f, 54f, () =>
            {
                Sound.Play("button", ClickVolume); Fx.Pop(face.transform, -.08f, .12f); tap();
            }, null, priority);
        }

        /// <summary>A coin and its amount in the sheet's brown, centred on (cx, cy).</summary>
        void Price(Transform p, int amount, float cx, float cy, float height = 15f, bool plus = false)
        {
            float w = SheetNumber(p, amount.ToString(), cx - 9f, cy, OPanelItem + 1, height);
            Center(Spr(p, "UI/icon_coin", OPanelItem + 1), cx - 9f + w / 2f + 11f, cy, height + 1f);
        }

        void KitBar(Transform p, float left, float cy, float width, float part)
        {
            Slice(p, "bar", left + width / 2f, cy, width, 11f, OPanelItem + 1);     // above the card it sits on
            part = Mathf.Clamp01(part);
            if (part <= 0f) return;
            float w = Mathf.Max(12f, width * part);
            Slice(p, "bar_fill", left + width - w / 2f, cy, w, 11f, OPanelItem + 2);      // fills from the right, as Arabic reads
        }

        /// <summary>Opens the shared sheet: blurred game behind, banner on the top edge, X on the corner.</summary>
        Transform OpenSheet(string id, string title, float w, float h, float cy, Action close, bool dismiss = true, bool sound = true)
        {
            EndVolumeDrag();
            ClearCardFaces();
            var behind = LiftBackdrop();
            TakeDownPanel();
            _shopHint = null;
            _panel = new GameObject(id).transform;
            _panel.SetParent(_overlayRoot, false);
            _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p, behind);
            float top = cy - h / 2f, left = W / 2f - w / 2f;
            Slice(p, "sheet", W / 2f, cy, w, h, OPanel);
            var word = Spr(p, title.StartsWith("Text/") ? title : "Kit/w_" + title, OPanel + 6);
            FitCenter(word, W / 2f, top - 5.5f, 260f);
            if (title.StartsWith("Text/")) Center(word, W / 2f, top - 6f, 38f);
            Slice(p, "title", W / 2f, top - 6f, WidthOf(word) + 44f, 45f, OPanel + 5);
            AddHit(Layer.Panel, left, top - 30f, w, h + 36f, () => { }, null, 1);
            if (dismiss) AddHit(Layer.Panel, -400f, -400f, W + 800f, H + 800f, () => { Sound.Play("button", ClickVolume); close(); }, null, 0);
            KitRound(p, "close", left + w - 8f, top + 8f, close, 9);
            if (sound)
            {
                Sound.Play("whoosh", .5f);
                SheetIn(p, behind != null);
            }
            return p;
        }

        void BackHome() { if (!_homeActive) { Go(ShowHome); return; } SheetOut(); ShowHome(false); }

        // ---------------------------------------------------------------- today: the daily gift and the three tasks

        internal static bool TodayWaiting => Extras.GiftWaiting || Extras.AnyClaimable;

        void ShowToday(bool sound = true)
        {
            var p = OpenSheet("today", "t_today", 640f, 312f, 212f, BackHome, true, sound);
            int cur = Extras.GiftDay;
            bool waiting = Extras.GiftWaiting;
            for (int i = 0; i < 7; i++)
            {
                float cx = W / 2f + (3 - i) * 84f, cy = 113f;
                bool taken = i < cur || (i == cur && !waiting), today = i == cur && waiting;
                var card = Slice(p, taken ? "card_dim" : "card", cx, cy, 78f, 58f, OPanelItem);
                if (today) card.color = Hex(0xffe27a);
                var day = WordRight(p, "day", cx + 22f, cy - 15f, OPanelItem + 1);
                SheetNumber(p, (i + 1).ToString(), cx + 22f - WidthOf(day) - 4f, cy - 15f, OPanelItem + 1, 14f);
                if (taken) Center(Spr(p, "UI/timer_done", OPanelItem + 1), cx, cy + 12f, 21f);
                else Price(p, Extras.DayCoins[i], cx, cy + 12f, 17f);
            }
            if (waiting) KitButton(p, "green", "b_take", W / 2f, 168f, 170f, 36f, () =>
            {
                if (Extras.ClaimGift() <= 0) return;
                Sound.Play("coin", .8f); Sound.Play("combo_3", .7f, 0f); Haptics.Play(Haptics.Kind.Success);
                Fx.Confetti(p, p.TransformPoint(D(W / 2f, 120f)), 30, OPanelItem + 6);
                Sound.Uncle("ya_waly", "bilhana"); RefreshHomeCoins();
                Later(.7f, () => { if (_panel == p) ShowToday(false); });
            });
            else Word(p, "gift_back", W / 2f, 165f, OPanelItem + 1, 500f);
            WordRight(p, "h_tasks", 716f, 204f, OPanelItem + 1);
            for (int i = 0; i < Extras.TaskCount; i++)
            {
                var t = Extras.TodayTasks[i]; int index = i;
                float cy = 235f + i * 42f;
                int done = Mathf.Min(Extras.Progress(i), t.goal);
                Slice(p, Extras.Claimed(i) ? "card_dim" : "card", W / 2f, cy, 592f, 37f, OPanelItem);
                WordRight(p, "task_" + t.id, 706f, cy, OPanelItem + 1, 200f);
                KitBar(p, 358f, cy, 130f, (float)done / t.goal);
                SheetNumber(p, done + "/" + t.goal, 314f, cy, OPanelItem + 1, 14f);
                Price(p, t.coins, 250f, cy, 15f);
                RewardState(p, Extras.Claimed(i), Extras.Claimable(i), 175f, cy, () =>
                {
                    if (Extras.ClaimTask(index) <= 0) return;
                    ClaimedReward(p, 175f, cy); Later(.5f, () => { if (_panel == p) ShowToday(false); });
                });
            }
        }

        /// <summary>«خد» when a reward waits, «اتاخدت» once taken, nothing while it is still being earned.</summary>
        void RewardState(Transform p, bool claimed, bool claimable, float cx, float cy, Action claim)
        {
            if (claimed) { Word(p, "claimed", cx, cy, OPanelItem + 1); }
            else if (claimable) { var b = KitButton(p, "green", "b_claim", cx, cy, 64f, 27f, claim); Fx.Pop(b.transform, .1f, .4f); }
        }

        void ClaimedReward(Transform p, float cx, float cy)
        {
            Sound.Play("coin", .8f); Sound.Play("unlock", .6f); Haptics.Play(Haptics.Kind.Success);
            Fx.Confetti(p, p.TransformPoint(D(cx, cy)), 18, OPanelItem + 6);
            RefreshHomeCoins();
        }

        // ---------------------------------------------------------------- the notebook

        int _noteTab;
        static readonly string[] NoteTabs = { "friends", "goals", "ach", "recipes" };

        void ShowModes() => ShowNotebook(Extras.AnyAchClaimable ? 2 : _noteTab);      // the red dot leads to what it is about
        void ShowWeekly() => ShowNotebook(1);
        void ShowAchievements() => ShowNotebook(2);

        void ShowNotebook(int tab, bool sound = true)
        {
            _noteTab = Mathf.Clamp(tab, 0, 2);
            var p = OpenSheet("notebook", "t_notebook", 672f, 308f, 211f, BackHome, true, sound);
            for (int i = 0; i < NoteTabs.Length; i++)
            {
                int index = i; float cx = W / 2f + (1.5f - i) * 158f; bool on = i == _noteTab;
                Slice(p, on ? "tab_on" : "tab_off", cx, 95f, 152f, 32f, OPanelItem);
                Word(p, (on ? "tw_" : "tb_") + NoteTabs[i], cx, 94.5f, OPanelItem + 1, 130f);
                if (i == 2 && Extras.AnyAchClaimable) Center(Spr(p, "Kit/dot", OPanelItem + 2), cx - 68f, 83f, 16f);
                if (!on) AddHit(Layer.Panel, cx - 77f, 73f, 154f, 44f, () =>
                {
                    Sound.Play("button", ClickVolume);
                    if (index == 3) ShowBook(0); else ShowNotebook(index, false);
                }, null, 3);
            }
            if (_noteTab == 0) NoteFriends(p); else if (_noteTab == 1) NoteGoals(p); else NoteAchievements(p);
        }

        void NoteFriends(Transform p)
        {
            var regular = Regulars(8);
            if (regular.Count == 0)
            {
                Center(Spr(p, "Web/basket", OPanelItem), W / 2f, 188f, 76f);
                Word(p, "s_nofriends", W / 2f, 250f, OPanelItem + 1, 560f);
                return;
            }
            Word(p, "s_friends", W / 2f, 127f, OPanelItem + 1, 560f);
            for (int i = 0; i < regular.Count; i++)
            {
                int id = regular[i], visits = Friends.Visits(id);
                float cx = W / 2f + (1.5f - i % 4) * 158f, cy = 187f + i / 4 * 104f, right = cx + 66f;
                Slice(p, "card", cx, cy, 150f, 96f, OPanelItem);
                Face(p, id, cx - 38f, cy, 62f, 73f);
                var name = RightEdge(Center(Spr(p, "Text/friend_name_" + id, OPanelItem + 1), right, cy - 24f, 25f), right, cy - 24f);
                if (WidthOf(name) > 70f) RightEdge(FitCenter(name, right, cy - 24f, 70f), right, cy - 24f);
                name.color = SheetInk;                                  // the name is baked in cream, for a banner
                float n = SheetNumber(p, visits.ToString(), right - 5f, cy + 2f, OPanelItem + 1, 14f);
                WordRight(p, visits == 1 ? "visit" : "visits", right - n - 4f, cy + 2f, OPanelItem + 1, 48f);
                var rank = Center(Spr(p, "Text/friend_rank_" + Friends.Rank(visits), OPanelItem + 1), right, cy + 26f, 21f);
                if (WidthOf(rank) > 72f) FitCenter(rank, right, cy + 26f, 72f);
                RightEdge(rank, right, cy + 26f);
                AddHit(Layer.Panel, cx - 75f, cy - 48f, 150f, 96f, () => { Sound.Play("button", ClickVolume); ShowFriends(id); }, null, 3);
            }
        }

        void Face(Transform p, int id, float cx, float cy, float w, float h)
        {
            // the same figure as at the counter, cut at the waist and standing still
            float k = Mathf.Min(w / 110f, h / 112f);
            var body = new GameObject("face " + id).transform; body.SetParent(p, false);
            body.localPosition = D(cx, cy + 56f * k); body.localScale = new Vector3(k, k, 1f);
            new GaitRig(body, id, OPanelItem + 1, true).Show(GaitPose.At(new GaitPose.Input { id = id, clock = 1f, speech = -1f, thanks = -1f, anger = -1f, greet = -1f }));
        }

        void NoteGoals(Transform p)
        {
            int challenge = Weekly.Challenge, count = Weekly.Progress, goal = Weekly.Goals[challenge];
            const float R = 580f, L = 264f;
            Slice(p, "card", R, 174f, 308f, 108f, OPanelItem);
            WordRight(p, "h_weekly", R + 142f, 138f, OPanelItem + 1);
            WordRight(p, "weekly_" + challenge, R + 142f, 159f, OPanelItem + 1, 280f);
            KitBar(p, R - 70f, 180f, 210f, (float)count / goal);
            SheetNumber(p, count + "/" + goal, R - 108f, 179f, OPanelItem + 1, 13f);
            WordRight(p, "s_prize", R + 142f, 208f, OPanelItem + 1, 170f);
            KitButton(p, "blue", "b_prize", R - 90f, 209f, 112f, 25f, () => ShowFinish(5 + challenge));

            int fast = 2 + (int)DateTime.Now.DayOfWeek % 4;
            Slice(p, "card", L, 174f, 308f, 108f, OPanelItem);
            WordRight(p, "h_daily", L + 142f, 138f, OPanelItem + 1);
            WordRight(p, "daily_goal_" + fast, L + 142f, 165f, OPanelItem + 1, 280f);
            WordRight(p, "daily_reward", L + 142f, 196f, OPanelItem + 1, 200f);
            if (Extras.FastDailyClaimed) RewardState(p, true, false, L - 100f, 196f, null);

            Mode(R, "endless", PlayVariant.Endless); Mode(L, "rush", PlayVariant.Rush);
            void Mode(float cx, string key, PlayVariant variant)
            {
                Slice(p, "card", cx, 290f, 308f, 104f, OPanelItem);
                WordRight(p, "h_" + key, cx + 142f, 256f, OPanelItem + 1);
                WordRight(p, "s_" + key, cx + 142f, 281f, OPanelItem + 1, 280f);
                int best = Save.Best(variant);
                if (best > 0)
                {
                    var label = WordRight(p, "best", cx + 142f, 315f, OPanelItem + 1);
                    SheetNumber(p, best.ToString(), cx + 142f - WidthOf(label) - 12f, 315f, OPanelItem + 1, 15f);
                }
                KitButton(p, "green", "b_play", cx - 88f, 314f, 112f, 32f, () => Go(() => { ClosePanel(); StartLevel(Save.Unlocked, variant); }));
            }
        }

        void NoteAchievements(Transform p)
        {
            var list = Extras.Achievements;
            for (int i = 0; i < list.Length; i++)
            {
                var a = list[i];
                float cx = i % 2 == 0 ? 580f : 264f, cy = 136f + i / 2 * 39f;
                bool claimed = Extras.AchClaimed(a);
                Slice(p, claimed ? "card_dim" : "card", cx, cy, 308f, 35f, OPanelItem);
                WordRight(p, "ach_" + a.id, cx + 144f, cy, OPanelItem + 1, 140f);
                if (a.goal > 1 && !claimed) SheetNumber(p, Mathf.Min(Extras.AchProgress(a), a.goal) + "/" + a.goal, cx - 4f, cy, OPanelItem + 1, 10.5f);
                Price(p, a.coins, cx - 62f, cy, 12f);
                RewardState(p, claimed, Extras.AchClaimable(a), cx - 119f, cy, () =>
                {
                    if (Extras.ClaimAch(a) <= 0) return;
                    ClaimedReward(p, cx - 119f, cy); Later(.5f, () => { if (_panel == p) ShowNotebook(2, false); });
                });
            }
        }

        /// <summary>One customer's story: his picture, what he is like, and the three stories his visits open.</summary>
        void ShowFriends(int id)
        {
            id = (id % Friends.Count + Friends.Count) % Friends.Count;
            var p = OpenSheet("friend", "Text/friend_name_" + id, 620f, 290f, 212f, () => ShowNotebook(0));
            int visits = Friends.Visits(id), left = Friends.Left(visits);
            Slice(p, "card", 200f, 205f, 130f, 160f, OPanelItem);
            Face(p, id, 200f, 200f, 116f, 140f);
            FitCenter(Spr(p, "Text/friend_rank_" + Friends.Rank(visits), OPanelItem + 2), 200f, 304f, 120f);
            FitCenter(Spr(p, "Text/friend_bio_" + id, OPanelItem + 1), 496f, 113f, 400f);
            for (int story = 0; story < 3; story++)
            {
                bool open = Friends.StoryOpen(visits, story);
                float cy = 154f + story * 48f;
                Slice(p, open ? "card" : "card_dim", 496f, cy, 420f, 42f, OPanelItem);
                FitCenter(Spr(p, open ? "Text/friend_story_" + id + "_" + story : "Kit/w_lk_" + story, OPanelItem + 1), 496f, cy, 396f);
            }
            FitCenter(Spr(p, left > 0 ? "Kit/w_fl_" + Mathf.Min(left, 4) : "Text/friend_family", OPanelItem + 1), 496f, 312f, 400f);
        }

        // ---------------------------------------------------------------- the cart's designs

        /// <summary>
        /// Nearly the whole screen: the cart as it will look on the left, large enough that the awning clears his face
        /// (Ahmed, 2026-12-24: the designs were hiding it), and the nine designs on the right in two columns, by how
        /// they are earned.
        /// </summary>
        void ShowFinish(int index, bool fromHome = false)
        {
            index = (index % 9 + 9) % 9;
            var p = OpenSheet("cart finishes", "t_decorate", 780f, 334f, 208f, () => { if (fromHome) BackHome(); else ShowNotebook(1); }, true, _panel == null || _panel.name != "cart finishes");
            const float cx0 = 274f, top = 73f;
            Stretch(Spr(p, "Kit/finish_scene", OPanelItem), cx0, top + 126f, 440f, 252f);
            if (index > 0) Center(Spr(p, "Kit/awning_" + index, OPanelItem + 3), cx0, top + 14f, 40f);
            for (int side = -1; side <= 1 && index >= 2; side += 2)
                Stretch(Spr(p, "Web/cart-finish-lamp", OPanelItem + 2), cx0 + side * 196f, top + 52f, 26f, 78f);
            // The original board is anchored at its corner and the other eight at their middle, so it is placed by its own
            // bounds: it used to land over his face.
            var board = Stretch(Spr(p, index == 0 ? "Web/cart-front" : "Web/cart-finish-" + index, OPanelItem + 2), cx0, top + 233f, 452f, 38.8f);
            board.transform.localPosition -= Vector3.Scale(board.sprite.bounds.center, board.transform.localScale);

            WordRight(p, "h_stars", 790f, 81f, OPanelItem + 1);
            Center(Spr(p, "UI/icon_star", OPanelItem + 1), 727f, 80f, 17f);
            Word(p, "h_prizes", 579f, 81f, OPanelItem + 1);
            for (int i = 0; i < 9; i++)
            {
                int choice = i;
                float cx = i < 5 ? 727f : 579f, cy = 112f + i % 5 * 42f;
                Center(Spr(p, "Kit/finish_" + i, OPanelItem), cx, cy, 34f);
                bool open = Weekly.CanWear(i);
                Word(p, "fin_" + i, open ? cx : cx + 14f, cy, OPanelItem + 1, 84f);
                if (!open) Center(Spr(p, "Kit/lock", OPanelItem + 1), cx - 40f, cy, 17f);
                else if (Weekly.Finish == i) Center(Spr(p, "UI/timer_done", OPanelItem + 1), cx - 52f, cy, 17f);
                if (i == index) Slice(p, "ring", cx, cy, 146f, 37f, OPanelItem + 2);
                AddHit(Layer.Panel, cx - 73f, cy - 21f, 146f, 42f, () => { Sound.Play("button", ClickVolume); ShowFinish(choice, fromHome); }, null, 3);
            }

            const float foot = 347f;
            var have = WordRight(p, "have", 790f, foot, OPanelItem + 1);
            float w = SheetNumber(p, Save.TotalStars.ToString(), 775f - WidthOf(have), foot, OPanelItem + 1, 16f);
            Center(Spr(p, "UI/icon_star", OPanelItem + 1), 775f - WidthOf(have) - w / 2f - 14f, foot - 1f, 19f);
            if (Weekly.Finish == index) KitButton(p, "grey", "b_worn", cx0, foot, 170f, 36f, null);
            else if (Weekly.CanWear(index)) KitButton(p, "green", "b_wear", cx0, foot, 170f, 36f, () =>
            {
                if (!Weekly.Wear(index)) return;
                Sound.Play("unlock", .7f); Haptics.Play(Haptics.Kind.Success); ShowFinish(index, fromHome);
            });
            else if (index >= 5) Word(p, "s_locked_prize", cx0, foot, OPanelItem + 1, 260f);
            else
            {
                var need = WordRight(p, "need", cx0 + 50f, foot, OPanelItem + 1);
                float n = SheetNumber(p, (index == 2 ? 6 : index == 3 ? 18 : 40).ToString(), cx0 + 34f - WidthOf(need), foot, OPanelItem + 1, 16f);
                Center(Spr(p, "UI/icon_star", OPanelItem + 1), cx0 + 34f - WidthOf(need) - n / 2f - 14f, foot - 1f, 19f);
            }
        }

        // ---------------------------------------------------------------- the end of the open shift and the rush minute

        /// <summary>The end of «وردية مفتوحة» or «دقيقة زحمة». No stray tap leaves it: the X and the house go home.</summary>
        void ShowVariantResult(int stars)
        {
            Action home = () => Go(ShowHome);
            var p = OpenSheet("variant result", _variant == PlayVariant.Rush ? "t_rush" : "t_endless", 470f, 284f, 212f, home, false, false);
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 74f : 62f;
                Fit(Spr(p, i < stars ? "Web/result-star-full" : "Web/result-star-empty", OPanelItem), W / 2f + (1 - i) * 62f, 128f, size, size);
            }
            KitButton(p, "blue", "b_receipt", 238f, 112f, 76f, 28f, ShowReceipt);
            Line(180f, "h_served", _fed); Line(216f, "h_best", Save.Best(_variant));
            void Line(float cy, string word, int value)
            {
                Slice(p, "card", W / 2f, cy, 400f, 32f, OPanelItem);
                WordRight(p, word, 606f, cy, OPanelItem + 1);
                SheetNumber(p, value.ToString(), 400f, cy, OPanelItem + 1, 18f);
            }
            Price(p, _coins, 278f, 180f, 18f);
            if (_weeklyPrizeEarned || _dailyFastBonus)
                Fit(Spr(p, _weeklyPrizeEarned ? "Text/weekly_prize_earned" : "Kit/w_rt_fast", OPanelItem), W / 2f, 249f, 330f, 19f);
            KitButton(p, "green", "b_again", W / 2f + 46f, 294f, 190f, 42f, () => { var mode = _variant; ClosePanel(); StartLevel(_level, mode); });
            KitRound(p, "home", W / 2f - 92f, 294f, home);
        }

        // ---------------------------------------------------------------- settings and pause: one screen

        void ShowSettings(bool fromPause = false)
        {
            Action close = fromPause ? (Action)ResumeFromPause : BackHome;
            var p = OpenSheet("web settings", fromPause ? "t_pause" : "t_settings", 632f, 306f, 212f, close);
            var rows = new (string word, Sound.Channel channel, Func<bool> get, Action<bool> set)[]
            {
                ("set_music", Sound.Channel.Music, () => Sound.MusicOn, v => Sound.MusicOn = v),
                ("set_voice", Sound.Channel.Voice, () => Sound.VoiceOn, v => Sound.VoiceOn = v),
                ("set_sfx", Sound.Channel.Effects, () => Sound.SoundOn, v => Sound.SoundOn = v),
                ("set_street", Sound.Channel.Street, () => Sound.StreetOn, v => Sound.StreetOn = v),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                float cy = 101f + i * 39f;
                Slice(p, "card", W / 2f, cy, 584f, 34f, OPanelItem);
                WordRight(p, row.word, 700f, cy, OPanelItem + 1, 130f);
                const float left = 226f, width = 316f;
                Slice(p, "bar", left + width / 2f, cy, width, 11f, OPanelItem + 1);
                var slider = new VolumeSlider { channel = row.channel, panel = p, left = left, y = cy, width = width, knobSize = 27f, reversed = true, value = Sound.Volume(row.channel) };
                slider.fill = Block(p, left, cy - 3f, 1f, 6f, Hex(0x67c80a), OPanelItem + 2);
                slider.knob = Spr(p, "Kit/knob", OPanelItem + 3);
                DrawVolume(slider); Fade();
                AddHit(Layer.Panel, left - 16f, cy - 19f, width + 32f, 38f, () => BeginVolumeDrag(slider), null, 3);
                KitSwitch(p, 168f, cy, row.get, v => { row.set(v); Fade(); });
                void Fade()
                {
                    var c = new Color(1f, 1f, 1f, row.get() ? 1f : .4f);
                    slider.knob.color = c; var f = slider.fill.color; f.a = c.a; slider.fill.color = f;
                }
            }
            Small(616f, "set_battery", () => FrameRate.Battery, v => FrameRate.Battery = v);
            Small(W / 2f, "set_haptics", () => Haptics.On, v => { Haptics.On = v; Haptics.Play(Haptics.Kind.Light); });
            Small(228f, "set_cloud", () => CloudSave.Enabled, v => CloudSave.Enabled = v);
            void Small(float cx, string word, Func<bool> get, Action<bool> set)
            {
                Slice(p, "card", cx, 262f, 188f, 36f, OPanelItem);
                WordRight(p, word, cx + 84f, 262f, OPanelItem + 1, 112f);
                KitSwitch(p, cx - 62f, 262f, get, set);
            }
            if (fromPause)
            {
                KitButton(p, "green", "b_resume", 632f, 321f, 128f, 40f, ResumeFromPause);
                KitButton(p, "blue", "b_help", 496f, 321f, 120f, 36f, () => ShowHelp(true, true));
                KitButton(p, "blue", "b_recipes", 370f, 321f, 108f, 36f, () => ShowBook(0, true, true));
                KitRound(p, "retry", 262f, 321f, () => RequestLeave(true));
                KitRound(p, "home", 196f, 321f, () => RequestLeave(false));
            }
            else
            {
                // "no ads" stands here too, with the way to bring a purchase back beside it, until it is bought
                bool offer = !Paid.NoAds; float wide = offer ? 112f : 138f, step = offer ? 119f : 146f, x = W / 2f + step * (offer ? 2f : 1.5f);
                if (offer) { KitButton(p, "green", "b_noads", x, 321f, wide, 38f, () => ShowCoins(() => ShowSettings())); x -= step; }
                KitButton(p, "blue", "b_help", x, 321f, wide, 38f, () => ShowHelp(false, true));
                KitButton(p, "blue", "b_recipes", x - step, 321f, wide, 38f, () => ShowBook(0, false, true));
                KitButton(p, "orange", "b_report", x - step * 2f, 321f, wide, 38f, () => ShowReport());       // also with "no ads": the videos stay
                KitButton(p, "orange", "b_privacy", x - step * 3f, 321f, wide, 38f, () => Application.OpenURL(PrivacyUrl));
            }
        }

        /// <summary>
        /// «بلّغ عن إعلان»: the player's mail app opens with the report already written (AdReport), or he copies it. copied: the
        /// line under the buttons says so.
        /// </summary>
        void ShowReport(bool copied = false)
        {
            var p = OpenSheet("report ad", "t_report", 540f, 246f, 212f, () => ShowSettings(), true, !copied);
            Word(p, "rp_1", W / 2f, 134f, OPanelItem + 1, 500f);
            Word(p, "rp_2", W / 2f, 161f, OPanelItem + 1, 500f);
            Word(p, "rp_3", W / 2f, 182f, OPanelItem + 1, 500f);
            Word(p, "rp_4", W / 2f, 208f, OPanelItem + 1, 500f);
            KitButton(p, "green", "b_write", W / 2f + 98f, 252f, 180f, 42f, AdReport.Write);
            KitButton(p, "blue", "b_copy", W / 2f - 98f, 252f, 180f, 42f, () => { AdReport.Copy(); ShowReport(true); });
            Word(p, copied ? "rp_copied" : "rp_mail", W / 2f, 301f, OPanelItem + 1, 500f);
        }

        void KitSwitch(Transform p, float cx, float cy, Func<bool> get, Action<bool> set)
        {
            var art = Center(Spr(p, get() ? "Kit/switch_on" : "Kit/switch_off", OPanelItem + 1), cx, cy, 32f);
            AddHit(Layer.Panel, cx - 34f, cy - 19f, 68f, 38f, () =>
            {
                set(!get()); art.sprite = Art(get() ? "Kit/switch_on" : "Kit/switch_off");
                Fx.Pop(art.transform, .08f, .24f); Sound.Play("button", ClickVolume);
            }, null, 4);
        }

        void ResumeFromPause()
        {
            SheetOut(); _layer = Layer.Play;
            // a running shift counts back in; one that has not begun, or a lesson, just carries on
            if (_shiftStarted && !_coaching && Application.isPlaying) { StartCountdown(); return; }
            _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true);
        }

        void RequestLeave(bool retry)
        {
            void LeaveShift()
            {
                if (retry) { var mode = _variant; Go(() => { ClosePanel(); StartLevel(_level, mode); }); }
                else Go(ShowHome);
            }
            if (!_shiftStarted) { LeaveShift(); return; }
            // the X and the empty area go back to the pause sheet: this used to land on the map with the shift still open
            var p = OpenSheet("leave", retry ? "t_retry" : "t_leave", 420f, 160f, 206f, () => ShowSettings(true));
            Word(p, "s_leave", W / 2f, 178f, OPanelItem + 1, 380f);
            KitButton(p, "green", "b_continue", W / 2f + 98f, 236f, 170f, 42f, ResumeFromPause);
            KitButton(p, "red", retry ? "b_retry" : "b_leave", W / 2f - 98f, 236f, 170f, 42f, LeaveShift);
        }

        // ---------------------------------------------------------------- finishing an upgrade early

        internal static bool SkipQuoteValid(int shown, int actual) => actual <= shown;

        void ShowUpgradeSkip(Upgrades.Def def)
        {
            int index = Array.IndexOf(ShopKeys, def.key);
            if (index < 0 || !Upgrades.Pending(def) || Upgrades.Remaining(def) == 0) { if (index >= 0) Upgrades.Complete(def); ShowShop(); return; }
            var p = OpenSheet("web upgrade time skip", "t_skip", 460f, 216f, 208f, ShowShop);
            string pic = ShopArtKeys[index] == "greens" ? "tomato" : ShopArtKeys[index];
            Fit(Spr(p, Recipes.Art(pic), OPanelItem), 560f, 172f, 110f, 76f);
            var live = new GameObject("skip timer").transform; live.SetParent(p, false);
            Word(p, "s_time", W / 2f, 226f, OPanelItem + 1, 420f);
            int quoted = 0, shown = -1;
            KitButton(p, "blue", "b_wait", W / 2f + 100f, 272f, 170f, 42f, ShowShop);
            KitButton(p, "green", null, W / 2f - 100f, 272f, 180f, 42f, () =>
            {
                if (!SkipQuoteValid(quoted, Upgrades.SkipCost(def))) { Sound.Play("wrong", .5f); Paint(); return; }
                if (Upgrades.Buy(def)) { Sound.Play("unlock", .9f); Haptics.Play(Haptics.Kind.Success); RefreshHomeCoins(); ShowShop(); }
                else { Sound.Play("wrong", .5f); ShopNotice(null); }
            });
            Word(p, "b_finish", W / 2f - 64f, 270f, OPanelItem + 2, 92f);
            void Paint()
            {
                int left = Upgrades.Remaining(def);
                shown = left; quoted = Upgrades.SkipCost(def); Clear(live);
                var time = Number(live, $"{left / 60}:{left % 60:00}", 372f, 172f, OPanelItem + 1, 52f);
                foreach (var glyph in time.GetComponentsInChildren<SpriteRenderer>()) glyph.color = SheetInk;
                var price = Number(live, quoted.ToString(), 262f, 271f, OPanelItem + 2, quoted > 999 ? 15f : 20f);
                Center(Spr(live, "UI/icon_coin", OPanelItem + 2), 262f + GroupWidth(price) / 2f + 10f, 271f, 15f);
            }
            Paint();
            Fx.Run(dt =>
            {
                if (p == null || _panel != p) return false;
                int left = Upgrades.Remaining(def);
                if (!Upgrades.Pending(def) || left == 0) { if (Upgrades.Complete(def)) Sound.Play("unlock", .9f); ShowShop(); return false; }
                if (left != shown) Paint();
                return true;
            });
        }
    }
}
