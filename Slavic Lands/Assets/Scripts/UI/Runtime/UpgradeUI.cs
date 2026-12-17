using System.Collections.Generic;
using System.Text;
using Core;
using Data.Economy;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// The smith's upgrade window (Phase 3), built from code. Opened from the smith's dialogue
    /// ("Unapredi opremu") or the shop's Upgrade tab. Esc or X closes it.
    /// </summary>
    public class UpgradeUI : MonoBehaviour
    {
        private class Row
        {
            public UpgradeSlot Slot;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Details;
            public Button Button;
            public TextMeshProUGUI ButtonLabel;
        }

        private static UpgradeUI _instance;

        private GameObject _panel;
        private TextMeshProUGUI _grosText;
        private TextMeshProUGUI _statusText;
        private readonly List<Row> _rows = new List<Row>();

        public static bool IsOpen => _instance != null && _instance._panel.activeSelf;

        public static void Open()
        {
            if (_instance == null) Create();
            _instance.Show();
        }

        public static void Close()
        {
            if (_instance != null) _instance.Hide();
        }

        private static void Create()
        {
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Upgrade UI]", 120);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<UpgradeUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        private void Build(Transform root)
        {
            // Dim background (also swallows clicks behind the window)
            var dim = RuntimeUIFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.55f));
            dim.raycastTarget = true;
            _panel = dim.gameObject;

            var window = RuntimeUIFactory.CreateRect("Window", dim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1180f, 800f));
            RuntimeUIFactory.StyleWindow(window, new Color(0.12f, 0.1f, 0.08f, 0.97f));

            var title = RuntimeUIFactory.CreateText("Title", window, 40f);
            SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(900f, 60f));
            title.text = "Kovačnica - unapređenje opreme";

            _grosText = RuntimeUIFactory.CreateText("Gros", window, 28f, TextAlignmentOptions.Right);
            SetRect(_grosText.rectTransform, new Vector2(1f, 1f), new Vector2(-170f, -112f), new Vector2(220f, 40f));

            var hint = RuntimeUIFactory.CreateText("Hint", window, 20f, TextAlignmentOptions.Left);
            SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(465f, -112f), new Vector2(810f, 40f));
            hint.text = "Nivo 1: drvo + koža | 2: koža + gvožđe + ugalj | 3: + zlato + kristal";
            hint.color = new Color(0.85f, 0.8f, 0.7f);

            RuntimeUIFactory.CreateButton("Close", window, "X", Hide, new Vector2(1f, 1f), new Vector2(-60f, -52f), new Vector2(50f, 50f), 30f);

            float y = -195f;
            foreach (UpgradeSlot slot in System.Enum.GetValues(typeof(UpgradeSlot)))
            {
                _rows.Add(BuildRow(window, slot, y));
                y -= 110f;
            }

            _statusText = RuntimeUIFactory.CreateText("Status", window, 26f);
            SetRect(_statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1000f, 40f));
        }

        private Row BuildRow(RectTransform window, UpgradeSlot slot, float y)
        {
            var rowBg = RuntimeUIFactory.CreateRect($"Row_{slot}", window, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(1060f, 102f));
            var img = rowBg.gameObject.AddComponent<Image>();
            img.sprite = RuntimeUIFactory.WhiteSprite;
            img.color = new Color(1f, 1f, 1f, 0.05f);

            var row = new Row { Slot = slot };
            row.Title = RuntimeUIFactory.CreateText("Title", rowBg, 28f, TextAlignmentOptions.Left);
            SetRect(row.Title.rectTransform, new Vector2(0f, 0.5f), new Vector2(440f, 29f), new Vector2(840f, 34f));

            row.Details = RuntimeUIFactory.CreateText("Details", rowBg, 21f, TextAlignmentOptions.Left);
            SetRect(row.Details.rectTransform, new Vector2(0f, 0.5f), new Vector2(440f, -18f), new Vector2(840f, 54f));
            row.Details.textWrappingMode = TextWrappingModes.NoWrap;
            row.Details.enableAutoSizing = true; // long cost lists shrink instead of running under the button
            row.Details.fontSizeMin = 14f;
            row.Details.fontSizeMax = 21f;

            row.Button = RuntimeUIFactory.CreateButton("Upgrade", rowBg, "Unapredi", () => TryUpgrade(slot),
                new Vector2(1f, 0.5f), new Vector2(-105f, 0f), new Vector2(180f, 60f), 24f);
            row.ButtonLabel = row.Button.GetComponentInChildren<TextMeshProUGUI>();
            return row;
        }

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void Show()
        {
            _panel.SetActive(true);
            _statusText.text = string.Empty;
            UIInputBlocker.SetBlocked(this, true);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(true);
            Refresh();
        }

        private void Hide()
        {
            if (!_panel.activeSelf) return;
            _panel.SetActive(false);
            UIInputBlocker.SetBlocked(this, false);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(false);
        }

        private void Update()
        {
            if (!_panel.activeSelf) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Hide();
        }

        private void TryUpgrade(UpgradeSlot slot)
        {
            var upgrades = GetUpgrades();
            if (upgrades == null) return;

            bool ok = upgrades.TryUpgrade(slot, out var message);
            _statusText.text = ok ? $"<color=#7CFC7C>{message}</color>" : $"<color=#FF7070>{message}</color>";
            Refresh();
        }

        private static EquipmentUpgrades GetUpgrades() =>
            PlayerController.Instance != null ? PlayerController.Instance.GetComponent<EquipmentUpgrades>() : null;

        private void Refresh()
        {
            var player = PlayerController.Instance;
            var upgrades = GetUpgrades();
            if (player == null || upgrades == null) return;

            _grosText.text = $"Groš: {player.PlayerResources.GetGros()}";
            var config = upgrades.Config;

            foreach (var row in _rows)
            {
                int tier = upgrades.GetTier(row.Slot);
                var tiers = config.GetTiers(row.Slot);
                string tierName = tier > 0 && tier <= tiers.Count ? $" - {tiers[tier - 1].Name}" : " - osnovno";
                row.Title.text = $"{EquipmentUpgradeSO.GetSlotName(row.Slot)}   <size=20><color=#FFD27A>Nivo {tier}/{EquipmentUpgradeSO.MaxTier}{tierName}</color></size>";

                var next = config.GetNextTier(row.Slot, tier);
                if (next == null)
                {
                    row.Details.text = $"{Effect(upgrades, row.Slot, tier)}\n<color=#7CFC7C>Najviši nivo</color>";
                    row.Button.interactable = false;
                    row.ButtonLabel.text = "Maks.";
                    continue;
                }

                var sb = new StringBuilder();
                sb.Append($"{Effect(upgrades, row.Slot, tier)}  ->  {Effect(upgrades, row.Slot, tier + 1)}\n");
                sb.Append(Cost(player, ResourceType.Gros, next.GrosCost, player.PlayerResources.GetGros()));
                foreach (var cost in next.Costs)
                    sb.Append(Cost(player, cost.ResourceType, cost.Amount, player.PlayerResources.GetResource(cost.ResourceType)));

                row.Details.text = sb.ToString();
                row.Button.interactable = upgrades.CanUpgrade(row.Slot, out _);
                row.ButtonLabel.text = $"Nivo {tier + 1}";
            }
        }

        private static string Cost(PlayerController player, ResourceType type, int needed, int owned)
        {
            if (needed <= 0) return string.Empty;
            string color = owned >= needed ? "#7CFC7C" : "#FF7070";
            return $"<color={color}>{ResourceNames.GetDisplayName(type)} {owned}/{needed}</color>   ";
        }

        private static string Effect(EquipmentUpgrades upgrades, UpgradeSlot slot, int tier)
        {
            var config = upgrades.Config;
            return slot switch
            {
                UpgradeSlot.Armor => $"-{config.ArmorReductionPerTier * tier * 100f:0}% štete",
                UpgradeSlot.Axe or UpgradeSlot.Pickaxe => $"+{config.ToolDamagePerTier * tier * 100f:0}% seča/kopanje",
                _ => $"+{config.WeaponDamagePerTier * tier * 100f:0}% štete"
            };
        }
    }
}
