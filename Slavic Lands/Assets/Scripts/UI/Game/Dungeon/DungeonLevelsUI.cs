using System.Collections.Generic;
using Core;
using Gameplay.Dungeon;
using TMPro;
using UI.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Game.Dungeon
{
    /// <summary>
    /// Dungeon travel menu (E at an entrance or exit). Button 0 = surface, button i = dungeon level i.
    /// The current level is gold, locked levels are dark. Esc closes the menu.
    /// </summary>
    public class DungeonLevelsUI : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private List<Button> _levels = new List<Button>();

        private GameObject _player;
        private bool _styled;

        public static DungeonLevelsUI Instance;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(this);
            }
        }

        private void Start()
        {
            UpdateLevelsUI();
        }

        private void Update()
        {
            if (!IsOpen) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Close();

            // Walking away closes the menu
            if (_player != null && DungeonManager.Instance != null)
            {
                float nearest = float.MaxValue;
                foreach (var entry in DungeonManager.Instance.Levels)
                    if (entry != null) nearest = Mathf.Min(nearest, Vector2.Distance(entry.transform.position, _player.transform.position));
                foreach (var exit in DungeonLevelExit.All)
                    nearest = Mathf.Min(nearest, Vector2.Distance(exit.transform.position, _player.transform.position));
                if (nearest > 4f) Close();
            }
        }

        /// <summary>Legacy overload used by older entrance code.</summary>
        public void Open(DungeonEntranceController entranceController) => Open(Gameplay.Player.PlayerController.Instance?.gameObject);

        public void Open(GameObject player)
        {
            _player = player;
            _panel.SetActive(true);
            UpdateLevelsUI();
            UIInputBlocker.SetBlocked(this, true);
        }

        public void Close()
        {
            _panel.SetActive(false);
            UIInputBlocker.SetBlocked(this, false);
        }

        /// <summary>The scene has buttons for the surface + 3 levels; the missing ones are cloned from the last button.</summary>
        private void EnsureButtons(int needed)
        {
            if (_levels.Count == 0 || _levels.Count >= needed) return;

            var template = _levels[_levels.Count - 1];
            if (template == null) return;

            for (int i = _levels.Count; i < needed; i++)
            {
                var clone = Instantiate(template, template.transform.parent);
                clone.name = $"LevelUI {i}";
                // Fresh event: the template's persistent call would select its own level.
                clone.onClick = new Button.ButtonClickedEvent();
                int level = i;
                clone.onClick.AddListener(() => SelectLevel(level));
                _levels.Add(clone);
            }
        }

        /// <summary>Parchment window: the surface in its own row, below it the levels in rows of four.</summary>
        private void ApplyLook()
        {
            if (_styled || _levels.Count == 0 || _levels[0] == null) return;
            _styled = true;

            const float buttonHeight = 74f;
            const float gap = 16f;

            var grid = _levels[0].transform.parent.GetComponent<GridLayoutGroup>();
            var gridRect = (RectTransform)grid.transform;
            if (grid.TryGetComponent(out Image oldBackground)) oldBackground.enabled = false;

            var center = new Vector2(0.5f, 0.5f);
            var window = RuntimeUIFactory.CreateRect("Window", gridRect.parent, center, center, Vector2.zero, new Vector2(1000f, 620f));
            window.SetSiblingIndex(gridRect.GetSiblingIndex());
            RuntimeUIFactory.StyleWindow(window, new Color(0.12f, 0.1f, 0.08f, 0.97f));

            var title = RuntimeUIFactory.CreateText("Title", window, 40f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(700f, 60f));
            title.text = "Tamnica";

            var hint = RuntimeUIFactory.CreateText("Hint", window, 20f);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(860f, 32f));
            hint.text = "Zlatno: ovde si. Zatamnjeno: zaključan nivo.";
            hint.color = new Color(0.87f, 0.8f, 0.69f);

            RuntimeUIFactory.CreateButton("Close", window, "X", Close, Vector2.one, new Vector2(-65f, -62f), new Vector2(50f, 50f), 30f);

            Place(gridRect, center, new Vector2(0f, -10f), new Vector2(868f, 4f * buttonHeight + 3f * gap));
            grid.padding = new RectOffset(0, 0, Mathf.RoundToInt(buttonHeight + gap), 0);
            grid.cellSize = new Vector2(205f, buttonHeight);
            grid.spacing = new Vector2(gap, gap);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            foreach (var button in _levels)
            {
                if (button == null) continue;
                RuntimeUIFactory.StyleButton(button);

                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label == null) continue;
                label.enableAutoSizing = false;
                label.fontSize = 28f;
                label.color = Color.white;
                label.outlineWidth = 0.2f;
                label.outlineColor = new Color32(0, 0, 0, 200);
            }

            var surface = _levels[0].gameObject.AddComponent<LayoutElement>();
            surface.ignoreLayout = true;
            Place((RectTransform)surface.transform, new Vector2(0.5f, 1f), new Vector2(0f, -buttonHeight / 2f), new Vector2(868f, buttonHeight));
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public void UpdateLevelsUI()
        {
            var manager = DungeonManager.Instance;
            if (manager == null) return;

            EnsureButtons(manager.Levels.Count);
            if (IsOpen) ApplyLook(); // TMP outlines need an active object

            for (int i = 0; i < _levels.Count; i++)
            {
                if (_levels[i] == null) continue;

                bool exists = i < manager.Levels.Count;
                bool unlocked = exists && manager.IsUnlocked(i);
                _levels[i].gameObject.SetActive(exists);
                _levels[i].interactable = unlocked;

                _levels[i].GetComponent<Image>().color =
                    i == manager.CurrentLevel ? RuntimeUIFactory.ButtonActiveColor : RuntimeUIFactory.ButtonColor;

                var label = _levels[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = DungeonManager.GetLevelLabel(i);
                    label.color = unlocked ? Color.white : new Color(0.62f, 0.55f, 0.47f);
                }
            }
        }

        /// <summary>Called by the level buttons (UnityEvent int argument).</summary>
        public void SelectLevel(int level)
        {
            var manager = DungeonManager.Instance;
            var player = _player != null ? _player : Gameplay.Player.PlayerController.Instance?.gameObject;
            if (manager != null && manager.TravelTo(level, player))
                Close();
        }
    }
}
