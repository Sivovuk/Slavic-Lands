using System;
using System.Collections;
using System.Collections.Generic;
using Gameplay.Crafting;
using Gameplay.Player;
using Gameplay.Resources;
using SaveSystem;
using UI.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay.Death
{
    /// <summary>
    /// Dark-Souls-style death penalty (Corpse Run).
    ///  - On death every carried resource (except PlayerSO.ResourcesKeptOnDeath) is dropped on a corpse.
    ///    Weapons, tools and armour live in the inventory and are never dropped.
    ///  - Walking back to the corpse returns everything.
    ///  - Dying again before that destroys the old corpse and its resources permanently.
    ///  - The corpse is part of the player save, so quitting does not cheat the penalty.
    /// </summary>
    public class PlayerDeathController : MonoBehaviour
    {
        [SerializeField] private float _groundRayLength = 20f;

        private PlayerController _player;
        private Rigidbody2D _rigidbody;
        private Vector3 _sceneStartPosition;
        private CorpseDrop _corpse;
        private Coroutine _respawnRoutine;

        public CorpseDrop ActiveCorpse => _corpse;
        public event Action OnRespawned;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _rigidbody = GetComponent<Rigidbody2D>();
            // Recorded before PlayerController.Start moves the player to the saved position.
            _sceneStartPosition = transform.position;
        }

        private void OnEnable()
        {
            if (_player != null && _player.PlayerHealth != null)
                _player.PlayerHealth.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            if (_player != null && _player.PlayerHealth != null)
                _player.PlayerHealth.OnDeath -= HandleDeath;
        }

        private void HandleDeath()
        {
            if (_respawnRoutine != null) return;

            GetComponent<ArrowCrafter>()?.Cancel(null);
            _player.PlayerAnimationController?.TriggerDeath();
            if (_rigidbody != null) _rigidbody.linearVelocity = new Vector2(0f, _rigidbody.linearVelocity.y);

            bool lostOldCorpse = _corpse != null;
            if (lostOldCorpse)
            {
                Destroy(_corpse.gameObject);
                _corpse = null;
            }

            var dropped = TakeDroppableResources();
            if (dropped.Count > 0)
                _corpse = CorpseDrop.Create(FindGroundBelow(transform.position), dropped, this);

            _player.SavePlayer();

            ScreenMessageUI.Show(lostOldCorpse
                ? "POGINUO SI\nPrethodni resursi su izgubljeni zauvek."
                : "POGINUO SI\nResursi su ostali na mestu smrti.", 3f);

            _respawnRoutine = StartCoroutine(RespawnAfterDelay());
        }

        private Dictionary<ResourceType, int> TakeDroppableResources()
        {
            var dropped = new Dictionary<ResourceType, int>();
            var kept = _player.PlayerSO != null ? _player.PlayerSO.ResourcesKeptOnDeath : null;

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                if (kept != null && kept.Contains(type)) continue;

                int amount = _player.PlayerResources.GetResource(type);
                if (amount <= 0) continue;

                if (_player.PlayerResources.TrySpendResource(type, amount))
                    dropped[type] = amount;
            }

            return dropped;
        }

        private IEnumerator RespawnAfterDelay()
        {
            float delay = _player.PlayerSO != null ? _player.PlayerSO.RespawnDelay : 2.5f;
            yield return new WaitForSeconds(delay);
            Respawn();
            _respawnRoutine = null;
        }

        private void Respawn()
        {
            transform.position = GetRespawnPosition();
            if (_rigidbody != null) _rigidbody.linearVelocity = Vector2.zero;

            _player.PlayerAnimationController?.ResetToDefault();
            _player.PlayerHealth.Revive();
            _player.PlayerEnergy.RefillToMax();
            GetComponent<PlayerStateController>()?.ResetStates();
            _player.PlayerMovement.SetMovementLock(false);
            _player.PlayerCombat.Equip(_player.PlayerCombat.EquippedTool); // re-apply weapon visuals

            _player.SavePlayer();
            OnRespawned?.Invoke();
        }

        private Vector3 GetRespawnPosition()
        {
            RespawnPoint best = null;
            foreach (var point in FindObjectsByType<RespawnPoint>())
                if (best == null || point.Priority > best.Priority) best = point;

            return best != null ? best.transform.position : _sceneStartPosition;
        }

        private Vector3 FindGroundBelow(Vector3 position)
        {
            foreach (var hit in Physics2D.RaycastAll(position, Vector2.down, _groundRayLength))
                if (hit.collider.CompareTag("Ground"))
                    return hit.point;

            return position;
        }

        public void NotifyCorpseCollected(CorpseDrop corpse)
        {
            if (_corpse == corpse) _corpse = null;
        }

        // --- SAVE / LOAD (called by PlayerController) ---

        public CorpseSaveData ToSaveData()
        {
            var data = new CorpseSaveData();
            if (_corpse == null) return data;

            data.HasCorpse = true;
            data.SceneName = SceneManager.GetActiveScene().name;
            data.PositionX = _corpse.transform.position.x;
            data.PositionY = _corpse.transform.position.y;
            foreach (var pair in _corpse.Resources)
                data.Resources.Add(new ResourceSaveData { ResourceType = pair.Key, Amount = pair.Value });
            return data;
        }

        public void LoadFromSaveData(CorpseSaveData data)
        {
            if (data == null || !data.HasCorpse || data.Resources == null) return;
            if (data.SceneName != SceneManager.GetActiveScene().name) return;

            var resources = new Dictionary<ResourceType, int>();
            foreach (var entry in data.Resources)
                if (entry.Amount > 0) resources[entry.ResourceType] = entry.Amount;

            if (resources.Count > 0)
                _corpse = CorpseDrop.Create(new Vector3(data.PositionX, data.PositionY, 0f), resources, this);
        }
    }
}
