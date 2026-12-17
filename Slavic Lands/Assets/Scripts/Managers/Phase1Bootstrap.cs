using Core;
using UI.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using World.Persistence;

namespace Managers
{
    /// <summary>
    /// Creates the session-wide Phase 1 services before the first scene loads:
    ///  - WorldStateManager (cut trees, rock stock, saplings),
    ///  - an overlay canvas with the centre-screen message and the action bar.
    /// Player-side components are added by PlayerController itself.
    /// </summary>
    public static class Phase1Bootstrap
    {
        private static GameObject _uiRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            WorldStateManager.EnsureExists();
            CreateUI();

            // Phase 6: atmosphere + audio
            World.Atmosphere.DayNightCycle.EnsureExists();
            World.Atmosphere.WeatherSystem.EnsureExists();
            GameAudio.AudioManager.EnsureExists();

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void CreateUI()
        {
            if (_uiRoot != null) return;

            var canvas = RuntimeUIFactory.CreateOverlayCanvas("[Phase1 UI]", 50);
            Object.DontDestroyOnLoad(canvas.gameObject);
            _uiRoot = canvas.gameObject;

            PlayerStatusHUD.Create(canvas.transform);
            ScreenMessageUI.Create(canvas.transform);
            QuestTrackerUI.Create(canvas.transform);
            CorpseMarkerUI.Create(canvas.transform);   // Phase 5
            BlessingHUD.Create(canvas.transform);      // Phase 7
            BestiaryUI.EnsureExists();                 // Phase 7 (B)
            TutorialUI.Create(canvas.transform);       // Phase 8
            InventoryUI.EnsureExists();                // Phase 9 (I)
            MenuUI.EnsureExists();                     // Phase 8 (main menu, Esc pause, settings)
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            CheatPanelUI.EnsureExists();               // F1
#endif
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Never carry a slowed-down radial wheel or a stale input block into a new scene.
            UIInputBlocker.Clear();
            Time.timeScale = 1f;
        }
    }
}
