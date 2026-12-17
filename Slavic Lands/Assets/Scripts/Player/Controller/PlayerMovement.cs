using System;
using System.Collections;
using Core.Interfaces;
using Data;
using TMPro;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Manages all player movement behaviors including walking, sprinting, jumping, and dashing.
    /// It loads movement-related stats from PlayerSO and integrates with PlayerInputSystem.
    /// </summary>
    public class PlayerMovement : MonoBehaviour, ILoadingStatsPlayer
    {
        // --- Movement ---
        private float _activeSpeed;
        private float _walkSpeed;
        private float _runSpeed;
        private bool _goingRight;

        // --- Jumping ---
        private float _jumpForce;
        [SerializeField] private float _jumpRaycastDistance;

        // --- Dashing ---
        private float _dashingCost;
        private float _dashingPower;
        private float _dashingTime;
        private float _dashCooldown;
        private bool _canDash = true;
        private bool _isDashing;

        // --- State ---
        private bool _isMoving;
        private bool _isGrounded;
        private bool _sprintHeld;
        private float _blockSpeedMultiplier = 0.4f;

        public event Action<bool> OnActionLockChanged;
        public event Action OnDashStarted;
        public bool IsActionLocked { get; private set; }

        // --- Public state (read by PlayerStateController / combat) ---
        public bool IsDashing => _isDashing;
        public bool IsGrounded => _isGrounded;
        public bool IsRunning { get; private set; }
        public bool IsWalking { get; private set; }
        /// <summary>+1 facing right, -1 facing left.</summary>
        public float FacingDirection => _goingRight ? 1f : -1f;

        private PlayerStateController _state;
        private PlayerBlock _block;
        private PlayerStateController State => _state != null ? _state : (_state = GetComponent<PlayerStateController>());
        private PlayerBlock Block => _block != null ? _block : (_block = GetComponent<PlayerBlock>());
        private bool CanMoveNow => State == null || State.CanMove;

        // --- References ---
        [SerializeField] private TrailRenderer _trailRenderer;
        [SerializeField] private Transform _jumpRaycast;
        [SerializeField] private Transform _playerSetup;
        [SerializeField] private LayerMask _groundLayer;
        [SerializeField] private TMP_Text _velocityText;

        private PlayerController _playerController;
        private PlayerInputSystem _playerInputSystem;
        private PlayerEnergy _playerEnergy;
        private Rigidbody2D _rigidbody2D;
        private BoxCollider2D _boxCollider2D;
        private SpriteRenderer _spriteRenderer;
        private PlayerAnimationController _animationController;

        private void Awake()
        {
            _playerInputSystem = GetComponent<PlayerInputSystem>();
            _rigidbody2D = GetComponent<Rigidbody2D>();
            
            // Force interpolation to ensure the player's sprite moves smoothly between physics frames.
            // This is the #1 cause of "player shakes but camera is smooth" in Unity 2D.
            _rigidbody2D.interpolation = RigidbodyInterpolation2D.Interpolate;
            
            _boxCollider2D = GetComponent<BoxCollider2D>();
            _animationController = GetComponent<PlayerAnimationController>();
            _playerEnergy = GetComponent<PlayerEnergy>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            _playerInputSystem.OnSprintClick += Sprint;
            _playerInputSystem.OnJumpClick += Jump;
            _playerInputSystem.OnDashClicked += Dash;
        }

        private void OnDisable()
        {
            _playerInputSystem.OnSprintClick -= Sprint;
            _playerInputSystem.OnJumpClick -= Jump;
            _playerInputSystem.OnDashClicked -= Dash;
        }

        private void Update()
        {
            CheckIfGrounded();

            // Debug velocity display
            if (_velocityText != null)
                _velocityText.text = $"Velocity : {_rigidbody2D.linearVelocity.x:F2}";
        }

        private void FixedUpdate()
        {
            if (_isMoving && !_isDashing && CanMoveNow)
            {
                Move();
            }
            else
            {
                IsRunning = false;
                IsWalking = false;
                _playerEnergy?.SetRunning(false);
            }

            UpdateMovementAnimation();
        }

        /// <summary>
        /// Handles standard left/right movement based on input.
        /// </summary>
        private void Move()
        {
            var direction = _playerInputSystem.MovementValue.x;
            bool hasInput = Mathf.Abs(direction) > 0.01f;
            bool isBlocking = Block != null && Block.IsBlocking;

            // Run only while Shift is held, the player is moving, stamina allows it and the shield is down.
            IsRunning = hasInput && _sprintHeld && !isBlocking && _playerEnergy != null && _playerEnergy.CanSprint();
            IsWalking = hasInput && !IsRunning;
            _playerEnergy?.SetRunning(IsRunning);

            _activeSpeed = IsRunning ? _runSpeed : _walkSpeed;
            if (isBlocking) _activeSpeed *= _blockSpeedMultiplier;
            if (Time.time < _slowUntil) _activeSpeed *= _slowMultiplier;
            if (Core.DevCheats.FastMovement) _activeSpeed *= Core.DevCheats.FastMovementMultiplier;

            // Move using Rigidbody physics instead of manual Transform translation
            _rigidbody2D.linearVelocity = new Vector2(direction * _activeSpeed, _rigidbody2D.linearVelocity.y);
            
            if (direction != 0f)
            {
                SetDirection(direction);
            }
        }

        /// <summary>
        /// Toggles between walk and sprint depending on stamina availability and player input.
        /// </summary>
        private void Sprint(bool isSprinting)
        {
            // Actual run/walk speed is resolved every physics frame in Move().
            _sprintHeld = isSprinting;
        }

        /// <summary>
        /// Allows the player to jump when grounded.
        /// </summary>
        private void Jump()
        {
            if (_isGrounded && CanMoveNow && !IsActionLocked)
                _rigidbody2D.AddForce(Vector2.up * _jumpForce, ForceMode2D.Impulse);
        }

        /// <summary>
        /// Checks if the player is grounded using a raycast.
        /// </summary>
        private void CheckIfGrounded()
        {
            _isGrounded = Physics2D.Raycast(_jumpRaycast.position, Vector3.down, _jumpRaycastDistance, _groundLayer);
        }

        /// <summary>
        /// Updates player sprite orientation based on direction.
        /// </summary>
        public void SetDirection(float direction)
        {
            if (direction > 0)
            {
                _goingRight = true;
                _playerSetup.rotation = Quaternion.Euler(0f, 0f, 0f);
                _spriteRenderer.flipX = false;
            }
            else if (direction < 0)
            {
                _goingRight = false;
                _playerSetup.rotation = Quaternion.Euler(0f, 180f, 0f);
                _spriteRenderer.flipX = true;
            }
        }

        /// <summary>
        /// Loads all player movement stats from PlayerSO.
        /// </summary>
        public void LoadPlayerStats(PlayerSO playerSO, PlayerController playerController)
        {
            _playerController = playerController;

            _walkSpeed = playerSO.WalkSpeed;
            _runSpeed = playerSO.RunSpeed;
            _jumpForce = playerSO.JumpForce;

            _dashingCost = playerSO.DashCost;
            _dashingPower = playerSO.DashingPower;
            _dashingTime = playerSO.DashingTime;
            _dashCooldown = playerSO.DashCooldown;
            _blockSpeedMultiplier = playerSO.BlockMoveSpeedMultiplier;

            _activeSpeed = _walkSpeed;
            _isMoving = true;
        }

        /// <summary>
        /// Initiates a dash if enough energy is available.
        /// </summary>
        public void Dash()
        {
            if (_isDashing || !_canDash) return;
            if (State != null && !State.CanAct) return;

            if (!_playerEnergy.TryConsume(_dashingCost * Gameplay.Shrines.ShrineBlessing.DashCost))
            {
                UI.Runtime.ScreenMessageUI.Show("Nemaš dovoljno izdržljivosti", 1f);
                return;
            }

            // Dash lowers the shield and interrupts arrow crafting (listeners of OnDashStarted).
            OnDashStarted?.Invoke();
            StartCoroutine(DashRoutine());
        }

        /// <summary>
        /// Executes dash behavior with cooldown and visual effects.
        /// </summary>
        private IEnumerator DashRoutine()
        {
            _canDash = false;
            _isDashing = true;

            float originalGravity = _rigidbody2D.gravityScale;
            _rigidbody2D.gravityScale = 0f;

            // Dash in the held direction if there is input, otherwise the facing direction.
            float input = _playerInputSystem.MovementValue.x;
            if (Mathf.Abs(input) > 0.01f) SetDirection(input);
            float direction = _goingRight ? 1f : -1f;
            _rigidbody2D.linearVelocity = new Vector2(direction * _dashingPower, _rigidbody2D.linearVelocity.y);

            _trailRenderer.emitting = true;

            yield return new WaitForSeconds(_dashingTime);

            _trailRenderer.emitting = false;
            _rigidbody2D.linearVelocity = new Vector2(0f, _rigidbody2D.linearVelocity.y);
            _rigidbody2D.gravityScale = originalGravity;
            _isDashing = false;

            yield return new WaitForSeconds(_dashCooldown);
            _canDash = true;
        }

        /// <summary>
        /// Draws the jump raycast line for debugging in the editor.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(_jumpRaycast.position, _jumpRaycast.position + Vector3.down * _jumpRaycastDistance);
        }

        /// <summary>
        /// Updates the movement blend tree parameter via PlayerAnimationController.
        /// </summary>
        private void UpdateMovementAnimation()
        {
            float inputMagnitude = Mathf.Abs(_playerInputSystem.MovementValue.x);

            if (inputMagnitude < 0.01f || _isDashing || !_isMoving || !CanMoveNow)
            {
                _animationController.UpdateMovement(0f);
            }
            else
            {
                float blend = IsRunning ? 1f : 0.5f;
                _animationController.UpdateMovement(blend);
            }
        }

        /// <summary>
        /// Locks or unlocks player movement. Used by StateMachineBehaviours during actions.
        /// </summary>
        private float _slowMultiplier = 1f;
        private float _slowUntil;

        /// <summary>True while a movement slow (e.g. Rusalka's water bolt) is active.</summary>
        public bool IsSlowed => Time.time < _slowUntil;

        /// <summary>
        /// Slows walking/running to multiplier (0-1) for duration seconds.
        /// A new slow refreshes the duration and keeps the stronger multiplier.
        /// </summary>
        public void ApplySlow(float multiplier, float duration)
        {
            if (duration <= 0f) return;
            multiplier = Mathf.Clamp01(multiplier);
            _slowMultiplier = IsSlowed ? Mathf.Min(_slowMultiplier, multiplier) : multiplier;
            _slowUntil = Mathf.Max(_slowUntil, Time.time + duration);
        }

        public void SetMovementLock(bool isLocked)
        {
            _isMoving = !isLocked;
            IsActionLocked = isLocked;
            OnActionLockChanged?.Invoke(isLocked);
            
            // If we just got locked, ensure we stop sliding
            if (isLocked)
            {
                _animationController.UpdateMovement(0f);
                _rigidbody2D.linearVelocity = new Vector2(0f, _rigidbody2D.linearVelocity.y);
            }
        }
    }
}
