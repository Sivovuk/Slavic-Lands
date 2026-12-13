using System;
using System.Collections.Generic;
using Core.Interfaces;
using Data;
using Gameplay.Dungeon;
using Gameplay.Player;
using UI.Runtime;
using UnityEngine;
using World.Persistence;
using Random = UnityEngine.Random;

public enum ResourceType
{
    Wood = 0,
    Stone = 1,
    Hide = 2,
    Food = 3,
    Coal = 4,
    Iron = 5,
    Gold = 6,
    Crystal = 7,
    RawMeat = 8,
    Feathers = 9,
    Arrows = 10,
    Sapling = 11,
    Gros = 12,     // currency (Groš) - earned by selling and quests
    CookedMeat = 13,   // Phase 3: cooked at the hearth / by the cook (~30% HP)
    HealthPotion = 14, // Phase 3: sold by the general store
    Herb = 15,         // Phase 6: medicinal herb (forest) -> health potions at the cook
    WolfPelt = 16,     // Phase 7: wolf trophy -> sacrifice at the Wolf shrine (Dažbog)
    BearPelt = 17,     // Phase 7: bear trophy -> sacrifice at the Bear shrine (Veles)
    DeerHide = 18,     // Phase 7: stag trophy -> sacrifice at the Deer shrine (Živa)
    Trophy = 19,       // Phase 9: rare dungeon trophy (mob loot) -> sold to the trader
    DragonScale = 20   // Phase 9: Zmaj loot -> sold to the trader
}

namespace Gameplay.Resources
{
    /// <summary>
    /// Enum representing different types of collectible or craftable resources in the game.
    /// Values are serialized as ints (save files, assets) - only ever append new values.
    /// </summary>
    

    /// <summary>
    /// Handles damage and interaction logic for a resource node (e.g., tree, rock, ore).
    /// Connects with ResourceSO for stat and drop configuration.
    ///
    /// Phase 1 rules:
    ///  - Trees are destroyed when cut and never respawn on their own (persisted in the world save).
    ///    Cutting can yield a Sapling (ResourceSO.SaplingDropChance).
    ///  - Rocks (ResourceSO.Regrows) are never destroyed. They hold a stock that refills one unit per
    ///    RegrowIntervalSeconds up to DropAmount; breaking the rock gives the current stock.
    /// </summary>
    public class Resource : MonoBehaviour, IDamageable, ILoadStatsResource
    {
        private float _maxHealth;
        private float _currentHealth;

        // Regrowth state (only used when ResourceSO.Regrows)
        private int _stock;
        private double _lastRegrowUtc;
        private SpriteRenderer[] _renderers;
        private Color[] _baseColors;

        [field: SerializeField] public ResourceSO ResourceSO { get; private set; }

        [Tooltip("Scene-placed nodes remember being cut / their stock across sessions. Spawned dungeon nodes are transient.")]
        [SerializeField] private bool _persistInWorld = true;

        /// <summary>Stable id used by the world save. Null for transient nodes.</summary>
        public string PersistentId { get; private set; }

        public int Stock => _stock;
        public int MaxStock => GetMaxStock();
        public bool IsDepleted => ResourceSO != null && ResourceSO.Regrows && _stock <= 0;

        /// <summary>Called by spawners (dungeon) right after Instantiate, before Start.</summary>
        public void MarkTransient() => _persistInWorld = false;

        /// <summary>Called by the sapling system for a planted tree so it gets its own id.</summary>
        public void SetPersistentId(string id)
        {
            _persistInWorld = true;
            PersistentId = id;
        }

        private void Start()
        {
            Init();
        }

        /// <summary>
        /// Initializes the resource with values from its ScriptableObject.
        /// </summary>
        private void Init()
        {
            LoadResourceData(ResourceSO);

            if (_persistInWorld && string.IsNullOrEmpty(PersistentId))
                PersistentId = WorldStateManager.BuildSceneId(gameObject);

            var world = WorldStateManager.Instance;
            if (_persistInWorld && world != null)
            {
                if (world.IsDestroyed(PersistentId))
                {
                    Destroy(gameObject);
                    return;
                }

                if (ResourceSO.Regrows && world.TryGetNodeStock(PersistentId, out int stock, out double lastUtc))
                {
                    _stock = Mathf.Clamp(stock, 0, GetMaxStock());
                    _lastRegrowUtc = lastUtc;
                }
            }

            UpdateRegrowth(); // catch up on time passed while the game was closed
            RefreshVisual();
        }

        /// <summary>
        /// Sets health values based on the resource’s data.
        /// </summary>
        public void LoadResourceData(ResourceSO resourceSO)
        {
            _maxHealth = resourceSO.Health;
            _currentHealth = resourceSO.Health;

            _renderers = GetComponentsInChildren<SpriteRenderer>();
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                _baseColors[i] = _renderers[i].color;

            _stock = GetMaxStock();
            _lastRegrowUtc = WorldStateManager.UtcNowSeconds;
        }

        private void Update()
        {
            if (ResourceSO != null && ResourceSO.Regrows)
                UpdateRegrowth();
        }

        private int GetMaxStock()
        {
            if (ResourceSO == null) return 0;
            int max = 0;
            foreach (var drop in ResourceSO.ResourceData)
                max = Mathf.Max(max, drop.DropAmount);
            return Mathf.Max(1, max);
        }

        /// <summary>Phased respawn: +1 stock every RegrowIntervalSeconds, up to max.</summary>
        private void UpdateRegrowth()
        {
            if (ResourceSO == null || !ResourceSO.Regrows) return;

            int max = GetMaxStock();
            if (_stock >= max)
            {
                _lastRegrowUtc = WorldStateManager.UtcNowSeconds;
                return;
            }

            float interval = Mathf.Max(1f, ResourceSO.RegrowIntervalSeconds);
            double elapsed = WorldStateManager.UtcNowSeconds - _lastRegrowUtc;
            if (elapsed < interval) return;

            int grown = (int)(elapsed / interval);
            _stock = Mathf.Min(max, _stock + grown);
            _lastRegrowUtc += grown * interval;
            RefreshVisual();
            SaveStock();
        }

        private void RefreshVisual()
        {
            if (_renderers == null || ResourceSO == null || !ResourceSO.Regrows) return;

            float fill = GetMaxStock() > 0 ? (float)_stock / GetMaxStock() : 1f;
            float alpha = _stock <= 0 ? 0.35f : Mathf.Lerp(0.6f, 1f, fill);
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                var c = _baseColors[i];
                _renderers[i].color = new Color(c.r, c.g, c.b, c.a * alpha);
            }
        }

        private void SaveStock()
        {
            if (_persistInWorld && WorldStateManager.Instance != null && !string.IsNullOrEmpty(PersistentId))
                WorldStateManager.Instance.SetNodeStock(PersistentId, _stock, _lastRegrowUtc);
        }

        /// <summary>
        /// Returns the list of items this resource will drop upon destruction.
        /// </summary>
        public IReadOnlyList<ResourceData> GetResourceType()
        {
            return ResourceSO.ResourceData;
        }

        /// <summary>
        /// Applies damage to the resource if the correct tool is used.
        /// </summary>
        public void TakeDamage(float damage, ToolType toolType)
        {
            if (!toolType.IsAcceptedBy(ResourceSO.ToolType)) return;

            if (IsDepleted)
            {
                ScreenMessageUI.Show("Stena je iscrpljena. Vrati se kasnije.", 1.5f);
                return;
            }

            _currentHealth -= damage;

            // Phase 5: chips / sparks, dust and a small shake when it breaks.
            Combat.Feedback.HitFeedback.ResourceHit(this, ResourceSO.ToolType.Contains(ToolType.Axe), _currentHealth <= 0);

            if (_currentHealth <= 0)
            {
                HandleBreak();
            }
        }

        /// <summary>
        /// Handles what happens when the resource is destroyed (drops, XP reward, etc.).
        /// </summary>
        private void HandleBreak(Action callback = null)
        {
            var player = PlayerController.Instance;
            if (player == null) return;

            if (ResourceSO.Regrows)
            {
                // Rocks: give what has regrown so far, then start regrowing from zero.
                foreach (var resource in ResourceSO.ResourceData)
                    player.AddResource(Mathf.Min(_stock, resource.DropAmount), resource.ResourceType);

                player.PlayerProfile.PlayerLevelData.AddXp(ResourceSO.RollXpReward());

                _stock = 0;
                _lastRegrowUtc = WorldStateManager.UtcNowSeconds;
                _currentHealth = _maxHealth;
                RefreshVisual();
                SaveStock();
                callback?.Invoke();
                return;
            }

            foreach (var resource in ResourceSO.ResourceData)
            {
                player.AddResource(resource.DropAmount, resource.ResourceType);
            }

            if (ResourceSO.SaplingDropChance > 0f && Random.value <= ResourceSO.SaplingDropChance)
            {
                player.AddResource(1, ResourceType.Sapling);
                ScreenMessageUI.Show("Dobio si mladicu! (V za sadnju)", 2f);
            }

            player.PlayerProfile.PlayerLevelData.AddXp(ResourceSO.RollXpReward());

            if (_persistInWorld && WorldStateManager.Instance != null && !string.IsNullOrEmpty(PersistentId))
                WorldStateManager.Instance.MarkDestroyed(PersistentId);

            callback?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>
        /// Placeholder for knockback logic if resource needs to respond to force.
        /// </summary>
        public virtual void ApplyKnockback(Vector2 direction, float force)
        {
            // Optional: implement physics reaction if needed
        }

        public bool IsDead { get; }
    }

    /// <summary>
    /// Configuration for dungeon-based resource spawning rules.
    /// </summary>
    [System.Serializable]
    public class DungeonData
    {
        public DungeonLevels DungeonLevels;
        public int MaxNodeAmount;
    }
}
