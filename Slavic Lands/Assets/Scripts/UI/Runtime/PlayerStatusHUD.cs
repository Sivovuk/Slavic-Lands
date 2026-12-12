using System.Collections.Generic;
using Core.Interfaces;
using Gameplay.Crafting;
using Gameplay.Death;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// MVP action bar (bottom centre): current loadout, ability cooldowns (1/2/3), arrows + crafting progress (C),
    /// food (F), saplings (V), the player state and a pointer to the corpse after death.
    /// Built from code; reads everything from the player every frame (no wiring needed).
    /// </summary>
    public class PlayerStatusHUD : MonoBehaviour
    {
        private class Slot
        {
            public Image Background;
            public Image Fill;
            public TextMeshProUGUI Label;
        }

        private static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color CooldownColor = new Color(0f, 0f, 0f, 0.65f);
        private static readonly Color CraftColor = new Color(1f, 0.85f, 0.3f, 0.6f);
        private static readonly Color ActiveColor = new Color(0.9f, 0.75f, 0.3f, 0.6f);

        private readonly Dictionary<ToolType, Slot> _abilitySlots = new Dictionary<ToolType, Slot>();
        private Slot _arrowSlot;
        private Slot _foodSlot;
        private Slot _saplingSlot;
        private TextMeshProUGUI _loadoutText;
        private TextMeshProUGUI _stateText;
        private TextMeshProUGUI _corpseText;

        private PlayerController _player;
        private ArrowCrafter _crafter;
        private PlayerStateController _state;
        private PlayerDeathController _death;

        public static PlayerStatusHUD Create(Transform canvas)
        {
            var root = RuntimeUIFactory.CreateRect("PlayerStatusHUD", canvas, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(820f, 150f));
            var hud = root.gameObject.AddComponent<PlayerStatusHUD>();
            hud.Build(root);
            return hud;
        }

        private void Build(RectTransform root)
        {
            _loadoutText = CreateLabel(root, "Loadout", new Vector2(0f, 120f), new Vector2(820f, 30f), 24f);
            _stateText = CreateLabel(root, "State", new Vector2(330f, 120f), new Vector2(200f, 30f), 18f);
            _corpseText = CreateLabel(root, "Corpse", new Vector2(0f, 160f), new Vector2(820f, 30f), 22f);
            _corpseText.color = new Color(0.6f, 0.9f, 1f);

            float x = -300f;
            const float step = 100f;
            _abilitySlots[ToolType.Slashed] = CreateSlot(root, new Vector2(x, 0f), "[1]\nZamah"); x += step;
            _abilitySlots[ToolType.ShieldBash] = CreateSlot(root, new Vector2(x, 0f), "[2]\nŠtit"); x += step;
            _abilitySlots[ToolType.PiercingArrow] = CreateSlot(root, new Vector2(x, 0f), "[3]\nProboj"); x += step + 40f;
            _arrowSlot = CreateSlot(root, new Vector2(x, 0f), "", Image.FillMethod.Radial360); x += step;
            _foodSlot = CreateSlot(root, new Vector2(x, 0f), ""); x += step;
            _saplingSlot = CreateSlot(root, new Vector2(x, 0f), "");
        }

        private static string GetStateName(PlayerState state) => state switch
        {
            PlayerState.Idle => "Miruje",
            PlayerState.Walk => "Hoda",
            PlayerState.Run => "Trči",
            PlayerState.Dash => "Izmicanje",
            PlayerState.Block => "Blok",
            PlayerState.Attack => "Napad",
            PlayerState.Hurt => "Pogođen",
            PlayerState.Stunned => "Ošamućen",
            PlayerState.Death => "Mrtav",
            _ => state.ToString()
        };

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize)
        {
            var rect = RuntimeUIFactory.CreateRect(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size);
            return RuntimeUIFactory.CreateText("Text", rect, fontSize);
        }

        private static Slot CreateSlot(Transform parent, Vector2 pos, string label,
            Image.FillMethod fill = Image.FillMethod.Vertical)
        {
            var rect = RuntimeUIFactory.CreateRect("Slot", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos,
                new Vector2(90f, 90f));
            var slot = new Slot
            {
                Background = RuntimeUIFactory.CreateImage("Bg", rect, SlotColor),
                Fill = RuntimeUIFactory.CreateFill("Fill", rect, CooldownColor, fill),
                Label = RuntimeUIFactory.CreateText("Label", rect, 18f)
            };
            slot.Label.text = label;
            return slot;
        }

        private bool TryBindPlayer()
        {
            if (_player != null) return true;
            _player = PlayerController.Instance;
            if (_player == null) return false;

            _crafter = _player.GetComponent<ArrowCrafter>();
            _state = _player.GetComponent<PlayerStateController>();
            _death = _player.GetComponent<PlayerDeathController>();
            return true;
        }

        private void Update()
        {
            if (!TryBindPlayer() || _player.PlayerCombat == null || _player.PlayerResources == null) return;

            var combat = _player.PlayerCombat;
            var resources = _player.PlayerResources;

            _loadoutText.text = $"[Q] {PlayerCombat.GetLoadoutName(combat.EquippedTool)}";
            _stateText.text = _state != null ? GetStateName(_state.Current) : string.Empty;

            // Ability cooldowns
            foreach (var pair in _abilitySlots)
            {
                float duration = combat.GetAbilityCooldownDuration(pair.Key);
                float remaining = combat.GetAbilityCooldownRemaining(pair.Key);
                pair.Value.Fill.color = CooldownColor;
                pair.Value.Fill.fillAmount = duration > 0f ? remaining / duration : 0f;
                pair.Value.Background.color = combat.EquippedTool == pair.Key.GetBaseTool() ? ActiveColor : SlotColor;
            }

            // Arrows + crafting progress
            int arrows = resources.GetResource(ResourceType.Arrows);
            bool crafting = _crafter != null && _crafter.IsCrafting;
            _arrowSlot.Fill.color = CraftColor;
            _arrowSlot.Fill.fillAmount = crafting ? _crafter.Progress : 0f;
            _arrowSlot.Label.text = crafting ? "Izrada..." : $"[C]\nStrele {arrows}";

            int cooked = resources.GetResource(ResourceType.CookedMeat);
            int potions = resources.GetResource(ResourceType.HealthPotion);
            string extra = (cooked > 0 ? $" K{cooked}" : "") + (potions > 0 ? $" N{potions}" : "");
            _foodSlot.Label.text = $"[F]\nMeso {resources.GetResource(ResourceType.RawMeat)}{extra}";
            _saplingSlot.Label.text = $"[V]\nMladice {resources.GetResource(ResourceType.Sapling)}";

            // Corpse run pointer
            var corpse = _death != null ? _death.ActiveCorpse : null;
            if (corpse != null)
            {
                float dx = corpse.transform.position.x - _player.transform.position.x;
                string dir = dx < 0 ? "levo" : "desno";
                _corpseText.text = $"Tvoji resursi ({corpse.TotalAmount}): {Mathf.Abs(dx):0} m {dir}";
            }
            else
            {
                _corpseText.text = string.Empty;
            }
        }
    }
}
