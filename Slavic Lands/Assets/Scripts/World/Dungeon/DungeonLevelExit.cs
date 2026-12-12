using System.Collections.Generic;
using Gameplay.Player;
using TMPro;
using UI.Game.Dungeon;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>
    /// Exit at the far end of a dungeon level. Reaching it permanently unlocks the next level;
    /// pressing E here opens the travel menu (go deeper or back to the surface).
    /// Created by "Slavic Lands/Setup Phase 2" at the spawn point farthest from the level start - move it as needed.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DungeonLevelExit : MonoBehaviour
    {
        [Tooltip("1-based level this exit belongs to.")]
        [SerializeField, Min(1)] private int _levelNumber = 1;

        private static readonly List<DungeonLevelExit> Instances = new List<DungeonLevelExit>();
        public static IReadOnlyList<DungeonLevelExit> All => Instances;

        private bool _playerInside;
        private GameObject _player;
        private PlayerInputSystem _input;

        public int LevelNumber
        {
            get => _levelNumber;
            set => _levelNumber = value;
        }

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 3f);
            box.offset = new Vector2(0f, 1.5f);
        }

        private void OnEnable() => Instances.Add(this);

        private void OnDisable()
        {
            Instances.Remove(this);
            if (_input != null) _input.OnInteractionClick -= OpenMenu;
        }

        private void Start()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            BuildMarker();

            if (PlayerController.Instance != null && PlayerController.Instance.TryGetComponent(out _input))
                _input.OnInteractionClick += OpenMenu;
        }

        private void BuildMarker()
        {
            if (transform.Find("Marker") != null) return;

            // Placeholder art: a glowing doorway with a label.
            var marker = new GameObject("Marker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            marker.transform.localScale = new Vector3(1.2f, 2.5f, 1f);
            marker.sprite = RuntimeUIFactory.WhiteSprite;
            marker.color = new Color(0.4f, 0.8f, 1f, 0.35f);
            marker.sortingOrder = 4;

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(6f, 1f);
            label.text = "Izlaz (E)";
            label.GetComponent<MeshRenderer>().sortingOrder = 8;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside = true;
            _player = other.gameObject;

            // Boss levels (6, 12): the exit opens only after the boss is beaten.
            if (Entities.DungeonBoss.IsAliveOn(_levelNumber))
            {
                ScreenMessageUI.Show("Izlaz je zapečaćen - prvo pobedi bosa ovog nivoa!", 2f);
                return;
            }

            DungeonManager.Instance?.CompleteLevel(_levelNumber);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside = false;
            _player = null;
        }

        private void OpenMenu()
        {
            if (!_playerInside || DungeonLevelsUI.Instance == null) return;
            DungeonLevelsUI.Instance.Open(_player);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1.5f, new Vector3(2f, 3f, 0f));
        }
    }
}
