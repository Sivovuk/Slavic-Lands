using TMPro;
using UnityEngine;

namespace UI.Runtime
{
    /// <summary>
    /// Message in the middle of the screen ("Nedostaje: Perje 0/1", "Gard je probijen!").
    /// Call <see cref="Show"/> from anywhere; the newest message replaces the previous one.
    /// </summary>
    public class ScreenMessageUI : MonoBehaviour
    {
        public static ScreenMessageUI Instance { get; private set; }

        private TextMeshProUGUI _text;
        private CanvasGroup _group;
        private float _hideAt;
        private const float FadeTime = 0.3f;

        public static void Show(string message, float duration = 2f)
        {
            if (Instance == null)
            {
                Debug.Log($"[Message] {message}");
                return;
            }

            Instance.ShowInternal(message, duration);
        }

        public static ScreenMessageUI Create(Transform canvas)
        {
            var rect = RuntimeUIFactory.CreateRect("ScreenMessage", canvas, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(900f, 90f));
            var ui = rect.gameObject.AddComponent<ScreenMessageUI>();
            ui._group = rect.gameObject.AddComponent<CanvasGroup>();
            ui._group.alpha = 0f;
            ui._text = RuntimeUIFactory.CreateHudLabel("Label", rect, new Vector2(0.5f, 0.5f), Vector2.zero, 36f,
                TextAlignmentOptions.Center);
            ui._text.fontStyle = FontStyles.Bold;
            return ui;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void ShowInternal(string message, float duration)
        {
            RuntimeUIFactory.SetHudText(_text, message);
            _hideAt = Time.unscaledTime + duration;
            _group.alpha = 1f;
        }

        private void Update()
        {
            if (_group.alpha <= 0f) return;
            float remaining = _hideAt - Time.unscaledTime;
            _group.alpha = remaining > FadeTime ? 1f : Mathf.Clamp01(remaining / FadeTime);
        }
    }
}
