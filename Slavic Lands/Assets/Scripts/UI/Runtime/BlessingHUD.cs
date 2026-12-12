using Gameplay.Shrines;
using TMPro;
using UnityEngine;

namespace UI.Runtime
{
    /// <summary>Top-right HUD line under the quest tracker: the active shrine blessing and its remaining time (Phase 7).</summary>
    public class BlessingHUD : MonoBehaviour
    {
        private TextMeshProUGUI _text;
        private float _nextRefresh;

        public static BlessingHUD Create(Transform canvas)
        {
            var rect = RuntimeUIFactory.CreateRect("BlessingHUD", canvas, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-30f, -310f), new Vector2(460f, 70f));
            var ui = rect.gameObject.AddComponent<BlessingHUD>();
            ui._text = RuntimeUIFactory.CreateText("Text", rect, 22f, TextAlignmentOptions.TopRight);
            ui._text.text = string.Empty;
            return ui;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;

            var active = ShrineBlessing.Active;
            if (active == null)
            {
                _text.text = string.Empty;
                return;
            }

            int seconds = Mathf.CeilToInt(ShrineBlessing.Remaining);
            string color = ColorUtility.ToHtmlStringRGB(active.Color);
            _text.text = $"<color=#{color}>Blagoslov: {active.DeityName}</color> {seconds / 60}:{seconds % 60:00}";
        }
    }
}
