using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Progress follows the player to a new phone: iCloud on iPhone (the key-value store, signed in with the phone's
    /// Apple ID, no login screen), Google Play Games saved games on Android. PlayerPrefs stays the working copy;
    /// the cloud keeps one snapshot of it.
    ///
    /// Merging when both sides changed: anything that only grows (levels opened, stars, upgrades and items owned,
    /// best streaks) takes the larger of the two, so nothing earned is ever lost; values that go up and down (coins,
    /// what is worn, dates) come from whichever snapshot is newer.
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

        [Serializable]
        class Snap
        {
            public long t;
            public string[] k;
            public int[] v;
            public string paid;     // every coin pack ever bought (Paid); not there in snapshots from before 0.8.6
        }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Call after anything in the progress changed; the next push carries it.</summary>
        public static void Touch()
        {
            PlayerPrefs.SetString(StampKey, Now.ToString());
            _dirty = true;
        }

        static long LocalStamp => long.TryParse(PlayerPrefs.GetString(StampKey, "0"), out long t) ? t : 0;

        internal static string Pack()
        {
            RegisterAll();
            var keys = new List<string>();
            var vals = new List<int>();
            foreach (var kv in _keys)
            {
                if (!PlayerPrefs.HasKey(kv.Key)) continue;
                keys.Add(kv.Key);
                vals.Add(PlayerPrefs.GetInt(kv.Key));
            }
            return JsonUtility.ToJson(new Snap { t = LocalStamp, k = keys.ToArray(), v = vals.ToArray(), paid = PlayerPrefs.GetString(Paid.List, "") });
        }

        /// <summary>Folds a cloud snapshot into the local progress; true if anything local changed.</summary>
        internal static bool Merge(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            Snap s;
            try { s = JsonUtility.FromJson<Snap>(json); } catch { return false; }
            if (s?.k == null || s.v == null || s.k.Length != s.v.Length) return false;
            RegisterAll();
            bool cloudNewer = s.t > LocalStamp;
            bool changed = false;
            int walletHere = PlayerPrefs.GetInt(Paid.Coins, 0), wallet = Array.IndexOf(s.k, Paid.Coins), walletThere = wallet < 0 ? 0 : s.v[wallet];
            for (int i = 0; i < s.k.Length; i++)
            {
                if (!_keys.TryGetValue(s.k[i], out var rule)) continue;
                int local = PlayerPrefs.GetInt(s.k[i], 0), remote = s.v[i];
                int pick = rule == Rule.Max ? Math.Max(local, remote) : cloudNewer ? remote : local;
                if (pick != local || !PlayerPrefs.HasKey(s.k[i]))
                {
                    PlayerPrefs.SetInt(s.k[i], pick);
                    changed = true;
                }
            }
            changed |= Paid.Merge(s.paid, cloudNewer, walletHere, walletThere);
            if (cloudNewer) PlayerPrefs.SetString(StampKey, s.t.ToString());
            if (changed) PlayerPrefs.Save();
            Diagnostics.Breadcrumb("cloud merge " + (changed ? "changed" : "same"));
            return changed;
        }

        // ---------------------------------------------------------------- flow

        static bool _dirty, _backendStarted;
        static float _nextPush;

        /// <summary>Old installs retain their prior automatic sync; new installs default to local-only play.</summary>
        internal static void InitialisePreference()
        {
            if (PlayerPrefs.HasKey(EnabledKey)) return;
            PlayerPrefs.SetInt(EnabledKey, PlayerPrefs.HasKey(StampKey) ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, PlayerPrefs.HasKey(StampKey) ? 1 : 0) == 1;
            set
            {
                InitialisePreference();
                bool wasEnabled = Enabled;
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value || wasEnabled) return;
                RegisterAll();
                if (!_backendStarted) StartBackend();
                else Backend.Pull(Receive);
                _dirty = true;
            }
        }

        /// <summary>Raised when progress arrived from the cloud (the map should redraw).</summary>
        public static event Action Changed;

        static void Receive(string json)
        {
            if (!Enabled) return; // Ignore a callback that arrived after the player switched sync off.
            if (Merge(json)) Changed?.Invoke();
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
            InitialisePreference();
            if (Enabled) StartBackend();
        }

        /// <summary>Pushes at most every 20 seconds and pulls changes from other devices while enabled.</summary>
        public static void Tick()
        {
            if (!Enabled) return;
            if (!_backendStarted) StartBackend();
            if (Backend.ChangedElsewhere()) Backend.Pull(Receive);
            if (_dirty && Time.unscaledTime >= _nextPush) Push();
        }

        /// <summary>Sends the progress now when sync is enabled, including on backgrounding.</summary>
        public static void Push()
        {
            if (!Enabled) return;
            _dirty = false;
            _nextPush = Time.unscaledTime + 20f;
            Backend.Push(Pack());
        }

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
#elif UNITY_ANDROID && MAEDA_GPGS && !UNITY_EDITOR
            // Google Play Games saved games. Needs the Google Play Games plugin and the MAEDA_GPGS scripting define.
            static GooglePlayGames.BasicApi.SavedGame.ISavedGameClient Client =>
                GooglePlayGames.PlayGamesPlatform.Instance.SavedGame;
            static bool _signedIn;

            public static void Init(Action<string> got)
            {
                GooglePlayGames.PlayGamesPlatform.Activate();
                GooglePlayGames.PlayGamesPlatform.Instance.Authenticate(status =>
                {
                    _signedIn = status == GooglePlayGames.BasicApi.SignInStatus.Success;
                    if (_signedIn) Pull(got);
                });
            }

            static void Open(Action<GooglePlayGames.BasicApi.SavedGame.ISavedGameMetadata> then)
            {
                if (!_signedIn) return;
                Client.OpenWithAutomaticConflictResolution(CloudKey, GooglePlayGames.BasicApi.DataSource.ReadCacheOrNetwork,
                    GooglePlayGames.BasicApi.SavedGame.ConflictResolutionStrategy.UseMostRecentlySaved, (status, meta) =>
                    {
                        if (status == GooglePlayGames.BasicApi.SavedGame.SavedGameRequestStatus.Success) then(meta);
                    });
            }

            public static void Pull(Action<string> got) => Open(meta => Client.ReadBinaryData(meta, (status, data) =>
            {
                if (status == GooglePlayGames.BasicApi.SavedGame.SavedGameRequestStatus.Success && data != null && data.Length > 0)
                    got(System.Text.Encoding.UTF8.GetString(data));
            }));

            public static void Push(string json) => Open(meta =>
            {
                var update = new GooglePlayGames.BasicApi.SavedGame.SavedGameMetadataUpdate.Builder()
                    .WithUpdatedDescription("مائدة عم إبراهيم").Build();
                Client.CommitUpdate(meta, update, System.Text.Encoding.UTF8.GetBytes(json), (s, m) => { });
            });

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
