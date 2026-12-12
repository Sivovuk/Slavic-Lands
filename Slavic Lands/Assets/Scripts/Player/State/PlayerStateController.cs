using System;
using UnityEngine;

namespace Gameplay.Player
{
    public enum PlayerState
    {
        Idle,
        Walk,
        Run,
        Dash,
        Block,
        Attack,
        Hurt,
        Stunned,   // guard break
        Death
    }

    /// <summary>
    /// Single source of truth for "what is the player doing right now".
    /// Other components report into it (movement, block, combat, health) and query
    /// <see cref="CanAct"/> / <see cref="CanMove"/> before doing anything.
    ///
    /// Priority: Death > Stunned > Hurt > Dash > Attack > Block > Run > Walk > Idle.
    /// Timed states (Hurt, Stunned) are owned here; continuous states are polled every frame.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerStateController : MonoBehaviour
    {
        public PlayerState Current { get; private set; } = PlayerState.Idle;
        public event Action<PlayerState, PlayerState> OnStateChanged; // previous, current

        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerBlock _block;

        private float _hurtUntil;
        private float _stunnedUntil;

        public bool IsDead => _health != null && _health.IsDead;
        public bool IsHurt => Time.time < _hurtUntil;
        public bool IsStunned => Time.time < _stunnedUntil;

        /// <summary>Can attack, use abilities, block, dash, craft.</summary>
        public bool CanAct => !IsDead && !IsHurt && !IsStunned;

        /// <summary>Can walk/run (still allowed while blocking, slower).</summary>
        public bool CanMove => !IsDead && !IsStunned && !IsHurt;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _block = GetComponent<PlayerBlock>();
        }

        public void EnterHurt(float duration)
        {
            _hurtUntil = Mathf.Max(_hurtUntil, Time.time + duration);
            Evaluate();
        }

        public void EnterStun(float duration)
        {
            _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + duration);
            Evaluate();
        }

        /// <summary>Clears timed states (used on respawn).</summary>
        public void ResetStates()
        {
            _hurtUntil = 0f;
            _stunnedUntil = 0f;
            Evaluate();
        }

        private void Update() => Evaluate();

        private void Evaluate()
        {
            if (_block == null) _block = GetComponent<PlayerBlock>();

            PlayerState next;
            if (IsDead) next = PlayerState.Death;
            else if (IsStunned) next = PlayerState.Stunned;
            else if (IsHurt) next = PlayerState.Hurt;
            else if (_movement != null && _movement.IsDashing) next = PlayerState.Dash;
            else if (_movement != null && _movement.IsActionLocked) next = PlayerState.Attack;
            else if (_block != null && _block.IsBlocking) next = PlayerState.Block;
            else if (_movement != null && _movement.IsRunning) next = PlayerState.Run;
            else if (_movement != null && _movement.IsWalking) next = PlayerState.Walk;
            else next = PlayerState.Idle;

            if (next == Current) return;

            var previous = Current;
            Current = next;
            OnStateChanged?.Invoke(previous, next);
        }
    }
}
