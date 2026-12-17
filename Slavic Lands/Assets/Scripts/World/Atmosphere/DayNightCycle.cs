using System;
using Gameplay.Dungeon;
using TMPro;
using UI.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace World.Atmosphere
{
    /// <summary>
    /// Day / night cycle (Phase 6).
    ///  - One full day lasts <see cref="DayLengthSeconds"/> real seconds (night ~ 1/3 of it).
    ///  - Dims and tints the scene's global Light2D; without one, a dark overlay is used instead.
    ///  - In the dungeon (DungeonManager.CurrentLevel > 0) the light is left alone: it is always dark down there.
    ///  - At night aggressive animals see farther and hit harder (<see cref="DetectionMultiplier"/>, <see cref="DamageMultiplier"/>).
    /// Time of day is kept in PlayerPrefs between sessions.
    /// Editor / development build: F6 = +3 hours.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public const float DayLengthSeconds = 720f;   // 12 real minutes per in-game day
        private const float NightStart = 0.8f;        // 19:12
        private const float NightEnd = 0.22f;         // 05:17
        private const string PrefsTime = "SL_TimeOfDay";
        private const string PrefsDay = "SL_Day";

        public static DayNightCycle Instance { get; private set; }

        /// <summary>0..1, 0 = midnight, 0.5 = noon.</summary>
        public static float TimeOfDay => Instance != null ? Instance._time : 0.5f;

        public static int Day => Instance != null ? Instance._day : 1;

        public static bool IsNight => Instance != null && Instance._isNight;

        /// <summary>Aggressive animals: detection radius multiplier (1.5x at night).</summary>
        public static float DetectionMultiplier => IsNight ? 1.5f : 1f;

        /// <summary>Aggressive animals: damage multiplier (1.25x at night).</summary>
        public static float DamageMultiplier => IsNight ? 1.25f : 1f;

        /// <summary>True while the player is in a dungeon level (no sky, no weather).</summary>
        public static bool IsUnderground => DungeonManager.Instance != null && DungeonManager.Instance.CurrentLevel > 0;

        public static event Action<bool> OnNightChanged;

        [SerializeField] private Color _nightColor = new Color(0.45f, 0.55f, 0.95f);
        [SerializeField, Range(0f, 1f)] private float _nightIntensity = 0.35f;

        private float _time = 0.3f;
        private int _day = 1;
        private bool _isNight;
        private Light2D _globalLight;
        private float _baseIntensity = 1f;
        private Color _baseColor = Color.white;
        private Image _overlay;
        private TextMeshProUGUI _clock;
        private float _saveTimer;

        public static DayNightCycle EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[DayNightCycle]");
            DontDestroyOnLoad(go);
            return go.AddComponent<DayNightCycle>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _time = PlayerPrefs.GetFloat(PrefsTime, 0.3f);
            _day = Mathf.Max(1, PlayerPrefs.GetInt(PrefsDay, 1));
            _isNight = ComputeNight(_time);
            BuildUI();
        }

        private void BuildUI()
        {
            var canvas = RuntimeUIFactory.CreateOverlayCanvas("[DayNight UI]", 8, transform);

            _overlay = RuntimeUIFactory.CreateImage("NightOverlay", canvas.transform, new Color(0.02f, 0.03f, 0.12f, 0f));

            var clockRect = RuntimeUIFactory.CreateRect("Clock", canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -20f), new Vector2(460f, 40f));
            // Top right: the top-left corner belongs to Groš and arrows.
            _clock = RuntimeUIFactory.CreateHudLabel("Label", clockRect, Vector2.one, Vector2.zero, 24f, TextAlignmentOptions.Right);
            // The clock must stay above the weather overlays, so it lives on its own sub-canvas.
            var clockCanvas = clockRect.gameObject.AddComponent<Canvas>();
            clockCanvas.overrideSorting = true;
            clockCanvas.sortingOrder = 49;
        }

        private void Update()
        {
            if (Time.timeScale > 0f)
            {
                _time += Time.deltaTime / DayLengthSeconds;
                if (_time >= 1f)
                {
                    _time -= 1f;
                    _day++;
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f6Key.wasPressedThisFrame)
            {
                _time += 0.125f;
                if (_time >= 1f) { _time -= 1f; _day++; }
            }
#endif

            bool night = ComputeNight(_time);
            if (night != _isNight)
            {
                _isNight = night;
                OnNightChanged?.Invoke(night);
                if (!IsUnderground)
                    ScreenMessageUI.Show(night ? "Pada noć... zveri su agresivnije" : "Sviće novi dan", 3f);
            }

            ApplyLight();
            UpdateClock();

            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer >= 10f)
            {
                _saveTimer = 0f;
                Save();
            }
        }

        private static bool ComputeNight(float t) => t >= NightStart || t < NightEnd;

        /// <summary>0 = full day, 1 = deep night, with ~1.5 in-game hours of dusk / dawn.</summary>
        private float Darkness()
        {
            const float fade = 0.06f;
            float t = _time;
            if (t >= NightEnd + fade && t <= NightStart - fade) return 0f;
            if (t > NightStart - fade && t < NightStart + fade) return Mathf.InverseLerp(NightStart - fade, NightStart + fade, t);
            if (t > NightEnd - fade && t < NightEnd + fade) return 1f - Mathf.InverseLerp(NightEnd - fade, NightEnd + fade, t);
            return 1f;
        }

        private void ApplyLight()
        {
            if (_globalLight == null) FindGlobalLight();

            float darkness = IsUnderground ? 0f : Darkness();

            if (_globalLight != null)
            {
                _globalLight.intensity = Mathf.Lerp(_baseIntensity, _baseIntensity * _nightIntensity, darkness);
                _globalLight.color = Color.Lerp(_baseColor, _baseColor * _nightColor, darkness);
                _overlay.color = new Color(0.02f, 0.03f, 0.12f, 0f);
            }
            else
            {
                _overlay.color = new Color(0.02f, 0.03f, 0.12f, darkness * 0.55f);
            }
        }

        private void FindGlobalLight()
        {
            foreach (var light in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (light.lightType != Light2D.LightType.Global) continue;
                _globalLight = light;
                _baseIntensity = light.intensity;
                _baseColor = light.color;
                return;
            }
        }

        private void UpdateClock()
        {
            if (_clock == null) return;
            // Menus / loading scenes have no player: no clock there.
            if (Gameplay.Player.PlayerController.Instance == null)
            {
                RuntimeUIFactory.SetHudText(_clock, string.Empty);
                return;
            }

            int minutes = Mathf.FloorToInt(_time * 24f * 60f);
            string phase = _isNight ? "<color=#8FA8FF>noć</color>" : "<color=#FFE08A>dan</color>";
            string weather = WeatherSystem.Instance != null ? $"  {WeatherSystem.GetDisplayName(WeatherSystem.Current)}" : "";
            RuntimeUIFactory.SetHudText(_clock, $"Dan {_day}  {minutes / 60:00}:{minutes % 60:00}  {phase}{weather}");
        }

        private void Save()
        {
            PlayerPrefs.SetFloat(PrefsTime, _time);
            PlayerPrefs.SetInt(PrefsDay, _day);
        }

        /// <summary>Cheat panel: jumps to a time of day (0 = midnight, 0.5 = noon); the rest follows in Update.</summary>
        public void SetTime(float timeOfDay) => _time = Mathf.Repeat(timeOfDay, 1f);

        /// <summary>New game (Phase 8): back to the first morning.</summary>
        public void ResetToStart()
        {
            _time = 0.3f;
            _day = 1;
            bool night = ComputeNight(_time);
            if (night != _isNight)
            {
                _isNight = night;
                OnNightChanged?.Invoke(night);
            }

            Save();
        }

        private void OnApplicationQuit() => Save();

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (_globalLight != null)
            {
                _globalLight.intensity = _baseIntensity;
                _globalLight.color = _baseColor;
            }
        }
    }
}
