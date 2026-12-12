using Core.Interfaces;
using UnityEngine;

namespace Core.Combat
{
    /// <summary>
    /// Full description of a single hit. Carries the attacker position so the receiver can resolve
    /// directional mechanics (blocking, knockback direction, back-stabs in later phases).
    /// </summary>
    public struct HitInfo
    {
        public float Damage;
        public ToolType ToolType;
        public Vector2 SourcePosition;
        public bool HasSource;
        public float KnockbackForce;
        public GameObject Source;

        /// <summary>Unblockable hits (e.g. future boss grabs, falling) ignore the shield.</summary>
        public bool Unblockable;

        public static HitInfo FromSource(float damage, ToolType toolType, GameObject source, float knockback = 0f)
        {
            return new HitInfo
            {
                Damage = damage,
                ToolType = toolType,
                Source = source,
                HasSource = source != null,
                SourcePosition = source != null ? (Vector2)source.transform.position : Vector2.zero,
                KnockbackForce = knockback
            };
        }
    }

    /// <summary>
    /// Implemented by anything that wants the full <see cref="HitInfo"/> instead of the plain
    /// <see cref="IDamageable.TakeDamage"/> call. Attackers should prefer this interface when present.
    /// </summary>
    public interface IHittable
    {
        void ReceiveHit(HitInfo hit);
    }
}
