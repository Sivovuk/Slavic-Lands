using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// ScriptableObject that stores base stats and ability values for the player.
    /// Provides a centralized configuration point for movement, combat, and progression attributes.
    /// </summary>
    [CreateAssetMenu(fileName = "New Player", menuName = "Player")]
    public class PlayerSO : ScriptableObject
    {
        // --- MOVEMENT STATS ---

        [Header("Movement")]
        // Walking speed for normal traversal
        public float WalkSpeed;

        // Running speed when sprinting
        public float RunSpeed;
        
        // --- JUMPING ---

        [Header("Jump")]
        // Upward force applied when jumping
        public float JumpForce;
        
        // --- DASHING ABILITIES ---

        [Header("Dash")]
        // Energy cost per dash
        public float DashCost;

        // Distance or strength of the dash movement
        public float DashingPower;

        // Duration of the dash
        public float DashingTime;

        // Time before another dash can be triggered
        public float DashCooldown;
        
        // --- HEALTH SYSTEM ---

        [Header("Health")]
        // Initial health value
        public float BaseHealth;

        // --- ENERGY SYSTEM ---

        [Header("Energy")] 
        // Initial energy pool for actions like dashing or abilities
        public float BaseEnergy;

        // --- COMBAT DAMAGE TYPES ---

        [Header("Attack & Actions")] 
        // Damage for melee attacks
        public float AttackDamage;

        // Damage from ranged shooting
        public float ShootDamage;

        // Damage when cutting (e.g., using an axe)
        public float CuttingDamage;

        // Damage when mining (e.g., using a pickaxe)
        public float MiningDamage;

        // --- ABILITY STATS ---

        [Header("Abilities")] 
        // Slash ability base damage
        public float Slash;

        // Force applied to enemies hit by Slash
        public float SlashPushForce;

        [Space(10)]
        // Shield Bash ability base damage
        public float ShieldBash;

        // Force applied by Shield Bash
        public float ShieldBashPushForce;

        [Space(10)]
        // Piercing Arrow ability base damage
        public float PiercingArrow;

        // Force applied by Piercing Arrow
        public float PiercingArrowPushForce;
        
        // --- CHARACTER PROGRESSION ---

        [Header("Character")] 
        // Starting level of the player
        public int StartingLevel = 1;

        // Multiplier for scaling stats with level progression
        public float LevelMultiplayer = 1.2f;

        // =====================================================================
        // PHASE 1 - CORE LOOP & COMBAT (defaults are used when the asset has no value yet)
        // =====================================================================

        [Header("Stamina")]
        [Tooltip("Stamina drained per second while running.")]
        public float RunStaminaPerSecond = 4f;
        [Tooltip("Stamina regenerated per second when not spending it.")]
        public float StaminaRegenPerSecond = 3f;
        [Tooltip("Seconds after spending stamina before it starts regenerating.")]
        public float StaminaRegenDelay = 0.6f;
        [Tooltip("After stamina hits 0, running is disabled until this fraction (0-1) is regenerated.")]
        [Range(0f, 1f)] public float ExhaustedRecoverFraction = 0.2f;

        [Header("Block (RMB with war axe + shield)")]
        [Tooltip("Fraction of frontal damage the shield absorbs (1 = all).")]
        [Range(0f, 1f)] public float BlockDamageReduction = 1f;
        [Tooltip("Stamina spent per point of blocked damage.")]
        public float BlockStaminaPerDamage = 1.5f;
        [Tooltip("Movement speed multiplier while holding block.")]
        public float BlockMoveSpeedMultiplier = 0.4f;
        [Tooltip("Stun duration when stamina runs out during a block (guard break).")]
        public float GuardBreakStunDuration = 1.2f;

        [Header("Hurt / Invulnerability")]
        [Tooltip("Short stagger after taking damage (no actions).")]
        public float HurtDuration = 0.25f;
        [Tooltip("Invulnerability window after being hit.")]
        public float InvulnerabilityAfterHit = 0.5f;
        [Tooltip("Dash grants invulnerability frames (lets you dash through attacks).")]
        public bool DashIsInvulnerable = true;

        [Header("Health Regeneration")]
        [Tooltip("Passive regeneration as a fraction of max HP per second (food is 5x faster).")]
        public float PassiveRegenPercentPerSecond = 0.004f;
        [Tooltip("Passive regeneration starts this many seconds after the last damage taken.")]
        public float PassiveRegenDelay = 5f;
        [Tooltip("Food/potions heal over this many seconds.")]
        public float FoodHealDuration = 5f;
        [Tooltip("Healing per food type, as a fraction of max HP. Raw meat = 10%.")]
        public List<FoodEntry> Foods = new List<FoodEntry>
        {
            new FoodEntry { ResourceType = ResourceType.RawMeat, HealPercent = 0.10f },
            new FoodEntry { ResourceType = ResourceType.CookedMeat, HealPercent = 0.30f },
            new FoodEntry { ResourceType = ResourceType.HealthPotion, HealPercent = 0.50f }
        };

        [Header("Combat Timings")]
        [Tooltip("Cooldown between basic attacks/tool swings (keeps combat fluid without spam).")]
        public float BasicAttackCooldown = 0.35f;
        public float SlashCooldown = 4f;
        public float ShieldBashCooldown = 6f;
        public float PiercingArrowCooldown = 5f;
        [Tooltip("Each ability level above 1 shortens its cooldown by this fraction (level 10 = -36%).")]
        [Range(0f, 0.09f)] public float AbilityCooldownReductionPerLevel = 0.04f;
        [Tooltip("Enemies hit by Shield Bash are stunned this long.")]
        public float ShieldBashStunDuration = 1.2f;
        [Tooltip("How many enemies a Piercing Arrow can pass through.")]
        public int PiercingArrowMaxTargets = 3;

        [Header("Death (Corpse Run)")]
        [Tooltip("Seconds between death and respawn.")]
        public float RespawnDelay = 2.5f;
        [Tooltip("Resource types the player keeps on death. Everything else is dropped on the corpse.")]
        public List<ResourceType> ResourcesKeptOnDeath = new List<ResourceType>();

        /// <summary>Heal fraction for a food type, 0 if it is not edible.</summary>
        public float GetFoodHealPercent(ResourceType type)
        {
            if (Foods == null) return 0f;
            foreach (var food in Foods)
                if (food.ResourceType == type) return food.HealPercent;
            return 0f;
        }
    }

    [System.Serializable]
    public class FoodEntry
    {
        public ResourceType ResourceType;
        [Range(0f, 1f)] public float HealPercent;
    }
}
