using System.Collections.Generic;
using Core;
using Data.Bestiary;
using Gameplay.Bestiary;
using Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// The Bestiary book (Phase 7), built from code. B opens and closes it, Esc closes it.
    /// Left: every creature (unknown ones show "???"). Right: lore after the first kill, the tip after a few kills.
    /// </summary>
    public class BestiaryUI : MonoBehaviour
    {
        private static BestiaryUI _instance;

        private GameObject _panel;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _body;
        private TextMeshProUGUI _counter;
        private readonly List<(BestiarySO.Entry Entry, Button Button, TextMeshProUGUI Label)> _rows =
            new List<(BestiarySO.Entry, Button, TextMeshProUGUI)>();
        private BestiarySO.Entry _selected;

        public static bool IsOpen => _instance != null && _instance._panel.activeSelf;

        /// <summary>Creates the (hidden) window once per session. Called by the bootstrap.</summary>
        public static void EnsureExists()
        {
            if (_instance != null) return;
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Bestiary UI]", 115);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<BestiaryUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        private void OnEnable() => BestiaryJournal.Changed += HandleChanged;
        private void OnDisable() => BestiaryJournal.Changed -= HandleChanged;

        private void HandleChanged(string kind)
        {
            if (_panel != null && _panel.activeSelf) Refresh();
        }

        private void Build(Transform root)
        {
            var dim = RuntimeUIFactory.CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.6f));
            dim.raycastTarget = true;
            _panel = dim.gameObject;

            var window = RuntimeUIFactory.CreateRect("Window", dim.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1200f, 800f));
            var bg = window.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUIFactory.WhiteSprite;
            bg.color = new Color(0.16f, 0.12f, 0.08f, 0.97f);

            var header = RuntimeUIFactory.CreateText("Header", window, 40f);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(1000f, 60f));
            header.text = "Bestijarijum";

            _counter = RuntimeUIFactory.CreateText("Counter", window, 22f, TextAlignmentOptions.Left);
            SetRect(_counter.rectTransform, new Vector2(0f, 1f), new Vector2(200f, -45f), new Vector2(320f, 40f));
            _counter.color = new Color(0.85f, 0.8f, 0.7f);

            RuntimeUIFactory.CreateButton("Close", window, "X", Hide, new Vector2(1f, 1f), new Vector2(-35f, -35f), new Vector2(50f, 50f), 30f);

            // Creature list: two columns of buttons on the left.
            var entries = BestiarySO.Load().Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                int column = i / 9;
                int row = i % 9;
                var button = RuntimeUIFactory.CreateButton($"Entry_{entry.Kind}", window, "???", () => Select(entry),
                    new Vector2(0f, 1f), new Vector2(125f + column * 230f, -130f - row * 70f), new Vector2(215f, 58f), 22f);
                _rows.Add((entry, button, button.GetComponentInChildren<TextMeshProUGUI>()));
            }

            // Detail page on the right.
            var page = RuntimeUIFactory.CreateRect("Page", window, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-40f, -30f), new Vector2(660f, 660f));
            var pageBg = page.gameObject.AddComponent<Image>();
            pageBg.sprite = RuntimeUIFactory.WhiteSprite;
            pageBg.color = new Color(1f, 0.95f, 0.85f, 0.06f);

            _title = RuntimeUIFactory.CreateText("Title", page, 34f, TextAlignmentOptions.TopLeft);
            SetRect(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(600f, 70f));

            _body = RuntimeUIFactory.CreateText("Body", page, 24f, TextAlignmentOptions.TopLeft);
            SetRect(_body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(600f, 520f));
        }

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (_panel.activeSelf)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.bKey.wasPressedThisFrame) Hide();
                return;
            }

            // Do not open over dialogue, shop or other windows.
            if (keyboard.bKey.wasPressedThisFrame && !UIInputBlocker.IsBlocked && PlayerController.Instance != null)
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
            UIInputBlocker.SetBlocked(this, false);
            PlayerController.Instance?.PlayerMovement?.SetMovementLock(false);
        }

        private void Select(BestiarySO.Entry entry)
        {
            _selected = entry;
            Refresh();
        }

        private void Refresh()
        {
            var journal = BestiaryJournal.Instance;
            int unlocked = 0;

            foreach (var (entry, button, label) in _rows)
            {
                bool known = journal != null && journal.IsUnlocked(entry);
                if (known) unlocked++;
                label.text = known ? entry.DisplayName : "???";
                button.interactable = known;
                label.color = entry == _selected ? new Color(1f, 0.85f, 0.4f) : Color.white;
            }

            _counter.text = $"Otkriveno: {unlocked}/{_rows.Count}";

            if (_selected == null || journal == null || !journal.IsUnlocked(_selected))
            {
                _title.text = string.Empty;
                _body.text = unlocked > 0
                    ? "Izaberi biće sa leve strane."
                    : "Knjiga je prazna. Svako ubijeno biće dobija svoj zapis.";
                return;
            }

            int kills = journal.GetKills(_selected.Kind);
            _title.text = _selected.DisplayName;

            string category = _selected.Category switch
            {
                BestiarySO.Category.Animal => "Životinja",
                BestiarySO.Category.Boss => "Bos tamnice",
                _ => "Biće tamnice"
            };

            string tip = journal.IsTipUnlocked(_selected)
                ? $"<color=#FFD27A>Savet:</color> {_selected.Tip}"
                : $"<color=#999999>Savet se otkriva posle {_selected.KillsForTip} ubijenih ({kills}/{_selected.KillsForTip}).</color>";

            _body.text = $"<color=#BBBBBB>{category} · ubijeno: {kills}</color>\n\n{_selected.Lore}\n\n{tip}";
        }
    }
}
