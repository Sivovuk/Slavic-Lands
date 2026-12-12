using System.Collections.Generic;
using Core.Interfaces;
using Gameplay.Player;
using UnityEngine;

namespace Combat.Projectiles
{
    /// <summary>
    /// This script controls the behavior of an arrow projectile fired by the player.
    /// It handles movement, collision detection, applying damage, and visual rotation.
    /// A Piercing Arrow passes through up to <c>maxTargets</c> damageable targets.
    /// </summary>
    public class ArrowProjectile : MonoBehaviour
    {
        // Default type of this projectile (overridden by Init)
        [SerializeField] private ToolType _actionType = ToolType.Bow;

        // Determines whether the projectile should apply knockback force on hit
        [SerializeField] private bool _applyForce;

        [SerializeField] private float _maxLifetime = 8f;

        [Tooltip("How long an arrow stays stuck in the ground / a target before it disappears.")]
        [SerializeField] private float _stuckLifetime = 5f;

        private float _destroyAt;

        // Public getter for the Rigidbody2D component
        public Rigidbody2D Rigidbody2D { get; private set; }

        // Cached references
        private Collider2D _collider2D;
        private PlayerCombat _playerCombat;

        // Damage and push force values to apply on hit
        private float _damage;
        private float _pushForce;
        private int _remainingTargets = 1;
        private readonly HashSet<Transform> _alreadyHitTargets = new HashSet<Transform>();

        // Flags to track projectile state
        private bool _isFlying = false;
        private bool _alreadyHit = false;

        private void Awake()
        {
            // Get required components at initialization
            Rigidbody2D = GetComponent<Rigidbody2D>();
            _collider2D = GetComponent<Collider2D>();
        }

        private void Start()
        {
            // Arrows that never hit anything should not live forever
            _destroyAt = Time.time + _maxLifetime;
        }

        private void Update()
        {
            if (Time.time >= _destroyAt && _destroyAt > 0f)
            {
                Destroy(gameObject);
                return;
            }

            // While flying, rotate the arrow to match the velocity direction
            if (_isFlying)
            {
                float angle = Mathf.Atan2(Rigidbody2D.linearVelocity.y, Rigidbody2D.linearVelocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            }
        }

        /// <summary>
        /// Initializes the projectile with damage, push force, and the originating player combat script.
        /// </summary>
        public void Init(PlayerCombat playerCombat, float damage, float pushForce)
        {
            Init(playerCombat, damage, pushForce, _actionType, 1);
        }

        public void Init(PlayerCombat playerCombat, float damage, float pushForce, ToolType shotType, int maxTargets)
        {
            _playerCombat = playerCombat;
            _pushForce = pushForce;
            _isFlying = true;
            _damage = damage;
            _actionType = shotType;
            _remainingTargets = Mathf.Max(1, maxTargets);
            _applyForce = _applyForce || pushForce > 0f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Avoid multiple collisions
            if (_alreadyHit) return;
            if (_playerCombat != null && other.transform.IsChildOf(_playerCombat.transform)) return;

            // If the arrow hits something damageable (e.g., enemy)
            if (other.TryGetComponent<IDamageable>(out var damageable))
            {
                if (!_alreadyHitTargets.Add(other.transform)) return;

                // Calculate direction for knockback
                Vector2 direction = (other.transform.position - transform.position).normalized;

                damageable.TakeDamage(_damage, _actionType);

                // Optionally apply knockback
                if (_applyForce)
                {
                    damageable.ApplyKnockback(direction, _pushForce);
                }

                if (_playerCombat != null)
                    _playerCombat.ReportArrowHit(_actionType);

                // Piercing arrows keep flying until they run out of targets
                _remainingTargets--;
                if (_remainingTargets <= 0)
                {
                    StopProjectile(RigidbodyType2D.Kinematic);
                    transform.SetParent(other.transform, true); // stays stuck in the target while it moves
                }
            }
            // If it hits the ground, just stop without applying effects
            else if (other.CompareTag("Ground"))
            {
                StopProjectile(RigidbodyType2D.Static);
            }
        }

        /// <summary>
        /// Stops the projectile's movement and schedules it for destruction.
        /// </summary>
        private void StopProjectile(RigidbodyType2D bodyType)
        {
            _isFlying = false;
            _alreadyHit = true;

            // Stop movement
            Rigidbody2D.linearVelocity = Vector2.zero;
            Rigidbody2D.bodyType = bodyType;

            // Stuck arrows stay visible for a few seconds, then disappear
            _destroyAt = Time.time + _stuckLifetime;
        }
    }
}
