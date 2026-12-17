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
            RuntimeUIFactory.StyleWindow(window, new Color(0.14f, 0.11f, 0.08f, 0.97f));

            var header = RuntimeUIFactory.CreateText("Title", window, titleSize);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(size.x - 60f, 70f));
            header.text = title;

            _pages[page] = window.gameObject;
            return window;
        }

        /// <summary>Evenly spaced buttons in the middle of the window; a hidden one leaves no gap.</summary>
        private static Button[] AddButtonColumn(RectTransform window, float top, float bottom,
            params (string label, UnityEngine.Events.UnityAction onClick)[] items)
        {
            var column = RuntimeUIFactory.CreateRect("Buttons", window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            RuntimeUIFactory.Stretch(column);
            column.offsetMax = new Vector2(0f, -top);
            column.offsetMin = new Vector2(0f, bottom);

            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var buttons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
                buttons[i] = RuntimeUIFactory.CreateButton(items[i].label, column, items[i].label, items[i].onClick,
                    new Vector2(0.5f, 1f), Vector2.zero, new Vector2(380f, 62f), 28f);
            return buttons;
        }

        private void BuildMain(Transform parent)
        {
            var window = CreateWindow(parent, Page.Main, new Vector2(600f, 640f), "Slovenske zemlje", 52f);

            var subtitle = RuntimeUIFactory.CreateText("Subtitle", window, 22f);
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(500f, 36f));
            subtitle.text = "selo, šuma i tamnica od dvanaest nivoa";
            subtitle.color = new Color(0.85f, 0.78f, 0.62f);

            _continueButton = AddButtonColumn(window, 145f, 50f,
                ("Nastavi", Resume),
                ("Nova igra", AskNewGame),
                ("Podešavanja", () => OpenSub(Page.Settings)),
                ("Kontrole", () => OpenSub(Page.Controls)),
                ("Izlaz", QuitGame))[0];
        }

        private void BuildPause(Transform parent)
        {
            var window = CreateWindow(parent, Page.Pause, new Vector2(520f, 560f), "Pauza");
            AddButtonColumn(window, 100f, 40f,
                ("Nastavi", Resume),
                ("Podešavanja", () => OpenSub(Page.Settings)),
                ("Kontrole", () => OpenSub(Page.Controls)),
                ("Sačuvaj i glavni meni", SaveAndMainMenu),
                ("Sačuvaj i izađi", QuitGame));
        }

        private void BuildConfirm(Transform parent)
        {
            var window = CreateWindow(parent, Page.ConfirmNewGame, new Vector2(680f, 360f), "Nova igra?");
            var text = RuntimeUIFactory.CreateText("Text", window, 24f);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(600f, 100f));
            text.text = "Sav dosadašnji napredak biće obrisan:\nnivo, veštine, resursi, questovi\ni promene u svetu.";

            RuntimeUIFactory.CreateButton("Yes", window, "Da, nova igra", StartNewGame, new Vector2(0.5f, 0f),
                new Vector2(-150f, 60f), new Vector2(260f, 62f), 26f);
            RuntimeUIFactory.CreateButton("No", window, "Ne", () => Open(Page.Main), new Vector2(0.5f, 0f),
                new Vector2(150f, 60f), new Vector2(260f, 62f), 26f);
        }

        private void BuildControls(Transform parent)
        {
            var window = CreateWindow(parent, Page.Controls, new Vector2(900f, 800f), "Kontrole");

            // Two columns: keys on the left, what they do on the right.
            const float listTop = -110f;
            const float listHeight = 570f;
            var keys = RuntimeUIFactory.CreateText("Keys", window, 24f, TextAlignmentOptions.TopLeft);
            SetRect(keys.rectTransform, new Vector2(0.5f, 1f), new Vector2(-250f, listTop - listHeight / 2f), new Vector2(280f, listHeight));
            var text = RuntimeUIFactory.CreateText("List", window, 24f, TextAlignmentOptions.TopLeft);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(150f, listTop - listHeight / 2f), new Vector2(500f, listHeight));
            keys.lineSpacing = text.lineSpacing = 45f;
            keys.textWrappingMode = text.textWrappingMode = TextWrappingModes.NoWrap;
            keys.color = new Color(1f, 0.82f, 0.48f);

            (string key, string action)[] controls =
            {
                ("A / D", "kretanje"),
                ("Shift", "trčanje (troši izdržljivost)"),
                ("Space", "skok"),
                ("Shift / Space + smer", "izmicanje (dash)"),
                ("Levi klik", "napad, seča, kopanje, pucanje"),
                ("Desni klik", "blok štitom"),
                ("Q (drži)", "točak opreme"),
                ("1 / 2 / 3", "Zamah, Udarac štitom, Probojna strela"),
                ("E", "razgovor, tamnica, branje, svetilište"),
                ("I", "inventar"),
                ("Tab", "profil i veštine"),
                ("B", "Bestijarijum"),
                ("C", "izrada strela"),
                ("F", "jedenje"),
                ("V", "sadnja mladice"),
                ("Esc", "pauza")
            };
            foreach (var (key, action) in controls)
            {
                keys.text += key + "\n";
                text.text += action + "\n";
            }

            RuntimeUIFactory.CreateButton("Back", window, "Nazad", Back, new Vector2(0.5f, 0f), new Vector2(0f, 65f),
                new Vector2(260f, 60f), 26f);
        }

        private void BuildSettings(Transform parent)
        {
            var window = CreateWindow(parent, Page.Settings, new Vector2(880f, 850f), "Podešavanja");
            var s = GameSettings.Current;
            float y = -110f;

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

            RuntimeUIFactory.CreateButton("Back", window, "Nazad", Back, new Vector2(0.5f, 0f), new Vector2(0f, 62f),
                new Vector2(260f, 56f), 26f);
        }

        private static void AddSection(RectTransform window, string title, ref float y)
        {
            var text = RuntimeUIFactory.CreateText(title, window, 26f, TextAlignmentOptions.Left);
            SetRect(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(740f, 40f));
            text.text = $"<color=#FFD27A>{title}</color>";
            y -= 42f;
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
                new Vector2(100f, y), new Vector2(50f, 38f), 26f);
            RuntimeUIFactory.CreateButton(label + "_More", window, ">", () => Change(1), new Vector2(0.5f, 1f),
                new Vector2(360f, y), new Vector2(50f, 38f), 26f);

            _settingRefreshers.Add(Refresh);
            Refresh();
            y -= 45f;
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
