using UnityEngine;

namespace UI.Runtime
{
    /// <summary>
    /// Art for the code-built UI (Resources/UI/UIArt): parchment window with rods top and bottom, and the Groš coin.
    /// Without the asset the UI keeps its plain placeholder panels.
    /// </summary>
    [CreateAssetMenu(menuName = "Slavic Lands/UI Art", fileName = "UIArt")]
    public class UIArt : ScriptableObject
    {
        [SerializeField] private Sprite _window;
        [SerializeField] private Sprite _windowTop;
        [SerializeField] private Sprite _windowBottom;
        [SerializeField] private Sprite _coin;
        [Tooltip("Parchment is darkened so the white text with an outline stays readable.")]
        [SerializeField] private Color _windowTint = new Color(0.6f, 0.5f, 0.4f, 1f);

        public Sprite Window => _window;
        public Sprite WindowTop => _windowTop;
        public Sprite WindowBottom => _windowBottom;
        public Sprite Coin => _coin;
        public Color WindowTint => _windowTint;

        private static UIArt _instance;
        private static bool _loaded;

        public static UIArt Instance
        {
            get
            {
                if (!_loaded)
                {
                    _instance = Resources.Load<UIArt>("UI/UIArt");
                    _loaded = true;
                }

                return _instance;
            }
        }
    }
}
