using System;
using System.Collections.Generic;
using System.Text;
using Core;
using Data.Crafting;
using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Crafting
{
    /// <summary>
    /// Quick arrow crafting on C.
    ///  - Missing resources -> message in the middle of the screen, nothing happens.
    ///  - Otherwise the arrow icon fills up over CraftDuration; resources are spent when it completes.
    ///  - Taking damage or dashing interrupts crafting (nothing is spent).
    /// </summary>
    public class ArrowCrafter : MonoBehaviour
    {
        [SerializeField] private ArrowRecipeSO _recipe;

        private PlayerController _player;
        private PlayerExtraInput _input;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerStateController _state;

        private float _progress;

        public bool IsCrafting { get; private set; }
        /// <summary>0..1 while crafting, 0 otherwise.</summary>
        public float Progress => IsCrafting ? _progress : 0f;

        public event Action<bool> OnCraftingStateChanged;   // true = started, false = finished/cancelled

        public ArrowRecipeSO Recipe
        {
            get
            {
                if (_recipe == null) _recipe = ScriptableObject.CreateInstance<ArrowRecipeSO>(); // defaults
                return _recipe;
            }
            set => _recipe = value;
        }

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _input = GetComponent<PlayerExtraInput>();
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _state = GetComponent<PlayerStateController>();
        }

        private void OnEnable()
        {
            if (_input != null) _input.OnCraftArrows += TryStartCrafting;
            if (_health != null) _health.OnDamaged += HandleDamaged;
            if (_movement != null) _movement.OnDashStarted += HandleDash;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnCraftArrows -= TryStartCrafting;
            if (_health != null) _health.OnDamaged -= HandleDamaged;
            if (_movement != null) _movement.OnDashStarted -= HandleDash;
        }

        private void HandleDamaged(Core.Combat.HitInfo _) => Cancel("Izrada strela prekinuta!");
        private void HandleDash() => Cancel("Izrada strela prekinuta!");

        public void TryStartCrafting()
        {
            if (IsCrafting || _player == null || _player.PlayerResources == null) return;
            if (UIInputBlocker.IsBlocked) return;
            if (_state != null && !_state.CanAct) return;

            if (!TryResolveCost(out _, out string missing))
            {
                ScreenMessageUI.Show($"Nedostaje: {missing}", 2f);
                return;
            }

            IsCrafting = true;
            _progress = 0f;
            OnCraftingStateChanged?.Invoke(true);
        }

        private void Update()
        {
            if (!IsCrafting) return;

            if (_state != null && _state.IsDead)
            {
                Cancel(null);
                return;
            }

            _progress += Time.deltaTime / Mathf.Max(0.1f, Recipe.CraftDuration);
            if (_progress >= 1f)
                Complete();
        }

        private void Complete()
        {
            IsCrafting = false;
            _progress = 0f;

            // Resources might have changed during the craft (death, shop...) - re-check.
            if (!TryResolveCost(out var cost, out string missing))
            {
                ScreenMessageUI.Show($"Nedostaje: {missing}", 2f);
                OnCraftingStateChanged?.Invoke(false);
                return;
            }

            foreach (var c in cost)
                _player.PlayerResources.TrySpendResource(c.ResourceType, c.Amount);

            _player.AddResource(Recipe.ArrowsPerCraft, ResourceType.Arrows); // also saves
            ScreenMessageUI.Show($"+{Recipe.ArrowsPerCraft} strela", 1.2f);
            OnCraftingStateChanged?.Invoke(false);
        }

        public void Cancel(string message)
        {
            if (!IsCrafting) return;
            IsCrafting = false;
            _progress = 0f;
            if (!string.IsNullOrEmpty(message)) ScreenMessageUI.Show(message, 1.2f);
            OnCraftingStateChanged?.Invoke(false);
        }

        /// <summary>
        /// Builds the full cost (base + first affordable arrowhead). Returns false with a readable list of what is missing.
        /// </summary>
        private bool TryResolveCost(out List<ResourceCost> cost, out string missing)
        {
            var resources = _player.PlayerResources;
            cost = new List<ResourceCost>();
            var missingText = new StringBuilder();

            foreach (var c in Recipe.BaseCost)
            {
                cost.Add(c);
                int have = resources.GetResource(c.ResourceType);
                if (have < c.Amount)
                    Append(missingText, $"{ResourceNames.GetDisplayName(c.ResourceType)} {have}/{c.Amount}");
            }

            ResourceCost tip = null;
            foreach (var option in Recipe.TipOptions)
            {
                if (resources.HasResource(option.ResourceType, option.Amount))
                {
                    tip = option;
                    break;
                }
            }

            if (tip != null)
            {
                cost.Add(tip);
            }
            else if (Recipe.TipOptions.Count > 0)
            {
                var names = new List<string>();
                foreach (var option in Recipe.TipOptions)
                    names.Add($"{ResourceNames.GetDisplayName(option.ResourceType)} {resources.GetResource(option.ResourceType)}/{option.Amount}");
                Append(missingText, string.Join(" ili ", names));
            }

            missing = missingText.ToString();
            return missingText.Length == 0;
        }

        private static void Append(StringBuilder sb, string text)
        {
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(text);
        }
    }
}
