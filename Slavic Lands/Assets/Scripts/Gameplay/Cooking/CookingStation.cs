using Core;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Cooking
{
    /// <summary>
    /// Hearth (Ognjište): stand next to it and press E to start cooking raw meat, one piece every few seconds.
    /// Free, but the player has to wait; walking away or pressing E again stops it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CookingStation : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _secondsPerPiece = 2.5f;

        private PlayerInputSystem _input;
        private bool _playerInside;
        private bool _cooking;
        private float _timer;
        private TextMeshPro _label;
        private SpriteRenderer _fire;

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.5f, 2f);
            box.offset = new Vector2(0f, 1f);
        }

        private void Start()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            BuildVisual();

            if (PlayerController.Instance != null && PlayerController.Instance.TryGetComponent(out _input))
                _input.OnInteractionClick += Toggle;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.OnInteractionClick -= Toggle;
        }

        private void BuildVisual()
        {
            if (transform.Find("Fire") != null)
            {
                _fire = transform.Find("Fire").GetComponent<SpriteRenderer>();
                _label = GetComponentInChildren<TextMeshPro>();
                return;
            }

            // Campfire art ("Visual" child, set up in the scene) or a placeholder stone base; flickering fire + label.
            float fireY = 0.55f;
            var art = transform.Find("Visual");
            if (art != null && art.TryGetComponent(out SpriteRenderer logs))
            {
                fireY = logs.bounds.max.y - transform.position.y;
            }
            else
            {
                var stones = new GameObject("Stones").AddComponent<SpriteRenderer>();
                stones.transform.SetParent(transform, false);
                stones.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                stones.transform.localScale = new Vector3(1.4f, 0.3f, 1f);
                stones.sprite = RuntimeUIFactory.WhiteSprite;
                stones.color = new Color(0.35f, 0.33f, 0.3f);
                stones.sortingOrder = 4;
            }

            _fire = new GameObject("Fire").AddComponent<SpriteRenderer>();
            _fire.transform.SetParent(transform, false);
            _fire.transform.localPosition = new Vector3(0f, fireY, 0f);
            _fire.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            _fire.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _fire.sprite = RuntimeUIFactory.WhiteSprite;
            _fire.color = new Color(1f, 0.55f, 0.1f);
            _fire.sortingOrder = 5;

            _label = new GameObject("Label").AddComponent<TextMeshPro>();
            _label.transform.SetParent(transform, false);
            _label.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            _label.fontSize = 3f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.rectTransform.sizeDelta = new Vector2(6f, 1f);
            _label.GetComponent<MeshRenderer>().sortingOrder = 8;
            _label.text = "Ognjište (E)";
        }

        private void Update()
        {
            if (_fire != null)
            {
                float flicker = 1f + Mathf.Sin(Time.time * 12f) * 0.08f + (_cooking ? 0.25f : 0f);
                _fire.transform.localScale = new Vector3(0.6f, 0.6f, 1f) * flicker;
            }

            if (!_cooking) return;

            var player = PlayerController.Instance;
            if (player == null || !_playerInside || player.PlayerResources.GetResource(ResourceType.RawMeat) <= 0)
            {
                Stop(player != null && player.PlayerResources.GetResource(ResourceType.RawMeat) <= 0 ? "Sve meso je skuvano" : "Kuvanje prekinuto");
                return;
            }

            _timer += Time.deltaTime;
            if (_label != null)
                _label.text = $"Kuvanje... {Mathf.FloorToInt(_timer / _secondsPerPiece * 100f)}%\n" +
                              $"Sirovo: {player.PlayerResources.GetResource(ResourceType.RawMeat)}";

            if (_timer >= _secondsPerPiece)
            {
                _timer = 0f;
                CookingService.Cook(player, 1);
            }
        }

        private void Toggle()
        {
            if (!_playerInside || UIInputBlocker.IsBlocked) return;

            if (_cooking)
            {
                Stop("Kuvanje zaustavljeno");
                return;
            }

            var player = PlayerController.Instance;
            if (player == null || player.PlayerResources.GetResource(ResourceType.RawMeat) <= 0)
            {
                ScreenMessageUI.Show("Nemaš sirovog mesa za kuvanje", 1.5f);
                return;
            }

            _cooking = true;
            _timer = 0f;
            ScreenMessageUI.Show("Kuvaš meso... (ostani pored ognjišta)", 1.5f);
        }

        private void Stop(string message)
        {
            _cooking = false;
            _timer = 0f;
            if (_label != null) _label.text = "Ognjište (E)";
            if (!string.IsNullOrEmpty(message)) ScreenMessageUI.Show(message, 1.5f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerInside = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _playerInside = false;
        }
    }
}
