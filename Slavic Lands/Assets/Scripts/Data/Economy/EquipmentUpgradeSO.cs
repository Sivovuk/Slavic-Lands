using System;
using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Data.Economy
{
    /// <summary>The five things the smith can upgrade.</summary>
    public enum UpgradeSlot
    {
        WarAxeShield = 0,
        Bow = 1,
        Axe = 2,
        Pickaxe = 3,
        Armor = 4
    }

    [Serializable]
    public class ResourceCost
    {
        public ResourceType ResourceType;
        [Min(1)] public int Amount = 1;

        public ResourceCost() { }

        public ResourceCost(ResourceType type, int amount)
        {
            ResourceType = type;
            Amount = amount;
        }
    }

    [Serializable]
    public class UpgradeTier
    {
        public string Name;
        public List<ResourceCost> Costs = new List<ResourceCost>();
        [Min(0)] public int GrosCost;
    }

    /// <summary>
    /// Smith upgrades (Phase 3): weapons, tools and armor go through 3 tiers.
    ///  Tier 1: Wood + Hide | Tier 2: Hide + Iron + Coal | Tier 3: Hide + Iron + Gold + Crystal (crystals: Phase 4).
    /// The defaults below are used when no asset is assigned (CreateInstance keeps them).
    /// </summary>
    [CreateAssetMenu(fileName = "EquipmentUpgrades", menuName = "Economy/Equipment Upgrades")]
    public class EquipmentUpgradeSO : ScriptableObject
    {
        public const int MaxTier = 3;

        [Header("Effects per tier")]
        [Tooltip("War axe + shield and bow: +X damage multiplier per tier (0.25 = +25%).")]
        public float WeaponDamagePerTier = 0.25f;

        [Tooltip("Axe and pickaxe: +X harvest damage per tier.")]
        public float ToolDamagePerTier = 0.35f;

        [Tooltip("Armor: fraction of incoming damage removed per tier (0.1 = -10%).")]
        [Range(0f, 0.3f)] public float ArmorReductionPerTier = 0.10f;

        [Header("Costs (index 0 = tier 1)")]
        public List<UpgradeTier> WeaponTiers = new List<UpgradeTier>
        {
            Tier("Ojačano", 15, new ResourceCost(ResourceType.Wood, 10), new ResourceCost(ResourceType.Hide, 3)),
            Tier("Gvozdeno", 50, new ResourceCost(ResourceType.Hide, 4), new ResourceCost(ResourceType.Iron, 8), new ResourceCost(ResourceType.Coal, 6)),
            Tier("Zlatom kovano", 150, new ResourceCost(ResourceType.Hide, 6), new ResourceCost(ResourceType.Iron, 12),
                new ResourceCost(ResourceType.Gold, 6), new ResourceCost(ResourceType.Crystal, 3))
        };

        public List<UpgradeTier> ToolTiers = new List<UpgradeTier>
        {
            Tier("Ojačano", 10, new ResourceCost(ResourceType.Wood, 8), new ResourceCost(ResourceType.Hide, 2)),
            Tier("Gvozdeno", 40, new ResourceCost(ResourceType.Hide, 3), new ResourceCost(ResourceType.Iron, 6), new ResourceCost(ResourceType.Coal, 5)),
            Tier("Zlatom kovano", 120, new ResourceCost(ResourceType.Hide, 4), new ResourceCost(ResourceType.Iron, 10),
                new ResourceCost(ResourceType.Gold, 5), new ResourceCost(ResourceType.Crystal, 2))
        };

        public List<UpgradeTier> ArmorTiers = new List<UpgradeTier>
        {
            Tier("Kožni oklop", 20, new ResourceCost(ResourceType.Wood, 6), new ResourceCost(ResourceType.Hide, 8)),
            Tier("Verižnjača", 60, new ResourceCost(ResourceType.Hide, 6), new ResourceCost(ResourceType.Iron, 12), new ResourceCost(ResourceType.Coal, 8)),
            Tier("Ljuskasti oklop", 180, new ResourceCost(ResourceType.Hide, 8), new ResourceCost(ResourceType.Iron, 15),
                new ResourceCost(ResourceType.Gold, 8), new ResourceCost(ResourceType.Crystal, 4))
        };

        private static UpgradeTier Tier(string name, int gros, params ResourceCost[] costs) =>
            new UpgradeTier { Name = name, GrosCost = gros, Costs = new List<ResourceCost>(costs) };

        public List<UpgradeTier> GetTiers(UpgradeSlot slot) => slot switch
        {
            UpgradeSlot.Armor => ArmorTiers,
            UpgradeSlot.Axe or UpgradeSlot.Pickaxe => ToolTiers,
            _ => WeaponTiers
        };

        /// <summary>Cost to go from currentTier to currentTier + 1, or null at max.</summary>
        public UpgradeTier GetNextTier(UpgradeSlot slot, int currentTier)
        {
            var tiers = GetTiers(slot);
            return currentTier >= 0 && currentTier < Mathf.Min(MaxTier, tiers.Count) ? tiers[currentTier] : null;
        }

        public static string GetSlotName(UpgradeSlot slot) => slot switch
        {
            UpgradeSlot.WarAxeShield => "Ratna sekira + Štit",
            UpgradeSlot.Bow => "Luk",
            UpgradeSlot.Axe => "Sekira za drva",
            UpgradeSlot.Pickaxe => "Kramp",
            UpgradeSlot.Armor => "Oklop",
            _ => slot.ToString()
        };
    }
}
