using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// «بلّغ عن إعلان»: a player's report about an ad that is not for all ages (Apple's review rule 2.5.18 asks every app with
    /// ads for a way to send one). Google gives each ad a code; AdMob's Ad review center finds the ad by it for 30 days. So
    /// the phone keeps the codes of the last ads and videos with their times, and they go into the mail by themselves. The
    /// mail is the player's own: nothing is sent before he presses Send in his mail app. The page is Game.ShowReport; what to
    /// do with a report that arrives is in the README, «Ads». Carried over from Save the Dates.
    /// </summary>
    public static class AdReport
    {
        /// <summary>
        /// Where the reports go. Every player sees it, so it is the games' own address, never a private one. It is also drawn
        /// on the page (Kit/w_rp_mail): after a change run Tools/art/gen_report.py with the new one.
        /// </summary>
        public const string Address = "reports@example.com";

        /// <summary>The game's name in a report.</summary>
        const string GameName = "مائدة عم إبراهيم";

        /// <summary>How many ads the phone remembers: the bad one may not be the last one.</summary>
        public const int Keep = 3;

        const string Key = "maeda.ads.seen";        // this phone only: no progress, so not in the cloud's list
        const char Gap = '|';

        static string List { get => PlayerPrefs.GetString(Key, ""); set => PlayerPrefs.SetString(Key, value); }

        /// <summary>An ad or a video is about to open. Written down at once: a player may close the whole game because of it.</summary>
        public static void Seen(string what, string code) { List = Add(List, DateTime.UtcNow, what, code); PlayerPrefs.Save(); }

        /// <summary>It failed to open, so nobody saw it.</summary>
        public static void NotSeen() => List = Drop(List);

        public static void Write() => Application.OpenURL(Link(Address, Subject, Report));

        /// <summary>The same report as plain text, for a phone with no mail app: to be pasted into any other one.</summary>
        public static void Copy() => GUIUtility.systemCopyBuffer = Address + "\n" + Subject + "\n\n" + Report;

        static string Subject => "Ad report: " + GameName;

        internal static string Report => Body("إيه اللي ضايقك في الإعلان؟ اكتبه هنا، ولو معاك صورة ليه ابعتها.",
            "سيب السطور اللي تحت زي ما هي، بنلاقي بيها الإعلان.",
            GameName + " " + Application.version, SystemInfo.deviceModel + ", " + SystemInfo.operatingSystem, List);

        // ------------------------------------------------ plain text, checked by the self tests

        /// <summary>The list with one more on top. Each line is «2027-02-01 20:05|video|code»; the time is UTC.</summary>
        internal static string Add(string list, DateTime utc, string what, string code)
        {
            var lines = Lines(list);
            string clean = (code ?? "").Replace("\n", "").Replace("\r", "").Replace(Gap.ToString(), "").Trim();
            lines.Insert(0, utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + Gap + what + Gap + clean);
            if (lines.Count > Keep) lines.RemoveRange(Keep, lines.Count - Keep);
            return string.Join("\n", lines);
        }

        internal static string Drop(string list)
        {
            var lines = Lines(list);
            if (lines.Count > 0) lines.RemoveAt(0);
            return string.Join("\n", lines);
        }

        static List<string> Lines(string list)
        {
            var lines = new List<string>();
            foreach (var l in (list ?? "").Split('\n')) if (l.Split(Gap).Length == 3) lines.Add(l);
            return lines;
        }

        /// <summary>
        /// The mail's text: a question to answer, then what finds the ad. The second part is in English in every game, so
        /// that reports from all of them read the same; each code has a line to itself, to be copied with one long press.
        /// </summary>
        internal static string Body(string ask, string leave, string game, string phone, string list)
        {
            var b = new StringBuilder();
            b.Append(ask).Append("\n\n\n\n").Append("--------------------\n").Append(leave).Append("\n\n");
            b.Append("Game: ").Append(game).Append('\n');
            b.Append("Phone: ").Append(phone).Append('\n');
            var lines = Lines(list);
            if (lines.Count == 0) { b.Append("No ad has been shown on this phone yet.\n"); return b.ToString(); }
            b.Append("Last ads, newest first:\n");
            foreach (var l in lines)
            {
                var part = l.Split(Gap);
                b.Append('\n').Append(part[0]).Append(" UTC, ").Append(part[1]).Append(", ad response ID:\n").Append(part[2].Length > 0 ? part[2] : "(Google gave none)").Append('\n');
            }
            return b.ToString();
        }

        /// <summary>The address that opens the phone's mail app with the report written.</summary>
        internal static string Link(string address, string subject, string body)
            => "mailto:" + address + "?subject=" + Uri.EscapeDataString(subject) + "&body=" + Uri.EscapeDataString(body.Replace("\n", "\r\n"));
    }
}
