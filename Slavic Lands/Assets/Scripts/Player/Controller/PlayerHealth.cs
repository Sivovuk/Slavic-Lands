using System;
using System.Collections;
using Core.Combat;
using Core.Interfaces;
using Data;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Manages player health, damage handling, healing, and death logic.
    /// Loads data from PlayerSO and scales it based on the player's level.
    ///
    /// Phase 1:
    ///  - Every hit goes through <see cref="ReceiveHit"/>: dash i-frames, post-hit invulnerability,
    ///    frontal blocking (PlayerBlock), Hurt stagger.
    ///  - Passive regeneration after a quiet period; food heals over time and is 5x faster.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, ILoadingStatsPlayer, IDamageable, IHittable
    {
        private float _maxHealth;
        private float _currentHealth;
        private bool _isDead;

        private PlayerSO _playerSO;
        private float _lastDamageTime = -999f;
        private float _invulnerableUntil;

        // Heal-over-time from food / potions
        private float _hotRemaining;      // HP still to be restored
        private float _hotPerSecond;

        // Public getter for death state
        public bool IsDead => _isDead;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsHealingOverTime => _hotRemaining > 0f;

        /// <summary>True if the most recent ReceiveHit call actually cost HP (not dodged / fully blocked).
        /// Lets attackers apply on-hit effects such as Rusalka's slow.</summary>
        public bool LastHitLanded { get; private set; }

        // Events
        public Action OnDeath;
        public Action<float, float> OnHealthChanged;
        /// <summary>Raised when the player actually loses HP (not on blocked hits). Interrupts crafting.</summary>
        public event Action<HitInfo> OnDamaged;
        /// <summary>Raised for a successfully blocked hit (stamina spent instead of HP).</summary>
        public event Action<HitInfo> OnBlocked;

        /// <summary>Any frontal hit taken on the raised shield (fully or partly blocked). Phase 5 feedback.</summary>
        public event Action<HitInfo> OnShieldHit;

        private PlayerController _playerController;
        private Gameplay.Upgrades.EquipmentUpgrades _upgrades;
        private PlayerStateController _state;
        private PlayerBlock _block;
        private PlayerMovement _movement;
        private SpriteRenderer[] _renderers;
        private Coroutine _flashRoutine;

        private PlayerStateController State => _state != null ? _state : (_state = GetComponent<PlayerStateController>());
        private PlayerBlock Block => _block != null ? _block : (_block = GetComponent<PlayerBlock>());

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        /// <summary>
        /// Initializes health stats from PlayerSO and loads from saved values if available.
        /// </summary>
        public void LoadPlayerStats(PlayerSO playerSO, PlayerController playerController)
        {
            _playerController = playerController;
            _playerSO = playerSO;

            _maxHealth = ComputeMax(_playerController.PlayerProfile.PlayerLevelData.CurrentLevel);
            _currentHealth = _maxHealth;
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        /// <summary>Level-scaled max HP, times the shrine blessing (Veles, Phase 7).</summary>
        private float ComputeMax(int playerLevel) =>
            (_playerSO.BaseHealth + playerLevel * _playerSO.LevelMultiplayer) * Gameplay.Shrines.ShrineBlessing.MaxHealth;

        /// <summary>Level up or blessing change: new max HP, keeping the same missing amount (never hurts).</summary>
        public void RecalculateMax(int playerLevel)
        {
            if (_playerSO == null) return;
            float newMax = ComputeMax(playerLevel);
            // A higher max adds the difference; a lower one (blessing ended) only caps current HP, it never kills.
            _currentHealth = newMax >= _maxHealth
                ? Mathf.Min(_currentHealth + (newMax - _maxHealth), newMax)
                : Mathf.Clamp(_currentHealth, Mathf.Min(1f, newMax), newMax);
            _maxHealth = newMax;
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        public void LoadCurrentHealth(float currentHealth)
        {
            _currentHealth = Mathf.Clamp(currentHealth, 0f, _maxHealth);

            // Never start a session dead: a save made at the moment of death respawns with 1/2 HP.
            if (_currentHealth <= 0f)
                _currentHealth = _maxHealth * 0.5f;

            _isDead = false;
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        private void Update()
        {
            if (_isDead || _playerSO == null || _maxHealth <= 0f) return;

            // Food / potion heal over time (fast)
            if (_hotRemaining > 0f)
            {
                float amount = Mathf.Min(_hotRemaining, _hotPerSecond * Time.deltaTime);
                _hotRemaining -= amount;
                ModifyHealth(amount);
            }
            // Passive regeneration (5x slower than food), only after a quiet period
            else if (_currentHealth < _maxHealth && Time.time - _lastDamageTime >= _playerSO.PassiveRegenDelay)
            {
                ModifyHealth(_maxHealth * _playerSO.PassiveRegenPercentPerSecond * Gameplay.Shrines.ShrineBlessing.HealthRegen * Time.deltaTime);
            }
        }

        /// <summary>
        /// Adds health to the player instantly.
        /// </summary>
        public void Heal(float healAmount)
        {
            ModifyHealth(healAmount);
        }

        /// <summary>
        /// Heals a fraction of max HP over PlayerSO.FoodHealDuration seconds. Stacks with remaining healing.
        /// </summary>
        public void HealOverTimePercent(float percentOfMax)
        {
            if (_isDead || percentOfMax <= 0f) return;
            float duration = _playerSO != null ? Mathf.Max(0.1f, _playerSO.FoodHealDuration) : 5f;
            _hotRemaining += _maxHealth * percentOfMax;
            _hotPerSecond = _hotRemaining / duration;
        }

        /// <summary>
        /// IDamageable entry point (no attacker info) - treated as a frontal hit.
        /// </summary>
        public void TakeDamage(float damage, ToolType toolType)
        {
            ReceiveHit(new HitInfo { Damage = damage, ToolType = toolType });
        }

        /// <summary>
        /// Resolves a hit: i-frames -> block -> damage + hurt.
        /// </summary>
        public void ReceiveHit(HitInfo hit)
        {
            LastHitLanded = false;
            if (_isDead || hit.Damage <= 0f || Core.DevCheats.GodMode) return;

            // Invulnerability (post-hit window, dash i-frames)
            if (Time.time < _invulnerableUntil) return;
            if (_playerSO != null && _playerSO.DashIsInvulnerable && _movement != null && _movement.IsDashing) return;

            float damage = hit.Damage;

            // Shield block (frontal only)
            if (!hit.Unblockable && Block != null && Block.IsBlocking && IsFromFront(hit))
            {
                damage = Block.ResolveBlockedHit(hit, out bool fullyBlocked);
                OnShieldHit?.Invoke(hit);
                if (fullyBlocked)
                {
                    OnBlocked?.Invoke(hit);
                    ApplyHitKnockback(hit, 0.35f);
                    return;
                }
            }

            _lastDamageTime = Time.time;
            _hotRemaining = 0f; // taking damage cancels food healing

            // Phase 3: armor from the smith removes a share of the damage that gets through.
            if (_upgrades == null) _upgrades = GetComponent<Gameplay.Upgrades.EquipmentUpgrades>();
            if (_upgrades != null) damage *= 1f - _upgrades.ArmorReduction;

            hit.Damage = damage;
            LastHitLanded = damage > 0f;
            bool died = ModifyHealth(-damage);
            OnDamaged?.Invoke(hit);

            if (died) return;

            if (_playerSO != null)
            {
                _invulnerableUntil = Time.time + _playerSO.InvulnerabilityAfterHit;
                State?.EnterHurt(_playerSO.HurtDuration);
            }

            _playerController?.PlayerAnimationController?.TriggerHurt();
            ApplyHitKnockback(hit, 1f);
            Flash(new Color(1f, 0.35f, 0.35f));
        }

        private bool IsFromFront(HitInfo hit)
        {
            if (!hit.HasSource || _movement == null) return true;
            float toSource = hit.SourcePosition.x - transform.position.x;
            return Mathf.Approximately(toSource, 0f) || Mathf.Sign(toSource) == Mathf.Sign(_movement.FacingDirection);
        }

        private void ApplyHitKnockback(HitInfo hit, float scale)
        {
            if (!hit.HasSource || hit.KnockbackForce <= 0f) return;
            Vector2 dir = ((Vector2)transform.position - hit.SourcePosition).normalized;
            ApplyKnockback(new Vector2(Mathf.Sign(dir.x), 0.3f).normalized, hit.KnockbackForce * scale);
        }

        /// <summary>
        /// Adjusts health, clamps to valid range, triggers death if depleted.
        /// </summary>
        private bool ModifyHealth(float amount)
        {
            if (_isDead) return false;

            _currentHealth += amount;
            _currentHealth = Mathf.Clamp(_currentHealth, 0, _maxHealth);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

            if (_currentHealth <= 0)
            {
                _isDead = true;
                _hotRemaining = 0f;
                OnDeath?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Brings the player back after death with full health.
        /// </summary>
        public void Revive()
        {
            _isDead = false;
            _hotRemaining = 0f;
            _currentHealth = _maxHealth;
            _invulnerableUntil = Time.time + 1.5f; // short spawn protection
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        /// <summary>
        /// Applies knockback force when hit by enemies or effects.
        /// </summary>
        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (TryGetComponent<Rigidbody2D>(out var rb))
                rb.AddForce(direction * force, ForceMode2D.Impulse);
        }

        private void Flash(Color color)
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(color));
        }

        private IEnumerator FlashRoutine(Color color)
        {
            var original = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                original[i] = _renderers[i].color;
                _renderers[i].color = color * original[i];
            }

            yield return new WaitForSeconds(0.12f);

            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].color = original[i];

            _flashRoutine = null;
        }
    }
}
