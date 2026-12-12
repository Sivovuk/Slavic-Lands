using System.Collections.Generic;
using Core;
using Gameplay.Player;
using Gameplay.Resources;
using Gameplay.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Storage chest window (Phase 4): bag on the left, chest on the right.
    /// Click = move 1, Ctrl+click = 10, Shift+click = everything. Esc / X / walking away closes it.
    /// </summary>
    public class StorageUI : MonoBehaviour
    {
        private class Row
        {
            public ResourceType Type;
            public TextMeshProUGUI Bag;
            public TextMeshProUGUI Chest;
            public Button Deposit;
            public Button Withdraw;
        }

        private static StorageUI _instance;

        private GameObject _panel;
        private TextMeshProUGUI _summary;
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
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Storage UI]", 120);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<StorageUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        private void Build(Transform root)
        {
            var dim = RuntimeUIFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.55f));
            dim.raycastTarget = true;
            _panel = dim.gameObject;

            int count = ResourceNames.Displayable.Length;
            float rowHeight = 40f;
            float height = 230f + count * rowHeight;

            var window = RuntimeUIFactory.CreateRect("Window", dim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1000f, height));
            var bg = window.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUIFactory.WhiteSprite;
            bg.color = new Color(0.12f, 0.1f, 0.08f, 0.97f);

            var title = RuntimeUIFactory.CreateText("Title", window, 38f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 56f));
            title.text = "Kovčeg - ono što je ovde ostaje kad pogineš";

            RuntimeUIFactory.CreateButton("Close", window, "X", Hide, new Vector2(1f, 1f), new Vector2(-35f, -35f), new Vector2(50f, 50f), 30f);

            var hint = RuntimeUIFactory.CreateText("Hint", window, 20f);
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(900f, 30f));
            hint.text = "Klik = 1 | Ctrl + klik = 10 | Shift + klik = sve";
            hint.color = new Color(0.85f, 0.8f, 0.7f);

            Header(window, "Predmet", -360f);
            Header(window, "U torbi", -60f);
            Header(window, "U kovčegu", 300f);

            float y = -165f;
            foreach (var type in ResourceNames.Displayable)
            {
                _rows.Add(BuildRow(window, type, y));
                y -= rowHeight;
            }

            RuntimeUIFactory.CreateButton("DepositAll", window, "Ostavi sve >>", DepositAll,
                new Vector2(0.5f, 0f), new Vector2(-160f, 45f), new Vector2(260f, 52f), 24f);
            RuntimeUIFactory.CreateButton("WithdrawAll", window, "<< Uzmi sve", WithdrawAll,
                new Vector2(0.5f, 0f), new Vector2(160f, 45f), new Vector2(260f, 52f), 24f);

            _summary = RuntimeUIFactory.CreateText("Summary", window, 20f, TextAlignmentOptions.Left);
            Place(_summary.rectTransform, new Vector2(0f, 0f), new Vector2(150f, 45f), new Vector2(240f, 50f));
            _summary.color = new Color(0.85f, 0.8f, 0.7f);
        }

        private static void Header(RectTransform window, string text, float x)
        {
            var label = RuntimeUIFactory.CreateText("Header", window, 22f);
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -128f), new Vector2(220f, 30f));
            label.text = $"<b>{text}</b>";
            label.color = new Color(0.95f, 0.85f, 0.55f);
        }

        private Row BuildRow(RectTransform window, ResourceType type, float y)
        {
            var rowRect = RuntimeUIFactory.CreateRect($"Row_{type}", window, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(940f, 36f));
            var img = rowRect.gameObject.AddComponent<Image>();
            img.sprite = RuntimeUIFactory.WhiteSprite;
            img.color = new Color(1f, 1f, 1f, 0.04f);

            var icon = RuntimeUIFactory.CreateRect("Icon", rowRect, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(28f, 0f), new Vector2(26f, 26f));
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.sprite = RuntimeUIFactory.WhiteSprite;
            iconImg.color = ResourceNames.GetColor(type);

            var name = RuntimeUIFactory.CreateText("Name", rowRect, 22f, TextAlignmentOptions.Left);
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(170f, 0f), new Vector2(240f, 40f));
            name.text = ResourceNames.GetDisplayName(type);

            var row = new Row { Type = type };
            row.Bag = RuntimeUIFactory.CreateText("Bag", rowRect, 22f);
            Place(row.Bag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-60f, 0f), new Vector2(140f, 40f));

            row.Deposit = RuntimeUIFactory.CreateButton("Deposit", rowRect, "Ostavi >", () => Move(type, true),
                new Vector2(0.5f, 0.5f), new Vector2(60f, 0f), new Vector2(110f, 30f), 19f);
            row.Withdraw = RuntimeUIFactory.CreateButton("Withdraw", rowRect, "< Uzmi", () => Move(type, false),
                new Vector2(0.5f, 0.5f), new Vector2(180f, 0f), new Vector2(110f, 30f), 19f);

            row.Chest = RuntimeUIFactory.CreateText("Chest", rowRect, 22f);
            Place(row.Chest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300f, 0f), new Vector2(140f, 40f));
            return row;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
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
            if (_panel == null || !_panel.activeSelf) return;
            _panel.SetActive(false);
            UIInputBlocker.SetBlocked(this, false);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(false);
            PlayerController.Instance?.SavePlayer();
        }

        private void Update()
        {
            if (!_panel.activeSelf) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Hide();
        }

        private static int ClickAmount()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return 1;
            if (keyboard.shiftKey.isPressed) return int.MaxValue;
            if (keyboard.ctrlKey.isPressed) return 10;
            return 1;
        }

        private static PlayerStorage GetStorage() =>
            PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerStorage>() : null;

        private void Move(ResourceType type, bool deposit)
        {
            var player = PlayerController.Instance;
            var storage = GetStorage();
            if (player == null || storage == null) return;

            int amount = ClickAmount();
            if (deposit) storage.Deposit(player, type, amount);
            else storage.Withdraw(player, type, amount);
            Refresh();
        }

        private void DepositAll()
        {
            var player = PlayerController.Instance;
            var storage = GetStorage();
            if (player == null || storage == null) return;

            // Gros and arrows stay in the bag (you need them on the way); everything else goes in.
            foreach (var type in ResourceNames.Displayable)
                if (type != ResourceType.Gros && type != ResourceType.Arrows)
                    storage.Deposit(player, type, int.MaxValue);
            Refresh();
        }

        private void WithdrawAll()
        {
            var player = PlayerController.Instance;
            var storage = GetStorage();
            if (player == null || storage == null) return;

            foreach (var type in ResourceNames.Displayable)
                storage.Withdraw(player, type, int.MaxValue);
            Refresh();
        }

        private void Refresh()
        {
            var player = PlayerController.Instance;
            var storage = GetStorage();
            if (player == null || storage == null) return;

            foreach (var row in _rows)
            {
                int bag = player.PlayerResources.GetResource(row.Type);
                int chest = storage.Get(row.Type);
                row.Bag.text = bag.ToString();
                row.Chest.text = chest.ToString();
                row.Bag.color = bag > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                row.Chest.color = chest > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                row.Deposit.interactable = bag > 0;
                row.Withdraw.interactable = chest > 0;
            }

            _summary.text = $"U kovčegu: {storage.TotalItems} kom.";
        }
    }
}
