using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>
    /// Fills dungeon levels with resource nodes. Each (re)generation clears the level, shuffles the spawn
    /// points and places a random amount (up to ResourceSO.DungeonData.MaxNodeAmount) of every resource
    /// configured for that level.
    /// </summary>
    public class DungeonResourcesController : MonoBehaviour
    {
        [SerializeField] private List<Resource> _resources = new List<Resource>();
        // List of all resource prefabs (stone, coal, iron, gold...) available in the dungeon.

        [SerializeField] private List<ResourcesSpawningLocation> _dungeonLevel = new List<ResourcesSpawningLocation>();
        // Contains dungeon levels and their associated resource spawn points.

        /// <summary>
        /// Regenerates every dungeon level.
        /// </summary>
        public void UpdateDungeonResources()
        {
            foreach (var level in _dungeonLevel)
                Generate(level);
        }

        /// <summary>
        /// Regenerates one dungeon level (called when the player travels into it).
        /// </summary>
        public void UpdateDungeonResources(DungeonLevels dungeonLevel)
        {
            foreach (var level in _dungeonLevel)
                if (level.DungeonLevel == dungeonLevel)
                    Generate(level);
        }

        private void Generate(ResourcesSpawningLocation level)
        {
            DungeonSpawnUtility.Clear(level.Parent);
            var points = DungeonSpawnUtility.Shuffled(level.SpawnLocations);
            int next = 0;

            foreach (var resourceToSpawn in _resources)
            {
                if (resourceToSpawn == null || resourceToSpawn.ResourceSO == null) continue;

                foreach (var config in resourceToSpawn.ResourceSO.DungeonData)
                {
                    if (config.DungeonLevels != level.DungeonLevel) continue;

                    int amount = DungeonSpawnUtility.RollAmount(config.MaxNodeAmount);
                    for (int k = 0; k < amount && next < points.Count; k++, next++)
                    {
                        var spawned = Instantiate(resourceToSpawn, points[next].position, Quaternion.identity, level.Parent);
                        // Dungeon nodes are regenerated on every entry - never persist them.
                        spawned.MarkTransient();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Defines resource spawning configuration for a single dungeon level.
    /// Each level has a set of spawn points and a parent object for hierarchy organization.
    /// </summary>
    [System.Serializable]
    public class ResourcesSpawningLocation
    {
        public DungeonLevels DungeonLevel;                 // Which dungeon level this configuration belongs to
        public List<Transform> SpawnLocations = new();     // List of positions where resources may spawn
        public Transform Parent;                           // Parent object for organizing spawned resources in hierarchy
    }
}
