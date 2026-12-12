using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Tiny helper for building MVP UI from code, so Phase 1 needs no manual scene wiring.
    /// Replace with designed prefabs in a later polish pass - gameplay code only talks to the UI components.
    /// </summary>
    public static class RuntimeUIFactory
    {
        private static Sprite _whiteSprite;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var tex = Texture2D.whiteTexture;
                    // 1x1 world unit, so world-space placeholders can be sized with localScale.
                    _whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                    _whiteSprite.name = "RuntimeWhite";
                }

                return _whiteSprite;
            }
        }

        public static Canvas CreateOverlayCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Purely informational UI - never steal clicks from the game.
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = WhiteSprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Screen-space canvas that receives clicks (menus such as the smith's upgrade window).</summary>
        public static Canvas CreateInteractiveCanvas(string name, int sortingOrder)
        {
            var canvas = CreateOverlayCanvas(name, sortingOrder);
            var group = canvas.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            group.interactable = true;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Button CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick,
            Vector2 anchor, Vector2 anchoredPosition, Vector2 size, float fontSize = 26f)
        {
            var rect = CreateRect(name, parent, anchor, new Vector2(0.5f, 0.5f), anchoredPosition, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = WhiteSprite;
            image.color = new Color(0.32f, 0.24f, 0.16f, 1f);

            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            var text = CreateText("Label", rect, fontSize);
            text.text = label;
            return button;
        }

        public static Image CreateFill(string name, Transform parent, Color color, Image.FillMethod method)
        {
            var image = CreateImage(name, parent, color);
            image.type = Image.Type.Filled;
            image.fillMethod = method;
            image.fillOrigin = method == Image.FillMethod.Radial360 ? (int)Image.Origin360.Top : 0;
            image.fillClockwise = true;
            image.fillAmount = 0f;
            return image;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, float fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(rect);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 200);
            return text;
        }
    }
}
