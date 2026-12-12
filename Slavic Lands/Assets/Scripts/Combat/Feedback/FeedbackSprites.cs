using UnityEngine;

namespace Combat.Feedback
{
    /// <summary>Procedural placeholder sprites for effects (soft dot, ring, arrow) - no art assets needed.</summary>
    public static class FeedbackSprites
    {
        private static Sprite _circle;
        private static Sprite _ring;

        /// <summary>Filled circle, 1 world unit wide.</summary>
        public static Sprite Circle => _circle != null ? _circle : _circle = Build(64, 0f);

        /// <summary>Thin ring, 1 world unit wide (ground telegraphs).</summary>
        public static Sprite Ring => _ring != null ? _ring : _ring = Build(128, 0.88f);

        private static Sprite Build(int size, float innerRadius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            float half = size / 2f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float outer = Mathf.Clamp01((1f - d) * size * 0.5f);              // anti-aliased edge
                float inner = innerRadius > 0f ? Mathf.Clamp01((d - innerRadius) * size * 0.5f) : 1f;
                byte a = (byte)(255 * Mathf.Min(outer, inner));
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
