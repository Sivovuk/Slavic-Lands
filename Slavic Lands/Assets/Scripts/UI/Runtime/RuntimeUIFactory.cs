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
            rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            StyleButton(button);
            if (onClick != null) button.onClick.AddListener(onClick);

            var text = CreateText("Label", rect, fontSize);
            text.text = label;
            return button;
        }

        /// <summary>Brown of every button on the parchment windows.</summary>
        public static readonly Color ButtonColor = new Color(0.32f, 0.24f, 0.16f, 1f);

        /// <summary>The chosen tab / the level the player is on.</summary>
        public static readonly Color ButtonActiveColor = new Color(0.68f, 0.45f, 0.14f, 1f);

        /// <summary>Gives a button (also one from the scene) the colours of the parchment windows.</summary>
        public static void StyleButton(Button button)
        {
            var image = button.GetComponent<Image>();
            image.sprite = WhiteSprite;
            image.type = Image.Type.Simple;
            image.color = ButtonColor;

            var colors = button.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
        }

        /// <summary>Dark backdrop behind HUD texts.</summary>
        public static readonly Color HudBackdrop = new Color(0.06f, 0.05f, 0.04f, 0.6f);

        /// <summary>
        /// HUD text on a dark backdrop that always fits the text (stays readable over bright trees).
        /// Hide / show the whole label with <see cref="SetHudText"/>.
        /// </summary>
        public static TextMeshProUGUI CreateHudLabel(string name, Transform parent, Vector2 anchor, Vector2 anchoredPosition,
            float fontSize, TextAlignmentOptions alignment)
        {
            // The pivot follows the anchor, so the label grows away from its screen edge.
            var box = CreateRect(name, parent, anchor, anchor, anchoredPosition, Vector2.zero);
            var image = box.gameObject.AddComponent<Image>();
            // No sprite: its size would count as the preferred size of the box.
            image.color = HudBackdrop;
            image.raycastTarget = false;

            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            var fitter = box.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var label = CreateText("Text", box, fontSize, alignment);
            label.gameObject.AddComponent<LayoutElement>();
            return label;
        }

        /// <summary>Sets the text of a <see cref="CreateHudLabel"/> label; an empty text hides its backdrop too.
        /// Text wider than the parent rect wraps.</summary>
        public static void SetHudText(TMP_Text label, string text)
        {
            label.text = text;
            var box = label.transform.parent.gameObject;
            float maxWidth = ((RectTransform)box.transform.parent).rect.width - 28f;
            label.GetComponent<LayoutElement>().preferredWidth =
                Mathf.Min(label.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x + 1f, maxWidth);
            bool visible = !string.IsNullOrEmpty(text);
            if (box.activeSelf != visible) box.SetActive(visible);
        }

        /// <summary>
        /// Window background: parchment with rods at the top and bottom (UIArt), or the given flat colour without it.
        /// Call after the window has its final size.
        /// </summary>
        public static Image StyleWindow(RectTransform window, Color fallback)
        {
            if (!window.TryGetComponent(out Image bg)) bg = window.gameObject.AddComponent<Image>();
            bg.sprite = WhiteSprite;
            bg.color = fallback;

            var art = UIArt.Instance;
            if (art == null || art.Window == null) return bg;

            // Pixel art at 2x on big windows, 1x on small ones (so the borders fit).
            float pixel = window.rect.height >= 600f ? 2f : 1f;
            bg.sprite = art.Window;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1f / pixel;
            bg.color = art.WindowTint;

            AddRod("RodTop", window, art.WindowTop, 1f, pixel);
            AddRod("RodBottom", window, art.WindowBottom, 0f, pixel);
            return bg;
        }

        private static void AddRod(string name, RectTransform window, Sprite sprite, float edge, float pixel)
        {
            if (sprite == null || window.Find(name) != null) return;

            float height = sprite.rect.height * pixel;
            // Mostly outside the window, so the rods do not cover titles and buttons.
            var rect = CreateRect(name, window, new Vector2(0.5f, edge), new Vector2(0.5f, edge > 0.5f ? 0.15f : 0.85f),
                Vector2.zero, Vector2.zero);
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.sizeDelta = new Vector2(24f * pixel, height);
            rect.anchoredPosition = Vector2.zero;

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f / pixel;
            image.raycastTarget = false;
        }

        /// <summary>Small icon left of a left-aligned text (e.g. the coin next to Groš); the text moves right.</summary>
        public static Image AddLeadingIcon(TMP_Text text, Sprite icon, float size)
        {
            if (icon == null) return null;
            var rect = CreateRect("Icon", text.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero,
                new Vector2(size, size));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var margin = text.margin;
            text.margin = new Vector4(size + size * 0.3f, margin.y, margin.z, margin.w);
            return image;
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
