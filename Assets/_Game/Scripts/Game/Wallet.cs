using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// How coins from several phones, or from before and after a reinstall, become one wallet on Android. Taking the newer
    /// phone's wallet, as the iPhone's save does, would lose what the other one earned: somebody who reinstalls and plays a
    /// day before Google answers would come back with that one day's coins.
    ///
    /// So every install has its own page in a small book: what it earned less what it spent, in all its life. Only that
    /// install ever writes the page, and counts its changes, so between two copies of a page the later one is always right.
    /// The wallet is then simply every page together, and every paid pack once (Paid.List). Joining the same two saves
    /// again, in any order, from any place, gives the same wallet: no coin is lost and none is counted twice.
    ///
    /// The game itself goes on using maeda.coins; this install's page is worked out from it whenever the progress changes.
    /// </summary>
    static class Wallet
    {
        internal const string MineKey = "maeda.wallet.mine", BookKey = "maeda.wallet.book", MetKey = "maeda.wallet.met";
        /// <summary>Two phones that were apart can spend the same coins twice. What is missing then is a gift, written on a page of its own.</summary>
        const string Gift = "gift";

        internal struct Page { public int change, net; }

        static string Mine => PlayerPrefs.GetString(MineKey, "");

        /// <summary>
        /// At every start, before any coin moves. The phone's own backup can put a save on another phone, or back on this one
        /// after a reinstall, and the first phone may still be in use: the save must then go on under a new name, or two phones
        /// would write one page. A small file that is never backed up tells (mark). Without a place for it the name stays.
        /// </summary>
        internal static void Open(Func<string> mark, Func<string, bool> setMark)
        {
            string mine = Mine, here = mark();
            if (mine.Length > 0 && mine == here) return;
            string name = Guid.NewGuid().ToString("N").Substring(0, 12);
            if (!setMark(name) && mine.Length > 0) return;
            PlayerPrefs.SetString(MineKey, name);
            if (mine.Length > 0 || PlayerPrefs.HasKey(Paid.Coins)) PlayerPrefs.SetInt(MetKey, 1);       // it carries a real save already
            Count();
            PlayerPrefs.Save();
        }

        /// <summary>A new install that has not met any earlier progress yet: whatever Google has is then the truth, however old.</summary>
        internal static bool Blank => PlayerPrefs.GetInt(MetKey, 0) == 0;
        internal static void Met() { if (Blank) PlayerPrefs.SetInt(MetKey, 1); }

        /// <summary>Brings this install's page up to date. Called with every change of the progress, before it is saved.</summary>
        internal static void Count()
        {
            string mine = Mine;
            if (mine.Length == 0) return;
            var book = Read(PlayerPrefs.GetString(BookKey, ""));
            book.TryGetValue(mine, out var page);
            long others = Total(book) - page.net;
            int net = (int)(PlayerPrefs.GetInt(Paid.Coins, 0) - others);
            if (net == page.net) return;
            book[mine] = new Page { change = page.change + 1, net = net };
            PlayerPrefs.SetString(BookKey, Write(book));
        }

        /// <summary>Joins another save's book and its list of paid packs, and puts the wallet together again. True if anything here changed.</summary>
        internal static bool Merge(string otherBook, string otherPaid)
        {
            Count();
            string before = PlayerPrefs.GetString(BookKey, "");
            int coins = PlayerPrefs.GetInt(Paid.Coins, 0);
            bool news = Paid.Join(otherPaid);
            var book = Read(before);
            foreach (var line in Read(otherBook))
                if (!book.TryGetValue(line.Key, out var page) || line.Value.change > page.change) { book[line.Key] = line.Value; news = true; }
            long total = Total(book);
            if (total < 0)
            {
                book.TryGetValue(Gift, out var gift);
                gift.net += (int)-total; gift.change = gift.net;        // it only grows, so two phones that find the same hole fill it once
                book[Gift] = gift; total = 0; news = true;
            }
            if (!news && total == coins) return false;
            PlayerPrefs.SetString(BookKey, Write(book));
            PlayerPrefs.SetInt(Paid.Coins, (int)Math.Min(total, int.MaxValue));
            return true;
        }

        static long Total(Dictionary<string, Page> book)
        {
            long total = 0;
            foreach (var page in book.Values) total += page.net;
            foreach (int coins in Paid.Read(PlayerPrefs.GetString(Paid.List, "")).Values) total += coins;
            return total;
        }

        // ---------------------------------------------------------------- the book: «install:changes:net;...»

        internal static Dictionary<string, Page> Read(string text)
        {
            var book = new Dictionary<string, Page>();
            foreach (var line in (text ?? "").Split(';'))
            {
                var part = line.Split(':');
                if (part.Length == 3 && part[0].Length > 0 && int.TryParse(part[1], NumberStyles.None, CultureInfo.InvariantCulture, out int change)
                    && int.TryParse(part[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int net)) book[part[0]] = new Page { change = change, net = net };
            }
            return book;
        }

        static string Write(Dictionary<string, Page> book)
        {
            var text = new StringBuilder();
            foreach (var line in book)
                text.Append(text.Length > 0 ? ";" : "").Append(line.Key).Append(':').Append(line.Value.change.ToString(CultureInfo.InvariantCulture))
                    .Append(':').Append(line.Value.net.ToString(CultureInfo.InvariantCulture));
            return text.ToString();
        }
    }
}
