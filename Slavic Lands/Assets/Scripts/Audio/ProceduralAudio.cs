using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace GameAudio
{
    /// <summary>
    /// Placeholder sound design (Phase 6): every effect, creature cry, music loop and ambience is synthesised
    /// in code the first time it is needed and cached. Replace any of them with a real clip in SoundLibrarySO.
    /// Mono, 22.05 kHz - cheap to generate, good enough for placeholders.
    /// </summary>
    public static class ProceduralAudio
    {
        private const int Rate = 22050;
        private const float TwoPi = Mathf.PI * 2f;

        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        // =====================================================================
        // PUBLIC
        // =====================================================================

        public static AudioClip Get(SoundId id) => Cached($"sfx_{id}", () => BuildSfx(id));

        public static AudioClip GetCry(string kind) => Cached($"cry_{kind}", () => BuildCry(kind));

        public static AudioClip Get(MusicTrack track) => track == MusicTrack.None ? null : Cached($"music_{track}", () => BuildMusic(track));

        public static AudioClip Get(AmbienceId id) => Cached($"amb_{id}", () => BuildAmbience(id));

        private static AudioClip Cached(string key, Func<float[]> build)
        {
            if (Cache.TryGetValue(key, out var clip) && clip != null) return clip;
            var data = build();
            Normalize(data, 0.9f);
            clip = AudioClip.Create(key, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontSave;
            Cache[key] = clip;
            return clip;
        }

        // =====================================================================
        // SFX
        // =====================================================================

        private static float[] BuildSfx(SoundId id)
        {
            var rng = new Random((int)id * 7919 + 13);
            switch (id)
            {
                case SoundId.Chop:
                {
                    // Axe in wood: dull knock + short splintery noise.
                    var b = Buf(0.22f);
                    AddSine(b, 0f, 0.2f, 140f, 90f, 0.9f, 25f);
                    AddNoise(b, rng, 0f, 0.12f, 0.6f, 40f, lowPass: 0.35f);
                    return b;
                }
                case SoundId.Mine:
                {
                    // Pickaxe on stone: metallic ping (inharmonic partials) + click.
                    var b = Buf(0.45f);
                    AddSine(b, 0f, 0.45f, 1250f, 1250f, 0.35f, 9f);
                    AddSine(b, 0f, 0.35f, 2790f, 2790f, 0.25f, 12f);
                    AddSine(b, 0f, 0.25f, 4120f, 4120f, 0.15f, 16f);
                    AddNoise(b, rng, 0f, 0.05f, 0.7f, 80f, lowPass: 0.6f);
                    return b;
                }
                case SoundId.TreeFall:
                {
                    var b = Buf(1.4f);
                    AddNoise(b, rng, 0f, 0.9f, 0.35f, 2.5f, lowPass: 0.08f);            // creak / rush
                    AddSine(b, 0f, 0.6f, 95f, 60f, 0.25f, 3f, vibratoHz: 9f, vibratoDepth: 6f);
                    AddSine(b, 0.85f, 0.5f, 70f, 40f, 1f, 8f);                          // crash on the ground
                    AddNoise(b, rng, 0.85f, 0.5f, 0.9f, 7f, lowPass: 0.15f);
                    return b;
                }
                case SoundId.RockBreak:
                {
                    var b = Buf(0.7f);
                    AddNoise(b, rng, 0f, 0.6f, 0.9f, 8f, lowPass: 0.25f);
                    AddSine(b, 0f, 0.4f, 90f, 55f, 0.8f, 10f);
                    for (int i = 0; i < 6; i++)
                        AddNoise(b, rng, 0.08f + i * 0.07f, 0.04f, 0.4f, 60f, lowPass: 0.5f);
                    return b;
                }
                case SoundId.Swing:
                {
                    // Whoosh: band of noise that swells and fades.
                    var b = Buf(0.22f);
                    AddNoise(b, rng, 0f, 0.22f, 0.7f, 0f, lowPass: 0.2f, swell: true);
                    return b;
                }
                case SoundId.HitFlesh:
                {
                    var b = Buf(0.2f);
                    AddSine(b, 0f, 0.18f, 120f, 70f, 1f, 22f);
                    AddNoise(b, rng, 0f, 0.1f, 0.6f, 35f, lowPass: 0.25f);
                    return b;
                }
                case SoundId.Immune:
                {
                    var b = Buf(0.25f);
                    AddSine(b, 0f, 0.25f, 1800f, 1700f, 0.4f, 18f);
                    AddSine(b, 0f, 0.2f, 2650f, 2600f, 0.2f, 20f);
                    return b;
                }
                case SoundId.Block:
                {
                    // Shield clang: lower metallic partials + impact noise.
                    var b = Buf(0.5f);
                    AddSine(b, 0f, 0.5f, 620f, 610f, 0.5f, 8f);
                    AddSine(b, 0f, 0.45f, 1480f, 1470f, 0.35f, 10f);
                    AddSine(b, 0f, 0.35f, 2330f, 2320f, 0.2f, 13f);
                    AddNoise(b, rng, 0f, 0.06f, 0.8f, 60f, lowPass: 0.7f);
                    return b;
                }
                case SoundId.GuardBreak:
                {
                    var b = Buf(0.9f);
                    AddSine(b, 0f, 0.6f, 600f, 300f, 0.5f, 5f);
                    AddSine(b, 0f, 0.5f, 1420f, 900f, 0.3f, 6f);
                    AddNoise(b, rng, 0f, 0.4f, 0.9f, 7f, lowPass: 0.4f);
                    AddSine(b, 0f, 0.5f, 80f, 45f, 0.7f, 6f);
                    return b;
                }
                case SoundId.BowDraw:
                {
                    // Creak of the bow string being pulled.
                    var b = Buf(0.4f);
                    AddSaw(b, 0f, 0.4f, 70f, 120f, 0.25f, attack: 0.25f, release: 0.1f, tremoloHz: 34f);
                    LowPass(b, 0.12f);
                    return b;
                }
                case SoundId.BowRelease:
                {
                    var b = Buf(0.45f);
                    AddPluck(b, rng, 0f, 0.4f, 165f, 0.9f, 0.985f);
                    AddNoise(b, rng, 0f, 0.15f, 0.35f, 0f, lowPass: 0.3f, swell: true);
                    return b;
                }
                case SoundId.PlayerHurt:
                {
                    var b = Buf(0.3f);
                    AddSaw(b, 0f, 0.28f, 150f, 105f, 0.7f, attack: 0.01f, release: 0.18f);
                    LowPass(b, 0.09f);
                    AddNoise(b, rng, 0f, 0.08f, 0.4f, 30f, lowPass: 0.2f);
                    return b;
                }
                case SoundId.PlayerDeath:
                {
                    var b = Buf(1.3f);
                    AddSaw(b, 0f, 1.1f, 140f, 70f, 0.7f, attack: 0.02f, release: 0.8f, vibratoHz: 5f, vibratoDepth: 4f);
                    LowPass(b, 0.07f);
                    AddSine(b, 0.05f, 1.2f, 55f, 40f, 0.5f, 3f);
                    return b;
                }
                case SoundId.Pickup:
                {
                    var b = Buf(0.25f);
                    AddSine(b, 0f, 0.12f, 880f, 880f, 0.5f, 14f);
                    AddSine(b, 0.08f, 0.17f, 1320f, 1320f, 0.5f, 12f);
                    return b;
                }
                case SoundId.LevelUp:
                {
                    var b = Buf(1.1f);
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                    for (int i = 0; i < notes.Length; i++)
                        AddPluck(b, rng, i * 0.12f, 0.9f - i * 0.12f, notes[i], 0.6f, 0.996f);
                    return b;
                }
                case SoundId.Eat:
                {
                    var b = Buf(0.45f);
                    for (int i = 0; i < 3; i++)
                        AddNoise(b, rng, i * 0.13f, 0.08f, 0.6f, 40f, lowPass: 0.3f);
                    return b;
                }
                case SoundId.MobShot:
                {
                    var b = Buf(0.35f);
                    AddSine(b, 0f, 0.3f, 900f, 300f, 0.4f, 8f, vibratoHz: 30f, vibratoDepth: 40f);
                    AddNoise(b, rng, 0f, 0.3f, 0.3f, 0f, lowPass: 0.15f, swell: true);
                    return b;
                }
                case SoundId.Slam:
                {
                    var b = Buf(1.1f);
                    AddSine(b, 0f, 1f, 70f, 32f, 1f, 4f);
                    AddNoise(b, rng, 0f, 0.8f, 0.8f, 5f, lowPass: 0.06f);
                    return b;
                }
                case SoundId.Thunder:
                {
                    var b = Buf(3.2f);
                    AddNoise(b, rng, 0f, 0.3f, 1f, 10f, lowPass: 0.25f);            // crack
                    AddNoise(b, rng, 0.1f, 3f, 0.9f, 1.1f, lowPass: 0.025f);        // rumble
                    AddNoise(b, rng, 0.7f, 2.2f, 0.6f, 1.4f, lowPass: 0.02f);
                    return b;
                }
                case SoundId.EnemyDeath:
                {
                    var b = Buf(0.6f);
                    AddSaw(b, 0f, 0.55f, 220f, 90f, 0.6f, attack: 0.01f, release: 0.35f);
                    LowPass(b, 0.1f);
                    AddNoise(b, rng, 0f, 0.3f, 0.3f, 10f, lowPass: 0.15f);
                    return b;
                }
                default:
                    return Buf(0.05f);
            }
        }

        // =====================================================================
        // CREATURE CRIES
        // =====================================================================

        private struct VoiceProfile
        {
            public float Duration, F0, F1, F2;     // pitch start -> middle -> end
            public float Vibrato, VibratoDepth;
            public float Noise, Brightness;         // breath / roughness, 0..1
            public bool Saw;
            public float Second;                    // ratio of a second voice (0 = none)
        }

        private static VoiceProfile ProfileFor(string kind)
        {
            switch ((kind ?? string.Empty).ToLowerInvariant())
            {
                case "wolf": return new VoiceProfile { Duration = 1.8f, F0 = 380f, F1 = 620f, F2 = 430f, Vibrato = 5f, VibratoDepth = 8f, Noise = 0.08f, Brightness = 0.3f };
                case "bear": return new VoiceProfile { Duration = 1.1f, F0 = 85f, F1 = 110f, F2 = 70f, Vibrato = 24f, VibratoDepth = 6f, Noise = 0.45f, Brightness = 0.12f, Saw = true };
                case "eagle": return new VoiceProfile { Duration = 0.6f, F0 = 2200f, F1 = 2700f, F2 = 1800f, Vibrato = 40f, VibratoDepth = 120f, Noise = 0.1f, Brightness = 0.6f };
                case "stag": return new VoiceProfile { Duration = 1.2f, F0 = 260f, F1 = 340f, F2 = 180f, Vibrato = 6f, VibratoDepth = 6f, Noise = 0.35f, Brightness = 0.2f, Saw = true };
                case "rabbit": return new VoiceProfile { Duration = 0.25f, F0 = 1500f, F1 = 1700f, F2 = 1300f, Noise = 0.3f, Brightness = 0.5f };
                // Slavic creatures
                case "drekavac": return new VoiceProfile { Duration = 0.7f, F0 = 1100f, F1 = 1900f, F2 = 1300f, Vibrato = 18f, VibratoDepth = 60f, Noise = 0.35f, Brightness = 0.7f, Saw = true };
                case "rusalka": return new VoiceProfile { Duration = 1.5f, F0 = 660f, F1 = 740f, F2 = 590f, Vibrato = 5.5f, VibratoDepth = 10f, Noise = 0.05f, Brightness = 0.25f, Second = 1.5f };
                case "milosnica": return new VoiceProfile { Duration = 1.3f, F0 = 900f, F1 = 1200f, F2 = 700f, Vibrato = 7f, VibratoDepth = 25f, Noise = 0.12f, Brightness = 0.35f, Second = 1.26f };
                case "nezit": return new VoiceProfile { Duration = 1.4f, F0 = 95f, F1 = 120f, F2 = 75f, Vibrato = 3f, VibratoDepth = 5f, Noise = 0.5f, Brightness = 0.15f, Saw = true };
                case "talason": return new VoiceProfile { Duration = 1f, F0 = 320f, F1 = 240f, F2 = 380f, Vibrato = 14f, VibratoDepth = 45f, Noise = 0.4f, Brightness = 0.2f };
                case "psoglav": return new VoiceProfile { Duration = 0.45f, F0 = 300f, F1 = 420f, F2 = 200f, Vibrato = 30f, VibratoDepth = 20f, Noise = 0.45f, Brightness = 0.5f, Saw = true };
                case "vampir": return new VoiceProfile { Duration = 0.9f, F0 = 3200f, F1 = 3000f, F2 = 2600f, Noise = 0.9f, Brightness = 0.8f };
                case "todorac": return new VoiceProfile { Duration = 0.8f, F0 = 140f, F1 = 190f, F2 = 110f, Vibrato = 20f, VibratoDepth = 10f, Noise = 0.6f, Brightness = 0.3f, Saw = true };
                case "lesi": return new VoiceProfile { Duration = 1.6f, F0 = 70f, F1 = 60f, F2 = 90f, Vibrato = 2f, VibratoDepth = 8f, Noise = 0.55f, Brightness = 0.1f, Saw = true, Second = 0.5f };
                case "ala": return new VoiceProfile { Duration = 1.7f, F0 = 500f, F1 = 1400f, F2 = 400f, Vibrato = 3f, VibratoDepth = 60f, Noise = 0.7f, Brightness = 0.4f };
                case "patuljak": return new VoiceProfile { Duration = 1f, F0 = 120f, F1 = 160f, F2 = 95f, Vibrato = 9f, VibratoDepth = 8f, Noise = 0.35f, Brightness = 0.25f, Saw = true };
                case "zmaj": return new VoiceProfile { Duration = 2.4f, F0 = 60f, F1 = 95f, F2 = 45f, Vibrato = 18f, VibratoDepth = 7f, Noise = 0.75f, Brightness = 0.18f, Saw = true, Second = 1.5f };
                default:
                {
                    // Unknown kind: derive a stable voice from the name.
                    int h = Mathf.Abs((kind ?? "x").GetHashCode());
                    float f = 150f + h % 600;
                    return new VoiceProfile { Duration = 0.8f, F0 = f, F1 = f * 1.3f, F2 = f * 0.8f, Vibrato = 6f, VibratoDepth = 10f, Noise = 0.3f, Brightness = 0.3f, Saw = h % 2 == 0 };
                }
            }
        }

        private static float[] BuildCry(string kind)
        {
            var p = ProfileFor(kind);
            var rng = new Random((kind ?? "").GetHashCode());
            var b = Buf(p.Duration);
            int n = b.Length;
            float phase = 0f, phase2 = 0f, lp = 0f, noiseLp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = t < 0.5f ? Mathf.Lerp(p.F0, p.F1, t * 2f) : Mathf.Lerp(p.F1, p.F2, (t - 0.5f) * 2f);
                freq += Mathf.Sin(TwoPi * p.Vibrato * i / Rate) * p.VibratoDepth;

                phase += freq / Rate;
                phase2 += freq * (p.Second > 0f ? p.Second : 1f) / Rate;
                float wave = p.Saw ? Saw(phase) : Mathf.Sin(TwoPi * phase);
                if (p.Second > 0f) wave = wave * 0.65f + (p.Saw ? Saw(phase2) : Mathf.Sin(TwoPi * phase2)) * 0.35f;

                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                noiseLp += (noise - noiseLp) * Mathf.Lerp(0.05f, 0.6f, p.Brightness);
                float s = wave * (1f - p.Noise) + noiseLp * p.Noise * 2.2f;

                lp += (s - lp) * Mathf.Lerp(0.04f, 0.6f, p.Brightness);
                float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((1f - t) / 0.35f);
                b[i] = lp * env;
            }

            return b;
        }

        // =====================================================================
        // MUSIC (16 s seamless loops)
        // =====================================================================

        private static float[] BuildMusic(MusicTrack track)
        {
            const float length = 16f;
            var rng = new Random((int)track * 31 + 5);
            var b = Buf(length + 1f);

            switch (track)
            {
                case MusicTrack.Village:
                {
                    // Warm D major-ish drone (gusle / bagpipe feel) + slow pentatonic plucks.
                    Drone(b, new[] { 146.83f, 220f, 293.66f }, 0.22f, 0.125f);
                    float[] scale = { 293.66f, 329.63f, 369.99f, 440f, 493.88f, 587.33f };
                    float[] melody = { 0, 2, 3, 2, 4, 3, 2, 0, 1, 2, 3, 5, 4, 3, 2, 1 };
                    for (int i = 0; i < 16; i++)
                        AddPluck(b, rng, i * 1f + (i % 2) * 0.5f, 1.4f, scale[(int)melody[i]], 0.35f, 0.997f);
                    break;
                }
                case MusicTrack.Forest:
                {
                    // A minor drone, sparse low plucks, airy.
                    Drone(b, new[] { 110f, 164.81f, 220f }, 0.18f, 0.0625f);
                    float[] notes = { 220f, 261.63f, 329.63f, 293.66f, 246.94f, 329.63f, 392f, 349.23f };
                    for (int i = 0; i < notes.Length; i++)
                        AddPluck(b, rng, i * 2f + 0.3f, 1.8f, notes[i], 0.3f, 0.998f);
                    break;
                }
                case MusicTrack.Dungeon:
                {
                    // Low dissonant drone with slowly beating fifths + distant metallic drops.
                    Drone(b, new[] { 55f, 58.27f, 82.41f }, 0.3f, 0.0625f);
                    for (int i = 0; i < 6; i++)
                    {
                        float at = 1.3f + i * 2.6f;
                        AddSine(b, at, 1.2f, 880f + rng.Next(0, 400), 860f, 0.08f, 4f);
                    }
                    break;
                }
                case MusicTrack.Boss:
                {
                    // Driving war drum at 120 BPM over a tense drone.
                    Drone(b, new[] { 73.42f, 110f, 77.78f }, 0.2f, 0.25f);
                    for (int beat = 0; beat < 32; beat++)
                    {
                        float at = beat * 0.5f;
                        float accent = beat % 4 == 0 ? 1f : beat % 2 == 0 ? 0.7f : 0.45f;
                        AddSine(b, at, 0.35f, 90f, 45f, accent, 12f);
                        AddNoise(b, rng, at, 0.06f, 0.25f * accent, 40f, lowPass: 0.2f);
                    }
                    for (int i = 0; i < 4; i++)
                        AddSaw(b, i * 4f + 2f, 1.8f, 146.83f, 155.56f, 0.12f, attack: 0.3f, release: 0.8f);
                    break;
                }
            }

            LowPass(b, 0.5f);
            return MakeLoop(b, length);
        }

        private static void Drone(float[] b, float[] freqs, float volume, float lfoHz)
        {
            // LFO frequencies are whole cycles per 16 s, so the loop point stays seamless.
            for (int f = 0; f < freqs.Length; f++)
            {
                float phase = 0f;
                for (int i = 0; i < b.Length; i++)
                {
                    float t = i / (float)Rate;
                    phase += freqs[f] / Rate;
                    float lfo = 0.6f + 0.4f * Mathf.Sin(TwoPi * lfoHz * t + f * 2.1f);
                    float wave = Mathf.Sin(TwoPi * phase) * 0.8f + Mathf.Sin(TwoPi * phase * 2f) * 0.15f;
                    b[i] += wave * volume * lfo / freqs.Length;
                }
            }
        }

        // =====================================================================
        // AMBIENCE (8 s seamless loops)
        // =====================================================================

        private static float[] BuildAmbience(AmbienceId id)
        {
            const float length = 8f;
            var rng = new Random((int)id * 101 + 7);
            var b = Buf(length + 1f);

            switch (id)
            {
                case AmbienceId.Wind:
                {
                    float lp = 0f;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)Rate;
                        float gust = 0.5f + 0.5f * Mathf.Sin(TwoPi * 0.125f * t) * Mathf.Sin(TwoPi * 0.375f * t + 1f);
                        float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                        lp += (noise - lp) * Mathf.Lerp(0.01f, 0.05f, gust);
                        b[i] = lp * (0.4f + gust);
                    }
                    break;
                }
                case AmbienceId.Rain:
                {
                    float lp = 0f;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                        lp += (noise - lp) * 0.35f;
                        b[i] = (noise - lp) * 0.5f;   // high-passed hiss
                    }
                    for (int d = 0; d < 120; d++)
                        AddNoise(b, rng, (float)rng.NextDouble() * length, 0.02f, 0.25f, 120f, lowPass: 0.5f);
                    break;
                }
                case AmbienceId.Night:
                {
                    // Crickets: short 4.6 kHz chirps in small groups.
                    for (int c = 0; c < 22; c++)
                    {
                        float at = (float)rng.NextDouble() * (length - 0.4f);
                        for (int k = 0; k < 3; k++)
                            AddSine(b, at + k * 0.06f, 0.04f, 4600f, 4550f, 0.25f, 60f);
                    }
                    float lp = 0f;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                        lp += (noise - lp) * 0.01f;
                        b[i] += lp * 0.3f;
                    }
                    break;
                }
                case AmbienceId.Cave:
                {
                    float lp = 0f;
                    for (int i = 0; i < b.Length; i++)
                    {
                        float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                        lp += (noise - lp) * 0.004f;
                        b[i] = lp * 2f;
                    }
                    for (int d = 0; d < 7; d++)
                    {
                        float at = (float)rng.NextDouble() * (length - 0.5f);
                        float f = 900f + (float)rng.NextDouble() * 700f;
                        AddSine(b, at, 0.35f, f * 1.4f, f, 0.3f, 14f);   // water drip
                    }
                    break;
                }
                case AmbienceId.Birds:
                {
                    for (int c = 0; c < 9; c++)
                    {
                        float at = (float)rng.NextDouble() * (length - 0.6f);
                        float f = 2500f + (float)rng.NextDouble() * 1800f;
                        int notes = 2 + rng.Next(0, 4);
                        for (int k = 0; k < notes; k++)
                            AddSine(b, at + k * 0.11f, 0.08f, f * (1f + 0.15f * (k % 2)), f * 1.25f, 0.2f, 30f);
                    }
                    break;
                }
            }

            return MakeLoop(b, length);
        }

        // =====================================================================
        // DSP HELPERS
        // =====================================================================

        private static float[] Buf(float seconds) => new float[Mathf.Max(1, Mathf.CeilToInt(seconds * Rate))];

        private static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase + 0.5f));

        /// <summary>Sine with pitch glide and exponential decay.</summary>
        private static void AddSine(float[] b, float start, float duration, float f0, float f1, float volume, float decay,
            float vibratoHz = 0f, float vibratoDepth = 0f)
        {
            int s = Mathf.FloorToInt(start * Rate);
            int n = Mathf.FloorToInt(duration * Rate);
            float phase = 0f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                if (s + i < 0) continue;
                float t = i / (float)Rate;
                float k = i / (float)n;
                float f = Mathf.Lerp(f0, f1, k) + (vibratoHz > 0f ? Mathf.Sin(TwoPi * vibratoHz * t) * vibratoDepth : 0f);
                phase += f / Rate;
                float env = Mathf.Exp(-decay * t) * Mathf.Clamp01(i / (Rate * 0.004f)) * Mathf.Clamp01((n - i) / (Rate * 0.01f));
                b[s + i] += Mathf.Sin(TwoPi * phase) * volume * env;
            }
        }

        private static void AddSaw(float[] b, float start, float duration, float f0, float f1, float volume,
            float attack = 0.01f, float release = 0.1f, float tremoloHz = 0f, float vibratoHz = 0f, float vibratoDepth = 0f)
        {
            int s = Mathf.FloorToInt(start * Rate);
            int n = Mathf.FloorToInt(duration * Rate);
            float phase = 0f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(f0, f1, i / (float)n) + (vibratoHz > 0f ? Mathf.Sin(TwoPi * vibratoHz * t) * vibratoDepth : 0f);
                phase += f / Rate;
                float env = Mathf.Clamp01(t / Mathf.Max(0.001f, attack)) * Mathf.Clamp01((duration - t) / Mathf.Max(0.001f, release));
                float trem = tremoloHz > 0f ? 0.6f + 0.4f * Mathf.Sin(TwoPi * tremoloHz * t) : 1f;
                b[s + i] += Saw(phase) * volume * env * trem;
            }
        }

        /// <summary>Filtered noise burst. swell = rises then falls (whoosh) instead of a hit.</summary>
        private static void AddNoise(float[] b, Random rng, float start, float duration, float volume, float decay,
            float lowPass = 1f, bool swell = false)
        {
            int s = Mathf.FloorToInt(start * Rate);
            int n = Mathf.Max(1, Mathf.FloorToInt(duration * Rate));
            float lp = 0f;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float k = i / (float)n;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * lowPass;
                float env = swell ? Mathf.Sin(Mathf.PI * k) * Mathf.Sin(Mathf.PI * k) : Mathf.Exp(-decay * t);
                env *= Mathf.Clamp01((n - i) / (Rate * 0.005f));
                b[s + i] += lp * volume * env;
            }
        }

        /// <summary>Karplus-Strong plucked string.</summary>
        private static void AddPluck(float[] b, Random rng, float start, float duration, float freq, float volume, float damping)
        {
            int s = Mathf.FloorToInt(start * Rate);
            int n = Mathf.FloorToInt(duration * Rate);
            int period = Mathf.Max(2, Mathf.RoundToInt(Rate / freq));
            var ring = new float[period];
            for (int i = 0; i < period; i++) ring[i] = (float)(rng.NextDouble() * 2.0 - 1.0);

            int idx = 0;
            for (int i = 0; i < n && s + i < b.Length; i++)
            {
                if (s + i < 0) continue;
                int next = (idx + 1) % period;
                float v = ring[idx];
                ring[idx] = (ring[idx] + ring[next]) * 0.5f * damping;
                idx = next;
                float fade = Mathf.Clamp01((n - i) / (Rate * 0.05f));
                b[s + i] += v * volume * fade;
            }
        }

        private static void LowPass(float[] b, float amount)
        {
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                lp += (b[i] - lp) * amount;
                b[i] = lp;
            }
        }

        /// <summary>Cuts the buffer to <paramref name="length"/> seconds and crossfades the tail into the head.</summary>
        private static float[] MakeLoop(float[] b, float length)
        {
            int n = Mathf.Min(b.Length, Mathf.FloorToInt(length * Rate));
            int fade = Mathf.Min(Rate / 2, b.Length - n);
            var loop = new float[n];
            Array.Copy(b, loop, n);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                loop[i] = loop[i] * k + b[n + i] * (1f - k);
            }
            return loop;
        }

        private static void Normalize(float[] b, float peak)
        {
            float max = 0f;
            for (int i = 0; i < b.Length; i++) max = Mathf.Max(max, Mathf.Abs(b[i]));
            if (max < 0.0001f) return;
            float g = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= g;
        }
    }
}
