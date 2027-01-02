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
            var k = new List<string>(CloudSave._keys.Keys) { "maeda.cloud.stamp", "maeda.life.serve", "maeda.life.combo", "maeda.life.tea", "maeda.life.cheese", "maeda.life.streak", "maeda.sound", "maeda.voice", "maeda.street", "maeda.battery", "maeda.cloud.enabled", "maeda.volume.music", "maeda.volume.voice", "maeda.volume.effects", "maeda.volume.street", Paid.List };
            k.AddRange(Words); k.Add(Wallet.MetKey);
            return k;
        }

        /// <summary>Saved as text, not as numbers.</summary>
        static readonly string[] Words = { Wallet.MineKey, Wallet.BookKey, "maeda.cloud.owner" };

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
                Check("do not stack eggs or serve falafel without bread", Game.TakePortion(Fill.Egg, eggs, true, true, ref left) == null
                    && Game.TakePortion(Fill.Taameya, null, true, true, ref left) == null && left == 2);
                Check("mixes and ful with egg need a matching order",
                    !Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Taameya, false, false)
                    && Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Taameya, true, false)
                    && !Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Egg, false, false)
                    && Game.CombinationRequested(Item.Half(Fill.Foul), Fill.Egg, false, true)
                    && Game.CombinationRequested(Item.Half(0), Fill.Fries, false, false));
                Check("cannot mix falafel with fries", Game.TakePortion(Fill.Fries, Item.Half(Fill.Taameya), true, true, ref left) == null && left == 2);
                Check("cannot mix ful with fries", !Game.CanAddFilling(Item.Half(Fill.Fries), Fill.Foul) && !Game.CanAddFilling(Item.Half(Fill.Foul), Fill.Fries));
                Check("ful and falafel mix after toppings too", Game.CanAddFilling(LevelDef.Code("foulT"), Fill.Taameya)
                    && Game.CanAddFilling(LevelDef.Code("foulA"), Fill.Taameya) && Game.CanAddFilling(LevelDef.Code("falafelH"), Fill.Foul));
                Check("a dressed mix needs an order with that dressing", Game.MixAnswers(LevelDef.Code("mixT"), LevelDef.Code("mixT"))
                    && Game.MixAnswers(LevelDef.Code("mixT"), LevelDef.Code("mixLT")) && !Game.MixAnswers(LevelDef.Code("mixT"), LevelDef.Code("mix")));
                Check("ful and falafel work in either order", Game.CanAddFilling(Item.Half(Fill.Taameya), Fill.Foul)
                    && Game.TakePortion(Fill.Taameya, Item.Half(Fill.Foul), true, true, ref left)?.fills == (Fill.Foul | Fill.Taameya) && left == 1);
                Wipe(keys); CheckAds();
                Wipe(keys); CheckDayAds();
                Wipe(keys); CheckCoinStore();
                Wipe(keys); CheckPurchases();
                Wipe(keys); CheckPaidOnTwoPhones();
                Wipe(keys); CheckWallet();
                Wipe(keys); CheckGoogleSave(keys);
                Wipe(keys);
                CheckOrders();
                CheckCustomerCanvas();
                Check("guided charity and driver lessons target the second arrival",
                    Game.LessonTargetArrival(8) == 1 && Game.LessonTargetArrival(10) == 1
                    && Game.LessonTargetArrival(1) == 0 && Game.LessonTargetArrival(25) == 0);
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
                CloudSave.GoogleForTests = null; GoogleSave.GamesForTests = false; GoogleSave.Forget();
                Wipe(keys);
                foreach (var kv in saved)
                {
                    if (!kv.Value.has) continue;
                    if (kv.Key == "maeda.cloud.stamp" || kv.Key == Paid.List || Array.IndexOf(Words, kv.Key) >= 0) PlayerPrefs.SetString(kv.Key, kv.Value.s);
                    else PlayerPrefs.SetInt(kv.Key, kv.Value.i);
                }
                PlayerPrefs.Save();
                Sound.RefreshSettings();
            }
            return $"{_pass} passed, {_fail} failed\n" + _log;
        }

        static void CheckAds()
        {
            var provider = Ads.Provider; bool quiet = AudioListener.pause;
            try
            {
                const float dt = 1f / 30f;
                int earned = 0, over = 0; bool got = false;
                FakeVideo Play(bool broken = false)
                {
                    var video = new FakeVideo { broken = broken }; Ads.Provider = video; earned = over = 0; got = false;
                    Ads.ShowRewarded(Ads.DoubleCoins, () => earned++, ok => { over++; got = ok; });
                    return video;
                }
                void Run(float seconds, bool tapped = false) { for (float t = 0f; t < seconds; t += dt) Ads.Tick(dt, tapped); }

                Ads.Provider = null;
                Check("videos hidden without a provider", !Ads.RewardedReady);
                Ads.ShowRewarded(Ads.DoubleCoins, () => earned++, ok => { over++; got = ok; });
                Check("a missing video cannot grant a reward", earned == 0 && over == 1 && !got && !Ads.Busy);

                var v = Play(); v.opened(); Run(40f);
                Check("the game waits in silence under a video", over == 0 && Ads.Busy && !Ads.RewardedReady && AudioListener.pause);
                v.earned();
                Check("the reward is his the moment it is earned", earned == 1 && over == 0);
                v.earned(); v.closed(); Run(dt);
                Check("one video, one reward, and the game goes on with sound", earned == 1 && over == 1 && got && !Ads.Busy && !AudioListener.pause);
                v.earned(); v.closed(); Run(2f);
                Check("nothing that comes after it counts again", earned == 1 && over == 1);

                v = Play(); v.opened(); v.closed(); Run(2f);
                Check("a video closed early gives nothing, and can be offered again", earned == 0 && over == 1 && !got && Ads.RewardedReady);
                v = Play(); v.opened(); v.closed(); Run(.2f); v.earned(); Run(1f);
                Check("a reward a moment after the closing still counts", earned == 1 && over == 1 && got);
                Play(true); Run(1f);
                Check("a video that fails gives nothing and stops nothing", earned == 0 && over == 1 && !got && !AudioListener.pause);
                Play(); Run(AdBreak.GiveUp - .5f);
                Check("a video gets its time to come up", over == 0);
                Run(1f);
                Check("a video that never comes up is given up", over == 1 && !got && !AudioListener.pause);
                v = Play(); v.opened(); v.earned(); Run(1f); Run(dt, true);
                Check("a tap gets past a video that closed without a word, and its reward stays", over == 1 && got && earned == 1);

                Extras.TodayOverride = 400; Save.Coins = 100;
                Check("double coins once a day", Extras.DoubleWaiting && Extras.TakeDouble(63) && Save.Coins == 163 && !Extras.DoubleWaiting && !Extras.TakeDouble(63) && Save.Coins == 163);
                Extras.TodayOverride = 401;
                Check("and again the next day", Extras.DoubleWaiting && !Extras.TakeDouble(0) && Extras.DoubleWaiting && Extras.TakeDouble(20) && Save.Coins == 183);
            }
            finally { Extras.TodayOverride = null; Ads.Provider = provider; AudioListener.pause = quiet; }
        }

        /// <summary>A stand-in for the video network that does only what it is told.</summary>
        sealed class FakeVideo : Ads.IRewardedProvider
        {
            public bool broken;
            public Action opened, earned, closed;
            public bool Ready => true;
            public void Show(string placement, Action open, Action earn, Action close)
            {
                opened = open; earned = earn; closed = close;
                if (broken) throw new InvalidOperationException("no video");
            }
            public void Tick() { }
        }

        static void CheckCoinStore()
        {
            // Ahmed's prices, 2 January 2027
            decimal[] pounds = { 10m, 20m, 30m, 50m, 100m };
            int market = 0; foreach (var d in Upgrades.All) foreach (int price in d.prices) market += price;
            Check("no ads costs 19.99 pounds", CoinStore.NoAdsPounds == 19.99m);
            for (int i = 0; i < CoinStore.Packs.Length; i++)
            {
                var pack = CoinStore.Packs[i];
                Check("pack price " + pack.id, Array.IndexOf(pounds, pack.pounds) >= 0);
                Check("product name fits both stores " + pack.id, System.Text.RegularExpressions.Regex.IsMatch(pack.id, "^[a-z0-9][a-z0-9_.]*$") && Array.FindAll(CoinStore.Packs, p => p.id == pack.id).Length == 1 && CoinStore.Sells(pack.id));
                if (i == 0) continue;
                var less = CoinStore.Packs[i - 1];
                Check("a bigger pack gives more for a pound " + pack.id, pack.pounds > less.pounds && pack.coins / pack.pounds > less.coins / less.pounds);
            }
            Check("no pack buys half the market", CoinStore.Packs[CoinStore.Packs.Length - 1].coins * 2 < market, market.ToString());
            Check("prices as the store writes them", CoinStore.Amount(19.99m) == "19.99" && CoinStore.Amount(10.00m) == "10" && CoinStore.Amount(9.9m) == "9.90" && CoinStore.Amount(1.25m) == "1.25" && CoinStore.Amount(.125m) == "0.125");
            try
            {
                Purchases.PriceForTests = id => null;
                bool shown = CoinStore.Price("maeda_coins_1", out string amount, out string currency);
                Check("without a store a test build shows the planned pounds", shown == CoinStore.Planned && amount == "10" && currency == "EGP" && CoinStore.OnSale.Count == CoinStore.Packs.Length && !Purchases.Answered);
                Purchases.PriceForTests = id => id == "maeda_coins_2" ? ((decimal, string)?)null : (.29m, "USD");
                Check("the store's own price wins, in its own currency", CoinStore.Price("maeda_coins_1", out amount, out currency) && amount == "0.29" && currency == "USD");
                Check("a pack the store does not have is left out", CoinStore.OnSale.Count == CoinStore.Packs.Length - 1 && !CoinStore.OnSale.Exists(p => p.id == "maeda_coins_2"));
            }
            finally { Purchases.PriceForTests = null; }
            foreach (string word in new[] { "na_title", "na_what", "na_have", "b_noads", "b_restore", "b_off", "c_ask", "c_wait", "c_fail", "c_off", "c_none", "c_back", "c_thanks", "c_free", "c_soon", "c_best", "t_coins", "set_cloud", "set_google", "c_google", "b_google" })
                Check("coin store word " + word, Game.Load("Kit/w_" + word) != null);
            for (char c = 'A'; c <= 'Z'; c++) Check("currency letter " + c, Game.Load("Kit/cur_" + c) != null);
            Check("coin store pictures", Game.Load("Kit/cur_EGP") != null && Game.Load("Kit/no_ads") != null);
        }

        static void CheckPurchases()
        {
            int closed = 0; StoreAnswer? said = null; int told = 0;
            void Close() => closed++;
            void Hear(StoreAnswer a) { said = a; told++; }
            var one = CoinStore.Packs[0]; var two = CoinStore.Packs[CoinStore.Packs.Length - 1];
            Save.Coins = 50;

            Purchases.WaitFor(one.id, Hear);
            Purchases.Arrived(new[] { one.id }, "t1", Close);
            Check("a paid pack is in the wallet, and then closed at the store", Save.Coins == 50 + one.coins && closed == 1 && said == StoreAnswer.Done && told == 1);
            Purchases.Arrived(new[] { one.id }, "t1", Close);
            Check("the same purchase handed over again pays nothing more, and is closed", Save.Coins == 50 + one.coins && closed == 2 && told == 1);
            Purchases.Arrived(new[] { one.id }, "t2", Close);
            Check("the same pack bought again pays again", Save.Coins == 50 + 2 * one.coins && closed == 3);

            // the app is killed after the coins were saved and before the store heard: the store asks again at the next start
            closed = 0; bool killed = false;
            try { Purchases.Arrived(new[] { two.id }, "t3", () => throw new OperationCanceledException()); } catch (OperationCanceledException) { killed = true; }
            int wallet = Save.Coins;
            Purchases.Arrived(new[] { two.id }, "t3", Close);
            Check("closing the app in the middle neither loses nor doubles the coins", killed && wallet == 50 + 2 * one.coins + two.coins && Save.Coins == wallet && closed == 1);

            closed = 0; told = 0;
            Purchases.Arrived(new[] { "coins_gone" }, "t4", Close);
            Check("something the game does not sell is not closed, so the store gives the money back", closed == 0 && Save.Coins == wallet);

            // a parent approves an old purchase while another one is being paid
            Purchases.WaitFor(two.id, Hear);
            Purchases.Arrived(new[] { one.id }, "t5", Close);
            Check("a late purchase does not answer for another tap", told == 0 && Save.Coins == wallet + one.coins);
            int alone = 0; void Alone(bool arrived) { if (arrived) alone++; }
            Purchases.Changed += Alone;
            Purchases.Arrived(new[] { one.id }, "t7", Close); int byItself = alone;
            Purchases.Arrived(new[] { one.id }, "t7", Close);
            Purchases.Arrived(new[] { two.id }, "t8", Close);
            Purchases.Changed -= Alone;
            Check("a purchase says thanks once: by the tap that waits for it, or by itself", byItself == 1 && alone == 1 && told == 1 && said == StoreAnswer.Done);
            wallet = Save.Coins - one.coins; told = 0; Purchases.WaitFor(two.id, Hear);
            Purchases.Failed(new[] { two.id }, UnityEngine.Purchasing.PurchaseFailureReason.UserCancelled, "");
            Check("closing the store's sheet costs nothing and is not called a failure", said == StoreAnswer.Cancelled && told == 1 && Save.Coins == wallet + one.coins);
            Purchases.WaitFor(two.id, Hear);
            Purchases.Failed(new[] { two.id }, UnityEngine.Purchasing.PurchaseFailureReason.PaymentDeclined, "");
            Check("a declined card is a failure, and gives nothing", said == StoreAnswer.Failed && Save.Coins == wallet + one.coins);
            Purchases.Buy(one.id, Hear);
            Check("no coins without a store", said == StoreAnswer.NoStore && Save.Coins == wallet + one.coins);
            Purchases.Restore(Hear);
            Check("no restore without a store", said == StoreAnswer.NoStore);

            Check("ads until they are bought off", !Paid.NoAds && DayAds.Allowed(9, 9, false) && !DayAds.Allowed(9, 9, true) && !DayAds.Allowed(2, 2, false));
            closed = 0;
            Purchases.Arrived(new[] { CoinStore.NoAds }, "t6", Close);
            Check("no ads: bought, closed, and no ad after any day", Paid.NoAds && closed == 1 && !DayAds.Allowed(9, 9, false) && !DayAds.Allowed(56, 56, false));
            PlayerPrefs.DeleteKey(Paid.NoAdsKey);
            Purchases.Owned(new[] { one.id });
            Check("a new phone without the purchase has ads", !Paid.NoAds && DayAds.Allowed(9, 9, false));
            Purchases.Owned(new[] { CoinStore.NoAds });
            Check("a new phone with the same store account has none", Paid.NoAds && !DayAds.Allowed(9, 9, false));
            Purchases.Owned(new string[0]);
            Check("an empty answer from the store takes nothing away", Paid.NoAds);

            string google = new string('k', 150);
            Check("purchase numbers tell purchases apart", Paid.Number("maeda_coins_1", google + "a") != Paid.Number("maeda_coins_1", google + "b") && Paid.Number("maeda_coins_1", "a") != Paid.Number("maeda_coins_2", "a") && Paid.Number("maeda_coins_1", google).Length == 16);
            var list = Paid.Read(Paid.Write(new Dictionary<string, int> { { "aa", 300 }, { "bb", 4200 } }));
            Check("the list of purchases reads back", list.Count == 2 && list["aa"] == 300 && list["bb"] == 4200 && Paid.Read("").Count == 0 && Paid.Read("broken;:5;x:").Count == 0);
        }

        /// <summary>Coins bought on two phones that share one cloud save.</summary>
        static void CheckPaidOnTwoPhones()
        {
            var one = CoinStore.Packs[0]; var two = CoinStore.Packs[1];
            (string cloud, string list, int coins) Phone(long at, int earned, params (string id, string t)[] bought)
            {
                PlayerPrefs.DeleteKey(Paid.List); PlayerPrefs.DeleteKey(Paid.NoAdsKey);
                Save.Coins = earned;
                foreach (var (id, t) in bought) Paid.Take(id, t);
                PlayerPrefs.SetString("maeda.cloud.stamp", at.ToString());
                return (CloudSave.Pack(), PlayerPrefs.GetString(Paid.List, ""), Save.Coins);
            }
            void Here((string cloud, string list, int coins) phone, long at)
            {
                PlayerPrefs.SetString(Paid.List, phone.list); PlayerPrefs.SetInt("maeda.coins", phone.coins); PlayerPrefs.SetString("maeda.cloud.stamp", at.ToString());
            }

            var there = Phone(200, 70, (two.id, "b"));
            var here = Phone(100, 20, (one.id, "a"));
            CloudSave.Merge(there.cloud);
            Check("coins bought here are added to the newer phone's wallet", Save.Coins == 70 + two.coins + one.coins, Save.Coins.ToString());
            CloudSave.Merge(there.cloud);
            Check("meeting again adds nothing", Save.Coins == 70 + two.coins + one.coins);
            string both = CloudSave.Pack(); int total = Save.Coins;
            Here(there, 200); CloudSave.Merge(both);
            Check("and the other phone comes to the same", Save.Coins == total && Paid.Read(PlayerPrefs.GetString(Paid.List)).Count == 2, Save.Coins.ToString());

            Here(here, 300); CloudSave.Merge(there.cloud);
            Check("the newer phone is here: what was bought there is added", Save.Coins == 20 + one.coins + two.coins, Save.Coins.ToString());

            there = Phone(200, 70, (one.id, "same")); here = Phone(100, 20, (one.id, "same"));
            CloudSave.Merge(there.cloud);
            Check("one purchase handed to both phones pays once", Save.Coins == 70 + one.coins, Save.Coins.ToString());

            there = Phone(200, 70); here = Phone(100, 20, (two.id, "spent")); Save.Coins = 5; PlayerPrefs.SetString("maeda.cloud.stamp", "100");
            CloudSave.Merge(there.cloud);
            Check("bought coins that were spent do not come back", Save.Coins == 75, Save.Coins.ToString());

            there = Phone(200, 70); PlayerPrefs.SetInt(Paid.NoAdsKey, 1); PlayerPrefs.SetString("maeda.cloud.stamp", "100");
            CloudSave.Merge(there.cloud);
            Check("no ads survives an older phone", Paid.NoAds);
        }

        // ---------------------------------------------------------------- Android: coins by install, and Google's two places

        /// <summary>One phone's whole save, put away and brought back: a phone in a drawer, or Android's own daily backup.</summary>
        sealed class Drawer
        {
            readonly Dictionary<string, (bool has, int i, string s)> _in = new Dictionary<string, (bool, int, string)>();
            public string mark = "";
            static bool Text(string k) => k == "maeda.cloud.stamp" || k == Paid.List || Array.IndexOf(Words, k) >= 0;
            public Drawer Put(List<string> keys) { _in.Clear(); foreach (string k in keys) _in[k] = (PlayerPrefs.HasKey(k), Text(k) ? 0 : PlayerPrefs.GetInt(k, 0), Text(k) ? PlayerPrefs.GetString(k, "") : ""); return this; }
            public void Take() { foreach (var kv in _in) if (!kv.Value.has) PlayerPrefs.DeleteKey(kv.Key); else if (Text(kv.Key)) PlayerPrefs.SetString(kv.Key, kv.Value.s); else PlayerPrefs.SetInt(kv.Key, kv.Value.i); }
            public void Open() => Wallet.Open(() => mark, m => { mark = m; return true; });
        }

        static void CheckWallet()
        {
            var keys = Keys(); var one = CoinStore.Packs[0]; var two = CoinStore.Packs[1];
            CloudSave.GoogleForTests = true;
            string Book() => PlayerPrefs.GetString(Wallet.BookKey, "");

            // an install that lived: 1000 earned, 300 spent, one pack bought
            var old = new Drawer(); old.Open();
            Check("a new install is blank until it meets earlier progress", Wallet.Blank && Book() == "");
            Save.Coins += 1000; Save.Coins -= 300; Paid.Take(one.id, "a"); Save.Unlock(20);
            int wallet = 700 + one.coins; string copy = CloudSave.Pack();
            Check("earning, spending and buying are all in the wallet", Save.Coins == wallet && Book().EndsWith(":2:700"), Book());
            string id = PlayerPrefs.GetString(Wallet.MineKey); old.Open();
            Check("the same install keeps its name at the next start", PlayerPrefs.GetString(Wallet.MineKey) == id);
            old.Put(keys);

            // deleted and installed again; he plays a day before Google answers
            Wipe(keys); var fresh = new Drawer(); fresh.Open();
            Extras.TodayOverride = 400; Save.Coins += 25; PlayerPrefs.SetInt("maeda.look.outfit", 0);
            PlayerPrefs.SetString("maeda.cloud.stamp", "99999999999");
            bool news = CloudSave.Merge(copy);
            Check("after a reinstall the old coins come back, and the new day's stay", news && Save.Coins == wallet + 25 && Save.Unlocked == 20, Save.Coins.ToString());
            Check("the same copy again changes nothing", !CloudSave.Merge(copy) && Save.Coins == wallet + 25);
            Paid.Take(one.id, "a");
            Check("the store hands the old purchase over again: nothing more is paid", Save.Coins == wallet + 25);
            string joined = CloudSave.Pack(); fresh.Put(keys);

            // the old phone is found again and played on without internet, then meets the other one's copy
            old.Take(); Save.Coins += 40; Paid.Take(two.id, "b");
            CloudSave.Merge(joined);
            Check("two phones that were apart: everything earned and bought on both", Save.Coins == wallet + 25 + 40 + two.coins, Save.Coins.ToString());
            string both = CloudSave.Pack(); int total = Save.Coins;
            fresh.Take(); CloudSave.Merge(both);
            Check("and the other phone comes to the same", Save.Coins == total, Save.Coins.ToString());
            CloudSave.Merge(joined); CloudSave.Merge(copy);
            Check("older copies that come late change nothing", Save.Coins == total);

            // Android's daily backup puts this phone's save on a new one, and both play on
            var mine = new Drawer().Put(keys); mine.mark = fresh.mark;
            var moved = new Drawer().Put(keys); moved.Open();
            Check("a save that Android moved to another phone goes on under a name of its own", PlayerPrefs.GetString(Wallet.MineKey) != fresh.mark && Save.Coins == total && !Wallet.Blank);
            Save.Coins += 7; string there = CloudSave.Pack();
            mine.Take(); mine.Open(); Save.Coins += 5; CloudSave.Merge(there);
            Check("so neither phone's coins are lost", Save.Coins == total + 12, Save.Coins.ToString());

            // the same coins spent on both phones: the hole is filled once, whoever finds it first
            Wipe(keys); var a = new Drawer(); a.Open(); Save.Coins += 300; string start = CloudSave.Pack(); a.Put(keys);
            Wipe(keys); var b = new Drawer(); b.Open(); CloudSave.Merge(start); Save.Coins -= 300; string spentB = CloudSave.Pack(); b.Put(keys);
            a.Take(); Save.Coins -= 250; string spentA = CloudSave.Pack(); CloudSave.Merge(spentB); string filledA = CloudSave.Pack();
            Check("coins spent twice never make a debt", Save.Coins == 0);
            b.Take(); CloudSave.Merge(spentA); CloudSave.Merge(filledA); Save.Coins += 60;
            Check("and the next coins earned count", Save.Coins == 60); string after = CloudSave.Pack();
            a.Take(); CloudSave.Merge(spentB); CloudSave.Merge(after);
            Check("on both phones", Save.Coins == 60, Save.Coins.ToString());

            // an upgrade under way on one phone, paid with coins that stay spent
            Wipe(keys); Upgrades.NowOverride = () => 2000000000L; var c = new Drawer(); c.Open(); Save.Unlock(9); Save.Coins = 1000;
            var pot = Upgrades.Find("up_foul"); Upgrades.Buy(pot); Upgrades.Buy(pot); string building = CloudSave.Pack(); int left = Save.Coins;
            Wipe(keys); var d = new Drawer(); d.Open(); Save.Unlock(12); PlayerPrefs.SetString("maeda.cloud.stamp", "99999999999"); CloudSave.Merge(building);
            Check("an upgrade under way comes along, though the other phone is newer", Upgrades.Pending(pot) && Upgrades.Level("up_foul") == 1 && Save.Coins == left);
            Upgrades.NowOverride = () => 2000000900L; Upgrades.CompleteAll(); CloudSave.Merge(building);
            Check("once it has arrived, an old copy does not start it again", !Upgrades.Pending(pot) && Upgrades.Level("up_foul") == 2);
            Upgrades.NowOverride = null;
            PlayerPrefs.SetInt("maeda.expanded", 1); string big = CloudSave.Pack(); PlayerPrefs.SetInt("maeda.expanded", 0); PlayerPrefs.SetString("maeda.cloud.stamp", "999999999999"); CloudSave.Merge(big);
            Check("the bigger cart is paid for and stays", PlayerPrefs.GetInt("maeda.expanded") == 1);
            CloudSave.GoogleForTests = null;
            Check("the iPhone's copy knows nothing of all this", !CloudSave.Pack().Contains("book"));
            Extras.TodayOverride = null;
        }

        /// <summary>Google's two places, played by hand: nothing is answered until the test says so.</summary>
        sealed class FakeGoogle : GoogleSave.IBridge
        {
            public readonly Queue<string> news = new Queue<string>();
            public readonly List<(bool games, int number, string seen, string copy)> syncs = new List<(bool, int, string, string)>();
            public readonly List<(bool games, int number, string copy)> writes = new List<(bool, int, string)>();
            public int asked, tapped; public readonly List<int> left = new List<int>();
            public void Games() => asked++;
            public void SignIn() => tapped++;
            public void Sync(bool games, int number, string seen, string copy, string label, int day) => syncs.Add((games, number, seen, copy));
            public void Write(bool games, int number, string copy, string label, int day) => writes.Add((games, number, copy));
            public void Leave(int number) => left.Add(number);
            public string Next() => news.Count > 0 ? news.Dequeue() : "";
        }

        static void CheckGoogleSave(List<string> keys)
        {
            var one = CoinStore.Packs[0]; float now = 0f; FakeGoogle google = null; int found = 0;
            void Fresh(bool games)
            {
                GoogleSave.Forget(); CloudSave.GoogleForTests = true; GoogleSave.GamesForTests = games; now = 1000f; GoogleSave.Clock = () => now; found = 0;
                google = new FakeGoogle(); new Drawer().Open(); CloudSave.InitialisePreference();
                GoogleSave.Start(google, json => { found++; if (CloudSave.Merge(json)) GoogleSave.Touched(); });
            }
            void Wait(float seconds) { for (float t = 0f; t < seconds; t += .5f) { now += .5f; GoogleSave.Tick(); } }
            (bool games, int number, string seen, string copy) Last() => google.syncs[google.syncs.Count - 1];

            Wipe(keys); Fresh(false); Wait(1f);
            Check("the backup is on by itself on Android", CloudSave.Enabled && CloudSave.Switch && !CloudSave.CanSignIn);
            Check("without the game's number only the phone keeps a copy, and nobody is asked to sign in", google.asked == 0 && google.syncs.Count == 1 && !google.syncs[0].games && google.syncs[0].seen == "");
            google.news.Enqueue("1|kept|"); Wait(2f); int quiet = google.syncs.Count; Wait(200f);
            Check("nothing new, nothing sent", google.syncs.Count == quiet);

            // a purchase waits for the copy
            int closed = 0; Purchases.Arrived(new[] { one.id }, "g1", () => closed++);
            Check("a purchase is in the wallet at once, and still open at the store", Save.Coins == one.coins && closed == 0);
            Check("and a copy with it goes out at once", Last().copy.Contains(Paid.Number(one.id, "g1")) && google.syncs.Count == quiet + 1 && Last().seen == google.syncs[quiet - 1].copy);
            Wait(1f); google.news.Enqueue(Last().number + "|kept|"); Wait(1f);
            Check("closed when the copy is kept", closed == 1);
            Purchases.Arrived(new[] { one.id }, "g1", () => closed++); Wait(1f); google.news.Enqueue(Last().number + "|kept|"); Wait(1f);
            Check("handed over again it pays nothing more, and is closed", closed == 2 && Save.Coins == one.coins);
            closed = 0; Purchases.Arrived(new[] { one.id }, "g2", () => closed++); int before = google.syncs.Count;
            google.news.Enqueue(Last().number + "|failed|no luck"); Wait(5f);
            Check("a copy that fails is tried again soon while a purchase waits", closed == 0 && google.syncs.Count == before + 1);
            Wait(40f);
            Check("but no purchase waits for ever", closed == 1 && Save.Coins == 2 * one.coins);
            closed = 0; Purchases.Arrived(new[] { one.id }, "g3", () => closed++); GoogleSave.CloseNow(); GoogleSave.CloseNow(); Wait(60f);
            Check("closed by hand, it is closed once", closed == 1);

            // an old copy is found: joined first, and only then written
            string old; { Wipe(keys); CloudSave.GoogleForTests = true; new Drawer().Open(); Save.Coins += 500; Save.Unlock(15); old = CloudSave.Pack(); }
            Wipe(keys); Fresh(true); Wait(1f);
            Check("with the number, Google is asked who plays", google.asked == 1 && !GoogleSave.SignedIn && !CloudSave.Switch && CloudSave.CanSignIn && google.syncs.Count == 1);
            google.news.Enqueue("1|found|" + old); google.news.Enqueue("1|open|"); Wait(1f);
            Check("after a reinstall the phone's own copy brings it all back", found == 1 && Save.Coins == 500 && Save.Unlocked == 15 && google.writes.Count == 1 && google.writes[0].copy.Contains("500"));
            google.news.Enqueue("1|kept|"); google.news.Enqueue("0|in|player-1"); Wait(1f);
            Check("signed in, the games copy is read and written too", GoogleSave.SignedIn && CloudSave.Switch && !CloudSave.CanSignIn && Last().games && Last().seen == "");
            google.news.Enqueue(Last().number + "|kept|"); Wait(1f);
            closed = 0; Purchases.Arrived(new[] { one.id }, "g4", () => closed++); var two = google.syncs.GetRange(google.syncs.Count - 2, 2);
            Check("a purchase goes to both places", two[0].games != two[1].games);
            google.news.Enqueue(two[0].number + "|kept|"); Wait(1f); int half = closed; google.news.Enqueue(two[1].number + "|kept|"); Wait(1f);
            Check("and waits for both", half == 0 && closed == 1);

            // the game goes to the background, then comes back
            Save.Coins += 5; before = google.syncs.Count; CloudSave.Push();
            Check("what is new goes out when the game leaves the screen", google.syncs.Count == before + 2 && Last().copy.Contains(Save.Coins.ToString()));
            google.news.Enqueue(google.syncs[before].number + "|kept|"); google.news.Enqueue(google.syncs[before + 1].number + "|kept|"); Wait(1f);
            now += 300f; before = google.syncs.Count; CloudSave.Back(); google.news.Enqueue("0|in|player-1"); Wait(1f);
            Check("back after a while it looks whether another phone has played", google.syncs.Count == before + 2);
            foreach (var s in google.syncs.GetRange(before, 2)) google.news.Enqueue(s.number + "|kept|"); Wait(1f);

            // somebody else's account on the same phone
            CloudSave.Back(); google.news.Enqueue("0|in|player-2"); Wait(1f); before = google.syncs.Count; Save.Coins += 5; Wait(30f);
            Check("another account does not quietly get this progress", !GoogleSave.SignedIn && !CloudSave.Switch && google.syncs.GetRange(before, google.syncs.Count - before).TrueForAll(s => !s.games));
            foreach (var s in google.syncs.GetRange(before, google.syncs.Count - before)) google.news.Enqueue(s.number + "|kept|");
            CloudSave.Switch = true; google.news.Enqueue("0|in|player-2"); Wait(1f);
            Check("until the player turns the switch on", google.tapped == 1 && GoogleSave.SignedIn && Last().games && Last().seen == "");

            // an answer that never comes, and the switch
            int stuck = Last().number; Wait(100f);
            Check("a copy without an answer is given up and tried again", google.left.Contains(stuck) && google.syncs.Exists(s => s.games && s.number > stuck));
            CloudSave.Switch = false; before = google.syncs.Count; Save.Coins += 5; now += 100f; CloudSave.Tick(); closed = 0; Purchases.Arrived(new[] { one.id }, "g5", () => closed++);
            Check("switched off, nothing leaves the phone and purchases close at once", !CloudSave.Switch && google.syncs.Count == before && closed == 1);
            CloudSave.GoogleForTests = null; GoogleSave.GamesForTests = false; GoogleSave.Forget();
        }

        /// <summary>A stand-in for AdMob that does only what it is told.</summary>
        sealed class FakeAd : DayAds.IProvider
        {
            public bool ready = true, broken;
            public int shown;
            public Action opened, closed;
            public bool Ready => ready;
            public void Show(Action open, Action close)
            {
                shown++; opened = open; closed = close;
                if (broken) throw new InvalidOperationException("no ad");
            }
            public void Tick() { }
        }

        static void CheckDayAds()
        {
            Check("no ad in the first three days", !DayAds.Due(1, 1) && !DayAds.Due(1, 2) && !DayAds.Due(3, 3) && !DayAds.Due(3, 4) && !DayAds.Due(2, 4));
            Check("an ad may follow every day from the fourth, won or lost", DayAds.Due(4, 4) && DayAds.Due(4, 5) && DayAds.Due(56, 56));
            Check("an old day played again is no longer a first day", DayAds.Due(1, 5) && DayAds.Due(3, 20));

            var provider = DayAds.Provider; bool quiet = AudioListener.pause;
            try
            {
                const float dt = 1f / 30f;
                int Steps(AdBreak b, float seconds, bool tapped = false)
                {
                    int n = 0;
                    for (float t = 0f; t < seconds; t += dt) { n++; if (b.Step(dt, tapped)) return n; }
                    return -1;
                }
                DayAds.Provider = null;
                Check("no ads set up: none is ready", !DayAds.Ready);

                var fake = new FakeAd(); DayAds.Provider = fake;
                var ad = new AdBreak();
                Check("the ad waits for the fingers to leave the result", Steps(ad, AdBreak.Settle - .1f, true) == -1 && fake.shown == 0 && !AudioListener.pause);
                Steps(ad, .2f);
                Check("one ad, in silence", fake.shown == 1 && AudioListener.pause);
                fake.opened();
                Check("the game waits while the ad is open", Steps(ad, 90f) == -1 && fake.shown == 1);
                fake.closed();
                Check("the sound is back and the game goes on after the ad", !AudioListener.pause && ad.Step(dt, false));
                fake.closed();
                Check("a second close changes nothing", !AudioListener.pause && ad.Step(dt, false) && fake.shown == 1);

                fake = new FakeAd { broken = true }; DayAds.Provider = fake;
                ad = new AdBreak();
                Check("an ad that fails does not stop the game", Steps(ad, 1f) > 0 && !AudioListener.pause);

                fake = new FakeAd(); DayAds.Provider = fake;
                ad = new AdBreak();
                Check("an ad that never opens is given up", Steps(ad, AdBreak.Settle + AdBreak.GiveUp - .5f, true) == -1 && Steps(ad, 1f) > 0 && !AudioListener.pause);

                fake = new FakeAd(); DayAds.Provider = fake;
                ad = new AdBreak(); Steps(ad, 1f); fake.opened();
                Check("a tap gets past an ad that closed without a word", ad.Step(dt, true) && !AudioListener.pause);

                fake = new FakeAd { ready = false }; DayAds.Provider = fake;
                ad = new AdBreak();
                Check("an ad that is gone by then is skipped", Steps(ad, 1f) > 0 && fake.shown == 0 && !AudioListener.pause);
            }
            finally { DayAds.Provider = provider; AudioListener.pause = quiet; }

            var noon = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            Check("an ad is thrown away before its hour is up", AdTiming.Fresh(noon, noon.AddMinutes(54)) && !AdTiming.Fresh(noon, noon.AddMinutes(56)) && !AdTiming.Fresh(noon, noon.AddMinutes(-1)));
            Check("failures wait longer each time, ten minutes at most", AdTiming.RetryAfter(1) == 15f && AdTiming.RetryAfter(2) == 30f && AdTiming.RetryAfter(3) == 60f && AdTiming.RetryAfter(50) == 600f);
            foreach (bool android in new[] { true, false })
            {
                string app = AdIds.App(android), unit = AdIds.Interstitial(android);
                Check("ad ids belong together, " + (android ? "Android" : "iPhone"), app.Contains("~") && unit.Contains("/") && app.Split('~')[0] == unit.Split('/')[0]);
                Check("the videos' ids belong to the same app, " + (android ? "Android" : "iPhone"), AdIds.Video(android) != unit && AdIds.Video(android).Split('/')[0] == unit.Split('/')[0]);
                Check("test ads until the store build, " + (android ? "Android" : "iPhone"), AdIds.Real(android) != app.StartsWith("ca-app-pub-3940256099942544", StringComparison.Ordinal));
            }
        }

        static long _upgradeNow;

        static bool BuyAndWait(Upgrades.Def d)
        {
            if (!Upgrades.Buy(d)) return false;
            if (Upgrades.Pending(d)) { _upgradeNow += Upgrades.Remaining(d); Upgrades.CompleteAll(); }
            return true;
        }

        /// <summary>Portions and seconds of a station at a step; at -1, as the save has it now.</summary>
        static (int stock, float time) Station(string key, int step)
        {
            if (step >= 0) Upgrades.Set(key, step);
            switch (key)
            {
                case "up_plates": return (Upgrades.TeaBatch, Upgrades.TeaTime);
                case "up_egg": return (Upgrades.BoilBatch, Upgrades.BoilTime);
                case "up_falafel": return (Upgrades.TaameyaHold, Upgrades.TaameyaTime(4.2f));
                case "up_fpan": return (Upgrades.FriesBatch, Upgrades.FriesTime);
                case "up_foul": return (Upgrades.FoulCapacity, Upgrades.FoulRefillTime);
                default: return (Upgrades.GreensCapacity, Upgrades.GreensRefillTime);
            }
        }

        /// <summary>What ranks 1 to 3 gave in 0.8.4, the last build with the old market.</summary>
        static (int stock, float time) OldStation(string key, int rank)
        {
            switch (key)
            {
                case "up_plates": return (rank >= 2 ? 2 : 1, rank == 3 ? 1.5f : 2.3f);
                case "up_egg": case "up_falafel": return (2 + Mathf.Min(2, rank), new[] { 0f, 3.9f, 3.6f, 2.5f }[rank]);
                case "up_fpan": return (2 + Mathf.Min(2, rank), new[] { 0f, 3.2f, 3f, 1.85f }[rank]);
                case "up_foul": return (5 + Mathf.Min(2, rank), rank == 3 ? 1.4f : 2.5f);
                default: return (3 + Mathf.Min(2, rank), rank == 3 ? 1f : 2f);
            }
        }

        static bool Rich(Func<bool> act) { Save.Coins = 5000; return act(); }

        static void CheckUpgrades()
        {
            _upgradeNow = 1700000000;
            Upgrades.NowOverride = () => _upgradeNow;
            Upgrades.SetAll(0);
            // What a new player finds at the cart (Ahmed, 1 Jan 2027: two eggs, two fries, two falafel at first).
            Check("a new kitchen is small", Upgrades.TeaBatch == 1 && Upgrades.BoilBatch == 2 && Upgrades.FriesBatch == 2
                && Upgrades.TaameyaHold == 2 && Upgrades.FoulCapacity == 4 && Upgrades.GreensCapacity == 2);
            foreach (var d in Upgrades.All)
            {
                Check("five steps of " + d.key, d.prices.Length == Upgrades.Steps);
                for (int i = 1; i < d.prices.Length; i++) Check("dearer step " + i + " of " + d.key, d.prices[i] > d.prices[i - 1]);
                // never both at once, never neither: that is what makes the ladder gradual, and what its words promise
                for (int step = 0; step < Upgrades.Steps; step++)
                {
                    var (stock, time) = Station(d.key, step); var (more, faster) = Station(d.key, step + 1);
                    Check("one thing better at step " + (step + 1) + " of " + d.key, (more == stock + 1 && Mathf.Approximately(time, faster)) || (more == stock && faster < time - .2f));
                }
                string card = Game.ShopCard(d.key);
                for (int step = 0; step <= Upgrades.Steps; step++) Check("market line " + card + " " + step, Game.Load("Kit/w_st_up_" + card + "_" + step) != null);
                // whatever the old market sold is still there, at least as good
                for (int rank = 1; rank <= 3; rank++)
                {
                    Upgrades.Set(d.key, 0); PlayerPrefs.SetInt("maeda." + d.key, rank);
                    var (stock, time) = Station(d.key, -1); var (had, took) = OldStation(d.key, rank);
                    Check("old rank " + rank + " of " + d.key + " is kept", stock >= had && time <= took + .001f);
                }
                Upgrades.Set(d.key, 0);
            }
            for (int step = 0; step <= Upgrades.Steps; step++) Check("stars for step " + step, Game.Load("Kit/steps_" + step) != null);
            Check("market closed-card line", Game.Load("Kit/w_st_from_day") != null && Game.Load("Kit/lock") != null);

            var kettle = Upgrades.Find("up_plates"); var fries = Upgrades.Find("up_fpan"); var egg = Upgrades.Find("up_egg"); var falafel = Upgrades.Find("up_falafel");
            int one = kettle.prices[0], two = kettle.prices[1], three = kettle.prices[2];
            Save.Coins = 1000;
            PlayerPrefs.SetInt("maeda.unlocked", 1);
            Check("nothing is sold for food that has not come yet", !Upgrades.Open(kettle) && !Upgrades.Buy(kettle) && !Upgrades.Buy(egg) && !Upgrades.Buy(falafel) && Save.Coins == 1000);
            Check("the fries pan can be upgraded after the first day", Upgrades.Open(fries) && Upgrades.Buy(fries) && Save.Coins == 1000 - one);
            foreach (var d in Upgrades.All)
            {
                var def = LevelDef.Get(d.openAt); var before = d.openAt > 1 ? LevelDef.Get(d.openAt - 1) : null;
                bool Has(LevelDef l) => d.key == "up_plates" ? l.tea : d.key == "up_egg" ? l.eggs : d.key == "up_falafel" ? l.taameya : d.key == "up_greens" ? l.n >= 3 : true;
                Check("sold from the day it arrives " + d.key, Has(def) && (before == null || !Has(before)));
            }
            PlayerPrefs.SetInt("maeda.up_egg", 2);
            Check("a card that was paid for stays open", Upgrades.Open(egg));
            Upgrades.SetAll(0); Save.Coins = 1000;
            PlayerPrefs.SetInt("maeda.unlocked", LevelDef.Total);
            Check("kettle begins with one cup", Upgrades.TeaBatch == 1);
            Check("first kettle step is instant and boils faster", Upgrades.Buy(kettle) && !Upgrades.Pending(kettle) && Upgrades.Level("up_plates") == 1 && Save.Coins == 1000 - one);
            Check("second kettle step begins a one-minute wait", Upgrades.Buy(kettle) && Upgrades.Level("up_plates") == 1
                && Upgrades.Pending(kettle) && Upgrades.Remaining(kettle) == 60 && Save.Coins == 1000 - one - two);
            _upgradeNow += 59;
            Check("unfinished upgrade cannot complete early", !Upgrades.Complete(kettle) && Upgrades.Remaining(kettle) == 1);
            _upgradeNow++;
            Check("finished upgrade completes after offline time", Upgrades.Complete(kettle) && Upgrades.Level("up_plates") == 2 && !Upgrades.Pending(kettle));
            Check("third kettle step begins a two-minute wait", Upgrades.Buy(kettle) && Upgrades.Remaining(kettle) == 120 && Save.Coins == 1000 - one - two - three);
            // The page's ladder (src/economy.ts skipCost): two minutes left is the middle band, 100, plus the 50 rank fee.
            Check("skip cost follows remaining time", Upgrades.SkipCost(kettle) == 150);
            _upgradeNow -= 100;
            Check("clock rewind stays in the ladder", Upgrades.SkipCost(kettle) == 200);
            _upgradeNow += 100;
            Save.Coins = 10;
            Check("skip cannot spend unavailable coins", !Upgrades.Buy(kettle) && Upgrades.Pending(kettle) && Save.Coins == 10);
            Save.Coins = 455;
            Check("coin skip completes the upgrade once", Upgrades.Buy(kettle) && !Upgrades.Pending(kettle) && Upgrades.TeaBatch == 2 && Save.Coins == 305);
            Check("last two kettle steps boil faster still", Rich(() => BuyAndWait(kettle) && BuyAndWait(kettle)) && Upgrades.TeaBatch == 2 && Mathf.Approximately(Upgrades.TeaTime, 1.5f));
            int left = Save.Coins;
            Check("a finished kettle cannot charge again", !Upgrades.Buy(kettle) && Save.Coins == left);
            Check("completed upgrade writes synced timer tombstones", PlayerPrefs.GetInt("maeda.step.plates.until", -1) == 0
                && PlayerPrefs.GetInt("maeda.step.plates.target", -1) == 0
                && CloudSave._keys.ContainsKey("maeda.step.plates.until") && CloudSave._keys.ContainsKey("maeda.step.plates.target"));
            PlayerPrefs.SetInt("maeda.step.plates", 99);
            Check("the step is bounded", Upgrades.Level("up_plates") == Upgrades.Steps && Upgrades.TeaBatch == 2);
            PlayerPrefs.SetInt("maeda.step.plates", 0); PlayerPrefs.SetInt("maeda.up_plates", 99);
            Check("an old rank is bounded", Upgrades.Level("up_plates") == Upgrades.Steps);
            Upgrades.SetAll(0);
            Save.Coins = 1000;
            Check("second fries step starts waiting", Upgrades.Buy(fries) && Upgrades.Buy(fries) && Upgrades.Pending(fries));
            left = Save.Coins; _upgradeNow += 60;
            Check("tapping an expired timer does not buy the next step", Upgrades.Buy(fries) && Upgrades.FriesBatch == 3 && !Upgrades.Pending(fries) && Save.Coins == left);
            Check("four portions have cooking and ready artwork", Game.Load("Web/batch_friesr4") != null && Game.Load("Web/batch_falafelc4") != null && Game.Load("Web/batch_falafelr4") != null);
            // saves from before the web's market: a pot, an egg plate, a pan and a falafel plate sold apart
            Upgrades.SetAll(0); PlayerPrefs.SetInt("maeda.up_boil", 1); Save.Coins = 1000;
            Check("an old egg pot goes on from its step", Upgrades.BoilBatch == 3 && Upgrades.Level("up_egg") == 2 && Upgrades.Buy(egg) && Upgrades.Pending(egg) && Save.Coins == 1000 - three);
            _upgradeNow += 120;
            Check("and the next step finishes", Upgrades.Complete(egg) && Upgrades.Level("up_egg") == 3);
            PlayerPrefs.SetInt("maeda.up_eggplate", 1);
            Check("legacy egg capacity is preserved", Upgrades.BoilBatch == 4);
            PlayerPrefs.SetInt("maeda.up_boil.target", 2);
            Check("paid legacy egg timer keeps its speed", Upgrades.BoilBatch == 4 && Mathf.Approximately(Upgrades.BoilTime, 2.5f));
            PlayerPrefs.SetInt("maeda.up_tplate", 2);
            Check("legacy falafel portions are preserved", Upgrades.TaameyaHold == 4);
            PlayerPrefs.SetInt("maeda.up_tpan.target", 2);
            Check("paid legacy fast pan remains as fast", Upgrades.TaameyaHold == 4 && Mathf.Approximately(Upgrades.TaameyaTime(4.2f), 2.1f));
            Upgrades.SetAll(0);
            PlayerPrefs.SetInt("maeda.up_foul", 1); PlayerPrefs.SetInt("maeda.up_foul.target", 2); PlayerPrefs.SetInt("maeda.up_foul.until", int.MaxValue);
            Check("a timer that ran in the old market is delivered", Upgrades.FoulCapacity == 7 && !Upgrades.Pending(Upgrades.Find("up_foul")));
            Upgrades.SetAll(0);
            var greens = Upgrades.Find("up_greens");
            Save.Coins = 0;
            Check("unaffordable upgrade does not start a timer", !Upgrades.Buy(greens) && !Upgrades.Pending(greens) && Upgrades.GreensCapacity == 2 && Save.Coins == 0);
            Save.Coins = 1000;
            Check("the last fifteen seconds can be skipped for free", Upgrades.Buy(falafel) && Upgrades.Buy(falafel) && Upgrades.Pending(falafel));
            left = Save.Coins; _upgradeNow += 45;
            Check("free skip finishes the step", Upgrades.SkipCost(falafel) == 0 && Upgrades.Buy(falafel) && !Upgrades.Pending(falafel) && Save.Coins == left);
            Upgrades.SetAll(0);
            Check("upgrade timer labels exist", Game.Load("Text/btn_upgrade_skip") != null
                && Game.Load("Text/btn_upgrade_wait") != null);
            Check("web shop insufficient-coins hint", Game.Load("Text/shop_need_coins") != null);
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
            Upgrades.SetAll(0);
            int paid = pot.prices[0] + pot.prices[1];
            Check("cloud timer setup", Upgrades.Buy(pot) && Upgrades.Buy(pot) && Upgrades.Pending(pot));
            string pending = CloudSave.Pack();
            Upgrades.Set("up_foul", 0);
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(pending);
            Check("cloud restores a pending upgrade", Upgrades.Level("up_foul") == 1 && Upgrades.Pending(pot)
                && Upgrades.Remaining(pot) == 60 && Save.Coins == 500 - paid);
            _upgradeNow += 60;
            Check("cloud-restored timer finishes", Upgrades.Complete(pot) && Upgrades.Level("up_foul") == 2);
            string finished = CloudSave.Pack();
            PlayerPrefs.SetInt("maeda.step.foul.target", 2);
            PlayerPrefs.SetInt("maeda.step.foul.until", int.MaxValue);
            PlayerPrefs.SetString("maeda.cloud.stamp", "0");
            CloudSave.Merge(finished);
            Check("cloud completion clears stale pending state", !Upgrades.Pending(pot)
                && PlayerPrefs.GetInt("maeda.step.foul.target", -1) == 0 && PlayerPrefs.GetInt("maeda.step.foul.until", -1) == 0);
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
            foreach (string key in new[] { "btn_cloud_settings" })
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
            Check("day music alternates between shifts", Sound.NextTheme(0) == 1
                && Sound.NextTheme(1) == 2 && Sound.NextTheme(2) == 1);
            Check("Cairo ambience alternates between shifts", Sound.NextStreet(0) == 1 && Sound.NextStreet(1) == 0);
            foreach (string name in new[] { "khan", "garden" })
            {
                var ambience = Resources.Load<AudioClip>("Audio/Ambience/" + name);
                Check("Cairo street ambience " + name, ambience != null && ambience.length > 20f);
            }
            foreach (string part in new[] { "burner", "pipe", "back_0", "back_5", "front_0", "front_5" })
                Check("stove picture " + part, Game.Load("Kit/stove_" + part) != null);
            foreach (string part in new[] { "counter", "stool", "host_robe", "w_ls_tea", "w_ls_wait_tea", "w_no_boil" })
                Check("table picture " + part, Game.Load("Kit/" + part) != null);
            foreach (string key in new[] { "fries", "falafel", "egg" })
                for (int n = 1; n <= 8; n++) Check("big dish " + key + " " + n, Game.Load("Kit/heap_" + key + "_" + n) != null);
            var eggPlate = Game.Load(Item.MakeDish(DishKind.Eggs, 1).DishSprite("food"));
            Check("the boiled egg lies in the middle of its plate", eggPlate != null && eggPlate.name == "plate_egg"
                && ((Vector2)eggPlate.bounds.center).magnitude < .01f);
            Check("the menus take turns between two tracks", Sound.MenuTrack(0) == "menu" && Sound.MenuTrack(1) == "menu2"
                && Sound.MenuTrack(2) == "menu");
            foreach (string name in new[] { "day1", "day2", "menu", "menu2" })
            {
                var track = Resources.Load<AudioClip>("Audio/Music/" + name);
                Check("music track " + name, track != null && track.length > 20f);
            }
            Check("one frying loop ducks under speech and stops on pause",
                Mathf.Approximately(Game.FryLoopLevel(true, true, true, false), .22f)
                && Mathf.Approximately(Game.FryLoopLevel(true, false, true, true), .065f)
                && Game.FryLoopLevel(false, true, true, false) == 0f
                && Game.FryLoopLevel(true, false, false, false) == 0f);
            Check("burn warning ticks once at four seconds remaining",
                Game.CrossesBurnWarning(13.4f, 13.6f, Upgrades.BurnTime) && !Game.CrossesBurnWarning(13.6f, 13.7f, Upgrades.BurnTime)
                && !Game.CrossesBurnWarning(17.4f, 17.5f, Upgrades.BurnTime));
            foreach (string name in new[] { "step0", "step1", "step2", "eggs", "splat_ahmed", "leaf", "serve", "place", "burnt", "button", "coin",
                "ready", "lose", "win", "unlock", "trash", "wrong", "tick", "cut", "combo_3", "fry_loop", "boil", "kettle", "oil",
                "breadSnap", "leaf", "slice", "squeeze", "crisp", "pour", "glass", "whistle" })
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
            Check("audio channels start at full volume", Sound.Volume(Sound.Channel.Music) == 100 && Sound.Volume(Sound.Channel.Voice) == 100);
            Sound.SetVolume(Sound.Channel.Voice, 42, false);
            Sound.SetVolume(Sound.Channel.Street, 120, false);
            Sound.SetVolume(Sound.Channel.Effects, -10, false);
            Check("audio volumes are independent and bounded", Sound.Volume(Sound.Channel.Voice) == 42
                && Sound.Volume(Sound.Channel.Street) == 100 && Sound.Volume(Sound.Channel.Effects) == 0
                && Sound.Volume(Sound.Channel.Music) == 100);
            foreach (string key in new[] { "btn_volume" })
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
            foreach (string key in new[] { "btn_more_audio" })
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
            foreach (string label in new[] { "btn_weekly", "btn_finish_preview", "btn_finish_apply", "weekly_prize_earned" })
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
            foreach (var key in new[] { "btn_expand_menu", "expansion_locked", "btn_expand_cart", "btn_shrink_cart", "reserve_empty", "reserve_boiling", "reserve_full" })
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
            Check("morning rush shortens return gap", Mathf.Approximately(LevelDef.Get(26).ReturnGap(0), .5f));
            Check("bus crowd eases after eight meals", Mathf.Approximately(LevelDef.Get(30).ReturnGap(7), .25f)
                && Mathf.Approximately(LevelDef.Get(30).ReturnGap(8), LevelDef.Get(30).spawnGap));
            Check("ramadan and workshop days", LevelDef.Get(40).occasion == Occasion.Ramadan
                && LevelDef.Get(44).occasion == Occasion.Workshop && LevelDef.Get(56).occasion == Occasion.Ramadan);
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
            foreach (var key in new[] { "btn_modes", "btn_endless", "btn_rush", "hud_endless", "hud_rush" })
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
            foreach (string key in new[] { "btn_book", "btn_book_prev", "btn_book_next", "btn_book_close" })
                Check("book interface " + key, Game.Load("Text/" + key) != null);
            Check("ready food waits about three times its cooking", Upgrades.BurnTime >= 16f && Upgrades.BurnTime <= 19f
                && Game.Load("Kit/dial_fire") != null);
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
            foreach (string key in new[] { "btn_receipt", "latin_dot" })
                Check("shift receipt artwork " + key, Game.Load("Text/" + key) != null);
            Check("web food prices", LevelDef.Code("foul").Price() == 9 && LevelDef.Code("mix").Price() == 14
                && LevelDef.Code("falafelAH").Price() == 13 && Item.Teas(1).Price() == 4 && Item.Featured("mint").Price() == 9);
            Check("a lost day names the most useful reason", Game.FailureTip(Rule.NoBurn, Aim.Coins, Fill.Fries, 1, 0, 3, true, .5f) == "rule_burn"
                && Game.FailureTip(Rule.None, Aim.Coins, Fill.Fries, 1, 0, 3, true, .5f) == "burn_fries"
                && Game.FailureTip(Rule.None, Aim.Coins, Fill.Taameya, 0, 0, 0, false, .5f) == "burn_falafel"
                && Game.FailureTip(Rule.None, Aim.Coins, 0, 1, 2, 0, true, .5f) == "tea"
                && Game.FailureTip(Rule.None, Aim.Coins, 0, 1, Upgrades.Steps, 2, true, .5f) == "lost"
                && Game.FailureTip(Rule.None, Aim.Likes, 0, 0, 0, 0, false, .5f) == "likes"
                && Game.FailureTip(Rule.None, Aim.Dishes, 0, 0, 0, 0, true, .5f) == "timeout"
                && Game.FailureTip(Rule.None, Aim.Coins, 0, 0, 0, 0, false, .9f) == "short"
                && Game.FailureTip(Rule.None, Aim.Coins, 0, 0, 0, 0, false, .3f) == "combo");
            foreach (string tip in new[] { "gift", "burn_fries", "burn_falafel", "tea", "timeout", "lost" })
                Check("failure advice artwork " + tip, Game.Load("Text/result_tip_" + tip) != null);
            Check("success advice explains the next star", Game.SuccessTip(0, 0) == "perfect" && Game.SuccessTip(0, 1) == "all_burn"
                && Game.SuccessTip(1, 1) == "no_burn" && Game.SuccessTip(1, 0) == "serve_all");
            Check("stars count the slips", Game.StarsFor(0, 0) == 3 && Game.StarsFor(1, 0) == 2 && Game.StarsFor(0, 1) == 2 && Game.StarsFor(2, 1) == 1);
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
            foreach (string key in new[] { "btn_leave_retry", "btn_leave_map", "btn_leave_continue" })
                Check("leave confirmation artwork " + key, Game.Load("Text/" + key) != null);
            Check("current orders can be added to the recipe book", LevelDef.Code("foulHLT").BookCode() == "foulHLT"
                && Item.Featured("mint").BookCode() == "special:mint" && Item.Teas(1).BookCode() == "tea");
            foreach (string key in new[] { "btn_help", "btn_pause_book", "help_0", "help_1", "help_2", "help_3", "help_4", "help_5" })
                Check("how-to-play artwork " + key, Game.Load("Text/" + key) != null);
            Check("the plate itself serves when it is ready, and selects otherwise",
                Game.PlateTapServes(true, true, true)
                && !Game.PlateTapServes(true, false, true)
                && !Game.PlateTapServes(true, true, false)
                && !Game.PlateTapServes(false, true, true));
            foreach (string key in new[] { "order-help-2", "order-help-gift-1" })
                Check("web customer order guide artwork " + key, Game.Load("Web/" + key) != null);
            Check("coaching follows supply state", Game.SupplyGuide(2, 0f, "foul") == "foul"
                && Game.SupplyGuide(0, 0f, "tomato") == "refill"
                && Game.SupplyGuide(0, 1f, "lettuce") == "wait_fill");
            Check("coaching favors the most complete compatible sandwich",
                Game.HintProgress(LevelDef.Code("foulT"), LevelDef.Code("foulLT")) > Game.HintProgress(Item.Half(0), LevelDef.Code("foulLT"))
                && Game.HintProgress(LevelDef.Code("fries"), LevelDef.Code("foulLT")) == -1
                && Game.HintProgress(LevelDef.Code("foulA"), LevelDef.Code("mixA")) > 0);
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
            Check("a bowl comes before bread only while it is owed", Game.BowlFirst(1, 0, false) && Game.BowlFirst(1, 2, true)
                && !Game.BowlFirst(1, 1, false) && !Game.BowlFirst(0, 0, true));
            // Two orders that look alike cannot both be served: the bowl of ful used to borrow the sandwich's picture.
            var looks = new Dictionary<Sprite, string>(); var plated = new Dictionary<Sprite, string>();
            var menu = new List<string> { "bowl", "egg", "eggs", "eggsA", "foulEgg", "foulEggA", "foulEggH", "tea" };
            foreach (string food in new[] { "foul", "fries", "falafel", "mix" })
                foreach (string dress in new[] { "", "A", "H", "AH", "L", "T", "LT", "AL", "AT", "HL", "HT" }) menu.Add(food + dress);
            foreach (string code in menu)
            {
                var food = LevelDef.Code(code);
                var card = Game.Load(food.OrderSprite());
                Check("order card is its own picture " + code, card != null && !looks.ContainsKey(card));
                if (card != null) looks[card] = code;
                if (food.kind == Kind.Tea) continue;
                var plate = Game.Load(food.kind == Kind.Half ? food.HalfSprite() : food.DishSprite("food"));
                Check("plated food is its own picture " + code, plate != null && !plated.ContainsKey(plate));
                if (plate != null) plated[plate] = code;
            }
            Check("ful egg recipe", string.Join(",", Recipes.Steps(LevelDef.Code("foulEgg"))) == "bread,foul,egg");
            Check("tea recipe shows boiling and pouring", string.Join(",", Recipes.Steps(Item.Teas(1))) == "tea,pour"
                && Recipes.Art("pour") == "Web/tea");
            Check("recipe book selects the web preparation tips", Recipes.BookNote(LevelDef.Code("foul")) == "bread"
                && Recipes.BookNote(LevelDef.Code("mix")) == "fried" && Recipes.BookNote(LevelDef.Code("foulEgg")) == "egg"
                && Recipes.BookNote(LevelDef.Code("bowl")) == "bowl" && Recipes.BookNote(Item.Teas(1)) == "tea"
                && Recipes.BookNote(Item.Featured("mint")) == "mint");
            foreach (string key in new[] { "arrow" })
                Check("web recipe book artwork " + key, Game.Load("Web/book-" + key) != null);
            Check("dressed falafel recipe", string.Join(",", Recipes.Steps(LevelDef.Code("falafelAHLT")))
                == "bread,falafel,lettuce,tomato,tahini,shatta");
            Check("receipts use layered sauce art with separate bottles", LevelDef.Code("mixH").ReceiptSprite() == "Sandwich/plate_mixH"
                && LevelDef.Code("falafelAH").ReceiptSprite() == "Sandwich/plate_falafelAH"
                && LevelDef.Code("foul").ReceiptSprite() == "Sandwich/ticket_foul");
            Check("featured tea recipe", string.Join(",", Recipes.Steps(Item.Featured("mint"))) == "tea,special:mint");
            Check("featured empty plate recipe", string.Join(",", Recipes.Steps(Item.Featured("pickles"))) == "plate,special:pickles");
            Check("featured ful recipe", string.Join(",", Recipes.Steps(Item.Featured("alex"))) == "plate,foul,special:alex");
            foreach (string step in new[] { "bread", "foul", "fries", "egg", "falafel", "tomato", "lettuce", "tahini", "shatta", "tea", "plate" })
                Check("recipe ingredient " + step, Game.Load(Recipes.Art(step)) != null);
            Check("recipe help panel art", Game.Load("Text/recipe_badge") != null);
        }

        static void CheckCustomerCanvas()
        {
            // every customer has a sheet, and every part the figure asks for lies inside it
            bool sheets = true, inside = true;
            for (int id = 0; id < GaitRig.People; id++)
            {
                var sheet = Game.Load("Guest/g" + id);
                if (sheet == null) { sheets = false; continue; }
                for (int view = 0; view < 3; view++)
                    for (int part = 0; part < (view == 0 ? 8 : 4); part++)
                        inside &= GuestParts.All.TryGetValue(id * 24 + view * 8 + part, out var p) && p.x >= 0 && p.y >= 0
                            && p.x + p.w <= sheet.texture.width && p.y + p.h <= sheet.texture.height;
            }
            Check("every customer has a sheet of parts", sheets);
            Check("every part lies inside its sheet", inside);
            GaitPose Pose(float thanks = -1f, float anger = -1f, float yaw = 0f, float effort = 0f, float step = 0f)
                => GaitPose.At(new GaitPose.Input { id = 3, clock = 2f, speech = -1f, greet = -1f, thanks = thanks, anger = anger, yaw = yaw, effort = effort, step = step });
            var fed = Pose(thanks: .3f); var cross = Pose(anger: .3f); var walks = Pose(yaw: 1f, effort: 1f, step: .25f); var stands = Pose();
            Check("a fed customer smiles and stays put, arms down", fed.face == 1 && Mathf.Abs(fed.backArm) < 5f && Mathf.Abs(fed.frontArm) < 5f && Mathf.Abs(fed.hipY) < 1f);
            Check("a customer who gives up looks angry", cross.face == 2 && Mathf.Abs(cross.backArm) < 60f);
            Check("walking is seen from the side with the arms swinging", walks.view == 2 && Mathf.Abs(walks.backArm) > 10f && stands.view == 0 && Mathf.Abs(stands.backArm) < 5f);
            Check("the middle of the counter fills first", Game.FillOrder(4)[0] == 1 && Game.FillOrder(3)[0] == 1 && Game.FillOrder(2).Length == 2);
        }

        static void CheckOrders()
        {
            foreach (string path in new[] { "rays", "table", "hero", "brand", "pot", "basket", "tea", "play", "levels", "shop", "journal", "decorate", "spark", "steam", "icon" })
                Check("web home artwork " + path, Game.Load("Web/home-" + path) != null);
            Check("web home day label", Game.Load("Kit/home_day") != null && Game.Load("Kit/home_play") != null);
            foreach (int day in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 14, 16, 17, 19, 20, 21, 22, 25, 28, 31, 34, 37, 40, 43, 46, 49, 53 })
            {
                var example = LevelDef.Get(day).PreviewOrder(day == 8 || day == 10 ? 1 : 0);
                var steps = Recipes.Steps(example);
                bool illustrated = steps.Count > 0;
                foreach (string step in steps)
                {
                    string art = Recipes.Art(step);
                    if (art == null || Game.Load(art) == null) illustrated = false;
                }
                Check("lesson recipe has complete artwork " + day, illustrated);
            }
            var previewLevel = LevelDef.Get(2);
            var preview = previewLevel.PreviewOrder(0);
            var firstOrder = previewLevel.RandomOrder();
            Check("lesson preview does not consume first order", preview != null && firstOrder.Count > 0 && preview.Same(firstOrder[0]));
            var charityPreview = LevelDef.Get(8).PreviewOrder(1);
            Check("charity lesson shows the free ful sandwich", charityPreview != null && charityPreview.Same(Item.Half(Fill.Foul)));
            foreach (string name in new[] { "perfect", "good", "final", "lose", "star-empty", "star-full", "smile", "coin" })
                Check("web result artwork " + name, Game.Load("Web/result-" + name) != null);
            foreach (string path in new[] { "Web/host_blink", "Web/host_blink_half", "Kit/mood_dots", "Kit/mood_heart", "Kit/mood_sweat", "Kit/mood_angry", "Text/btn_privacy", "UI/icon_heart",
                "Characters/AmIbrahim/Outfits/red/am_ibrahim_stand" })
                Check("legacy LFS artwork " + path, Game.Load(path) != null);
            var voices = Resources.LoadAll<AudioClip>("Audio/Voices/People");
            Check("recorded cast imported", voices.Length >= 54);
            Check("complete burn warning recording imported", Resources.Load<AudioClip>("Audio/Voices/Uncle/ya_sater_ya_rab") != null);
            Check("level win recording imported", Resources.Load<AudioClip>("Audio/Voices/Uncle/madad_win") != null);
            Check("hold to clear plate artwork imported", Game.Load("Text/hold_discard") != null);
            foreach (string key in new[] { "btn_coach", "btn_skip_coach" })
                Check("guided lesson artwork " + key, Game.Load("Text/" + key) != null);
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
            var mix = Game.TakePortion(Fill.Taameya, LevelDef.Code("foulT"), true, true, ref stock);
            Check("falafel goes onto ful with tomato", mix != null && mix.Same(LevelDef.Code("mixT")) && stock == 1);
            var random = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(414);
                bool valid = true, ladder = true;
                for (int day = 1; day <= LevelDef.Total; day++)
                {
                    var def = LevelDef.Get(day);
                    valid &= def.total == 5 + Math.Min(day, 28) / 2;
                    valid &= def.target > 0 && def.slots >= 2 && def.slots <= 4;
                    // the kitchen is learnt before rules, rules before clocks, and a day never asks for more than comes
                    ladder &= day >= 10 || def.rule == Rule.None;
                    ladder &= day >= 15 || def.clock == 0f;
                    ladder &= day >= 33 || def.clock == 0f || def.rule == Rule.None;
                    ladder &= def.aim == Aim.Coins || def.clock > 0f || def.target <= (def.aim == Aim.Likes ? def.total : def.total + 6);
                    ladder &= def.clock == 0f || def.visitor != Visitor.Gift;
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
                Check("the days climb in order: goals, rules, clocks, then both", ladder);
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
            // the sauces (Ahmed, 2 Jan 2027): apart on the table, each with room for a thumb, and a line of their own on the sandwich
            Rect tahini = Game.SauceTap(Topping.Tahini), shatta = Game.SauceTap(Topping.Shatta), lettuce = Game.GreensTap(Topping.Lettuce), tomato = Game.GreensTap(Topping.Tomato);
            foreach (var (name, area, x) in new[] { ("tahini", tahini, Game.TahiniX), ("shatta", shatta, Game.ShattaX) })
                Check(name + " has room for a thumb around its bottle", area.width >= 43f && area.height >= 43f && x - area.xMin > 20f && area.xMax - x > 20f);
            Check("the sauces are far apart", shatta.xMin - tahini.xMax > 43f);
            Check("no tap area in the back row covers another", lettuce.xMax <= tahini.xMin && tahini.xMax <= tomato.xMin && tomato.xMax <= shatta.xMin);
            foreach (string line in new[] { "A", "H", "AEgg", "HEgg" })
                Check("sauce line " + line, Game.Load("Sandwich/plate_line" + line) != null);
            Check("the chosen bottle's light and ring", Game.Load("Kit/bottle_glow") != null && Game.Load("Kit/bottle_place") != null);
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
