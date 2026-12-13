using System;
using System.Collections;
using System.Collections.Generic;
using Core.Interfaces;
using Data;
using Gameplay.Player;
using Gameplay.Resources;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Base class for all entities (enemies, NPCs, etc.) that can be damaged and configured using data.
    /// Implements core logic for health, stats loading, knockback, and death handling.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class EntityBase : MonoBehaviour, IDamageable, ILoadStatsEntity
    {
        // --- ENTITY CONFIGURATION ---

        [Header("Entity Config")]
        [field: SerializeField] public EntitySO EntityData { get; private set; }          // Stats for the entity
        [field: SerializeField] public ResourceSO ResourceData { get; private set; }      // Resource drop and interaction data
        [field: SerializeField] public List<DungeonData> DungeonData = new List<DungeonData>(); // Optional additional loot data

        // --- HEALTH SYSTEM ---

        protected float _maxHealth;
        protected float _currentHealth;
        protected bool _isDead;

        public bool IsDead => _isDead;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;

        /// <summary>Restores HP (life steal, regeneration). Never above max.</summary>
        public void Heal(float amount)
        {
            if (_isDead || amount <= 0f) return;
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        // --- EVENTS ---

        public event Action OnDeath;

        /// <summary>Raised for every entity that dies (quests count kills with it).</summary>
        public static event Action<EntityBase> AnyDied;

        /// <summary>Kind of the entity for quests: the EntitySO name (Wolf, Drekavac...) or the object name.</summary>
        public string KindName => EntityData != null ? EntityData.name : gameObject.name.Replace("(Clone)", "").Trim();
        public event Action<float, float> OnHealthChanged; // current, max

        private Coroutine _stunRoutine;

        /// <summary>True while stunned (e.g. by Shield Bash): no movement, no attacks.</summary>
        public bool IsStunned { get; private set; }

        protected virtual void Awake()
        {
            if (EntityData != null)
            {
                LoadEntityData(EntityData);
            }
            else
            {
                // Fallback so an entity without EntitySO is not one-shot (health would be 0).
                _maxHealth = ResourceData != null && ResourceData.Health > 0 ? ResourceData.Health : 10f;
                _currentHealth = _maxHealth;
                _isDead = false;
            }
        }

        /// <summary>
        /// Loads base stats from the EntitySO and initializes health.
        /// </summary>
        public void LoadEntityData(EntitySO entityData)
        {
            EntityData = entityData;

            // Scale health based on level
            float levelMultiplier = Mathf.Pow(entityData.LevelMultiplayer, entityData.StartingLevel - 1);
            _maxHealth = entityData.BaseHealth * levelMultiplier;
            _currentHealth = _maxHealth;
            _isDead = false;

            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

            ApplyStatsToChildren();
        }

        /// <summary>
        /// Applies stats from EntitySO to other components like movement or attack modules.
        /// </summary>
        protected virtual void ApplyStatsToChildren()
        {
            if (TryGetComponent(out EntityMovement movement))
                movement.SetMovementStats(EntityData);

            if (TryGetComponent(out EntityAttack attack))
                attack.SetAttackStats(
                    EntityData.AttackDamage,
                    EntityData.AttackCooldown,
                    EntityData.DetectionRadius,
                    EntityData.AttackRange
                );
        }

        /// <summary>
        /// Handles damage logic; only applies if the correct tool type is used.
        /// </summary>
        public virtual void TakeDamage(float damage, ToolType toolType)
        {
            if (_isDead) return;

            if (ResourceData != null && !toolType.IsAcceptedBy(ResourceData.ToolType))
            {
                // Phase 5: tell the player this weapon does nothing here (e.g. axe vs a flying mob).
                if (toolType != ToolType.None) Combat.Feedback.HitFeedback.Immune(this);
                return;
            }

            _currentHealth -= damage;
            _currentHealth = Mathf.Max(_currentHealth, 0);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

            // Phase 5: damage number, blood, hit-stop and shake.
            Combat.Feedback.HitFeedback.EntityHit(this, damage, toolType, _currentHealth <= 0, TryGetComponent(out DungeonBoss _));

            if (_currentHealth <= 0)
                Die();
        }

        /// <summary>
        /// Applies knockback force to the entity in a given direction.
        /// </summary>
        public virtual void ApplyKnockback(Vector2 direction, float force)
        {
            if (TryGetComponent<Rigidbody2D>(out var rb))
                rb.AddForce(direction * force, ForceMode2D.Impulse);
        }

        /// <summary>
        /// Handles death of the entity and triggers destruction.
        /// </summary>
        protected virtual void Die()
        {
            _isDead = true;
            GiveRewardsToPlayer();
            OnDeath?.Invoke();
            AnyDied?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>
        /// Drops (Hide, Raw Meat, Feathers...) and XP from ResourceSO go straight to the player.
        /// Only the player can damage entities in Phase 1, so every death is a player kill.
        /// </summary>
        protected virtual void GiveRewardsToPlayer()
        {
            var player = PlayerController.Instance;
            if (player == null || ResourceData == null) return;

            foreach (var drop in ResourceData.ResourceData)
            {
                if (drop.DropAmount > 0)
                    player.AddResource(drop.DropAmount, drop.ResourceType);
            }

            // Phase 9: random loot (ores, crystals, rare trophies) - shown on screen.
            var loot = ResourceData.RollLoot();
            if (loot.Count > 0)
            {
                var text = new System.Text.StringBuilder();
                foreach (var drop in loot)
                {
                    player.PlayerResources.AddResource(drop.DropAmount, drop.ResourceType);
                    if (text.Length > 0) text.Append(", ");
                    text.Append($"+{drop.DropAmount} {ResourceNames.GetDisplayName(drop.ResourceType)}");
                }

                UI.Runtime.ScreenMessageUI.Show(text.ToString(), 1.8f);
                player.SavePlayer();
            }

            int xp = ResourceData.RollXpReward();
            if (xp > 0)
                player.PlayerProfile.PlayerLevelData.AddXp(xp);
        }

        /// <summary>
        /// Stops movement and attacks for the given duration.
        /// </summary>
        public virtual void Stun(float duration)
        {
            if (_isDead || duration <= 0f) return;
            if (_stunRoutine != null) StopCoroutine(_stunRoutine);
            _stunRoutine = StartCoroutine(StunRoutine(duration));
        }

        private IEnumerator StunRoutine(float duration)
        {
            IsStunned = true;
            TryGetComponent(out EntityMovement movement);
            if (movement != null) movement.IsStunned = true;

            yield return new WaitForSeconds(duration);

            IsStunned = false;
            if (movement != null) movement.IsStunned = false;
            _stunRoutine = null;
        }

        // --- INTERFACE COMPATIBILITY ---

        public virtual void ApplyForce(float force, Vector2 direction) => ApplyKnockback(direction, force);

        public virtual List<ResourceData> GetResourceType() => null; // Override in child if entity drops items
    }
}
