using System;
using Combat.Feedback;
using GameAudio;
using SaveSystem;
using UnityEngine;

namespace Core.Settings
{
    /// <summary>
    /// Player settings (Phase 8): sound, graphics and combat effects. Stored in settings.json, separate from the
    /// game save, so "Nova igra" never resets them. <see cref="Apply"/> pushes the values into the game systems.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public const string FileName = "settings.json";

        // --- Sound (0..1) ---
        public float MasterVolume = 1f;
        public float MusicVolume = 0.55f;
        public float SfxVolume = 0.9f;
        public float AmbienceVolume = 0.6f;

        // --- Graphics ---
        public bool Fullscreen = true;
        public int ResolutionIndex = -1;  // Index into Screen.resolutions, -1 = keep the current one
        public bool VSync = true;
        public int QualityLevel = -1;     // -1 = project default

        // --- Combat effects ---
        public bool CameraShake = true;
        public bool HitStop = true;
        public bool DamageNumbers = true;

        private static GameSettings _current;

        public static GameSettings Current
        {
            get
            {
                if (_current == null) Load();
                return _current;
            }
        }

        public static void Load()
        {
            _current = SaveManager.TryLoadJson(FileName, out GameSettings loaded) ? loaded : new GameSettings();
        }

        public static void Save()
        {
            SaveManager.SaveJson(FileName, Current);
        }

        /// <summary>Applies everything (called once at start and after each change in the settings window).</summary>
        public static void Apply()
        {
            var s = Current;

            AudioManager.MasterVolume = Mathf.Clamp01(s.MasterVolume);
            AudioManager.MusicVolume = Mathf.Clamp01(s.MusicVolume);
            AudioManager.SfxVolume = Mathf.Clamp01(s.SfxVolume);
            AudioManager.AmbienceVolume = Mathf.Clamp01(s.AmbienceVolume);

            CombatFeedback.ShakeEnabled = s.CameraShake;
            CombatFeedback.HitStopEnabled = s.HitStop;
            CombatFeedback.NumbersEnabled = s.DamageNumbers;

            QualitySettings.vSyncCount = s.VSync ? 1 : 0;
            if (s.QualityLevel >= 0 && s.QualityLevel < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(s.QualityLevel, true);

#if !UNITY_EDITOR
            var resolutions = Screen.resolutions;
            var mode = s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (s.ResolutionIndex >= 0 && s.ResolutionIndex < resolutions.Length)
            {
                var r = resolutions[s.ResolutionIndex];
                Screen.SetResolution(r.width, r.height, mode, r.refreshRateRatio);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }
#endif
        }
    }
}
