using Core.Combat;
using Core.Interfaces;
using Data;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Shield block on RMB (only with the war axe + shield loadout).
    /// A frontal hit while blocking costs stamina instead of HP. If stamina runs out during a block
    /// the guard breaks: the player is stunned and the unabsorbed part of the damage goes through.
    /// </summary>
    public class PlayerBlock : MonoBehaviour, ILoadingStatsPlayer
    {
        private PlayerInputSystem _input;
        private PlayerCombat _combat;
        private PlayerEnergy _energy;
        private PlayerMovement _movement;
        private PlayerStateController _state;
        private PlayerAnimationController _animation;
        private PlayerSO _playerSO;

        private bool _blockHeld;
        private bool _wasBlocking;
        private SpriteRenderer[] _shieldRenderers;
        private Color[] _shieldColors;

        public bool IsBlocking { get; private set; }

        /// <summary>Stamina ran out while blocking (Phase 5 feedback).</summary>
        public event System.Action OnGuardBroken;

        private void Awake()
        {
            _input = GetComponent<PlayerInputSystem>();
            _combat = GetComponent<PlayerCombat>();
            _energy = GetComponent<PlayerEnergy>();
            _movement = GetComponent<PlayerMovement>();
            _state = GetComponent<PlayerStateController>();
            _animation = GetComponent<PlayerAnimationController>();
        }

        private void OnEnable()
        {
            if (_input != null) _input.OnRmbClick += HandleBlockInput;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnRmbClick -= HandleBlockInput;
            SetBlocking(false);
        }

        public void LoadPlayerStats(PlayerSO playerSO, PlayerController playerController)
        {
            _playerSO = playerSO;
        }

        private void HandleBlockInput(bool held) => _blockHeld = held;

        private void Update()
        {
            if (_state == null) _state = GetComponent<PlayerStateController>();

            bool canBlock = _blockHeld
                            && _combat != null && _combat.EquippedTool == ToolType.BattleAxe
                            && (_state == null || _state.CanAct)
                            && (_movement == null || (!_movement.IsDashing && !_movement.IsActionLocked))
                            && !Core.UIInputBlocker.IsBlocked;

            SetBlocking(canBlock);
        }

        private void SetBlocking(bool blocking)
        {
            IsBlocking = blocking;
            if (blocking == _wasBlocking) return;
            _wasBlocking = blocking;

            _energy?.SetRegenBlocked(blocking);
            _animation?.SetBlocking(blocking);
            TintShield(blocking);
        }

        /// <summary>
        /// Called by PlayerHealth for a frontal hit while blocking. Returns the damage that still goes through.
        /// </summary>
        public float ResolveBlockedHit(HitInfo hit, out bool fullyBlocked)
        {
            float reduction = _playerSO != null ? _playerSO.BlockDamageReduction : 1f;
            float staminaPerDamage = _playerSO != null ? _playerSO.BlockStaminaPerDamage : 1.5f;
            float cost = hit.Damage * reduction * staminaPerDamage * Gameplay.Shrines.ShrineBlessing.BlockStamina;

            if (_energy == null || _energy.TryConsume(cost))
            {
                fullyBlocked = reduction >= 0.999f;
                return hit.Damage * (1f - reduction);
            }

            // Not enough stamina: the shield absorbs what it can, then the guard breaks.
            float spent = _energy.ConsumeUpTo(cost);
            float absorbed = cost > 0f ? spent / cost : 0f;
            BreakGuard();

            fullyBlocked = false;
            return hit.Damage * (1f - reduction * absorbed);
        }

        private void BreakGuard()
        {
            float stun = _playerSO != null ? _playerSO.GuardBreakStunDuration : 1.2f;
            _state?.EnterStun(stun);
            SetBlocking(false);
            ScreenMessageUI.Show("Gard je probijen!", 1.2f);
            OnGuardBroken?.Invoke();
        }

        private void TintShield(bool raised)
        {
            if (_combat == null || _combat.ShieldObject == null) return;

            if (_shieldRenderers == null)
            {
                _shieldRenderers = _combat.ShieldObject.GetComponentsInChildren<SpriteRenderer>(true);
                _shieldColors = new Color[_shieldRenderers.Length];
                for (int i = 0; i < _shieldRenderers.Length; i++)
                    _shieldColors[i] = _shieldRenderers[i].color;
            }

            for (int i = 0; i < _shieldRenderers.Length; i++)
            {
                if (_shieldRenderers[i] == null) continue;
                _shieldRenderers[i].color = raised ? _shieldColors[i] * new Color(0.75f, 0.9f, 1.3f, 1f) : _shieldColors[i];
            }
        }
    }
}
