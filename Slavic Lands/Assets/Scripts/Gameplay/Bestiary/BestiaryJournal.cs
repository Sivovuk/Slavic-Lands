using System;
using System.Collections.Generic;
using Data.Bestiary;
using Entities;
using SaveSystem;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Bestiary
{
    /// <summary>
    /// Counts the player's kills per creature kind (Phase 7). The first kill unlocks a Bestiary entry (lore),
    /// <see cref="BestiarySO.Entry.KillsForTip"/> kills unlock its tactical tip. Kept in the player save. B opens the book.
    /// </summary>
    public class BestiaryJournal : MonoBehaviour
    {
        private readonly Dictionary<string, int> _kills = new Dictionary<string, int>();

        public static BestiaryJournal Instance { get; private set; }

        /// <summary>Raised when a kill count changes (kind).</summary>
        public static event Action<string> Changed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnEnable() => EntityBase.AnyDied += HandleEntityDied;
        private void OnDisable() => EntityBase.AnyDied -= HandleEntityDied;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public int GetKills(string kind) => !string.IsNullOrEmpty(kind) && _kills.TryGetValue(kind, out int kills) ? kills : 0;

        public bool IsUnlocked(BestiarySO.Entry entry) => entry != null && GetKills(entry.Kind) > 0;

        public bool IsTipUnlocked(BestiarySO.Entry entry) => entry != null && GetKills(entry.Kind) >= entry.KillsForTip;

        private void HandleEntityDied(EntityBase entity)
        {
            if (entity == null) return;

            var entry = BestiarySO.Load().Find(entity.KindName);
            if (entry == null) return;

            int kills = GetKills(entry.Kind) + 1;
            _kills[entry.Kind] = kills;
            Changed?.Invoke(entry.Kind);

            if (kills == 1)
                ScreenMessageUI.Show($"Novi zapis u Bestijarijumu: {entry.DisplayName} (B)", 2.5f);
            else if (kills == entry.KillsForTip)
                ScreenMessageUI.Show($"Bestijarijum: otkriven savet za {entry.DisplayName} (B)", 2.5f);
        }

        // --- Save ---

        public List<BestiarySaveData> ToSaveData()
        {
            var list = new List<BestiarySaveData>();
            foreach (var pair in _kills)
                list.Add(new BestiarySaveData { Kind = pair.Key, Kills = pair.Value });
            return list;
        }

        public void LoadFromSaveData(List<BestiarySaveData> data)
        {
            _kills.Clear();
            if (data != null)
                foreach (var item in data)
                    if (item != null && !string.IsNullOrEmpty(item.Kind) && item.Kills > 0)
                        _kills[item.Kind] = item.Kills;

            Changed?.Invoke(null);
        }
    }
}
