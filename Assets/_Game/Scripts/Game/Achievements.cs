using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Long-term goals with a coin reward each, shown on the map's «الإنجازات» screen. Progress comes from lifetime
    /// counters fed by the same Report() calls as the daily tasks, plus the saved stars, levels and looks.
    /// </summary>
    public static partial class Extras
    {
        public sealed class Achievement
        {
            public string id;
            public int goal, coins;
        }

        public static readonly Achievement[] Achievements =
        {
            new Achievement { id = "serve_50", goal = 50, coins = 50 },
            new Achievement { id = "serve_250", goal = 250, coins = 120 },
            new Achievement { id = "serve_1000", goal = 1000, coins = 300 },
            new Achievement { id = "combo_4", goal = 4, coins = 60 },
            new Achievement { id = "combo_5", goal = 5, coins = 120 },
            new Achievement { id = "stars_10", goal = 10, coins = 80 },
            new Achievement { id = "stars_40", goal = 40, coins = 200 },
            new Achievement { id = "hood_2", goal = 1, coins = 100 },
            new Achievement { id = "hood_3", goal = 1, coins = 150 },
            new Achievement { id = "all_72", goal = 72, coins = 500 },
            new Achievement { id = "tea_50", goal = 50, coins = 80 },
            new Achievement { id = "cheese_30", goal = 30, coins = 80 },
            new Achievement { id = "outfit", goal = 1, coins = 40 },
            new Achievement { id = "streak_7", goal = 7, coins = 100 },
        };

        // ---------------------------------------------------------------- lifetime counters

        static int Life(string stat) => PlayerPrefs.GetInt("maeda.life." + stat, 0);

        /// <summary>Adds to the lifetime counters (called from Report, so every daily-task stat counts here too).</summary>
        static void CountLife(string stat, int amount)
        {
            string k = "maeda.life." + stat;
            int v = PlayerPrefs.GetInt(k, 0);
            int nv = stat == "combo" ? Mathf.Max(v, amount) : v + amount;
            if (nv != v) PlayerPrefs.SetInt(k, nv);
            if (stat == "combo" || stat == "serve") CheckAchievements();
        }

        static int StarsThree()
        {
            int n = 0;
            for (int i = 1; i <= LevelDef.Total; i++) if (Save.StarsOf(i) >= 3) n++;
            return n;
        }

        static int LevelsDone()
        {
            int n = 0;
            for (int i = 1; i <= LevelDef.Total; i++) if (Save.StarsOf(i) >= 1) n++;
            return n;
        }

        public static int AchProgress(Achievement a)
        {
            switch (a.id)
            {
                case "serve_50": case "serve_250": case "serve_1000": return Life("serve");
                case "combo_4": case "combo_5": return Life("combo");
                case "stars_10": case "stars_40": return StarsThree();
                case "hood_2": return Save.Unlocked > LevelDef.Count ? 1 : 0;
                case "hood_3": return Save.Unlocked > LevelDef.Count * 2 ? 1 : 0;
                case "all_72": return LevelsDone();
                case "tea_50": return Life("tea");
                case "cheese_30": return Life("cheese");
                case "outfit":
                    foreach (var o in Outfits) if (o.price > 0 && Owns(o)) return 1;
                    return 0;
                case "streak_7": return Mathf.Max(Life("streak"), PlayerPrefs.GetInt("maeda.daily.streak", 0));
                default: return 0;
            }
        }

        public static bool AchDone(Achievement a) => AchProgress(a) >= a.goal;
        public static bool AchClaimed(Achievement a) => PlayerPrefs.GetInt("maeda.ach." + a.id, 0) == 1;
        public static bool AchClaimable(Achievement a) => AchDone(a) && !AchClaimed(a);

        public static bool AnyAchClaimable
        {
            get { foreach (var a in Achievements) if (AchClaimable(a)) return true; return false; }
        }

        /// <summary>An achievement was just reached (the game shows a toast).</summary>
        public static event System.Action<Achievement> AchievementReached;

        static readonly System.Collections.Generic.HashSet<string> _announced = new System.Collections.Generic.HashSet<string>();

        /// <summary>Announces achievements reached since the last check (once each per session).</summary>
        public static void CheckAchievements()
        {
            foreach (var a in Achievements)
            {
                if (AchClaimed(a) || _announced.Contains(a.id) || !AchDone(a)) continue;
                _announced.Add(a.id);
                AchievementReached?.Invoke(a);
            }
        }

        public static int ClaimAch(Achievement a)
        {
            if (!AchClaimable(a)) return 0;
            PlayerPrefs.SetInt("maeda.ach." + a.id, 1);
            Save.Coins += a.coins;
            Diagnostics.Breadcrumb("achievement " + a.id);
            return a.coins;
        }

        static partial void TrackAchievements()
        {
            foreach (var s in new[] { "serve", "combo", "tea", "cheese", "streak" }) CloudSave.Track("maeda.life." + s, CloudSave.Rule.Max);
            foreach (var a in Achievements) CloudSave.Track("maeda.ach." + a.id, CloudSave.Rule.Max);
        }
    }
}
