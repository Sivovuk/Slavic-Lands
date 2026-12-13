using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Drives the sprite Animator of an animal or mob from what the entity is doing.
    /// The controller has plain states without transitions (built by the art setup tool):
    /// Idle, Walk, Run, Attack, AttackRanged, AttackCharge, AttackSlam, Death. Missing states fall back
    /// (Run -> Walk -> Idle, any Attack* -> Attack -> Idle), so a kind with only an idle frame still works.
    /// Facing: DungeonMobAI flips its own renderers; for animals this component flips the body by movement.
    /// On death the body is detached from the entity (which is destroyed) and left as a corpse that plays
    /// the Death state, or simply fades out when there is none.
    /// </summary>
    [DisallowMultipleComponent]
    public class EntityAnimator : MonoBehaviour
    {
        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int WalkState = Animator.StringToHash("Walk");
        private static readonly int RunState = Animator.StringToHash("Run");
        private static readonly int AttackState = Animator.StringToHash("Attack");
        private static readonly int AttackRangedState = Animator.StringToHash("AttackRanged");
        private static readonly int AttackChargeState = Animator.StringToHash("AttackCharge");
        private static readonly int AttackSlamState = Animator.StringToHash("AttackSlam");
        private static readonly int DeathState = Animator.StringToHash("Death");

        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private Animator _animator;

        [Tooltip("Which way the art looks. Turn off if the entity walks backwards.")]
        [SerializeField] private bool _spriteFacesRight = true;

        [Tooltip("Horizontal speed (units/s) below which the entity counts as standing.")]
        [SerializeField, Min(0f)] private float _moveThreshold = 0.15f;

        [Tooltip("Seconds an animal keeps the attack pose after a bite / swipe starts.")]
        [SerializeField, Min(0f)] private float _attackPose = 0.6f;

        [Tooltip("Without an AI that says chase / flee (villagers), faster than this (units/s) plays Run.")]
        [SerializeField, Min(0f)] private float _runSpeed = 2.5f;

        [Tooltip("Seconds the corpse stays after the death animation, then fades.")]
        [SerializeField, Min(0f)] private float _corpseLinger = 1.2f;

        private EntityBase _entity;
        private EntityAttack _attack;
        private DungeonMobAI _mob;

        private Vector3 _lastPosition;
        private float _speed;
        private float _attackUntil;
        private int _current;
        private bool _wasAttacking;
        private int _workState;

        public SpriteRenderer Body => _body;

        public bool SpriteFacesRight
        {
            get => _spriteFacesRight;
            set => _spriteFacesRight = value;
        }

        /// <summary>
        /// State played instead of Idle while standing (villager jobs: Cutting, Mining, Smithing, Cooking).
        /// Returns false when the controller has no such state.
        /// </summary>
        public bool SetWorkState(string state)
        {
            if (_animator == null && _body != null) _animator = _body.GetComponent<Animator>();
            int hash = string.IsNullOrEmpty(state) ? 0 : Animator.StringToHash(state);
            bool exists = hash != 0 && _animator != null && _animator.runtimeAnimatorController != null && _animator.HasState(0, hash);
            _workState = exists ? hash : 0;
            return exists;
        }

        private void Awake()
        {
            _entity = GetComponent<EntityBase>();
            _attack = GetComponent<EntityAttack>();
            _mob = GetComponent<DungeonMobAI>();
            if (_animator == null && _body != null) _animator = _body.GetComponent<Animator>();
            _lastPosition = transform.position;
        }

        private void OnEnable()
        {
            if (_entity != null) _entity.OnDeath += HandleDeath;
            if (_attack != null) _attack.OnStartAttacking += HandleAnimalAttack;
        }

        private void OnDisable()
        {
            if (_entity != null) _entity.OnDeath -= HandleDeath;
            if (_attack != null) _attack.OnStartAttacking -= HandleAnimalAttack;
        }

        private void HandleAnimalAttack(bool started)
        {
            if (started) _attackUntil = Time.time + _attackPose;
        }

        private void LateUpdate()
        {
            if (_body == null || (_entity != null && _entity.IsDead)) return;

            float dt = Time.deltaTime;
            float dx = transform.position.x - _lastPosition.x;
            _lastPosition = transform.position;
            if (dt > 0f) _speed = Mathf.Lerp(_speed, Mathf.Abs(dx) / dt, 0.35f);

            bool attacking = IsAttacking();

            // DungeonMobAI faces its renderers itself; animals are faced here.
            if (_mob == null)
            {
                if (attacking && _attack != null && _attack.Target != null)
                    Face(_attack.Target.position.x - transform.position.x);
                else if (Mathf.Abs(dx) > 0.0005f)
                    Face(dx);
            }

            Play(PickState(attacking), attacking && !_wasAttacking);
            _wasAttacking = attacking;
        }

        private bool IsAttacking()
        {
            if (_mob != null) return _mob.IsAttacking;
            return Time.time < _attackUntil || (_attack != null && _attack.IsWindingUp);
        }

        private int PickState(bool attacking)
        {
            if (attacking)
            {
                if (_mob == null) return AttackState;
                return _mob.CurrentAttack switch
                {
                    DungeonMobAI.AttackAnim.Ranged => AttackRangedState,
                    DungeonMobAI.AttackAnim.Charge => AttackChargeState,
                    DungeonMobAI.AttackAnim.Slam => AttackSlamState,
                    _ => AttackState
                };
            }

            if (_speed < _moveThreshold) return _workState != 0 ? _workState : IdleState;

            bool run;
            if (_mob != null)
            {
                float walk = _entity != null && _entity.EntityData != null ? _entity.EntityData.WalkSpeed : 1.5f;
                run = _speed > walk * 1.25f;
            }
            else if (_attack != null)
            {
                run = _attack.IsChasing || _attack.IsFleeing;
            }
            else
            {
                run = _speed > _runSpeed;
            }

            return run ? RunState : WalkState;
        }

        private int Resolve(int state)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return 0;
            if (_animator.HasState(0, state)) return state;

            if (state == AttackRangedState || state == AttackChargeState || state == AttackSlamState)
                return Resolve(state == AttackChargeState && _animator.HasState(0, RunState) ? RunState : AttackState);
            if (state == RunState) return Resolve(WalkState);
            if (state == WalkState || state == AttackState) return Resolve(IdleState);
            return _animator.HasState(0, IdleState) ? IdleState : 0;
        }

        private void Play(int state, bool restart)
        {
            int resolved = Resolve(state);
            if (resolved == 0 || !_animator.isActiveAndEnabled) return;
            if (resolved == _current && !restart) return;

            _animator.Play(resolved, 0, 0f);
            _current = resolved;
        }

        private void Face(float direction)
        {
            if (Mathf.Approximately(direction, 0f)) return;
            _body.flipX = _spriteFacesRight ? direction < 0f : direction > 0f;
        }

        /// <summary>The entity object is destroyed right after OnDeath - the body lives on as a corpse.</summary>
        private void HandleDeath()
        {
            if (_body == null) return;

            var corpse = _body.gameObject;
            corpse.transform.SetParent(null, true);

            // Telegraph tint must not stay on the corpse.
            var c = _body.color;
            _body.color = new Color(1f, 1f, 1f, c.a);

            float deathLength = 0f;
            if (_animator != null && _animator.runtimeAnimatorController != null && _animator.HasState(0, DeathState))
            {
                _animator.Play(DeathState, 0, 0f);
                foreach (var clip in _animator.runtimeAnimatorController.animationClips)
                    if (clip != null && clip.name.EndsWith("_Death")) deathLength = clip.length;
            }
            else if (_animator != null)
            {
                _animator.enabled = false; // freeze the last frame
            }

            corpse.AddComponent<EntityCorpse>().Begin(deathLength + _corpseLinger, 0.8f);
            _body = null;
        }
    }
}
