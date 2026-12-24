using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Checks of the code that can lose a player's progress or coins: the cloud-save merge, the daily gift streak,
    /// the daily tasks and the achievement counters. Run from the editor (Maeda > Debug > Self Tests, or
    /// -executeMethod Maeda.EditorTools.Tests.CommandLine); the player's own saves are put back afterwards.
    /// </summary>
    public static class SelfTest
    {
        static StringBuilder _log;
        static int _pass, _fail;

        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) _pass++; else _fail++;
            _log.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}{(ok || detail == "" ? "" : "  -> " + detail)}");
        }

        static List<string> Keys()
        {
            CloudSave.RegisterAll();
            var k = new List<string>(CloudSave._keys.Keys) { "maeda.cloud.stamp", "maeda.life.serve", "maeda.life.combo", "maeda.life.tea", "maeda.life.cheese", "maeda.life.streak", "maeda.sound", "maeda.voice", "maeda.street", "maeda.battery", "maeda.cloud.enabled", "maeda.volume.music", "maeda.volume.voice", "maeda.volume.effects", "maeda.volume.street" };
            return k;
        }

        static void Wipe(List<string> keys) { foreach (var k in keys) PlayerPrefs.DeleteKey(k); }

        /// <summary>Runs every check; returns the report (first line: "N passed, M failed").</summary>
        public static string Run()
        {
            _log = new StringBuilder(); _pass = _fail = 0;
            var keys = Keys();
            var saved = new Dictionary<string, (bool has, int i, string s)>();
            foreach (var k in keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, 0), PlayerPrefs.GetString(k, ""));
            try
            {
                int left = 2;
                var first = Game.TakePortion(Fill.Fries, Item.Half(0), false, false, ref left);
                Check("one tap transfers one serving", first?.fills == Fill.Fries && left == 1);
                Check("duplicate filling keeps serving", Game.TakePortion(Fill.Fries, first, false, false, ref left) == null && left == 1);
                Check("fries need bread", Game.TakePortion(Fill.Fries, null, false, false, ref left) == null && left == 1);
                Check("last serving", Game.TakePortion(Fill.Fries, Item.Half(0), false, false, ref left) != null && left == 0);
                Check("empty pan", Game.TakePortion(Fill.Fries, Item.Half(0), false, false, ref left) == null && left == 0);
                left = 4;
                var eggs = Game.TakePortion(Fill.Egg, null, true, false, ref left);
                Check("standalone egg", eggs?.eggs == 1 && left == 3);
                var sandwich = Game.TakePortion(Fill.Egg, Item.Half(Fill.Foul), true, false, ref left);
                Check("ful with egg", sandwich?.fills == (Fill.Foul | Fill.Egg) && left == 2);
                Check("egg goes into empty bread, and ful after it", Game.CanAddFilling(Item.Half(0), Fill.Egg)
                    && Game.CanAddFilling(Item.Half(Fill.Egg), Fill.Foul) && Game.CanAddFilling(LevelDef.Code("eggsA"), Fill.Foul)
                    && !Game.CanAddFilling(Item.Half(Fill.Egg), Fill.Fries) && !Game.CanAddFilling(LevelDef.Code("foulT"), Fill.Egg));
                Check("egg sandwich comes plain or with tahini", LevelDef.Code("eggs").Same(Item.Half(Fill.Egg)) && LevelDef.Code("eggs").Price() == 9
                    && LevelDef.Code("eggsA").Price() == 11 && !LevelDef.Code("eggs").Dress(Topping.Shatta) && !LevelDef.Code("eggs").Dress(Topping.Tomato));
                Check("a pan empties into its big dish until the dish is full", Game.Collected(3, 0) == 3 && Game.Collected(4, 6) == 2 && Game.Collected(2, 8) == 0);
                int coinsBefore = Save.Coins, answers = 0; CoinStore.Provider = null;
                CoinStore.Buy(150, ok => { if (!ok) answers++; });
                Check("no coins without a shop", answers == 1 && Save.Coins == coinsBefore && !CoinStore.Ready);
                foreach (int pack in CoinStore.Packs) Check("coin pack price " + pack, Game.Load("Kit/w_pr_" + pack) != null);
                Check("do not stack eggs or serve falafel without bread", Game.TakePortion(Fill.Egg, eggs, true, true, ref left) == null
                    && Game.TakePortion(Fill.Taameya, null, true, true, ref left) == null && left == 2);
                Check("mixes and ful with egg need a matching order",
                    !Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Fries, false, false)
                    && Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Fries, true, false)
                    && !Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Egg, false, false)
                    && Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Egg, false, true)
                    && Game.CombinationRequested(Item.Half(0), Fill.Fries, false, false));
                Check("cannot mix falafel with fries", Game.TakePortion(Fill.Fries, Item.Half(Fill.Taameya), true, true, ref left) == null && left == 2);
                Check("cannot mix ful with falafel", !Game.CanAddFilling(Item.Half(Fill.Taameya), Fill.Foul));
                Check("finish mixed fillings before toppings", !Game.CanAddFilling(LevelDef.Code("foulA"), Fill.Fries)
                    && !Game.CanAddFilling(LevelDef.Code("friesH"), Fill.Foul));
                Check("ful and fries work in either order", Game.CanAddFilling(Item.Half(Fill.Fries), Fill.Foul)
                    && Game.TakePortion(Fill.Fries, Item.Half(Fill.Foul), true, true, ref left)?.fills == (Fill.Foul | Fill.Fries) && left == 1);
                CheckAds();
                CheckOrders();
                CheckCustomerCanvas();
                Check("guided charity and driver lessons target the second arrival",
                    Game.LessonTargetArrival(8) == 1 && Game.LessonTargetArrival(10) == 1
                    && Game.LessonTargetArrival(1) == 0 && Game.LessonTargetArrival(25) == 0);
                Check("active customer drawing is prioritised but overdue idle drawings catch up",
                    Game.PaintUrgency(10f, 10f, true) > Game.PaintUrgency(10f, 10f, false)
                    && Game.PaintUrgency(10f, 9.9f, false) > Game.PaintUrgency(10f, 10f, true));
                CheckSpecials();
                CheckOccasions();
                CheckModes();
                CheckJourney();
                CheckRecipes();
                Wipe(keys); CheckWeekly(); Weekly.TodayOverride = null;
                Wipe(keys); CheckAudioChannels();
                Check("street ambience seek stays inside short clips", Sound.StreetOffsetLimit(5f) < 5f
                    && Sound.StreetOffsetLimit(0f) == 0f && Sound.StreetOffsetLimit(90f) == 30f);
                Check("delayed voices stay with their shift", Game.VoiceStillRelevant(4, 4, true)
                    && !Game.VoiceStillRelevant(4, 5, true) && !Game.VoiceStillRelevant(4, 4, false));
                Wipe(keys); CheckCloudPreference();
                Wipe(keys); CheckUpgrades(); Upgrades.NowOverride = null;
                Wipe(keys); CheckUpgradeCloud(); Upgrades.NowOverride = null;
                Wipe(keys); CheckExpansion();
                Wipe(keys); CloudMerge();
                Wipe(keys); DailyGift();
                Wipe(keys); DailyTasks();
                Wipe(keys); Lifetime();
            }
            catch (Exception e) { Check("no exception", false, e.ToString()); }
            finally
            {
                Extras.TodayOverride = null;
                Weekly.TodayOverride = null;
                Upgrades.NowOverride = null;
                Wipe(keys);
                foreach (var kv in saved)
                {
                    if (!kv.Value.has) continue;
                    if (kv.Key == "maeda.cloud.stamp") PlayerPrefs.SetString(kv.Key, kv.Value.s);
                    else PlayerPrefs.SetInt(kv.Key, kv.Value.i);
                }
                PlayerPrefs.Save();
                Sound.RefreshSettings();
            }
            return $"{_pass} passed, {_fail} failed\n" + _log;
        }

        static void CheckAds()
        {
            var provider = Ads.Provider;
            try
            {
                Ads.Provider = null;
                bool rewarded = false, skipped = false;
                Check("rewarded ads hidden without a provider", !Ads.RewardedReady);
                Ads.ShowRewarded(Ads.DoubleCoins, () => rewarded = true, () => skipped = true);
                Check("missing ad cannot grant a reward", !rewarded && skipped);
            }
            finally { Ads.Provider = provider; }
        }

        static long _upgradeNow;

        static bool BuyAndWait(Upgrades.Def d)
        {
            if (!Upgrades.Buy(d)) return false;
            if (Upgrades.Pending(d)) { _upgradeNow += Upgrades.Remaining(d); Upgrades.CompleteAll(); }
            return true;
        }

        static void CheckUpgrades()
        {
            _upgradeNow = 1700000000;
            Upgrades.NowOverride = () => _upgradeNow;
            var kettle = Array.Find(Upgrades.All, d => d.key == "up_plates");
            Save.Coins = 1000;
            PlayerPrefs.SetInt("maeda.unlocked", 1);
            Check("web market allows upgrades from day one", Upgrades.Buy(kettle) && Save.Coins == 935 && Upgrades.Level("up_plates") == 1);
            PlayerPrefs.SetInt("maeda.up_plates", 0); Save.Coins = 1000;
            PlayerPrefs.SetInt("maeda.unlocked", LevelDef.Total);
            Check("kettle begins with one cup", Upgrades.TeaBatch == 1 && Mathf.Approximately(Upgrades.TeaTime, 3f));
            Check("first kettle upgrade boils faster", Upgrades.Buy(kettle) && Upgrades.TeaBatch == 1 && Upgrades.TeaTime < 3f && Save.Coins == 935);
            Check("second kettle upgrade begins a 90-second wait", Upgrades.Buy(kettle) && Upgrades.TeaBatch == 1
                && Upgrades.Pending(kettle) && Upgrades.Remaining(kettle) == 90 && Save.Coins == 775);
            _upgradeNow += 89;
            Check("unfinished upgrade cannot complete early", !Upgrades.Complete(kettle) && Upgrades.Remaining(kettle) == 1);
            _upgradeNow++;
            Check("finished upgrade completes after offline time", Upgrades.Complete(kettle) && Upgrades.TeaBatch == 2 && !Upgrades.Pending(kettle));
            Check("third kettle upgrade begins a five-minute wait", Upgrades.Buy(kettle) && Upgrades.Remaining(kettle) == 300 && Save.Coins == 455);
            // The page's ladder (src/economy.ts skipCost): 300 seconds left on a rank-2 upgrade is the top band,
            // 150, plus the 50 rank fee.
            Check("skip cost follows remaining time", Upgrades.SkipCost(kettle) == 200);
            _upgradeNow -= 100;
            Check("clock rewind keeps the full skip cost", Upgrades.SkipCost(kettle) == 200);
            _upgradeNow += 100;
            Save.Coins = 10;
            Check("skip cannot spend unavailable coins", !Upgrades.Buy(kettle) && Upgrades.Pending(kettle) && Save.Coins == 10);
            Save.Coins = 455;
            Check("coin skip completes the upgrade once", Upgrades.Buy(kettle) && !Upgrades.Pending(kettle)
                && Upgrades.TeaBatch == 2 && Mathf.Approximately(Upgrades.TeaTime, 1.5f) && Save.Coins == 255);
            Check("maxed kettle cannot charge again", !Upgrades.Buy(kettle) && Save.Coins == 255);
            Check("completed upgrade writes synced timer tombstones", PlayerPrefs.GetInt("maeda.up_plates.until", -1) == 0
                && PlayerPrefs.GetInt("maeda.up_plates.target", -1) == 0
                && CloudSave._keys.ContainsKey("maeda.up_plates.until") && CloudSave._keys.ContainsKey("maeda.up_plates.target"));
            PlayerPrefs.SetInt("maeda.up_plates", 99);
            Check("kettle capacity is bounded for older saves", Upgrades.TeaBatch == 2);
            Check("kettle is available before tea arrives", kettle.openAt == 1 && !LevelDef.Get(1).tea && LevelDef.Get(2).tea);
            Check("faster kettle upgrade description exists", Game.Load("Text/up_plates_desc_2") != null);
            var fries = Array.Find(Upgrades.All, d => d.key == "up_fpan");
            Save.Coins = 1000;
            Check("fries start at two portions", Upgrades.FriesBatch == 2 && Mathf.Approximately(Upgrades.FriesTime, 3.5f));
            Check("first fries upgrade adds a portion", Upgrades.Buy(fries) && Upgrades.FriesBatch == 3 && Save.Coins == 935);
            Check("second fries upgrade starts waiting", Upgrades.Buy(fries) && Upgrades.Pending(fries) && Save.Coins == 775);
            _upgradeNow += 90;
            Check("tapping an expired timer does not buy the next upgrade", Upgrades.Buy(fries)
                && Upgrades.FriesBatch == 4 && !Upgrades.Pending(fries) && Save.Coins == 775);
            Check("third fries upgrade cooks faster", BuyAndWait(fries) && Upgrades.FriesBatch == 4
                && Mathf.Approximately(Upgrades.FriesTime, 1.85f) && Save.Coins == 455);
            Check("maxed fries cannot charge again", !Upgrades.Buy(fries) && Save.Coins == 455);
            Check("four fries portions have artwork", Game.Load("Web/batch_friesr4") != null);
            for (int rank = 0; rank < fries.prices.Length; rank++)
                Check("fries upgrade description " + rank, Game.Load("Text/up_fpan_desc_" + rank) != null);
            var egg = Array.Find(Upgrades.All, d => d.key == "up_egg");
            Save.Coins = 1000;
            Check("eggs begin at two", Upgrades.BoilBatch == 2 && Mathf.Approximately(Upgrades.BoilTime, 4.2f));
            Check("egg upgrade gives three and is faster", Upgrades.Buy(egg) && Upgrades.BoilBatch == 3 && Mathf.Approximately(Upgrades.BoilTime, 3.9f));
            Check("second egg upgrade gives four", BuyAndWait(egg) && Upgrades.BoilBatch == 4 && Mathf.Approximately(Upgrades.BoilTime, 3.6f));
            Check("final egg upgrade boils faster", BuyAndWait(egg) && Upgrades.BoilBatch == 4 && Mathf.Approximately(Upgrades.BoilTime, 2.5f) && Save.Coins == 455);
            var falafel = Array.Find(Upgrades.All, d => d.key == "up_falafel");
            Save.Coins = 1000;
            Check("falafel begins at two portions", Upgrades.TaameyaHold == 2 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 4.2f));
            Check("falafel upgrade gives three and is faster", Upgrades.Buy(falafel) && Upgrades.TaameyaHold == 3 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 3.9f));
            Check("second falafel upgrade gives four", BuyAndWait(falafel) && Upgrades.TaameyaHold == 4 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 3.6f));
            Check("final falafel upgrade cooks faster", BuyAndWait(falafel) && Upgrades.TaameyaHold == 4 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 2.5f) && Save.Coins == 455);
            Check("four falafel portions have cooking and ready artwork", Game.Load("Web/batch_falafelc4") != null
                && Game.Load("Web/batch_falafelr4") != null);
            foreach (var key in new[] { "up_egg", "up_falafel" })
            {
                Check("upgrade title " + key, Game.Load("Text/" + key + "_title") != null);
                for (int rank = 0; rank < 3; rank++) Check("upgrade description " + key + " " + rank, Game.Load("Text/" + key + "_desc_" + rank) != null);
            }
            PlayerPrefs.SetInt("maeda.up_egg", 0);
            PlayerPrefs.SetInt("maeda.up_boil", 1);
            Save.Coins = 200;
            Check("migrated egg pot buys only the next web upgrade", Upgrades.BoilBatch == 3 && Upgrades.Buy(egg)
                && Upgrades.Pending(egg) && Save.Coins == 40);
            _upgradeNow += 90;
            Check("migrated egg pot completes its next upgrade", Upgrades.Complete(egg) && Upgrades.BoilBatch == 4);
            PlayerPrefs.SetInt("maeda.up_egg", 0);
            PlayerPrefs.SetInt("maeda.up_eggplate", 1);
            Check("legacy egg capacity is preserved", Upgrades.BoilBatch == 4);
            PlayerPrefs.SetInt("maeda.up_boil.target", 2);
            Check("paid legacy egg timer keeps its speed", Upgrades.BoilBatch == 4 && Mathf.Approximately(Upgrades.BoilTime, 2.5f));
            PlayerPrefs.SetInt("maeda.up_falafel", 0);
            PlayerPrefs.SetInt("maeda.up_tplate", 2);
            Check("legacy falafel portions are preserved", Upgrades.TaameyaHold == 4);
            PlayerPrefs.SetInt("maeda.up_tpan.target", 2);
            Check("paid legacy fast pan remains as fast", Upgrades.TaameyaHold == 4 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 2.1f));
            foreach (string legacy in new[] { "up_boil", "up_eggplate", "up_tpan", "up_tplate" })
            {
                PlayerPrefs.DeleteKey("maeda." + legacy);
                PlayerPrefs.DeleteKey("maeda." + legacy + ".target");
                PlayerPrefs.DeleteKey("maeda." + legacy + ".until");
            }
            var foul = Array.Find(Upgrades.All, d => d.key == "up_foul");
            Save.Coins = 1000;
            Check("foul starts at five portions", Upgrades.FoulCapacity == 5 && Mathf.Approximately(Upgrades.FoulRefillTime, 2.5f));
            Check("foul pot holds six", Upgrades.Buy(foul) && Upgrades.FoulCapacity == 6);
            Check("foul pot holds seven", BuyAndWait(foul) && Upgrades.FoulCapacity == 7);
            Check("foul pot refills faster", BuyAndWait(foul) && Mathf.Approximately(Upgrades.FoulRefillTime, 1.4f));
            var greens = Array.Find(Upgrades.All, d => d.key == "up_greens");
            Save.Coins = 0;
            Check("unaffordable upgrade does not start a timer", !Upgrades.Buy(greens)
                && !Upgrades.Pending(greens) && Upgrades.GreensCapacity == 3 && Save.Coins == 0);
            Save.Coins = 1000;
            Check("vegetables start at three portions", Upgrades.GreensCapacity == 3 && Mathf.Approximately(Upgrades.GreensRefillTime, 2f));
            Check("vegetable trays hold four", Upgrades.Buy(greens) && Upgrades.GreensCapacity == 4);
            Check("vegetable trays hold five", BuyAndWait(greens) && Upgrades.GreensCapacity == 5);
            Check("vegetable trays refill faster", BuyAndWait(greens) && Mathf.Approximately(Upgrades.GreensRefillTime, 1f));
            PlayerPrefs.SetInt("maeda.up_falafel", 0);
            Save.Coins = 500;
            Check("falafel speed first upgrade", Upgrades.Buy(falafel) && Save.Coins == 435);
            Check("falafel speed timer starts", Upgrades.Buy(falafel) && Upgrades.Pending(falafel) && Save.Coins == 275);
            _upgradeNow += 75;
            Check("last fifteen seconds can be skipped for free", Upgrades.SkipCost(falafel) == 0
                && Upgrades.Buy(falafel) && !Upgrades.Pending(falafel) && Save.Coins == 275);
            Check("upgrade timer labels exist", Game.Load("Text/upgrade_building") != null
                && Game.Load("Text/upgrade_skip") != null
                && Game.Load("Text/upgrade_skip_title") != null
                && Game.Load("Text/upgrade_skip_note") != null
                && Game.Load("Text/btn_upgrade_skip") != null
                && Game.Load("Text/btn_upgrade_wait") != null);
            foreach (var key in new[] { "up_foul", "up_greens" })
            {
                Check("stock upgrade title " + key, Game.Load("Text/" + key + "_title") != null);
                for (int rank = 0; rank < 3; rank++)
                    Check("stock upgrade description " + key + " " + rank, Game.Load("Text/" + key + "_desc_" + rank) != null);
            }
            foreach (var def in Upgrades.All)
                Check("web shop offers upgrade from day one " + def.key, def.openAt == 1);
            foreach (var part in new[] { "frame", "title", "close", "tabs-0", "tabs-1", "button-green", "button-orange", "button-locked", "max-label", "footer-instant", "footer-speed", "footer-max" })
                Check("web shop art " + part, Game.Load("Web/shop-" + part) != null);
            foreach (var gear in new[] { "fries", "tea", "foul", "egg", "falafel", "greens" })
            {
                Check("web shop equipment " + gear, Game.Load("Web/shop-item-" + gear) != null);
                for (int rank = 0; rank < 4; rank++)
                    Check("web shop description " + gear + " " + rank, Game.Load("Web/shop-desc-" + gear + "-" + rank) != null);
            }
            Check("web shop insufficient-coins hint", Game.Load("Text/shop_need_coins") != null);
            foreach (var name in new[] { "locked-base", "open-base", "button-open", "button-shrink" })
                Check("web expansion art " + name, Game.Load("Web/expansion-" + name) != null);
            for (int left = 1; left <= 24; left++)
                Check("web expansion remaining stars " + left, Game.Load("Web/expansion-left-" + left) != null);
            Check("web skip background", Game.Load("Web/skip-base") != null);
            foreach (var gear in new[] { "fries", "tea", "foul", "egg", "falafel", "greens" })
                Check("web skip label " + gear, Game.Load("Web/skip-label-" + gear) != null);
            for (int cost = 0; cost <= 29; cost++)
                Check("web skip price " + cost, Game.Load("Web/skip-row-" + cost) != null);
            Check("skip controls never overlap at free, single-digit or double-digit prices",
                Game.SkipButtonSplit(0) > 393.3f && Game.SkipButtonSplit(0) < 409.3f
                && Game.SkipButtonSplit(8) > 382f && Game.SkipButtonSplit(8) < 397.3f
                && Game.SkipButtonSplit(29) > 379.3f && Game.SkipButtonSplit(29) < 392f
                && Game.SkipButtonSplit(39) > 399f && Game.SkipButtonSplit(39) < 414f);
            Check("skip never charges more than the displayed quote", Game.SkipQuoteValid(8, 8)
                && Game.SkipQuoteValid(8, 7) && !Game.SkipQuoteValid(8, 9));
        }

        static void CheckSpecials()
        {
            Check("no featured dish before day 25", Specials.AtDay(24) == null);
            int[] firstDays = { 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 };
            for (int i = 0; i < Specials.Keys.Length; i++)
            {
                string key = Specials.Keys[i];
                var dish = Item.Featured(key);
                Check("featured schedule " + key, Specials.AtDay(firstDays[i]) == key);
                Check("featured food art " + key, Game.Load(dish.OrderSprite()) != null);
                Check("featured label art " + key, Game.Load("Text/special_" + key) != null);
                Check("featured recipe tip " + key, Game.Load("Text/intro_special_" + key) != null);
                Check("featured copies match " + key, dish.Same(dish.Clone()));
                Check("featured first order " + key, LevelDef.Get(firstDays[i]).RandomOrder()[0].Same(dish));
            }
            Check("aubergine needs open bread", Specials.Accepts("aubergine", Item.Half(0))
                && !Specials.Accepts("aubergine", Item.Half(Fill.Foul)));
            Check("pickles need an empty plate", Specials.Accepts("pickles", null)
                && !Specials.Accepts("pickles", Item.Half(0)));
            Check("shakshuka needs one egg", Specials.Accepts("shakshuka", Item.MakeDish(DishKind.Eggs, 1))
                && !Specials.Accepts("shakshuka", Item.MakeDish(DishKind.Eggs, 2)));
            Check("oil beans need plain ful", Specials.Accepts("oilbeans", Item.MakeDish(DishKind.Foul))
                && !Specials.Accepts("oilbeans", Item.MakeDish(DishKind.Foul, 0, Topping.Shatta)));
            Check("stuffed falafel needs a plain falafel sandwich", Specials.Accepts("stuffed", Item.Half(Fill.Taameya))
                && !Specials.Accepts("stuffed", Item.Half(Fill.Foul)));
            Check("featured drinks use the kettle", Specials.Base("mint") == "tea" && Specials.Base("sahlab") == "tea");
        }

        static void CheckUpgradeCloud()
        {
            _upgradeNow = 1700000000;
            Upgrades.NowOverride = () => _upgradeNow;
            PlayerPrefs.SetInt("maeda.unlocked", LevelDef.Total);
            Save.Coins = 500;
            var pot = Array.Find(Upgrades.All, d => d.key == "up_foul");
            Check("cloud timer setup", Upgrades.Buy(pot) && Upgrades.Buy(pot) && Upgrades.Pending(pot));
            string pending = CloudSave.Pack();
            PlayerPrefs.SetInt("maeda.up_foul", 0);
            PlayerPrefs.SetInt("maeda.up_foul.until", 0);
            PlayerPrefs.SetInt("maeda.up_foul.target", 0);
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(pending);
            Check("cloud restores a pending upgrade", Upgrades.Level("up_foul") == 1 && Upgrades.Pending(pot)
                && Upgrades.Remaining(pot) == 90 && Save.Coins == 275);
            _upgradeNow += 90;
            Check("cloud-restored timer finishes", Upgrades.Complete(pot) && Upgrades.Level("up_foul") == 2);
            string finished = CloudSave.Pack();
            PlayerPrefs.SetInt("maeda.up_foul.target", 2);
            PlayerPrefs.SetInt("maeda.up_foul.until", int.MaxValue);
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(finished);
            Check("cloud completion clears stale pending state", !Upgrades.Pending(pot)
                && PlayerPrefs.GetInt("maeda.up_foul.target", -1) == 0 && PlayerPrefs.GetInt("maeda.up_foul.until", -1) == 0);
            PlayerPrefs.SetInt("maeda.up_boil", 1);
            PlayerPrefs.SetInt("maeda.up_boil.target", 2);
            PlayerPrefs.SetInt("maeda.up_tpan", 2);
            CloudSave.Touch();
            string legacy = CloudSave.Pack();
            PlayerPrefs.DeleteKey("maeda.up_boil");
            PlayerPrefs.DeleteKey("maeda.up_boil.target");
            PlayerPrefs.DeleteKey("maeda.up_tpan");
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(legacy);
            Check("cloud preserves paid legacy egg and falafel benefits", Upgrades.BoilBatch == 4
                && Mathf.Approximately(Upgrades.BoilTime, 2.5f) && Upgrades.TaameyaHold == 4
                && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 2.1f));
        }

        static void CheckCloudPreference()
        {
            PlayerPrefs.DeleteKey("maeda.cloud.enabled"); PlayerPrefs.DeleteKey("maeda.cloud.stamp");
            CloudSave.InitialisePreference();
            Check("new installs start with cloud sync off", !CloudSave.Enabled && PlayerPrefs.HasKey("maeda.cloud.enabled"));
            PlayerPrefs.DeleteKey("maeda.cloud.enabled"); PlayerPrefs.SetString("maeda.cloud.stamp", "123");
            CloudSave.InitialisePreference();
            Check("existing cloud users retain sync", CloudSave.Enabled);
            PlayerPrefs.SetInt("maeda.cloud.enabled", 0);
            CloudSave.InitialisePreference();
            Check("explicit cloud preference is preserved", !CloudSave.Enabled);
            foreach (string key in new[] { "btn_cloud_settings", "tog_cloud_on", "tog_cloud_off", "title_cloud", "cloud_note" })
                Check("cloud settings artwork " + key, Game.Load("Text/" + key) != null);
        }

        static void CheckAudioChannels()
        {
            Check("footsteps share the web cadence", Sound.FootstepDue(-1f, 0f)
                && !Sound.FootstepDue(0f, .4f) && Sound.FootstepDue(0f, .41f));
            var voiceOwner = new object(); var anotherCustomer = new object();
            Check("only the speaking customer can interrupt their own line",
                Sound.VoiceOwnedBy(voiceOwner, voiceOwner, true) && !Sound.VoiceOwnedBy(voiceOwner, anotherCustomer, true)
                && !Sound.VoiceOwnedBy(null, voiceOwner, true) && !Sound.VoiceOwnedBy(voiceOwner, voiceOwner, false));
            Check("customer interruptions fade smoothly", Mathf.Approximately(Sound.VoiceFadeGain(0f), 1f)
                && Sound.VoiceFadeGain(.04f) > 0f && Sound.VoiceFadeGain(.04f) < 1f
                && Mathf.Approximately(Sound.VoiceFadeGain(.085f), 0f));
            Check("approved web music alternates between shifts", Sound.NextTheme(0) == 1
                && Sound.NextTheme(1) == 2 && Sound.NextTheme(2) == 1);
            Check("Cairo ambience alternates between shifts", Sound.NextStreet(0) == 1 && Sound.NextStreet(1) == 0);
            foreach (string name in new[] { "khan", "garden" })
            {
                var ambience = Resources.Load<AudioClip>("Audio/Ambience/" + name);
                Check("Cairo street ambience " + name, ambience != null && ambience.length > 20f);
            }
            foreach (string name in new[] { "bayati1", "bayati2" })
            {
                var track = Resources.Load<AudioClip>("Audio/Music/" + name);
                Check("approved music track " + name, track != null && track.length > 60f);
            }
            Check("one frying loop ducks under speech and stops on pause",
                Mathf.Approximately(Game.FryLoopLevel(true, true, true, false), .22f)
                && Mathf.Approximately(Game.FryLoopLevel(true, false, true, true), .065f)
                && Game.FryLoopLevel(false, true, true, false) == 0f
                && Game.FryLoopLevel(true, false, false, false) == 0f);
            Check("burn warning ticks once at four seconds remaining",
                Game.CrossesBurnWarning(16.9f, 17.1f, 21f) && !Game.CrossesBurnWarning(17.1f, 17.2f, 21f)
                && !Game.CrossesBurnWarning(20.9f, 21f, 21f));
            foreach (string name in new[] { "step0", "step1", "step2", "scoop", "serve", "place", "burnt", "button", "coin",
                "ready", "lose", "win", "unlock", "trash", "wrong", "tick", "cut", "combo_3", "fry_loop", "boil", "kettle", "oil",
                "breadSnap", "leaf", "slice", "squeeze", "crisp", "pour", "glass" })
            {
                var clip = Resources.Load<AudioClip>("Audio/Sfx/" + name);
                Check("imported web sound " + name, clip != null && clip.length > 0f);
            }
            Check("battery mode caps animation rate", FrameRate.TargetFor(true, false, 120f, true) == 30
                && FrameRate.TargetFor(true, false, 120f, false) == 120 && FrameRate.TargetFor(true, true, 120f, false) == 60);
            PlayerPrefs.SetInt("maeda.battery", 1);
            Check("battery preference is stored", FrameRate.Battery);
            Check("volume slider maps and clamps touch positions", Game.VolumeAt(0f, 20f, 100f) == 0
                && Game.VolumeAt(70f, 20f, 100f) == 50 && Game.VolumeAt(200f, 20f, 100f) == 100);
            Check("web sliders run right-to-left", Game.SliderValueAt(20f, 20f, 100f, true) == 100
                && Game.SliderValueAt(120f, 20f, 100f, true) == 0 && Game.SliderValueAt(70f, 20f, 100f, true) == 50
                && Game.SliderValueAt(70f, 20f, 0f, true) == 0);
            Check("slider fill stays inside its track", Mathf.Approximately(Game.SliderFillStart(20f, 100f, 100, true), 20f)
                && Mathf.Approximately(Game.SliderFillStart(20f, 100f, 50, true), 70f)
                && Mathf.Approximately(Game.SliderFillStart(20f, 100f, 0, true), 120f)
                && Mathf.Approximately(Game.SliderFillStart(20f, 100f, 50, false), 20f));
            foreach (var part in new[] { "home-base", "home-labels", "home-actions", "pause-base", "pause-labels", "pause-actions", "switch-on", "switch-off" })
                Check("web settings art " + part, Game.Load("Web/settings-" + part) != null);
            Check("audio channels start at full volume", Sound.Volume(Sound.Channel.Music) == 100 && Sound.Volume(Sound.Channel.Voice) == 100);
            Sound.SetVolume(Sound.Channel.Voice, 42, false);
            Sound.SetVolume(Sound.Channel.Street, 120, false);
            Sound.SetVolume(Sound.Channel.Effects, -10, false);
            Check("audio volumes are independent and bounded", Sound.Volume(Sound.Channel.Voice) == 42
                && Sound.Volume(Sound.Channel.Street) == 100 && Sound.Volume(Sound.Channel.Effects) == 0
                && Sound.Volume(Sound.Channel.Music) == 100);
            foreach (string key in new[] { "btn_volume", "title_volume", "volume_music", "volume_voice", "volume_effects", "volume_street" })
                Check("volume control artwork " + key, Game.Load("Text/" + key) != null);
            PlayerPrefs.SetInt("maeda.sound", 0);
            PlayerPrefs.DeleteKey("maeda.voice"); PlayerPrefs.DeleteKey("maeda.street");
            Check("legacy mute applies to all audio channels", !Sound.SoundOn && !Sound.VoiceOn && !Sound.StreetOn);
            Sound.SoundOn = true;
            Check("changing effects preserves migrated voice and street mute", Sound.SoundOn && !Sound.VoiceOn && !Sound.StreetOn);
            Sound.VoiceOn = true;
            Sound.SoundOn = false;
            Check("voice remains independent of effects", !Sound.SoundOn && Sound.VoiceOn && !Sound.StreetOn);
            Sound.StreetOn = true;
            Check("street ambience remains independent", !Sound.SoundOn && Sound.VoiceOn && Sound.StreetOn);
            foreach (string key in new[] { "tog_voice_on", "tog_voice_off", "tog_street_on", "tog_street_off", "tog_battery_on", "tog_battery_off", "btn_more_audio", "title_audio" })
                Check("audio settings artwork " + key, Game.Load("Text/" + key) != null);
        }

        static void CheckWeekly()
        {
            Weekly.TodayOverride = new DateTime(2025, 1, 4); // Saturday: first week in the web game's rotation.
            Check("street weather follows web day and season rules", StreetWeather.Kind(1, 2) == "clear"
                && StreetWeather.Kind(8, 0) == "rain" && StreetWeather.Kind(11, 2) == "rain"
                && StreetWeather.Kind(5, 0) == "mist" && StreetWeather.Kind(6, 0) == "breeze"
                && StreetWeather.Kind(4, 2) == "spring" && StreetWeather.Kind(4, 6) == "summer"
                && StreetWeather.Kind(7, 0) == "clear");
            foreach (string key in new[] { "rain-0", "rain-1", "rain-2", "haze-mist", "haze-summer", "leaf-spring", "leaf-gold", "leaf-green", "ripple" })
                Check("street weather artwork " + key, Game.Load("Web/weather-" + key) != null);
            Check("weekly rotation begins on Saturday", Weekly.Week == 0 && Weekly.Challenge == 0 && Weekly.Progress == 0);
            Check("weekly progress accumulates", !Weekly.Record(34) && Weekly.Progress == 34 && !Weekly.Prize(0));
            Check("weekly goal awards its own finish", Weekly.Record(1) && Weekly.Progress == 35 && Weekly.Prize(0)
                && Weekly.CanWear(5) && Weekly.Wear(5) && Weekly.Finish == 5 && !Weekly.Record(1));
            Check("finish cannot be selected before its prize", !Weekly.CanWear(6) && !Weekly.Wear(6));
            Weekly.TodayOverride = new DateTime(2025, 1, 11);
            Check("next Saturday advances and resets progress", Weekly.Week == 1 && Weekly.Challenge == 1 && Weekly.Progress == 0 && Weekly.Prize(0));
            Check("weekly fast-service goal", Weekly.Record(15) && Weekly.Prize(1));
            Weekly.TodayOverride = new DateTime(2025, 1, 18);
            Check("weekly clean-shift metric", Weekly.Metric(2, 10, 4, true, 0, 3, PlayVariant.Story) == 1
                && Weekly.Metric(2, 10, 4, true, 1, 3, PlayVariant.Story) == 0
                && Weekly.Metric(2, 10, 4, true, 0, 3, PlayVariant.Endless) == 0);
            Check("weekly star metric excludes endless", Weekly.Metric(3, 8, 3, true, 0, 3, PlayVariant.Story) == 3
                && Weekly.Metric(3, 8, 3, true, 0, 3, PlayVariant.Rush) == 0);
            Check("weekly cloud tracks each prize independently", CloudSave._keys.TryGetValue("maeda.weekly.prize.0", out var rule)
                && rule == CloudSave.Rule.Max && CloudSave._keys.ContainsKey("maeda.weekly.prize.1"));
            string progress = CloudSave.Pack();
            PlayerPrefs.DeleteKey("maeda.weekly.prize.0"); PlayerPrefs.DeleteKey("maeda.weekly.prize.1");
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(progress);
            Check("weekly cloud restores both prizes", Weekly.Prize(0) && Weekly.Prize(1));
            for (int finish = 1; finish <= 8; finish++)
                Check("web cart finish art " + finish, Game.Load("Web/cart-finish-" + finish) != null
                    && Game.Load("Web/cart-fringe-" + finish) != null);
            Check("web cart finish lamps", Game.Load("Web/cart-finish-lamp") != null);
            foreach (string label in new[] { "title_weekly", "btn_weekly", "btn_finish_preview", "btn_finish_apply", "weekly_prize_earned" })
                Check("weekly UI art " + label, Game.Load("Text/" + label) != null);
        }

        static void CheckJourney()
        {
            Check("journey day boundaries", Game.JourneyDay(0, 0) == 1 && Game.JourneyDay(6, 7) == 56
                && Game.JourneyDay(1, 0) == 9);
            Check("journey district progress", Game.JourneyState(0, 1) == "current"
                && Game.JourneyState(0, 9) == "past" && Game.JourneyState(1, 8) == "future"
                && Game.JourneyState(1, 9) == "current");
            Check("journey locked days", Game.JourneyDayOpen(1, 0, 9) && !Game.JourneyDayOpen(1, 1, 9));
            foreach (string name in new[] { "frame", "close", "back", "path-overview", "path-days", "day-green", "day-blue", "day-locked" })
                Check("journey art " + name, Game.Load("Web/journey-" + name) != null);
            for (int i = 0; i < 7; i++)
            {
                Check("journey district art " + i, Game.Load("Web/journey-route-" + i) != null
                    && Game.Load("Web/journey-title-" + (i + 1)) != null);
                foreach (string state in new[] { "future", "current", "past" })
                    Check("journey stop " + i + " " + state, Game.Load("Web/journey-stop-" + i + "-" + state) != null);
            }
            Check("journey overview title", Game.Load("Web/journey-title-0") != null);
            Check("journey locked-day hint", Game.Load("Text/journey_locked_note") != null);
        }

        static void CheckExpansion()
        {
            Check("cart expansion starts locked", !Save.CanExpand && !Save.Expanded && !Save.SetExpanded(true));
            for (int day = 1; day <= 8; day++) PlayerPrefs.SetInt("maeda.stars." + day, 3);
            Check("24 stars unlock cart expansion", Save.TotalStars == 24 && Save.CanExpand);
            Check("cart expansion can be enabled", Save.SetExpanded(true) && Save.Expanded);
            string expanded = CloudSave.Pack();
            Check("cart expansion can be switched off", Save.SetExpanded(false) && !Save.Expanded);
            Check("cart expansion selection syncs", CloudSave._keys.ContainsKey("maeda.expanded"));
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(expanded);
            Check("cloud restores cart expansion", Save.Expanded);
            var reserve = new ReserveKettle();
            int cups = 0;
            Check("empty reserve does not create tea", !reserve.Transfer(ref cups, 0f, 2) && cups == 0);
            Check("reserve starts boiling once", reserve.Start(3f) && !reserve.Start(3f));
            Check("reserve cannot finish early", !reserve.Tick(2f) && !reserve.Full);
            Check("reserve finishes boiling", reserve.Tick(1f) && reserve.Full);
            cups = 1;
            Check("reserve waits while main kettle has tea", !reserve.Transfer(ref cups, 0f, 4) && cups == 1 && reserve.Full);
            cups = 0;
            Check("reserve waits while main kettle boils", !reserve.Transfer(ref cups, 1f, 4) && cups == 0 && reserve.Full);
            Check("reserve refills main kettle once", reserve.Transfer(ref cups, 0f, 4) && cups == 4 && !reserve.Full
                && !reserve.Transfer(ref cups, 0f, 4));
            foreach (var key in new[] { "btn_expand_menu", "title_expansion", "expansion_note", "expansion_locked",
                "btn_expand_cart", "btn_shrink_cart", "reserve_empty", "reserve_boiling", "reserve_full" })
                Check("cart expansion art " + key, Game.Load("Text/" + key) != null);
        }

        static void CheckOccasions()
        {
            Check("first charity visitor", LevelDef.Get(8).VisitorAt(1) == Visitor.Gift);
            Check("first driver visitor", LevelDef.Get(10).VisitorAt(1) == Visitor.Driver);
            Check("endless keeps ordinary charity visitor", LevelDef.ForVariant(8, PlayVariant.Endless).VisitorAt(1) == Visitor.Gift);
            Check("endless keeps ordinary driver", LevelDef.ForVariant(10, PlayVariant.Endless).VisitorAt(1) == Visitor.Driver);
            Check("timed rush has no visitor", LevelDef.ForVariant(8, PlayVariant.Rush).VisitorAt(1) == Visitor.None);
            Check("late opening days match web visitor availability", !LevelDef.MayHaveRandomVisitor(22)
                && LevelDef.MayHaveRandomVisitor(23) && LevelDef.MayHaveRandomVisitor(24));
            var endlessFestival = LevelDef.ForVariant(32, PlayVariant.Endless);
            Check("endless removes festival repeats", endlessFestival.occasion == Occasion.None && endlessFestival.VisitorAt(3) == Visitor.None);
            foreach (int day in new[] { 32, 48 })
            {
                var level = LevelDef.Get(day);
                Check("charity day visitors " + day, level.VisitorAt(1) == Visitor.Gift
                    && level.VisitorAt(3) == Visitor.Gift && level.VisitorAt(8) == Visitor.Gift
                    && level.VisitorAt(2) == Visitor.None);
            }
            Check("morning rush shortens return gap", Mathf.Approximately(LevelDef.Get(26).ReturnGap(0), .6f));
            Check("bus crowd eases after eight meals", Mathf.Approximately(LevelDef.Get(30).ReturnGap(7), .25f)
                && Mathf.Approximately(LevelDef.Get(30).ReturnGap(8), 2.3f));
            Check("ramadan and workshop days", LevelDef.Get(40).occasion == Occasion.Ramadan
                && LevelDef.Get(44).occasion == Occasion.Workshop && LevelDef.Get(56).occasion == Occasion.Ramadan);
            foreach (var name in new[] { "morningrush", "bus", "charity", "ramadan", "workshop" })
                Check("occasion introduction " + name, Game.Load("Text/occasion_" + name) != null);
            foreach (var name in new[] { "day_prefix_4", "day_prefix_5", "day_prefix_6", "day_prefix_7",
                "map_note_shubra", "map_note_downtown", "map_note_imbaba", "map_note_alexandria" })
                Check("later neighbourhood label " + name, Game.Load("Text/" + name) != null);
        }

        static void CheckModes()
        {
            Check("endless ends after three missed customers", !GameModes.Finished(PlayVariant.Endless, 2, 0)
                && GameModes.Finished(PlayVariant.Endless, 3, 0));
            Check("rush ends at the minute", !GameModes.Finished(PlayVariant.Rush, 100, .1f)
                && GameModes.Finished(PlayVariant.Rush, 0, 0));
            Check("rush has three waves", GameModes.Wave(0) == 1 && GameModes.Wave(20) == 2 && GameModes.Wave(40) == 3);
            Check("rush arrivals speed up", GameModes.RushGap(0) > GameModes.RushGap(20)
                && GameModes.RushGap(20) > GameModes.RushGap(40));
            Check("endless star thresholds", GameModes.Stars(PlayVariant.Endless, 4) == 0
                && GameModes.Stars(PlayVariant.Endless, 5) == 1 && GameModes.Stars(PlayVariant.Endless, 10) == 2
                && GameModes.Stars(PlayVariant.Endless, 20) == 3);
            Check("rush star thresholds", GameModes.Stars(PlayVariant.Rush, 4) == 0
                && GameModes.Stars(PlayVariant.Rush, 5) == 1 && GameModes.Stars(PlayVariant.Rush, 8) == 2
                && GameModes.Stars(PlayVariant.Rush, 12) == 3);
            PlayerPrefs.SetInt("maeda.best.endless", 4);
            Save.RecordBest(PlayVariant.Endless, 3);
            Check("best score never decreases", Save.Best(PlayVariant.Endless) == 4);
            Save.RecordBest(PlayVariant.Endless, 6);
            Check("best score is saved and synced", Save.Best(PlayVariant.Endless) == 6
                && CloudSave._keys.ContainsKey("maeda.best.endless") && CloudSave._keys.ContainsKey("maeda.best.rush"));
            foreach (var key in new[] { "btn_modes", "btn_endless", "btn_rush", "title_modes", "title_endless", "title_rush",
                "hud_endless", "hud_rush", "intro_endless", "intro_rush", "mode_served", "mode_best" })
                Check("challenge mode art " + key, Game.Load("Text/" + key) != null);
        }

        static void CheckRecipes()
        {
            Check("friendship milestones match web visits", Friends.Rank(0) == 0 && Friends.Rank(1) == 1
                && Friends.Rank(3) == 2 && Friends.Rank(7) == 3 && !Friends.StoryOpen(2, 1) && Friends.StoryOpen(3, 1));
            PlayerPrefs.SetInt("maeda.friend.0", 0);
            Friends.RecordVisit(0); Friends.RecordVisit(0);
            Check("customer visits persist and sync", Friends.Visits(0) == 2
                && CloudSave._keys.TryGetValue("maeda.friend.0", out var friendRule) && friendRule == CloudSave.Rule.Max);
            for (int id = 0; id < Friends.Count; id++)
            {
                Check("customer journal art " + id, Game.Load("Text/friend_name_" + id) != null
                    && Game.Load("Text/friend_bio_" + id) != null);
                for (int story = 0; story < 3; story++)
                    Check("customer story art " + id + ":" + story, Game.Load("Text/friend_story_" + id + "_" + story) != null);
            }
            Check("recipe book opens with ful and fries", string.Join(",", Recipes.Book(1)) == "foul,fries");
            Check("recipe book unlocks tea and tomato", string.Join(",", Recipes.Book(3)) == "foul,fries,tea,foulT");
            Check("recipe book adds each specialty once", Recipes.Book(56).Count == 27 && Recipes.Book(56).Contains("special:sahlab"));
            Check("mastery thresholds", Recipes.Rank(4) == 0 && Recipes.Rank(5) == 1 && Recipes.Rank(20) == 2 && Recipes.Rank(50) == 3 && Recipes.Target(5) == 20);
            Check("mastery shows the real count after the final rank", Recipes.Progress(4) == "4/5"
                && Recipes.Progress(20) == "20/50" && Recipes.Progress(73) == "73");
            Check("dressed recipe shares base mastery", Recipes.BaseKey(LevelDef.Code("falafelAH")) == "falafel");
            PlayerPrefs.SetInt("maeda.mastery.falafel", 0);
            Recipes.Record(LevelDef.Code("falafelAH"));
            Recipes.Record(LevelDef.Code("falafel"));
            Check("dressed and plain dishes build the same mastery", Recipes.Count("falafel") == 2);
            Check("mastery progress is included in cloud saves", CloudSave._keys.TryGetValue("maeda.mastery.falafel", out var masteryRule) && masteryRule == CloudSave.Rule.Max);
            foreach (string code in Recipes.Book(56))
            {
                var item = Recipes.BookItem(code);
                Check("book art " + code, Game.Load("Kit/w_nm_" + Recipes.BaseKey(item)) != null
                    && Game.Load(item.OrderSprite()) != null);
            }
            foreach (string key in new[] { "btn_book", "btn_book_prev", "btn_book_next", "btn_book_close", "title_book", "mastery_0", "mastery_1", "mastery_2", "mastery_3" })
                Check("book interface " + key, Game.Load("Text/" + key) != null);
            Check("upgrades extend the web burn window", Mathf.Approximately(Upgrades.BurnTime(1, 0), 15f)
                && Mathf.Approximately(Upgrades.BurnTime(9, 1), 31f) && Mathf.Approximately(Upgrades.BurnTime(9, 3), 41f));
            Extras.TodayOverride = 0; // 2026-01-01 was Thursday, so the goal is two fast orders.
            PlayerPrefs.DeleteKey("maeda.daily.fast");
            Check("fast daily goal matches the weekday", Extras.FastGoal == 2 && !Extras.ClaimFastDaily(1));
            Check("fast daily reward is once per day", Extras.ClaimFastDaily(2) && !Extras.ClaimFastDaily(2));
            Extras.TodayOverride = 1;
            Check("fast daily resets the next day", Extras.FastGoal == 3 && Extras.ClaimFastDaily(3));
            Check("fast daily reward survives cloud sync", CloudSave._keys.ContainsKey("maeda.daily.fast")
                && Game.Load("Text/fast_daily_bonus") != null);
            Extras.TodayOverride = null;
            Check("receipt tips match web patience rules", ShiftEconomy.Tip(1f, false) == 5
                && ShiftEconomy.Tip(.5f, true) == 6 && ShiftEconomy.Tip(0f, false) == 0);
            foreach (string key in new[] { "btn_receipt", "title_receipt", "receipt_top", "receipt_empty", "receipt_none", "latin_dot",
                "receipt_row_0", "receipt_row_1", "receipt_row_2", "receipt_row_3", "receipt_row_4", "receipt_row_5" })
                Check("shift receipt artwork " + key, Game.Load("Text/" + key) != null);
            Check("web food prices", LevelDef.Code("foul").Price() == 9 && LevelDef.Code("mix").Price() == 14
                && LevelDef.Code("falafelAH").Price() == 13 && Item.Teas(1).Price() == 4 && Item.Featured("mint").Price() == 9);
            Check("failure advice follows the web priority", Game.FailureTip(true, Fill.Fries, 1, 0, true) == "gift"
                && Game.FailureTip(false, Fill.Fries, 1, 0, true) == "burn_fries"
                && Game.FailureTip(false, Fill.Taameya, 0, 0, false) == "burn_falafel"
                && Game.FailureTip(false, 0, 1, 2, true) == "tea"
                && Game.FailureTip(false, 0, 1, 3, true) == "timeout"
                && Game.FailureTip(false, 0, 0, 0, false) == "lost");
            foreach (string tip in new[] { "gift", "burn_fries", "burn_falafel", "tea", "timeout", "lost" })
                Check("failure advice artwork " + tip, Game.Load("Text/result_tip_" + tip) != null);
            Check("success advice explains the next star", Game.SuccessTip(3, 5, 5, 0) == "perfect"
                && Game.SuccessTip(2, 5, 5, 1) == "all_burn" && Game.SuccessTip(1, 4, 5, 1) == "no_burn"
                && Game.SuccessTip(2, 4, 5, 0) == "serve_all");
            foreach (string tip in new[] { "perfect", "all_burn", "no_burn", "serve_all" })
                Check("success advice artwork " + tip, Game.Load("Text/result_tip_" + tip) != null);
            for (int hood = 1; hood < LevelDef.Hoods; hood++)
                Check("next neighborhood unlock artwork " + hood, Game.Load("Text/hood_unlocked_" + hood) != null
                    && LevelDef.HoodOf(hood * LevelDef.Count + 1) == hood);
            Check("web fast service bonus and tip", ShiftEconomy.Payout(9, 1f, true, false, 1) == 17
                && ShiftEconomy.Payout(9, 1f, false, false, 1) == 14 && ShiftEconomy.Payout(9, .5f, true, false, 1) == 12);
            Check("regular tip and combo cap", ShiftEconomy.Payout(9, 1f, true, true, 9) == 28);
            Check("banking resumed shifts only credits new earnings", ShiftEconomy.Unbanked(30, 18) == 12
                && ShiftEconomy.Unbanked(18, 18) == 0 && ShiftEconomy.Unbanked(10, 18) == 0);
            foreach (string key in new[] { "title_leave_retry", "title_leave_map", "leave_note_retry", "leave_note_map", "btn_leave_retry", "btn_leave_map", "btn_leave_continue" })
                Check("leave confirmation artwork " + key, Game.Load("Text/" + key) != null);
            Check("current orders can be added to the recipe book", LevelDef.Code("foulHLT").BookCode() == "foulHLT"
                && Item.Featured("mint").BookCode() == "special:mint" && Item.Teas(1).BookCode() == "tea");
            foreach (string key in new[] { "btn_help", "btn_pause_book", "title_help", "help_0", "help_1", "help_2", "help_3", "help_4", "help_5" })
                Check("how-to-play artwork " + key, Game.Load("Text/" + key) != null);
            Check("web how-to-play sheet", Game.Load("Web/help-sheet") != null);
            Check("the plate itself serves when it is ready, and selects otherwise",
                Game.PlateTapServes(true, true, true)
                && !Game.PlateTapServes(true, false, true)
                && !Game.PlateTapServes(true, true, false)
                && !Game.PlateTapServes(false, true, true));
            foreach (string key in new[] { "order-help-1", "order-help-2", "order-help-gift-1", "order-help-gift-2",
                "order-note-tea_wait", "order-note-tea_ready", "order-note-tea_empty", "order-note-egg", "order-note-bowl" })
                Check("web customer order guide artwork " + key, Game.Load("Web/" + key) != null);
            Check("coaching follows supply state", Game.SupplyGuide(2, 0f, "foul") == "foul"
                && Game.SupplyGuide(0, 0f, "tomato") == "refill"
                && Game.SupplyGuide(0, 1f, "lettuce") == "wait_fill");
            Check("tutorial advances only the demonstrated timer", Game.CoachTimerRuns(false, "", "fries")
                && !Game.CoachTimerRuns(true, "", "fries") && Game.CoachTimerRuns(true, "tea", "tea")
                && !Game.CoachTimerRuns(true, "tea", "fries"));
            Check("coaching favors the most complete compatible sandwich",
                Game.HintProgress(LevelDef.Code("foulT"), LevelDef.Code("foulLT")) > Game.HintProgress(Item.Half(0), LevelDef.Code("foulLT"))
                && Game.HintProgress(LevelDef.Code("fries"), LevelDef.Code("foulLT")) == -1
                && Game.HintProgress(LevelDef.Code("foulA"), LevelDef.Code("mixA")) == -1);
            Check("bread targets follow selected plate and wrap", string.Join(",", Game.BreadTargets(new[] { false, true, true }, false, 0)) == "1,2"
                && string.Join(",", Game.BreadTargets(new[] { true, false, true }, false, 2)) == "2,0"
                && string.Join(",", Game.BreadTargets(new[] { true, true, false }, true, 0)) == "0"
                && Game.BreadTargets(new[] { false, false, false }, false, 1).Count == 0);
            Check("serving selects waiting bread before the first open plate",
                Game.NextBreadSelection(new[] { true, true, true }, new[] { false, false, true }) == 2
                && Game.NextBreadSelection(new[] { true, true, false }, new[] { false, false, true }) == 0
                && Game.NextBreadSelection(new[] { false, false }, new[] { false, false }) == -1);
            Check("an item tap lands on the selected plate when it can take the item",
                Game.ItemTarget(new[] { true, true, true }, new[] { true, true, true }, new[] { false, false, false }, 0) == 0
                && Game.ItemTarget(new[] { true, true, true }, new[] { true, true, true }, new[] { false, false, false }, 2) == 2);
            Check("an item tap moves to the next plate that does not already hold the item",
                Game.ItemTarget(new[] { true, true, true }, new[] { true, true, true }, new[] { true, false, false }, 0) == 1
                && Game.ItemTarget(new[] { true, true, true }, new[] { true, true, true }, new[] { true, true, false }, 0) == 2
                && Game.ItemTarget(new[] { true, true, true }, new[] { true, true, true }, new[] { true, true, false }, 2) == 2);
            Check("an item tap skips plates that cannot take it, and wraps once",
                Game.ItemTarget(new[] { true, true, true }, new[] { false, false, true }, new[] { false, false, false }, 0) == 2
                && Game.ItemTarget(new[] { true, true, true }, new[] { true, false, false }, new[] { false, false, false }, 2) == 0
                && Game.ItemTarget(new[] { true, false, true }, new[] { true, true, true }, new[] { false, false, false }, 1) == 2);
            Check("an item tap that no plate can take is refused",
                Game.ItemTarget(new[] { true, true }, new[] { true, true }, new[] { true, true }, 0) == -1
                && Game.ItemTarget(new[] { true, true }, new[] { false, false }, new[] { false, false }, 1) == -1
                && Game.ItemTarget(new bool[0], new bool[0], new bool[0], 0) == -1
                && Game.ItemTarget(new[] { true }, new[] { true, true }, new[] { false }, 0) == -1
                && Game.ItemTarget(null, null, null, 0) == -1);
            foreach (string key in new[] { "refill", "wait_fill" })
                Check("supply coaching artwork " + key, Game.Load("Text/guide_" + key) != null);
            Check("ful egg recipe", string.Join(",", Recipes.Steps(LevelDef.Code("foulEgg"))) == "bread,foul,egg");
            Check("tea recipe shows boiling and pouring", string.Join(",", Recipes.Steps(Item.Teas(1))) == "tea,pour"
                && Recipes.Art("pour") == "Web/tea" && Game.Load("Text/recipe_pour") != null);
            Check("recipe book selects the web preparation tips", Recipes.BookNote(LevelDef.Code("foul")) == "bread"
                && Recipes.BookNote(LevelDef.Code("mix")) == "fried" && Recipes.BookNote(LevelDef.Code("foulEgg")) == "egg"
                && Recipes.BookNote(LevelDef.Code("bowl")) == "bowl" && Recipes.BookNote(Item.Teas(1)) == "tea"
                && Recipes.BookNote(Item.Featured("mint")) == "mint");
            foreach (string key in new[] { "frame", "arrow", "rank-0", "rank-1", "rank-2", "rank-3", "note-bread", "note-fried", "note-egg", "note-tea", "note-bowl", "note-mint", "name-falafelAHLT" })
                Check("web recipe book artwork " + key, Game.Load("Web/book-" + key) != null);
            foreach (string special in Specials.Keys)
                Check("specialty recipe book note " + special, Game.Load("Web/book-note-" + special) != null);
            Check("dressed falafel recipe", string.Join(",", Recipes.Steps(LevelDef.Code("falafelAHLT")))
                == "bread,falafel,lettuce,tomato,tahini,shatta");
            Check("receipts use layered sauce art with separate bottles", LevelDef.Code("mixH").ReceiptSprite() == "Sandwich/plate_mixH"
                && LevelDef.Code("falafelAH").ReceiptSprite() == "Sandwich/plate_falafelAH"
                && LevelDef.Code("foul").ReceiptSprite() == "Sandwich/ticket_foul");
            Check("featured tea recipe", string.Join(",", Recipes.Steps(Item.Featured("mint"))) == "tea,special:mint");
            Check("featured empty plate recipe", string.Join(",", Recipes.Steps(Item.Featured("pickles"))) == "plate,special:pickles");
            Check("featured ful recipe", string.Join(",", Recipes.Steps(Item.Featured("alex"))) == "plate,foul,special:alex");
            foreach (string step in new[] { "bread", "foul", "fries", "egg", "falafel", "tomato", "lettuce", "tahini", "shatta", "tea", "plate" })
                Check("recipe ingredient " + step, Game.Load(Recipes.Art(step)) != null
                    && Game.Load("Text/recipe_" + step) != null);
            Check("recipe help panel art", Game.Load("Text/title_recipe") != null
                && Game.Load("Text/recipe_feature") != null && Game.Load("Text/recipe_badge") != null);
        }

        static void CheckCustomerCanvas()
        {
            var canvas = new GaitCanvas(16, 16);
            List<Vector2> Box(float left, float top, float right, float bottom) => new List<Vector2>
            {
                new Vector2(left, top), new Vector2(right, top), new Vector2(right, bottom), new Vector2(left, bottom)
            };
            var all = Box(0, 0, 16, 16); var outer = Box(2, 2, 14, 14);
            var inner = Box(5, 5, 11, 11); var corner = Box(2, 2, 4, 4);
            var red = new Color32(230, 20, 10, 255); var green = new Color32(10, 220, 20, 255);
            Texture2D Render()
            {
                canvas.Clear(); canvas.Save(); canvas.ClipPolygon(outer);
                canvas.Save(); canvas.ClipPolygon(inner); canvas.FillPolygon(all, red); canvas.Restore();
                canvas.FillPolygon(corner, green); canvas.Restore();
                return canvas.ToTexture(16, 16);
            }
            var first = Render(); var pixels = first.GetPixels32();
            var second = Render(); var again = second.GetPixels32();
            bool same = pixels.Length == again.Length;
            for (int i = 0; same && i < pixels.Length; i++) same = pixels[i].Equals(again[i]);
            Color32 centre = first.GetPixel(8, 7), topCorner = first.GetPixel(3, 12), outside = first.GetPixel(0, 15);
            Check("customer compositor preserves nested clips and pooled redraws", same && centre.r == red.r
                && centre.g == red.g && topCorner.g == green.g && topCorner.r == green.r && outside.a == 0);
            UnityEngine.Object.DestroyImmediate(first); UnityEngine.Object.DestroyImmediate(second);
        }

        static void CheckOrders()
        {
            foreach (string path in new[] { "rays", "table", "hero", "brand", "pot", "basket", "tea", "play", "levels", "shop", "journal", "decorate", "spark", "steam", "icon" })
                Check("web home artwork " + path, Game.Load("Web/home-" + path) != null);
            Check("web home day label", Game.Load("Kit/home_day") != null && Game.Load("Kit/home_play") != null);
            Check("web shift receipt artwork", Game.Load("Web/receipt-frame") != null);
            foreach (int day in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 14, 16, 17, 19, 20, 21, 22, 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 })
            {
                Check("web lesson artwork " + day, Game.Load("Web/lesson-" + day) != null);
                var example = LevelDef.Get(day).PreviewOrder(day == 8 || day == 10 ? 1 : 0);
                var steps = Recipes.Steps(example);
                bool illustrated = steps.Count > 0;
                foreach (string step in steps)
                {
                    string art = Recipes.Art(step);
                    string label = step.StartsWith("special:") ? "book_" + step.Substring(8) : "recipe_" + step;
                    if (art == null || Game.Load(art) == null
                        || Game.Load("Text/" + label) == null) illustrated = false;
                }
                Check("lesson recipe has complete artwork " + day, illustrated);
            }
            Check("non-lesson day has no lesson card", Game.Load("Web/lesson-12") == null);
            var previewLevel = LevelDef.Get(2);
            var preview = previewLevel.PreviewOrder(0);
            var firstOrder = previewLevel.RandomOrder();
            Check("lesson preview does not consume first order", preview != null && firstOrder.Count > 0 && preview.Same(firstOrder[0]));
            var charityPreview = LevelDef.Get(8).PreviewOrder(1);
            Check("charity lesson shows the free ful sandwich", charityPreview != null && charityPreview.Same(Item.Half(Fill.Foul)));
            foreach (string name in new[] { "perfect", "good", "final", "lose", "star-empty", "star-full", "smile", "coin" })
                Check("web result artwork " + name, Game.Load("Web/result-" + name) != null);
            foreach (string key in new[] { "frame", "street", "apply" })
                Check("cart design artwork " + key, Game.Load("Web/decorate-" + key) != null);
            for (int i = 0; i < 9; i++)
                foreach (string state in new[] { "open", "locked", "selected", "selected-locked" })
                    Check("cart design button " + i + " " + state,
                        Game.Load("Web/decorate-button-" + i + "-" + state) != null);
            foreach (string path in new[] { "Web/host_blink", "Web/host_blink_half", "Kit/mood_dots", "Kit/mood_heart", "Kit/mood_sweat", "Kit/mood_angry", "Text/btn_privacy", "UI/icon_heart", "Fx/emote_heart", "Fx/emote_angry",
                "Looks/deco_lantern", "Looks/deco_flowers", "Characters/AmIbrahim/Outfits/red/am_ibrahim_stand" })
                Check("legacy LFS artwork " + path, Game.Load(path) != null);
            var voices = Resources.LoadAll<AudioClip>("Audio/Voices/People");
            Check("recorded cast imported", voices.Length >= 54);
            Check("complete burn warning recording imported", Resources.Load<AudioClip>("Audio/Voices/Uncle/ya_sater_ya_rab") != null);
            Check("level win recording imported", Resources.Load<AudioClip>("Audio/Voices/Uncle/madad_win") != null);
            Check("hold to clear plate artwork imported", Game.Load("Text/hold_discard") != null
                && Game.Load("Text/guide_discard") != null);
            foreach (string key in new[] { "btn_coach", "btn_skip_coach", "guide_boil_tea", "guide_tomato", "guide_lettuce" })
                Check("guided lesson artwork " + key, Game.Load("Text/" + key) != null);
            Check("guided lesson pointer artwork", Game.Load("Fx/arrow") != null);
            for (int i = 0; i < 14; i++)
            {
                string prefix = "v" + i + "_order_";
                Check("recorded order " + i, Array.Exists(voices, clip => clip.name.StartsWith(prefix) && clip.length > 0));
            }
            var combined = LevelDef.Code("falafelAH");
            var plate = Item.Half(Fill.Taameya);
            Check("two sauces in either order", plate.Dress(Topping.Shatta) && plate.Dress(Topping.Tahini)
                && combined.Same(plate) && !plate.Dress(Topping.Tahini));
            Check("vegetables are distinct", !LevelDef.Code("foulT").Same(LevelDef.Code("foulL")));
            var plainFoul = LevelDef.Code("foul"); var suggested = Game.WithTopping(plainFoul, Topping.Lettuce);
            Check("suggesting a topping does not modify the original sandwich", suggested != null
                && suggested.Same(LevelDef.Code("foulL")) && plainFoul.Same(LevelDef.Code("foul"))
                && Game.WithTopping(suggested, Topping.Lettuce) == null
                && Game.WithTopping(Item.MakeDish(DishKind.Foul), Topping.Tomato) == null);
            Check("no garnish on empty bread", !Item.Half(0).Dress(Topping.Tomato));
            Check("sandwich sauces do not alter a ful bowl", !Item.MakeDish(DishKind.Foul).Dress(Topping.Tahini)
                && !Item.MakeDish(DishKind.Foul).Dress(Topping.Shatta));
            int stock = 2;
            var mix = Game.TakePortion(Fill.Fries, LevelDef.Code("foulT"), true, true, ref stock);
            Check("finish mixed sandwich before adding tomatoes", mix == null && stock == 2);
            var random = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(414);
                bool valid = true;
                for (int day = 1; day <= LevelDef.Total; day++)
                {
                    var def = LevelDef.Get(day);
                    valid &= def.total == 5 + Math.Min(day, 28) / 2;
                    valid &= def.goal == def.total - (day < 4 ? 1 : 2);
                    for (int i = 0; i < def.total; i++)
                    {
                        var ticket = def.RandomOrder();
                        valid &= ticket.Count >= 1 && ticket.Count <= 2;
                        foreach (var item in ticket)
                        {
                            if ((item.top & Topping.Lettuce) != 0 && day < 19) valid = false;
                            if ((item.top & Topping.Tomato) != 0 && day < 3) valid = false;
                            if ((item.top & Topping.Tahini) != 0 && !def.tahini) valid = false;
                            if ((item.top & Topping.Shatta) != 0 && !def.shatta) valid = false;
                            if (item.kind == Kind.Tea && !def.tea) valid = false;
                            if ((item.fills & Fill.Taameya) != 0 && !def.taameya) valid = false;
                            if ((item.dish == DishKind.Eggs || (item.fills & Fill.Egg) != 0) && !def.eggs) valid = false;
                        }
                    }
                }
                Check("all 56 menus respect station unlocks", valid);
            }
            finally { UnityEngine.Random.state = random; }

            foreach (string food in new[] { "foul", "fries", "falafel", "mix", "foulEgg", "eggs" })
            foreach (string sauce in new[] { "", "A", "H", "AH" })
            foreach (string veg in new[] { "", "L", "T", "LT" })
            {
                if ((food == "foulEgg" || food == "eggs") && veg != "") continue;
                if (food == "eggs" && sauce.Contains("H")) continue;
                var key = food + sauce + veg;
                var item = LevelDef.Code(key);
                var plateSprite = Game.Load(item.HalfSprite());
                Check("plate and ticket " + key, item.HalfSprite() == "Sandwich/plate_" + key
                    && item.OrderSprite() == "Sandwich/ticket_" + key
                    && plateSprite != null
                    && Game.Load(item.OrderSprite()) != null);
                Check("phone-sized sandwich texture " + key, plateSprite != null
                    && plateSprite.texture.width <= 512 && plateSprite.texture.height <= 512);
            }
        }

        static string Snap(long t, params (string k, int v)[] kv)
        {
            var ks = new List<string>(); var vs = new List<int>();
            foreach (var (k, v) in kv) { ks.Add(k); vs.Add(v); }
            return "{\"t\":" + t + ",\"k\":[" + string.Join(",", ks.ConvertAll(x => "\"" + x + "\"")) + "],\"v\":[" + string.Join(",", vs) + "]}";
        }

        static void CloudMerge()
        {
            // local: level 5 open, 2 stars on level 3, 100 coins, saved at t=1000
            PlayerPrefs.SetInt("maeda.unlocked", 5); PlayerPrefs.SetInt("maeda.stars.3", 2); PlayerPrefs.SetInt("maeda.coins", 100);
            PlayerPrefs.SetString("maeda.cloud.stamp", "1000");
            // cloud from an older phone: level 3 open, 3 stars on level 3, 40 coins, older
            CloudSave.Merge(Snap(500, ("maeda.unlocked", 3), ("maeda.stars.3", 3), ("maeda.coins", 40)));
            Check("merge keeps the further level", PlayerPrefs.GetInt("maeda.unlocked") == 5, PlayerPrefs.GetInt("maeda.unlocked").ToString());
            Check("merge keeps the better stars", PlayerPrefs.GetInt("maeda.stars.3") == 3);
            Check("older cloud does not overwrite coins", PlayerPrefs.GetInt("maeda.coins") == 100, PlayerPrefs.GetInt("maeda.coins").ToString());
            // a newer cloud copy (played on another phone since)
            CloudSave.Merge(Snap(2000, ("maeda.coins", 260), ("maeda.unlocked", 4)));
            Check("newer cloud brings its coins", PlayerPrefs.GetInt("maeda.coins") == 260, PlayerPrefs.GetInt("maeda.coins").ToString());
            Check("newer cloud never takes levels away", PlayerPrefs.GetInt("maeda.unlocked") == 5);
            Check("broken cloud data is ignored", !CloudSave.Merge("{oops") && PlayerPrefs.GetInt("maeda.coins") == 260);
            Check("unknown keys are ignored", !CloudSave.Merge(Snap(3000, ("evil.key", 9))) && !PlayerPrefs.HasKey("evil.key"));
            // round trip: what we pack merges back to the same values
            string packed = CloudSave.Pack();
            PlayerPrefs.SetInt("maeda.coins", 0);
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(packed);
            Check("pack then merge restores coins", PlayerPrefs.GetInt("maeda.coins") == 260, PlayerPrefs.GetInt("maeda.coins").ToString());
        }

        static void DailyGift()
        {
            Save.Coins = 0;
            Extras.TodayOverride = 100;
            Check("a new player has a gift waiting", Extras.GiftWaiting && Extras.GiftDay == 0);
            int c1 = Extras.ClaimGift();
            Check("day 1 pays " + Extras.DayCoins[0], c1 == Extras.DayCoins[0] && Save.Coins == c1);
            Check("no second gift the same day", Extras.ClaimGift() == 0 && !Extras.GiftWaiting);
            Extras.TodayOverride = 101;
            Check("next day continues the streak", Extras.GiftDay == 1);
            int c2 = Extras.ClaimGift();
            Check("day 2 pays " + Extras.DayCoins[1], c2 == Extras.DayCoins[1]);
            Extras.TodayOverride = 103;     // skipped day 102
            Check("a missed day starts over at day 1", Extras.GiftDay == 0);
            Extras.ClaimGift();
            for (int d = 104; d <= 109; d++) { Extras.TodayOverride = d; Extras.ClaimGift(); }
            Check("7 days in a row reach the big gift", PlayerPrefs.GetInt("maeda.daily.streak") == 7);
            Extras.TodayOverride = 110;
            Check("after day 7 the week starts again", Extras.GiftDay == 0, Extras.GiftDay.ToString());
            Extras.TodayOverride = 99;      // the phone's clock was set back
            Check("clock set back gives no gift", !Extras.GiftWaiting && Extras.ClaimGift() == 0);
        }

        static void DailyTasks()
        {
            Save.Coins = 0;
            for (int day = 200; day < 260; day++)
            {
                Extras.TodayOverride = day;
                var t = Extras.TodayTasks;
                var stats = new HashSet<string>();
                foreach (var x in t) stats.Add(x.stat);
                if (t.Length != 3 || stats.Count != 3) { Check("3 different tasks every day", false, "day " + day); return; }
            }
            Check("3 different tasks every day (60 days)", true);
            Extras.TodayOverride = 300;
            var tasks = Extras.TodayTasks;
            int i = 0;
            var task = tasks[i];
            Check("a new day's tasks start at 0", Extras.Progress(i) == 0 && !Extras.Claimable(i));
            Extras.Report(task.stat, task.best ? task.goal : task.goal - 1);
            Check("progress counts", Extras.Progress(i) == (task.best ? task.goal : task.goal - 1));
            Extras.Report(task.stat, task.best ? 1 : 5);
            Check("progress stops at the goal", Extras.Progress(i) == task.goal && Extras.Claimable(i));
            int coins = Extras.ClaimTask(i);
            Check("collecting pays once", coins == task.coins && Extras.ClaimTask(i) == 0 && Save.Coins == task.coins);
            Extras.TodayOverride = 301;
            var _ = Extras.TodayTasks;
            Check("the next day resets progress", Extras.Progress(0) == 0 && !Extras.Claimed(0));
        }

        static void Lifetime()
        {
            Extras.TodayOverride = 400;
            Extras.Report("serve", 3); Extras.Report("serve", 4);
            Check("served customers add up", PlayerPrefs.GetInt("maeda.life.serve") == 7);
            Extras.Report("combo", 4); Extras.Report("combo", 2);
            Check("best combo is kept, not added", PlayerPrefs.GetInt("maeda.life.combo") == 4);
            var a = Array.Find(Extras.Achievements, x => x.id == "combo_4");
            Check("combo 4 achievement reached", Extras.AchDone(a) && Extras.AchClaimable(a));
            Save.Coins = 0;
            Check("achievement pays once", Extras.ClaimAch(a) == a.coins && Extras.ClaimAch(a) == 0 && Save.Coins == a.coins);
        }
    }
}
