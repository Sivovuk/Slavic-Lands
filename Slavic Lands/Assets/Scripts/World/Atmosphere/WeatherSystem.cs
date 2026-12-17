using System;
using System.Collections.Generic;
using UI.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace World.Atmosphere
{
    /// <summary>
    /// Weather (Phase 6): Clear, Rain, Storm, Fog. Changes every few in-game hours.
    /// Drawn as a screen-space overlay (no particle material / shader dependencies), hidden in the dungeon.
    /// Gameplay hooks: <see cref="HerbGrowthMultiplier"/> (herbs regrow faster in rain).
    /// Editor / development build: F7 = next weather.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public enum Weather
        {
            Clear,
            Rain,
            Storm,
            Fog
        }

        private const int MaxDrops = 160;

        public static WeatherSystem Instance { get; private set; }

        public static Weather Current => Instance != null ? Instance._current : Weather.Clear;

        public static bool IsRaining => Current == Weather.Rain || Current == Weather.Storm;

        /// <summary>Medicinal herbs regrow twice as fast while it rains.</summary>
        public static float HerbGrowthMultiplier => IsRaining ? 2f : 1f;

        public static event Action<Weather> OnWeatherChanged;

        [SerializeField] private Vector2 _durationRange = new Vector2(120f, 240f);

        private Weather _current = Weather.Clear;
        private float _timer;
        private RectTransform _root;
        private Image _fog;
        private Image _storm;
        private Image _flash;
        private readonly List<RectTransform> _drops = new List<RectTransform>();
        private readonly List<float> _dropSpeed = new List<float>();
        private float _flashTimer;
        private float _flashAlpha;

        public static string GetDisplayName(Weather weather) => weather switch
        {
            Weather.Rain => "kiša",
            Weather.Storm => "oluja",
            Weather.Fog => "magla",
            _ => "vedro"
        };

        public static WeatherSystem EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[Weather]");
            DontDestroyOnLoad(go);
            return go.AddComponent<WeatherSystem>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildUI();
            _timer = Random.Range(_durationRange.x, _durationRange.y);
            Apply(Weather.Clear, false);
        }

        private void BuildUI()
        {
            var canvas = RuntimeUIFactory.CreateOverlayCanvas("[Weather UI]", 9, transform);
            _root = (RectTransform)canvas.transform;

            _fog = RuntimeUIFactory.CreateImage("Fog", _root, new Color(0.75f, 0.78f, 0.8f, 0f));
            _storm = RuntimeUIFactory.CreateImage("StormDark", _root, new Color(0.05f, 0.05f, 0.1f, 0f));

            for (int i = 0; i < MaxDrops; i++)
            {
                var drop = RuntimeUIFactory.CreateRect("Drop", _root, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(2.5f, Random.Range(22f, 38f)));
                var image = drop.gameObject.AddComponent<Image>();
                image.sprite = RuntimeUIFactory.WhiteSprite;
                image.color = new Color(0.7f, 0.8f, 1f, Random.Range(0.25f, 0.5f));
                image.raycastTarget = false;
                drop.localRotation = Quaternion.Euler(0f, 0f, -12f);
                drop.anchoredPosition = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 1080f));
                drop.gameObject.SetActive(false);
                _drops.Add(drop);
                _dropSpeed.Add(Random.Range(1300f, 1900f));
            }

            _flash = RuntimeUIFactory.CreateImage("Lightning", _root, new Color(1f, 1f, 1f, 0f));
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f) Apply(PickNext(), true);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f7Key.wasPressedThisFrame)
                Next();
#endif

            bool visible = !DayNightCycle.IsUnderground && Gameplay.Player.PlayerController.Instance != null;
            _root.gameObject.SetActive(visible);
            if (!visible) return;

            AnimateDrops();
            AnimateLightning();
        }

        /// <summary>Testing (F7, cheat panel): clear, rain, fog, storm in turn.</summary>
        public void Next() => Apply((Weather)(((int)_current + 1) % 4), true);

        private Weather PickNext()
        {
            // Weights: clear 50, rain 25, fog 15, storm 10. Never the same weather twice in a row except clear.
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float roll = Random.value;
                var next = roll < 0.5f ? Weather.Clear : roll < 0.75f ? Weather.Rain : roll < 0.9f ? Weather.Fog : Weather.Storm;
                if (next == Weather.Clear || next != _current) return next;
            }
            return Weather.Clear;
        }

        private void Apply(Weather weather, bool announce)
        {
            bool changed = weather != _current;
            _current = weather;
            _timer = Random.Range(_durationRange.x, _durationRange.y);

            int activeDrops = weather switch
            {
                Weather.Rain => MaxDrops / 2,
                Weather.Storm => MaxDrops,
                _ => 0
            };
            for (int i = 0; i < _drops.Count; i++)
                _drops[i].gameObject.SetActive(i < activeDrops);

            _fog.color = new Color(0.75f, 0.78f, 0.8f, weather == Weather.Fog ? 0.35f : 0f);
            _storm.color = new Color(0.05f, 0.05f, 0.1f, weather == Weather.Storm ? 0.22f : weather == Weather.Rain ? 0.08f : 0f);
            _flashTimer = Random.Range(4f, 10f);

            if (!changed) return;
            OnWeatherChanged?.Invoke(weather);
            if (announce && !DayNightCycle.IsUnderground)
            {
                string message = weather switch
                {
                    Weather.Rain => "Počinje kiša - lekovito bilje brže raste",
                    Weather.Storm => "Približava se oluja!",
                    Weather.Fog => "Spustila se magla...",
                    _ => "Razvedrava se"
                };
                ScreenMessageUI.Show(message, 2.5f);
            }
        }

        private void AnimateDrops()
        {
            if (_current != Weather.Rain && _current != Weather.Storm) return;

            float width = _root.rect.width;
            float height = _root.rect.height;
            float wind = _current == Weather.Storm ? 1.6f : 1f;

            for (int i = 0; i < _drops.Count; i++)
            {
                var drop = _drops[i];
                if (!drop.gameObject.activeSelf) continue;

                var p = drop.anchoredPosition;
                float speed = _dropSpeed[i] * wind * Time.deltaTime;
                p.y -= speed;
                p.x -= speed * 0.21f;
                if (p.y < -40f)
                {
                    p.y = height + Random.Range(0f, 80f);
                    p.x = Random.Range(0f, width + 200f);
                }
                if (p.x < -40f) p.x += width + 80f;
                drop.anchoredPosition = p;
            }
        }

        private void AnimateLightning()
        {
            if (_current == Weather.Storm)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    _flashTimer = Random.Range(5f, 12f);
                    _flashAlpha = 0.55f;
                    GameAudio.AudioManager.Play(GameAudio.SoundId.Thunder, null, Random.Range(0.6f, 1f));
                }
            }

            if (_flashAlpha <= 0f) return;
            _flashAlpha = Mathf.Max(0f, _flashAlpha - Time.deltaTime * 2.5f);
            // Double flicker
            float a = _flashAlpha > 0.35f || (_flashAlpha < 0.2f && _flashAlpha > 0.1f) ? _flashAlpha : 0f;
            _flash.color = new Color(1f, 1f, 1f, a);
        }
    }
}
