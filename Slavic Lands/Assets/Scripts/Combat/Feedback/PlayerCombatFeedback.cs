using Core.Combat;
using Gameplay.Player;
using UnityEngine;

namespace Combat.Feedback
{
    /// <summary>
    /// Player-side combat feedback (Phase 5): sparks on the shield, "BLOK", a heavier jolt on guard break,
    /// red damage numbers, blood and shake when hurt. Added automatically by PlayerController.
    /// </summary>
    public class PlayerCombatFeedback : MonoBehaviour
    {
        private PlayerHealth _health;
        private PlayerBlock _block;
        private PlayerMovement _movement;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _block = GetComponent<PlayerBlock>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnDamaged += HandleDamaged;
                _health.OnBlocked += HandleFullBlock;
                _health.OnShieldHit += HandleShieldHit;
                _health.OnDeath += HandleDeath;
            }

            if (_block != null) _block.OnGuardBroken += HandleGuardBreak;
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandleDamaged;
                _health.OnBlocked -= HandleFullBlock;
                _health.OnShieldHit -= HandleShieldHit;
                _health.OnDeath -= HandleDeath;
            }

            if (_block != null) _block.OnGuardBroken -= HandleGuardBreak;
        }

        private float Facing => _movement != null ? _movement.FacingDirection : 1f;

        private Vector3 ShieldPoint => transform.position + new Vector3(Facing * 0.55f, 0.9f, 0f);

        private Vector3 HeadPoint
        {
            get
            {
                var b = HitFeedback.BoundsOf(this);
                return new Vector3(b.center.x, b.max.y + 0.25f, 0f);
            }
        }

        private void HandleShieldHit(HitInfo hit)
        {
            CombatFeedback.Burst(ShieldPoint, ParticleKind.Sparks, 10, new Vector2(Facing, 0.5f));
            GameAudio.AudioManager.Play(GameAudio.SoundId.Block);
        }

        private void HandleFullBlock(HitInfo hit)
        {
            CombatFeedback.Number(HeadPoint, 0f, DamageNumberStyle.Blocked);
            CombatFeedback.HitStop(0.04f);
            CombatFeedback.Shake(0.12f);
        }

        private void HandleGuardBreak()
        {
            CombatFeedback.Burst(ShieldPoint, ParticleKind.Sparks, 24, new Vector2(Facing, 0.8f));
            GameAudio.AudioManager.Play(GameAudio.SoundId.GuardBreak);
            CombatFeedback.HitStop(0.12f);
            CombatFeedback.Shake(0.5f);
        }

        private void HandleDamaged(HitInfo hit)
        {
            if (hit.Damage <= 0f) return;

            float share = _health.MaxHealth > 0f ? hit.Damage / _health.MaxHealth : 0.1f;
            Vector2 away = hit.HasSource ? new Vector2(Mathf.Sign(transform.position.x - hit.SourcePosition.x), 0.4f) : Vector2.up;

            CombatFeedback.Number(HeadPoint, hit.Damage, DamageNumberStyle.PlayerHurt);
            GameAudio.AudioManager.Play(GameAudio.SoundId.PlayerHurt);
            CombatFeedback.Burst(transform.position + Vector3.up * 0.9f, ParticleKind.Blood, share > 0.12f ? 12 : 6, away);
            CombatFeedback.Shake(Mathf.Clamp(0.15f + share * 1.5f, 0.15f, 0.6f));
            if (share > 0.12f) CombatFeedback.HitStop(0.06f);
        }

        private void HandleDeath()
        {
            CombatFeedback.Burst(transform.position + Vector3.up * 0.9f, ParticleKind.Blood, 25, Vector2.up);
            GameAudio.AudioManager.Play(GameAudio.SoundId.PlayerDeath);
            CombatFeedback.HitStop(0.25f);
            CombatFeedback.Shake(0.7f);
        }
    }
}
