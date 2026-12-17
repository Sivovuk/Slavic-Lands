#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using Data.Economy;
using Entities;
using Gameplay.Dungeon;
using Gameplay.Player;
using Gameplay.Quests;
using Gameplay.Upgrades;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using World.Atmosphere;
using World.Spawning;

namespace UI.Runtime
{
    /// <summary>
    /// Cheat panel for testing: F1 opens and closes it. Editor and development builds only.
    /// The game keeps running behind it, so the effect is visible at once. The switches live in <see cref="DevCheats"/>.
    /// </summary>
    public class CheatPanelUI : MonoBehaviour
    {
        private const int Columns = 3;
        private const float RowHeight = 48f;

        private static CheatPanelUI _instance;

        private GameObject _panel;
        private RectTransform _window;
        private TMP_Text _status;
        private float _y = -84f;
        private int _column;
        private float _nextAnimalCheck;
        private readonly List<Action> _refreshers = new List<Action>();
        private readonly List<GameObject> _hiddenAnimals = new List<GameObject>();

        public static void EnsureExists()
        {
            if (_instance != null) return;
            // Above the shop (120), below the menu (130).
            var canvas = RuntimeUIFactory.CreateInteractiveCanvas("[Cheat UI]", 125);
            DontDestroyOnLoad(canvas.gameObject);
            _instance = canvas.gameObject.AddComponent<CheatPanelUI>();
            _instance.Build(canvas.transform);
            _instance._panel.SetActive(false);
        }

        // --- WINDOW ---

        private void Build(Transform root)
        {
            // On the right, so health and stamina (bottom left) stay visible.
            var right = new Vector2(1f, 0.5f);
            _window = RuntimeUIFactory.CreateRect("Window", root, right, right, new Vector2(-40f, 0f), new Vector2(680f, 800f));
            RuntimeUIFactory.StyleWindow(_window, new Color(0.12f, 0.1f, 0.08f, 0.97f));
            _panel = _window.gameObject;

            AddText("Title", 32f, TextAlignmentOptions.Center, -44f, 46f).text = "Cheat panel (F1)";
            RuntimeUIFactory.CreateButton("Close", _window, "X", Hide, Vector2.one, new Vector2(-55f, -44f), new Vector2(44f, 44f), 26f);

            AddHeading("Igrač");
            AddButton("Napuni HP", () => Player.PlayerHealth.Heal(Player.PlayerHealth.MaxHealth));
            AddButton("Napuni staminu", () => Player.PlayerEnergy.RefillToMax());
            AddButton("+1 nivo", () => AddLevels(1));
            AddToggle("God mode", () => DevCheats.GodMode, on => DevCheats.GodMode = on);
            AddToggle("Besk. stamina", () => DevCheats.InfiniteStamina, on =>
            {
                DevCheats.InfiniteStamina = on;
                if (on) Player.PlayerEnergy.RefillToMax();
            });
            AddToggle("Besk. strele", () => DevCheats.InfiniteArrows, on => DevCheats.InfiniteArrows = on);
            AddToggle("Bez cooldown-a", () => DevCheats.NoCooldowns, on => DevCheats.NoCooldowns = on);
            AddToggle("Jedan udarac", () => DevCheats.OneHitKill, on => DevCheats.OneHitKill = on);
            AddToggle("Brzo kretanje", () => DevCheats.FastMovement, on => DevCheats.FastMovement = on);

            AddHeading("Novac i stvari");
            AddButton("+100 groša", () => Give(100, ResourceType.Gros));
            AddButton("+1000 groša", () => Give(1000, ResourceType.Gros));
            AddButton("+50 strela", () => Give(50, ResourceType.Arrows));
            AddButton("+50 materijala", () => Give(50, ResourceType.Wood, ResourceType.Stone, ResourceType.Hide, ResourceType.Coal,
                ResourceType.Iron, ResourceType.Gold, ResourceType.Crystal, ResourceType.Feathers));
            AddButton("+10 hrane i napitaka", () => Give(10, ResourceType.CookedMeat, ResourceType.RawMeat, ResourceType.HealthPotion,
                ResourceType.Herb, ResourceType.Sapling));
            AddButton("+5 trofeja", () => Give(5, ResourceType.WolfPelt, ResourceType.BearPelt, ResourceType.DeerHide,
                ResourceType.Trophy, ResourceType.DragonScale));
            AddButton("Oprema na maks.", () => SetEquipment(EquipmentUpgradeSO.MaxTier));
            AddButton("Oprema na nulu", () => SetEquipment(0));

            AddHeading("Tamnica i životinje");
            AddToggle("Bez mobova", () => DevCheats.BlockDungeonMobs, on =>
            {
                DevCheats.BlockDungeonMobs = on;
                RespawnMobs();
            });
            AddToggle("Bez životinja", () => DevCheats.BlockAnimals, on =>
            {
                DevCheats.BlockAnimals = on;
                UpdatePlacedAnimals();
            });
            AddButton("Novi mobovi", RespawnMobs);
            AddButton("Otključaj nivoe", () =>
            {
                DungeonManager.Instance.LoadProgress(DungeonManager.Instance.LevelCount);
                Player.SavePlayer();
            });

            AddHeading("Svet");
            AddButton("Podne", () => DayNightCycle.Instance.SetTime(0.5f));
            AddButton("Ponoć", () => DayNightCycle.Instance.SetTime(0f));
            AddButton("Sledeće vreme", () => WeatherSystem.Instance.Next());
            AddButton("Ispuni zadatak", () => QuestManager.Instance.CompleteCurrentObjective());

            _status = AddText("Status", 20f, TextAlignmentOptions.Center, -762f, 30f);
        }

        private TMP_Text AddText(string name, float size, TextAlignmentOptions alignment, float y, float height)
        {
            var text = RuntimeUIFactory.CreateText(name, _window, size, alignment);
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(580f, height);
            return text;
        }

        private void AddHeading(string label)
        {
            if (_column > 0) NextRow();
            var text = AddText(label, 22f, TextAlignmentOptions.Left, _y - 14f, 30f);
            text.text = label;
            text.color = new Color(1f, 0.82f, 0.48f);
            _y -= 34f;
        }

        private void NextRow()
        {
            _column = 0;
            _y -= RowHeight;
        }

        private Button AddButton(string label, Action action)
        {
            const float width = 188f;
            float x = (_column - (Columns - 1) * 0.5f) * (width + 8f);
            var button = RuntimeUIFactory.CreateButton(label, _window, label, () => Run(label, action), new Vector2(0.5f, 1f),
                new Vector2(x, _y - 21f), new Vector2(width, 42f), 19f);

            var text = button.GetComponentInChildren<TMP_Text>();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.margin = new Vector4(6f, 0f, 6f, 0f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 19f;

            if (++_column == Columns) NextRow();
            return button;
        }

        /// <summary>A button that is gold while the cheat is on.</summary>
        private void AddToggle(string label, Func<bool> get, Action<bool> set)
        {
            Image image = null;
            var button = AddButton(label, () => set(!get()));
            image = button.GetComponent<Image>();
            _refreshers.Add(() => image.color = get() ? RuntimeUIFactory.ButtonActiveColor : RuntimeUIFactory.ButtonColor);
        }

        private void Run(string label, Action action)
        {
            if (PlayerController.Instance == null) return;
            action();
            Refresh();
            _status.text = label;
        }

        private void Refresh()
        {
            foreach (var refresh in _refreshers) refresh();
        }

        // --- OPEN / CLOSE ---

        private void Update()
        {
            // Animals standing in the scene (not from a den); also after the scene was loaded again.
            if (DevCheats.BlockAnimals && Time.unscaledTime >= _nextAnimalCheck)
            {
                _nextAnimalCheck = Time.unscaledTime + 1f;
                UpdatePlacedAnimals();
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (_panel.activeSelf)
            {
                if (keyboard.f1Key.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame || PlayerController.Instance == null) Hide();
            }
            else if (keyboard.f1Key.wasPressedThisFrame && !MenuUI.IsOpen && PlayerController.Instance != null)
            {
                Show();
            }
        }

        private void Show()
        {
            _panel.SetActive(true);
            _status.text = "Zlatno dugme = uključeno";
            UIInputBlocker.SetBlocked(this, true); // clicks on the panel must not swing the weapon
            Refresh();
        }

        private void Hide()
        {
            _panel.SetActive(false);
            UIInputBlocker.SetBlocked(this, false);
        }

        // --- ACTIONS ---

        private static PlayerController Player => PlayerController.Instance;

        private static void Give(int amount, params ResourceType[] types)
        {
            foreach (var type in types) Player.PlayerResources.AddResource(amount, type);
            Player.SavePlayer();
        }

        private static void AddLevels(int count)
        {
            var level = Player.PlayerProfile.PlayerLevelData;
            for (int i = 0; i < count; i++) level.AddXp(level.XpToNextLevel - level.CurrentXp);
        }

        private static void SetEquipment(int tier)
        {
            int slots = Enum.GetValues(typeof(UpgradeSlot)).Length;
            Player.GetComponent<EquipmentUpgrades>().LoadFromSaveData(Enumerable.Repeat(tier, slots).ToList());
            Player.SavePlayer();
        }

        private static void RespawnMobs()
        {
            var mobs = FindAnyObjectByType<DungeonMobController>();
            if (mobs != null) mobs.UpdateDungeonMobs();
        }

        /// <summary>Dens handle their own animals; the ones placed in the scene by hand are hidden and shown again.</summary>
        private void UpdatePlacedAnimals()
        {
            if (DevCheats.BlockAnimals)
            {
                foreach (var animal in FindObjectsByType<AnimalMovement>(FindObjectsSortMode.None))
                {
                    if (animal.GetComponentInParent<AnimalDen>() != null) continue;
                    animal.gameObject.SetActive(false);
                    _hiddenAnimals.Add(animal.gameObject);
                }

                return;
            }

            foreach (var animal in _hiddenAnimals)
                if (animal != null) animal.SetActive(true);
            _hiddenAnimals.Clear();
        }
    }
}
#endif
