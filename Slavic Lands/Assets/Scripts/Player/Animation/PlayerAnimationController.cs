using System.Collections.Generic;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Centralized point for triggering animations, removing Animator dependencies from other scripts.
    /// Parameters that may not exist yet in the Animator Controller (Hurt, Block) are set only if present,
    /// so the animator can be extended later without code changes and without console warnings.
    /// </summary>
    public class PlayerAnimationController : MonoBehaviour
    {
        private static readonly int MovementParam = Animator.StringToHash("Movement");
        private static readonly int CutTrigger = Animator.StringToHash("Cut");
        private static readonly int MineTrigger = Animator.StringToHash("Mine");
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int ShieldTrigger = Animator.StringToHash("Shield");
        private static readonly int DeathTrigger = Animator.StringToHash("Death");
        private static readonly int ShootTrigger = Animator.StringToHash("Shoot");
        private static readonly int HurtTrigger = Animator.StringToHash("Hurt");
        private static readonly int BlockBool = Animator.StringToHash("Block");

        private Animator _animator;
        private HashSet<int> _parameters;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private bool HasParameter(int hash)
        {
            if (_animator == null) return false;
            if (_parameters == null)
            {
                _parameters = new HashSet<int>();
                foreach (var p in _animator.parameters)
                    _parameters.Add(p.nameHash);
            }

            return _parameters.Contains(hash);
        }

        private void SafeTrigger(int hash)
        {
            if (HasParameter(hash)) _animator.SetTrigger(hash);
        }

        /// <summary>
        /// Updates the movement blend tree parameter.
        /// </summary>
        public void UpdateMovement(float blend)
        {
            _animator.SetFloat(MovementParam, blend, 0.1f, Time.deltaTime);
        }

        public void TriggerCut() => _animator.SetTrigger(CutTrigger);
        public void TriggerMine() => _animator.SetTrigger(MineTrigger);
        public void TriggerAttack() => _animator.SetTrigger(AttackTrigger);
        public void TriggerShield() => _animator.SetTrigger(ShieldTrigger);
        public void TriggerDeath() => SafeTrigger(DeathTrigger);
        public void TriggerShoot() => _animator.SetTrigger(ShootTrigger);
        public void TriggerHurt() => SafeTrigger(HurtTrigger);

        public void SetBlocking(bool isBlocking)
        {
            if (HasParameter(BlockBool)) _animator.SetBool(BlockBool, isBlocking);
        }

        /// <summary>Returns the animator to its default state (used on respawn after the Death animation).</summary>
        public void ResetToDefault()
        {
            if (_animator == null) return;
            _animator.Rebind();
            _animator.Update(0f);
        }
    }
}
