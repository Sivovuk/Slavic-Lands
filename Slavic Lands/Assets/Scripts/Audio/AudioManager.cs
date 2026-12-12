using System.Collections.Generic;
using Entities;
using Gameplay.Player;
using UnityEngine;
using World.Atmosphere;

namespace GameAudio
{
    /// <summary>
    /// Audio for the whole game (Phase 6). Created by Phase1Bootstrap, survives scene loads.
    ///  - <see cref="Play"/>: one-shot SFX from a pool of sources, panned / attenuated by distance to the camera (2D game),
    ///  - <see cref="PlayCry"/>: creature voices (wolf howl, Drekavac shriek, Zmaj roar...), throttled per creature,
    ///  - music: Village / Forest / Dungeon / Boss chosen from where the player is, crossfaded,
    ///  - ambience: wind + birds by day, crickets at night, rain with the weather, drips in the dungeon.
    /// Clips come from Resources/Audio/SoundLibrary; anything missing is synthesised (<see cref="ProceduralAudio"/>).
    /// Volumes are static so the settings menu (Phase 8) can drive them.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static float MasterVolume = 1f;
        public static float MusicVolume = 0.55f;
        public static float SfxVolume = 0.9f;
        public static float AmbienceVolume = 0.6f;

        private const int PoolSize = 20;
        private const float HearingRange = 22f;
        private const float MusicFade = 2.5f;

        public static AudioManager Instance { get; private set; }

        private SoundLibrarySO _library;
        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private int _next;
        private readonly Dictionary<SoundId, float> _lastPlayed = new Dictionary<SoundId, float>();
        private readonly Dictionary<object, float> _lastCry = new Dictionary<object, float>();

        // Music: two sources for crossfades
        private AudioSource _musicA, _musicB;
        private AudioSource _musicCurrent;
        private MusicTrack _track = MusicTrack.None;
        private float _musicTrackVolume = 0.5f;
        private float _decideTimer;

        // Ambience
        private readonly Dictionary<AmbienceId, AudioSource> _ambience = new Dictionary<AmbienceId, AudioSource>();
        private readonly Dictionary<AmbienceId, float> _ambienceBase = new Dictionary<AmbienceId, float>();

        // Default mix for synthesised sounds (a real clip uses its SoundLibrary entry volume).
        private static float DefaultVolume(SoundId id) => id switch
        {
            SoundId.Swing => 0.35f,
            SoundId.BowDraw => 0.35f,
            SoundId.Thunder => 0.9f,
            SoundId.Slam => 0.9f,
            SoundId.TreeFall => 0.7f,
            SoundId.Pickup => 0.4f,
            SoundId.Eat => 0.5f,
            SoundId.Immune => 0.4f,
            _ => 0.65f
        };

        public static AudioManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[Audio]");
            DontDestroyOnLoad(go);
            return go.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _library = Resources.Load<SoundLibrarySO>(SoundLibrarySO.ResourcePath);

            for (int i = 0; i < PoolSize; i++)
                _pool.Add(CreateSource($"Sfx{i}", false));

            _musicA = CreateSource("MusicA", true);
            _musicB = CreateSource("MusicB", true);

            foreach (AmbienceId id in System.Enum.GetValues(typeof(AmbienceId)))
            {
                var source = CreateSource($"Amb_{id}", true);
                var entry = _library != null ? _library.Get(id) : null;
                source.clip = entry != null && entry.Clip != null ? entry.Clip : null;   // procedural clip is built lazily
                _ambienceBase[id] = entry != null && entry.Clip != null ? entry.Volume : DefaultAmbience(id);
                _ambience[id] = source;
            }
        }

        private AudioSource CreateSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private static float DefaultAmbience(AmbienceId id) => id switch
        {
            AmbienceId.Wind => 0.25f,
            AmbienceId.Birds => 0.25f,
            AmbienceId.Night => 0.3f,
            AmbienceId.Rain => 0.45f,
            AmbienceId.Cave => 0.5f,
            _ => 0.3f
        };

        // =====================================================================
        // SFX
        // =====================================================================

        /// <summary>Plays a sound effect. Without a position it is heard at full volume (UI, player-centric sounds).</summary>
        public static void Play(SoundId id, Vector3? position = null, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            Instance.PlayInternal(id, position, volume, pitch);
        }

        private void PlayInternal(SoundId id, Vector3? position, float volume, float pitch)
        {
            // The same sound twice in one frame (e.g. an AoE hitting 5 targets) only plays once.
            if (_lastPlayed.TryGetValue(id, out float last) && Time.unscaledTime - last < 0.03f) return;
            _lastPlayed[id] = Time.unscaledTime;

            var entry = _library != null ? _library.Get(id) : null;
            AudioClip clip = null;
            float baseVolume = DefaultVolume(id);
            float variance = 0.08f;
            if (entry != null && entry.Clips != null && entry.Clips.Length > 0)
            {
                clip = entry.Clips[Random.Range(0, entry.Clips.Length)];
                baseVolume = entry.Volume;
                variance = entry.PitchVariance;
            }
            if (clip == null) clip = ProceduralAudio.Get(id);

            PlayClip(clip, position, baseVolume * volume * SfxVolume, pitch * (1f + Random.Range(-variance, variance)));
        }

        /// <summary>
        /// A creature's voice (by EntitySO name). Throttled per creature so a pack of wolves doesn't howl every frame.
        /// </summary>
        public static void PlayCry(string kind, Vector3 position, object owner = null, float minInterval = 3f, float volume = 1f)
        {
            if (Instance == null || string.IsNullOrEmpty(kind)) return;
            Instance.PlayCryInternal(kind, position, owner ?? kind, minInterval, volume);
        }

        private void PlayCryInternal(string kind, Vector3 position, object owner, float minInterval, float volume)
        {
            if (_lastCry.TryGetValue(owner, out float last) && Time.time - last < minInterval) return;
            if (_lastCry.Count > 256) _lastCry.Clear();
            _lastCry[owner] = Time.time;

            var entry = _library != null ? _library.GetCry(kind) : null;
            AudioClip clip = null;
            float baseVolume = 0.6f;
            if (entry != null && entry.Clips != null && entry.Clips.Length > 0)
            {
                clip = entry.Clips[Random.Range(0, entry.Clips.Length)];
                baseVolume = entry.Volume;
            }
            if (clip == null) clip = ProceduralAudio.GetCry(kind);

            PlayClip(clip, position, baseVolume * volume * SfxVolume, 1f + Random.Range(-0.06f, 0.06f));
        }

        private void PlayClip(AudioClip clip, Vector3? position, float volume, float pitch)
        {
            if (clip == null) return;

            float pan = 0f;
            if (position.HasValue)
            {
                var listener = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                float distance = Vector2.Distance(listener, position.Value);
                if (distance > HearingRange) return;
                volume *= Mathf.Clamp01(1f - Mathf.Max(0f, distance - 6f) / (HearingRange - 6f));
                pan = Mathf.Clamp((position.Value.x - listener.x) / 14f, -0.8f, 0.8f);
            }

            volume *= MasterVolume;
            if (volume <= 0.001f) return;

            var source = NextSource();
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.panStereo = pan;
            source.Play();
        }

        private AudioSource NextSource()
        {
            // Prefer a free source; otherwise steal the oldest one.
            for (int i = 0; i < _pool.Count; i++)
            {
                var candidate = _pool[(_next + i) % _pool.Count];
                if (!candidate.isPlaying)
                {
                    _next = (_next + i + 1) % _pool.Count;
                    return candidate;
                }
            }

            var stolen = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            return stolen;
        }

        // =====================================================================
        // MUSIC + AMBIENCE
        // =====================================================================

        private void Update()
        {
            _decideTimer -= Time.unscaledDeltaTime;
            if (_decideTimer <= 0f)
            {
                _decideTimer = 0.5f;
                SetMusic(DecideTrack());
            }

            UpdateMusicFade();
            UpdateAmbience();
        }

        private static MusicTrack DecideTrack()
        {
            if (PlayerController.Instance == null) return MusicTrack.None;

            foreach (var boss in DungeonBoss.AliveBosses)
                if (boss != null && boss.IsFighting) return MusicTrack.Boss;

            if (DayNightCycle.IsUnderground) return MusicTrack.Dungeon;
            return VillageZone.PlayerInside ? MusicTrack.Village : MusicTrack.Forest;
        }

        /// <summary>Crossfades to another track (None = fade out).</summary>
        public void SetMusic(MusicTrack track)
        {
            if (track == _track) return;
            _track = track;

            var next = _musicCurrent == _musicA ? _musicB : _musicA;
            _musicCurrent = next;
            if (track == MusicTrack.None) return;

            var entry = _library != null ? _library.Get(track) : null;
            next.clip = entry != null && entry.Clip != null ? entry.Clip : ProceduralAudio.Get(track);
            _musicTrackVolume = entry != null && entry.Clip != null ? entry.Volume : 0.45f;
            next.volume = 0f;
            next.Play();
        }

        private void UpdateMusicFade()
        {
            float step = Time.unscaledDeltaTime / MusicFade;
            float target = _track == MusicTrack.None ? 0f : _musicTrackVolume * MusicVolume * MasterVolume;
            // A quieter forest at night.
            if (_track == MusicTrack.Forest && DayNightCycle.IsNight) target *= 0.6f;

            foreach (var source in new[] { _musicA, _musicB })
            {
                float goal = source == _musicCurrent ? target : 0f;
                source.volume = Mathf.MoveTowards(source.volume, goal, step);
                if (source != _musicCurrent && source.isPlaying && source.volume <= 0.001f) source.Stop();
            }
        }

        private void UpdateAmbience()
        {
            bool hasPlayer = PlayerController.Instance != null;
            bool underground = DayNightCycle.IsUnderground;
            bool night = DayNightCycle.IsNight;
            bool outside = hasPlayer && !underground;

            SetAmbience(AmbienceId.Wind, outside ? (WeatherSystem.Current == WeatherSystem.Weather.Storm ? 1.8f : 1f) : 0f);
            SetAmbience(AmbienceId.Birds, outside && !night && !WeatherSystem.IsRaining ? 1f : 0f);
            SetAmbience(AmbienceId.Night, outside && night && !WeatherSystem.IsRaining ? 1f : 0f);
            SetAmbience(AmbienceId.Rain, outside && WeatherSystem.IsRaining ? (WeatherSystem.Current == WeatherSystem.Weather.Storm ? 1.4f : 1f) : 0f);
            SetAmbience(AmbienceId.Cave, hasPlayer && underground ? 1f : 0f);
        }

        private void SetAmbience(AmbienceId id, float level)
        {
            var source = _ambience[id];
            float target = Mathf.Clamp01(_ambienceBase[id] * level) * AmbienceVolume * MasterVolume;

            if (target > 0.001f && !source.isPlaying)
            {
                if (source.clip == null) source.clip = ProceduralAudio.Get(id);
                source.time = Random.Range(0f, Mathf.Max(0f, source.clip.length - 0.1f));
                source.Play();
            }

            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * 0.4f);
            if (target <= 0.001f && source.isPlaying && source.volume <= 0.001f) source.Stop();
        }
    }
}
