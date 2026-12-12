using Core;
using Gameplay.Player;
using TMPro;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Storage
{
    /// <summary>
    /// Village storage chest (Kovčeg, Phase 4). Stand next to it and press E to open the transfer window.
    /// Whatever is stored here stays safe when the player dies in the dungeon.
    /// Placeholder art is generated when the object has no SpriteRenderer of its own.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class StorageChest : MonoBehaviour
    {
        private PlayerInputSystem _input;
        private bool _playerInside;
        private TextMeshPro _label;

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
                _input.OnInteractionClick += Open;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.OnInteractionClick -= Open;
        }

        private void BuildVisual()
        {
            if (GetComponentInChildren<SpriteRenderer>() == null)
            {
                var body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(transform, false);
                body.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                body.transform.localScale = new Vector3(1.4f, 0.9f, 1f);
                body.sprite = RuntimeUIFactory.WhiteSprite;
                body.color = new Color(0.45f, 0.28f, 0.12f);
                body.sortingOrder = 4;

                var band = new GameObject("Band").AddComponent<SpriteRenderer>();
                band.transform.SetParent(transform, false);
                band.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                band.transform.localScale = new Vector3(1.45f, 0.12f, 1f);
                band.sprite = RuntimeUIFactory.WhiteSprite;
                band.color = new Color(0.75f, 0.65f, 0.3f);
                band.sortingOrder = 5;
            }

            _label = new GameObject("Label").AddComponent<TextMeshPro>();
            _label.transform.SetParent(transform, false);
            _label.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            _label.fontSize = 3f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.rectTransform.sizeDelta = new Vector2(6f, 1f);
            _label.GetComponent<MeshRenderer>().sortingOrder = 8;
            _label.text = "Kovčeg (E)";
            _label.gameObject.SetActive(false);
        }

        private void Open()
        {
            if (!_playerInside || UIInputBlocker.IsBlocked || StorageUI.IsOpen) return;
            StorageUI.Open();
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
            StorageUI.Close();
        }
    }
}
