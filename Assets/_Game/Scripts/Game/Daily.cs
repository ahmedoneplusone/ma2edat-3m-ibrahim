using System;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The daily reward (a gift for opening the game each day; it grows over a 7-day streak and restarts if a day is
    /// missed) and the three daily tasks (picked from a pool by the date, so they change at midnight, each paying
    /// coins). Days are the phone's local calendar days.
    /// </summary>
    public static partial class Extras
    {
        // ---------------------------------------------------------------- the daily gift

        public static readonly int[] DayCoins = { 20, 30, 40, 50, 60, 80, 150 };

        static readonly DateTime Epoch = new DateTime(2026, 1, 1);
        /// <summary>Set by the self-tests to play with dates; null in the game.</summary>
        internal static int? TodayOverride;
        public static int Today => TodayOverride ?? (int)(DateTime.Now.Date - Epoch).TotalDays;

        // Web daily challenge: 2–5 fast customers in one shift, once per local calendar day.
        public static int FastGoal => 2 + (int)Epoch.AddDays(Today).DayOfWeek % 4;
        public static bool FastDailyClaimed => PlayerPrefs.GetInt("maeda.daily.fast", int.MinValue) == Today;
        public static bool ClaimFastDaily(int fastServes)
        {
            if (FastDailyClaimed || fastServes < FastGoal) return false;
            PlayerPrefs.SetInt("maeda.daily.fast", Today);
            CloudSave.Touch();
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>The video that doubles a won day's coins is there once a day.</summary>
        public static bool DoubleWaiting => PlayerPrefs.GetInt("maeda.daily.double", int.MinValue) != Today;
        /// <summary>Pays the won day's coins a second time, and not again today. Saved together, so closing the game neither loses nor repeats it.</summary>
        public static bool TakeDouble(int earned)
        {
            if (!DoubleWaiting || earned <= 0) return false;
            PlayerPrefs.SetInt("maeda.daily.double", Today);
            Save.Coins += earned;           // saves and marks the cloud copy
            Diagnostics.Breadcrumb("double coins");
            return true;
        }

        static int Streak => PlayerPrefs.GetInt("maeda.daily.streak", 0);
        static int LastClaim => PlayerPrefs.GetInt("maeda.daily.last", -999);

        /// <summary>A gift waits once a day; a clock set back to before the last gift gives nothing.</summary>
        public static bool GiftWaiting => Today > LastClaim;

        /// <summary>Which of the 7 days today is (0-6): the next one if the streak holds, else back to day 1.</summary>
        public static int GiftDay
        {
            get
            {
                if (!GiftWaiting) return Mathf.Max(0, Streak - 1) % 7;
                return LastClaim == Today - 1 ? Streak % 7 : 0;
            }
        }

        /// <summary>Gives today's gift; returns the coins (0 if already taken today).</summary>
        public static int ClaimGift()
        {
            if (!GiftWaiting) return 0;
            int day = GiftDay;
            int streak = LastClaim == Today - 1 ? Streak + 1 : 1;
            int coins = DayCoins[day];
            PlayerPrefs.SetInt("maeda.daily.streak", streak);
            if (streak > Life("streak")) PlayerPrefs.SetInt("maeda.life.streak", streak);
            PlayerPrefs.SetInt("maeda.daily.last", Today);
            Save.Coins += coins;            // saves and marks the cloud copy
            Diagnostics.Breadcrumb("gift day " + (day + 1));
            return coins;
        }

        // ---------------------------------------------------------------- daily tasks

        public sealed class TaskDef
        {
            public string id, stat;
            public int goal, coins;
            public bool best;               // stat is a best-of (combo), not a running total
        }

        public static readonly TaskDef[] Pool =
        {
            new TaskDef { id = "serve_15", stat = "serve", goal = 15, coins = 25 },
            new TaskDef { id = "serve_25", stat = "serve", goal = 25, coins = 40 },
            new TaskDef { id = "combo_3", stat = "combo", goal = 3, coins = 25, best = true },
            new TaskDef { id = "combo_4", stat = "combo", goal = 4, coins = 40, best = true },
            new TaskDef { id = "stars3_1", stat = "stars3", goal = 1, coins = 30 },
            new TaskDef { id = "stars3_2", stat = "stars3", goal = 2, coins = 45 },
            new TaskDef { id = "taameya_8", stat = "taameya", goal = 8, coins = 30 },
            new TaskDef { id = "eggs_10", stat = "eggs", goal = 10, coins = 30 },
            new TaskDef { id = "noangry_1", stat = "noangry", goal = 1, coins = 30 },
            new TaskDef { id = "coins_60", stat = "coins", goal = 60, coins = 25 },
            new TaskDef { id = "coins_120", stat = "coins", goal = 120, coins = 40 },
        };

        public const int TaskCount = 3;
        static TaskDef[] _today;
        static int _todayOf = -1;

        /// <summary>Today's three tasks: chosen by the date, never two of the same kind.</summary>
        public static TaskDef[] TodayTasks
        {
            get
            {
                int day = Today;
                if (_today != null && _todayOf == day) return _today;
                var rng = new System.Random(day * 7919 + 13);
                var picked = new TaskDef[TaskCount];
                int n = 0, guard = 0;
                while (n < TaskCount && guard++ < 200)
                {
                    var t = Pool[rng.Next(Pool.Length)];
                    bool clash = false;
                    for (int k = 0; k < n; k++) if (picked[k].stat == t.stat) clash = true;
                    if (!clash) picked[n++] = t;
                }
                _today = picked;
                _todayOf = day;
                if (PlayerPrefs.GetInt("maeda.task.day", -1) != day)
                {
                    PlayerPrefs.SetInt("maeda.task.day", day);
                    for (int k = 0; k < TaskCount; k++) { PlayerPrefs.SetInt("maeda.task.p" + k, 0); PlayerPrefs.SetInt("maeda.task.c" + k, 0); }
                    PlayerPrefs.Save();
                }
                return _today;
            }
        }

        public static int Progress(int i) { var _ = TodayTasks; return PlayerPrefs.GetInt("maeda.task.p" + i, 0); }
        public static bool Claimed(int i) { var _ = TodayTasks; return PlayerPrefs.GetInt("maeda.task.c" + i, 0) == 1; }
        public static bool Done(int i) => Progress(i) >= TodayTasks[i].goal;
        public static bool Claimable(int i) => Done(i) && !Claimed(i);

        public static bool AnyClaimable
        {
            get { for (int i = 0; i < TaskCount; i++) if (Claimable(i)) return true; return false; }
        }

        /// <summary>A task was just completed (index): the game shows a small toast.</summary>
        public static event Action<int> TaskCompleted;

        /// <summary>Counts something the player did toward today's tasks.</summary>
        public static void Report(string stat, int amount)
        {
            CountLife(stat, amount);
            var tasks = TodayTasks;
            bool changed = false;
            for (int i = 0; i < TaskCount; i++)
            {
                var t = tasks[i];
                if (t.stat != stat || Claimed(i)) continue;
                int p = Progress(i);
                if (p >= t.goal) continue;
                int np = Mathf.Min(t.goal, t.best ? Mathf.Max(p, amount) : p + amount);
                if (np == p) continue;
                PlayerPrefs.SetInt("maeda.task.p" + i, np);
                changed = true;
                if (np >= t.goal) TaskCompleted?.Invoke(i);
            }
            if (changed) { CloudSave.Touch(); PlayerPrefs.Save(); }
        }

        /// <summary>Takes a finished task's coins; returns them (0 if not claimable).</summary>
        public static int ClaimTask(int i)
        {
            if (!Claimable(i)) return 0;
            PlayerPrefs.SetInt("maeda.task.c" + i, 1);
            int coins = TodayTasks[i].coins;
            Save.Coins += coins;
            Diagnostics.Breadcrumb("task " + TodayTasks[i].id);
            return coins;
        }

        static partial void TrackDaily()
        {
            CloudSave.Track("maeda.daily.fast", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.daily.double", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.daily.streak", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.daily.last", CloudSave.Rule.Latest);
            CloudSave.Track("maeda.task.day", CloudSave.Rule.Latest);
            for (int k = 0; k < TaskCount; k++)
            {
                CloudSave.Track("maeda.task.p" + k, CloudSave.Rule.Latest);
                CloudSave.Track("maeda.task.c" + k, CloudSave.Rule.Latest);
            }
        }
    }
}
