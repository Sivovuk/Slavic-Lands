using System;
using Core.Interfaces;
using Data;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// The player's stamina ("energy") pool.
    /// Spent by running (per second), dashing and blocking hits. Regenerates after a short delay.
    /// When it hits 0 the player is "exhausted": running is disabled until a fraction has regenerated.
    /// </summary>
    public class PlayerEnergy : MonoBehaviour, ILoadingStatsPlayer
    {
        private float _maxEnergy;
        private float _currentEnergy;

        private float _runCostPerSecond = 4f;
        private float _regenPerSecond = 3f;
        private float _regenDelay = 0.6f;
        private float _exhaustedRecoverFraction = 0.2f;

        private bool _isRunning;
        private bool _isExhausted;
        private bool _regenBlocked;
        private float _lastSpendTime = -999f;

        private PlayerController _playerController;

        // Getter to expose current energy value
        public float GetCurrentEnergy() => _currentEnergy;
        public float MaxEnergy => _maxEnergy;
        public bool IsExhausted => _isExhausted;

        // Event to notify UI or systems when energy changes
        public Action<float, float> OnEnergyChanged;

        /// <summary>
        /// Loads player energy data using PlayerSO and scales it with level.
        /// Initializes energy to its level-scaled maximum. Save data is applied by PlayerController.
        /// </summary>
        public void LoadPlayerStats(PlayerSO playerSO, PlayerController playerController)
        {
            _playerController = playerController;
            _maxEnergy = playerSO.BaseEnergy + (_playerController.PlayerProfile.PlayerLevelData.CurrentLevel * playerSO.LevelMultiplayer);

            _playerSO = playerSO;
            _runCostPerSecond = playerSO.RunStaminaPerSecond;
            _regenPerSecond = playerSO.StaminaRegenPerSecond;
            _regenDelay = playerSO.StaminaRegenDelay;
            _exhaustedRecoverFraction = playerSO.ExhaustedRecoverFraction;

            _currentEnergy = _maxEnergy;
            OnEnergyChanged?.Invoke(_currentEnergy, _maxEnergy);
        }

        private PlayerSO _playerSO;

        /// <summary>Level up: raise max stamina.</summary>
        public void RecalculateMax(int playerLevel)
        {
            if (_playerSO == null) return;
            float newMax = _playerSO.BaseEnergy + playerLevel * _playerSO.LevelMultiplayer;
            _currentEnergy = Mathf.Clamp(_currentEnergy + (newMax - _maxEnergy), 0f, newMax);
            _maxEnergy = newMax;
            OnEnergyChanged?.Invoke(_currentEnergy, _maxEnergy);
        }

        public void LoadCurrentEnergy(float currentEnergy)
        {
            _currentEnergy = Mathf.Clamp(currentEnergy, 0f, _maxEnergy);
            OnEnergyChanged?.Invoke(_currentEnergy, _maxEnergy);
        }

        private void Update()
        {
            if (_maxEnergy <= 0f) return;

            if (_isRunning && !_isExhausted)
            {
                Spend(_runCostPerSecond * Time.deltaTime);
                return;
            }

            if (_regenBlocked || _currentEnergy >= _maxEnergy) return;
            if (Time.time - _lastSpendTime < _regenDelay) return;

            ModifyEnergy(_regenPerSecond * Gameplay.Shrines.ShrineBlessing.StaminaRegen * Time.deltaTime);

            if (_isExhausted && _currentEnergy >= _maxEnergy * _exhaustedRecoverFraction)
                _isExhausted = false;
        }

        /// <summary>Reported every physics frame by PlayerMovement: true only while actually running.</summary>
        public void SetRunning(bool isRunning) => _isRunning = isRunning;

        /// <summary>Holding a raised shield pauses regeneration (Dark Souls style).</summary>
        public void SetRegenBlocked(bool blocked) => _regenBlocked = blocked;

        /// <summary>Spends the amount only if enough stamina is available.</summary>
        public bool TryConsume(float amount)
        {
            if (amount <= 0f || Core.DevCheats.InfiniteStamina) return true;
            if (_currentEnergy < amount) return false;
            Spend(amount);
            return true;
        }

        /// <summary>Spends up to the amount and returns how much was actually spent.</summary>
        public float ConsumeUpTo(float amount)
        {
            if (Core.DevCheats.InfiniteStamina) return amount;
            float spent = Mathf.Min(amount, _currentEnergy);
            Spend(spent);
            return spent;
        }

        /// <summary>
        /// Immediately reduces energy (e.g., for abilities or dashing).
        /// </summary>
        public void UseEnergy(float amount) => Spend(amount);

        public void RefillToMax()
        {
            _isExhausted = false;
            ModifyEnergy(_maxEnergy);
        }

        private void Spend(float amount)
        {
            if (amount <= 0f || Core.DevCheats.InfiniteStamina) return;
            _lastSpendTime = Time.time;
            ModifyEnergy(-amount);
            if (_currentEnergy <= 0.001f)
                _isExhausted = true;
        }

        /// <summary>
        /// Adds or subtracts energy, clamped between 0 and max.
        /// </summary>
        private void ModifyEnergy(float amount)
        {
            _currentEnergy = Mathf.Clamp(_currentEnergy + amount, 0f, _maxEnergy);
            OnEnergyChanged?.Invoke(_currentEnergy, _maxEnergy);
        }

        /// <summary>
        /// Kept for compatibility: returns whether a sprint may start.
        /// </summary>
        public bool Sprint(bool isSprinting) => !isSprinting || CanSprint();

        /// <summary>
        /// Returns whether the player is allowed to sprint.
        /// </summary>
        public bool CanSprint() => _currentEnergy > 0f && !_isExhausted;
    }
}
