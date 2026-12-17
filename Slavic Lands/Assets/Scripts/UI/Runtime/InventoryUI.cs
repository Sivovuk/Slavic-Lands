using System.Collections.Generic;
using System.Text;
using Core;
using Data.Economy;
using Data.Items;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Visual inventory (Phase 9), toggled with I (Esc closes). A grid of everything the player carries:
    /// resources and items (ingots, weapons, armor). Every slot shows the item's icon when it has one, otherwise
    /// its initials on a coloured tile; the frame colour is the category. Hovering a slot shows name, description
    /// and sell price. Below the grid: the smith tiers of the equipment.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        private const int Columns = 8;
        private const int MaxSlots = 40;
        private const float CellSize = 112f;
        private const float Gap = 10f;
        private const float SideWidth = 330f;      // equipment column on the right
        private const float Margin = 50f;

        private class Entry
        {
            public string Name;
            public string Description;
            public ItemCategory Category;
            public Sprite Icon;
            public int Amount;
            public int SellPrice;
        }

        private class Cell
        {
            public GameObject Root;
            public Image Frame;
            public Image Tile;
            public Image Icon;
            public TextMeshProUGUI Initials;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Count;
            public Entry Entry;
        }

        private static InventoryUI _instance;

        private GameObject _panel;
        private TextMeshProUGUI _gros;
        private TextMeshProUGUI _empty;
        private TextMeshProUGUI _equipment;
        private RectTransform _tooltip;
        private TextMeshProUGUI _tooltipText;
        private readonly List<Cell> _cells = new List<Cell>();
        private Cell _hovered;
        private float _refreshTimer;

        public static bool IsOpen => _instance != null && _instance._panel.activeSelf;

        /// <summary>Creates the (hidden) window once per session. Called by the bootstrap.</summary>
        public static void EnsureExists()
        {
            if (_instance != null) return;
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Inventory UI]", 112);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<InventoryUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        // =====================================================================
        // BUILD
        // =====================================================================

        private void Build(Transform root)
        {
            var dim = RuntimeUIFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.45f));
            dim.raycastTarget = true;
            _panel = dim.gameObject;

            int rows = MaxSlots / Columns;
            float gridWidth = Columns * CellSize + (Columns - 1) * Gap;
            float gridHeight = rows * CellSize + (rows - 1) * Gap;
            float width = Margin + gridWidth + 40f + SideWidth + Margin;
            float height = 110f + gridHeight + 60f;

            var window = RuntimeUIFactory.CreateRect("Window", dim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(width, height));
            RuntimeUIFactory.StyleWindow(window, new Color(0.12f, 0.09f, 0.07f, 0.97f));

            var title = RuntimeUIFactory.CreateText("Title", window, 36f, TextAlignmentOptions.Left);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(Margin + gridWidth / 2f, -60f), new Vector2(gridWidth, 50f));
            title.text = "Inventar  <size=20><color=#BBBBBB>(I ili Esc - zatvori)</color></size>";

            _gros = RuntimeUIFactory.CreateText("Gros", window, 28f, TextAlignmentOptions.Left);
            Place(_gros.rectTransform, new Vector2(1f, 1f), new Vector2(-Margin - SideWidth / 2f, -60f), new Vector2(SideWidth, 50f));

            RuntimeUIFactory.CreateButton("Close", window, "X", Hide, new Vector2(1f, 1f), new Vector2(-55f, -60f), new Vector2(46f, 46f), 28f);

            float startX = Margin + CellSize / 2f;
            for (int i = 0; i < MaxSlots; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                var position = new Vector2(startX + col * (CellSize + Gap), -110f - CellSize / 2f - row * (CellSize + Gap));
                _cells.Add(BuildCell(window, position));
            }

            _empty = RuntimeUIFactory.CreateText("Empty", window, 26f);
            Place(_empty.rectTransform, new Vector2(0f, 1f), new Vector2(Margin + gridWidth / 2f, -110f - gridHeight / 2f), new Vector2(gridWidth, 60f));
            _empty.text = "Torba je prazna.";
            _empty.color = new Color(0.7f, 0.65f, 0.55f);

            var eqTitle = RuntimeUIFactory.CreateText("EquipmentTitle", window, 26f, TextAlignmentOptions.Left);
            Place(eqTitle.rectTransform, new Vector2(1f, 1f), new Vector2(-Margin - SideWidth / 2f, -140f), new Vector2(SideWidth, 60f));
            eqTitle.text = "<color=#FFD27A>Oprema</color>\n<size=18><color=#DDCDB0>nadogradnje kod kovača</color></size>";

            _equipment = RuntimeUIFactory.CreateText("Equipment", window, 22f, TextAlignmentOptions.TopLeft);
            Place(_equipment.rectTransform, new Vector2(1f, 1f), new Vector2(-Margin - SideWidth / 2f, -190f - 420f / 2f), new Vector2(SideWidth, 420f));
            _equipment.paragraphSpacing = 40f;

            BuildTooltip(root);
        }

        private Cell BuildCell(RectTransform window, Vector2 position)
        {
            var rect = RuntimeUIFactory.CreateRect("Slot", window, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                position, new Vector2(CellSize, CellSize));
            var cell = new Cell { Root = rect.gameObject };

            // Frame (category colour) with the dark slot inside it.
            cell.Frame = rect.gameObject.AddComponent<Image>();
            cell.Frame.sprite = RuntimeUIFactory.WhiteSprite;
            cell.Frame.raycastTarget = true;

            var inner = RuntimeUIFactory.CreateImage("Inner", rect, new Color(0.16f, 0.13f, 0.1f, 1f));
            inner.rectTransform.offsetMin = new Vector2(3f, 3f);
            inner.rectTransform.offsetMax = new Vector2(-3f, -3f);
            inner.raycastTarget = false;

            // Placeholder tile with initials (until the item has an icon).
            var tileRect = RuntimeUIFactory.CreateRect("Tile", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(54f, 54f));
            cell.Tile = tileRect.gameObject.AddComponent<Image>();
            cell.Tile.sprite = RuntimeUIFactory.WhiteSprite;
            cell.Tile.raycastTarget = false;
            cell.Initials = RuntimeUIFactory.CreateText("Initials", tileRect, 26f);
            cell.Initials.fontStyle = FontStyles.Bold;

            var iconRect = RuntimeUIFactory.CreateRect("Icon", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(60f, 60f));
            cell.Icon = iconRect.gameObject.AddComponent<Image>();
            cell.Icon.preserveAspect = true;
            cell.Icon.raycastTarget = false;

            cell.Name = RuntimeUIFactory.CreateText("Name", rect, 15f);
            Place(cell.Name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 21f), new Vector2(CellSize - 10f, 34f));
            cell.Name.lineSpacing = -10f;
            cell.Name.overflowMode = TextOverflowModes.Ellipsis;

            cell.Count = RuntimeUIFactory.CreateText("Count", rect, 20f, TextAlignmentOptions.TopRight);
            Place(cell.Count.rectTransform, new Vector2(1f, 1f), new Vector2(-38f, -19f), new Vector2(60f, 26f));

            // Hover -> tooltip.
            var trigger = rect.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerEnter, () => _hovered = cell);
            AddTrigger(trigger, EventTriggerType.PointerExit, () => { if (_hovered == cell) _hovered = null; });

            rect.gameObject.SetActive(false);
            return cell;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private void BuildTooltip(Transform root)
        {
            _tooltip = RuntimeUIFactory.CreateRect("Tooltip", root, new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(380f, 160f));
            var bg = _tooltip.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUIFactory.WhiteSprite;
            bg.color = new Color(0.05f, 0.04f, 0.03f, 0.95f);
            bg.raycastTarget = false;

            _tooltipText = RuntimeUIFactory.CreateText("Text", _tooltip, 20f, TextAlignmentOptions.TopLeft);
            _tooltipText.margin = new Vector4(14f, 10f, 14f, 10f);
            _tooltip.gameObject.SetActive(false);
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // =====================================================================
        // OPEN / CLOSE
        // =====================================================================

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (_panel.activeSelf)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame)
                {
                    Hide();
                    return;
                }

                _refreshTimer -= Time.unscaledDeltaTime;
                if (_refreshTimer <= 0f) Refresh();
                UpdateTooltip();
                return;
            }

            // Do not open over dialogue, shop, menus or other windows.
            if (keyboard.iKey.wasPressedThisFrame && !UIInputBlocker.IsBlocked && !MenuUI.IsOpen && PlayerController.Instance != null)
                Show();
        }

        private void Show()
        {
            _panel.SetActive(true);
            UIInputBlocker.SetBlocked(this, true);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(true);
            Refresh();
        }

        private void Hide()
        {
            if (!_panel.activeSelf) return;
            _panel.SetActive(false);
            _tooltip.gameObject.SetActive(false);
            _hovered = null;
            UIInputBlocker.SetBlocked(this, false);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(false);
        }

        // =====================================================================
        // CONTENT
        // =====================================================================

        private void Refresh()
        {
            _refreshTimer = 0.25f;
            var player = PlayerController.Instance;
            if (player == null) return;

            var entries = CollectEntries(player);
            for (int i = 0; i < _cells.Count; i++)
            {
                var cell = _cells[i];
                cell.Entry = i < entries.Count ? entries[i] : null;
                cell.Root.SetActive(cell.Entry != null);
                if (cell.Entry != null) Fill(cell);
            }

            _empty.gameObject.SetActive(entries.Count == 0);
            _gros.text = $"<color=#FFD27A>Groš:</color> {player.PlayerResources.GetGros()}";
            _equipment.text = DescribeEquipment(player);
        }

        /// <summary>Resources first (in enum order), then items; Groš is shown in the header, not as a slot.</summary>
        private static List<Entry> CollectEntries(PlayerController player)
        {
            var entries = new List<Entry>();
            var database = player.Inventory != null ? player.Inventory.ItemDatabase : null;

            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                if (type == ResourceType.Gros) continue;
                int amount = player.PlayerResources.GetResource(type);
                if (amount <= 0) continue;

                var item = FindResourceItem(database, type);
                entries.Add(new Entry
                {
                    Name = item != null ? item.ItemName : ResourceNames.GetDisplayName(type),
                    Description = item != null ? item.Description : string.Empty,
                    Category = item != null ? item.Category : ItemCategory.RawResource,
                    Icon = item != null ? item.Icon : null,
                    SellPrice = item != null ? item.SellPrice : 0,
                    Amount = amount
                });
            }

            if (player.Inventory != null)
            {
                foreach (var slot in player.Inventory.Slots)
                {
                    if (slot == null || slot.Item == null || slot.Amount <= 0) continue;
                    entries.Add(new Entry
                    {
                        Name = slot.Item.ItemName,
                        Description = slot.Item.Description,
                        Category = slot.Item.Category,
                        Icon = slot.Item.Icon,
                        SellPrice = slot.Item.SellPrice,
                        Amount = slot.Amount
                    });
                }
            }

            if (entries.Count > MaxSlots) entries.RemoveRange(MaxSlots, entries.Count - MaxSlots);
            return entries;
        }

        private static ItemSO FindResourceItem(ItemDatabaseSO database, ResourceType type)
        {
            if (database == null) return null;
            foreach (var item in database.AllItems)
                if (item != null && item.IsRawResource && item.ResourceType == type)
                    return item;
            return null;
        }

        private static void Fill(Cell cell)
        {
            var entry = cell.Entry;
            Color color = GetCategoryColor(entry.Category);

            cell.Frame.color = color;
            cell.Name.text = entry.Name;
            cell.Count.text = entry.Amount > 1 ? entry.Amount.ToString() : string.Empty;

            bool hasIcon = entry.Icon != null;
            cell.Icon.gameObject.SetActive(hasIcon);
            cell.Tile.gameObject.SetActive(!hasIcon);
            if (hasIcon)
            {
                cell.Icon.sprite = entry.Icon;
            }
            else
            {
                cell.Tile.color = Color.Lerp(color, Color.black, 0.45f);
                cell.Initials.text = GetInitials(entry.Name);
            }
        }

        /// <summary>"Gvozdena poluga" -> "GP", "Drvo" -> "Dr".</summary>
        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            var words = name.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2) return $"{char.ToUpper(words[0][0])}{char.ToUpper(words[1][0])}";
            return words[0].Length >= 2 ? $"{char.ToUpper(words[0][0])}{words[0][1]}" : words[0].ToUpper();
        }

        public static Color GetCategoryColor(ItemCategory category) => category switch
        {
            ItemCategory.RawResource => new Color(0.62f, 0.47f, 0.3f),
            ItemCategory.Material => new Color(0.55f, 0.62f, 0.72f),
            ItemCategory.Weapon => new Color(0.85f, 0.35f, 0.3f),
            ItemCategory.Tool => new Color(0.9f, 0.62f, 0.25f),
            ItemCategory.Armor => new Color(0.4f, 0.6f, 0.9f),
            ItemCategory.Consumable => new Color(0.4f, 0.8f, 0.4f),
            _ => new Color(0.75f, 0.5f, 0.9f) // Misc: trophies
        };

        public static string GetCategoryName(ItemCategory category) => category switch
        {
            ItemCategory.RawResource => "Sirovina",
            ItemCategory.Material => "Materijal",
            ItemCategory.Weapon => "Oružje",
            ItemCategory.Tool => "Alat",
            ItemCategory.Armor => "Oklop",
            ItemCategory.Consumable => "Potrošno",
            _ => "Trofej / ostalo"
        };

        private static string DescribeEquipment(PlayerController player)
        {
            if (!player.TryGetComponent(out EquipmentUpgrades upgrades) || upgrades.Config == null) return string.Empty;

            var sb = new StringBuilder();
            foreach (UpgradeSlot slot in System.Enum.GetValues(typeof(UpgradeSlot)))
            {
                int tier = upgrades.GetTier(slot);
                var tiers = upgrades.Config.GetTiers(slot);
                string tierName = tier > 0 && tiers != null && tier <= tiers.Count ? tiers[tier - 1].Name : "osnovno";
                sb.Append($"{EquipmentUpgradeSO.GetSlotName(slot)}: \v<color=#FFD27A>{tier}/{EquipmentUpgradeSO.MaxTier}</color>  {tierName}\n");
            }

            return sb.ToString();
        }

        // =====================================================================
        // TOOLTIP
        // =====================================================================

        private void UpdateTooltip()
        {
            var entry = _hovered != null && _hovered.Root.activeSelf ? _hovered.Entry : null;
            var mouse = Mouse.current;
            if (entry == null || mouse == null)
            {
                if (_tooltip.gameObject.activeSelf) _tooltip.gameObject.SetActive(false);
                return;
            }

            var sb = new StringBuilder();
            sb.Append($"<b>{entry.Name}</b>");
            if (entry.Amount > 1) sb.Append($"  <color=#BBBBBB>×{entry.Amount}</color>");
            string hex = ColorUtility.ToHtmlStringRGB(GetCategoryColor(entry.Category));
            sb.Append($"\n<size=85%><color=#{hex}>{GetCategoryName(entry.Category)}</color></size>");
            if (!string.IsNullOrEmpty(entry.Description)) sb.Append($"\n{entry.Description}");
            if (entry.SellPrice > 0) sb.Append($"\n<color=#FFD27A>Trgovac plaća: {entry.SellPrice} groša</color>");
            _tooltipText.text = sb.ToString();

            _tooltip.gameObject.SetActive(true);
            _tooltipText.ForceMeshUpdate();
            float height = Mathf.Max(70f, _tooltipText.preferredHeight + 24f);
            _tooltip.sizeDelta = new Vector2(380f, height);

            // Next to the cursor, kept on screen (canvas units = screen pixels scaled by the canvas).
            var canvas = _tooltip.GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 position = mouse.position.ReadValue() / scale + new Vector2(18f, -18f);
            Vector2 screen = new Vector2(Screen.width, Screen.height) / scale;
            if (position.x + 380f > screen.x) position.x -= 380f + 36f;
            if (position.y - height < 0f) position.y = height;
            _tooltip.anchoredPosition = position;
        }
    }
}
