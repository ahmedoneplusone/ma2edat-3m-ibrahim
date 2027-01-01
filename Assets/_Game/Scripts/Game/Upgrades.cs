using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The market's upgrades, bought with the coins earned at the cart. Six things, five steps each (Ahmed, 1 Jan 2027:
    /// "2 for the eggs and fries and falafel at first then gradual upgrades"). More food and more speed take turns, so a
    /// kitchen that begins with two portions a pan reaches four only near the middle of the game. Until 0.8.4 there were
    /// three steps and the whole market was bought out by day 19 of 56. Docs/progression.md has the measurements.
    /// </summary>
    public static class Upgrades
    {
        public const int Steps = 5;

        public sealed class Def
        {
            public string key;
            public int[] prices = Prices;   // one per step
            public int openAt;              // the day its food first comes to the cart: nothing to sell before that
            public string icon;
            public float iconScale;
            string _save;
            /// <summary>Where the step is saved: maeda.step.plates, .egg, .falafel, .fpan, .foul, .greens.</summary>
            internal string save => _save ??= "maeda.step." + key.Substring(3);
        }

        static readonly int[] Prices = { 60, 150, 290, 500, 800 };

        public static readonly Def[] All =
        {
            // up_plates is the kettle: its old save key once sold an extra plate
            new Def { key = "up_plates", openAt = 2, icon = "Web/kettle", iconScale = 0.8f },
            new Def { key = "up_egg", openAt = 4, icon = "Web/eggready", iconScale = 0.9f },
            new Def { key = "up_falafel", openAt = 7, icon = "Web/falafelone", iconScale = 0.72f },
            new Def { key = "up_fpan", openAt = 1, icon = "Web/friestwo", iconScale = 0.72f },
            new Def { key = "up_foul", openAt = 1, icon = "Web/pot", iconScale = 0.8f },
            new Def { key = "up_greens", openAt = 3, icon = "Web/tomatoes", iconScale = 0.8f },
        };
        public static Def Find(string key) => Array.Find(All, d => d.key == key);

        // ---- what was bought before there were five steps

        // The old shop saved three ranks under maeda.up_*, and builds older still sold the pot, the egg plate and the pan
        // apart. Those keys are only read, never written: whatever was paid for, a timer still running included, counts as
        // the first of the new steps that is at least as good. Reading them each time keeps that true after an old cloud
        // save is merged in.
        // The names are put together once: the kitchen asks for its steps many times a frame.
        sealed class Old
        {
            readonly string _rank, _target;
            public Old(string key) { _rank = "maeda." + key; _target = _rank + ".target"; }
            public int Rank => Mathf.Max(PlayerPrefs.GetInt(_rank, 0), PlayerPrefs.GetInt(_target, 0));
            public void Forget() { PlayerPrefs.DeleteKey(_rank); PlayerPrefs.DeleteKey(_target); PlayerPrefs.DeleteKey(_rank + ".until"); }
        }
        static readonly Old OldPot = new Old("up_boil"), OldEggPlate = new Old("up_eggplate"), OldPan = new Old("up_tpan"), OldFalafelPlate = new Old("up_tplate");
        static readonly System.Collections.Generic.Dictionary<string, Old> OldRanks = new System.Collections.Generic.Dictionary<string, Old>();
        static readonly System.Collections.Generic.Dictionary<string, string> Saves = new System.Collections.Generic.Dictionary<string, string>();
        static Upgrades() { foreach (var d in All) { OldRanks[d.key] = new Old(d.key); Saves[d.key] = d.save; } }

        static int OldRank(string key)
        {
            int rank = OldRanks[key].Rank;
            if (key == "up_egg")
            {
                int pot = OldPot.Rank, plate = OldEggPlate.Rank;
                rank = Mathf.Max(rank, pot >= 2 ? 3 : (pot > 0 ? 1 : 0) + (plate > 0 ? 1 : 0));
            }
            if (key == "up_falafel")
            {
                int speed = OldPan.Rank, portions = OldFalafelPlate.Rank;
                rank = Mathf.Max(rank, speed > 0 ? 3 : Mathf.Clamp(portions, 0, 2));
            }
            return Mathf.Clamp(rank, 0, 3);
        }
        /// <summary>The new step that an old rank stands for. The kettle's second rank already poured two glasses, which is the third step now.</summary>
        internal static int FromOld(string key, int rank) => rank <= 0 ? 0 : rank == 1 ? 2 : rank == 2 ? (key == "up_plates" ? 3 : 4) : Steps;

        public static int Level(string key)
            => Mathf.Clamp(Mathf.Max(PlayerPrefs.GetInt(Saves[key], 0), FromOld(key, OldRank(key))), 0, Steps);

        /// <summary>For the tests, the review pictures and the balance bot: a kitchen with this step and no older purchases.</summary>
        public static void Set(string key, int step)
        {
            PlayerPrefs.SetInt(Saves[key], step);
            OldRanks[key].Forget();
            if (key == "up_egg") { OldPot.Forget(); OldEggPlate.Forget(); }
            if (key == "up_falafel") { OldPan.Forget(); OldFalafelPlate.Forget(); }
            ClearPending(Find(key));
        }
        public static void SetAll(int step) { foreach (var d in All) Set(d.key, step); }

        // Seconds since 2020 fit in PlayerPrefs' signed int for decades, and continue while the game is offline.
        const long Epoch = 1577836800L;
        internal static Func<long> NowOverride;
        static long Now => (NowOverride != null ? NowOverride() : DateTimeOffset.UtcNow.ToUnixTimeSeconds()) - Epoch;
        static string UntilKey(Def d) => d.save + ".until";
        static string TargetKey(Def d) => d.save + ".target";
        public static bool Pending(Def d) => d != null && PlayerPrefs.GetInt(TargetKey(d), 0) > Level(d.key);
        public static int Remaining(Def d) => !Pending(d) ? 0 : (int)Math.Max(0L, PlayerPrefs.GetInt(UntilKey(d), 0) - Now);
        // Ported, not re-derived: src/economy.ts skipBands / rankFee / skipCost. The page prices a rush off the
        // ladder the player is on - under 2:00 -> 50, up to 3:30 -> 100, above that -> 150 - and adds 50 for every
        // rank above the first, so deep upgrades never get cheap to rush. The last 15 seconds stay free. The Unity
        // side used to charge one coin per ten seconds, which is where the "7" on the skip button came from.
        public static readonly int[] SkipBands = { 50, 100, 150 };
        public const int SkipRankFee = 50;
        public static int SkipCost(Def d)
        {
            if (d == null) return 0;
            int left = Remaining(d);
            if (left <= 15) return 0;
            int band = left < 120 ? SkipBands[0] : left <= 210 ? SkipBands[1] : SkipBands[2];
            return band + SkipRankFee * Math.Max(0, Level(d.key) - 1);
        }

        internal static readonly int[] Builds = { 0, 60, 120, 210, 300 };

        static void ClearPending(Def d)
        {
            // Zeroes are synced tombstones: omitting a deleted key would revive an old timer on another device.
            PlayerPrefs.SetInt(UntilKey(d), 0);
            PlayerPrefs.SetInt(TargetKey(d), 0);
        }

        public static bool Complete(Def d)
        {
            if (d == null) return false;
            int level = Level(d.key), target = PlayerPrefs.GetInt(TargetKey(d), 0);
            if (target == 0) return false;
            if (target <= level || target != level + 1 || target > d.prices.Length)
            {
                ClearPending(d);
                CloudSave.Touch();
                PlayerPrefs.Save();
                return false;
            }
            if (Remaining(d) > 0) return false;
            PlayerPrefs.SetInt(d.save, target);
            ClearPending(d);
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        public static void CompleteAll() { foreach (var d in All) Complete(d); }

        /// <summary>Its food is at the cart already, or something of it was bought before there were days to wait for.</summary>
        public static bool Open(Def d) => d != null && (Save.Unlocked >= d.openAt || Level(d.key) > 0);

        public static bool Buy(Def d)
        {
            if (!Open(d)) return false;
            // A tap on an already-finished timer collects it; it must not also buy the following level.
            if (Complete(d)) return true;
            int lv = Level(d.key);
            if (lv < 0 || lv >= d.prices.Length) return false;
            bool skip = Pending(d);
            int cost = skip ? SkipCost(d) : d.prices[lv];
            if (Save.Coins < cost) return false;
            // Save the debit and the upgrade/timer together; Save.Coins would flush the debit immediately.
            PlayerPrefs.SetInt("maeda.coins", Save.Coins - cost);
            if (skip || lv == 0)
            {
                PlayerPrefs.SetInt(d.save, lv + 1);
                ClearPending(d);
            }
            else
            {
                // The first step is instant; the later ones take longer and longer, five minutes at most.
                int duration = Builds[Mathf.Min(lv, Builds.Length - 1)];
                PlayerPrefs.SetInt(TargetKey(d), lv + 1);
                PlayerPrefs.SetInt(UntilKey(d), (int)Math.Min(int.MaxValue, Now + duration));
            }
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        // ---- what the kitchen reads, by step 0 to 5. A step adds a portion or cuts the time, never both, and no step gives
        // less than the old rank it stands for (FromOld), so nobody's kitchen got worse with 0.9.
        static T At<T>(T[] table, string key) => table[Level(key)];
        static readonly int[] TeaCups = { 1, 1, 1, 2, 2, 2 }, Batch = { 2, 2, 3, 3, 4, 4 }, FoulPot = { 4, 5, 6, 6, 7, 7 }, Trays = { 2, 3, 4, 4, 5, 5 };
        static readonly float[] TeaBoil = { 3.6f, 2.9f, 2.3f, 2.3f, 1.9f, 1.5f }, PanTime = { 4.8f, 3.9f, 3.9f, 3.3f, 3.3f, 2.5f },
            FriesPan = { 4.2f, 3.2f, 3.2f, 2.7f, 2.7f, 1.85f }, FoulFill = { 2.5f, 2.5f, 2.5f, 1.9f, 1.9f, 1.4f }, TrayFill = { 2f, 2f, 2f, 1.5f, 1.5f, 1f };

        public static int TeaBatch => At(TeaCups, "up_plates");
        public static float TeaTime => At(TeaBoil, "up_plates");
        public static int BoilBatch => At(Batch, "up_egg");
        public static float BoilTime => At(PanTime, "up_egg");
        public static float TaameyaTime(float baseTime)
        {
            float current = At(PanTime, "up_falafel") * baseTime / 4.2f;
            // A formerly purchased half-time pan remains at least as fast as before.
            return OldPan.Rank >= 2 ? Mathf.Min(current, baseTime * .5f) : current;
        }
        public static int TaameyaHold => At(Batch, "up_falafel");
        /// <summary>
        /// How long ready falafel or fries wait in the pan before they burn: the same on every day and with every pan,
        /// about three times the cooking. Measured on the grill timers of the game this one follows (16 to 19 seconds).
        /// </summary>
        public const float BurnTime = 17.5f;
        public static int FriesBatch => At(Batch, "up_fpan");
        public static float FriesTime => At(FriesPan, "up_fpan");
        public static int FoulCapacity => At(FoulPot, "up_foul");
        public static float FoulRefillTime => At(FoulFill, "up_foul");
        public static int GreensCapacity => At(Trays, "up_greens");
        public static float GreensRefillTime => At(TrayFill, "up_greens");
    }
}
