using System;
using System.Collections.Generic;
using Core;
using Core.Settings;
using Gameplay.Player;
using Gameplay.Interaction;
using SaveSystem;
using TMPro;
using UI.Shop;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using World.Atmosphere;
using World.Persistence;

namespace UI.Runtime
{
    /// <summary>
    /// Main menu, pause menu, settings and controls (Phase 8), built from code.
    ///  - The main menu is shown over the frozen world once per session (Nastavi / Nova igra / Podešavanja / Kontrole / Izlaz).
    ///  - Esc pauses the game when no other window is open; Esc again resumes (or goes back from settings / controls).
    /// While a menu is open the game time is stopped and player input is blocked.
    /// </summary>
    public class MenuUI : MonoBehaviour
    {
        private static MenuUI _instance;
        private static bool _mainShownThisSession;

        private enum Page { None, Main, Pause, Settings, Controls, ConfirmNewGame }

        private GameObject _root;
        private readonly Dictionary<Page, GameObject> _pages = new Dictionary<Page, GameObject>();
        private Page _page = Page.None;
        private Page _backPage = Page.Main;
        private Button _continueButton;
        private bool _otherWindowLastFrame;
        private bool _lockedMovement;
        private readonly List<Action> _settingRefreshers = new List<Action>();

        public static bool IsOpen => _instance != null && _instance._page != Page.None;

        /// <summary>Creates the (hidden) menu once per session. Called by the bootstrap.</summary>
        public static void EnsureExists()
        {
            if (_instance != null) return;
            GameSettings.Apply();

            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Menu UI]", 130);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<MenuUI>();
            _instance.Build(canvas.transform);
        }

        private void Start()
        {
            // First scene of the session: the main menu over the frozen world.
            if (!_mainShownThisSession)
            {
                _mainShownThisSession = true;
                Open(Page.Main);
            }
        }

        // =====================================================================
        // BUILD
        // =====================================================================

        private void Build(Transform canvas)
        {
            var dim = RuntimeUIFactory.CreateImage("Dim", canvas, new Color(0.03f, 0.02f, 0.02f, 0.78f));
            dim.raycastTarget = true;
            _root = dim.gameObject;

            BuildMain(dim.transform);
            BuildPause(dim.transform);
            BuildSettings(dim.transform);
            BuildControls(dim.transform);
            BuildConfirm(dim.transform);

            foreach (var page in _pages.Values) page.SetActive(false);
            _root.SetActive(false);
        }

        private RectTransform CreateWindow(Transform parent, Page page, Vector2 size, string title, float titleSize = 40f)
        {
            var window = RuntimeUIFactory.CreateRect(page.ToString(), parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size);
            var bg = window.gameObject.AddComponent<Image>();
            bg.sprite = RuntimeUIFactory.WhiteSprite;
            bg.color = new Color(0.14f, 0.11f, 0.08f, 0.97f);

            var header = RuntimeUIFactory.CreateText("Title", window, titleSize);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(size.x - 60f, 70f));
            header.text = title;

            _pages[page] = window.gameObject;
            return window;
        }

        private static Button AddButton(RectTransform window, string label, UnityEngine.Events.UnityAction onClick, float y,
            float width = 380f)
        {
            return RuntimeUIFactory.CreateButton(label, window, label, onClick, new Vector2(0.5f, 1f), new Vector2(0f, y),
                new Vector2(width, 62f), 28f);
        }

        private void BuildMain(Transform parent)
        {
            var window = CreateWindow(parent, Page.Main, new Vector2(560f, 620f), "Slovenske zemlje", 52f);

            var subtitle = RuntimeUIFactory.CreateText("Subtitle", window, 22f);
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(500f, 36f));
            subtitle.text = "selo, šuma i tamnica od dvanaest nivoa";
            subtitle.color = new Color(0.85f, 0.78f, 0.62f);

            _continueButton = AddButton(window, "Nastavi", Resume, -190f);
            AddButton(window, "Nova igra", AskNewGame, -270f);
            AddButton(window, "Podešavanja", () => OpenSub(Page.Settings), -350f);
            AddButton(window, "Kontrole", () => OpenSub(Page.Controls), -430f);
            AddButton(window, "Izlaz", QuitGame, -510f);
        }

        private void BuildPause(Transform parent)
        {
            var window = CreateWindow(parent, Page.Pause, new Vector2(520f, 560f), "Pauza");
            AddButton(window, "Nastavi", Resume, -140f);
            AddButton(window, "Podešavanja", () => OpenSub(Page.Settings), -220f);
            AddButton(window, "Kontrole", () => OpenSub(Page.Controls), -300f);
            AddButton(window, "Sačuvaj i glavni meni", SaveAndMainMenu, -380f);
            AddButton(window, "Sačuvaj i izađi", QuitGame, -460f);
        }

        private void BuildConfirm(Transform parent)
        {
            var window = CreateWindow(parent, Page.ConfirmNewGame, new Vector2(680f, 360f), "Nova igra?");
            var text = RuntimeUIFactory.CreateText("Text", window, 24f);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(600f, 100f));
            text.text = "Sav dosadašnji napredak biće obrisan:\nnivo, veštine, resursi, questovi i promene u svetu.";

            RuntimeUIFactory.CreateButton("Yes", window, "Da, nova igra", StartNewGame, new Vector2(0.5f, 0f),
                new Vector2(-150f, 60f), new Vector2(260f, 62f), 26f);
            RuntimeUIFactory.CreateButton("No", window, "Ne", () => Open(Page.Main), new Vector2(0.5f, 0f),
                new Vector2(150f, 60f), new Vector2(260f, 62f), 26f);
        }

        private void BuildControls(Transform parent)
        {
            var window = CreateWindow(parent, Page.Controls, new Vector2(900f, 820f), "Kontrole");
            var text = RuntimeUIFactory.CreateText("List", window, 24f, TextAlignmentOptions.TopLeft);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(780f, 600f));
            text.text =
                "<color=#FFD27A>A / D</color>  kretanje\n" +
                "<color=#FFD27A>Shift</color>  trčanje (troši izdržljivost)\n" +
                "<color=#FFD27A>Space</color>  skok\n" +
                "<color=#FFD27A>Shift + smer</color>, <color=#FFD27A>Space + smer</color>  izmicanje (dash)\n" +
                "<color=#FFD27A>Levi klik</color>  napad, seča, kopanje, pucanje\n" +
                "<color=#FFD27A>Desni klik</color>  blok štitom\n" +
                "<color=#FFD27A>Q</color> (drži)  točak opreme\n" +
                "<color=#FFD27A>1 / 2 / 3</color>  Zamah, Udarac štitom, Probojna strela\n" +
                "<color=#FFD27A>E</color>  razgovor, tamnica, branje, svetilište\n" +
                "<color=#FFD27A>I</color>  inventar      <color=#FFD27A>Tab</color>  profil i veštine      <color=#FFD27A>B</color>  Bestijarijum\n" +
                "<color=#FFD27A>C</color>  izrada strela      <color=#FFD27A>F</color>  jedenje      <color=#FFD27A>V</color>  sadnja mladice\n" +
                "<color=#FFD27A>Esc</color>  pauza";

            RuntimeUIFactory.CreateButton("Back", window, "Nazad", Back, new Vector2(0.5f, 0f), new Vector2(0f, 55f),
                new Vector2(260f, 62f), 26f);
        }

        private void BuildSettings(Transform parent)
        {
            var window = CreateWindow(parent, Page.Settings, new Vector2(860f, 900f), "Podešavanja");
            var s = GameSettings.Current;
            float y = -130f;

            AddSection(window, "Zvuk", ref y);
            AddVolume(window, "Glavna jačina", () => s.MasterVolume, v => s.MasterVolume = v, ref y);
            AddVolume(window, "Muzika", () => s.MusicVolume, v => s.MusicVolume = v, ref y);
            AddVolume(window, "Efekti", () => s.SfxVolume, v => s.SfxVolume = v, ref y);
            AddVolume(window, "Ambijent", () => s.AmbienceVolume, v => s.AmbienceVolume = v, ref y);

            AddSection(window, "Grafika", ref y);
            AddToggle(window, "Ceo ekran", () => s.Fullscreen, v => s.Fullscreen = v, ref y);
            AddChoice(window, "Rezolucija", () => ResolutionName(s.ResolutionIndex),
                step => s.ResolutionIndex = Wrap(CurrentResolutionIndex(s.ResolutionIndex) + step, Screen.resolutions.Length), ref y);
            AddChoice(window, "Kvalitet", () => QualityName(s.QualityLevel),
                step => s.QualityLevel = Wrap((s.QualityLevel < 0 ? QualitySettings.GetQualityLevel() : s.QualityLevel) + step,
                    QualitySettings.names.Length), ref y);
            AddToggle(window, "V-Sync", () => s.VSync, v => s.VSync = v, ref y);

            AddSection(window, "Borba", ref y);
            AddToggle(window, "Drmanje kamere", () => s.CameraShake, v => s.CameraShake = v, ref y);
            AddToggle(window, "Zastoj pri udarcu", () => s.HitStop, v => s.HitStop = v, ref y);
            AddToggle(window, "Brojevi štete", () => s.DamageNumbers, v => s.DamageNumbers = v, ref y);

            RuntimeUIFactory.CreateButton("Back", window, "Nazad", Back, new Vector2(0.5f, 0f), new Vector2(0f, 50f),
                new Vector2(260f, 62f), 26f);
        }

        private static void AddSection(RectTransform window, string title, ref float y)
        {
            var text = RuntimeUIFactory.CreateText(title, window, 26f, TextAlignmentOptions.Left);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(740f, 40f));
            text.text = $"<color=#FFD27A>{title}</color>";
            y -= 46f;
        }

        /// <summary>One settings row: label on the left, "&lt; value &gt;" on the right.</summary>
        private void AddRow(RectTransform window, string label, Func<string> value, Action<int> change, ref float y)
        {
            var name = RuntimeUIFactory.CreateText(label, window, 24f, TextAlignmentOptions.Left);
            SetRect(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(-120f, y), new Vector2(500f, 40f));
            name.text = label;

            var valueText = RuntimeUIFactory.CreateText(label + "_Value", window, 24f);
            SetRect(valueText.rectTransform, new Vector2(0.5f, 1f), new Vector2(230f, y), new Vector2(200f, 40f));

            void Refresh() => valueText.text = value();
            void Change(int step)
            {
                change(step);
                GameSettings.Apply();
                GameSettings.Save();
                Refresh();
            }

            RuntimeUIFactory.CreateButton(label + "_Less", window, "<", () => Change(-1), new Vector2(0.5f, 1f),
                new Vector2(100f, y), new Vector2(50f, 42f), 26f);
            RuntimeUIFactory.CreateButton(label + "_More", window, ">", () => Change(1), new Vector2(0.5f, 1f),
                new Vector2(360f, y), new Vector2(50f, 42f), 26f);

            _settingRefreshers.Add(Refresh);
            Refresh();
            y -= 50f;
        }

        private void AddVolume(RectTransform window, string label, Func<float> get, Action<float> set, ref float y) =>
            AddRow(window, label, () => $"{Mathf.RoundToInt(get() * 100f)}%",
                step => set(Mathf.Clamp01(Mathf.Round(get() * 10f + step) / 10f)), ref y);

        private void AddToggle(RectTransform window, string label, Func<bool> get, Action<bool> set, ref float y) =>
            AddRow(window, label, () => get() ? "Uključeno" : "Isključeno", _ => set(!get()), ref y);

        private void AddChoice(RectTransform window, string label, Func<string> value, Action<int> change, ref float y) =>
            AddRow(window, label, value, change, ref y);

        private static int Wrap(int value, int count) => count <= 0 ? -1 : ((value % count) + count) % count;

        private static int CurrentResolutionIndex(int saved)
        {
            var list = Screen.resolutions;
            if (saved >= 0 && saved < list.Length) return saved;
            for (int i = 0; i < list.Length; i++)
                if (list[i].width == Screen.width && list[i].height == Screen.height) return i;
            return Mathf.Max(0, list.Length - 1);
        }

        private static string ResolutionName(int saved)
        {
            var list = Screen.resolutions;
            if (list.Length == 0) return $"{Screen.width}x{Screen.height}";
            var r = list[CurrentResolutionIndex(saved)];
            return $"{r.width}x{r.height}";
        }

        private static string QualityName(int level)
        {
            var names = QualitySettings.names;
            if (names.Length == 0) return "-";
            int index = level >= 0 && level < names.Length ? level : QualitySettings.GetQualityLevel();
            return names[index];
        }

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // =====================================================================
        // NAVIGATION
        // =====================================================================

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool escape = keyboard.escapeKey.wasPressedThisFrame;

            if (_page != Page.None)
            {
                if (escape) HandleEscapeInMenu();
                return;
            }

            // Esc opens the pause menu only when no other window was open this frame or the last one
            // (a window that closes on the same Esc press must not also open the pause menu).
            bool otherWindow = IsOtherWindowOpen();
            if (escape && !otherWindow && !_otherWindowLastFrame && PlayerController.Instance != null)
                Open(Page.Pause);
        }

        private void LateUpdate() => _otherWindowLastFrame = _page == Page.None && IsOtherWindowOpen();

        private static bool IsOtherWindowOpen()
        {
            if (UIInputBlocker.IsBlocked) return true;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) return true;
            if (ShopUIController.Instance != null && ShopUIController.Instance.IsOpen) return true;
            return false;
        }

        private void HandleEscapeInMenu()
        {
            switch (_page)
            {
                case Page.Pause:
                    Resume();
                    break;
                case Page.Settings:
                case Page.Controls:
                    Back();
                    break;
                case Page.ConfirmNewGame:
                    Open(Page.Main);
                    break;
                case Page.Main:
                    // Esc in the main menu continues a running game, but never starts one.
                    if (_continueButton.gameObject.activeSelf) Resume();
                    break;
            }
        }

        private void OpenSub(Page page)
        {
            _backPage = _page == Page.Settings || _page == Page.Controls ? _backPage : _page;
            Open(page);
        }

        private void Back() => Open(_backPage);

        private void Open(Page page)
        {
            bool wasClosed = _page == Page.None;
            _page = page;

            foreach (var pair in _pages) pair.Value.SetActive(pair.Key == page);
            _root.SetActive(true);

            if (page == Page.Main)
                _continueButton.gameObject.SetActive(SaveManager.HasPlayerSave || PlayerController.Instance != null && Time.timeSinceLevelLoad > 1f);
            if (page == Page.Settings)
                foreach (var refresh in _settingRefreshers) refresh();

            if (wasClosed) Freeze(true);
        }

        private void Resume()
        {
            if (_page == Page.None) return;
            _page = Page.None;
            foreach (var page in _pages.Values) page.SetActive(false);
            _root.SetActive(false);
            Freeze(false);
        }

        /// <summary>Stops game time and blocks player input while a menu is open.</summary>
        private void Freeze(bool frozen)
        {
            Time.timeScale = frozen ? 0f : 1f;
            UIInputBlocker.SetBlocked(this, frozen);

            var movement = PlayerController.Instance != null ? PlayerController.Instance.PlayerMovement : null;
            if (movement == null) return;

            if (frozen && !movement.IsActionLocked)
            {
                movement.SetMovementLock(true);
                _lockedMovement = true;
            }
            else if (!frozen && _lockedMovement)
            {
                movement.SetMovementLock(false);
                _lockedMovement = false;
            }
        }

        // =====================================================================
        // ACTIONS
        // =====================================================================

        private void AskNewGame()
        {
            // Nothing to lose on a fresh start: just begin.
            if (!SaveManager.HasPlayerSave)
            {
                TutorialUI.RequestForNewGame();
                Resume();
                return;
            }

            Open(Page.ConfirmNewGame);
        }

        /// <summary>Deletes the save, the world state and the clock, then reloads the scene with a fresh player.</summary>
        private void StartNewGame()
        {
            SaveManager.DeleteAllSavedData();
            if (WorldStateManager.Instance != null) WorldStateManager.Instance.ResetWorld();
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.ResetToStart();
            GameSettings.Save(); // settings live in their own file; written again just in case
            TutorialUI.RequestForNewGame();

            Resume();
            UIInputBlocker.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void SaveAndMainMenu()
        {
            SaveAll();
            Open(Page.Main);
        }

        private void QuitGame()
        {
            SaveAll();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void SaveAll()
        {
            // Never write a save for a player that has not started yet (main menu on a brand new game).
            if (PlayerController.Instance != null && (SaveManager.HasPlayerSave || Time.timeSinceLevelLoad > 1f))
                PlayerController.Instance.SavePlayer();
            if (WorldStateManager.Instance != null) WorldStateManager.Instance.SaveNow();
        }
    }
}
