using System;
using System.Collections.Generic;
using System.Linq;
using Core.Interfaces;
using SaveSystem;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Stores and manages the player's overall level, skill XP, and ability levels.
    /// Supports XP progression, data serialization, and runtime mapping for performance.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public PlayerLevelData PlayerLevelData { get; set; }

        [field: SerializeField] public List<SkillLevelEntry> SkillXpEntries { get; private set; } = new();
        private Dictionary<ToolType, LevelDataBase> _skillMap;

        [field: SerializeField] public List<PlayerAbilityLevelData> AbilityLevelDataList { get; private set; } = new();
        public Dictionary<ToolType, PlayerAbilityLevelData> AbilityMap { get; private set; }

        private bool _initialized;

        /// <summary>
        /// Builds dictionaries from lists on first access.
        /// </summary>
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _skillMap = SkillXpEntries.ToDictionary(entry => entry.ToolType, entry => entry.LevelData);
            AbilityMap = AbilityLevelDataList.ToDictionary(a => a.ToolType, a => a);
            _initialized = true;
        }

        /// <summary>
        /// Adds or updates an ability level in both the dictionary and list.
        /// </summary>
        public void SaveNewAbilityLevelData(PlayerAbilityLevelData newData)
        {
            EnsureInitialized();

            if (AbilityMap.ContainsKey(newData.ToolType))
            {
                AbilityMap[newData.ToolType] = newData;
                var index = AbilityLevelDataList.FindIndex(x => x.ToolType == newData.ToolType);
                if (index != -1)
                    AbilityLevelDataList[index] = newData;
            }
            else
            {
                AbilityLevelDataList.Add(newData);
                AbilityMap.Add(newData.ToolType, newData);
            }
        }

        public PlayerAbilityLevelData GetAbilityData(ToolType toolType)
        {
            EnsureInitialized();
            return AbilityMap.TryGetValue(toolType, out var data) ? data : null;
        }

        public LevelDataBase GetLevelData(ToolType toolType)
        {
            EnsureInitialized();
            return _skillMap.TryGetValue(toolType, out var data) ? data : null;
        }

        /// <summary>
        /// Converts the runtime profile into a serializable format for saving.
        /// </summary>
        public PlayerProfileSaveData ToSaveData()
        {
            var data = new PlayerProfileSaveData
            {
                PlayerLevel = PlayerLevelData.CurrentLevel,
                PlayerXp = PlayerLevelData.CurrentXp,
                PlayerXpToNext = PlayerLevelData.XpToNextLevel,
                LevelPointsAvailable = PlayerLevelData.LevelPointsAvailable,
                MaxLevel = PlayerLevelData.MaxLevel
            };

            foreach (var entry in SkillXpEntries)
            {
                if (entry.LevelData is LevelDataBase level)
                {
                    data.Skills.Add(new SkillXpSaveData
                    {
                        ToolType = entry.ToolType,
                        CurrentXp = level.CurrentXp,
                        CurrentLevel = level.CurrentLevel,
                        XpToNextLevel = level.XpToNextLevel,
                        MaxLevel = level.MaxLevel
                    });
                }
            }

            foreach (var ability in AbilityLevelDataList)
            {
                data.Abilities.Add(new AbilitySaveData
                {
                    ToolType = ability.ToolType,
                    CurrentLevel = ability.CurrentLevel
                });
            }

            return data;
        }

        /// <summary>
        /// Loads all stats and progression from saved data.
        /// </summary>
        /// <param name="defaults">Profile asset the first-level XP values are taken from (they are not saved).</param>
        public void LoadFromSaveData(PlayerProfileSaveData saveData, float levelMultiplier, Data.PlayerProfileSO defaults = null)
        {
            // The curve (first-level XP, multiplier, max level) always comes from the profile asset, so a rebalance
            // also applies to existing saves; only level, XP and points come from the save.
            var playerDefaults = defaults != null ? defaults.PlayerLevelData : null;
            int playerFirstLevelXp = playerDefaults != null ? playerDefaults.FirstLevelXp : 0;
            float playerMultiplier = playerDefaults != null ? playerDefaults.LevelMultiplier : levelMultiplier;
            int playerMaxLevel = playerDefaults != null ? playerDefaults.MaxLevel : saveData.MaxLevel;
            int playerXpToNext = playerDefaults != null
                ? LevelDataBase.XpToNextFor(saveData.PlayerLevel, playerFirstLevelXp, playerMultiplier)
                : saveData.PlayerXpToNext;
            PlayerLevelData = new PlayerLevelData(saveData.PlayerLevel, saveData.PlayerXp, playerXpToNext, playerMaxLevel, saveData.LevelPointsAvailable, playerMultiplier, playerFirstLevelXp);

            SkillXpEntries.Clear();
            foreach (var skill in saveData.Skills)
            {
                var defaultSkill = defaults != null && defaults.SkillXpEntries != null
                    ? defaults.SkillXpEntries.Find(entry => entry.ToolType == skill.ToolType)
                    : null;
                var skillDefaults = defaultSkill != null ? defaultSkill.LevelData : null;
                int skillFirstLevelXp = skillDefaults != null ? skillDefaults.FirstLevelXp : 0;
                float skillMultiplier = skillDefaults != null ? skillDefaults.LevelMultiplier : levelMultiplier;
                int skillXpToNext = skillDefaults != null
                    ? LevelDataBase.XpToNextFor(skill.CurrentLevel, skillFirstLevelXp, skillMultiplier)
                    : skill.XpToNextLevel;
                var levelData = new LevelData(skill.CurrentLevel, skill.CurrentXp, skillXpToNext,
                    skillDefaults != null ? skillDefaults.MaxLevel : skill.MaxLevel, skillMultiplier, skillFirstLevelXp);
                SkillXpEntries.Add(new SkillLevelEntry { ToolType = skill.ToolType, LevelData = levelData });
            }

            AbilityLevelDataList.Clear();
            foreach (var ability in saveData.Abilities)
            {
                AbilityLevelDataList.Add(new PlayerAbilityLevelData(ability.ToolType, ability.CurrentLevel, levelMultiplier));
            }

            _initialized = false;
            _skillMap = null;
            AbilityMap = null;
        }

        /// <summary>
        /// Adds XP to a tool-specific skill and returns true if successful.
        /// </summary>
        public bool TryAddXp(ToolType tool, int amount)
        {
            EnsureInitialized();

            if (_skillMap.TryGetValue(tool, out var level))
            {
                level.AddXp(amount);
                return true;
            }
            return false;
        }
    }

    // --- XP/Level System Core ---

    [Serializable]
    public class LevelDataBase : ILevelData
    {
        [SerializeField] private int _currentXp;
        [SerializeField] private int _currentLevel;
        [SerializeField] private int _xpToNextLevel;
        [SerializeField] private int _maxLevel;
        [SerializeField] private int _firstLevelXp;
        [SerializeField] private float _levelMultiplier;

        public event Action<LevelDataBase> OnXpChanged;
        public event Action OnLevelChanged;

        public int CurrentXp => _currentXp;
        public int CurrentLevel => _currentLevel;
        public int XpToNextLevel => _xpToNextLevel;
        public int MaxLevel => _maxLevel;
        public int FirstLevelXp => _firstLevelXp;
        public float LevelMultiplier => _levelMultiplier;

        protected LevelDataBase() { }

        protected LevelDataBase(LevelDataBase copyFrom, float newMultiplier)
        {
            _currentXp = copyFrom._currentXp;
            _currentLevel = copyFrom._currentLevel;
            _xpToNextLevel = copyFrom._firstLevelXp;
            _firstLevelXp = copyFrom._firstLevelXp;
            _levelMultiplier = newMultiplier;
            _maxLevel = copyFrom._maxLevel;
        }

        protected LevelDataBase(int baseXp, float multiplier, int maxLvl)
        {
            _firstLevelXp = baseXp;
            _xpToNextLevel = baseXp;
            _levelMultiplier = multiplier;
            _maxLevel = maxLvl;
        }

        protected LevelDataBase(int level, int xp, int xpToNext, int maxLvl, int firstLevelXp, float multiplier)
        {
            _currentLevel = level;
            _currentXp = xp;
            _xpToNextLevel = xpToNext;
            _levelMultiplier = multiplier;
            _maxLevel = maxLvl;
            _firstLevelXp = firstLevelXp;
        }

        /// <summary>XP needed from <paramref name="level"/> to the next one on the curve first * multiplier^(level-1).</summary>
        public static int XpToNextFor(int level, int firstLevelXp, float multiplier)
        {
            int xp = Mathf.Max(1, firstLevelXp);
            for (int i = 1; i < level; i++)
                xp = Mathf.CeilToInt(xp * multiplier);
            return xp;
        }

        /// <summary>
        /// Adds XP and handles automatic leveling.
        /// </summary>
        public virtual void AddXp(int xp)
        {
            if (_currentLevel >= _maxLevel) return;

            _currentXp += xp;

            while (_currentXp >= _xpToNextLevel && _currentLevel < _maxLevel)
            {
                _currentXp -= _xpToNextLevel;
                _currentLevel++;
                _xpToNextLevel = Mathf.CeilToInt(_xpToNextLevel * _levelMultiplier);
                OnLevelChanged?.Invoke();
            }

            OnXpChanged?.Invoke(this);
        }
    }

    [Serializable]
    public class LevelData : LevelDataBase
    {
        public LevelData(LevelDataBase copyFrom, float multiplier)
            : base(copyFrom, multiplier) { }

        public LevelData(int baseXp, float multiplier, int maxLvl)
            : base(baseXp, multiplier, maxLvl) { }

        public LevelData(int level, int xp, int xpToNext, int maxLevel, float multiplier, int firstLevelXp = 0)
            : base(level, xp, xpToNext, maxLevel, firstLevelXp, multiplier) { }
    }

    [Serializable]
    public class PlayerLevelData : LevelDataBase
    {
        [SerializeField] private int _levelPointsAvailable;

        public int LevelPointsAvailable => _levelPointsAvailable;
        public event Action OnPointsChanged;

        public PlayerLevelData(PlayerLevelData copyFrom, float multiplier)
            : base(copyFrom, multiplier)
        {
            _levelPointsAvailable = copyFrom._levelPointsAvailable;
        }

        public PlayerLevelData(int level, int xp, int xpToNext, int maxLevel, int points, float multiplier, int firstLevelXp = 0)
            : base(level, xp, xpToNext, maxLevel, firstLevelXp, multiplier)
        {
            _levelPointsAvailable = points;
        }

        public override void AddXp(int xp)
        {
            int oldLevel = CurrentLevel;
            base.AddXp(xp);
            if (CurrentLevel > oldLevel)
            {
                _levelPointsAvailable++;
                OnPointsChanged?.Invoke();
            }
        }

        public bool CanUsePoints() => _levelPointsAvailable > 0;

        public void UsePoints(int amount)
        {
            _levelPointsAvailable -= amount;
        }
    }

    [Serializable]
    public class PlayerAbilityLevelData
    {
        public ToolType ToolType;
        public int CurrentLevel;
        public float LevelMultiplier;

        public event Action OnLevelChanged;

        public PlayerAbilityLevelData(ToolType toolType, int level, float multiplier)
        {
            ToolType = toolType;
            CurrentLevel = level;
            LevelMultiplier = multiplier;
        }

        public void LevelUp()
        {
            CurrentLevel++;
            OnLevelChanged?.Invoke();
        }
    }

    [Serializable]
    public class SkillLevelEntry
    {
        public ToolType ToolType;
        public LevelDataBase LevelData;
    }
}
