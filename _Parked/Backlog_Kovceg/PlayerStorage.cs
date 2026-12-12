using System;
using System.Collections.Generic;
using Gameplay.Player;
using SaveSystem;
using UnityEngine;

namespace Gameplay.Storage
{
    /// <summary>
    /// Contents of the village storage chest (Phase 4). Lives on the player (added by PlayerController) so it
    /// is saved with the player profile, but it is NOT part of the carried resources: dying never drops it.
    /// </summary>
    public class PlayerStorage : MonoBehaviour
    {
        private readonly Dictionary<ResourceType, int> _stored = new();

        public event Action OnChanged;

        /// <summary>True once the save was applied (guards against saving an empty chest over real data).</summary>
        public bool IsLoaded { get; private set; }

        public int Get(ResourceType type) => _stored.TryGetValue(type, out var amount) ? amount : 0;

        public int TotalItems
        {
            get
            {
                int total = 0;
                foreach (var pair in _stored) total += pair.Value;
                return total;
            }
        }

        /// <summary>Moves up to <paramref name="amount"/> from the player's bag into the chest. Returns the amount moved.</summary>
        public int Deposit(PlayerController player, ResourceType type, int amount)
        {
            if (player == null || amount <= 0) return 0;
            amount = Mathf.Min(amount, player.PlayerResources.GetResource(type));
            if (amount <= 0 || !player.TrySpendResource(type, amount)) return 0;

            _stored[type] = Get(type) + amount;
            OnChanged?.Invoke();
            return amount;
        }

        /// <summary>Moves up to <paramref name="amount"/> from the chest into the player's bag. Returns the amount moved.</summary>
        public int Withdraw(PlayerController player, ResourceType type, int amount)
        {
            if (player == null || amount <= 0) return 0;
            amount = Mathf.Min(amount, Get(type));
            if (amount <= 0) return 0;

            _stored[type] = Get(type) - amount;
            player.AddResource(amount, type);
            OnChanged?.Invoke();
            return amount;
        }

        public List<ResourceSaveData> ToSaveData()
        {
            var data = new List<ResourceSaveData>();
            foreach (var pair in _stored)
                if (pair.Value > 0)
                    data.Add(new ResourceSaveData { ResourceType = pair.Key, Amount = pair.Value });
            return data;
        }

        public void LoadFromSaveData(IEnumerable<ResourceSaveData> data)
        {
            _stored.Clear();
            IsLoaded = true;
            if (data != null)
                foreach (var entry in data)
                    if (entry != null && entry.Amount > 0)
                        _stored[entry.ResourceType] = entry.Amount;
            OnChanged?.Invoke();
        }
    }
}
