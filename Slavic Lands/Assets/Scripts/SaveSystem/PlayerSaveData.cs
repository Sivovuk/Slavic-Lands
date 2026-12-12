using System;
using System.Collections.Generic;
using Core.Interfaces;
using Gameplay.Resources;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Root save data structure for persisting the player's overall progression.
    /// Stores player level, XP progression, skill data, and ability data.
    /// </summary>
    [Serializable]
    public class PlayerProfileSaveData
    {
        // v3: corpse run data, v4: dungeon progress, v5: smith upgrades + quests, v6: blessing, bestiary, current dungeon level
        public int SchemaVersion = 6;

        // --- PLAYER LEVEL STATE ---

        public int PlayerLevel;           // Current overall player level
        public int PlayerXp;              // Current XP accumulated in this level
        public int PlayerXpToNext;        // Required XP for next level
        public int LevelPointsAvailable;  // Points available to allocate into skills/abilities
        public int MaxLevel;              // Maximum cap for player level
        public float CurrentHealth;
        public float CurrentEnergy;
        public string SceneName;
        public float PositionX;
        public float PositionY;

        // --- DETAILED PROGRESSION ---

        public List<SkillXpSaveData> Skills = new();     // List of all tool-based skill progressions
        public List<AbilitySaveData> Abilities = new();  // List of all learned/leveled abilities
        public List<ResourceSaveData> Resources = new();
        public List<InventoryItemSaveData> InventoryItems = new();

        // --- DEATH PENALTY (Corpse Run) ---

        public CorpseSaveData Corpse = new();     // Resources dropped on the last death (only one corpse at a time)

        // --- DUNGEON ---

        public int DungeonUnlockedLevel = 1;      // Deepest dungeon level the player may fast-travel to (1-based)
        public int DungeonCurrentLevel;           // Level the player was saved in (0 = surface), Phase 8

        // --- VILLAGE (Phase 3) ---

        public List<int> EquipmentTiers = new();  // Smith upgrade tier per UpgradeSlot (0 = basic)
        public QuestSaveData Quests = new();

        // --- SHRINES AND BESTIARY (Phase 7) ---

        public string BlessingId = string.Empty;  // Active shrine blessing (ShrineSO.Id), empty = none
        public float BlessingRemaining;           // Seconds left on the blessing
        public List<BestiarySaveData> Bestiary = new();
    }

    /// <summary>Bestiary entry: how many of this kind the player has killed (unlocks lore and tips).</summary>
    [Serializable]
    public class BestiarySaveData
    {
        public string Kind;               // EntityBase.KindName (EntitySO asset name)
        public int Kills;
    }

    /// <summary>
    /// Village elder quest chain progress.
    /// </summary>
    [Serializable]
    public class QuestSaveData
    {
        public int CurrentIndex;          // Index of the current quest in the chain (== count when all done)
        public bool Active;               // Accepted and not yet turned in
        public int Progress;              // Kill counter for kill quests
    }

    /// <summary>
    /// Resources the player dropped on death. Picking them up clears this; dying again before that deletes them.
    /// </summary>
    [Serializable]
    public class CorpseSaveData
    {
        public bool HasCorpse;
        public string SceneName;
        public float PositionX;
        public float PositionY;
        public List<ResourceSaveData> Resources = new();
    }

    /// <summary>
    /// Save data for an inventory item (weapons, armor, ingots, etc.).
    /// </summary>
    [Serializable]
    public class InventoryItemSaveData
    {
        public string ItemId;
        public int Amount;
    }

    /// <summary>
    /// Save data for a single skill progression tied to a specific tool type.
    /// </summary>
    [Serializable]
    public class SkillXpSaveData
    {
        public ToolType ToolType;   // The tool/skill this data belongs to (Axe, Pickaxe, etc.)
        public int CurrentXp;       // Current XP in this skill
        public int CurrentLevel;    // Current skill level
        public int XpToNextLevel;   // Required XP to reach next skill level
        public int MaxLevel;        // Maximum allowed skill level
    }

    /// <summary>
    /// Save data for a player ability (special combat or skill actions).
    /// </summary>
    [Serializable]
    public class AbilitySaveData
    {
        public ToolType ToolType;   // The ability type (e.g., Slash, Shield Bash, Piercing Arrow)
        public int CurrentLevel;    // Current upgrade level of this ability
    }

    [Serializable]
    public class ResourceSaveData
    {
        public ResourceType ResourceType;
        public int Amount;
    }
}