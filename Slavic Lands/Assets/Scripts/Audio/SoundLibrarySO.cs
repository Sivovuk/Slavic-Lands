using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameAudio
{
    /// <summary>
    /// Where real audio clips go (Phase 6). Lives at Resources/Audio/SoundLibrary so it loads without scene wiring.
    /// Every sound that has no clip assigned here is synthesised at runtime by <see cref="ProceduralAudio"/>,
    /// so the game is never silent while the real sounds are being made. Drop clips in to replace a placeholder.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Slavic Lands/Audio/Sound Library")]
    public class SoundLibrarySO : ScriptableObject
    {
        public const string ResourcePath = "Audio/SoundLibrary";

        [Serializable]
        public class SfxEntry
        {
            public SoundId Id;
            [Tooltip("One is picked at random each time. Empty = procedural placeholder.")]
            public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float Volume = 0.8f;
            [Range(0f, 0.5f)] public float PitchVariance = 0.08f;
        }

        [Serializable]
        public class CryEntry
        {
            [Tooltip("EntitySO name (Wolf, Bear, Drekavac, Rusalka, Patuljak, Zmaj...).")]
            public string Kind;
            public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float Volume = 0.8f;
        }

        [Serializable]
        public class MusicEntry
        {
            public MusicTrack Track;
            public AudioClip Clip;
            [Range(0f, 1f)] public float Volume = 0.5f;
        }

        [Serializable]
        public class AmbienceEntry
        {
            public AmbienceId Id;
            public AudioClip Clip;
            [Range(0f, 1f)] public float Volume = 0.5f;
        }

        public List<SfxEntry> Sfx = new List<SfxEntry>();
        public List<CryEntry> Cries = new List<CryEntry>();
        public List<MusicEntry> Music = new List<MusicEntry>();
        public List<AmbienceEntry> Ambience = new List<AmbienceEntry>();

        public SfxEntry Get(SoundId id) => Sfx.Find(e => e != null && e.Id == id);
        public CryEntry GetCry(string kind) => Cries.Find(e => e != null && string.Equals(e.Kind, kind, StringComparison.OrdinalIgnoreCase));
        public MusicEntry Get(MusicTrack track) => Music.Find(e => e != null && e.Track == track);
        public AmbienceEntry Get(AmbienceId id) => Ambience.Find(e => e != null && e.Id == id);
    }
}
