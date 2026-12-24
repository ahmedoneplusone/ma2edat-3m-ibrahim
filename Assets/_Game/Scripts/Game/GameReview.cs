using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Maeda
{
    // Every screen the player can reach, opened by name for the review pictures (Maeda.EditorTools.Review). It writes
    // progress into PlayerPrefs, so it only runs in the cloud check or from the editor menu, which puts the saves back.
    public sealed partial class Game
    {
        public static readonly string[] ReviewScreens =
        {
            "home", "home_new", "today", "today_taken", "notebook", "notebook_new", "goals", "achievements", "friend", "finish", "finish_locked", "book",
            "journey", "journey_days", "shop_1", "shop_2", "shop_poor", "expansion_locked", "expansion_open", "skip", "settings", "pause",
            "help", "help_pause", "leave", "retry", "lesson_1", "lesson_9",
            "win_1", "win_3", "lose", "receipt", "recipe", "play_1", "play_12", "play_25", "play_49", "play_expanded", "rush", "endless", "rush_end", "endless_end", "finish_worn",
        };

        static void ReviewProgress(int day, int coins, int stars, int visits)
        {
            PlayerPrefs.SetInt("maeda.unlocked", day); PlayerPrefs.SetInt("maeda.coins", coins);
            for (int i = 1; i <= LevelDef.Total; i++) PlayerPrefs.SetInt("maeda.stars." + i, i < day ? (stars > 0 ? stars : 1 + i % 3) : 0);
            for (int i = 0; i < Friends.Count; i++) PlayerPrefs.SetInt("maeda.friend." + i, visits <= 0 ? 0 : Mathf.Max(0, visits - i * 2));
            for (int i = 1; i <= LevelDef.Total; i++) PlayerPrefs.SetInt("maeda.lesson." + i, 1);
        }

        public void ReviewSetup(string name)
        {
            bool fresh = name == "home_new" || name == "notebook_new" || name == "shop_poor" || name == "expansion_locked" || name == "lesson_1" || name == "finish_locked" || name == "play_1";
            if (fresh) ReviewProgress(1, 0, 0, 0); else ReviewProgress(20, 1240, 0, 9);
            Init();
            _cam.orthographicSize = H * U / 2f;
            _cam.transform.position = new Vector3(W * U / 2f, H * U / 2f, -10f);
            _giftShown = true;
            ShowHome();
            void Shift(int day, PlayVariant variant = PlayVariant.Story)
            {
                StartLevel(day, variant); ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing;
                for (int s = 3 - _def.slots; s < 3; s++)
                {
                    if (_slots[s] == null) Spawn(s);
                    var c = _slots[s]; if (c == null) continue;
                    c.x = c.targetX; c.yaw = 0; PaintCustomer(c);
                    c.body.transform.localPosition = D(c.x, CustomerFeet);
                    c.ticket.gameObject.SetActive(true);
                    if (c.patienceMax > 0f) { c.patience = c.patienceMax * (.25f + .3f * s); c.patienceBar.Set(c.patience / c.patienceMax); }
                }
                _hintIdle = 5f; TickHint(.02f);
                RefreshKitchen(); RefreshHud();
            }
            switch (name)
            {
                case "home": case "home_new": break;
                case "notebook": case "notebook_new": ShowNotebook(0); break;
                case "goals": Weekly.Record(2); ShowNotebook(1); break;
                case "achievements": PlayerPrefs.SetInt("maeda.life.serve", 64); PlayerPrefs.SetInt("maeda.ach.hood_2", 1); ShowNotebook(2); break;
                case "today": PlayerPrefs.SetInt("maeda.daily.streak", 2); PlayerPrefs.SetInt("maeda.daily.last", Extras.Today - 1); ShowToday(); break;
                case "today_taken":
                    Extras.ClaimGift(); foreach (var t in Extras.TodayTasks) Extras.Report(t.stat, t.goal); Extras.ClaimTask(0);
                    ShowToday(); break;
                case "friend": ShowFriends(1); break;
                case "finish": ShowFinish(1, true); break;
                case "finish_locked": ShowFinish(6, true); break;
                case "book": ShowBook(6); break;
                case "journey": ShowJourney(false); break;
                case "journey_days": _journeyHood = 2; ShowJourney(true); break;
                case "shop_1": case "shop_poor": _marketFromHome = true; _shopPage = 0; ShowShop(); break;
                case "shop_2": _marketFromHome = true; _shopPage = 1; ShowShop(); break;
                case "expansion_locked": case "expansion_open": ShowExpansion(); break;
                case "skip":
                    _marketFromHome = true; ShowShop();
                    var egg = Array.Find(Upgrades.All, u => u.key == "up_egg");
                    PlayerPrefs.SetInt("maeda.up_egg", 1); Upgrades.Buy(egg); ShowUpgradeSkip(egg); break;
                case "settings": ShowSettings(); break;
                case "pause": Shift(20); Pause(); break;
                case "help": ShowHelp(false, true); break;
                case "help_pause": Shift(20); _mode = Mode.Paused; ShowHelp(true, true); break;
                case "leave": Shift(20); _shiftStarted = true; RequestLeave(false); break;
                case "retry": Shift(20); _shiftStarted = true; RequestLeave(true); break;
                case "lesson_1": PlayerPrefs.DeleteKey("maeda.lesson.1"); StartLevel(1); break;
                case "lesson_9": PlayerPrefs.DeleteKey("maeda.lesson.9"); StartLevel(9); break;
                case "win_1": case "win_3": case "receipt":
                    Shift(12); _mode = Mode.Won; _fed = 7; _coins = 63; _tips = 9; _serviceTime = 61f; _wasted = 1; _perfect = 3;
                    _sales.Clear(); RecordSale(LevelDef.Code("falafelAH"));
                    ShowWin(name == "win_1" ? 1 : 3); if (name == "receipt") ShowReceipt(); break;
                case "lose": Shift(12); _mode = Mode.Lost; _fed = 4; _coins = 31; ShowLose(); break;
                case "recipe": Shift(20); ShowRecipe(_slots[2]); break;
                case "play_expanded":
                    PlayerPrefs.SetInt("maeda.expanded", 1); Shift(25); PlayerPrefs.SetInt("maeda.expanded", 0); break;
                case "rush": Shift(20, PlayVariant.Rush); break;
                case "endless": Shift(20, PlayVariant.Endless); break;
                case "rush_end": case "endless_end":
                    Shift(20, name == "rush_end" ? PlayVariant.Rush : PlayVariant.Endless); _fed = 14; _coins = 92; _tips = 6; _serviceTime = 90f; FinishVariant(); break;
                case "finish_worn": Weekly.Wear(3); ShowFinish(3, true); Weekly.Wear(0); break;
                default: Shift(int.Parse(name.Substring(5), CultureInfo.InvariantCulture)); break;
            }
        }

        /// <summary>Runs the opening motions out, so the picture shows the screen at rest.</summary>
        public void ReviewSettle() { for (int i = 0; i < 60; i++) Fx.Step(.05f); }

        /// <summary>The live tap areas of the layer on top, as "priority left top width height" in design units.</summary>
        public string ReviewHits()
        {
            var text = new StringBuilder();
            foreach (var hit in _hits)
            {
                if (hit.layer != _layer) continue;
                if (hit.active != null && !hit.active()) continue;
                var r = hit.rect();
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0} {2:0.0} {3:0.0} {4:0.0}",
                    hit.priority, r.xMin / U, H - r.yMax / U, r.width / U, r.height / U));
            }
            return text.ToString();
        }
    }
}
