using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Progress follows the player to a new phone: iCloud on iPhone (the key-value store, signed in with the phone's
    /// Apple ID, no login screen), and Google on Android (GoogleSave: Google Play Games and the phone's own Block Store).
    /// PlayerPrefs stays the working copy; the cloud keeps one snapshot of it.
    ///
    /// Merging when both sides changed: anything that only grows (levels opened, stars, upgrades and items owned,
    /// best streaks) takes the larger of the two, so nothing earned is ever lost; values that go up and down (coins,
    /// what is worn, dates) come from whichever snapshot is newer. On Android coins are added up instead (Wallet), because
    /// there an empty new install can meet its old progress late.
    ///
    /// Settings (music, sounds, vibration) are per device and are not synced.
    /// </summary>
    public static class CloudSave
    {
        public enum Rule { Max, Latest }

        internal static readonly Dictionary<string, Rule> _keys = new Dictionary<string, Rule>();
        const string EnabledKey = "maeda.cloud.enabled";
        const string StampKey = "maeda.cloud.stamp";     // unix seconds of the last local change
        const string CloudKey = "maeda_progress_v1";

        /// <summary>Registers a PlayerPrefs int key as part of the synced progress.</summary>
        public static void Track(string key, Rule rule) => _keys[key] = rule;

        static bool _registered;

        internal static void RegisterAll()
        {
            if (_registered) return;
            _registered = true;
            Track("maeda.unlocked", Rule.Max);
            Track("maeda.coins", Rule.Latest);      // with what was paid for added back in Paid.Merge
            Track(Paid.NoAdsKey, Rule.Max);
            Track("maeda.expanded", Rule.Latest);
            Track("maeda.best.endless", Rule.Max);
            Track("maeda.best.rush", Rule.Max);
            for (int n = 1; n <= LevelDef.Total; n++) Track("maeda.stars." + n, Rule.Max);
            foreach (var d in Upgrades.All)
            {
                Track(d.save, Rule.Max);
                Track(d.save + ".until", Rule.Latest);
                Track(d.save + ".target", Rule.Latest);
                // the three ranks of 0.8 and before: only read, and an old phone may still send them
                Track("maeda." + d.key, Rule.Max);
                Track("maeda." + d.key + ".until", Rule.Latest);
                Track("maeda." + d.key + ".target", Rule.Latest);
            }
            foreach (var legacy in new[] { "up_boil", "up_eggplate", "up_tpan", "up_tplate" })
            {
                Track("maeda." + legacy, Rule.Max);
                Track("maeda." + legacy + ".until", Rule.Latest);
                Track("maeda." + legacy + ".target", Rule.Latest);
            }
            foreach (var key in Recipes.MasteryKeys) Track("maeda.mastery." + key, Rule.Max);
            for (int id = 0; id < Friends.Count; id++) Track("maeda.friend." + id, Rule.Max);
            Weekly.TrackCloud();
            Extras.TrackCloud();
        }

        // ---------------------------------------------------------------- snapshot

        /// <summary>Saves go to Google here, and coins are counted by install (Wallet). Everywhere else nothing of that runs.</summary>
        internal static bool Google => GoogleForTests ?? Application.platform == RuntimePlatform.Android;
        internal static bool? GoogleForTests;

        [Serializable]
        class Snap
        {
            public long t;
            public string[] k;
            public int[] v;
            public string paid;     // every coin pack ever bought (Paid); not there in snapshots from before 0.8.6
        }

        /// <summary>Android's: with the book of coins. A class of its own, so the iPhone's snapshot stays as it was.</summary>
        [Serializable]
        class GoogleSnap : Snap { public string book; }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Call after anything in the progress changed; the next push carries it.</summary>
        public static void Touch()
        {
            PlayerPrefs.SetString(StampKey, Now.ToString());
            _dirty = true;
            if (Google) { Wallet.Count(); GoogleSave.Touched(); }
        }

        static long LocalStamp => long.TryParse(PlayerPrefs.GetString(StampKey, "0"), out long t) ? t : 0;

        internal static string Pack()
        {
            RegisterAll();
            if (Google) Wallet.Count();
            var keys = new List<string>();
            var vals = new List<int>();
            foreach (var kv in _keys)
            {
                if (!PlayerPrefs.HasKey(kv.Key)) continue;
                keys.Add(kv.Key);
                vals.Add(PlayerPrefs.GetInt(kv.Key));
            }
            var snap = Google ? new GoogleSnap { book = PlayerPrefs.GetString(Wallet.BookKey, "") } : new Snap();
            snap.t = LocalStamp; snap.k = keys.ToArray(); snap.v = vals.ToArray(); snap.paid = PlayerPrefs.GetString(Paid.List, "");
            return JsonUtility.ToJson(snap);
        }

        /// <summary>Folds a cloud snapshot into the local progress; true if anything local changed.</summary>
        internal static bool Merge(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            Snap s;
            try { s = Google ? JsonUtility.FromJson<GoogleSnap>(json) : JsonUtility.FromJson<Snap>(json); } catch { return false; }
            if (s?.k == null || s.v == null || s.k.Length != s.v.Length) return false;
            RegisterAll();
            bool cloudNewer = s.t > LocalStamp || Google && Further(s);
            bool changed = false;
            int walletHere = PlayerPrefs.GetInt(Paid.Coins, 0), wallet = Array.IndexOf(s.k, Paid.Coins), walletThere = wallet < 0 ? 0 : s.v[wallet];
            for (int i = 0; i < s.k.Length; i++)
            {
                if (!_keys.TryGetValue(s.k[i], out var rule) || Google && Apart(s.k[i])) continue;
                if (Google && s.k[i] == "maeda.expanded") rule = Rule.Max;       // bought with coins that stay spent
                int local = PlayerPrefs.GetInt(s.k[i], 0), remote = s.v[i];
                int pick = rule == Rule.Max ? Math.Max(local, remote) : cloudNewer ? remote : local;
                if (pick != local || !PlayerPrefs.HasKey(s.k[i]))
                {
                    PlayerPrefs.SetInt(s.k[i], pick);
                    changed = true;
                }
            }
            if (Google) { changed |= Timers(s); changed |= Wallet.Merge(((GoogleSnap)s).book, s.paid); Wallet.Met(); }
            else changed |= Paid.Merge(s.paid, cloudNewer, walletHere, walletThere);
            if (cloudNewer) PlayerPrefs.SetString(StampKey, s.t.ToString());
            if (changed) PlayerPrefs.Save();
            Diagnostics.Breadcrumb("cloud merge " + (changed ? "changed" : "same"));
            return changed;
        }

        // ---------------------------------------------------------------- Android's own rules

        /// <summary>A new install meets progress that is at least as far: what is worn, the gift streak and the like come from there, although this phone's clock is later.</summary>
        static bool Further(Snap s)
        {
            int at = Array.IndexOf(s.k, "maeda.unlocked");
            return Wallet.Blank && (at < 0 ? 1 : s.v[at]) >= PlayerPrefs.GetInt("maeda.unlocked", 1);
        }

        /// <summary>Joined below and in Wallet, not key by key.</summary>
        static bool Apart(string key) => key == Paid.Coins || key.EndsWith(".until", StringComparison.Ordinal) || key.EndsWith(".target", StringComparison.Ordinal);

        /// <summary>
        /// Upgrades on their way. Both phones' coins count, so an upgrade paid for on either must go on: the further one stays,
        /// with its own clock. One that has arrived already is behind the step it led to, and ends by itself (Upgrades.Complete).
        /// </summary>
        static bool Timers(Snap s)
        {
            bool changed = false;
            for (int i = 0; i < s.k.Length; i++)
            {
                if (!s.k[i].EndsWith(".target", StringComparison.Ordinal) || !_keys.ContainsKey(s.k[i])) continue;
                string until = s.k[i].Substring(0, s.k[i].Length - 6) + "until";
                int at = Array.IndexOf(s.k, until), here = PlayerPrefs.GetInt(s.k[i], 0), ends = at < 0 ? 0 : s.v[at];
                if (s.v[i] < here || s.v[i] == here && (here == 0 || ends >= PlayerPrefs.GetInt(until, 0))) continue;
                PlayerPrefs.SetInt(s.k[i], s.v[i]); PlayerPrefs.SetInt(until, ends);
                changed = true;
            }
            return changed;
        }

        // ---------------------------------------------------------------- flow

        static bool _dirty, _backendStarted;
        static float _nextPush;

        /// <summary>Old installs retain their prior automatic sync; new installs default to local-only play, and on Android to the backup, because coins are sold.</summary>
        internal static void InitialisePreference()
        {
            if (PlayerPrefs.HasKey(EnabledKey)) return;
            PlayerPrefs.SetInt(EnabledKey, PlayerPrefs.HasKey(StampKey) || Google ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, PlayerPrefs.HasKey(StampKey) || Google ? 1 : 0) == 1;
            set
            {
                InitialisePreference();
                bool wasEnabled = Enabled;
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value && wasEnabled && Google) GoogleSave.Stop();
                if (!value || wasEnabled) return;
                RegisterAll();
                if (!_backendStarted) StartBackend();
                else Backend.Pull(Receive);
                _dirty = true;
            }
        }

        /// <summary>
        /// The switch in the settings. On Android it is on only when the copy really goes to the player's Google account, and a
        /// tap opens Google's own sign-in page when he is not in yet. What the phone itself keeps needs no account.
        /// </summary>
        public static bool Switch
        {
            get => Enabled && (!Google || !GoogleSave.HasGames || GoogleSave.SignedIn);
            set { Enabled = value; if (value && Google) GoogleSave.SignIn(); }
        }

        /// <summary>Android, with Google Play Games in this build, and the player is not signed in: coins he buys would not follow him to a new phone by themselves.</summary>
        public static bool CanSignIn => Google && GoogleSave.HasGames && !(Enabled && GoogleSave.SignedIn);

        /// <summary>Runs done when the progress as it is now is safe away from this install, or at once where there is no such place.</summary>
        internal static void WhenKept(Action done) { if (Google && Enabled) GoogleSave.WhenKept(done); else done(); }

        /// <summary>Raised when progress arrived from the cloud (the map should redraw).</summary>
        public static event Action Changed;

        static void Receive(string json)
        {
            if (!Enabled) return; // Ignore a callback that arrived after the player switched sync off.
            if (Merge(json)) { if (Google) GoogleSave.Touched(); Changed?.Invoke(); }      // Google's other place has not got it yet
            _dirty = true;
        }

        static void StartBackend()
        {
            if (_backendStarted) return;
            _backendStarted = true;
            Backend.Init(Receive);
        }

        /// <summary>At start-up, fetch a cloud snapshot only when the player enabled sync.</summary>
        public static void Start()
        {
            RegisterAll();
#if UNITY_ANDROID && !UNITY_EDITOR
            string mark = null;
            try { mark = System.IO.Path.Combine(GoogleSave.Unsaved(), "maeda-install"); } catch (Exception e) { Debug.LogWarning("[Maeda] no place for the install's mark: " + e.Message); }
            Wallet.Open(() => { try { return mark != null && System.IO.File.Exists(mark) ? System.IO.File.ReadAllText(mark) : ""; } catch { return ""; } },
                name => { try { if (mark == null) return false; System.IO.File.WriteAllText(mark, name); return true; } catch { return false; } });
#endif
            InitialisePreference();
            if (Enabled) StartBackend();
        }

        /// <summary>Pushes at most every 20 seconds and pulls changes from other devices while enabled.</summary>
        public static void Tick()
        {
            if (!Enabled) return;
            if (!_backendStarted) StartBackend();
            if (Google) { GoogleSave.Tick(); return; }
            if (Backend.ChangedElsewhere()) Backend.Pull(Receive);
            if (_dirty && Time.unscaledTime >= _nextPush) Push();
        }

        /// <summary>Sends the progress now when sync is enabled, including on backgrounding.</summary>
        public static void Push()
        {
            if (!Enabled) return;
            if (Google) { GoogleSave.Flush(); return; }
            _dirty = false;
            _nextPush = Time.unscaledTime + 20f;
            Backend.Push(Pack());
        }

        /// <summary>The game is in front again.</summary>
        public static void Back() { if (Google && Enabled) GoogleSave.Back(); }

        // ---------------------------------------------------------------- backends

        static class Backend
        {
#if UNITY_IOS && !UNITY_EDITOR
            [DllImport("__Internal")] static extern void _MaedaKVStart();
            [DllImport("__Internal")] static extern void _MaedaKVSet(string key, string value);
            [DllImport("__Internal")] static extern string _MaedaKVGet(string key);
            [DllImport("__Internal")] static extern bool _MaedaKVChanged();

            public static void Init(Action<string> got) { _MaedaKVStart(); got(_MaedaKVGet(CloudKey)); }
            public static void Pull(Action<string> got) => got(_MaedaKVGet(CloudKey));
            public static void Push(string json) => _MaedaKVSet(CloudKey, json);
            public static bool ChangedElsewhere() => _MaedaKVChanged();
#elif UNITY_ANDROID && !UNITY_EDITOR
            // GoogleSave does the rest: it reads and writes by itself, and never through Pull and Push.
            public static void Init(Action<string> got)
            {
                try { GoogleSave.Start(new GoogleSave.Bridge(), got); } catch (Exception e) { Debug.LogWarning("[Maeda] no backup at Google: " + e.Message); }
            }
            public static void Pull(Action<string> got) { }
            public static void Push(string json) { }
            public static bool ChangedElsewhere() => false;
#else
            // Editor and other platforms: no cloud, the local copy is all there is.
            public static void Init(Action<string> got) { }
            public static void Pull(Action<string> got) { }
            public static void Push(string json) { }
            public static bool ChangedElsewhere() => false;
#endif
        }
    }
}
