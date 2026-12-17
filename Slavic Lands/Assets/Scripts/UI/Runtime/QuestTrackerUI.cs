using Gameplay.Quests;
using TMPro;
using UnityEngine;

namespace UI.Runtime
{
    /// <summary>Top-right HUD line with the elder's active quest and its progress.</summary>
    public class QuestTrackerUI : MonoBehaviour
    {
        private TextMeshProUGUI _text;
        private float _nextRefresh;

        public static QuestTrackerUI Create(Transform canvas)
        {
            var rect = RuntimeUIFactory.CreateRect("QuestTracker", canvas, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -74f), new Vector2(460f, 130f));
            var ui = rect.gameObject.AddComponent<QuestTrackerUI>();
            ui._text = RuntimeUIFactory.CreateHudLabel("Label", rect, Vector2.one, Vector2.zero, 24f, TextAlignmentOptions.TopRight);
            RuntimeUIFactory.SetHudText(ui._text, string.Empty);
            return ui;
        }

        private void Update()
        {
            // Cheap polling: deliver quests depend on resource counts that change all the time.
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;

            var quests = QuestManager.Instance;
            RuntimeUIFactory.SetHudText(_text, quests != null ? quests.GetTrackerText() : string.Empty);
        }
    }
}
