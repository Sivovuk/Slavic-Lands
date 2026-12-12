using UnityEngine;

namespace Core.Interfaces
{
    public interface IDamageable
    {
        void TakeDamage(float amount, ToolType toolType);
        void ApplyKnockback(Vector2 direction, float force);
        bool IsDead { get; }
    }
    
    [System.Serializable]
    public enum ToolType
    {
        None = 0,
        Axe = 1,
        Pickaxe = 2,
        BattleAxe = 3,
        Bow = 4,
        Slashed = 5,
        ShieldBash = 6,
        PiercingArrow = 7
    }

    public static class ToolTypeExtensions
    {
        /// <summary>
        /// Maps an ability to the weapon it is performed with (Slash/Shield Bash -> war axe + shield,
        /// Piercing Arrow -> bow). Used for "which tools can damage this target" checks.
        /// </summary>
        public static ToolType GetBaseTool(this ToolType toolType)
        {
            switch (toolType)
            {
                case ToolType.Slashed:
                case ToolType.ShieldBash:
                    return ToolType.BattleAxe;
                case ToolType.PiercingArrow:
                    return ToolType.Bow;
                default:
                    return toolType;
            }
        }

        public static bool IsAbility(this ToolType toolType) =>
            toolType == ToolType.Slashed || toolType == ToolType.ShieldBash || toolType == ToolType.PiercingArrow;

        /// <summary>True if the list accepts this tool directly or through its base weapon.</summary>
        public static bool IsAcceptedBy(this ToolType toolType, System.Collections.Generic.ICollection<ToolType> accepted)
        {
            if (accepted == null) return false;
            return accepted.Contains(toolType) || accepted.Contains(toolType.GetBaseTool());
        }
    }
}