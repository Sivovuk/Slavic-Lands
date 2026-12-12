using System.Collections.Generic;
using Core;
using Gameplay.Dungeon;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI.Game.Dungeon
{
    /// <summary>
    /// Dungeon travel menu (E at an entrance or exit). Button 0 = surface, button i = dungeon level i.
    /// Locked levels are greyed out. Esc closes the menu.
    /// </summary>
    public class DungeonLevelsUI : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private List<Button> _levels = new List<Button>();

        private GameObject _player;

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
            UpdateLevelsUI();
            _panel.SetActive(true);
            UIInputBlocker.SetBlocked(this, true);
        }

        public void Close()
        {
            _panel.SetActive(false);
            UIInputBlocker.SetBlocked(this, false);
        }

        /// <summary>
        /// Phase 4: the scene has buttons for the surface + 3 levels. Missing ones (levels 4-12) are cloned from the
        /// last button and laid out in columns of 7 (or by the parent's layout group, if it has one).
        /// </summary>
        private void EnsureButtons(int needed)
        {
            if (_levels.Count == 0 || _levels.Count >= needed) return;

            var template = _levels[_levels.Count - 1];
            if (template == null) return;

            var parent = template.transform.parent;
            bool hasLayout = parent != null && parent.GetComponent<LayoutGroup>() != null;
            var first = _levels[0] != null ? (RectTransform)_levels[0].transform : (RectTransform)template.transform;
            var second = _levels.Count > 1 && _levels[1] != null ? (RectTransform)_levels[1].transform : first;
            Vector2 step = second.anchoredPosition - first.anchoredPosition;
            if (step == Vector2.zero) step = new Vector2(0f, -(first.rect.height + 10f));
            float columnWidth = first.rect.width + 20f;
            const int perColumn = 7;

            for (int i = _levels.Count; i < needed; i++)
            {
                var clone = Instantiate(template, parent);
                clone.name = $"{template.name}_{i}";
                // Fresh event: the template's persistent call would select its own level.
                clone.onClick = new Button.ButtonClickedEvent();
                int level = i;
                clone.onClick.AddListener(() => SelectLevel(level));

                if (!hasLayout)
                {
                    var rect = (RectTransform)clone.transform;
                    rect.anchoredPosition = first.anchoredPosition + step * (i % perColumn) + new Vector2(columnWidth * (i / perColumn), 0f);
                }

                _levels.Add(clone);
            }

            if (!hasLayout)
            {
                // Re-place the original buttons too, so columns line up.
                for (int i = 0; i < _levels.Count && i < perColumn; i++)
                    if (_levels[i] != null)
                        ((RectTransform)_levels[i].transform).anchoredPosition = first.anchoredPosition + step * i;
            }
        }

        public void UpdateLevelsUI()
        {
            var manager = DungeonManager.Instance;
            if (manager == null) return;

            EnsureButtons(manager.Levels.Count);

            for (int i = 0; i < _levels.Count; i++)
            {
                if (_levels[i] == null) continue;

                bool exists = i < manager.Levels.Count;
                bool unlocked = exists && manager.IsUnlocked(i);
                _levels[i].gameObject.SetActive(exists);
                _levels[i].interactable = unlocked;

                var label = _levels[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    string text = DungeonManager.GetLevelLabel(i);
                    if (i == manager.CurrentLevel) text += " (ovde si)";
                    else if (!unlocked) text += " - zaključan";
                    label.text = text;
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
