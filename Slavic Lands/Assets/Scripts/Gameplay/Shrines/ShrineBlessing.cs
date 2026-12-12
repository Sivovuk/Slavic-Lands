using System;
using Data.Shrines;
using Gameplay.Player;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Shrines
{
    /// <summary>
    /// The player's active shrine blessing (Phase 7). Only one blessing can be active: a new sacrifice replaces it.
    /// The timer runs in game time and is kept in the player save.
    /// Other systems read the stat multipliers through the static helpers (1 = no blessing).
    /// </summary>
    public class ShrineBlessing : MonoBehaviour
    {
        private static ShrineBlessing _instance;

        private ShrineSO _active;
        private float _remaining;

        public static event Action Changed;

        public static ShrineSO Active => _instance != null ? _instance._active : null;
        public static float Remaining => _instance != null ? _instance._remaining : 0f;

        // --- Stat helpers used by combat, health, stamina and movement ---
        public static float MeleeDamage => Active != null ? Active.MeleeDamageMultiplier : 1f;
        public static float SlashCooldown => Active != null ? Active.SlashCooldownMultiplier : 1f;
        public static float MaxHealth => Active != null ? Active.MaxHealthMultiplier : 1f;
        public static float BlockStamina => Active != null ? Active.BlockStaminaMultiplier : 1f;
        public static float BowDamage => Active != null ? Active.BowDamageMultiplier : 1f;
        public static float BowCooldown => Active != null ? Active.BowCooldownMultiplier : 1f;
        public static float PiercingArrow => Active != null ? Active.PiercingArrowMultiplier : 1f;
        public static float StaminaRegen => Active != null ? Active.StaminaRegenMultiplier : 1f;
        public static float HealthRegen => Active != null ? Active.HealthRegenMultiplier : 1f;
        public static float DashCost => Active != null ? Active.DashCostMultiplier : 1f;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (_active == null) return;

            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;

            string deity = _active.DeityName;
            SetActive(null, 0f);
            ScreenMessageUI.Show($"Blagoslov boga {deity} je prošao.", 2f);
        }

        /// <summary>Starts (or replaces) the blessing of the given shrine for its full duration.</summary>
        public void Grant(ShrineSO shrine)
        {
            if (shrine == null) return;
            SetActive(shrine, shrine.DurationSeconds);
        }

        private void SetActive(ShrineSO shrine, float remaining)
        {
            _active = shrine;
            _remaining = shrine != null ? remaining : 0f;
            Changed?.Invoke();

            // Max HP depends on the blessing (Veles).
            var player = PlayerController.Instance;
            if (player != null && player.PlayerHealth != null)
                player.PlayerHealth.RecalculateMax(player.PlayerProfile.PlayerLevelData.CurrentLevel);
        }

        // --- Save ---

        public string SavedId => _active != null ? _active.Id : string.Empty;
        public float SavedRemaining => _active != null ? _remaining : 0f;

        public void LoadFromSaveData(string id, float remaining)
        {
            var shrine = ShrineSO.FindById(id);
            if (shrine == null || remaining <= 0f)
            {
                if (_active != null) SetActive(null, 0f);
                return;
            }

            SetActive(shrine, Mathf.Min(remaining, shrine.DurationSeconds));
        }
    }
}
