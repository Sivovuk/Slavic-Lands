using System;
using System.Collections.Generic;
using System.Text;
using Core.Interfaces;
using Data.Economy;
using Gameplay.Player;
using Gameplay.Resources;
using UnityEngine;

namespace Gameplay.Upgrades
{
    /// <summary>
    /// The player's equipment tiers (0 = basic, 1..3 = upgraded by the smith).
    /// Weapons/tools deal more damage, armor removes a share of incoming damage. Saved in the player save.
    /// </summary>
    public class EquipmentUpgrades : MonoBehaviour
    {
        [SerializeField] private EquipmentUpgradeSO _config;

        private readonly int[] _tiers = new int[Enum.GetValues(typeof(UpgradeSlot)).Length];
        private PlayerController _player;

        public EquipmentUpgradeSO Config
        {
            get
            {
                if (_config == null) _config = ScriptableObject.CreateInstance<EquipmentUpgradeSO>();
                return _config;
            }
            set => _config = value;
        }

        public event Action<UpgradeSlot, int> OnUpgraded;

        private void Awake() => _player = GetComponent<PlayerController>();

        public int GetTier(UpgradeSlot slot) => _tiers[(int)slot];

        public static UpgradeSlot? GetSlotFor(ToolType tool) => tool.GetBaseTool() switch
        {
            ToolType.BattleAxe => UpgradeSlot.WarAxeShield,
            ToolType.Bow => UpgradeSlot.Bow,
            ToolType.Axe => UpgradeSlot.Axe,
            ToolType.Pickaxe => UpgradeSlot.Pickaxe,
            _ => null
        };

        /// <summary>Damage multiplier of the weapon/tool used for this attack.</summary>
        public float GetDamageMultiplier(ToolType tool)
        {
            var slot = GetSlotFor(tool);
            if (slot == null) return 1f;
            bool isTool = slot == UpgradeSlot.Axe || slot == UpgradeSlot.Pickaxe;
            float perTier = isTool ? Config.ToolDamagePerTier : Config.WeaponDamagePerTier;
            return 1f + perTier * GetTier(slot.Value);
        }

        /// <summary>Share of incoming damage removed by the armor (0..0.9).</summary>
        public float ArmorReduction => Mathf.Clamp(Config.ArmorReductionPerTier * GetTier(UpgradeSlot.Armor), 0f, 0.9f);

        public bool CanUpgrade(UpgradeSlot slot, out string missing)
        {
            missing = string.Empty;
            var next = Config.GetNextTier(slot, GetTier(slot));
            if (next == null)
            {
                missing = "Maksimalni nivo";
                return false;
            }

            if (_player == null || _player.PlayerResources == null)
            {
                missing = "Igrač nije spreman";
                return false;
            }

            var sb = new StringBuilder();
            var resources = _player.PlayerResources;
            if (resources.GetGros() < next.GrosCost)
                sb.Append($"Groš {resources.GetGros()}/{next.GrosCost}  ");
            foreach (var cost in next.Costs)
            {
                int owned = resources.GetResource(cost.ResourceType);
                if (owned < cost.Amount)
                    sb.Append($"{ResourceNames.GetDisplayName(cost.ResourceType)} {owned}/{cost.Amount}  ");
            }

            missing = sb.ToString().Trim();
            return missing.Length == 0;
        }

        public bool TryUpgrade(UpgradeSlot slot, out string message)
        {
            if (!CanUpgrade(slot, out var missing))
            {
                message = missing == "Maksimalni nivo" ? "Već je na najvišem nivou." : $"Nedostaje: {missing}";
                return false;
            }

            var next = Config.GetNextTier(slot, GetTier(slot));
            if (next.GrosCost > 0) _player.TrySpendGros(next.GrosCost);
            foreach (var cost in next.Costs)
                _player.TrySpendResource(cost.ResourceType, cost.Amount);

            _tiers[(int)slot]++;
            _player.SavePlayer();

            message = $"{EquipmentUpgradeSO.GetSlotName(slot)}: {next.Name} (nivo {GetTier(slot)})!";
            OnUpgraded?.Invoke(slot, GetTier(slot));
            return true;
        }

        // --- SAVE ---

        public List<int> ToSaveData() => new List<int>(_tiers);

        public void LoadFromSaveData(List<int> tiers)
        {
            for (int i = 0; i < _tiers.Length; i++)
                _tiers[i] = tiers != null && i < tiers.Count ? Mathf.Clamp(tiers[i], 0, EquipmentUpgradeSO.MaxTier) : 0;
        }
    }
}
