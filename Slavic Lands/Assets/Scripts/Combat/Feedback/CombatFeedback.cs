using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Combat.Feedback
{
    public enum DamageNumberStyle
    {
        Normal,     // player hits an enemy
        Heavy,      // ability hit / kill - bigger, yellow
        PlayerHurt, // enemy hits the player - red
        Blocked,    // fully blocked - "BLOK"
        Immune,     // wrong weapon - grey "imun"
        Heal        // green
    }

    public enum ParticleKind
    {
        Blood,
        Dust,
        Sparks,
        WoodChips,
        StoneChips
    }

    /// <summary>
    /// "Juice" for combat (Phase 5), all built from code, no assets:
    ///  - <see cref="HitStop"/>: freezes time for a few frames on heavy hits,
    ///  - <see cref="Shake"/>: trauma-based camera shake (applied only while rendering, so it works with Cinemachine),
    ///  - <see cref="Number"/>: floating damage numbers,
    ///  - <see cref="Burst"/>: pooled sprite particles (blood, dust, sparks, chips).
    /// The global switches are static so a settings menu (Phase 8) can toggle them.
    /// </summary>
    public class CombatFeedback : MonoBehaviour
    {
        public static bool HitStopEnabled = true;
        public static bool ShakeEnabled = true;
        public static bool NumbersEnabled = true;
        public static float ShakeStrength = 1f;

        private const float HitStopScale = 0.02f;
        private const float MaxShakeOffset = 0.45f;
        private const int MaxParticles = 400;
        private const int MaxNumbers = 40;

        private static CombatFeedback _instance;

        // Hit-stop
        private float _hitStopUntil;
        private float _restoreScale = 1f;
        private bool _hitStopActive;

        // Shake
        private float _trauma;
        private Vector3 _appliedOffset;
        private Camera _shakenCamera;

        // Particles
        private class Particle
        {
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Gravity;
            public float Life;
            public float MaxLife;
            public float StartSize;
            public Color Color;
        }

        private readonly List<Particle> _particles = new List<Particle>();
        private readonly Stack<Particle> _particlePool = new Stack<Particle>();

        // Numbers
        private class FloatingNumber
        {
            public TextMeshPro Text;
            public Vector3 Start;
            public float Life;
            public float MaxLife;
            public float Drift;
            public float Scale;
            public Color Color;
        }

        private readonly List<FloatingNumber> _numbers = new List<FloatingNumber>();
        private readonly Stack<FloatingNumber> _numberPool = new Stack<FloatingNumber>();

        /// <summary>True while a hit-stop is freezing time.</summary>
        public static bool IsHitStopActive => _instance != null && _instance._hitStopActive;

        /// <summary>The time scale that was active before the hit-stop (for systems that also touch Time.timeScale).</summary>
        public static float ScaleBeforeHitStop => _instance != null && _instance._hitStopActive ? _instance._restoreScale : Time.timeScale;

        private static CombatFeedback Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("[CombatFeedback]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<CombatFeedback>();
                return _instance;
            }
        }

        // =====================================================================
        // PUBLIC API
        // =====================================================================

        /// <summary>Freezes the game for <paramref name="seconds"/> real seconds. Overlapping stops extend each other.</summary>
        public static void HitStop(float seconds)
        {
            if (!HitStopEnabled || seconds <= 0f) return;
            var fx = Instance;

            if (!fx._hitStopActive)
            {
                // Don't fight menus / slow motion (radial wheel) or a paused game.
                if (Time.timeScale < 0.99f) return;
                fx._restoreScale = Time.timeScale;
                fx._hitStopActive = true;
                Time.timeScale = HitStopScale;
            }

            fx._hitStopUntil = Mathf.Max(fx._hitStopUntil, Time.unscaledTime + Mathf.Min(seconds, 0.35f));
        }

        /// <summary>Adds camera trauma (0..1). Shake strength is trauma squared, so small hits stay subtle.</summary>
        public static void Shake(float trauma)
        {
            if (!ShakeEnabled || trauma <= 0f) return;
            var fx = Instance;
            fx._trauma = Mathf.Clamp01(fx._trauma + trauma);
        }

        /// <summary>Floating number (or word) at a world position.</summary>
        public static void Number(Vector3 position, float amount, DamageNumberStyle style)
        {
            if (!NumbersEnabled) return;
            string text = style switch
            {
                DamageNumberStyle.Blocked => "BLOK",
                DamageNumberStyle.Immune => "imun",
                DamageNumberStyle.Heal => $"+{Mathf.CeilToInt(amount)}",
                _ => Mathf.Max(1, Mathf.RoundToInt(amount)).ToString()
            };
            Instance.SpawnNumber(position, text, style);
        }

        /// <summary>Burst of particles. <paramref name="direction"/> biases the spray (e.g. away from the attacker).</summary>
        public static void Burst(Vector3 position, ParticleKind kind, int count, Vector2 direction = default)
        {
            if (count <= 0) return;
            Instance.SpawnBurst(position, kind, count, direction);
        }

        // =====================================================================
        // LIFECYCLE
        // =====================================================================

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (_hitStopActive)
            {
                _hitStopActive = false;
                Time.timeScale = _restoreScale;
            }
        }

        private void Update()
        {
            UpdateHitStop();

            // Trauma decays in real time so a hit-stop doesn't keep the camera shaking.
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 1.6f);

            UpdateParticles(Time.deltaTime);
            UpdateNumbers(Time.unscaledDeltaTime);
        }

        private void UpdateHitStop()
        {
            if (!_hitStopActive || Time.unscaledTime < _hitStopUntil) return;
            _hitStopActive = false;

            // Only restore if nobody else changed the scale in the meantime (scene load, menus).
            if (Mathf.Approximately(Time.timeScale, HitStopScale))
                Time.timeScale = _restoreScale <= 0f ? 1f : _restoreScale;
        }

        // =====================================================================
        // CAMERA SHAKE (render-time offset: the follow camera never sees it)
        // =====================================================================

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_trauma <= 0f || cam != Camera.main) return;

            float shake = _trauma * _trauma * MaxShakeOffset * ShakeStrength;
            float t = Time.unscaledTime * 25f;
            _appliedOffset = new Vector3(
                (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f) * shake,
                (Mathf.PerlinNoise(0.7f, t) * 2f - 1f) * shake,
                0f);
            _shakenCamera = cam;
            cam.transform.position += _appliedOffset;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != _shakenCamera || _shakenCamera == null) return;
            cam.transform.position -= _appliedOffset;
            _appliedOffset = Vector3.zero;
            _shakenCamera = null;
        }

        // =====================================================================
        // PARTICLES
        // =====================================================================

        private void SpawnBurst(Vector3 position, ParticleKind kind, int count, Vector2 direction)
        {
            Vector2 bias = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;

            for (int i = 0; i < count && _particles.Count < MaxParticles; i++)
            {
                var p = _particlePool.Count > 0 ? _particlePool.Pop() : CreateParticle();
                p.Renderer.gameObject.SetActive(true);
                p.Renderer.transform.position = position + (Vector3)(Random.insideUnitCircle * 0.12f);

                float speed;
                float spread;
                switch (kind)
                {
                    case ParticleKind.Sparks:
                        speed = Random.Range(5f, 10f); spread = 70f; p.Gravity = 9f;
                        p.MaxLife = Random.Range(0.12f, 0.28f); p.StartSize = Random.Range(0.05f, 0.09f);
                        p.Color = Color.Lerp(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.6f, 0.15f), Random.value);
                        break;
                    case ParticleKind.Dust:
                        speed = Random.Range(0.6f, 1.8f); spread = 80f; p.Gravity = -0.6f;
                        p.MaxLife = Random.Range(0.4f, 0.75f); p.StartSize = Random.Range(0.18f, 0.32f);
                        p.Color = new Color(0.62f, 0.55f, 0.45f, 0.55f);
                        break;
                    case ParticleKind.WoodChips:
                        speed = Random.Range(2.5f, 5f); spread = 55f; p.Gravity = 16f;
                        p.MaxLife = Random.Range(0.35f, 0.6f); p.StartSize = Random.Range(0.07f, 0.12f);
                        p.Color = Color.Lerp(new Color(0.55f, 0.36f, 0.18f), new Color(0.8f, 0.62f, 0.38f), Random.value);
                        break;
                    case ParticleKind.StoneChips:
                        speed = Random.Range(2.5f, 5.5f); spread = 60f; p.Gravity = 18f;
                        p.MaxLife = Random.Range(0.3f, 0.55f); p.StartSize = Random.Range(0.06f, 0.11f);
                        p.Color = Color.Lerp(new Color(0.45f, 0.45f, 0.47f), new Color(0.75f, 0.74f, 0.72f), Random.value);
                        break;
                    default: // Blood
                        speed = Random.Range(2f, 5f); spread = 50f; p.Gravity = 14f;
                        p.MaxLife = Random.Range(0.3f, 0.55f); p.StartSize = Random.Range(0.07f, 0.13f);
                        p.Color = Color.Lerp(new Color(0.55f, 0.02f, 0.04f), new Color(0.85f, 0.08f, 0.1f), Random.value);
                        break;
                }

                float angle = Random.Range(-spread, spread);
                p.Velocity = (Vector2)(Quaternion.Euler(0f, 0f, angle) * bias) * speed;
                p.Life = p.MaxLife;
                p.Renderer.color = p.Color;
                p.Renderer.transform.localScale = Vector3.one * p.StartSize;
                _particles.Add(p);
            }
        }

        private Particle CreateParticle()
        {
            var sr = new GameObject("FX").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = FeedbackSprites.Circle;
            sr.sortingOrder = 30;
            return new Particle { Renderer = sr };
        }

        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Renderer == null)
                {
                    if (p.Renderer != null) p.Renderer.gameObject.SetActive(false);
                    _particles.RemoveAt(i);
                    if (p.Renderer != null) _particlePool.Push(p);
                    continue;
                }

                p.Velocity.y -= p.Gravity * dt;
                p.Velocity *= 1f - 1.5f * dt; // drag
                p.Renderer.transform.position += (Vector3)(p.Velocity * dt);

                float k = p.Life / p.MaxLife;
                p.Renderer.transform.localScale = Vector3.one * (p.StartSize * Mathf.Lerp(0.4f, 1f, k));
                var c = p.Color;
                c.a *= Mathf.Clamp01(k * 1.5f);
                p.Renderer.color = c;
            }
        }

        // =====================================================================
        // DAMAGE NUMBERS
        // =====================================================================

        private void SpawnNumber(Vector3 position, string text, DamageNumberStyle style)
        {
            if (_numbers.Count >= MaxNumbers) Recycle(_numbers[0], 0);

            var n = _numberPool.Count > 0 ? _numberPool.Pop() : CreateNumber();
            n.Text.gameObject.SetActive(true);
            n.Text.text = text;

            (Color color, float scale) = style switch
            {
                DamageNumberStyle.Heavy => (new Color(1f, 0.85f, 0.2f), 1.45f),
                DamageNumberStyle.PlayerHurt => (new Color(1f, 0.3f, 0.3f), 1.15f),
                DamageNumberStyle.Blocked => (new Color(0.7f, 0.85f, 1f), 1f),
                DamageNumberStyle.Immune => (new Color(0.7f, 0.7f, 0.7f), 0.85f),
                DamageNumberStyle.Heal => (new Color(0.4f, 1f, 0.45f), 1f),
                _ => (Color.white, 1f)
            };

            n.Color = color;
            n.Scale = scale;
            n.Start = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
            n.Drift = Random.Range(-0.4f, 0.4f);
            n.MaxLife = style == DamageNumberStyle.Heavy ? 1f : 0.8f;
            n.Life = n.MaxLife;
            n.Text.color = color;
            n.Text.transform.position = n.Start;
            _numbers.Add(n);
        }

        private FloatingNumber CreateNumber()
        {
            var text = new GameObject("DamageNumber").AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, false);
            text.fontSize = 4f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 220);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.GetComponent<MeshRenderer>().sortingOrder = 40;
            return new FloatingNumber { Text = text };
        }

        private void UpdateNumbers(float dt)
        {
            for (int i = _numbers.Count - 1; i >= 0; i--)
            {
                var n = _numbers[i];
                if (n.Text == null)
                {
                    _numbers.RemoveAt(i);
                    continue;
                }

                n.Life -= dt;
                if (n.Life <= 0f)
                {
                    Recycle(n, i);
                    continue;
                }

                float t = 1f - n.Life / n.MaxLife;
                // Pop in, rise with ease-out, fade in the last third.
                float pop = t < 0.12f ? Mathf.Lerp(0.4f, 1.25f, t / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.12f) / 0.15f));
                float rise = 1f - (1f - t) * (1f - t);
                n.Text.transform.position = n.Start + new Vector3(n.Drift * t, rise * 1.1f, 0f);
                n.Text.transform.localScale = Vector3.one * (n.Scale * pop);
                var c = n.Color;
                c.a = t > 0.66f ? Mathf.Lerp(1f, 0f, (t - 0.66f) / 0.34f) : 1f;
                n.Text.color = c;
            }
        }

        private void Recycle(FloatingNumber n, int index)
        {
            _numbers.RemoveAt(index);
            if (n.Text == null) return;
            n.Text.gameObject.SetActive(false);
            _numberPool.Push(n);
        }
    }
}
