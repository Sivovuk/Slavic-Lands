using System;
using System.Collections.Generic;
using Combat.Projectiles;
using Core;
using Core.Interfaces;
using Data;
using Entities;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Handles all player combat-related logic: loadout (Q wheel), basic attacks with a short cooldown,
    /// the three cooldown abilities (Slash, Shield Bash, Piercing Arrow), arrow consumption and XP rewards.
    ///
    /// Loadouts (Q wheel):  BattleAxe = war axe + shield,  Bow,  Axe (wood),  Pickaxe.
    /// Abilities (1/2/3) auto-switch to the weapon they need.
    /// </summary>
    public class PlayerCombat : MonoBehaviour, ILoadingStatsPlayer
    {
        // --- SHOOTING CONFIG ---

        [Header("Shooting")]
        [SerializeField] private float _shootForce = 50f;

        // --- REFERENCES ---

        [Header("References")]
        [SerializeField] private Transform _attackPoint;
        [SerializeField] private float _attackRange;
        [SerializeField] private Transform _shootPoint;
        [SerializeField] private ArrowProjectile _arrowProjectilePrefab;
        [SerializeField] private ArrowProjectile _piercingArrowProjectilePrefab;
        [SerializeField] private GameObject _battleAxe;
        [SerializeField] private GameObject _shield;
        [SerializeField] private GameObject _bow;
        [SerializeField] private LayerMask _enemyLayer;
        [SerializeField] private GameObject _actionHUD;

        private PlayerController _playerController;
        private PlayerSO _playerSO;
        private PlayerMovement _playerMovement;
        private PlayerInputSystem _playerInputSystem;
        private PlayerAnimationController _animationController;
        private PlayerAnimationEventHandler _animationEventHandler;
        private PlayerStateController _state;

        private ToolType _equippedTool = ToolType.None;

        // Pending state for attacks waiting for animation events
        private float _pendingMeleeDamage;
        private float _pendingMeleePushForce;
        private ToolType _pendingMeleeToolType;
        private ToolType _pendingShotType = ToolType.Bow;

        private bool _isActionLocked;
        private float _actionLockStartTime;
        private const float ActionLockSafetyTimeout = 1.5f;

        private float _nextBasicAttackTime;
        private readonly Dictionary<ToolType, float> _abilityReadyTime = new Dictionary<ToolType, float>();

        // --- PUBLIC API ---

        public ToolType EquippedTool => _equippedTool;
        public GameObject ShieldObject => _shield;
        public GameObject ActionHUD => _actionHUD;
        public event Action<ToolType> OnLoadoutChanged;
        public event Action<ToolType> OnAbilityUsed;

        private PlayerStateController State => _state != null ? _state : (_state = GetComponent<PlayerStateController>());

        private void Awake()
        {
            _playerInputSystem = GetComponent<PlayerInputSystem>();
            _playerMovement = GetComponent<PlayerMovement>();
            _animationController = GetComponent<PlayerAnimationController>();
            _animationEventHandler = GetComponent<PlayerAnimationEventHandler>();

            Equip(ToolType.BattleAxe);
            ShowHUD(false);
        }

        private void OnEnable()
        {
            _playerInputSystem.OnLmbClick += UseEquippedTool;
            _playerInputSystem.OnAbilitySelect += HandleAbilityKey;
            if (_animationEventHandler != null)
            {
                _animationEventHandler.OnMeleeHit += HandleMeleeHit;
                _animationEventHandler.OnShoot += Shoot;
            }

            if (_playerMovement != null)
                _playerMovement.OnActionLockChanged += HandleActionLock;
        }

        private void OnDisable()
        {
            _playerInputSystem.OnLmbClick -= UseEquippedTool;
            _playerInputSystem.OnAbilitySelect -= HandleAbilityKey;
            if (_animationEventHandler != null)
            {
                _animationEventHandler.OnMeleeHit -= HandleMeleeHit;
                _animationEventHandler.OnShoot -= Shoot;
            }

            if (_playerMovement != null)
                _playerMovement.OnActionLockChanged -= HandleActionLock;
        }

        private void Update()
        {
            // Safety: if an animation never reported its end (missing state/event), release the lock.
            if (_isActionLocked && Time.time - _actionLockStartTime > ActionLockSafetyTimeout &&
                (_playerMovement == null || !_playerMovement.IsActionLocked))
            {
                _isActionLocked = false;
            }
        }

        /// <summary>
        /// Loads player stats and stores references for later use.
        /// </summary>
        public void LoadPlayerStats(PlayerSO playerSO, PlayerController playerController)
        {
            _playerController = playerController;
            _playerSO = playerSO;
        }

        // =====================================================================
        // DAMAGE
        // =====================================================================

        private float GetBaseDamage(ToolType tool)
        {
            if (_playerSO == null) return 1f;
            return tool switch
            {
                ToolType.Axe => _playerSO.CuttingDamage,
                ToolType.Pickaxe => _playerSO.MiningDamage,
                ToolType.BattleAxe => _playerSO.AttackDamage,
                ToolType.Bow => _playerSO.ShootDamage,
                ToolType.Slashed => _playerSO.Slash,
                ToolType.ShieldBash => _playerSO.ShieldBash,
                ToolType.PiercingArrow => _playerSO.PiercingArrow,
                _ => _playerSO.AttackDamage
            };
        }

        /// <summary>
        /// Base damage from PlayerSO plus a bonus that grows with the skill / ability level.
        /// </summary>
        private Gameplay.Upgrades.EquipmentUpgrades _upgrades;

        private float GetScaledDamage(ToolType tool)
        {
            if (DevCheats.OneHitKill) return DevCheats.OneHitDamage;

            int level = 1;
            if (_playerController != null)
            {
                if (tool.IsAbility())
                {
                    var ability = _playerController.PlayerProfile.GetAbilityData(tool);
                    if (ability != null) level = Mathf.Max(1, ability.CurrentLevel);
                }
                else
                {
                    var levelData = _playerController.PlayerProfile.GetLevelData(tool);
                    if (levelData != null) level = Mathf.Max(1, levelData.CurrentLevel);
                }
            }

            float multiplier = _playerSO != null ? _playerSO.LevelMultiplayer : 1f;
            float damage = GetBaseDamage(tool) + level * multiplier;

            // Phase 3: smith upgrades (tiers 1-3) multiply weapon / tool damage.
            if (_upgrades == null) _upgrades = GetComponent<Gameplay.Upgrades.EquipmentUpgrades>();
            if (_upgrades != null) damage *= _upgrades.GetDamageMultiplier(tool);

            // Phase 7: shrine blessing (Dažbog melee, Perun bow and lightning on Piercing Arrow).
            switch (tool)
            {
                case ToolType.BattleAxe:
                case ToolType.Slashed:
                case ToolType.ShieldBash:
                    damage *= Gameplay.Shrines.ShrineBlessing.MeleeDamage;
                    break;
                case ToolType.Bow:
                    damage *= Gameplay.Shrines.ShrineBlessing.BowDamage;
                    break;
                case ToolType.PiercingArrow:
                    damage *= Gameplay.Shrines.ShrineBlessing.BowDamage * Gameplay.Shrines.ShrineBlessing.PiercingArrow;
                    break;
            }
            return damage;
        }

        // =====================================================================
        // BASIC ACTION (LMB)
        // =====================================================================

        private bool CanStartAction()
        {
            if (_playerController == null) return false;
            if (UIInputBlocker.IsBlocked) return false;
            if (State != null && !State.CanAct) return false;
            if (_isActionLocked) return false;
            if (_playerMovement != null && _playerMovement.IsDashing) return false;
            return true;
        }

        private void LockAction()
        {
            // Lock immediately to prevent spam-clicking before the animation state fully transitions
            _isActionLocked = true;
            _actionLockStartTime = Time.time;
        }

        /// <summary>
        /// Determines action based on the currently equipped tool.
        /// </summary>
        private void UseEquippedTool()
        {
            if (!CanStartAction()) return;
            if (Time.time < _nextBasicAttackTime) return;

            if (_equippedTool == ToolType.Bow && !HasArrows())
            {
                ScreenMessageUI.Show("Nemaš strela! (C za izradu)", 1.5f);
                return;
            }

            float basicCooldown = _playerSO != null ? _playerSO.BasicAttackCooldown : 0.35f;
            if (_equippedTool == ToolType.Bow) basicCooldown *= Gameplay.Shrines.ShrineBlessing.BowCooldown; // Perun: faster shots
            _nextBasicAttackTime = Time.time + basicCooldown;
            LockAction();

            switch (_equippedTool)
            {
                case ToolType.Axe:
                    _animationController.TriggerCut();
                    SetPendingMeleeAttack(GetScaledDamage(_equippedTool), 0, _equippedTool);
                    break;
                case ToolType.Pickaxe:
                    _animationController.TriggerMine();
                    SetPendingMeleeAttack(GetScaledDamage(_equippedTool), 0, _equippedTool);
                    break;
                case ToolType.BattleAxe:
                    _animationController.TriggerAttack();
                    SetPendingMeleeAttack(GetScaledDamage(_equippedTool), 0, _equippedTool);
                    break;
                case ToolType.Bow:
                    _pendingShotType = ToolType.Bow;
                    _animationController.TriggerShoot();
                    GameAudio.AudioManager.Play(GameAudio.SoundId.BowDraw);
                    break;
                default:
                    SetPendingMeleeAttack(GetScaledDamage(_equippedTool), 0, _equippedTool);
                    HandleMeleeHit(); // Execute instantly if no animation is set
                    _isActionLocked = false;
                    break;
            }
        }

        // =====================================================================
        // ABILITIES (1 / 2 / 3)
        // =====================================================================

        private void HandleAbilityKey(int toolIndex)
        {
            if (Enum.IsDefined(typeof(ToolType), toolIndex))
                TryUseAbility((ToolType)toolIndex);
        }

        public float GetAbilityCooldownDuration(ToolType ability)
        {
            if (_playerSO == null) return 0f;
            float baseCooldown = ability switch
            {
                ToolType.Slashed => _playerSO.SlashCooldown,
                ToolType.ShieldBash => _playerSO.ShieldBashCooldown,
                ToolType.PiercingArrow => _playerSO.PiercingArrowCooldown,
                _ => 0f
            };

            if (ability == ToolType.Slashed) baseCooldown *= Gameplay.Shrines.ShrineBlessing.SlashCooldown; // Dažbog

            int level = Mathf.Max(1, GetAbilityLevel(ability));
            return baseCooldown * Mathf.Max(0.1f, 1f - _playerSO.AbilityCooldownReductionPerLevel * (level - 1));
        }

        /// <summary>Ability level from the profile. 0 = not unlocked yet (spend an Ability Point in the TAB menu).</summary>
        public int GetAbilityLevel(ToolType ability)
        {
            var data = _playerController != null ? _playerController.PlayerProfile.GetAbilityData(ability) : null;
            return data != null ? data.CurrentLevel : 0;
        }

        public float GetAbilityCooldownRemaining(ToolType ability)
        {
            if (DevCheats.NoCooldowns) return 0f;
            return _abilityReadyTime.TryGetValue(ability, out var ready) ? Mathf.Max(0f, ready - Time.time) : 0f;
        }

        /// <summary>
        /// Fires an ability if it is off cooldown. Switches to the required weapon automatically.
        /// </summary>
        public bool TryUseAbility(ToolType ability)
        {
            if (!ability.IsAbility()) return false;
            if (!CanStartAction()) return false;

            if (GetAbilityLevel(ability) <= 0)
            {
                ScreenMessageUI.Show($"Veština „{GetAbilityName(ability)}“ nije otključana - potroši poen za veštine (TAB)", 1.8f);
                return false;
            }

            float remaining = GetAbilityCooldownRemaining(ability);
            if (remaining > 0f)
            {
                ScreenMessageUI.Show($"Veština „{GetAbilityName(ability)}“ je spremna za {remaining:0.0}s", 1f);
                return false;
            }

            if (ability == ToolType.PiercingArrow && !HasArrows())
            {
                ScreenMessageUI.Show("Nemaš strela! (C za izradu)", 1.5f);
                return false;
            }

            var requiredLoadout = ability.GetBaseTool();
            if (_equippedTool != requiredLoadout)
                Equip(requiredLoadout);

            LockAction();
            _abilityReadyTime[ability] = Time.time + GetAbilityCooldownDuration(ability);

            switch (ability)
            {
                case ToolType.Slashed:
                    _animationController.TriggerAttack();
                    SetPendingMeleeAttack(GetScaledDamage(ability), _playerSO.SlashPushForce, ability);
                    break;
                case ToolType.ShieldBash:
                    _animationController.TriggerShield();
                    SetPendingMeleeAttack(GetScaledDamage(ability), _playerSO.ShieldBashPushForce, ability);
                    break;
                case ToolType.PiercingArrow:
                    _pendingShotType = ToolType.PiercingArrow;
                    _animationController.TriggerShoot();
                    GameAudio.AudioManager.Play(GameAudio.SoundId.BowDraw);
                    break;
            }

            OnAbilityUsed?.Invoke(ability);
            return true;
        }

        public static string GetAbilityName(ToolType ability) => ability switch
        {
            ToolType.Slashed => "Zamah",
            ToolType.ShieldBash => "Udarac štitom",
            ToolType.PiercingArrow => "Probojna strela",
            _ => ability.ToString()
        };

        // =====================================================================
        // HIT RESOLUTION
        // =====================================================================

        private void HandleActionLock(bool isLocked)
        {
            _isActionLocked = isLocked;
            if (isLocked) _actionLockStartTime = Time.time;
        }

        private void SetPendingMeleeAttack(float damage, float pushForce, ToolType toolType)
        {
            _pendingMeleeDamage = damage;
            _pendingMeleePushForce = pushForce;
            _pendingMeleeToolType = toolType;
        }

        private void HandleMeleeHit()
        {
            PerformMeleeAttack(_pendingMeleeDamage, _pendingMeleePushForce, _pendingMeleeToolType);
        }

        /// <summary>
        /// Executes a melee attack and applies knockback + XP.
        /// </summary>
        private void PerformMeleeAttack(float damage, float pushForce, ToolType toolType)
        {
            var hits = Physics2D.OverlapCircleAll(_attackPoint.position, _attackRange, _enemyLayer);
            bool hitSomething = false;

            // Phase 6: weapon whoosh (tools make their own chop / mine sound on impact).
            if (toolType is ToolType.BattleAxe or ToolType.Slashed or ToolType.ShieldBash)
                GameAudio.AudioManager.Play(GameAudio.SoundId.Swing, null, 1f, toolType == ToolType.ShieldBash ? 0.8f : 1f);

            foreach (var hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

                if (hit.TryGetComponent(out IDamageable damageable))
                {
                    damageable.TakeDamage(damage, toolType);

                    if (pushForce > 0f && hit.TryGetComponent(out Rigidbody2D _))
                    {
                        Vector2 direction = (hit.transform.position - transform.position).normalized;
                        damageable.ApplyKnockback(direction, pushForce);
                    }

                    if (toolType == ToolType.ShieldBash && hit.TryGetComponent(out EntityBase entity) && _playerSO != null)
                        entity.Stun(_playerSO.ShieldBashStunDuration);

                    hitSomething = true;
                }
            }

            if (hitSomething)
                HandleActionXp(toolType);
        }

        /// <summary>
        /// Fires an arrow projectile (normal or piercing). Called by the bow animation event.
        /// Consumes one arrow.
        /// </summary>
        private void Shoot()
        {
            if (!TrySpendArrow())
            {
                ScreenMessageUI.Show("Nemaš strela! (C za izradu)", 1.5f);
                return;
            }

            Vector2 shootDir = (Camera.main.ScreenToWorldPoint(Input.mousePosition) - transform.position).normalized;
            _playerMovement.SetDirection(shootDir.x > 0 ? 1f : -1f);
            _shootPoint.right = shootDir;

            bool piercing = _pendingShotType == ToolType.PiercingArrow;
            GameAudio.AudioManager.Play(GameAudio.SoundId.BowRelease, null, 1f, piercing ? 0.85f : 1f);
            var prefab = piercing && _piercingArrowProjectilePrefab != null ? _piercingArrowProjectilePrefab : _arrowProjectilePrefab;
            var arrow = Instantiate(prefab, _shootPoint.position, _shootPoint.rotation);
            arrow.Init(this,
                GetScaledDamage(_pendingShotType),
                piercing ? _playerSO.PiercingArrowPushForce : 0,
                _pendingShotType,
                piercing ? Mathf.Max(1, _playerSO.PiercingArrowMaxTargets) : 1);

            Physics2D.IgnoreCollision(arrow.GetComponent<Collider2D>(), GetComponent<Collider2D>(), true);
            arrow.Rigidbody2D.linearVelocity = _shootPoint.right * _shootForce;

            _pendingShotType = ToolType.Bow;
        }

        /// <summary>Called by ArrowProjectile when it damages something.</summary>
        public void ReportArrowHit(ToolType shotType) => HandleActionXp(shotType);

        private bool HasArrows() =>
            DevCheats.InfiniteArrows ||
            _playerController != null && _playerController.PlayerResources.HasResource(ResourceType.Arrows, 1);

        private bool TrySpendArrow() =>
            DevCheats.InfiniteArrows ||
            _playerController != null && _playerController.PlayerResources.TrySpendResource(ResourceType.Arrows, 1);

        // =====================================================================
        // LOADOUT (Q wheel)
        // =====================================================================

        /// <summary>
        /// Kept for the existing ActionHUD buttons (UnityEvent int argument = ToolType).
        /// Weapon/tool indices equip a loadout, ability indices fire the ability.
        /// </summary>
        public void SelectAction(int toolIndex)
        {
            var tool = Enum.IsDefined(typeof(ToolType), toolIndex) ? (ToolType)toolIndex : ToolType.None;

            if (tool.IsAbility())
                TryUseAbility(tool);
            else
                Equip(tool);

            ShowHUD(false);
        }

        /// <summary>Switches the active loadout and shows the matching weapon models.</summary>
        public void Equip(ToolType loadout)
        {
            if (loadout.IsAbility()) loadout = loadout.GetBaseTool();
            bool changed = loadout != _equippedTool;
            _equippedTool = loadout;

            if (_shield != null) _shield.SetActive(loadout == ToolType.BattleAxe);
            if (_battleAxe != null) _battleAxe.SetActive(loadout == ToolType.BattleAxe);
            if (_bow != null) _bow.SetActive(loadout == ToolType.Bow);

            if (changed) OnLoadoutChanged?.Invoke(loadout);
        }

        public static string GetLoadoutName(ToolType loadout) => loadout switch
        {
            ToolType.BattleAxe => "Ratna sekira + Štit",
            ToolType.Bow => "Luk",
            ToolType.Axe => "Sekira za drva",
            ToolType.Pickaxe => "Kramp",
            _ => loadout.ToString()
        };

        /// <summary>
        /// Grants XP based on the action/tool used and updates the profile.
        /// </summary>
        private bool HandleActionXp(ToolType toolType)
        {
            if (_playerController == null) return false;

            // Use-based skills: abilities train the weapon they are performed with.
            int xp = _playerController.XpDataSO.GetXpForTool(toolType);
            bool success = _playerController.PlayerProfile.TryAddXp(toolType.GetBaseTool(), xp);

            if (!success)
                Debug.LogWarning($"Unknown XP target for ToolType: {toolType}");

            return success;
        }

        /// <summary>
        /// Shows or hides the action HUD (the Q wheel).
        /// </summary>
        public void ShowHUD(bool value)
        {
            if (_actionHUD != null)
                _actionHUD.SetActive(value);
        }

        /// <summary>
        /// Gizmo to visualize melee attack range in the editor.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (_attackPoint == null) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_attackPoint.position, _attackRange);
        }
    }
}
