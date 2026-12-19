using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The market's upgrades, bought with the coins earned at the cart. Each one shows up in the market once the
    /// thing it improves has been met in a level, so nothing is sold before the player knows what it is for.
    /// Prices are first guesses: a full run of the 24 levels earns roughly 900-1200 coins.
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
            new Def { key = "up_plates", prices = new[] { 100, 300, 320 }, openAt = 2, icon = "Web/kettle", iconScale = 0.8f },
            new Def { key = "up_boil", prices = new[] { 120, 200 }, openAt = 4, icon = "Stations/boil_pot_ready3", iconScale = 0.9f },
            new Def { key = "up_eggplate", prices = new[] { 80 }, openAt = 4, icon = "Stations/hold_plate_egg_3", iconScale = 1f },
            new Def { key = "up_tpan", prices = new[] { 100, 200 }, openAt = 9, icon = "Stations/fry_pan_taameya_cooking", iconScale = 0.72f },
            new Def { key = "up_tplate", prices = new[] { 80, 160 }, openAt = 9, icon = "Stations/hold_plate_taameya_3", iconScale = 1f },
            new Def { key = "up_fpan", prices = new[] { 150, 160, 320 }, openAt = 1, icon = "Stations/fry_pan_fries_cooking", iconScale = 0.72f },
            new Def { key = "up_foul", prices = new[] { 65, 160, 320 }, openAt = 1, icon = "Web/pot", iconScale = 0.8f },
            new Def { key = "up_greens", prices = new[] { 65, 160, 320 }, openAt = 3, icon = "Web/tomatoes", iconScale = 0.8f },
        };

        public static int Level(string key) => PlayerPrefs.GetInt("maeda." + key, 0);

        public static bool Buy(Def d)
        {
            if (d == null || Save.Unlocked < d.openAt) return false;
            int lv = Level(d.key);
            if (lv < 0 || lv >= d.prices.Length || Save.Coins < d.prices[lv]) return false;
            Save.Coins -= d.prices[lv];
            PlayerPrefs.SetInt("maeda." + d.key, lv + 1);
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        // what the kitchen reads
        public static int TeaBatch => 2 + Mathf.Clamp(Level("up_plates"), 0, 2);
        public static float TeaTime => Level("up_plates") >= 3 ? 1.8f : 3f;
        public static int BoilBatch => Level("up_boil") > 0 ? 3 : 2;
        public static float BoilTime => Level("up_boil") >= 2 ? 2.5f : 4.2f;
        public static int EggHold => Level("up_eggplate") > 0 ? 3 : 2;
        public static float TaameyaTime(float baseTime) => baseTime * (Level("up_tpan") == 0 ? 1f : Level("up_tpan") == 1 ? 0.75f : 0.5f);
        public static int TaameyaHold => 2 + Mathf.Clamp(Level("up_tplate"), 0, 2);
        public static int FriesBatch => 2 + Mathf.Min(2, Mathf.Max(0, Level("up_fpan")));
        public static float FriesTime => new[] { 3.5f, 3.2f, 3f, 1.85f }[Mathf.Clamp(Level("up_fpan"), 0, 3)];
        public static int FoulCapacity => 5 + Mathf.Min(2, Mathf.Max(0, Level("up_foul")));
        public static float FoulRefillTime => Level("up_foul") >= 3 ? 1.4f : 2.5f;
        public static int GreensCapacity => 3 + Mathf.Min(2, Mathf.Max(0, Level("up_greens")));
        public static float GreensRefillTime => Level("up_greens") >= 3 ? 1f : 2f;
    }
}
