using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    // TEMP: whole careers by the bot, with and without bought coins, to set what a coin pack holds. Not for the game's branch.
    public static class PackCareers
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static long _now = 1767225600L + 86400L * 366;

        public static void Run()
        {
            Directory.CreateDirectory("Logs");
            var log = new StringBuilder();
            void Say(string s) { log.AppendLine(s); Debug.Log("[Careers] " + s); }
            try
            {
                GameSetup.CreateMainScene();
                var game = Type.GetType("Maeda.Game, Assembly-CSharp"); var up = Type.GetType("Maeda.Upgrades, Assembly-CSharp");
                up.GetField("NowOverride", Any).SetValue(null, (Func<long>)(() => _now));
                string only = Environment.GetEnvironmentVariable("CAREER") ?? "";
                // name, seconds a tap, doubled once every so many days (0 never), coins bought on day 5
                var plans = new (string name, float hand, int every, int bought)[]
                {
                    ("nothing bought", 1.1f, 0, 0), ("double coins every third day", 1.1f, 3, 0), ("double and 1900 bought", 1.1f, 3, 1900),
                    ("double and 4200 bought", 1.1f, 3, 4200), ("double and 12600 bought", 1.1f, 3, 12600), ("slow hand, nothing bought", 1.3f, 0, 0),
                };
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < plans.Length; i++)
                {
                    if (watch.Elapsed.TotalMinutes > 48) { Say("out of time"); break; }
                    var (name, hand, every, bought) = plans[i];
                    PlayerPrefs.DeleteAll(); Review.ForgetPictures(game.Assembly);
                    EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                    var g = new GameObject("Game").AddComponent(game);
                    var sim = game.GetMethod("Simulate"); var buy = up.GetMethod("Buy"); var all = (Array)up.GetField("All").GetValue(null);
                    var level = up.GetMethod("Level"); var open = up.GetMethod("Open"); var complete = up.GetMethod("CompleteAll"); var pending = up.GetMethod("Pending");
                    int lost = 0, firstTry = 0, outDay = 0, worst = 0, earnedAll = 0; var earned = new List<int>();
                    for (int day = 1; day <= 56; day++)
                    {
                        if (day == 5 && bought > 0) Add(bought);
                        int tries = 0, got = 0; bool won = false;
                        while (!won && tries < 6)
                        {
                            tries++;
                            int before = Coins;
                            var p = ((string)sim.Invoke(g, new object[] { day, hand, day * 131 + tries * 17 + 5 })).Split(' ');
                            won = p[0] == "1"; if (!won) lost++; got = Coins - before; earnedAll += got;
                            if (won) { earned.Add(got); if (tries == 1) firstTry++; if (every > 0 && day % every == 0) Add(got); }
                            Spend();
                        }
                        worst = Math.Max(worst, tries);
                        PlayerPrefs.SetInt("maeda.unlocked", Math.Min(56, day + 1));
                        Spend();
                        if (outDay == 0 && all.Cast<object>().All(d => (int)level.Invoke(null, new[] { d.GetType().GetField("key").GetValue(d) }) >= 5)) outDay = day;
                    }
                    Say($"{name}: lost {lost}, first try {firstTry} of 56, most tries {worst}, market bought out day {outDay}, a won day pays {earned.Average():0} (days 1-7 {earned.Take(7).Average():0}, 8-20 {earned.Skip(7).Take(13).Average():0}, 21-56 {earned.Skip(20).Average():0}), {earnedAll} in all, {watch.Elapsed.TotalMinutes:0.0} min");
                    Say("   per day " + string.Join(" ", earned));

                    void Spend()
                    {
                        // always the cheapest thing on sale, as a player who buys as he goes
                        for (int guard = 0; guard < 60; guard++)
                        {
                            _now += 400; complete.Invoke(null, null);
                            object best = null; int price = int.MaxValue;
                            foreach (var d in all)
                            {
                                if (!(bool)open.Invoke(null, new[] { d })) continue;
                                int step = (int)level.Invoke(null, new[] { d.GetType().GetField("key").GetValue(d) });
                                var prices = (int[])d.GetType().GetField("prices").GetValue(d);
                                if (step < prices.Length && prices[step] < price) { price = prices[step]; best = d; }
                            }
                            if (best == null || price > Coins || !(bool)buy.Invoke(null, new[] { best })) return;
                        }
                    }
                }
            }
            catch (Exception e) { Say("error " + e); }
            File.WriteAllText("Logs/careers.txt", log.ToString());
            EditorApplication.Exit(0);
        }

        static int Coins => PlayerPrefs.GetInt("maeda.coins", 0);
        static void Add(int n) { PlayerPrefs.SetInt("maeda.coins", Coins + n); PlayerPrefs.Save(); }
    }
}
