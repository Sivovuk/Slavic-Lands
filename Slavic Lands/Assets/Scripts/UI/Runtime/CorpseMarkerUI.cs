using Gameplay.Death;
using Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Corpse Run marker (Phase 5). While dropped resources wait somewhere, a pulsing arrow at the screen edge
    /// points at them with the distance. When the corpse is on screen the arrow sits above it instead.
    /// Lives on the Phase 1 overlay canvas.
    /// </summary>
    public class CorpseMarkerUI : MonoBehaviour
    {
        private const float EdgeMargin = 70f;
        private const float BottomMargin = 270f;    // stays above the bars and the quick slots

        private RectTransform _root;
        private RectTransform _arrow;
        private TextMeshProUGUI _label;
        private RectTransform _canvasRect;

        public static CorpseMarkerUI Create(Transform canvas)
        {
            var root = RuntimeUIFactory.CreateRect("CorpseMarker", canvas, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(160f, 90f));
            var ui = root.gameObject.AddComponent<CorpseMarkerUI>();
            ui._root = root;
            ui._canvasRect = (RectTransform)canvas;

            ui._arrow = RuntimeUIFactory.CreateRect("Arrow", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 12f), new Vector2(34f, 34f));
            var image = ui._arrow.gameObject.AddComponent<Image>();
            image.sprite = RuntimeUIFactory.WhiteSprite;
            image.color = new Color(0.6f, 0.9f, 1f, 0.95f);
            image.raycastTarget = false;

            // A diamond tip: square rotated 45 degrees with a smaller stem behind it reads as an arrow.
            var stem = RuntimeUIFactory.CreateRect("Stem", ui._arrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-14f, -14f), new Vector2(14f, 14f));
            var stemImage = stem.gameObject.AddComponent<Image>();
            stemImage.sprite = RuntimeUIFactory.WhiteSprite;
            stemImage.color = new Color(0.6f, 0.9f, 1f, 0.6f);
            stemImage.raycastTarget = false;

            ui._label = RuntimeUIFactory.CreateText("Distance", root, 20f);
            var labelRect = ui._label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(200f, 30f);
            labelRect.anchoredPosition = new Vector2(0f, 8f);
            ui._label.color = new Color(0.75f, 0.92f, 1f);

            root.gameObject.SetActive(true);
            ui.SetVisible(false);
            return ui;
        }

        private bool _visible = true;

        private void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            _arrow.gameObject.SetActive(visible);
            _label.gameObject.SetActive(visible);
        }

        private void LateUpdate()
        {
            var corpse = CorpseDrop.Active;
            var player = PlayerController.Instance;
            var cam = Camera.main;
            if (corpse == null || player == null || cam == null)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);

            Vector3 target = corpse.transform.position + Vector3.up * 1.9f;
            Vector3 viewport = cam.WorldToViewportPoint(target);
            bool behind = viewport.z < 0f;
            if (behind) viewport = new Vector3(1f - viewport.x, 1f - viewport.y, -viewport.z);

            Vector2 size = _canvasRect.rect.size;
            Vector2 screen = new Vector2(viewport.x * size.x, viewport.y * size.y);
            bool onScreen = !behind && viewport.x > 0.05f && viewport.x < 0.95f && viewport.y > 0.08f && viewport.y < 0.92f;

            float distance = Vector2.Distance(player.transform.position, corpse.transform.position);
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 6f;

            if (onScreen)
            {
                // Above the corpse, pointing down at it.
                _root.anchoredPosition = screen + new Vector2(0f, 40f + bob);
                _arrow.localRotation = Quaternion.Euler(0f, 0f, -135f);   // tip down (the tip points along +45 deg unrotated)
                _label.text = "Tvoji resursi";
            }
            else
            {
                Vector2 center = size / 2f;
                Vector2 dir = (screen - center);
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                dir.Normalize();

                // Clamp to the screen rectangle (minus a margin).
                Vector2 half = center - new Vector2(EdgeMargin, EdgeMargin);
                float scale = Mathf.Min(Mathf.Abs(half.x / Mathf.Max(0.0001f, Mathf.Abs(dir.x))),
                                        Mathf.Abs(half.y / Mathf.Max(0.0001f, Mathf.Abs(dir.y))));
                Vector2 position = center + dir * scale + dir * bob;
                _root.anchoredPosition = new Vector2(position.x, Mathf.Max(position.y, BottomMargin));

                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                _arrow.localRotation = Quaternion.Euler(0f, 0f, angle - 45f);
                _label.text = $"Leš {Mathf.RoundToInt(distance)} m";
            }
        }
    }
}
