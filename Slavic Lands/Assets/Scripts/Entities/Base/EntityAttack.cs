using System;
using Core.Combat;
using Core.Interfaces;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Handles enemy AI attacking logic including detecting the player,
    /// deciding whether to chase, attack, or flee, and invoking relevant events.
    /// </summary>
    public class EntityAttack : MonoBehaviour
    {
        // Combat stats
        private float _attackDamage = 10f;
        private float _attackCooldown = 1f;
        private float _attackRange = 1f;
        private float _detectionRadius = 5f;

        [SerializeField] private bool _isAfraid;                 // Determines if the entity flees instead of chases
        [SerializeField] private LayerMask _detectionLayers;     // Which layers can be detected (e.g., Player)
        [SerializeField] private float _knockbackForce = 4f;     // Impulse applied to the player on hit

        [Tooltip("Phase 5: seconds of warning (red '!') before the bite / swipe lands - the player's window to block or dash.")]
        [SerializeField, Min(0f)] private float _windUp = 0.35f;

        private float _windUpRemaining = -1f;

        // Phase 6: aggressive animals are more dangerous at night (see World.Atmosphere.DayNightCycle).
        private bool NightAffected => !_isAfraid && this is AnimalAttack;
        private float DetectionRadius => _detectionRadius * (NightAffected ? World.Atmosphere.DayNightCycle.DetectionMultiplier : 1f);
        private float AttackDamage => _attackDamage * (NightAffected ? World.Atmosphere.DayNightCycle.DamageMultiplier : 1f);
        private Combat.Feedback.AttackTelegraph _telegraph;

        /// <summary>True while the attack is telegraphed and about to land.</summary>
        public bool IsWindingUp => _windUpRemaining >= 0f;

        /// <summary>Aggressive animals chase and attack, passive ones (rabbit, deer) flee.</summary>
        public bool IsAfraid
        {
            get => _isAfraid;
            set => _isAfraid = value;
        }

        private float _attackTimer;      // Tracks time since last attack
        private Transform _target;       // Reference to the detected player
        private bool _wasChasing;        // Tracks state transition for chasing

        // --- Public Properties for External Access ---

        public Transform Target => _target;

        public bool IsAttacking { get; private set; }

        public bool IsChasing => !_isAfraid && _target != null;

        public bool IsFleeing => _isAfraid && _target != null;

        // --- Events ---

        public event Action<bool> OnStartAttacking;
        public event Action<bool> OnStopAttacking;
        public event Action<bool> OnTargetDetected;
        public event Action<bool> OnStartChasing;
        public event Action<bool> OnStopChasing;

        private EntityBase _entity;

        private void Awake()
        {
            _entity = GetComponent<EntityBase>();
        }

        private void Update()
        {
            // Stunned (Shield Bash) entities neither move nor attack.
            if (_entity != null && _entity.IsStunned)
            {
                _attackTimer = 0f;
                CancelWindUp();
                return;
            }

            DetectTarget();

            if (IsWindingUp)
            {
                _windUpRemaining -= Time.deltaTime;
                if (_windUpRemaining < 0f) LandWindUp();
                return;
            }

            // Detect change in chasing state
            bool isCurrentlyChasing = IsChasing;
            if (isCurrentlyChasing != _wasChasing)
            {
                if (isCurrentlyChasing)
                    OnStartChasing?.Invoke(true);
                else
                    OnStopChasing?.Invoke(false);

                _wasChasing = isCurrentlyChasing;
            }

            // No target to act on
            if (_target == null)
            {
                IsAttacking = false;
                return;
            }

            float distance = Vector2.Distance(transform.position, _target.position);

            // If close enough and not afraid, attempt attack
            if (!_isAfraid && distance <= _attackRange)
            {
                HandleAttack();
            }
            // If target moved out of range, stop attacking
            else if (IsAttacking)
            {
                IsAttacking = false;
                OnStopAttacking?.Invoke(false);
            }
        }

        /// <summary>
        /// Detects potential targets in the specified detection radius using layer masks.
        /// </summary>
        private void DetectTarget()
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, DetectionRadius, _detectionLayers);
            bool detected = false;

            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player"))
                {
                    if (_target != hit.transform)
                    {
                        _target = hit.transform;
                        // Phase 6: aggressive animals announce themselves (wolf howl, bear roar).
                        if (!_isAfraid && _entity != null)
                            GameAudio.AudioManager.PlayCry(_entity.KindName, transform.position, this, 8f);
                        OnTargetDetected?.Invoke(true);
                    }
                    detected = true;
                    break;
                }
            }

            if (!detected && _target != null)
            {
                _target = null;
                OnTargetDetected?.Invoke(false);
            }
        }

        /// <summary>
        /// Executes an attack if cooldown has passed, and applies damage to the target.
        /// </summary>
        private void HandleAttack()
        {
            _attackTimer += Time.deltaTime;

            if (_attackTimer >= _attackCooldown)
            {
                _attackTimer = 0f;

                if (_windUp <= 0f)
                {
                    Strike();
                    return;
                }

                // Phase 5: telegraph first, the hit lands after the wind-up (if the player is still in reach).
                _windUpRemaining = _windUp;
                IsAttacking = true;
                OnStartAttacking?.Invoke(true);
                _telegraph ??= Combat.Feedback.AttackTelegraph.For(gameObject);
                _telegraph.Show(Combat.Feedback.AttackTelegraph.Kind.Melee, _windUp);
            }
        }

        private void LandWindUp()
        {
            _windUpRemaining = -1f;
            if (_telegraph != null) _telegraph.Hide();

            // Stepping back or dashing away during the wind-up makes it miss.
            if (_target == null || Vector2.Distance(transform.position, _target.position) > _attackRange * 1.35f) return;
            Strike();
        }

        private void CancelWindUp()
        {
            if (!IsWindingUp) return;
            _windUpRemaining = -1f;
            if (_telegraph != null) _telegraph.Hide();
        }

        private void Strike()
        {
            // Prefer the full hit (attacker position -> blocking & knockback direction).
            if (_target.TryGetComponent<IHittable>(out var hittable))
            {
                hittable.ReceiveHit(HitInfo.FromSource(AttackDamage, ToolType.BattleAxe, gameObject, _knockbackForce));
                if (_windUp <= 0f) OnStartAttacking?.Invoke(true);
            }
            else if (_target.TryGetComponent<IDamageable>(out var damageable))
            {
                damageable.TakeDamage(AttackDamage, ToolType.BattleAxe);
                if (_windUp <= 0f) OnStartAttacking?.Invoke(true);
            }
        }

        /// <summary>
        /// Allows setting attack-related stats externally (e.g., from a ScriptableObject or spawner).
        /// </summary>
        public void SetAttackStats(float damage, float cooldown, float detectionRadius, float attackRange)
        {
            _attackDamage = damage;
            _attackCooldown = cooldown;
            _detectionRadius = detectionRadius;
            _attackRange = attackRange;
        }

        /// <summary>
        /// Draws visual gizmos in the scene view to help visualize detection and attack range.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _detectionRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _attackRange);
        }
    }
}
