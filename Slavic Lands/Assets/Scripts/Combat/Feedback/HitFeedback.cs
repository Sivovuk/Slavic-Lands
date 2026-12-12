using System.Collections.Generic;
using Core.Interfaces;
using Gameplay.Player;
using UnityEngine;

namespace Combat.Feedback
{
    /// <summary>
    /// Decides how strong the feedback for a hit is (Phase 5). Gameplay code only reports what happened.
    /// Tuning lives here: hit-stop lengths, shake trauma, particle counts.
    /// </summary>
    public static class HitFeedback
    {
        private static readonly Dictionary<Component, float> LastImmune = new Dictionary<Component, float>();

        public static bool IsHeavy(ToolType tool) =>
            tool is ToolType.Slashed or ToolType.ShieldBash or ToolType.PiercingArrow;

        /// <summary>The player damaged an enemy / animal.</summary>
        public static void EntityHit(Component target, float damage, ToolType tool, bool killed, bool isBoss)
        {
            Bounds b = BoundsOf(target);
            Vector2 away = AwayFromPlayer(b.center);
            bool heavy = IsHeavy(tool);

            CombatFeedback.Number(new Vector3(b.center.x, b.max.y + 0.2f, 0f), damage,
                heavy || killed ? DamageNumberStyle.Heavy : DamageNumberStyle.Normal);
            CombatFeedback.Burst(b.center, ParticleKind.Blood, heavy ? 14 : 7, away + Vector2.up * 0.4f);
            GameAudio.AudioManager.Play(GameAudio.SoundId.HitFlesh, b.center, heavy ? 1f : 0.8f, heavy ? 0.85f : 1f);

            if (killed)
            {
                GameAudio.AudioManager.Play(GameAudio.SoundId.EnemyDeath, b.center);
                if (target.TryGetComponent(out Entities.EntityBase entity))
                    GameAudio.AudioManager.PlayCry(entity.KindName, b.center, entity, 0f, isBoss ? 1f : 0.6f);
                CombatFeedback.Burst(new Vector3(b.center.x, b.min.y + 0.1f, 0f), ParticleKind.Dust, isBoss ? 30 : 10, Vector2.up);
                CombatFeedback.HitStop(isBoss ? 0.3f : 0.09f);
                CombatFeedback.Shake(isBoss ? 0.9f : 0.3f);
            }
            else if (heavy)
            {
                CombatFeedback.HitStop(0.07f);
                CombatFeedback.Shake(0.25f);
            }
            else
            {
                CombatFeedback.HitStop(0.025f);
                CombatFeedback.Shake(0.08f);
            }
        }

        /// <summary>The weapon can't hurt this target (e.g. axe vs a flying Milosnica). Throttled per target.</summary>
        public static void Immune(Component target)
        {
            if (LastImmune.TryGetValue(target, out float last) && Time.time - last < 0.6f) return;
            if (LastImmune.Count > 128) LastImmune.Clear();   // forget destroyed mobs
            LastImmune[target] = Time.time;

            Bounds b = BoundsOf(target);
            CombatFeedback.Number(new Vector3(b.center.x, b.max.y + 0.2f, 0f), 0f, DamageNumberStyle.Immune);
            CombatFeedback.Burst(b.center, ParticleKind.Sparks, 4, AwayFromPlayer(b.center));
            GameAudio.AudioManager.Play(GameAudio.SoundId.Immune, b.center);
        }

        /// <summary>Tree / rock hit with the right tool.</summary>
        public static void ResourceHit(Component target, bool wood, bool broke)
        {
            Bounds b = BoundsOf(target);
            var player = PlayerController.Instance;
            // Chips fly from the side the player is hitting, at roughly hand height.
            float y = player != null ? Mathf.Clamp(player.transform.position.y + 0.8f, b.min.y + 0.2f, b.max.y) : b.center.y;
            float x = player != null ? Mathf.Clamp(player.transform.position.x, b.min.x, b.max.x) : b.center.x;
            var point = new Vector3(x, y, 0f);
            Vector2 away = player != null ? new Vector2(Mathf.Sign(player.transform.position.x - b.center.x), 0.6f) : Vector2.up;

            CombatFeedback.Burst(point, wood ? ParticleKind.WoodChips : ParticleKind.StoneChips, 6, away);
            if (!wood) CombatFeedback.Burst(point, ParticleKind.Sparks, 3, away);
            GameAudio.AudioManager.Play(wood ? GameAudio.SoundId.Chop : GameAudio.SoundId.Mine, point);
            if (broke) GameAudio.AudioManager.Play(wood ? GameAudio.SoundId.TreeFall : GameAudio.SoundId.RockBreak, b.center);

            if (broke)
            {
                CombatFeedback.Burst(new Vector3(b.center.x, b.min.y + 0.2f, 0f), ParticleKind.Dust, 14, Vector2.up);
                CombatFeedback.Shake(0.2f);
            }
            else
            {
                CombatFeedback.Shake(0.05f);
            }
        }

        public static Bounds BoundsOf(Component target)
        {
            if (target.TryGetComponent(out Collider2D col) && col.enabled) return col.bounds;
            var sr = target.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) return sr.bounds;
            return new Bounds(target.transform.position + Vector3.up * 0.5f, Vector3.one);
        }

        private static Vector2 AwayFromPlayer(Vector3 point)
        {
            var player = PlayerController.Instance;
            if (player == null) return Vector2.up;
            return new Vector2(Mathf.Sign(point.x - player.transform.position.x), 0.3f);
        }
    }
}
