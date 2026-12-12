using System.Collections.Generic;
using Core;
using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;
using World.Persistence;

namespace Gameplay.Saplings
{
    /// <summary>
    /// V = plant a Sapling at the player's feet. Also restores saplings planted in earlier sessions.
    /// </summary>
    public class SaplingPlanter : MonoBehaviour
    {
        [SerializeField] private SaplingConfigSO _config;
        [SerializeField] private float _minDistanceBetweenTrees = 1.5f;
        [SerializeField] private float _groundRayLength = 5f;

        private PlayerController _player;
        private PlayerExtraInput _input;
        private PlayerStateController _state;

        public SaplingConfigSO Config
        {
            get => _config;
            set => _config = value;
        }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _input = GetComponent<PlayerExtraInput>();
            _state = GetComponent<PlayerStateController>();
        }

        private void OnEnable()
        {
            if (_input != null) _input.OnPlant += TryPlant;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnPlant -= TryPlant;
        }

        private void Start()
        {
            // Re-create saplings / grown trees from the world save.
            var world = WorldStateManager.Instance;
            if (world == null || _config == null) return;

            foreach (var record in new List<SaplingSaveData>(world.GetSaplings(WorldStateManager.CurrentSceneName)))
                SaplingGrowth.Spawn(record, _config);
        }

        public void TryPlant()
        {
            if (_player == null || UIInputBlocker.IsBlocked) return;
            if (_state != null && !_state.CanAct) return;

            if (!_player.PlayerResources.HasResource(ResourceType.Sapling, 1))
            {
                ScreenMessageUI.Show("Nemaš mladicu (dobija se sečom drveća)", 1.5f);
                return;
            }

            if (_config == null || _config.TreePrefabs.Count == 0)
            {
                ScreenMessageUI.Show("Sadnja nije podešena (Slavic Lands > Setup Phase 1)", 2f);
                return;
            }

            if (!TryFindGround(out Vector2 groundPoint))
            {
                ScreenMessageUI.Show("Ovde ne možeš da posadiš", 1.2f);
                return;
            }

            if (IsTooCloseToTree(groundPoint))
            {
                ScreenMessageUI.Show("Preblizu drugog drveta", 1.2f);
                return;
            }

            _player.TrySpendResource(ResourceType.Sapling, 1);

            var record = new SaplingSaveData
            {
                Id = "planted|" + System.Guid.NewGuid().ToString("N"),
                SceneName = WorldStateManager.CurrentSceneName,
                X = groundPoint.x,
                Y = groundPoint.y,
                TreeIndex = Random.Range(0, _config.TreePrefabs.Count),
                PlantedUtc = WorldStateManager.UtcNowSeconds,
                GrowSeconds = _config.GrowSeconds
            };

            WorldStateManager.Instance?.AddSapling(record);
            SaplingGrowth.Spawn(record, _config);
            ScreenMessageUI.Show("Mladica je posađena", 1.2f);
        }

        private bool TryFindGround(out Vector2 point)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.5f;
            foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, _groundRayLength))
            {
                if (hit.collider.CompareTag("Ground"))
                {
                    point = hit.point;
                    return true;
                }
            }

            point = transform.position;
            return false;
        }

        private bool IsTooCloseToTree(Vector2 point)
        {
            foreach (var col in Physics2D.OverlapCircleAll(point, _minDistanceBetweenTrees))
            {
                if (col.GetComponentInParent<Resource>() != null || col.GetComponentInParent<SaplingGrowth>() != null)
                    return true;
            }

            return false;
        }
    }
}
