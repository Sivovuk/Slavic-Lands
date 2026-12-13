using System.Collections.Generic;
using Core.Interfaces;
using Gameplay.Resources;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// ScriptableObject defining a resource node's data (e.g., trees, rocks, minerals).
    /// Contains what tools can interact with it, how much health it has, what it drops, and how much XP is rewarded.
    /// </summary>
    [CreateAssetMenu(fileName = "New Resource", menuName = "Resource Data")]
    public class ResourceSO : ScriptableObject
    {
        // --- RESOURCE DROP CONFIGURATION ---

        [SerializeField] 
        private List<ResourceData> _resourceData = new List<ResourceData>();

        // Read-only access to the list of resource drops
        public IReadOnlyList<ResourceData> ResourceData => _resourceData;
        
        // --- DUNGEON DROPS (OR SPECIAL LOOT) ---

        [SerializeField] 
        private List<DungeonData> _dungeonData = new List<DungeonData>();

        // Read-only access to dungeon-specific drops
        public IReadOnlyList<DungeonData> DungeonData => _dungeonData;
        
        // --- INTERACTION & PROGRESSION ---

        // Tool type required to interact with or harvest this resource (e.g., axe, pickaxe)
        public List<ToolType> ToolType = new List<ToolType>();

        // Total health of the resource node (how many hits it can take)
        public float Health;

        // XP granted to the player upon harvesting or destroying
        public int XPReward = 1;

        [Tooltip("Optional upper bound for a random XP reward (e.g. Eagle 2-3). 0 or lower than XPReward = fixed XPReward.")]
        public int XPRewardMax;

        // --- TREES ---

        [Header("Trees")]
        [Tooltip("Chance (0-1) that cutting this node also yields a Sapling.")]
        [Range(0f, 1f)] public float SaplingDropChance;

        // --- REGROWING NODES (rocks) ---

        [Header("Regrowth (rocks)")]
        [Tooltip("If true the node is not destroyed. It holds a stock (max = DropAmount) that refills by 1 every interval.")]
        public bool Regrows;

        [Tooltip("Seconds needed to regrow one unit of stock.")]
        public float RegrowIntervalSeconds = 60f;

        // --- RANDOM LOOT (Phase 9) ---

        [Header("Random loot (Phase 9)")]
        [Tooltip("Rolled on death on top of the fixed drops: ores, crystals, rare trophies. Each entry is rolled on its own.")]
        public List<LootEntry> LootTable = new List<LootEntry>();

        /// <summary>Rolls the loot table. Each entry is rolled independently.</summary>
        public List<ResourceData> RollLoot()
        {
            var result = new List<ResourceData>();
            if (LootTable == null) return result;

            foreach (var entry in LootTable)
            {
                if (entry == null || Random.value > entry.Chance) continue;
                int amount = Random.Range(Mathf.Max(1, entry.Min), Mathf.Max(entry.Min, entry.Max) + 1);
                if (amount > 0) result.Add(new ResourceData { ResourceType = entry.ResourceType, DropAmount = amount });
            }

            return result;
        }

        /// <summary>Rolls the XP reward, honouring the optional random range.</summary>
        public int RollXpReward()
        {
            if (XPRewardMax > XPReward)
                return Random.Range(XPReward, XPRewardMax + 1);
            return XPReward;
        }
    }

    /// <summary>A chance-based drop (Phase 9 loot).</summary>
    [System.Serializable]
    public class LootEntry
    {
        public ResourceType ResourceType;
        [Range(0f, 1f)] public float Chance = 0.25f;
        [Min(1)] public int Min = 1;
        [Min(1)] public int Max = 1;
    }

    /// <summary>
    /// Represents a specific item type and how much is dropped from the resource.
    /// </summary>
    [System.Serializable]
    public class ResourceData
    {
        public ResourceType ResourceType; // Type of resource (e.g., wood, stone)
        public int DropAmount;           // Amount given when this resource is harvested
    }
}