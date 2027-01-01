using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Balance check: a bot plays every level and reports whether each can be won and how many stars,
    /// at two speeds: a quick player (taps every 0.55 s) and an average one (every 0.9 s), each with no upgrades
    /// and with all upgrades bought, 3 runs each. Writes Logs/balance.csv.
    /// Unity -batchmode -nographics -projectPath . -executeMethod Maeda.EditorTools.Balance.CommandLine
    /// The player's own saves in the Editor are put back afterwards.
    /// </summary>
    public static class Balance
    {
        static readonly (string name, float reaction)[] Players = { ("quick", 0.55f), ("average", 0.9f) };
        const int Runs = 3;

        [MenuItem("Maeda/Debug/Balance Check", priority = 61)]
        public static void Run()
        {
            var type = Type.GetType("Maeda.Game, Assembly-CSharp");
            var levelDef = Type.GetType("Maeda.LevelDef, Assembly-CSharp");
            var upgrades = Type.GetType("Maeda.Upgrades, Assembly-CSharp");
            int total = (int)levelDef.GetField("Total").GetValue(null);
            int hoodLength = (int)levelDef.GetField("Count").GetValue(null);

            // every saved key the bot can touch, to restore afterwards
            var keys = new List<string> { "maeda.unlocked", "maeda.coins", "maeda.cloud.stamp", "maeda.task.day" };
            for (int n = 1; n <= total; n++) keys.Add("maeda.stars." + n);
            for (int k = 0; k < 3; k++) { keys.Add("maeda.task.p" + k); keys.Add("maeda.task.c" + k); }
            var upKeys = new List<(string key, int max)>();
            foreach (var d in (Array)upgrades.GetField("All").GetValue(null))
            {
                var dt = d.GetType();
                string key = (string)dt.GetField("key").GetValue(d);
                int max = ((int[])dt.GetField("prices").GetValue(d)).Length;
                upKeys.Add((key, max));
                keys.Add("maeda." + key); keys.Add("maeda.step." + key.Substring(3));
            }
            var saved = new Dictionary<string, (bool has, int v, string s)>();
            foreach (var k in keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, 0), PlayerPrefs.GetString(k, ""));

            var csv = new StringBuilder("level,hood,local,player,upgrades,wins,runs,avg_stars,avg_time_left,avg_fed,goal,avg_angry\n");
            try
            {
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                var game = new GameObject("Game").AddComponent(type);
                var sim = type.GetMethod("Simulate");
                for (int level = 1; level <= total; level++)
                    foreach (bool up in new[] { false, true })
                    {
                        upgrades.GetMethod("SetAll").Invoke(null, new object[] { up ? upKeys[0].max : 0 });
                        foreach (var (pname, reaction) in Players)
                        {
                            int wins = 0; float stars = 0, left = 0, fed = 0, angry = 0; int goal = 0;
                            for (int r = 0; r < Runs; r++)
                            {
                                var p = ((string)sim.Invoke(game, new object[] { level, reaction, level * 101 + r * 7 + (up ? 3 : 0) })).Split(' ');
                                wins += int.Parse(p[0]); stars += int.Parse(p[1]); left += float.Parse(p[2]);
                                fed += int.Parse(p[3]); goal = int.Parse(p[4]); angry += int.Parse(p[5]);
                                PlayerPrefs.SetInt("maeda.stars." + level, 0);
                            }
                            int hood = (level - 1) / hoodLength;
                            csv.Append($"{level},{hood},{(level - 1) % hoodLength + 1},{pname},{(up ? "all" : "none")},{wins},{Runs},{stars / Runs:0.0},{left / Runs:0},{fed / Runs:0.0},{goal},{angry / Runs:0.0}\n");
                        }
                    }
            }
            finally
            {
                foreach (var kv in saved)
                {
                    if (!kv.Value.has) PlayerPrefs.DeleteKey(kv.Key);
                    else if (kv.Key == "maeda.cloud.stamp") PlayerPrefs.SetString(kv.Key, kv.Value.s);
                    else PlayerPrefs.SetInt(kv.Key, kv.Value.v);
                }
                PlayerPrefs.Save();
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/balance.csv", csv.ToString());
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
            }
            Debug.Log("[Maeda] balance written to Logs/balance.csv");
        }

        /// <summary>One level with a log of every bot tap, to see why a level is lost.</summary>
        public static void Probe()
        {
            int code = 0;
            try
            {
                GameSetup.CreateMainScene();
                EditorSceneManager.OpenScene(GameSetup.MainScene, OpenSceneMode.Single);
                var type = Type.GetType("Maeda.Game, Assembly-CSharp");
                var game = new GameObject("Game").AddComponent(type);
                var log = new StringBuilder();
                type.GetField("SimLog").SetValue(null, (Action<string>)(m => log.AppendLine(m)));
                foreach (int lv in new[] { 1, 2 })
                {
                    log.AppendLine("=== level " + lv);
                    log.AppendLine((string)type.GetMethod("Simulate").Invoke(game, new object[] { lv, 0.6f, 1 }));
                }
                type.GetField("SimLog").SetValue(null, null);
                File.WriteAllText("Logs/balance_probe.txt", log.ToString());
            }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void CommandLine()
        {
            int code = 0;
            try { GameSetup.CreateMainScene(); Run(); }
            catch (Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }
    }
}
