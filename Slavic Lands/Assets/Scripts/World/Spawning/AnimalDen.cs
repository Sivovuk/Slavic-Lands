using System.Collections.Generic;
using Entities;
using UnityEngine;

namespace World.Spawning
{
    /// <summary>
    /// Fixed spawn point for animals (den, burrow, nest). Keeps up to <see cref="_maxAlive"/> animals alive
    /// around itself and replaces killed ones after <see cref="_respawnDelay"/> seconds.
    /// Place it in the scene via "Slavic Lands/World/Create Animal Den" or add the component manually.
    /// </summary>
    public class AnimalDen : MonoBehaviour
    {
        public enum DenType { Den, Burrow, Nest }

        [SerializeField] private EntityBase _animalPrefab;
        [SerializeField] private DenType _denType = DenType.Den;
        [SerializeField, Min(1)] private int _maxAlive = 2;
        [SerializeField, Min(0f)] private float _respawnDelay = 90f;
        [SerializeField, Min(0f)] private float _spawnRadius = 1.5f;
        [Tooltip("Nests: spawn this high above the den.")]
        [SerializeField] private float _spawnHeightOffset;
        [Tooltip("Do not respawn while the player is this close (no animals popping into view).")]
        [SerializeField] private float _noRespawnWhenPlayerWithin = 6f;

        private readonly List<EntityBase> _alive = new List<EntityBase>();
        private readonly List<float> _pendingRespawns = new List<float>();
        private bool _emptiedByCheat;

        public EntityBase AnimalPrefab
        {
            get => _animalPrefab;
            set => _animalPrefab = value;
        }

        public DenType Type
        {
            get => _denType;
            set => _denType = value;
        }

        private void Start()
        {
            if (_animalPrefab == null)
            {
                Debug.LogWarning($"AnimalDen '{name}' has no animal prefab assigned.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _maxAlive; i++)
                Spawn();
        }

        private void Update()
        {
            if (Core.DevCheats.BlockAnimals)
            {
                foreach (var animal in _alive)
                    if (animal != null) Destroy(animal.gameObject);
                _alive.Clear();
                _pendingRespawns.Clear();
                _emptiedByCheat = true;
                return;
            }

            if (_emptiedByCheat)
            {
                _emptiedByCheat = false;
                for (int i = 0; i < _maxAlive; i++)
                    Spawn();
            }

            // Clean up animals that died / were destroyed and schedule replacements.
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                if (_alive[i] == null || _alive[i].IsDead)
                {
                    _alive.RemoveAt(i);
                    _pendingRespawns.Add(Time.time + _respawnDelay);
                }
            }

            for (int i = _pendingRespawns.Count - 1; i >= 0; i--)
            {
                if (Time.time < _pendingRespawns[i] || IsPlayerTooClose()) continue;
                _pendingRespawns.RemoveAt(i);
                Spawn();
            }
        }

        private bool IsPlayerTooClose()
        {
            var player = Gameplay.Player.PlayerController.Instance;
            return player != null &&
                   Vector2.Distance(player.transform.position, transform.position) < _noRespawnWhenPlayerWithin;
        }

        private void Spawn()
        {
            if (_alive.Count >= _maxAlive) return;

            Vector3 offset = new Vector3(Random.Range(-_spawnRadius, _spawnRadius), _spawnHeightOffset, 0f);
            var animal = Instantiate(_animalPrefab, transform.position + offset, Quaternion.identity, transform);
            _alive.Add(animal);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _denType switch
            {
                DenType.Nest => new Color(0.6f, 0.8f, 1f),
                DenType.Burrow => new Color(0.8f, 0.6f, 0.3f),
                _ => new Color(0.9f, 0.3f, 0.3f)
            };
            Gizmos.DrawWireSphere(transform.position + Vector3.up * _spawnHeightOffset, 0.4f);
            Gizmos.DrawLine(transform.position + Vector3.left * _spawnRadius, transform.position + Vector3.right * _spawnRadius);
        }
    }
}
