using Core;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UI.Runtime;
using UnityEngine;
using World.Atmosphere;
using World.Persistence;

namespace Environment.Herbs
{
    /// <summary>
    /// Medicinal herb bush (Lekovita biljka, Phase 6). Stand next to it and press E to pick every ripe herb.
    /// It regrows one herb per <see cref="_regrowSeconds"/> (twice as fast in rain) up to <see cref="_maxStock"/>.
    /// Stock and regrow time are kept in the world save, so herbs keep growing while the game is closed.
    /// Herbs are brewed into health potions by the cook (3 herbs + a small fee).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HerbPlant : MonoBehaviour
    {
        [SerializeField, Min(1)] private int _maxStock = 3;
        [SerializeField, Min(5f)] private float _regrowSeconds = 150f;

        private string _id;
        private int _stock;
        private double _lastRegrowUtc;
        private bool _playerInside;
        private PlayerInputSystem _input;
        private SpriteRenderer[] _leaves;
        private TextMeshPro _label;

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.6f, 1.6f);
            box.offset = new Vector2(0f, 0.6f);
        }

        private void Start()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            BuildVisual();

            _id = WorldStateManager.BuildSceneId(gameObject);
            var world = WorldStateManager.EnsureExists();
            if (world.TryGetNodeStock(_id, out int stock, out double last))
            {
                _stock = Mathf.Clamp(stock, 0, _maxStock);
                _lastRegrowUtc = last;
            }
            else
            {
                _stock = _maxStock;
                _lastRegrowUtc = WorldStateManager.UtcNowSeconds;
            }

            Regrow();
            UpdateVisual();

            if (PlayerController.Instance != null && PlayerController.Instance.TryGetComponent(out _input))
                _input.OnInteractionClick += Pick;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.OnInteractionClick -= Pick;
        }

        private void Update()
        {
            if (_stock >= _maxStock) return;
            Regrow();
        }

        /// <summary>Applies elapsed real time to the stock. Rain speeds the current growth up.</summary>
        private void Regrow()
        {
            double now = WorldStateManager.UtcNowSeconds;
            if (_stock >= _maxStock)
            {
                _lastRegrowUtc = now;
                return;
            }

            double interval = _regrowSeconds / WeatherSystem.HerbGrowthMultiplier;
            double elapsed = now - _lastRegrowUtc;
            if (elapsed < interval) return;

            int grown = (int)(elapsed / interval);
            _stock = Mathf.Min(_maxStock, _stock + grown);
            _lastRegrowUtc = _stock >= _maxStock ? now : _lastRegrowUtc + grown * interval;
            Persist();
            UpdateVisual();
        }

        private void Pick()
        {
            if (!_playerInside || UIInputBlocker.IsBlocked) return;

            var player = PlayerController.Instance;
            if (player == null) return;

            if (_stock <= 0)
            {
                ScreenMessageUI.Show("Biljka još nije ponovo izrasla", 1.5f);
                return;
            }

            int picked = _stock;
            if (_stock >= _maxStock) _lastRegrowUtc = WorldStateManager.UtcNowSeconds;
            _stock = 0;
            player.AddResource(picked, ResourceType.Herb);
            GameAudio.AudioManager.Play(GameAudio.SoundId.Pickup);
            ScreenMessageUI.Show($"+{picked} {ResourceNames.GetDisplayName(ResourceType.Herb)}", 1.5f);
            Persist();
            UpdateVisual();
        }

        private void Persist()
        {
            if (!string.IsNullOrEmpty(_id) && WorldStateManager.Instance != null)
                WorldStateManager.Instance.SetNodeStock(_id, _stock, _lastRegrowUtc);
        }

        private void BuildVisual()
        {
            // Placeholder art: three green leaves + a flower per ripe herb.
            _leaves = new SpriteRenderer[_maxStock];
            for (int i = 0; i < _maxStock; i++)
            {
                float x = (i - (_maxStock - 1) / 2f) * 0.32f;

                var stem = new GameObject($"Stem{i}").AddComponent<SpriteRenderer>();
                stem.transform.SetParent(transform, false);
                stem.transform.localPosition = new Vector3(x, 0.25f, 0f);
                stem.transform.localScale = new Vector3(0.06f, 0.5f, 1f);
                stem.sprite = RuntimeUIFactory.WhiteSprite;
                stem.color = new Color(0.2f, 0.5f, 0.2f);
                stem.sortingOrder = 3;

                var leaf = new GameObject($"Herb{i}").AddComponent<SpriteRenderer>();
                leaf.transform.SetParent(transform, false);
                leaf.transform.localPosition = new Vector3(x, 0.55f + (i % 2) * 0.1f, 0f);
                leaf.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                leaf.sprite = RuntimeUIFactory.WhiteSprite;
                leaf.sortingOrder = 4;
                _leaves[i] = leaf;
            }

            _label = new GameObject("Label").AddComponent<TextMeshPro>();
            _label.transform.SetParent(transform, false);
            _label.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            _label.fontSize = 2.5f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.rectTransform.sizeDelta = new Vector2(6f, 1f);
            _label.GetComponent<MeshRenderer>().sortingOrder = 8;
            _label.gameObject.SetActive(false);
        }

        private void UpdateVisual()
        {
            if (_leaves == null) return;
            for (int i = 0; i < _leaves.Length; i++)
            {
                bool ripe = i < _stock;
                _leaves[i].color = ripe ? new Color(0.85f, 0.35f, 0.9f) : new Color(0.25f, 0.45f, 0.25f, 0.6f);
            }

            if (_label != null)
                _label.text = _stock > 0 ? $"Lekovita biljka x{_stock} (E)" : "Lekovita biljka (raste...)";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside = true;
            if (_label != null) _label.gameObject.SetActive(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside = false;
            if (_label != null) _label.gameObject.SetActive(false);
        }
    }
}
