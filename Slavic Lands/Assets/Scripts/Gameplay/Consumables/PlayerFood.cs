using Core;
using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Consumables
{
    /// <summary>
    /// F = eat the best edible resource you carry (Phase 1: Raw Meat, ~10% HP healed over a few seconds).
    /// Edible types and heal amounts come from PlayerSO.Foods, so cooked meat / potions (Phase 3)
    /// only need a new data entry.
    /// </summary>
    public class PlayerFood : MonoBehaviour
    {
        private PlayerController _player;
        private PlayerExtraInput _input;
        private PlayerStateController _state;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _input = GetComponent<PlayerExtraInput>();
            _state = GetComponent<PlayerStateController>();
        }

        private void OnEnable()
        {
            if (_input != null) _input.OnEat += TryEat;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnEat -= TryEat;
        }

        public void TryEat()
        {
            if (_player == null || _player.PlayerSO == null || UIInputBlocker.IsBlocked) return;
            if (_state != null && _state.IsDead) return;

            var health = _player.PlayerHealth;
            if (health.CurrentHealth >= health.MaxHealth)
            {
                ScreenMessageUI.Show("Nisi gladan - HP je pun", 1.2f);
                return;
            }

            // Pick the cheapest food that fills the missing HP; if none does, the strongest one.
            // (So a potion is not wasted on a scratch while there is meat in the bag.)
            float missing = 1f - health.CurrentHealth / Mathf.Max(1f, health.MaxHealth);
            ResourceType? best = null;
            float bestHeal = 0f;
            ResourceType? strongest = null;
            float strongestHeal = 0f;
            foreach (var food in _player.PlayerSO.Foods)
            {
                if (food.HealPercent <= 0f || !_player.PlayerResources.HasResource(food.ResourceType, 1)) continue;

                if (food.HealPercent >= missing && (best == null || food.HealPercent < bestHeal))
                {
                    best = food.ResourceType;
                    bestHeal = food.HealPercent;
                }

                if (food.HealPercent > strongestHeal)
                {
                    strongest = food.ResourceType;
                    strongestHeal = food.HealPercent;
                }
            }

            if (best == null)
            {
                best = strongest;
                bestHeal = strongestHeal;
            }

            if (best == null)
            {
                ScreenMessageUI.Show("Nemaš hrane (meso od životinja, kuvano meso ili napitak)", 1.5f);
                return;
            }

            _player.TrySpendResource(best.Value, 1);
            health.HealOverTimePercent(bestHeal);
            GameAudio.AudioManager.Play(GameAudio.SoundId.Eat);
            ScreenMessageUI.Show($"Pojeo si: {ResourceNames.GetDisplayName(best.Value)} (+{bestHeal * 100f:0}% HP)", 1.2f);
        }
    }
}
