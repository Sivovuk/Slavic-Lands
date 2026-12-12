using System.Collections.Generic;
using Core;
using Core.Interfaces;
using Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UI.Runtime
{
    /// <summary>
    /// Q radial wheel around the player, built on the existing ActionHUD (AxeBtn, PickaxeBtn, BattleAxeBtn, BowBtn).
    ///  - Hold Q: the wheel opens and time slows down.
    ///  - Point the mouse towards an option: it gets highlighted.
    ///  - Release Q: the highlighted loadout is equipped. Clicking an option also works.
    /// While the wheel is open attacks/abilities are blocked (UIInputBlocker).
    /// Without an ActionHUD, Q cycles through the four loadouts.
    /// </summary>
    public class RadialWheelController : MonoBehaviour
    {
        [SerializeField, Range(0.05f, 1f)] private float _slowMotionScale = 0.3f;
        [SerializeField] private float _deadZonePixels = 25f;
        [SerializeField] private float _highlightScale = 1.25f;

        private static readonly ToolType[] CycleOrder = { ToolType.BattleAxe, ToolType.Bow, ToolType.Axe, ToolType.Pickaxe };

        private static readonly Dictionary<string, ToolType> ButtonNames = new Dictionary<string, ToolType>
        {
            { "BattleAxeBtn", ToolType.BattleAxe },
            { "BowBtn", ToolType.Bow },
            { "AxeBtn", ToolType.Axe },
            { "PickaxeBtn", ToolType.Pickaxe }
        };

        private class Option
        {
            public ToolType Tool;
            public RectTransform Rect;
            public Vector3 BaseScale;
        }

        private PlayerInputSystem _input;
        private PlayerCombat _combat;
        private PlayerStateController _state;
        private readonly List<Option> _options = new List<Option>();
        private Canvas _hudCanvas;
        private bool _isOpen;
        private Option _hovered;
        private float _previousTimeScale = 1f;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            _input = GetComponent<PlayerInputSystem>();
            _combat = GetComponent<PlayerCombat>();
            _state = GetComponent<PlayerStateController>();
        }

        private void Start()
        {
            CacheOptions();
        }

        private void OnEnable()
        {
            if (_input != null) _input.OnActionChanged += HandleWheelKey;
        }

        private void OnDisable()
        {
            if (_input != null) _input.OnActionChanged -= HandleWheelKey;
            if (_isOpen) Close(false);
        }

        private void CacheOptions()
        {
            _options.Clear();
            var hud = _combat != null ? _combat.ActionHUD : null;
            if (hud == null) return;

            _hudCanvas = hud.GetComponentInParent<Canvas>(true);
            foreach (var rect in hud.GetComponentsInChildren<RectTransform>(true))
            {
                if (ButtonNames.TryGetValue(rect.name, out var tool))
                    _options.Add(new Option { Tool = tool, Rect = rect, BaseScale = rect.localScale });
            }
        }

        /// <summary>PlayerInputSystem reports Q as: started(false) -> performed(true) -> canceled(false).</summary>
        private void HandleWheelKey(bool pressed)
        {
            if (pressed && !_isOpen)
            {
                if (_state != null && !_state.CanAct) return;

                if (_options.Count == 0)
                {
                    CycleLoadout();
                    return;
                }

                Open();
            }
            else if (!pressed && _isOpen)
            {
                Close(true);
            }
        }

        private void CycleLoadout()
        {
            int index = System.Array.IndexOf(CycleOrder, _combat.EquippedTool);
            var next = CycleOrder[(index + 1) % CycleOrder.Length];
            _combat.Equip(next);
            ScreenMessageUI.Show(PlayerCombat.GetLoadoutName(next), 1f);
        }

        private void Open()
        {
            _isOpen = true;
            _hovered = null;
            _combat.ShowHUD(true);
            UIInputBlocker.SetBlocked(this, true);

            // A running hit-stop must not become the 'previous' scale (the game would stay frozen).
            _previousTimeScale = Combat.Feedback.CombatFeedback.ScaleBeforeHitStop;
            Time.timeScale = Mathf.Min(Time.timeScale, _slowMotionScale);
        }

        private void Close(bool equipHovered)
        {
            _isOpen = false;

            if (equipHovered && _hovered != null && _hovered.Tool != _combat.EquippedTool)
            {
                _combat.Equip(_hovered.Tool);
                ScreenMessageUI.Show(PlayerCombat.GetLoadoutName(_hovered.Tool), 1f);
            }

            foreach (var option in _options)
                if (option.Rect != null) option.Rect.localScale = option.BaseScale;

            _hovered = null;
            _combat.ShowHUD(false);
            UIInputBlocker.SetBlocked(this, false);
            Time.timeScale = _previousTimeScale <= 0f ? 1f : _previousTimeScale;
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Closed by clicking a button (SelectAction hides the HUD) or the player died.
            if (_combat.ActionHUD == null || !_combat.ActionHUD.activeInHierarchy || (_state != null && _state.IsDead))
            {
                Close(false);
                return;
            }

            UpdateHover();
        }

        private void UpdateHover()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Camera cam = null;
            if (_hudCanvas != null && _hudCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = _hudCanvas.worldCamera != null ? _hudCanvas.worldCamera : Camera.main;

            Vector2 center = RectTransformUtility.WorldToScreenPoint(cam, _combat.ActionHUD.transform.position);
            Vector2 toMouse = mouse.position.ReadValue() - center;

            Option best = null;
            if (toMouse.magnitude >= _deadZonePixels)
            {
                float bestDot = float.MinValue;
                foreach (var option in _options)
                {
                    if (option.Rect == null || !option.Rect.gameObject.activeInHierarchy) continue;
                    Vector2 toOption = RectTransformUtility.WorldToScreenPoint(cam, option.Rect.position) - center;
                    float dot = Vector2.Dot(toMouse.normalized, toOption.normalized);
                    if (dot > bestDot)
                    {
                        bestDot = dot;
                        best = option;
                    }
                }
            }

            if (best == _hovered) return;
            _hovered = best;

            foreach (var option in _options)
            {
                if (option.Rect == null) continue;
                option.Rect.localScale = option == _hovered ? option.BaseScale * _highlightScale : option.BaseScale;
            }
        }
    }
}
