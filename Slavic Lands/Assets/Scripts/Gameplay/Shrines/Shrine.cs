using Core;
using Data.Shrines;
using Gameplay.Player;
using TMPro;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Shrines
{
    /// <summary>
    /// A Slavic shrine in the world (Phase 7). Stand next to it and press E to offer the first sacrifice you can afford;
    /// the deity grants its blessing for <see cref="ShrineSO.DurationSeconds"/>. Only one blessing is active at a time,
    /// so praying at another shrine replaces it. Placeholder art (stone pillar + idol) is built from code.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Shrine : MonoBehaviour
    {
        [SerializeField] private ShrineSO _shrine;

        private bool _playerInside;
        private PlayerInputSystem _input;
        private TextMeshPro _label;
        private SpriteRenderer _flame;

        public ShrineSO Data
        {
            get => _shrine;
            set => _shrine = value;
        }

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.4f, 2.6f);
            box.offset = new Vector2(0f, 1.1f);
        }

        private void Start()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            BuildVisual();
            ShrineBlessing.Changed += UpdateVisual;
            UpdateVisual();

            if (PlayerController.Instance != null && PlayerController.Instance.TryGetComponent(out _input))
                _input.OnInteractionClick += Pray;
        }

        private void OnDestroy()
        {
            ShrineBlessing.Changed -= UpdateVisual;
            if (_input != null) _input.OnInteractionClick -= Pray;
        }

        private void Update()
        {
            // Gentle flicker of the offering fire.
            if (_flame == null) return;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;
            _flame.transform.localScale = new Vector3(0.35f * pulse, 0.45f * pulse, 1f);
        }

        private void Pray()
        {
            if (!_playerInside || _shrine == null || UIInputBlocker.IsBlocked) return;

            var player = PlayerController.Instance;
            var blessing = player != null ? player.GetComponent<ShrineBlessing>() : null;
            if (blessing == null) return;

            var option = FindAffordableOption(player);
            if (option == null)
            {
                ScreenMessageUI.Show($"{_shrine.DeityName} traži žrtvu: {_shrine.DescribeSacrifices()}", 2.5f);
                return;
            }

            foreach (var cost in option.Costs)
                player.PlayerResources.TrySpendResource(cost.ResourceType, cost.Amount);

            var previous = ShrineBlessing.Active;
            blessing.Grant(_shrine);
            GameAudio.AudioManager.Play(GameAudio.SoundId.Pickup);

            string replaced = previous != null && previous != _shrine ? $" (zamenjuje blagoslov boga {previous.DeityName})" : string.Empty;
            ScreenMessageUI.Show($"{_shrine.DeityName} prima žrtvu{replaced}. {_shrine.BlessingDescription}", 3f);
            player.SavePlayer();
        }

        private ShrineSO.SacrificeOption FindAffordableOption(PlayerController player)
        {
            foreach (var option in _shrine.Sacrifices)
            {
                if (option.Costs.Count == 0) continue;

                bool affordable = true;
                foreach (var cost in option.Costs)
                    if (!player.PlayerResources.HasResource(cost.ResourceType, cost.Amount))
                    {
                        affordable = false;
                        break;
                    }

                if (affordable) return option;
            }

            return null;
        }

        // --- Visual ---

        private void BuildVisual()
        {
            Color stone = new Color(0.42f, 0.4f, 0.38f);
            Color tint = _shrine != null ? _shrine.Color : Color.white;

            CreatePart("Base", new Vector3(0f, 0.12f, 0f), new Vector3(1.8f, 0.25f, 1f), stone * 0.8f, 3);
            CreatePart("Pillar", new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 1.5f, 1f), stone, 3);
            CreatePart("Idol", new Vector3(0f, 1.85f, 0f), new Vector3(0.75f, 0.45f, 1f), Color.Lerp(stone, tint, 0.55f), 4);
            CreatePart("BowlLeft", new Vector3(-0.65f, 0.38f, 0f), new Vector3(0.35f, 0.18f, 1f), stone * 0.7f, 4);
            _flame = CreatePart("Flame", new Vector3(-0.65f, 0.62f, 0f), new Vector3(0.35f, 0.45f, 1f), tint, 5);
            _flame.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            _label = new GameObject("Label").AddComponent<TextMeshPro>();
            _label.transform.SetParent(transform, false);
            _label.transform.localPosition = new Vector3(0f, 2.9f, 0f);
            _label.fontSize = 2.5f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.rectTransform.sizeDelta = new Vector2(9f, 2f);
            _label.GetComponent<MeshRenderer>().sortingOrder = 8;
            _label.gameObject.SetActive(false);
        }

        private SpriteRenderer CreatePart(string partName, Vector3 position, Vector3 scale, Color color, int order)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.sprite = RuntimeUIFactory.WhiteSprite;
            part.color = color;
            part.sortingOrder = order;
            return part;
        }

        private void UpdateVisual()
        {
            if (_label == null || _shrine == null) return;

            bool active = ShrineBlessing.Active == _shrine;
            if (_flame != null) _flame.enabled = active;

            string state = active ? "\n<color=#9CFF9C>Blagoslov je aktivan</color>" : string.Empty;
            _label.text = $"{_shrine.ShrineName} ({_shrine.DeityName})\n<size=80%>Žrtva: {_shrine.DescribeSacrifices()} (E)</size>{state}";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside = true;
            UpdateVisual();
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
