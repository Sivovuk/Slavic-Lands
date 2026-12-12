using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Animal movement. Ground animals use the base wander/chase/flee logic.
    /// Flying animals (Eagle) ignore gravity and glide at their spawn height with a gentle bob.
    /// </summary>
    public class AnimalMovement : EntityMovement
    {
        [Header("Flying")]
        [SerializeField] private bool _isFlying;
        [SerializeField] private float _bobAmplitude = 0.35f;
        [SerializeField] private float _bobSpeed = 2f;

        private float _baseY;
        private float _bobOffset;
        private Rigidbody2D _rigidbody2D;

        public bool IsFlying
        {
            get => _isFlying;
            set => _isFlying = value;
        }

        protected override void Start()
        {
            base.Start();
            _baseY = transform.position.y;
            _bobOffset = Random.value * Mathf.PI * 2f;

            if (_isFlying && TryGetComponent(out _rigidbody2D))
            {
                _rigidbody2D.gravityScale = 0f;
                _rigidbody2D.linearDamping = Mathf.Max(_rigidbody2D.linearDamping, 3f);
            }
        }

        private void Update()
        {
            if (!_isFlying) return;

            var pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, _baseY + Mathf.Sin(Time.time * _bobSpeed + _bobOffset) * _bobAmplitude, 5f * Time.deltaTime);
            transform.position = pos;
        }
    }
}
