using System.Collections.Generic;
using System.Text;
using Data.Crafting;
using Data.Items;
using Data.Shop;
using Gameplay.Crafting;
using Gameplay.Player;
using Gameplay.Shop;
using TMPro;
using UI.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Shop
{
    public enum ShopTabMode
    {
        Buy,
        Sell,
        Craft,
        Upgrade
    }

    /// <summary>
    /// Master UI controller managing the unified Shop and Crafting interface for Market and Blacksmith.
    /// Updated to support Trade (Buy/Sell/Craft) and Upgrade views.
    /// </summary>
    public class ShopUIController : MonoBehaviour
    {
        public static ShopUIController Instance { get; private set; }

        [SerializeField] private ShopItemSlotUI _itemSlotPrefab;
        [SerializeField] private ShopRecipeSlotUI _recipeSlotPrefab;

        /// <summary>True while the shop window is shown (the pause menu does not open over it).</summary>
        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        // Built in code (BuildWindow), same look as the forge and the inventory.
        private GameObject _panelRoot;
        private TMP_Text _shopTitleText;
        private TMP_Text _playerGoldText;
        private Button _tabBuyButton;
        private Button _tabSellButton;
        private Button _tabCraftButton;
        private Button _tabUpgradeButton;
        private ScrollRect _scroll;
        private Transform _itemsContainer;
        private TMP_Text _emptyText;
        private GameObject _detailPanelRoot;
        private Image _detailIconImage;
        private TMP_Text _detailTitleText;
        private TMP_Text _detailDescriptionText;
        private TMP_Text _detailRequirementsText;
        private TMP_Text _detailTotalCostText;
        private TMP_Text _quantityText;
        private Button _maxQtyButton;
        private Button _actionButton;
        private TMP_Text _actionButtonText;
        private TMP_Text _statusMessageText;

        private ShopTabMode _currentTab = ShopTabMode.Buy;
        private ShopSO _activeShop;
        private ShopItemEntry _selectedItemEntry;
        private CraftingRecipeSO _selectedRecipe;
        private int _currentQuantity = 1;

        private readonly List<GameObject> _spawnedSlots = new List<GameObject>();

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);

            BuildWindow();
            _panelRoot.SetActive(false);
        }

        private void BuildWindow()
        {
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Shop UI]", 120);
            var dim = RuntimeUIFactory.CreateImage("Dim", canvas.transform, new Color(0f, 0f, 0f, 0.55f));
            dim.raycastTarget = true;
            _panelRoot = dim.gameObject;

            var top = new Vector2(0.5f, 1f);
            var center = new Vector2(0.5f, 0.5f);
            var window = RuntimeUIFactory.CreateRect("Window", dim.transform, center, center, Vector2.zero, new Vector2(1180f, 800f));
            RuntimeUIFactory.StyleWindow(window, new Color(0.12f, 0.1f, 0.08f, 0.97f));

            _shopTitleText = AddText("Title", window, 40f, TextAlignmentOptions.Center, top, new Vector2(0f, -52f), new Vector2(560f, 60f));
            _playerGoldText = AddText("Gros", window, 28f, TextAlignmentOptions.Right, Vector2.one, new Vector2(-215f, -52f), new Vector2(230f, 40f));
            RuntimeUIFactory.CreateButton("Close", window, "X", CloseShopUI, Vector2.one, new Vector2(-60f, -52f), new Vector2(50f, 50f), 30f);

            // Tabs; the ones this shop does not have are hidden and leave no gap.
            var tabs = RuntimeUIFactory.CreateRect("Tabs", window, top, center, new Vector2(0f, -122f), new Vector2(1060f, 54f));
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 12f;
            tabLayout.childControlWidth = tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = tabLayout.childForceExpandHeight = true;
            _tabBuyButton = AddTab(tabs, "Kupi", ShopTabMode.Buy);
            _tabSellButton = AddTab(tabs, "Prodaj", ShopTabMode.Sell);
            _tabCraftButton = AddTab(tabs, "Izrada", ShopTabMode.Craft);
            _tabUpgradeButton = AddTab(tabs, "Unapredi opremu", ShopTabMode.Upgrade);

            BuildList(window);
            BuildDetails(window);

            _statusMessageText = AddText("Status", window, 24f, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1060f, 40f));
        }

        private void BuildList(RectTransform window)
        {
            var corner = new Vector2(0f, 1f);
            var list = RuntimeUIFactory.CreateRect("List", window, corner, corner, new Vector2(60f, -165f), new Vector2(640f, 545f));
            AddPanel(list);

            var viewport = RuntimeUIFactory.CreateRect("Viewport", list, corner, corner, Vector2.zero, Vector2.zero);
            RuntimeUIFactory.Stretch(viewport);
            viewport.offsetMin = new Vector2(10f, 10f);
            viewport.offsetMax = new Vector2(-30f, -10f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = RuntimeUIFactory.CreateRect("Content", viewport, corner, corner, Vector2.zero, Vector2.zero);
            content.anchorMax = Vector2.one;
            var rows = content.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 8f;
            rows.childControlWidth = rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _itemsContainer = content;

            var bar = RuntimeUIFactory.CreateRect("Scrollbar", list, Vector2.one, new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchoredPosition = new Vector2(-10f, 0f);
            bar.sizeDelta = new Vector2(10f, -20f);
            bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            var handle = RuntimeUIFactory.CreateRect("Handle", bar, corner, corner, Vector2.zero, Vector2.zero);
            RuntimeUIFactory.Stretch(handle);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.85f, 0.68f, 0.4f);
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;

            _scroll = list.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 40f;
            _scroll.verticalScrollbar = scrollbar;
            _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            _emptyText = RuntimeUIFactory.CreateText("Empty", list, 24f);
        }

        private void BuildDetails(RectTransform window)
        {
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var panel = RuntimeUIFactory.CreateRect("Details", window, Vector2.one, Vector2.one, new Vector2(-60f, -165f), new Vector2(400f, 545f));
            AddPanel(panel);

            // Everything inside is hidden until something is chosen.
            var details = RuntimeUIFactory.CreateRect("Content", panel, top, top, Vector2.zero, Vector2.zero);
            RuntimeUIFactory.Stretch(details);
            _detailPanelRoot = details.gameObject;

            _detailTitleText = AddText("Title", details, 28f, TextAlignmentOptions.Center, top, new Vector2(0f, -42f), new Vector2(370f, 64f));
            var icon = RuntimeUIFactory.CreateRect("Icon", details, top, new Vector2(0.5f, 0.5f), new Vector2(0f, -122f), new Vector2(84f, 84f));
            _detailIconImage = icon.gameObject.AddComponent<Image>();
            _detailIconImage.preserveAspect = true;
            _detailDescriptionText = AddText("Description", details, 20f, TextAlignmentOptions.Top, top, new Vector2(0f, -220f), new Vector2(360f, 96f));
            _detailRequirementsText = AddText("Requirements", details, 20f, TextAlignmentOptions.Top, top, new Vector2(0f, -318f), new Vector2(360f, 84f));
            foreach (var text in new[] { _detailTitleText, _detailDescriptionText, _detailRequirementsText })
            {
                text.enableAutoSizing = true;
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = 14f;
            }

            RuntimeUIFactory.CreateButton("Minus", details, "-", DecreaseQuantity, bottom, new Vector2(-155f, 155f), new Vector2(50f, 50f), 30f);
            _quantityText = AddText("Quantity", details, 28f, TextAlignmentOptions.Center, bottom, new Vector2(-75f, 155f), new Vector2(100f, 50f));
            RuntimeUIFactory.CreateButton("Plus", details, "+", IncreaseQuantity, bottom, new Vector2(5f, 155f), new Vector2(50f, 50f), 30f);
            _maxQtyButton = RuntimeUIFactory.CreateButton("All", details, "Sve", () => SetQuantity(GetOwned(_selectedItemEntry)), bottom,
                new Vector2(120f, 155f), new Vector2(120f, 50f), 24f);

            _detailTotalCostText = AddText("Total", details, 22f, TextAlignmentOptions.Center, bottom, new Vector2(0f, 103f), new Vector2(370f, 34f));
            _actionButton = RuntimeUIFactory.CreateButton("Action", details, "Kupi", ExecuteAction, bottom, new Vector2(0f, 48f), new Vector2(360f, 60f), 28f);
            _actionButtonText = _actionButton.GetComponentInChildren<TMP_Text>();
        }

        private Button AddTab(Transform tabs, string label, ShopTabMode mode) =>
            RuntimeUIFactory.CreateButton(label, tabs, label, () => SetTab(mode), Vector2.zero, Vector2.zero, Vector2.zero, 26f);

        private static void AddPanel(RectTransform rect) =>
            rect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.22f);

        private static TMP_Text AddText(string name, Transform parent, float size, TextAlignmentOptions alignment,
            Vector2 anchor, Vector2 position, Vector2 box)
        {
            var text = RuntimeUIFactory.CreateText(name, parent, size, alignment);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            return text;
        }

        private void Start()
        {
            if (ShopManager.Instance != null)
            {
                ShopManager.Instance.OnShopOpened += OpenShopUI;
                ShopManager.Instance.OnShopClosed += CloseShopUI;
                ShopManager.Instance.OnTransactionCompleted += HandleTransactionCompleted;
            }

            if (CraftingManager.Instance != null)
            {
                CraftingManager.Instance.OnCraftCompleted += HandleCraftCompleted;
            }
        }

        private void OnDestroy()
        {
            if (ShopManager.Instance != null)
            {
                ShopManager.Instance.OnShopOpened -= OpenShopUI;
                ShopManager.Instance.OnShopClosed -= CloseShopUI;
                ShopManager.Instance.OnTransactionCompleted -= HandleTransactionCompleted;
            }

            if (CraftingManager.Instance != null)
            {
                CraftingManager.Instance.OnCraftCompleted -= HandleCraftCompleted;
            }
        }

        private void Update()
        {
            if (_panelRoot != null && _panelRoot.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    CloseShopUI();
                }
            }
        }

        public void OpenShopUI(ShopSO shop)
        {
            _activeShop = shop;
            if (_activeShop == null) return;

            if (_panelRoot != null)
                _panelRoot.SetActive(true);

            if (_shopTitleText != null)
                _shopTitleText.text = _activeShop.ShopTitle;

            // Update tab visibility based on shop type
            if (_tabCraftButton != null)
                _tabCraftButton.gameObject.SetActive(_activeShop.SupportsCrafting);
            
            if (_tabUpgradeButton != null)
                _tabUpgradeButton.gameObject.SetActive(_activeShop.ShopType == ShopType.Blacksmith);

            if (PlayerController.Instance != null && PlayerController.Instance.PlayerMovement != null)
            {
                PlayerController.Instance.PlayerMovement.SetMovementLock(true);
            }

            // The smith only buys ore, so he has no "Kupi" tab.
            bool sells = HasItems(entry => entry.CanBuy);
            _tabBuyButton.gameObject.SetActive(sells);
            _tabSellButton.gameObject.SetActive(HasItems(entry => entry.CanSell));

            SetTab(sells ? ShopTabMode.Buy : ShopTabMode.Sell);
        }

        public void CloseShopUI()
        {
            if (_panelRoot != null)
                _panelRoot.SetActive(false);

            _activeShop = null;
            _selectedItemEntry = null;
            _selectedRecipe = null;

            if (ShopManager.Instance != null && ShopManager.Instance.IsShopOpen)
            {
                ShopManager.Instance.CloseShop();
            }

            if (PlayerController.Instance != null && PlayerController.Instance.PlayerMovement != null)
            {
                PlayerController.Instance.PlayerMovement.SetMovementLock(false);
            }
        }

        public void SetTab(ShopTabMode mode)
        {
            // Phase 3: smith upgrades live in their own window.
            if (mode == ShopTabMode.Upgrade)
            {
                CloseShopUI();
                UpgradeUI.Open();
                return;
            }

            _currentTab = mode;
            _selectedItemEntry = null;
            _selectedRecipe = null;
            _currentQuantity = 1;

            ClearStatus();
            Highlight(_tabBuyButton, mode == ShopTabMode.Buy);
            Highlight(_tabSellButton, mode == ShopTabMode.Sell);
            Highlight(_tabCraftButton, mode == ShopTabMode.Craft);

            UpdateGoldDisplay();
            RefreshGrid();
            RefreshDetails();
            _scroll.verticalNormalizedPosition = 1f;
        }

        private static void Highlight(Button tab, bool active) =>
            tab.GetComponent<Image>().color = active ? RuntimeUIFactory.ButtonActiveColor : RuntimeUIFactory.ButtonColor;

        private bool HasItems(System.Predicate<ShopItemEntry> match)
        {
            foreach (var entry in _activeShop.Items)
                if (entry != null && entry.Item != null && match(entry)) return true;
            return false;
        }

        /// <summary>How many of this item the player has (resources or inventory).</summary>
        private static int GetOwned(ShopItemEntry entry)
        {
            var player = PlayerController.Instance;
            if (entry == null || entry.Item == null || player == null) return 0;
            if (entry.Item.IsRawResource && player.PlayerResources != null)
                return player.PlayerResources.GetResource(entry.Item.ResourceType);
            return player.Inventory != null ? player.Inventory.GetItemCount(entry.Item) : 0;
        }

        private void UpdateGoldDisplay()
        {
            if (_playerGoldText != null)
            {
                int gold = PlayerController.Instance != null && PlayerController.Instance.PlayerResources != null
                    ? PlayerController.Instance.PlayerResources.GetGros()
                    : 0;
                _playerGoldText.text = $"Groš: {gold}";
            }
        }

        private void RefreshGrid()
        {
            foreach (var slot in _spawnedSlots)
            {
                Destroy(slot);
            }
            _spawnedSlots.Clear();

            if (_activeShop == null || _itemsContainer == null) return;

            if (_currentTab == ShopTabMode.Craft)
            {
                // Populate recipes
                if (_recipeSlotPrefab == null) return;

                foreach (var recipe in _activeShop.CraftingRecipes)
                {
                    if (recipe == null) continue;

                    ShopRecipeSlotUI slot = Instantiate(_recipeSlotPrefab, _itemsContainer);
                    slot.Setup(recipe, SelectRecipe);
                    slot.SetSelected(recipe == _selectedRecipe);
                    _spawnedSlots.Add(slot.gameObject);
                }
            }
            else
            {
                // Populate items (Buy or Sell)
                if (_itemSlotPrefab == null) return;

                bool isBuy = _currentTab == ShopTabMode.Buy;
                foreach (var entry in _activeShop.Items)
                {
                    if (entry == null || entry.Item == null) continue;

                    if (isBuy && !entry.CanBuy) continue;
                    if (!isBuy && !entry.CanSell) continue;

                    ShopItemSlotUI slot = Instantiate(_itemSlotPrefab, _itemsContainer);
                    slot.Setup(entry, isBuy, GetOwned(entry), SelectItem);
                    slot.SetSelected(entry == _selectedItemEntry);
                    _spawnedSlots.Add(slot.gameObject);
                }
            }

            _emptyText.text = _spawnedSlots.Count > 0 ? string.Empty : "Trenutno nema ničega u ponudi.";
        }

        private void SelectItem(ShopItemSlotUI slot)
        {
            _selectedItemEntry = slot.Entry;
            _selectedRecipe = null;
            _currentQuantity = 1;

            // Highlight in grid
            foreach (var s in _itemsContainer.GetComponentsInChildren<ShopItemSlotUI>())
            {
                s.SetSelected(s == slot);
            }

            RefreshDetails();
        }

        private void SelectRecipe(ShopRecipeSlotUI slot)
        {
            _selectedRecipe = slot.Recipe;
            _selectedItemEntry = null;
            _currentQuantity = 1;

            // Highlight in grid
            foreach (var s in _itemsContainer.GetComponentsInChildren<ShopRecipeSlotUI>())
            {
                s.SetSelected(s == slot);
            }

            RefreshDetails();
        }

        private void RefreshDetails()
        {
            if (_selectedItemEntry == null && _selectedRecipe == null)
            {
                if (_detailPanelRoot != null)
                    _detailPanelRoot.SetActive(false);
                return;
            }

            if (_detailPanelRoot != null)
                _detailPanelRoot.SetActive(true);

            bool selling = _currentTab == ShopTabMode.Sell && _selectedItemEntry != null;
            int ownedForSale = selling ? GetOwned(_selectedItemEntry) : 0;
            // After a sale there may be fewer left than the chosen quantity.
            if (selling) _currentQuantity = Mathf.Clamp(_currentQuantity, 1, Mathf.Max(1, ownedForSale));

            _quantityText.text = _currentQuantity.ToString();
            _maxQtyButton.gameObject.SetActive(selling);
            _actionButton.interactable = !selling || ownedForSale > 0;

            if (_selectedItemEntry != null)
            {
                var item = _selectedItemEntry.Item;
                if (_detailIconImage != null)
                {
                    _detailIconImage.sprite = item.Icon;
                    _detailIconImage.enabled = item.Icon != null;
                }

                if (_detailTitleText != null)
                    _detailTitleText.text = item.ItemName;

                if (_detailDescriptionText != null)
                    _detailDescriptionText.text = item.Description;

                if (_detailRequirementsText != null)
                    _detailRequirementsText.text = $"Kategorija: {GetCategoryName(item.Category)}\nImaš: {GetOwned(_selectedItemEntry)}";

                if (_currentTab == ShopTabMode.Buy)
                {
                    int total = _selectedItemEntry.GetEffectiveBuyPrice() * _currentQuantity;
                    if (_detailTotalCostText != null)
                        _detailTotalCostText.text = $"Ukupna cena: {total} groša";

                    if (_actionButtonText != null)
                        _actionButtonText.text = "Kupi";
                }
                else
                {
                    int total = _selectedItemEntry.GetEffectiveSellPrice() * _currentQuantity;
                    if (_detailTotalCostText != null)
                        _detailTotalCostText.text = $"Ukupna zarada: {total} groša";

                    if (_actionButtonText != null)
                        _actionButtonText.text = "Prodaj";
                }
            }
            else if (_selectedRecipe != null)
            {
                var resultItem = _selectedRecipe.ResultItem;
                if (_detailIconImage != null)
                {
                    _detailIconImage.sprite = resultItem.Icon;
                    _detailIconImage.enabled = resultItem.Icon != null;
                }

                if (_detailTitleText != null)
                    _detailTitleText.text = $"{_selectedRecipe.RecipeName} x({_selectedRecipe.ResultAmount * _currentQuantity})";

                if (_detailDescriptionText != null)
                    _detailDescriptionText.text = _selectedRecipe.Description;

                // Ingredients check
                var sb = new StringBuilder("Potrebni materijali:\n");
                var player = PlayerController.Instance;

                foreach (var ing in _selectedRecipe.Ingredients)
                {
                    int needed = ing.Amount * _currentQuantity;
                    int owned = 0;
                    if (player != null)
                    {
                        if (ing.UseRawResourceType && player.PlayerResources != null)
                            owned = player.PlayerResources.GetResource(ing.RawResource);
                        else if (ing.Item != null)
                        {
                            if (ing.Item.IsRawResource && player.PlayerResources != null)
                                owned = player.PlayerResources.GetResource(ing.Item.ResourceType);
                            else if (player.Inventory != null)
                                owned = player.Inventory.GetItemCount(ing.Item);
                        }
                    }

                    string statusColor = owned >= needed ? "<color=#44FF44>" : "<color=#FF4444>";
                    sb.AppendLine($" - {ing.GetDisplayName()}: {statusColor}{owned}/{needed}</color>");
                }

                if (_detailRequirementsText != null)
                    _detailRequirementsText.text = sb.ToString();

                int totalGoldCost = _selectedRecipe.GoldCost * _currentQuantity;
                if (_detailTotalCostText != null)
                {
                    _detailTotalCostText.text = totalGoldCost > 0 ? $"Cena kovanja: {totalGoldCost} groša" : "Besplatno kovanje";
                }

                if (_actionButtonText != null)
                    _actionButtonText.text = "Izradi";
            }
        }

        private void DecreaseQuantity() => SetQuantity(_currentQuantity - 1);

        private void IncreaseQuantity() => SetQuantity(_currentQuantity + 1);

        private void SetQuantity(int quantity)
        {
            _currentQuantity = Mathf.Max(1, quantity); // selling is limited to what the player has in RefreshDetails
            RefreshDetails();
        }

        private void ExecuteAction()
        {
            string message = string.Empty;
            bool success = false;

            if (_currentTab == ShopTabMode.Buy && _selectedItemEntry != null)
            {
                if (ShopManager.Instance != null)
                {
                    success = ShopManager.Instance.TryBuyItem(_selectedItemEntry, _currentQuantity, out message);
                }
            }
            else if (_currentTab == ShopTabMode.Sell && _selectedItemEntry != null)
            {
                if (ShopManager.Instance != null)
                {
                    success = ShopManager.Instance.TrySellItem(_selectedItemEntry, _currentQuantity, out message);
                }
            }
            else if (_currentTab == ShopTabMode.Craft && _selectedRecipe != null)
            {
                if (CraftingManager.Instance != null)
                {
                    success = CraftingManager.Instance.TryCraftRecipe(_selectedRecipe, _currentQuantity, out message);
                }
            }

            SetStatus(message, success);
            UpdateGoldDisplay();
            RefreshGrid();
            RefreshDetails();
        }

        private void HandleTransactionCompleted(ItemSO item, int amount, bool isBuy)
        {
            UpdateGoldDisplay();
            RefreshGrid();
            RefreshDetails();
        }

        private void HandleCraftCompleted(CraftingRecipeSO recipe, int amount)
        {
            UpdateGoldDisplay();
            RefreshGrid();
            RefreshDetails();
        }

        private void SetStatus(string message, bool isSuccess)
        {
            if (_statusMessageText != null)
            {
                string color = isSuccess ? "#44FF44" : "#FF6666";
                _statusMessageText.text = $"<color={color}>{message}</color>";
            }
        }

        private static string GetCategoryName(ItemCategory category) => category switch
        {
            ItemCategory.RawResource => "Sirovina",
            ItemCategory.Material => "Materijal",
            ItemCategory.Weapon => "Oružje",
            ItemCategory.Tool => "Alat",
            ItemCategory.Armor => "Oklop",
            ItemCategory.Consumable => "Potrošno",
            _ => "Ostalo"
        };

        private void ClearStatus()
        {
            if (_statusMessageText != null)
                _statusMessageText.text = string.Empty;
        }
    }
}
