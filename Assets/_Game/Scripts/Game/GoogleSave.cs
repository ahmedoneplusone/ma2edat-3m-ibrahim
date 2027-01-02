using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Android's side of CloudSave: when a copy of the progress goes to Google, and when one comes back. There are two places
    /// (Plugins/Android/MaedaBackup.java), and both hold the same copy:
    ///
    ///   games   Google Play Games saved games, in the player's own account: a new phone, or two phones at once.
    ///   phone   Google Block Store, on the phone itself: deleting the game and bringing it back, also for a player who never
    ///           signed in anywhere.
    ///
    /// Under both, Android's own daily backup carries the save file (Editor/AndroidBackup.cs). Any of the three may come first,
    /// late, twice or never: joining is the same in every order (CloudSave.Merge, Wallet).
    ///
    /// A place is always read before it is written, and a purchase is closed at the store only when a place has its coins
    /// (<see cref="WhenKept"/>). Until then the store itself still holds it, and hands it over again to whatever install asks.
    /// </summary>
    static class GoogleSave
    {
        const float Between = 20f, Patience = 45f, CloseAfter = 30f, LookAgain = 120f;       // seconds

        /// <summary>The Java side, or a stand-in in the tests.</summary>
        internal interface IBridge
        {
            /// <summary>Says "in" with the player's id or "out".</summary>
            void Games();
            void SignIn();
            void Sync(bool games, int number, string seen, string copy, string label, int day);
            void Write(bool games, int number, string copy, string label, int day);
            void Leave(int number);
            /// <summary>«number|what|text», or empty.</summary>
            string Next();
        }

        sealed class Place
        {
            public bool games, usable, busy, look;
            public int number, sent, kept = -1, failed;
            public float since, next;
            public string seen = "", copy = "";
        }

        sealed class Waiting { public int change; public float until; public Action close; }

        static readonly Place Phone = new Place(), Games = new Place { games = true };
        static readonly Place[] Places = { Phone, Games };
        static readonly List<Waiting> Closing = new List<Waiting>();
        static IBridge _bridge;
        static Action<string> _found;
        static bool _started, _asking, _tapped;
        static int _change, _number;
        static float _listen, _askedAt;

        internal static Func<float> Clock = () => Time.realtimeSinceStartup;

        /// <summary>The player is signed in or out now: the settings draw their switch again.</summary>
        internal static event Action Turned;

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Forget();

        internal static void Forget()
        {
            foreach (var p in Places) { p.usable = p.busy = p.look = false; p.number = p.sent = p.failed = 0; p.kept = -1; p.since = p.next = 0f; p.seen = p.copy = ""; }
            Closing.Clear(); _bridge = null; _found = null; _started = _asking = _tapped = false; _change = _number = 0; _listen = _askedAt = 0f; Turned = null;
            Clock = () => Time.realtimeSinceStartup;
        }

        // ---------------------------------------------------------------- what CloudSave calls

        /// <summary>This build can use Google Play Games: its number is filled in (GoogleIds).</summary>
        internal static bool HasGames => GoogleIds.Games().Length > 0 || GamesForTests;
        internal static bool GamesForTests;
        internal static bool SignedIn => Games.usable;

        /// <summary>found joins a copy into the progress.</summary>
        internal static void Start(IBridge bridge, Action<string> found)
        {
            if (_started) return;
            _started = true; _bridge = bridge; _found = found;
            Phone.usable = Phone.look = true;
            if (HasGames) Ask(false);
        }

        static void Ask(bool tapped)
        {
            _asking = true; _tapped = tapped; _askedAt = Clock(); _listen = 0f;
            if (tapped) _bridge.SignIn(); else _bridge.Games();
        }

        /// <summary>Something in the progress changed.</summary>
        internal static void Touched() => _change++;

        /// <summary>He taps the switch: Google's own page opens if he is not in yet. Whoever he signs in as then owns this progress.</summary>
        internal static void SignIn()
        {
            if (!_started || !HasGames || Games.usable) return;
            Ask(true);
        }

        /// <summary>Back in the game: another phone may have played, or he signed in or out in Google's own app.</summary>
        internal static void Back()
        {
            if (!_started) return;
            foreach (var p in Places) { if (Clock() - p.since > LookAgain) p.look = true; if (p.failed > 0) p.next = 0f; }
            if (HasGames && !_asking) Ask(false);
        }

        /// <summary>The game goes to the background: what is new goes out now. Java finishes it while this code is asleep.</summary>
        internal static void Flush() { foreach (var p in Places) if (Free(p) && p.kept < _change) Sync(p); }

        /// <summary>
        /// Runs close once the progress as it is now, with the coins just paid for, is in every place that can be reached. A place
        /// that does not manage it in half a minute is not waited for: Google gives the money back for a purchase that stays open.
        /// </summary>
        internal static void WhenKept(Action close)
        {
            if (!_started) { close(); return; }
            Closing.Add(new Waiting { change = _change, until = Clock() + CloseAfter, close = close });
            foreach (var p in Places) p.next = 0f;
            Tick();
        }

        /// <summary>He wants to buy the same pack again, which the store allows only after the last one is closed.</summary>
        internal static void CloseNow() { foreach (var w in Closing.ToArray()) { Closing.Remove(w); w.close(); } }

        /// <summary>The switch was turned off.</summary>
        internal static void Stop() { CloseNow(); foreach (var p in Places) { if (p.busy) _bridge?.Leave(p.number); p.busy = false; p.look = true; } }

        // ---------------------------------------------------------------- the round

        internal static void Tick()
        {
            if (!_started) return;
            float now = Clock();
            if (now >= _listen)
            {
                bool waits = _asking || Phone.busy || Games.busy;
                _listen = now + (waits ? .1f : 1f);
                for (string news; !string.IsNullOrEmpty(news = _bridge.Next()); ) Hear(news);
            }
            if (_asking && now - _askedAt > Patience) _asking = false;
            foreach (var p in Places)
            {
                if (p.busy && now - p.since > Patience) { _bridge.Leave(p.number); Missed(p); }
                if (Free(p) && now >= p.next && (p.look || p.kept < _change)) Sync(p);
            }
            for (int i = Closing.Count - 1; i >= 0; i--)
            {
                var w = Closing[i];
                if (now < w.until && !Done(w.change)) continue;
                Closing.RemoveAt(i); w.close();
            }
        }

        /// <summary>Not while Google is being asked who plays: it may be somebody else now.</summary>
        static bool Free(Place p) => p.usable && !p.busy && !(p.games && _asking);

        static bool Done(int change)
        {
            if (_asking) return false;
            foreach (var p in Places) if (p.usable && p.kept < change) return false;
            return true;
        }

        static void Sync(Place p)
        {
            Carry(p);
            p.busy = true; p.number = ++_number; p.since = Clock(); _listen = 0f;
            _bridge.Sync(p.games, p.number, p.seen, p.copy, Label, Save.Unlocked);
        }

        static void Carry(Place p) { p.copy = CloudSave.Pack(); p.sent = _change; }

        static void Missed(Place p)
        {
            p.busy = false; p.failed++;
            p.next = Clock() + (Closing.Count > 0 ? 3f : Mathf.Min(300f, 15f * (1 << Mathf.Min(p.failed, 5))));
        }

        static void Hear(string news)
        {
            int a = news.IndexOf('|'), b = news.IndexOf('|', a + 1);
            if (a < 0 || b < 0 || !int.TryParse(news.Substring(0, a), NumberStyles.None, CultureInfo.InvariantCulture, out int number)) return;
            string what = news.Substring(a + 1, b - a - 1), text = news.Substring(b + 1);
            if (number == 0) { Who(what == "in" ? text : null); return; }
            var p = Array.Find(Places, x => x.busy && x.number == number);
            if (p == null) { if (what == "open") _bridge.Leave(number); return; }        // an answer that came too late
            switch (what)
            {
                case "found": _found(text); break;
                case "open": Carry(p); p.since = Clock(); _bridge.Write(p.games, number, p.copy, Label, Save.Unlocked); break;
                case "kept": p.busy = p.look = false; p.failed = 0; p.seen = p.copy; p.kept = p.sent; p.next = Closing.Exists(w => w.change > p.kept) ? 0f : Clock() + Between; break;
                default:
                    Debug.Log("[Maeda] backup, " + (p.games ? "Google Play Games: " : "phone: ") + text);
                    Missed(p); break;
            }
        }

        const string OwnerKey = "maeda.cloud.owner";

        /// <summary>
        /// Somebody else's account on this phone must not quietly get this progress, with the coins in it. The first account that
        /// signs in owns it; another one joins only when the player turns the switch on himself.
        /// </summary>
        static void Who(string player)
        {
            bool tapped = _tapped, was = Games.usable; _asking = _tapped = false;
            string owner = string.IsNullOrEmpty(player) ? "" : Paid.Number("player", player), known = PlayerPrefs.GetString(OwnerKey, "");
            bool his = owner.Length > 0 && (known.Length == 0 || known == owner || tapped);
            if (his && known != owner)
            {
                PlayerPrefs.SetString(OwnerKey, owner); PlayerPrefs.Save();
                Games.seen = ""; Games.kept = -1; Games.look = true;        // another drawer: nothing seen in it yet
            }
            Games.usable = his;
            if (!his && Games.busy) { _bridge.Leave(Games.number); Games.busy = false; }
            if (his && !was) { Games.look = true; Games.next = 0f; }
            if (his != was || tapped) Turned?.Invoke();
        }

        /// <summary>What the player sees beside the copy in Google Play Games.</summary>
        static string Label => "يوم " + Save.Unlocked.ToString(CultureInfo.InvariantCulture) + "، " + Save.Coins.ToString(CultureInfo.InvariantCulture) + " عملة";

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>The phone's folder that no backup takes along: the install's mark lives there (Wallet.Open).</summary>
        internal static string Unsaved()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var folder = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
            return folder.Call<string>("getAbsolutePath");
        }

        internal sealed class Bridge : IBridge
        {
            readonly AndroidJavaClass _java = new AndroidJavaClass("maeda.MaedaBackup");
            public Bridge()
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _java.CallStatic("start", activity);
            }
            public void Games() => _java.CallStatic("games");
            public void SignIn() => _java.CallStatic("signIn");
            public void Sync(bool games, int number, string seen, string copy, string label, int day) => _java.CallStatic("sync", games, number, seen, copy, label, (long)day);
            public void Write(bool games, int number, string copy, string label, int day) => _java.CallStatic("write", games, number, copy, label, (long)day);
            public void Leave(int number) => _java.CallStatic("leave", number);
            public string Next() => _java.CallStatic<string>("next");
        }
#endif
    }
}
