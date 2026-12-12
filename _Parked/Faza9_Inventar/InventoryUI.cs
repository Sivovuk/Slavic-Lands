using System.Collections.Generic;
using System.Text;
using Data.Economy;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Storage;
using Gameplay.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Visual inventory (Phase 4), toggled with I. A grid of everything the player carries plus the
    /// smith tiers of the equipment. It is an overlay: the game keeps running and the player can still move.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        private const int Columns = 6;

        private class Cell
        {
            public ResourceType Type;
            public Image Background;
            public TextMeshProUGUI Count;
        }

        private static InventoryUI _instance;

        private GameObject _panel;
        private TextMeshProUGUI _equipment;
        private TextMeshProUGUI _footer;
        private readonly List<Cell> _cells = new List<Cell>();
        private float _refreshTimer;

        public static bool IsOpen => _instance != null && _instance._panel.activeSelf;

        public static void Toggle()
        {
            if (_instance == null) Create();
            if (_instance._panel.activeSelf) _instance._panel.SetActive(false);
            else
            {
                _instance._panel.SetActive(true);
                _instance.Refresh();
            }
        }

        private static void Create()
        {
            var canvas = RuntimeUIFactory.CreateOverlayCanvas("[Inventory UI]", 110);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<InventoryUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        private void Build(Transform root)
        {
            int rows = Mathf.CeilToInt(ResourceNames.Displayable.Length / (float)Columns);
            const float cell = 120f;
            const float gap = 10f;
            float gridWidth = Columns * cell + (Columns - 1) * gap;
            float height = 130f + rows * (cell + gap) + 250f;

            var window = RuntimeUIFactory.CreateRect("Inventory", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(gridWidth + 80f, height));
            var bg = window.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUIFactory.WhiteSprite;
            bg.color = new Color(0.1f, 0.08f, 0.06f, 0.93f);
            bg.raycastTarget = false;
            _panel = window.gameObject;

            var title = RuntimeUIFactory.CreateText("Title", window, 36f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(gridWidth, 50f));
            title.text = "Inventar  <size=20>(I - zatvori)</size>";

            float startX = -gridWidth / 2f + cell / 2f;
            for (int i = 0; i < ResourceNames.Displayable.Length; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                var pos = new Vector2(startX + col * (cell + gap), -120f - cell / 2f - row * (cell + gap));
                _cells.Add(BuildCell(window, ResourceNames.Displayable[i], pos, cell));
            }

            var eqTitle = RuntimeUIFactory.CreateText("EquipmentTitle", window, 26f, TextAlignmentOptions.Left);
            Place(eqTitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(gridWidth, 36f));
            eqTitle.text = "<b>Oprema (kovač)</b>";
            eqTitle.color = new Color(0.95f, 0.85f, 0.55f);

            _equipment = RuntimeUIFactory.CreateText("Equipment", window, 21f, TextAlignmentOptions.TopLeft);
            Place(_equipment.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(gridWidth, 150f));

            _footer = RuntimeUIFactory.CreateText("Footer", window, 20f, TextAlignmentOptions.Left);
            Place(_footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(gridWidth, 34f));
            _footer.color = new Color(0.85f, 0.8f, 0.7f);
        }

        private Cell BuildCell(RectTransform window, ResourceType type, Vector2 position, float size)
        {
            var rect = RuntimeUIFactory.CreateRect($"Cell_{type}", window, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                position, new Vector2(size, size));
            var background = rect.gameObject.AddComponent<Image>();
            background.sprite = RuntimeUIFactory.WhiteSprite;
            background.color = new Color(1f, 1f, 1f, 0.06f);
            background.raycastTarget = false;

            var icon = RuntimeUIFactory.CreateRect("Icon", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 16f), new Vector2(46f, 46f));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = RuntimeUIFactory.WhiteSprite;
            iconImage.color = ResourceNames.GetColor(type);
            iconImage.raycastTarget = false;
            icon.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var name = RuntimeUIFactory.CreateText("Name", rect, 15f);
            Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(size - 6f, 34f));
            name.text = ResourceNames.GetDisplayName(type);

            var count = RuntimeUIFactory.CreateText("Count", rect, 24f, TextAlignmentOptions.TopRight);
            Place(count.rectTransform, new Vector2(1f, 1f), new Vector2(-36f, -18f), new Vector2(66f, 30f));

            return new Cell { Type = type, Background = background, Count = count };
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void Update()
        {
            if (!_panel.activeSelf) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _panel.SetActive(false);
                return;
            }

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f) Refresh();
        }

        private void Refresh()
        {
            _refreshTimer = 0.25f;
            var player = PlayerController.Instance;
            if (player == null) return;

            foreach (var cell in _cells)
            {
                int amount = player.PlayerResources.GetResource(cell.Type);
                cell.Count.text = amount > 0 ? amount.ToString() : "";
                cell.Background.color = amount > 0 ? new Color(1f, 1f, 1f, 0.12f) : new Color(1f, 1f, 1f, 0.03f);
            }

            var sb = new StringBuilder();
            if (player.TryGetComponent(out EquipmentUpgrades upgrades) && upgrades.Config != null)
            {
                foreach (UpgradeSlot slot in System.Enum.GetValues(typeof(UpgradeSlot)))
                {
                    int tier = upgrades.GetTier(slot);
                    var tiers = upgrades.Config.GetTiers(slot);
                    string tierName = tier > 0 && tier <= tiers.Count ? tiers[tier - 1].Name : "osnovno";
                    string stars = new string('*', tier) + new string('-', EquipmentUpgradeSO.MaxTier - tier);
                    sb.Append($"{EquipmentUpgradeSO.GetSlotName(slot)}: [{stars}] {tierName}\n");
                }
            }
            _equipment.text = sb.ToString();

            int stored = player.TryGetComponent(out PlayerStorage storage) ? storage.TotalItems : 0;
            _footer.text = $"U kovčegu u selu: {stored} kom.   |   Pri smrti torba ostaje na lešu, kovčeg je bezbedan.";
        }
    }
}
