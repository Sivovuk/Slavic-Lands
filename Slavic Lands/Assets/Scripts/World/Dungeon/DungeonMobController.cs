using System.Collections.Generic;
using Entities;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>
    /// Fills dungeon levels with mobs. Each (re)generation clears the level, shuffles the spawn points and
    /// spawns a random amount (up to EntityBase.DungeonData.MaxNodeAmount) of every mob configured for that level.
    /// </summary>
    public class DungeonMobController : MonoBehaviour
    {
        [SerializeField] private List<NPC> _mobs = new List<NPC>();
        // List of all available mob prefabs that can spawn in dungeon levels.

        [SerializeField] private List<MobSpawningLocation> _dungeonLevel = new List<MobSpawningLocation>();
        // Contains dungeon levels and their associated spawn points.

        [Tooltip("Mobs spawn this far above the spawn point (spawn points are shared with resource nodes).")]
        [SerializeField] private float _spawnHeightOffset = 0.5f;

        public IReadOnlyList<MobSpawningLocation> Levels => _dungeonLevel;

        /// <summary>
        /// Regenerates every dungeon level.
        /// </summary>
        public void UpdateDungeonMobs()
        {
            foreach (var level in _dungeonLevel)
                Generate(level);
        }

        /// <summary>
        /// Regenerates one dungeon level (called when the player travels into it).
        /// </summary>
        public void UpdateDungeonMobs(DungeonLevels dungeonLevel)
        {
            foreach (var level in _dungeonLevel)
                if (level.DungeonLevel == dungeonLevel)
                    Generate(level);
        }

        private void Generate(MobSpawningLocation level)
        {
            DungeonSpawnUtility.Clear(level.Parent);
            if (Core.DevCheats.BlockDungeonMobs) return;

            var points = DungeonSpawnUtility.Shuffled(level.SpawnLocations);
            int next = 0;

            foreach (var mobToSpawn in _mobs)
            {
                if (mobToSpawn == null) continue;

                foreach (var config in mobToSpawn.DungeonData)
                {
                    if (config.DungeonLevels != level.DungeonLevel) continue;

                    int amount = DungeonSpawnUtility.RollAmount(config.MaxNodeAmount);
                    for (int k = 0; k < amount && next < points.Count; k++, next++)
                    {
                        Instantiate(mobToSpawn, points[next].position + Vector3.up * _spawnHeightOffset,
                            Quaternion.identity, level.Parent);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Defines spawning configuration for one dungeon level.
    /// Each level has multiple spawn points and a parent object to organize them.
    /// </summary>
    [System.Serializable]
    public class MobSpawningLocation
    {
        public DungeonLevels DungeonLevel;                  // The dungeon level this data belongs to
        public List<Transform> SpawnLocations = new();      // Available spawn points for mobs
        public Transform Parent;                            // Parent transform to organize spawned mobs in hierarchy
    }
}
