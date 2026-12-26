using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The market's upgrades, bought with the coins earned at the cart. The web game offers all six from day one.
    /// Prices, upgrade ranks and build times match the web game; old paid Unity benefits remain available.
    /// </summary>
    public static class Upgrades
    {
        public sealed class Def
        {
            public string key;
            public int[] prices;     // one per step
            public int openAt;       // shown in the market after this level is reached
            public string icon;
            public float iconScale;
        }

        // Every number in this file comes from the page, and these are the lines it comes from, so a change there
        // can be followed here instead of argued with a screenshot:
        //   src/economy.ts  prices = [65, 160, 320]          -> Def.prices
        //   src/economy.ts  seconds = [0, 90, 300]           -> Buy()'s instant-first, then 90, then 300
        //   src/economy.ts  extensionCost = 400              -> the cart expansion's price
        //   src/economy.ts  skipBands = [50, 100, 150], rankFee = 50 -> SkipCost()
        //   src/economy.ts  remaining()/complete()           -> Remaining() and Complete()
        //   src/equipment.ts times/base                      -> the kitchen's capacities and cook times below
        public static readonly Def[] All =
        {
            // Keep the old save key: previous buyers of the ineffective extra-plate upgrade get this benefit.
            new Def { key = "up_plates", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/kettle", iconScale = 0.8f },
            new Def { key = "up_egg", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/eggready", iconScale = 0.9f },
            new Def { key = "up_falafel", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/falafelone", iconScale = 0.72f },
            new Def { key = "up_fpan", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/friestwo", iconScale = 0.72f },
            new Def { key = "up_foul", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/pot", iconScale = 0.8f },
            new Def { key = "up_greens", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/tomatoes", iconScale = 0.8f },
        };

        // Older Unity builds sold pot capacity and speed separately. Include purchased and pending legacy
        // upgrades in the new rank so no paid benefit is lost, including after an old cloud save is merged.
        static int Legacy(string key) => Mathf.Max(PlayerPrefs.GetInt("maeda." + key, 0), PlayerPrefs.GetInt("maeda." + key + ".target", 0));
        public static int Level(string key)
        {
            int level = PlayerPrefs.GetInt("maeda." + key, 0);
            if (key == "up_egg")
            {
                int pot = Legacy("up_boil"), plate = Legacy("up_eggplate");
                level = Mathf.Max(level, pot >= 2 ? 3 : (pot > 0 ? 1 : 0) + (plate > 0 ? 1 : 0));
            }
            if (key == "up_falafel")
            {
                int speed = Legacy("up_tpan"), portions = Legacy("up_tplate");
                level = Mathf.Max(level, speed > 0 ? 3 : Mathf.Clamp(portions, 0, 2));
            }
            return Mathf.Clamp(level, 0, 3);
        }

        // Seconds since 2020 fit in PlayerPrefs' signed int for decades, and continue while the game is offline.
        const long Epoch = 1577836800L;
        internal static Func<long> NowOverride;
        static long Now => (NowOverride != null ? NowOverride() : DateTimeOffset.UtcNow.ToUnixTimeSeconds()) - Epoch;
        static string UntilKey(Def d) => "maeda." + d.key + ".until";
        static string TargetKey(Def d) => "maeda." + d.key + ".target";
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
            PlayerPrefs.SetInt("maeda." + d.key, target);
            ClearPending(d);
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        public static void CompleteAll() { foreach (var d in All) Complete(d); }

        public static bool Buy(Def d)
        {
            if (d == null || Save.Unlocked < d.openAt) return false;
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
                PlayerPrefs.SetInt("maeda." + d.key, lv + 1);
                ClearPending(d);
            }
            else
            {
                // The first upgrade is instant; later steps take 90 seconds and five minutes respectively.
                int duration = lv == 1 ? 90 : 300;
                PlayerPrefs.SetInt(TargetKey(d), lv + 1);
                PlayerPrefs.SetInt(UntilKey(d), (int)Math.Min(int.MaxValue, Now + duration));
            }
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        // what the kitchen reads
        // Ahmed's kettle: one cup a boil; the 1st and 3rd upgrades boil faster, the 2nd is a bigger kettle that pours two.
        public static int TeaBatch => Level("up_plates") >= 2 ? 2 : 1;
        public static float TeaTime => new[] { 3f, 2.3f, 2.3f, 1.5f }[Level("up_plates")];
        public static int BoilBatch => 2 + Mathf.Min(2, Level("up_egg"));
        public static float BoilTime => new[] { 4.2f, 3.9f, 3.6f, 2.5f }[Level("up_egg")];
        public static float TaameyaTime(float baseTime)
        {
            float current = new[] { 4.2f, 3.9f, 3.6f, 2.5f }[Level("up_falafel")] * baseTime / 4.2f;
            int legacySpeed = Legacy("up_tpan");
            // A formerly purchased half-time pan remains at least as fast as before.
            return legacySpeed >= 2 ? Mathf.Min(current, baseTime * .5f) : current;
        }
        public static int TaameyaHold => 2 + Mathf.Min(2, Level("up_falafel"));
        /// <summary>
        /// How long ready falafel or fries wait in the pan before they burn: the same on every day and with every pan,
        /// about three times the cooking. Measured on the grill timers of the game this one follows (16 to 19 seconds).
        /// </summary>
        public const float BurnTime = 17.5f;
        public static int FriesBatch => 2 + Mathf.Min(2, Mathf.Max(0, Level("up_fpan")));
        public static float FriesTime => new[] { 3.5f, 3.2f, 3f, 1.85f }[Mathf.Clamp(Level("up_fpan"), 0, 3)];
        public static int FoulCapacity => 5 + Mathf.Min(2, Mathf.Max(0, Level("up_foul")));
        public static float FoulRefillTime => Level("up_foul") >= 3 ? 1.4f : 2.5f;
        public static int GreensCapacity => 3 + Mathf.Min(2, Mathf.Max(0, Level("up_greens")));
        public static float GreensRefillTime => Level("up_greens") >= 3 ? 1f : 2f;
    }
}
