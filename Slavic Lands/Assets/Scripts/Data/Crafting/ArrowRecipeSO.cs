using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Data.Crafting
{
    /// <summary>
    /// Quick arrow crafting (C). Base cost (wood + feathers) plus ONE arrowhead material from
    /// <see cref="TipOptions"/> - the first affordable option in the list is used (stone, then iron).
    /// </summary>
    [CreateAssetMenu(fileName = "ArrowRecipe", menuName = "Crafting/Arrow Recipe")]
    public class ArrowRecipeSO : ScriptableObject
    {
        public List<ResourceCost> BaseCost = new List<ResourceCost>
        {
            new ResourceCost { ResourceType = ResourceType.Wood, Amount = 1 },
            new ResourceCost { ResourceType = ResourceType.Feathers, Amount = 1 }
        };

        [Tooltip("Arrowhead material, first affordable entry wins.")]
        public List<ResourceCost> TipOptions = new List<ResourceCost>
        {
            new ResourceCost { ResourceType = ResourceType.Stone, Amount = 1 },
            new ResourceCost { ResourceType = ResourceType.Iron, Amount = 1 }
        };

        [Min(1)] public int ArrowsPerCraft = 5;
        [Min(0.1f)] public float CraftDuration = 1.5f;
    }

    [System.Serializable]
    public class ResourceCost
    {
        public ResourceType ResourceType;
        [Min(0)] public int Amount;
    }
}
