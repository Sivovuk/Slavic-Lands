using System.Collections.Generic;
using Gameplay.Resources;
using UnityEngine;

namespace Data.Shrines
{
    /// <summary>
    /// One Slavic shrine (Phase 7): who it belongs to, what it asks as a sacrifice and the temporary blessing it grants.
    /// Assets live in Resources/Shrines so a saved blessing can be found again by <see cref="Id"/>.
    /// Every multiplier is 1 = no change.
    /// </summary>
    [CreateAssetMenu(fileName = "Shrine", menuName = "Slavic Lands/Shrine")]
    public class ShrineSO : ScriptableObject
    {
        /// <summary>A sacrifice the shrine accepts. Any single option is enough.</summary>
        [System.Serializable]
        public class SacrificeOption
        {
            public List<SacrificeCost> Costs = new List<SacrificeCost>();
        }

        [System.Serializable]
        public class SacrificeCost
        {
            public ResourceType ResourceType;
            [Min(1)] public int Amount = 1;
        }

        [Header("Identity")]
        [Tooltip("Stable id used by the save file. Do not change after release.")]
        public string Id = "wolf";
        public string ShrineName = "Svetilište Vuka";
        public string DeityName = "Dažbog";
        [TextArea] public string BlessingDescription = "+25% štete hladnim oružjem, Zamah se brže puni.";
        public Color Color = new Color(1f, 0.75f, 0.3f);

        [Header("Sacrifice")]
        public List<SacrificeOption> Sacrifices = new List<SacrificeOption>();

        [Header("Blessing")]
        [Min(10f)] public float DurationSeconds = 360f;

        [Tooltip("War axe, Slash and Shield Bash damage.")]
        public float MeleeDamageMultiplier = 1f;
        public float SlashCooldownMultiplier = 1f;
        public float MaxHealthMultiplier = 1f;
        [Tooltip("Stamina spent per blocked point of damage.")]
        public float BlockStaminaMultiplier = 1f;
        public float BowDamageMultiplier = 1f;
        [Tooltip("Time between bow shots.")]
        public float BowCooldownMultiplier = 1f;
        [Tooltip("Extra (lightning) damage on Piercing Arrow.")]
        public float PiercingArrowMultiplier = 1f;
        public float StaminaRegenMultiplier = 1f;
        [Tooltip("Passive HP regeneration speed.")]
        public float HealthRegenMultiplier = 1f;
        public float DashCostMultiplier = 1f;

        private static Dictionary<string, ShrineSO> _byId;

        /// <summary>Finds a shrine asset in Resources/Shrines by its id (null if missing).</summary>
        public static ShrineSO FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, ShrineSO>();
                foreach (var shrine in Resources.LoadAll<ShrineSO>("Shrines"))
                    if (shrine != null && !string.IsNullOrEmpty(shrine.Id))
                        _byId[shrine.Id] = shrine;
            }

            return _byId.TryGetValue(id, out var found) ? found : null;
        }

        /// <summary>Readable list of the accepted sacrifices, e.g. "2 Vučja koža ili 3 Sirovo meso".</summary>
        public string DescribeSacrifices()
        {
            var options = new List<string>();
            foreach (var option in Sacrifices)
            {
                var parts = new List<string>();
                foreach (var cost in option.Costs)
                    parts.Add($"{cost.Amount} {ResourceNames.GetDisplayName(cost.ResourceType)}");
                if (parts.Count > 0) options.Add(string.Join(" + ", parts));
            }

            return string.Join(" ili ", options);
        }
    }
}
