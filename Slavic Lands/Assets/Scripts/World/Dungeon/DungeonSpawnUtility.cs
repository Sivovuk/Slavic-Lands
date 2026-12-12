using System.Collections.Generic;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>Helpers for the per-entry procedural fill of hand-made dungeon levels.</summary>
    public static class DungeonSpawnUtility
    {
        /// <summary>Random order of spawn points, so every visit looks different.</summary>
        public static List<Transform> Shuffled(IList<Transform> points)
        {
            var list = new List<Transform>();
            foreach (var p in points)
                if (p != null) list.Add(p);

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            return list;
        }

        /// <summary>Between half and the full configured amount (at least 1).</summary>
        public static int RollAmount(int max)
        {
            if (max <= 0) return 0;
            return Random.Range(Mathf.Max(1, Mathf.CeilToInt(max * 0.5f)), max + 1);
        }

        public static void Clear(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
