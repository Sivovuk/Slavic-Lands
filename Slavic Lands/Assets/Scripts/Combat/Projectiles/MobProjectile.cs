using Core.Combat;
using Core.Interfaces;
using Gameplay.Player;
using UI.Runtime;
using UnityEngine;

namespace Combat.Projectiles
{
    /// <summary>
    /// Simple projectile fired by dungeon mobs (Rusalka, Milosnica). Built at runtime, no prefab needed.
    /// Hits the player through <see cref="IHittable"/> with itself as the source, so it can be blocked
    /// with the shield or dodged with the dash. Optional slow is applied only if the hit actually landed.
    /// </summary>
    public class MobProjectile : MonoBehaviour
    {
        private float _damage;
        private float _knockback;
        private float _slowMultiplier = 1f;
        private float _slowDuration;
        private GameObject _owner;
        private float _destroyAt;
        private bool _done;

        public static MobProjectile Spawn(Vector2 position, Vector2 direction, float speed, float damage, GameObject owner,
            Color color, float size = 0.3f, float slowMultiplier = 1f, float slowDuration = 0f, float knockback = 2f,
            float lifetime = 5f)
        {
            var go = new GameObject("MobProjectile");
            go.transform.position = position;
            go.transform.localScale = new Vector3(size, size, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeUIFactory.WhiteSprite;
            sr.color = color;
            sr.sortingOrder = 9;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.linearVelocity = direction.normalized * speed;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle + 45f);

            var projectile = go.AddComponent<MobProjectile>();
            projectile._damage = damage;
            projectile._owner = owner;
            projectile._knockback = knockback;
            projectile._slowMultiplier = slowMultiplier;
            projectile._slowDuration = slowDuration;
            projectile._destroyAt = Time.time + lifetime;
            return projectile;
        }

        private void Update()
        {
            if (Time.time >= _destroyAt) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done) return;
            if (_owner != null && (other.gameObject == _owner || other.transform.IsChildOf(_owner.transform))) return;

            if (other.CompareTag("Player"))
            {
                var hittable = other.GetComponentInParent<IHittable>();
                if (hittable == null) return;

                _done = true;
                hittable.ReceiveHit(HitInfo.FromSource(_damage, ToolType.None, gameObject, _knockback));

                if (_slowDuration > 0f && hittable is PlayerHealth health && health.LastHitLanded &&
                    health.TryGetComponent(out PlayerMovement movement))
                {
                    movement.ApplySlow(_slowMultiplier, _slowDuration);
                    ScreenMessageUI.Show("Usporen si!", 1f);
                }

                Destroy(gameObject);
                return;
            }

            // Solid level geometry stops it; other triggers (detection zones, pickups) are ignored.
            if (!other.isTrigger && (other.CompareTag("Ground") || other.gameObject.layer == LayerMask.NameToLayer("Ground")))
            {
                _done = true;
                Destroy(gameObject);
            }
        }
    }
}
