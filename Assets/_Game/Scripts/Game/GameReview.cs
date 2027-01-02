using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Maeda
{
    // Every screen the player can reach, opened by name for the review pictures (Maeda.EditorTools.Review). It writes
    // progress into PlayerPrefs, so it only runs in the cloud check or from the editor menu, which puts the saves back.
    public sealed partial class Game
    {
        /// <summary>The game's clock. The review photographs motion outside play mode, where Unity's own clock stands still.</summary>
        internal static float ReviewNow = -1f;
        internal static float Now => ReviewNow >= 0f ? ReviewNow : Time.time;

        public static readonly string[] ReviewScreens =
        {
            "home", "home_new", "today", "today_taken", "notebook", "notebook_new", "goals", "achievements", "friend", "finish", "finish_locked", "book",
            "journey", "journey_days", "shop_1", "shop_2", "shop_poor", "expansion_locked", "expansion_open", "skip", "settings", "pause",
            "help", "help_pause", "leave", "retry", "lesson_1", "lesson_9",
            "win_1", "win_3", "win_6", "win_8", "lose", "lose_rule", "lose_likes", "goal_3", "goal_6", "goal_14", "goal_47", "play_2", "play_6", "play_15", "play_18", "end_day", "busy", "receipt", "recipe", "play_1", "play_12", "play_25", "play_49", "play_expanded", "rush", "endless", "rush_end", "endless_end", "finish_worn", "goal", "recipe_2", "tickets",
            "play_4", "play_7", "play_9", "play_20", "play_28", "play_31", "play_33", "play_34", "play_37", "play_40", "play_41", "play_43", "play_46", "play_53", "play_56",
            "kitchen_cooking", "kitchen_ready", "kitchen_burnt", "kitchen_empty", "kitchen_plates", "kitchen_plates_expanded", "mood_low", "mood_dots", "time_low",
            "coach_1", "coach_9", "toast_ach", "toast_task", "toast_coins", "shop_pending", "shop_begin", "shop_mid", "shop_max", "shop_expanded", "finish_need",
            "win_2", "win_hood", "win_final", "win_ad", "lose_ad", "friend_new", "book_0", "book_3", "book_10", "book_12",
            "days_0", "days_1", "days_3", "days_4", "days_5", "days_6",
            "lesson_2", "lesson_3", "lesson_4", "lesson_5", "lesson_6", "lesson_7", "lesson_8", "lesson_10", "lesson_11", "lesson_13", "lesson_14", "lesson_16", "lesson_17",
            "lesson_19", "lesson_20", "lesson_21", "lesson_22", "lesson_25", "lesson_28", "lesson_31", "lesson_34", "lesson_37", "lesson_40", "lesson_43", "lesson_46", "lesson_49", "lesson_53",
            "ipad_home", "ipad_play", "ipad_settings", "wide_home", "wide_play",
            "finish_default", "coins", "coins_soon", "coins_store", "coins_abroad", "coins_google", "settings_google", "settings_paid", "kitchen_dishes", "kitchen_kettle", "kitchen_eggs", "kitchen_full", "kitchen_reserve", "kitchen_tea", "coach_glass", "coach_whistle", "coach_tea_once", "kitchen_stove", "kitchen_feature", "coach_5", "coach_7", "lesson_12", "coach_cook", "coach_wait", "coach_take", "coach_dish_egg", "coach_pick", "coach_serve", "coach_tea", "say_bread", "say_room", "coach_done", "win_shop", "kitchen_sauces", "ipad_kitchen_sauces", "coach_tahini", "coach_shatta",
        };

        /// <summary>Motions photographed as a row of frames: the name, how many frames, and the seconds between them.</summary>
        public static readonly string[] ReviewMotions = { "move_arrive 16 .16", "move_serve 20 .1", "move_angry 10 .16", "move_combo 10 .1", "move_fill 8 .06", "move_sheet 8 .05", "move_home 6 .25", "move_win 10 .15", "move_goal 8 .1", "move_cook 8 .12", "move_collect 8 .06", "move_blink 8 .034", "move_tea 16 .08", "move_sauce 14 .07" };

        public void ReviewStep(float seconds)
        {
            for (float t = 0f; t < seconds - .001f; t += 1f / 30f)
            {
                ReviewNow += 1f / 30f; Fx.Step(1f / 30f);
                if (_mode == Mode.Playing) Step(1f / 30f);
                LateUpdate();
            }
        }


        static void ReviewProgress(int day, int coins, int stars, int visits)
        {
            PlayerPrefs.SetInt("maeda.unlocked", day); PlayerPrefs.SetInt("maeda.coins", coins);
            for (int i = 1; i <= LevelDef.Total; i++) PlayerPrefs.SetInt("maeda.stars." + i, i < day ? (stars > 0 ? stars : 1 + i % 3) : 0);
            for (int i = 0; i < Friends.Count; i++) PlayerPrefs.SetInt("maeda.friend." + i, visits <= 0 ? 0 : Mathf.Max(0, visits - i * 2));
            for (int i = 1; i <= LevelDef.Total; i++) PlayerPrefs.SetInt("maeda.lesson." + i, 1);
        }

        public void ReviewSetup(string name)
        {
            bool fresh = name == "home_new" || name == "notebook_new" || name == "shop_poor" || name == "expansion_locked" || name == "lesson_1" || name == "finish_locked" || name == "play_1" || name == "friend_new" || name == "coach_1" || name == "finish_need";
            ReviewNow = name.StartsWith("move_") ? 0f : name.StartsWith("mood_") ? 1f : -1f;
            if (fresh) ReviewProgress(1, 0, 0, 0); else ReviewProgress(20, 1240, 0, 9);
            Init();
            _cam.orthographicSize = H * U / 2f;
            _cam.transform.position = new Vector3(W * U / 2f, H * U / 2f, -10f);
            _giftShown = true;
            ShowHome();
            void Shift(int day, PlayVariant variant = PlayVariant.Story)
            {
                StartLevel(day, variant); ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing;
                for (int s = 0; s < _def.slots; s++)
                {
                    if (_slots[s] == null) Spawn(s);
                    var c = _slots[s]; if (c == null) continue;
                    PutAtCounter(c);
                    if (c.patienceMax > 0f) { c.patience = c.patienceMax * (.3f + .22f * s); c.patienceBar.Set(c.patience / c.patienceMax); }
                }
                _hintIdle = 5f; TickHint(.02f);
                RefreshKitchen(); RefreshHud();
            }
            void Fill(CookState state)
            {
                foreach (var c in new[] { _boil, _taameya, _fries })
                {
                    if (!c.unlocked) continue;
                    c.state = state; c.inPot = state == CookState.Burnt ? 0 : c.batch; c.t = (state == CookState.Cooking ? c.cookTime : c.burnTime) * .6f;
                }
                RefreshKitchen();
            }
            void Plates()
            {
                var foods = new[] { Item.Half(Maeda.Fill.Foul), Item.Half(Maeda.Fill.Foul | Maeda.Fill.Taameya), Item.MakeDish(DishKind.Foul), Item.Half(0) };
                for (int i = 0; i < _plates.Count; i++) if (_plates[i].open) _plates[i].content = foods[i % 4];
                if (_slots[2] != null) { _slots[2].items = new List<Item> { Item.Half(Maeda.Fill.Foul) }; _slots[2].served = new bool[1]; BuildTicket(_slots[2]); }
                RefreshKitchen();
            }
            void Won(int day, int stars)
            {
                Shift(day); _mode = Mode.Won; _angry = 3 - stars; _fed = _def.total - _angry; _coins = _def.aim == Aim.Coins ? _def.target + 23 : 88; _dishes = _likes = _def.target + 1; ShowWin(stars);
            }
            if (name.StartsWith("ipad_") || name.StartsWith("wide_"))
            {
                float aspect = name[0] == 'i' ? 4f / 3f : 20f / 9f;
                _cam.aspect = aspect; _cam.orthographicSize = Mathf.Max(H * U / 2f, W * U / 2f / aspect);
                name = name.Substring(5); if (name == "play") name = "play_20";
                if (name == "home") { ShowHome(); LayoutBleed(); return; }
                LayoutBleed();
            }
            switch (name)
            {
                case "kitchen_cooking": Shift(21); Fill(CookState.Cooking); _shiftStarted = true; _heat = Upgrades.TeaTime * .5f; _refill = Upgrades.FoulRefillTime * .5f; _beans = 0; RefreshSupplies(); for (int i = 0; i < 20; i++) TickKitchen(.05f); break;
                case "kitchen_ready": Shift(21); Fill(CookState.Ready); SetCups(Upgrades.TeaBatch); RefreshSupplies(); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                case "kitchen_burnt": Shift(21); Fill(CookState.Burnt); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                case "kitchen_empty": Shift(21); _beans = 0; _tomato.left = _lettuce.left = 0; RefreshTray(_tomato); RefreshTray(_lettuce); RefreshSupplies(); break;
                case "kitchen_plates": Shift(21); Plates(); break;
                case "kitchen_plates_expanded": PlayerPrefs.SetInt("maeda.expanded", 1); Shift(25); Plates(); break;
                case "mood_low": Shift(21); for (int i = 0; i < 3; i++) if (_slots[i] != null) { _slots[i].patience = _slots[i].patienceMax * (.12f + .13f * i); _slots[i].patienceBar.Set(_slots[i].patience / _slots[i].patienceMax); UpdateEmote(_slots[i]); } break;
                case "mood_dots": Shift(8); foreach (var c in _slots) if (c != null) Emote(c, c.slot == 1 ? "heart" : "dots", 9f); break;
                case "time_low": Shift(15); _shiftStarted = true; _timeLeft = 8f; RefreshClock(); break;
                case "coach_1": case "coach_9": case "coach_5": case "coach_7":
                    Shift(name[6] - '0'); BeginCoach(); _hintIdle = 5f; TickHint(.02f); break;
                case "toast_ach": Shift(12); AchToast(Extras.Achievements[0]); break;
                case "toast_task": Shift(12); TaskToast(0); break;
                case "toast_coins": Shift(12); _coins = _coinsAir = 17; DropCoins(14, GuestX(1)); DropCoins(3, GuestX(2)); RefreshHud(); break;
                case "shop_pending": _marketFromHome = true; Upgrades.Set("up_fpan", 1); Upgrades.Buy(Upgrades.Find("up_fpan")); _shopPage = 0; ShowShop(); break;
                case "shop_begin": case "shop_mid": _marketFromHome = true; if (name == "shop_begin") ReviewProgress(3, 74, 0, 0); else for (int i = 0; i < ShopKeys.Length; i++) Upgrades.Set(ShopKeys[i], 1 + i % 4); _shopPage = name == "shop_begin" ? 1 : 0; ShowShop(); break;
                case "shop_max": _marketFromHome = true; Upgrades.SetAll(Upgrades.Steps); _shopPage = 0; ShowShop(); break;
                case "shop_expanded": _marketFromHome = true; PlayerPrefs.SetInt("maeda.expanded", 1); _shopPage = 1; ShowShop(); break;
                case "coach_cook": case "coach_wait": case "coach_take": case "coach_dish_egg": case "coach_pick": case "coach_serve":
                    Shift(5); BeginCoach(); _plates[1].content = LevelDef.Code("foul"); _selected = name == "coach_pick" ? 0 : 1; _plates[0].content = Item.Half(0);
                    if (name == "coach_wait") { _boil.state = CookState.Cooking; _boil.t = 1f; _boil.inPot = _boil.batch; }
                    if (name == "coach_dish_egg") { _eggDish.count = 2; RefreshDish(_eggDish); }
                    if (name == "coach_take") { _boil.state = CookState.Ready; _boil.inPot = _boil.batch; }
                    if (name == "coach_serve") _plates[1].content = LevelDef.Code("foulEgg");
                    RefreshCooker(_boil); RefreshKitchen(); _hintIdle = 5f; TickHint(.02f); break;
                // two glasses on the table on an early day; the lesson's glass; the kettle about to be poured in a lesson; the
                // same step once for a player who learned tea before there were glasses
                case "kitchen_tea": Upgrades.Set("up_plates", 3); Shift(6); SetCups(2); RefreshSupplies(); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                case "move_tea": Upgrades.Set("up_plates", 3); Shift(13); _shiftStarted = true; TapKettle(); for (int i = 0; i < 100 && _heat > .12f; i++) { Fx.Step(.02f); TickKitchen(.02f); } break;
                case "coach_tea_once":
                    Shift(21); _slots[1].items = new List<Item> { Item.Teas(1) }; _slots[1].served = new bool[1]; _slots[1].gift = _slots[1].driver = false; BuildTicket(_slots[1]);
                    _reviewTeaCoach = true; Pour(1); for (int i = 0; i < 30; i++) TickKitchen(.05f); _hintIdle = 5f; TickHint(.02f); break;
                case "coach_tea": case "coach_glass": case "coach_whistle":
                    Shift(2); if (name == "coach_glass") SetCups(1); if (name == "coach_whistle") { TapKettle(); for (int i = 0; i < 100 && _heat > .9f; i++) { Fx.Step(.02f); TickKitchen(.02f); } }
                    BeginCoach(); foreach (var guest in _slots) if (guest != null && guest.arrivalId == 0) { guest.items = new List<Item> { Item.Teas(1) }; guest.served = new bool[1]; BuildTicket(guest); }
                    _hintIdle = 5f; TickHint(.02f); break;
                case "say_bread": case "say_room": case "coach_done": Shift(9); _reviewSay = true; Say(name == "say_bread" ? "no_bread" : name == "say_room" ? "no_room" : "ls_done"); _reviewSay = false; break;
                case "win_shop": Shift(16); Save.Coins = 900; _fed = _def.total - 1; _coins = 63; _mode = Mode.Won; ShowWin(2); break;
                case "finish_default": Weekly.Wear(0); ShowFinish(0, true); break;
                case "coins": ShowCoins(BackHome); break;
                case "coins_soon": ShowCoins(BackHome); { Hit buy = null; foreach (var h in _hits) if (h.layer == Layer.Panel && h.priority == 4 && h.rect().Contains(new Vector2(W / 2f * U, (H - 224f) * U))) buy = h; buy?.tap(); } break;
                // the store has answered: in Egypt, after "no ads" was bought; and abroad, with one pack not in the store
                case "coins_store":
                    PlayerPrefs.SetInt(Paid.NoAdsKey, 1); Purchases.PriceForTests = id => (id == CoinStore.NoAds ? 19.99m : CoinStore.Find(id).pounds, "EGP");
                    ShowCoins(BackHome); StoreSaid(StoreAnswer.Done, "c_thanks", W / 2f, 180f, false); Purchases.PriceForTests = null; break;
                case "coins_abroad":
                    Purchases.PriceForTests = id => id == "maeda_coins_5" ? ((decimal, string)?)null : id == CoinStore.NoAds ? (1234.99m, "SAR") : (id == "maeda_coins_1" ? .125m : Math.Round(CoinStore.Find(id).pounds * .0385m, 2), id == "maeda_coins_1" ? "KWD" : "USD");
                    ShowCoins(BackHome); StoreSaid(StoreAnswer.Waiting, null, 0f, 0f, false); Purchases.PriceForTests = null; break;
                // Android, before the player signs in at Google
                case "coins_google": case "settings_google":
                    CloudSave.GoogleForTests = GoogleSave.GamesForTests = true;
                    if (name == "coins_google") ShowCoins(BackHome); else ShowSettings();
                    CloudSave.GoogleForTests = null; GoogleSave.GamesForTests = false; break;
                case "settings_paid": PlayerPrefs.SetInt(Paid.NoAdsKey, 1); ShowSettings(); break;
                case "kitchen_dishes": Shift(21); _friesDish.count = 5; _falafelDish.count = 3; _eggDish.count = 4; RefreshDish(_friesDish); RefreshDish(_falafelDish); RefreshDish(_eggDish); Fill(CookState.Ready); break;
                case "kitchen_kettle": Upgrades.Set("up_plates", 3); Shift(21); SetCups(2); RefreshSupplies(); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                case "kitchen_reserve": PlayerPrefs.SetInt("maeda.expanded", 1); Upgrades.Set("up_plates", 5); Shift(13); SetCups(2); RefreshSupplies(); TapKettle(); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                // everything on the fire, a boiled egg on the first plate
                case "kitchen_stove":
                    Shift(21); Fill(CookState.Cooking); _shiftStarted = true; _heat = Upgrades.TeaTime * .5f; _refill = Upgrades.FoulRefillTime * .5f; _beans = 0;
                    _plates[0].content = Item.MakeDish(DishKind.Eggs, 1); _plates[1].content = LevelDef.Code("friesA"); _plates[2].content = Item.MakeDish(DishKind.Eggs, 1); _selected = 0;
                    RefreshSupplies(); RefreshKitchen(); for (int i = 0; i < 6; i++) TickKitchen(.05f); break;
                // what the sauces look like on every kind of sandwich, and a tap on each bottle, the second before the first is back
                case "kitchen_sauces": case "move_sauce":
                    PlayerPrefs.SetInt("maeda.expanded", 1); Shift(25); PlayerPrefs.SetInt("maeda.expanded", 0);
                    var dressed = name == "move_sauce" ? new[] { "foul", "friesL", "foulEgg", "mixA" } : new[] { "foulH", "friesA", "falafelAHLT", "eggsA" };
                    for (int i = 0; i < 4; i++) if (_plates[i].open) _plates[i].content = LevelDef.Code(dressed[i]);
                    _selected = 0; RefreshKitchen();
                    if (name == "move_sauce") { PutTopping(Topping.Tahini); LaterInShift(.35f, () => PutTopping(Topping.Shatta)); }
                    break;
                case "coach_tahini": case "coach_shatta":
                    Shift(name == "coach_tahini" ? 11 : 14); BeginCoach();
                    foreach (var guest in _slots) if (guest != null && guest.arrivalId == 0) { guest.items = new List<Item> { LevelDef.Code(name == "coach_tahini" ? "foulA" : "foulH") }; guest.served = new bool[1]; BuildTicket(guest); }
                    _plates[0].content = LevelDef.Code("foul"); _selected = 0; RefreshKitchen(); _hintIdle = 5f; TickHint(.02f); break;
                case "kitchen_feature": Shift(31); Fill(CookState.Ready); SetCups(1); RefreshSupplies(); RefreshKitchen(); for (int i = 0; i < 6; i++) TickKitchen(.05f); break;
                case "kitchen_eggs":
                    Shift(23); _plates[0].content = LevelDef.Code("eggs"); _plates[1].content = LevelDef.Code("eggsA"); _plates[2].content = LevelDef.Code("foulEggA"); _selected = 2;
                    _slots[1].items = new List<Item> { LevelDef.Code("eggsA") }; _slots[2].items = new List<Item> { LevelDef.Code("eggs"), Item.Teas(1) };
                    for (int i = 1; i < 3; i++) { _slots[i].served = new bool[_slots[i].items.Count]; _slots[i].gift = _slots[i].driver = false; BuildTicket(_slots[i]); }
                    RefreshKitchen(); break;
                case "kitchen_full":
                    PlayerPrefs.SetInt("maeda.expanded", 1); Upgrades.SetAll(Upgrades.Steps); Shift(28); Plates(); _friesDish.count = _falafelDish.count = _eggDish.count = 8; RefreshDish(_friesDish); RefreshDish(_falafelDish); RefreshDish(_eggDish);
                    Fill(CookState.Cooking); SetCups(2); RefreshSupplies(); for (int i = 0; i < 10; i++) TickKitchen(.05f); break;
                case "move_collect": Shift(21); _shiftStarted = true; Fill(CookState.Ready); TapCooker(_fries); TapCooker(_taameya); TapCooker(_boil); break;
                case "finish_need": ShowFinish(4, true); break;
                case "win_2": Won(12, 2); break;
                case "win_6": Won(6, 3); break;
                case "win_8": Won(8, 2); break;
                case "lose_rule": Shift(14); _broken = true; _burnt = 1; _fed = 6; _coins = 71; _mode = Mode.Lost; ShowWebResult(false, 0); break;
                case "lose_likes": Shift(6); _fed = 7; _angry = 1; _likes = 3; _coins = 71; _mode = Mode.Lost; ShowWebResult(false, 0); break;
                case "end_day": Shift(12); Stamp("end_day"); break;
                // the counter in the middle of a rush: one served and ticked, coins on the counter, a combo running
                case "busy":
                    Shift(29); _shiftStarted = true; Fill(CookState.Cooking); _fries.state = CookState.Ready; _fries.t = _fries.burnTime * .4f; Plates(); _friesDish.count = 3; RefreshDish(_friesDish);
                    _streak = 3; _lastServe = _clock - 2f; _coins = 74; _coinsAir = 14; RefreshHud(); ShowCombo(); TickHud(0f);
                    foreach (var guest in _slots) if (guest != null && guest.items.Count == 2) { guest.served[0] = guest.landed[0] = true; BuildTicket(guest); break; }
                    { var gone = _slots[2]; if (gone != null) { ReleaseFigure(gone); Kill(gone.ticket.gameObject); _hits.Remove(gone.ticketHit); _hits.Remove(gone.recipeHit); _slots[2] = null; } }
                    DropCoins(14, GuestX(2)); RefreshHud(); RefreshKitchen(); break;
                case "win_hood": Won(16, 3); break;
                case "win_final": Won(56, 3); break;
                case "win_ad": case "lose_ad":
                    Shift(12); Ads.Provider = new ReviewAds(); _mode = name == "win_ad" ? Mode.Won : Mode.Lost; _fed = 7; _coins = 63; _timeLeft = 0f;
                    ShowWebResult(name == "win_ad", name == "win_ad" ? 2 : 0); Ads.Provider = null; break;
                case "goal": case "goal_3": case "goal_6": case "goal_14": case "goal_47": Shift(name == "goal" ? 12 : int.Parse(name.Substring(5))); ClearCustomers(); GoalCard(() => { }); break;
                case "recipe_2": Shift(13); _slots[2].items = new List<Item> { LevelDef.Code("falafelAH"), Item.Teas(1) }; _slots[2].served = new bool[2]; BuildTicket(_slots[2]); ShowRecipe(_slots[2]); break;
                case "tickets":
                    Shift(23); var pairs = new[] { new[] { "falafelAH", "tea" }, new[] { "foulEgg", "friesH" }, new[] { "foulEgg" } };
                    for (int i = 0; i < 3; i++) if (_slots[i] != null) { _slots[i].items = new List<Item>(); foreach (var k in pairs[i]) _slots[i].items.Add(LevelDef.Code(k)); _slots[i].served = new bool[_slots[i].items.Count]; _slots[i].gift = _slots[i].driver = false; BuildTicket(_slots[i]); }
                    break;
                case "friend_new": ShowFriends(3); break;
                case "book_0": case "book_3": case "book_10": case "book_12": ShowBook(int.Parse(name.Substring(5))); break;
                case "days_0": case "days_1": case "days_3": case "days_4": case "days_5": case "days_6": ReviewProgress(56, 900, 0, 9); _journeyHood = name[5] - '0'; ShowJourney(true); break;
                case "move_arrive": StartLevel(12); ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; break;
                case "move_serve": Shift(12); _shiftStarted = true; Plates(); Serve(_plates[0]); break;
                case "move_angry": Shift(12); _shiftStarted = true; if (_slots[2] != null) { _angry++; Leave(_slots[2], false); } break;
                case "move_combo": Shift(12); _shiftStarted = true; _streak = 3; _lastServe = _clock; if (_slots[1] != null) Combo(_slots[1]); break;
                case "move_fill": Shift(12); _shiftStarted = true; _selected = 0; _plates[0].content = Item.Half(0); RefreshKitchen(); TapFoul(); break;
                case "move_sheet": ShowNotebook(0); break;
                case "move_home": break;
                case "move_blink": Shift(12); _blinkAt = .06f; break;
                case "move_goal": Shift(14); ClearCustomers(); ReviewNow = -1f; GoalCard(() => { }); ReviewNow = 0f; break;
                case "move_cook": Shift(21); _shiftStarted = true; Fill(CookState.Ready); _fries.t = _fries.burnTime - 2f; Cheer(); break;
                case "move_win": Won(12, 3); break;
                case "home": case "home_new": break;
                case "notebook": case "notebook_new": ShowNotebook(0); break;
                case "goals": Weekly.Record(2); ShowNotebook(1); break;
                case "achievements": PlayerPrefs.SetInt("maeda.life.serve", 64); PlayerPrefs.SetInt("maeda.ach.hood_2", 1); ShowNotebook(2); break;
                case "today": PlayerPrefs.SetInt("maeda.daily.streak", 2); PlayerPrefs.SetInt("maeda.daily.last", Extras.Today - 1); ShowToday(); break;
                case "today_taken":
                    Extras.ClaimGift(); foreach (var t in Extras.TodayTasks) Extras.Report(t.stat, t.goal); Extras.ClaimTask(0);
                    ShowToday(); break;
                case "friend": ShowFriends(1); break;
                case "finish": ShowFinish(1, true); break;
                case "finish_locked": ShowFinish(6, true); break;
                case "book": ShowBook(6); break;
                case "journey": ShowJourney(false); break;
                case "journey_days": _journeyHood = 2; ShowJourney(true); break;
                case "shop_1": case "shop_poor": _marketFromHome = true; _shopPage = 0; ShowShop(); break;
                case "shop_2": _marketFromHome = true; _shopPage = 1; ShowShop(); break;
                case "expansion_locked": case "expansion_open": ShowExpansion(); break;
                case "skip":
                    _marketFromHome = true; ShowShop();
                    var egg = Upgrades.Find("up_egg");
                    Upgrades.Set("up_egg", 1); Upgrades.Buy(egg); ShowUpgradeSkip(egg); break;
                case "settings": ShowSettings(); break;
                case "pause": Shift(20); Pause(); break;
                case "help": ShowHelp(false, true); break;
                case "help_pause": Shift(20); _mode = Mode.Paused; ShowHelp(true, true); break;
                case "leave": Shift(20); _shiftStarted = true; RequestLeave(false); break;
                case "retry": Shift(20); _shiftStarted = true; RequestLeave(true); break;
                case "win_1": case "win_3": case "receipt":
                    Shift(12); _mode = Mode.Won; _fed = 7; _coins = 63; _tips = 9; _serviceTime = 61f; _wasted = 1; _perfect = 3;
                    _sales.Clear(); RecordSale(LevelDef.Code("falafelAH"));
                    ShowWin(name == "win_1" ? 1 : 3); if (name == "receipt") ShowReceipt(); break;
                case "lose": Shift(12); _mode = Mode.Lost; _fed = 4; _coins = 31; ShowWebResult(false, 0); break;
                case "recipe": Shift(20); ShowRecipe(_slots[2]); break;
                case "play_expanded":
                    PlayerPrefs.SetInt("maeda.expanded", 1); Shift(25); PlayerPrefs.SetInt("maeda.expanded", 0); break;
                case "rush": Shift(20, PlayVariant.Rush); break;
                case "endless": Shift(20, PlayVariant.Endless); break;
                case "rush_end": case "endless_end":
                    Shift(20, name == "rush_end" ? PlayVariant.Rush : PlayVariant.Endless); _fed = 14; _coins = 92; _tips = 6; _serviceTime = 90f; FinishVariant(); break;
                case "finish_worn": Weekly.Wear(3); ShowFinish(3, true); Weekly.Wear(0); break;
                case string lesson when lesson.StartsWith("lesson_"):
                    PlayerPrefs.DeleteKey("maeda.lesson." + lesson.Substring(7)); StartLevel(int.Parse(lesson.Substring(7))); break;
                default: Shift(int.Parse(name.Substring(5), CultureInfo.InvariantCulture)); break;
            }
        }

        float _filmTap;

        /// <summary>A shift played by the bot and filmed frame by frame, so the movement itself can be watched.</summary>
        public void FilmStart(int day)
        {
            ReviewSetup("play_" + day);
            ReviewNow = 0f; ClearCustomers(); _arrived = 0; _def = LevelDef.Get(day); _nextSpawn = _clock + .2f; _filmTap = 1.2f;
            _hintIdle = -999f;
            GoalCard(() => _shiftStarted = true);       // the whole opening, as a player sees it
        }

        public float FilmLeft() => _timeLeft;

        public void FilmFrame(float seconds, float reaction)
        {
            for (float t = 0f; t < seconds - .001f; t += 1f / 60f)
            {
                ReviewNow += 1f / 60f; Fx.Step(1f / 60f);
                if (_mode == Mode.Playing) { _hintIdle = -999f; Step(1f / 60f); }
                LateUpdate();
                _filmTap -= 1f / 60f;
                if (_filmTap > 0f || _mode != Mode.Playing) continue;
                _filmTap = reaction * UnityEngine.Random.Range(.8f, 1.25f);
                var at = NextHint();
                if (at == null) { FilmAhead(); continue; }
                HintHit(at.Value)?.tap();
            }
        }

        /// <summary>With nothing to serve at this moment, a real player puts the next batch on the fire.</summary>
        void FilmAhead()
        {
            foreach (var c in new[] { _fries, _taameya, _boil }) if (c.unlocked && (c.state == CookState.Idle || (c.state == CookState.Ready && DishOf(c).count < DishHolds))) { TapCooker(c); return; }
            if (_def.tea && _heat <= 0f && Cups == 0) TapKettle();
        }

        sealed class ReviewAds : Ads.IRewardedProvider
        {
            public bool Ready => true;
            public void Show(string placement, Action opened, Action earned, Action closed) { }
            public void Tick() { }
        }

        /// <summary>Runs the opening motions out, so the picture shows the screen at rest.</summary>
        public void ReviewSettle()
        {
            for (int i = 0; i < 60; i++) Fx.Step(.05f);
            if (ReviewNow < 0f) return;
            ReviewNow += 1f;
            foreach (var c in _slots) if (c != null) UpdateEmote(c);
        }

        /// <summary>The live tap areas of the layer on top, as "priority left top width height" in design units.</summary>
        public string ReviewHits()
        {
            var text = new StringBuilder();
            foreach (var hit in _hits)
            {
                if (hit.layer != _layer) continue;
                if (hit.active != null && !hit.active()) continue;
                var r = hit.rect();
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0} {2:0.0} {3:0.0} {4:0.0}",
                    hit.priority, r.xMin / U, H - r.yMax / U, r.width / U, r.height / U));
            }
            return text.ToString();
        }
    }
}
