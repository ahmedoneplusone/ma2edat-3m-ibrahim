using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The market's upgrades, bought with the coins earned at the cart. Each one shows up in the market once the
    /// thing it improves has been met in a level, so nothing is sold before the player knows what it is for.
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

        public static readonly Def[] All =
        {
            // Keep the old save key: previous buyers of the ineffective extra-plate upgrade get this benefit.
            new Def { key = "up_plates", prices = new[] { 65, 160, 320 }, openAt = 2, icon = "Web/kettle", iconScale = 0.8f },
            new Def { key = "up_egg", prices = new[] { 65, 160, 320 }, openAt = 4, icon = "Web/eggready", iconScale = 0.9f },
            new Def { key = "up_falafel", prices = new[] { 65, 160, 320 }, openAt = 9, icon = "Web/falafelone", iconScale = 0.72f },
            new Def { key = "up_fpan", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/friestwo", iconScale = 0.72f },
            new Def { key = "up_foul", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/pot", iconScale = 0.8f },
            new Def { key = "up_greens", prices = new[] { 65, 160, 320 }, openAt = 3, icon = "Web/tomatoes", iconScale = 0.8f },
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
        public static int SkipCost(Def d) => Math.Max(0, (Remaining(d) - 15 + 9) / 10);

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
        public static int TeaBatch => 2 + Mathf.Clamp(Level("up_plates"), 0, 2);
        public static float TeaTime => Level("up_plates") >= 3 ? 1.8f : 3f;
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
        public static float BurnTime(int day, int rank) => (day < 4 ? 15f : 21f) + Mathf.Clamp(rank, 0, 2) * 10f;
        public static int FriesBatch => 2 + Mathf.Min(2, Mathf.Max(0, Level("up_fpan")));
        public static float FriesTime => new[] { 3.5f, 3.2f, 3f, 1.85f }[Mathf.Clamp(Level("up_fpan"), 0, 3)];
        public static int FoulCapacity => 5 + Mathf.Min(2, Mathf.Max(0, Level("up_foul")));
        public static float FoulRefillTime => Level("up_foul") >= 3 ? 1.4f : 2.5f;
        public static int GreensCapacity => 3 + Mathf.Min(2, Mathf.Max(0, Level("up_greens")));
        public static float GreensRefillTime => Level("up_greens") >= 3 ? 1f : 2f;
    }
}
