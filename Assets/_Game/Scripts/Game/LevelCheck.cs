#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Checks the 72 rows of the level ladder in Levels.cs against the rules the game assumes, and writes Logs/levels.csv
    /// so the whole ladder can be read at once. Editor only; none of this ships.
    ///
    /// Run it after editing a row: Maeda → Debug → Validate Levels. The rules come from Docs/levels.md and from the
    /// gameplay spec, and they are the things that quietly break a level rather than failing to compile: a shift too
    /// short for its goal, an order paper asked for more cards than it holds, a guide word with no picture.
    /// </summary>
    public static class LevelCheck
    {
        [MenuItem("Maeda/Debug/Validate Levels", priority = 62)]
        public static void Run()
        {
            var problems = new List<string>();
            var csv = new StringBuilder("level,hood,local,goal,rush,patience,time,gap,plates,slots,angryAllow,open,lines,fills,eggMax,dish,tea,bread,cheese,top,guide\n");
            for (int n = 1; n <= LevelDef.Total; n++)
            {
                var d = LevelDef.Get(n);
                int hood = LevelDef.HoodOf(n), local = LevelDef.Local(n);
                string at = "level " + n + " (" + local + " in " + hood + ")";

                if (d.n != n) problems.Add(at + ": the row says n = " + d.n);
                if (d.goal < 1) problems.Add(at + ": goal " + d.goal);
                if (d.time < 60f) problems.Add(at + ": a " + d.time.ToString("0") + "s shift is too short to play");
                if (d.spawnGap < 0.9f) problems.Add(at + ": spawn gap " + d.spawnGap.ToString("0.00") + "s");
                if (d.patience != 0f && d.patience < 19f) problems.Add(at + ": patience " + d.patience.ToString("0.0") + "s");
                if (d.plates < 2 || d.plates > 4) problems.Add(at + ": " + d.plates + " prep plates");
                if (d.slots < 1 || d.slots > 3) problems.Add(at + ": " + d.slots + " customer slots (the cart has three)");
                if (d.goal >= 20 && d.angryAllow < 1) problems.Add(at + ": a long shift should forgive one walk-off");

                // the stations: the first neighbourhood opens them one at a time, the later ones have the whole kitchen
                if (hood == 0 && (d.tea || d.zeit || d.cheese))
                    problems.Add(at + ": tea, chili oil and cheese belong to the later neighbourhoods");
                bool wholeKitchen = d.eggs && d.taameya && d.bin && d.dishes && d.wholeBread && d.eggDish && d.fries
                                    && d.eggplantPickle && d.tahini && d.shatta && d.salad;
                if (hood >= 1 && !wholeKitchen) problems.Add(at + ": a later neighbourhood opens with the whole kitchen (Docs/gameplay-spec.md)");
                if (hood >= 1 && !d.tea) problems.Add(at + ": السيدة زينب and العتبة sell tea");
                if (hood >= 2 && !d.zeit) problems.Add(at + ": العتبة sells chili oil");
                if (hood >= 2 && !d.cheese) problems.Add(at + ": العتبة sells cheese with tomato");

                // the order mix
                if (d.linesMax > 0)
                {
                    if (d.linesMin < 1 || d.linesMax > 3 || d.linesMin > d.linesMax)
                        problems.Add(at + ": " + d.linesMin + ".." + d.linesMax + " cards (the paper holds three)");
                    if (d.maxFills < 1 || d.maxFills > 4) problems.Add(at + ": maxFills " + d.maxFills);
                    if (d.eggMax != 0 && (d.eggMax < 3 || d.eggMax > 5)) problems.Add(at + ": eggMax " + d.eggMax);
                }

                // the seam between neighbourhoods: a new one may ease in, but it may not fall off a cliff (the old ladder
                // went from 18 customers to 9 here, which read as the game suddenly forgetting how busy it had been)
                if (n == LevelDef.Count + 1 || n == 2 * LevelDef.Count + 1)
                {
                    int before = LevelDef.Get(n - 1).goal;
                    if (d.goal < before - 8) problems.Add(at + ": drops from " + before + " to " + d.goal + " customers at the seam");
                }

                // every word he says needs its picture
                if (d.guide != null)
                    foreach (var key in d.guide)
                        if (Resources.Load<Sprite>("Art/Text/guide_" + key) == null)
                            problems.Add(at + ": no picture for the guide word \"" + key + "\" (Text/guide_" + key + ")");

                csv.Append(n).Append(',').Append(hood).Append(',').Append(local).Append(',')
                   .Append(d.goal).Append(',').Append(d.rush ? 1 : 0).Append(',')
                   .Append(d.patience.ToString("0.0")).Append(',').Append(d.time.ToString("0")).Append(',')
                   .Append(d.spawnGap.ToString("0.00")).Append(',').Append(d.plates).Append(',').Append(d.slots).Append(',')
                   .Append(d.angryAllow).Append(',')
                   .Append(Open(d)).Append(',')
                   .Append(d.linesMax > 0 ? d.linesMin + "-" + d.linesMax : "rule").Append(',')
                   .Append(d.maxFills > 0 ? d.maxFills.ToString() : "rule").Append(',')
                   .Append(d.eggMax > 0 ? d.eggMax.ToString() : "rule").Append(',')
                   .Append(d.dishChance.ToString("0.00")).Append(',').Append(d.teaChance.ToString("0.00")).Append(',')
                   .Append(d.breadChance.ToString("0.00")).Append(',').Append(d.cheeseChance.ToString("0.00")).Append(',')
                   .Append(d.topChance.ToString("0.00")).Append(',')
                   .Append(d.guide == null ? "" : string.Join(" ", d.guide)).Append('\n');
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/levels.csv", csv.ToString());
            if (problems.Count == 0)
            {
                Debug.Log("[Maeda] 72 levels checked, no problems. Logs/levels.csv written.");
                return;
            }
            for (int i = 0; i < problems.Count && i < 40; i++) Debug.LogWarning("[Maeda] " + problems[i]);
            Debug.LogWarning("[Maeda] " + problems.Count + " problem(s) in the level ladder; Logs/levels.csv written.");
        }

        static string Open(LevelDef d)
        {
            var s = new StringBuilder();
            if (d.eggs) s.Append("eggs ");
            if (d.taameya) s.Append("taameya ");
            if (d.fries) s.Append("fries ");
            if (d.dishes) s.Append("dishes ");
            if (d.wholeBread) s.Append("bread ");
            if (d.eggDish) s.Append("eggplate ");
            if (d.eggplantPickle) s.Append("eggplant+pickle ");
            if (d.tahini) s.Append("tahini ");
            if (d.shatta) s.Append("shatta ");
            if (d.salad) s.Append("salad ");
            if (d.tea) s.Append("tea ");
            if (d.zeit) s.Append("zeit ");
            if (d.cheese) s.Append("cheese ");
            if (d.bin) s.Append("bin ");
            return s.ToString().Trim();
        }
    }
}
#endif
