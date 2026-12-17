using Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>Boss health bar at the top of the screen, visible while a boss fights the player.</summary>
    public class BossHealthUI : MonoBehaviour
    {
        private static BossHealthUI _instance;

        private GameObject _root;
        private Image _fill;
        private TextMeshProUGUI _name;

        public static void EnsureExists()
        {
            if (_instance != null) return;

            var canvas = RuntimeUIFactory.CreateOverlayCanvas("[Boss UI]", 60);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<BossHealthUI>();

            var root = RuntimeUIFactory.CreateRect("BossBar", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -25f), new Vector2(860f, 70f));
            _instance._root = root.gameObject;

            _instance._name = RuntimeUIFactory.CreateText("Name", root, 30f);
            var nameRect = _instance._name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = Vector2.one;

            var barBg = RuntimeUIFactory.CreateRect("Bar", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(860f, 26f));
            RuntimeUIFactory.CreateImage("Background", barBg, new Color(0f, 0f, 0f, 0.7f));
            _instance._fill = RuntimeUIFactory.CreateFill("Fill", barBg, new Color(0.75f, 0.1f, 0.1f), Image.FillMethod.Horizontal);
            _instance._root.SetActive(false);
        }

        private void Update()
        {
            DungeonBoss active = null;
            foreach (var boss in DungeonBoss.AliveBosses)
                if (boss != null && boss.IsFighting) { active = boss; break; }

            _root.SetActive(active != null);
            if (active == null) return;

            _name.text = active.DisplayName;
            var entity = active.Entity;
            _fill.fillAmount = entity.MaxHealth > 0f ? entity.CurrentHealth / entity.MaxHealth : 0f;
        }
    }
}
