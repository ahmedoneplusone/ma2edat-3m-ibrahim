using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Music, street ambience, effects and voices live under Resources/Audio. The approved web recordings and music
    /// are imported by the audio tools; each channel can be adjusted separately and its setting is saved.
    /// </summary>
    public sealed class Sound : MonoBehaviour
    {
        static Sound _i;
        AudioSource _music, _musicB, _street;
        readonly List<AudioSource> _pool = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        string _musicName;
        float _fade = 1f;

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt("maeda.music", 1) == 1;
            set { PlayerPrefs.SetInt("maeda.music", value ? 1 : 0); PlayerPrefs.Save(); if (_i != null) { _i.UpdateMusicTransport(); _i.ApplyVolumes(); } }
        }

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt("maeda.sound", 1) == 1;
            set
            {
                MigrateChannels();
                PlayerPrefs.SetInt("maeda.sound", value ? 1 : 0);
                PlayerPrefs.Save();
                if (_i == null) return;
                if (!value) _i.SilenceEffects();
                _i.ApplyVolumes();
            }
        }

        // Preserve the old single mute setting the first time any channel is changed.
        static void MigrateChannels()
        {
            int legacy = PlayerPrefs.GetInt("maeda.sound", 1);
            if (!PlayerPrefs.HasKey("maeda.voice")) PlayerPrefs.SetInt("maeda.voice", legacy);
            if (!PlayerPrefs.HasKey("maeda.street")) PlayerPrefs.SetInt("maeda.street", legacy);
        }

        public static bool VoiceOn
        {
            get => PlayerPrefs.GetInt("maeda.voice", PlayerPrefs.GetInt("maeda.sound", 1)) == 1;
            set
            {
                MigrateChannels(); PlayerPrefs.SetInt("maeda.voice", value ? 1 : 0); PlayerPrefs.Save();
                if (_i != null && !value) _i.CutVoices();
            }
        }

        public static bool StreetOn
        {
            get => PlayerPrefs.GetInt("maeda.street", PlayerPrefs.GetInt("maeda.sound", 1)) == 1;
            set
            {
                MigrateChannels(); PlayerPrefs.SetInt("maeda.street", value ? 1 : 0); PlayerPrefs.Save();
                if (_i != null) _i.SetStreet(_i._inStreet);
            }
        }

        internal static void RefreshSettings() { if (_i != null) _i.ApplyVolumes(); }

        /// <summary>Silence under a full-screen ad (true), and everything back where it was after it (false).</summary>
        public static void Hush(bool on)
        {
            AudioListener.pause = on;
            if (!on && Application.isPlaying) I.StartCoroutine(TakeAudioBack());
        }

        // Google's ads switch the iPhone's audio session to one that the ring switch silences, and may let go of it a moment
        // after the ad has gone. The game's sound plays through the switch (MaedaAudioSession.mm), so it is taken back.
        static IEnumerator TakeAudioBack()
        {
            MaedaAudioSessionRestore();
            yield return new WaitForSecondsRealtime(.5f);
            MaedaAudioSessionRestore();
            yield return new WaitForSecondsRealtime(1.5f);
            MaedaAudioSessionRestore();
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void MaedaAudioSessionRestore();
#else
        static void MaedaAudioSessionRestore() { }
#endif

        public enum Channel { Music, Voice, Effects, Street }
        static string VolumeKey(Channel channel) => "maeda.volume." + channel.ToString().ToLowerInvariant();
        public static int Volume(Channel channel) => Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey(channel), 100), 0, 100);
        public static void SetVolume(Channel channel, int value, bool save = true)
        {
            PlayerPrefs.SetInt(VolumeKey(channel), Mathf.Clamp(value, 0, 100));
            if (_i != null) _i.ApplyVolumes();
            if (save) PlayerPrefs.Save();
        }
        static float Gain(Channel channel) => Volume(channel) / 100f;

        // Music sits about 9 dB under a voice on a phone's speaker, and over the street. It used to be 25 dB under, which is
        // silence on a phone (measured 2027-01-01, above 450 Hz, where a phone begins).
        const float MusicVol = .6f, StreetVol = .24f, TalkingMusicVol = .2f;

        static Sound I
        {
            get
            {
                if (_i == null)
                {
                    var go = new GameObject("Sound");
                    if (Application.isPlaying) DontDestroyOnLoad(go);
                    _i = go.AddComponent<Sound>();
                    _i.Setup();
                }
                return _i;
            }
        }

        void Setup()
        {
            _music = Source(true);
            _musicB = Source(true);
            _street = Source(true);
            for (int k = 0; k < 12; k++) _pool.Add(Source(false));
            for (int k = 0; k < 3; k++) _voices.Add(Source(false));
            _streetChoice = Random.Range(0, 2);
        }

        // Voices get their own sources, apart from the effects pool, so that a line can be stopped when the screen
        // changes and so that two people never talk at once.
        readonly List<AudioSource> _voices = new List<AudioSource>();
        readonly Dictionary<AudioSource, float> _voiceBase = new Dictionary<AudioSource, float>();
        readonly Dictionary<AudioSource, int> _voiceGeneration = new Dictionary<AudioSource, int>();
        AudioSource _activeVoice;
        float _voiceUntil = -9f;
        object _voiceOwner;
        public static bool VoiceActive => _i != null && Time.unscaledTime < _i._voiceUntil;

        /// <summary>Cuts every voice line short. Called when the screen changes, so nobody talks into the next screen.</summary>
        public static void StopVoices() { if (_i != null) _i.CutVoices(); }

        void CutVoices()
        {
            StopVoiceSources();
            _voiceUntil = -9f;
            _voiceOwner = null;
            _lastUncle = -9f;
            _lastBurnWarning = -9f;
            _duckUntil = -9f;
        }

        void StopVoiceSources()
        {
            foreach (var source in _voices)
            {
                source.Stop();
                _voiceGeneration[source] = _voiceGeneration.TryGetValue(source, out int generation) ? generation + 1 : 1;
            }
            _activeVoice = null;
        }

        /// <summary>Plays one voice line, unless somebody is still talking. Returns false when it was skipped.</summary>
        bool PlayVoiceClip(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return false;
            float now = Time.unscaledTime;
            if (now < _voiceUntil) return false;            // one voice at a time: nobody talks over anybody
            AudioSource src = null;
            foreach (var s in _voices) if (!s.isPlaying) { src = s; break; }
            if (src == null) { src = _voices[0]; src.Stop(); }
            _voiceGeneration[src] = _voiceGeneration.TryGetValue(src, out int generation) ? generation + 1 : 1;
            _activeVoice = src;
            src.clip = clip;
            src.pitch = pitch;
            _voiceBase[src] = volume;
            src.volume = volume * Gain(Channel.Voice);
            src.Play();
            _voiceUntil = now + clip.length / Mathf.Max(0.1f, pitch) + 0.12f;
            return true;
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        AudioClip Clip(string path)
        {
            if (_clips.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + path);
            if (c == null) Debug.LogWarning("[Maeda] missing sound Audio/" + path);
            _clips[path] = c;
            return c;
        }

        void ApplyVolumes()
        {
            _music.volume = MusicOn ? MusicVol * _fade * _duck * Gain(Channel.Music) : 0f;
            _musicB.volume = MusicOn && _fade < 1f ? MusicVol * (1f - _fade) * _duck * Gain(Channel.Music) : 0f;
            _street.volume = StreetOn && _street.isPlaying ? (VoiceActive ? .055f : StreetVol) * Gain(Channel.Street) : 0f;
            foreach (var source in _pool) source.volume = Gain(Channel.Effects);
            foreach (var source in _voices)
                if (_voiceBase.TryGetValue(source, out float volume)) source.volume = volume * Gain(Channel.Voice);
        }

        void SilenceEffects()
        {
            foreach (var source in _pool) source.Stop();
            foreach (var source in _loops.Values) source.volume = 0f;
        }

        int _theme;
        bool _inStreet;
        internal static int NextTheme(int current) => current == 1 ? 2 : 1;
        int _menuTurn;
        internal static string MenuTrack(int turn) => (turn & 1) == 0 ? "menu" : "menu2";
        internal static int NextStreet(int current) => current == 0 ? 1 : 0;
        internal static bool InStreet => _i != null && _i._inStreet;
        internal static string CurrentMusic => _i == null ? null : _i._musicName;

        public static void StartShift()
        {
            var sound = I;
            sound._streetChoice = NextStreet(sound._streetChoice);
            sound.PlayMusic("play");
        }

        /// <summary>"menu" on the map and home, the two approved web tracks for shifts. The web home screen has no
        /// music; the menu track is the port's own and is kept deliberately.</summary>
        public static void Music(string name) => I.PlayMusic(name);

        void PlayMusic(string name)
        {
            if (!Application.isPlaying) return;
            // The menu music plays on the map and the home screen (Ahmed, 2026-12-24: "there was a main menu music and
            // no longer is there"). Four hummed takes of his since 2026-12-25: two take turns on the menus and two livelier
            // ones in the kitchen. Docs/sound-credits.md says how they were cleaned and altered.
            if (name == "play") { _theme = NextTheme(_theme); name = "day" + _theme; }
            if (_musicName == name) return;
            var clip = Clip("Music/" + (name == "menu" ? MenuTrack(_menuTurn++) : name));
            // A missing menu track used to mean a silent menu with nothing said. Any of the game's own tracks beats that.
            if (clip == null && name == "menu") clip = Clip("Music/day1");
            if (clip == null) { Debug.LogError("[Maeda] no music for " + name); return; }
            _musicName = name;
            (_music, _musicB) = (_musicB, _music);
            _music.clip = clip; _music.pitch = 1f;
            _music.time = 0f;
            _fade = 0f;
            _music.Play();
            UpdateMusicTransport();
            ApplyVolumes();
        }

        /// <summary>The music leans forward in the last seconds of a shift.</summary>
        public static void Hurry(bool on) { if (_i != null && _i._music != null) _i._music.pitch = on ? 1.08f : 1f; }

        void UpdateMusicTransport()
        {
            if (_music.clip == null) return;
            // The menu track is not tied to the street: it plays on the map, where _inStreet is false.
            bool audible = _inStreet || _musicName == "menu";
            if (audible && MusicOn) { if (!_music.isPlaying) _music.UnPause(); }
            else { _music.Pause(); _musicB.Pause(); }
        }

        public static void Street(bool on) => I.SetStreet(on);

        int _streetChoice;
        string _streetClip;
        // A shorter neighborhood recording must never be seeked past its end.
        internal static float StreetOffsetLimit(float seconds) => Mathf.Min(30f, Mathf.Max(0f, seconds - .05f));

        void SetStreet(bool on)
        {
            if (!Application.isPlaying) return;
            _inStreet = on;
            UpdateMusicTransport();
            string want = _streetChoice == 0 ? "Ambience/khan" : "Ambience/garden";
            bool audible = on && StreetOn;
            if (audible && _street.isPlaying && _streetClip != want) _street.Stop();
            if (audible && !_street.isPlaying)
            {
                var clip = Clip(want) ?? Clip(_streetChoice == 0 ? "Ambience/garden" : "Ambience/khan");
                if (clip == null) { _streetClip = null; ApplyVolumes(); return; }
                _streetClip = want;
                _street.clip = clip;
                _street.time = Random.Range(0f, StreetOffsetLimit(clip.length));
                _street.Play();
            }
            else if (!audible) _street.Stop();
            ApplyVolumes();
        }

        /// <summary>An effect. Pitch varies a little so repeats don't sound mechanical.</summary>
        public static void Play(string name, float volume = 1f, float pitchJitter = 0.06f) { Heard?.Invoke(name, volume); I.PlayOne("Sfx/" + name, volume, pitchJitter); }
        /// <summary>The picture tool listens here, to lay the same sounds under the film of a shift.</summary>
        public static System.Action<string, float> Heard;

        float _lastFootstep = -9f;
        int _shoe;
        internal static bool FootstepDue(float last, float now) => now - last >= .405f;

        /// <summary>One quiet recorded footstep, shared and rate-limited across all walking customers.</summary>
        public static void Footstep()
        {
            if (!SoundOn || !Application.isPlaying) return;
            var sound = I; float now = Time.unscaledTime;
            if (!FootstepDue(sound._lastFootstep, now)) return;
            sound._lastFootstep = now; sound._shoe = (sound._shoe + 1) % 3;
            sound.PlayOne("Sfx/step" + sound._shoe, .105f, 0f);
        }

        /// <summary>A voice line: kind is man, woman, oldman, oldwoman, kid or cook; mood is order, happy or angry.</summary>
        /// <summary>
        /// Returns the duration actually played. Silent or interrupted requests get no speech animation.
        /// </summary>
        public static float Voice(string kind, string mood, object owner = null) => I.PlayVoice(kind, mood, owner);

        /// <summary>A customer's thank-you. It cuts in on another customer's order, never on عم إبراهيم; 0 when he is talking.</summary>
        public static float Thanks(string kind, object owner)
        {
            if (CustomerVoiceActive(_i != null ? _i._voiceOwner : null) && _i._voiceMood == "order") FinishCustomerVoice(_i._voiceOwner);
            return I.PlayVoice(kind, "happy", owner);
        }
        string _voiceMood = "";

        internal static bool VoiceOwnedBy(object current, object requested, bool active)
            => active && current != null && ReferenceEquals(current, requested);
        internal static bool CustomerVoiceActive(object owner)
            => _i != null && VoiceOwnedBy(_i._voiceOwner, owner, Time.unscaledTime < _i._voiceUntil);
        internal static float VoiceFadeGain(float elapsed) => Mathf.Clamp01(1f - elapsed / .085f);

        IEnumerator FadeCustomerLine(AudioSource source, int generation, float startingVolume)
        {
            float elapsed = 0f;
            while (elapsed < .085f && source != null && _voiceGeneration.TryGetValue(source, out int current) && current == generation)
            {
                elapsed += Time.unscaledDeltaTime;
                source.volume = startingVolume * VoiceFadeGain(elapsed);
                yield return null;
            }
            if (source != null && _voiceGeneration.TryGetValue(source, out int last) && last == generation) source.Stop();
        }

        public static void FinishCustomerVoice(object owner)
        {
            if (_i == null || !VoiceOwnedBy(_i._voiceOwner, owner, Time.unscaledTime < _i._voiceUntil)) return;
            var source = _i._activeVoice;
            if (source != null && _i._voiceGeneration.TryGetValue(source, out int generation))
                _i.StartCoroutine(_i.FadeCustomerLine(source, generation, source.volume));
            _i._activeVoice = null;
            _i._voiceOwner = null;
            _i._voiceUntil = -9f;
            _i._duckUntil = -9f;
        }

        Dictionary<string, List<AudioClip>> _people;
        readonly Dictionary<string, int> _lastTake = new Dictionary<string, int>();

        float PlayVoice(string kind, string mood, object owner)
        {
            if (!VoiceOn || !Application.isPlaying || Time.unscaledTime < _voiceUntil) return 0;
            if (_people == null)
            {
                _people = new Dictionary<string, List<AudioClip>>();
                foreach (var c in Resources.LoadAll<AudioClip>("Audio/Voices/People"))
                {
                    string key = c.name;
                    int us = key.LastIndexOf('_');
                    if (us > 0 && int.TryParse(key.Substring(us + 1), out _)) key = key.Substring(0, us);
                    if (!_people.TryGetValue(key, out var list)) _people[key] = list = new List<AudioClip>();
                    list.Add(c);
                }
            }
            string pool = kind + "_" + mood;
            if (!_people.TryGetValue(pool, out var takes) || takes.Count == 0) return 0;
            int pick = Random.Range(0, takes.Count);
            if (takes.Count > 1 && _lastTake.TryGetValue(pool, out int last) && pick == last)
                pick = (pick + 1) % takes.Count;
            var clip = takes[pick];
            if (!PlayVoiceClip(clip, .95f, 1)) return 0;
            _voiceOwner = owner; _voiceMood = mood;
            _lastTake[pool] = pick;
            _duckUntil = Time.unscaledTime + clip.length;
            return clip.length;
        }

        /// <summary>
        /// One of عم إبراهيم's lines: hader, yalla, bilhana, ya_waly, kol_elneam, ya_sater, maalesh, madad, madad_long. His recorded takes live in
        /// Resources/Audio/Voices/Uncle as &lt;line&gt;.ogg or &lt;line&gt;_1.ogg, _2... (one is picked at random).
        /// </summary>
        public static void Uncle(params string[] lines) { I.PlayUncle(lines, false); }

        /// <summary>A burn is urgent, but repeated burns must not restart the same warning over and over.</summary>
        public static bool BurnWarning() => I.PlayUncle(new[] { "ya_sater_ya_rab", "ya_sater" }, true);

        Dictionary<string, List<AudioClip>> _uncle;

        float _lastBurnWarning = -9f;

        bool PlayUncle(string[] lines, bool urgent)
        {
            if (!VoiceOn || !Application.isPlaying) return false;
            if (urgent && Time.unscaledTime - _lastBurnWarning < 4f) return false;
            if (_uncle == null)
            {
                _uncle = new Dictionary<string, List<AudioClip>>();
                foreach (var c in Resources.LoadAll<AudioClip>("Audio/Voices/Uncle"))
                {
                    string key = c.name;
                    int us = key.LastIndexOf('_');
                    if (us > 0 && int.TryParse(key.Substring(us + 1), out _)) key = key.Substring(0, us);
                    if (!_uncle.TryGetValue(key, out var list)) _uncle[key] = list = new List<AudioClip>();
                    list.Add(c);
                }
            }
            // the first line that has a real recording wins; the others are stand-ins
            List<AudioClip> takes = null;
            foreach (var l in lines) if (_uncle.TryGetValue(l, out var t) && t.Count > 0) { takes = t; break; }

            if (takes != null)
            {
                var clip = takes[Random.Range(0, takes.Count)];
                if (urgent)
                {
                    StopVoiceSources();
                    _voiceUntil = -9f;
                    _voiceOwner = null;
                }
                if (PlayVoiceClip(clip, 1f, 1f))
                {
                    _voiceOwner = null;
                    _lastUncle = Time.unscaledTime;
                    if (urgent) _lastBurnWarning = _lastUncle;
                    _duckUntil = _lastUncle + clip.length;      // music steps back while he talks
                    return true;
                }
            }
            return false;
        }

        float _lastUncle = -9f, _duckUntil = -9f, _duck = 1f;

        void PlayOne(string path, float volume, float jitter, float pitch = 1f)
        {
            if (!SoundOn || !Application.isPlaying) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(path, out float last) && now - last < 0.04f) return;   // no stacked copies
            _lastPlayed[path] = now;
            var clip = Clip(path);
            if (clip == null) return;
            AudioSource src = null;
            foreach (var s in _pool) if (!s.isPlaying) { src = s; break; }
            if (src == null) src = _pool[0];
            src.pitch = pitch * (1f + Random.Range(-jitter, jitter));
            src.volume = Gain(Channel.Effects);
            src.PlayOneShot(clip, volume * (now < _voiceUntil ? .48f : 1f));
        }

        // ---------------------------------------------------------------- cooking loops

        readonly Dictionary<string, AudioSource> _loops = new Dictionary<string, AudioSource>();
        readonly Dictionary<string, float> _loopTarget = new Dictionary<string, float>();

        /// <summary>
        /// A sound that lasts as long as something is cooking: key names the pan or pot, clip is an Sfx loop
        /// (fry_loop, boil_loop), level 0 silences it. Levels glide, so a pan going quiet fades instead of cutting.
        /// </summary>
        public static void Loop(string key, string clip, float level) => I.SetLoop(key, clip, level);

        void SetLoop(string key, string clip, float level)
        {
            if (!Application.isPlaying) return;
            if (!_loops.TryGetValue(key, out var src))
            {
                if (level <= 0f) return;
                var c = Clip("Sfx/" + clip);
                if (c == null) return;
                src = Source(true);
                src.clip = c;
                src.volume = 0f;
                src.time = 0f;
                src.pitch = 1f;
                src.Play();
                _loops[key] = src;
            }
            _loopTarget[key] = SoundOn ? level : 0f;
        }

        void TickLoops()
        {
            foreach (var kv in _loops)
            {
                float target = _loopTarget.TryGetValue(kv.Key, out float t) && SoundOn ? t * Gain(Channel.Effects) : 0f;
                var src = kv.Value;
                src.volume = Mathf.MoveTowards(src.volume, target, Time.unscaledDeltaTime * (target > src.volume ? 3f : 1.5f));
                if (src.volume <= 0.001f && src.isPlaying && target <= 0f) src.Pause();
                else if (target > 0f && !src.isPlaying) src.UnPause();
            }
        }

        void Update()
        {
            TickLoops();
            float duckTo = Time.unscaledTime < _duckUntil ? TalkingMusicVol / MusicVol : 1f;
            if (!Mathf.Approximately(_duck, duckTo))
            {
                _duck = Mathf.MoveTowards(_duck, duckTo, Time.unscaledDeltaTime * 3f);
                if (_fade >= 1f) _music.volume = MusicOn ? MusicVol * _duck * Gain(Channel.Music) : 0f;
            }
            if (_fade < 1f)
            {
                _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime * 2f);
                _music.volume = MusicOn ? MusicVol * _fade * _duck * Gain(Channel.Music) : 0f;
                _musicB.volume = MusicOn ? MusicVol * (1f - _fade) * _duck * Gain(Channel.Music) : 0f;
                if (_fade >= 1f) _musicB.Stop();
            }
            float streetTarget = StreetOn && _street.isPlaying ? (VoiceActive ? .055f : StreetVol) * Gain(Channel.Street) : 0f;
            _street.volume = Mathf.MoveTowards(_street.volume, streetTarget, Time.unscaledDeltaTime * 2f);
        }
    }
}
