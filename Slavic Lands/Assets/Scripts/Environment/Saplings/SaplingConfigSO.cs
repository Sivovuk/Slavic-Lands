using System.Collections.Generic;
using Core;
using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;
using World.Persistence;

namespace Gameplay.Saplings
{
    /// <summary>
    /// Which trees a planted sapling can grow into and how long it takes.
    /// Created/filled by "Slavic Lands/Setup Phase 1" (picks up the tree prefabs automatically).
    /// </summary>
    [CreateAssetMenu(fileName = "SaplingConfig", menuName = "World/Sapling Config")]
    public class SaplingConfigSO : ScriptableObject
    {
        [Tooltip("Tree prefabs (with Resource component). A random one is chosen when the sapling is planted.")]
        public List<Resource> TreePrefabs = new List<Resource>();

        [Tooltip("Real seconds for a sapling to become a tree. Much longer than rock regrowth on purpose.")]
        public float GrowSeconds = 900f;

        [Tooltip("Optional sprite for the sapling. A small procedural sprout is drawn if empty.")]
        public Sprite SaplingSprite;
    }
}
