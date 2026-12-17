using System.Collections;
using System.Collections.Generic;
using Combat.Feedback;
using Combat.Projectiles;
using Core.Combat;
using Data;
using Gameplay.Player;
using UI.Runtime;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Behaviour for dungeon mobs and bosses. Stats come from the EntityBase's EntitySO
    /// (walk/run speed, damage, cooldown, detection radius, attack range).
    ///  - Melee (Drekavac, Nežit, Psoglav, Vampir): chase, short red flash (wind-up) and a lunge.
    ///  - Ranged (Rusalka, Talason, Leši): keep distance and shoot after a wind-up (optional spread / slow).
    ///  - Ranged + Hover (Milosnica, Ala): never land - only the bow reaches them (ResourceSO tool list).
    ///  - Hybrid (bosses): melee when close, ranged when far.
    /// Optional specials (all off by default): charge (Todorac), life steal (Vampir), blink behind the player (Vampir),
    /// ground slam AoE that must be dodged (Patuljak), enrage at low HP (bosses).
    /// Shield Bash stun interrupts the wind-up.
    /// </summary>
    [RequireComponent(typeof(EntityBase))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class DungeonMobAI : MonoBehaviour
    {
        public enum AttackStyle
        {
            Melee,
            Ranged,
            Hybrid
        }

        /// <summary>Which attack animation EntityAnimator should show.</summary>
        public enum AttackAnim
        {
            Melee,
            Ranged,
            Charge,
            Slam
        }

        [SerializeField] private AttackStyle _style = AttackStyle.Melee;

        [Header("Telegraph")]
        [Tooltip("Seconds the mob flashes before the attack lands - the player's window to block or dash.")]
        [SerializeField, Min(0f)] private float _windUp = 0.35f;
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.25f, 0.25f);

        [Header("Melee")]
        [SerializeField, Min(0f)] private float _lungeSpeed = 9f;
        [SerializeField, Min(0f)] private float _lungeDuration = 0.18f;
        [SerializeField, Min(0f)] private float _knockback = 5f;

        [Header("Ranged")]
        [SerializeField, Min(0f)] private float _preferredDistance = 5f;
        [SerializeField, Min(0.1f)] private float _projectileSpeed = 7f;
        [SerializeField] private Color _projectileColor = new Color(0.3f, 0.7f, 1f);
        [SerializeField, Range(0f, 1f)] private float _slowMultiplier = 1f;
        [SerializeField, Min(0f)] private float _slowDuration;
        [SerializeField, Min(1)] private int _projectileCount = 1;
        [SerializeField, Range(0f, 90f)] private float _spreadAngle = 15f;
        [SerializeField, Min(0.1f)] private float _projectileSize = 0.3f;

        [Header("Ranged art (optional, e.g. Zmaj's fireball)")]
        [Tooltip("Animation frames of the projectile, drawn facing right. Empty = coloured square.")]
        [SerializeField] private Sprite[] _projectileFrames;
        [SerializeField, Min(0.1f)] private float _projectileArtScale = 1f;
        [Tooltip("Where the projectile leaves the body (world units, x = towards the target). Used only with art.")]
        [SerializeField] private Vector2 _muzzle = new Vector2(0f, 0.5f);
        [Tooltip("Wind-up of the ranged attack. 0 = same as the melee wind-up.")]
        [SerializeField, Min(0f)] private float _rangedWindUp;

        [Header("Hover (never lands)")]
        [SerializeField] private bool _hover;
        [SerializeField] private float _hoverHeight = 4f;
        [SerializeField] private float _bobAmplitude = 0.35f;
        [SerializeField] private float _bobSpeed = 2f;

        [Header("Special: charge")]
        [Tooltip("0 = off. Rushes at the player from mid range.")]
        [SerializeField, Min(0f)] private float _chargeSpeed;
        [SerializeField, Min(0f)] private float _chargeMinDistance = 3f;
        [SerializeField, Min(0f)] private float _chargeDuration = 0.7f;

        [Header("Special: life steal / blink")]
        [SerializeField, Range(0f, 2f)] private float _lifeSteal;
        [SerializeField, Range(0f, 1f)] private float _blinkChance;

        [Header("Special: ground slam (boss)")]
        [Tooltip("0 = off. Every few attacks: long wind-up, then an unblockable shockwave in this radius - dash out!")]
        [SerializeField, Min(0f)] private float _slamRadius;
        [SerializeField, Min(1)] private int _slamEvery = 3;
        [SerializeField, Min(0f)] private float _slamDamageMultiplier = 1.5f;

        [Header("Special: enrage")]
        [Tooltip("0 = off. Below this HP fraction attacks come faster.")]
        [SerializeField, Range(0f, 1f)] private float _enrageBelow;
        [SerializeField, Range(0.2f, 1f)] private float _enrageCooldownMultiplier = 0.65f;

        [Header("Wander")]
        [SerializeField] private float _wanderRange = 3f;
        [SerializeField] private bool _spriteFacesRight = true;

        private EntityBase _entity;
        private Rigidbody2D _rb;
        private SpriteRenderer[] _renderers;
        private readonly List<Color> _baseColors = new List<Color>();

        private float _walkSpeed = 1.5f;
        private float _runSpeed = 3f;
        private float _damage = 2f;
        private float _cooldown = 1.5f;
        private float _detection = 6f;
        private float _range = 1.2f;

        private Transform _target;
        private float _nextAttackTime;
        private bool _busy;
        private float _lungeVelocity;
        private Coroutine _attackRoutine;
        private int _attackCounter;
        private bool _enraged;
        private AttackTelegraph _telegraph;
        private SpriteRenderer _muzzleCharge;
        private Color _currentTelegraphColor = new Color(1f, 0.25f, 0.25f);

        private float _homeX;
        private float _homeY;
        private float _wanderX;
        private float _nextWanderTime;
        private float _bobOffset;

        // --- Setup (editor tool / spawners) ---
        public AttackStyle Style { get => _style; set => _style = value; }
        public float WindUp { get => _windUp; set => _windUp = value; }
        public bool Hover { get => _hover; set => _hover = value; }
        public float HoverHeight { get => _hoverHeight; set => _hoverHeight = value; }
        public float PreferredDistance { get => _preferredDistance; set => _preferredDistance = value; }
        public float ProjectileSpeed { get => _projectileSpeed; set => _projectileSpeed = value; }
        public Color ProjectileColor { get => _projectileColor; set => _projectileColor = value; }
        public float SlowMultiplier { get => _slowMultiplier; set => _slowMultiplier = value; }
        public float SlowDuration { get => _slowDuration; set => _slowDuration = value; }
        public float LungeSpeed { get => _lungeSpeed; set => _lungeSpeed = value; }
        public int ProjectileCount { get => _projectileCount; set => _projectileCount = value; }
        public float SpreadAngle { get => _spreadAngle; set => _spreadAngle = value; }
        public float ProjectileSize { get => _projectileSize; set => _projectileSize = value; }
        public float ChargeSpeed { get => _chargeSpeed; set => _chargeSpeed = value; }
        public float LifeSteal { get => _lifeSteal; set => _lifeSteal = value; }
        public float BlinkChance { get => _blinkChance; set => _blinkChance = value; }
        public float SlamRadius { get => _slamRadius; set => _slamRadius = value; }
        public int SlamEvery { get => _slamEvery; set => _slamEvery = value; }
        public float EnrageBelow { get => _enrageBelow; set => _enrageBelow = value; }
        public float Knockback { get => _knockback; set => _knockback = value; }

        public bool HasTarget => _target != null;

        /// <summary>True from the wind-up until the attack is finished (EntityAnimator plays the attack).</summary>
        public bool IsAttacking => _busy;

        public AttackAnim CurrentAttack { get; private set; }

        private void Awake()
        {
            _entity = GetComponent<EntityBase>();
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var r in _renderers) _baseColors.Add(r.color);
        }

        private void Start()
        {
            LoadStats(_entity.EntityData);

            _homeX = _wanderX = transform.position.x;
            _homeY = transform.position.y;
            _bobOffset = Random.value * Mathf.PI * 2f;
            _nextAttackTime = Time.time + Random.Range(0.3f, 1f);

            if (_hover)
            {
                _rb.gravityScale = 0f;
                _homeY += _hoverHeight;
            }
        }

        private void LoadStats(EntitySO data)
        {
            if (data == null) return;
            _walkSpeed = data.WalkSpeed > 0f ? data.WalkSpeed : _walkSpeed;
            _runSpeed = data.RunSpeed > 0f ? data.RunSpeed : _runSpeed;
            _damage = data.AttackDamage;
            _cooldown = data.AttackCooldown;
            _detection = data.DetectionRadius;
            _range = data.AttackRange;
            _wanderRange = Mathf.Max(Mathf.Abs(data.MinWalkRange), Mathf.Abs(data.MaxWalkRange), 0.5f);
        }

        private void Update()
        {
            if (_entity.IsDead) return;

            if (_entity.IsStunned && _attackRoutine != null)
                CancelAttack();

            if (!_enraged && _enrageBelow > 0f && _entity.MaxHealth > 0f && _entity.CurrentHealth / _entity.MaxHealth < _enrageBelow)
            {
                _enraged = true;
                _cooldown *= _enrageCooldownMultiplier;
                ScreenMessageUI.Show($"{_entity.KindName} je pobesneo!", 1.5f);
            }

            UpdateTarget();
        }

        private void UpdateTarget()
        {
            var player = PlayerController.Instance;
            if (player == null || (player.PlayerHealth != null && player.PlayerHealth.IsDead))
            {
                _target = null;
                return;
            }

            float distance = Vector2.Distance(transform.position, player.transform.position);
            // Aggro at detection radius, give up a bit further away.
            if (_target == null && distance <= _detection) _target = player.transform;
            else if (_target != null && distance > _detection * 1.5f) _target = null;
        }

        private void FixedUpdate()
        {
            if (_entity.IsDead) return;

            float vx;

            if (_entity.IsStunned) vx = 0f;
            else if (_busy) vx = _lungeVelocity;
            else if (_target != null) vx = Think();
            else vx = Wander();

            float vy = _rb.linearVelocity.y;
            if (_hover)
            {
                float baseY = _target != null ? Mathf.Max(_homeY - _hoverHeight, _target.position.y) + _hoverHeight : _homeY;
                float wantedY = baseY + Mathf.Sin(Time.time * _bobSpeed + _bobOffset) * _bobAmplitude;
                vy = Mathf.Clamp((wantedY - transform.position.y) * 3f, -_runSpeed, _runSpeed);
            }

            _rb.linearVelocity = new Vector2(vx, vy);
            if (Mathf.Abs(vx) > 0.05f && !_busy) Face(vx);
        }

        private float Think()
        {
            float dx = _target.position.x - transform.position.x;
            float distance = Vector2.Distance(transform.position, _target.position);
            bool ready = Time.time >= _nextAttackTime;

            switch (_style)
            {
                case AttackStyle.Melee:
                    if (ready && _chargeSpeed > 0f && distance >= _chargeMinDistance && distance <= _detection)
                        return Begin(ChargeAttack(), dx);
                    if (ready && distance <= _range)
                        return Begin(MeleeAttack(), dx);
                    return Mathf.Abs(dx) > _range * 0.8f ? Mathf.Sign(dx) * _runSpeed : 0f;

                case AttackStyle.Hybrid:
                    if (ready && distance <= _range * 1.2f)
                        return Begin(MeleeAttack(), dx);
                    if (ready && distance > _range * 2f && distance <= _detection)
                        return Begin(RangedAttack(), dx);
                    return Mathf.Abs(dx) > _range * 0.8f ? Mathf.Sign(dx) * _walkSpeed : 0f;

                default: // Ranged
                    Face(dx);
                    if (ready && distance <= _detection)
                        return Begin(RangedAttack(), dx);

                    float horizontal = Mathf.Abs(dx);
                    if (horizontal < _preferredDistance - 1f) return -Mathf.Sign(dx) * _walkSpeed;   // back off
                    if (horizontal > _preferredDistance + 1f) return Mathf.Sign(dx) * _walkSpeed;    // close in
                    return 0f;
            }
        }

        private float Begin(IEnumerator routine, float dx)
        {
            Face(dx);
            _attackRoutine = StartCoroutine(routine);
            return 0f;
        }

        private float Wander()
        {
            if (Time.time >= _nextWanderTime)
            {
                _wanderX = _homeX + Random.Range(-_wanderRange, _wanderRange);
                _nextWanderTime = Time.time + Random.Range(2f, 4f);
            }

            float dx = _wanderX - transform.position.x;
            return Mathf.Abs(dx) > 0.2f ? Mathf.Sign(dx) * _walkSpeed : 0f;
        }

        // --- ATTACKS ---

        private IEnumerator MeleeAttack()
        {
            _busy = true;
            _lungeVelocity = 0f;
            _attackCounter++;

            bool slam = _slamRadius > 0f && _attackCounter % Mathf.Max(1, _slamEvery) == 0;
            CurrentAttack = slam ? AttackAnim.Slam : AttackAnim.Melee;
            if (slam)
            {
                yield return Telegraph(_windUp * 1.8f, AttackTelegraph.Kind.Unblockable, _slamRadius);
                Slam();
                FinishAttack();
                yield break;
            }

            // Vampir: sometimes appears behind the player before striking.
            if (_blinkChance > 0f && _target != null && Random.value < _blinkChance)
                BlinkBehindTarget();

            yield return Telegraph(_windUp, AttackTelegraph.Kind.Melee);

            float dir = _target != null ? Mathf.Sign(_target.position.x - transform.position.x) : FacingSign();
            Face(dir);
            _lungeVelocity = dir * _lungeSpeed;

            yield return HitDuring(_lungeDuration, _range + 0.3f, _damage);
            FinishAttack();
        }

        private IEnumerator ChargeAttack()
        {
            _busy = true;
            _lungeVelocity = 0f;
            CurrentAttack = AttackAnim.Charge;

            float chargeDir = _target != null ? Mathf.Sign(_target.position.x - transform.position.x) : FacingSign();
            yield return Telegraph(_windUp * 1.3f, AttackTelegraph.Kind.Charge, 0f, chargeDir);

            float dir = _target != null ? Mathf.Sign(_target.position.x - transform.position.x) : FacingSign();
            Face(dir);
            _lungeVelocity = dir * _chargeSpeed;

            yield return HitDuring(_chargeDuration, _range + 0.4f, _damage * 1.3f);
            FinishAttack();
        }

        /// <summary>Keeps the current lunge velocity for duration and hits the target once if it gets in reach.</summary>
        private IEnumerator HitDuring(float duration, float reach, float damage)
        {
            bool hitDone = false;
            float end = Time.time + duration;
            while (Time.time < end)
            {
                if (!hitDone && _target != null && Vector2.Distance(transform.position, _target.position) <= reach)
                {
                    hitDone = true;
                    DealHit(damage, _knockback, false);
                    _lungeVelocity *= 0.2f;
                }

                yield return new WaitForFixedUpdate();
            }
        }

        private void DealHit(float damage, float knockback, bool unblockable)
        {
            if (_target == null || !_target.TryGetComponent(out IHittable hittable)) return;

            var hit = HitInfo.FromSource(damage, Core.Interfaces.ToolType.BattleAxe, gameObject, knockback);
            hit.Unblockable = unblockable;
            hittable.ReceiveHit(hit);

            if (_lifeSteal > 0f && hittable is PlayerHealth health && health.LastHitLanded)
                _entity.Heal(damage * _lifeSteal);
        }

        private void Slam()
        {
            StartCoroutine(Shockwave());
            GameAudio.AudioManager.Play(GameAudio.SoundId.Slam, transform.position);
            CombatFeedback.Shake(0.45f);
            if (_target != null && Vector2.Distance(transform.position, _target.position) <= _slamRadius)
                DealHit(_damage * _slamDamageMultiplier, _knockback * 2f, true);
        }

        private IEnumerator Shockwave()
        {
            var ring = new GameObject("Shockwave").AddComponent<SpriteRenderer>();
            ring.transform.position = transform.position;
            ring.sprite = RuntimeUIFactory.WhiteSprite;
            ring.sortingOrder = 3;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float k = t / 0.35f;
                ring.transform.localScale = new Vector3(_slamRadius * 2f * k, 0.25f, 1f);
                ring.color = new Color(1f, 0.6f, 0.2f, 0.7f * (1f - k));
                yield return null;
            }

            Destroy(ring.gameObject);
        }

        private void BlinkBehindTarget()
        {
            var movement = _target.GetComponent<PlayerMovement>();
            float facing = movement != null ? movement.FacingDirection : 1f;
            var pos = transform.position;
            pos.x = _target.position.x - facing * 1.2f;
            transform.position = pos;
            Face(_target.position.x - pos.x);
        }

        private IEnumerator RangedAttack()
        {
            _busy = true;
            _lungeVelocity = 0f;
            CurrentAttack = AttackAnim.Ranged;

            yield return Telegraph(_rangedWindUp > 0f ? _rangedWindUp : _windUp, AttackTelegraph.Kind.Ranged);

            if (_target != null)
            {
                Vector2 from = HasProjectileArt ? MuzzlePosition() : (Vector2)transform.position + Vector2.up * 0.5f;
                Vector2 aim = ((Vector2)_target.position + Vector2.up * 0.6f) - from;
                // A long neck can reach past a close target: never shoot backwards or straight down.
                if (HasProjectileArt) aim.x = FacingSign() * Mathf.Max(1.5f, aim.x * FacingSign());
                int count = Mathf.Max(1, _projectileCount);
                GameAudio.AudioManager.Play(GameAudio.SoundId.MobShot, transform.position);
                for (int i = 0; i < count; i++)
                {
                    float angle = count == 1 ? 0f : Mathf.Lerp(-_spreadAngle, _spreadAngle, i / (float)(count - 1));
                    Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;
                    var projectile = MobProjectile.Spawn(from, dir, _projectileSpeed, _damage, gameObject, _projectileColor,
                        _projectileSize, _slowMultiplier, _slowDuration);
                    if (HasProjectileArt) projectile.SetArt(_projectileFrames, _projectileArtScale, MuzzleSortingOrder);
                }
            }

            FinishAttack();
        }

        /// <summary>
        /// Wind-up warning (Phase 5): body flashes in the telegraph colour and an AttackTelegraph shows what is coming
        /// (red = block / dash, blue = projectile, orange = unblockable area - get out).
        /// </summary>
        private IEnumerator Telegraph(float duration, AttackTelegraph.Kind kind, float radius = 0f, float direction = 0f)
        {
            if (duration <= 0f) yield break;
            _telegraph ??= AttackTelegraph.For(gameObject);
            _telegraph.Show(kind, duration, radius, direction);
            _currentTelegraphColor = kind is AttackTelegraph.Kind.Melee or AttackTelegraph.Kind.Charge
                ? _telegraphColor
                : AttackTelegraph.ColorOf(kind);

            bool charging = kind == AttackTelegraph.Kind.Ranged && HasProjectileArt;
            if (charging) _currentTelegraphColor = _projectileColor; // the body glows like the fire it is about to spit

            // Body blinks faster towards the hit.
            float end = Time.time + duration;
            while (Time.time < end)
            {
                float left = end - Time.time;
                float rate = Mathf.Lerp(22f, 8f, Mathf.Clamp01(left / Mathf.Max(0.01f, duration)));
                SetTint(Mathf.Sin(Time.time * rate) > -0.3f);
                if (charging) ShowMuzzleCharge(1f - Mathf.Clamp01(left / Mathf.Max(0.01f, duration)));
                yield return null;
            }

            SetTint(false);
            HideMuzzleCharge();
            _telegraph.Hide();
        }

        // --- PROJECTILE ART (fireball growing in the mouth during the wind-up) ---

        private bool HasProjectileArt => _projectileFrames != null && _projectileFrames.Length > 0;

        private int MuzzleSortingOrder => (_renderers.Length > 0 && _renderers[0] != null ? HighestSortingOrder() : 8) + 1;

        private int HighestSortingOrder()
        {
            int highest = int.MinValue;
            foreach (var r in _renderers)
                if (r != null) highest = Mathf.Max(highest, r.sortingOrder);
            return highest;
        }

        private Vector2 MuzzlePosition() =>
            (Vector2)transform.position + new Vector2(_muzzle.x * FacingSign(), _muzzle.y);

        private void ShowMuzzleCharge(float progress)
        {
            if (_muzzleCharge == null)
            {
                _muzzleCharge = new GameObject("MuzzleCharge").AddComponent<SpriteRenderer>();
                _muzzleCharge.sortingOrder = MuzzleSortingOrder;
            }

            float facing = FacingSign();
            float size = _projectileArtScale * Mathf.Lerp(0.25f, 1.3f, progress) * (1f + Mathf.Sin(Time.time * 30f) * 0.08f);
            _muzzleCharge.gameObject.SetActive(true);
            _muzzleCharge.sprite = _projectileFrames[(int)(Time.time * 12f) % _projectileFrames.Length];
            _muzzleCharge.flipX = facing < 0f;
            _muzzleCharge.transform.position = MuzzlePosition();
            _muzzleCharge.transform.localScale = new Vector3(size, size, 1f);
        }

        private void HideMuzzleCharge()
        {
            if (_muzzleCharge != null) _muzzleCharge.gameObject.SetActive(false);
        }

        private void OnDisable() => HideMuzzleCharge();

        private void OnDestroy()
        {
            if (_muzzleCharge != null) Destroy(_muzzleCharge.gameObject);
        }

        private void FinishAttack()
        {
            _busy = false;
            _lungeVelocity = 0f;
            _attackRoutine = null;
            _nextAttackTime = Time.time + _cooldown;
        }

        private void CancelAttack()
        {
            StopCoroutine(_attackRoutine);
            SetTint(false);
            HideMuzzleCharge();
            if (_telegraph != null) _telegraph.Hide();
            FinishAttack();
        }

        // --- VISUALS ---

        private void SetTint(bool on)
        {
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null)
                    _renderers[i].color = on ? Color.Lerp(_baseColors[i], _currentTelegraphColor, 0.75f) : _baseColors[i];
        }

        private float FacingSign()
        {
            foreach (var r in _renderers)
                if (r != null) return (r.flipX ^ _spriteFacesRight) ? 1f : -1f;
            return 1f;
        }

        private void Face(float direction)
        {
            if (Mathf.Approximately(direction, 0f)) return;
            bool flip = _spriteFacesRight ? direction < 0f : direction > 0f;
            foreach (var r in _renderers)
                if (r != null) r.flipX = flip;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _detection);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _range);
            if (_style != AttackStyle.Melee)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, _preferredDistance);
            }

            if (_slamRadius > 0f)
            {
                Gizmos.color = new Color(1f, 0.5f, 0f);
                Gizmos.DrawWireSphere(transform.position, _slamRadius);
            }
        }
    }
}
