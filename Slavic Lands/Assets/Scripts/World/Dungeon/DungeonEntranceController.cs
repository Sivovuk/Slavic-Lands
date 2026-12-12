using Gameplay.Player;
using UI.Game.Dungeon;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>
    /// An entry point of the dungeon: the surface entrance or the start of a level.
    /// Pressing E inside the trigger opens the travel menu (surface + every unlocked level).
    /// </summary>
    public class DungeonEntranceController : MonoBehaviour
    {
        [SerializeField] private Transform _positionToSend;   // Legacy: destination point (surface entrance only)
        private GameObject _target;                          // Reference to the player

        private PlayerInputSystem _playerInputSystem;
        private DungeonManager _dungeonManager;

        private bool _isPlayerIn;                            // Whether the player is in the entrance trigger

        /// <summary>Whether this entry can be travelled to (surface always, levels once unlocked).</summary>
        public bool IsLevelActivated
        {
            get
            {
                if (_dungeonManager == null) return false;
                int index = _dungeonManager.Levels.IndexOf(this);
                return index >= 0 && _dungeonManager.IsUnlocked(index);
            }
        }

        private void Awake()
        {
            _dungeonManager = GetComponentInParent<DungeonManager>();
            if (_dungeonManager == null) _dungeonManager = FindAnyObjectByType<DungeonManager>();
            _playerInputSystem = GetComponent<PlayerInputSystem>();
        }

        private void OnEnable()
        {
            // Subscribe to interaction input
            if (_playerInputSystem != null)
                _playerInputSystem.OnInteractionClick += OpenDungeonLevels;
        }

        private void OnDisable()
        {
            // Unsubscribe to prevent memory leaks
            if (_playerInputSystem != null)
                _playerInputSystem.OnInteractionClick -= OpenDungeonLevels;
        }

        private void Start()
        {
            // Entrances without their own input component listen to the player's input.
            if (_playerInputSystem == null && PlayerController.Instance != null &&
                PlayerController.Instance.TryGetComponent(out _playerInputSystem))
            {
                _playerInputSystem.OnInteractionClick += OpenDungeonLevels;
            }
        }

        /// <summary>
        /// Opens the travel menu when the player presses E at the entrance.
        /// </summary>
        private void OpenDungeonLevels()
        {
            if (!_isPlayerIn || _target == null || DungeonLevelsUI.Instance == null) return;

            DungeonLevelsUI.Instance.UpdateLevelsUI();
            DungeonLevelsUI.Instance.Open(_target);
        }

        /// <summary>
        /// Moves the player to the chosen entry (0 = surface, 1..N = dungeon level).
        /// </summary>
        public void EnterDungeon(int levelIndex)
        {
            if (_dungeonManager == null) return;
            _dungeonManager.TravelTo(levelIndex, _target != null ? _target : PlayerController.Instance?.gameObject);
        }

        /// <summary>
        /// Kept for compatibility (progress now lives in DungeonManager).
        /// </summary>
        public void SetLevelActive()
        {
        }

        // --- PLAYER DETECTION ---

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isPlayerIn = true;
                _target = other.gameObject;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                _isPlayerIn = false;
                _target = null;
            }
        }
    }
}
