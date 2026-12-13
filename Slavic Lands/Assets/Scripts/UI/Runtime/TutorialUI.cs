using System;
using Core;
using Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI.Runtime
{
    /// <summary>
    /// Short intro tutorial for a new game (Phase 8): a hint box at the bottom of the screen that moves to the next
    /// step once the player has tried the shown keys. Enter skips it. Shown once; "Nova igra" shows it again
    /// (the flag lives in PlayerPrefs, which a new game clears).
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        private const string PrefsDone = "SL_TutorialDone";
        private const float MinStepSeconds = 1.5f;

        private class Step
        {
            public string Text;
            public Func<Keyboard, Mouse, bool> Done;
        }

        private static readonly Step[] Steps =
        {
            new Step { Text = "<color=#FFD27A>A / D</color> kretanje, <color=#FFD27A>Space</color> skok.",
                Done = (k, m) => k.aKey.isPressed || k.dKey.isPressed },
            new Step { Text = "Drži <color=#FFD27A>Shift</color> za trčanje. <color=#FFD27A>Shift</color> ili <color=#FFD27A>Space</color> + smer je izmicanje.",
                Done = (k, m) => k.leftShiftKey.isPressed },
            new Step { Text = "<color=#FFD27A>Levi klik</color> napada, seče i kopa. Drži <color=#FFD27A>Q</color> za točak opreme: sekira, kramp, luk, ratna sekira.",
                Done = (k, m) => k.qKey.isPressed },
            new Step { Text = "<color=#FFD27A>Desni klik</color> podiže štit. Blok troši izdržljivost, a crveni bljesak neprijatelja najavljuje udarac.",
                Done = (k, m) => m.rightButton.isPressed },
            new Step { Text = "<color=#FFD27A>E</color> za razgovor. Starešina Radomir u selu ima posao za tebe, a trgovac otkupljuje resurse za groš.",
                Done = (k, m) => k.eKey.wasPressedThisFrame },
            new Step { Text = "<color=#FFD27A>F</color> jedenje, <color=#FFD27A>I</color> inventar, <color=#FFD27A>C</color> strele, <color=#FFD27A>Tab</color> profil i veštine, <color=#FFD27A>B</color> Bestijarijum, <color=#FFD27A>Esc</color> pauza.",
                Done = (k, m) => k.iKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame || k.bKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame },
        };

        private GameObject _box;
        private TextMeshProUGUI _text;
        private int _step = -1;
        private float _stepShownAt;

        public static bool IsDone => PlayerPrefs.GetInt(PrefsDone, 0) == 1;

        private static bool _requested;

        /// <summary>"Nova igra" asks for the tutorial. Without it, a player who already has a save never sees it.</summary>
        public static void RequestForNewGame() => _requested = true;

        /// <summary>The component sits on an always-active holder; only the box inside is shown and hidden.</summary>
        public static TutorialUI Create(Transform canvas)
        {
            var holder = RuntimeUIFactory.CreateRect("Tutorial", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 190f), new Vector2(980f, 110f));
            var ui = holder.gameObject.AddComponent<TutorialUI>();

            var box = RuntimeUIFactory.CreateImage("Box", holder, new Color(0.1f, 0.08f, 0.06f, 0.85f));
            box.raycastTarget = false;
            ui._box = box.gameObject;

            ui._text = RuntimeUIFactory.CreateText("Text", box.transform, 24f);
            ui._text.margin = new Vector4(24f, 8f, 24f, 8f);
            ui._box.SetActive(false);
            return ui;
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        // A new game reloads the scene: start the tutorial from the first step.
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => _step = -1;

        private void Update()
        {
            // Wait for a running game: tutorial not done, player present, no menu or other window open.
            bool canShow = !IsDone && PlayerController.Instance != null && !MenuUI.IsOpen && !UIInputBlocker.IsBlocked;
            if (_box.activeSelf != canShow) _box.SetActive(canShow);
            if (!canShow) return;

            if (_step < 0)
            {
                if (!_requested && SaveSystem.SaveManager.HasPlayerSave)
                {
                    Finish(); // an existing game from before Phase 8
                    return;
                }

                _requested = false;
                SetStep(0);
            }

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            if (keyboard.enterKey.wasPressedThisFrame && _step < Steps.Length - 1)
            {
                Finish();
                return;
            }

            if (Time.unscaledTime - _stepShownAt < MinStepSeconds) return;
            if (!Steps[_step].Done(keyboard, mouse)) return;

            if (_step + 1 >= Steps.Length) Finish();
            else SetStep(_step + 1);
        }

        private void SetStep(int step)
        {
            _step = step;
            _stepShownAt = Time.unscaledTime;
            string skip = step < Steps.Length - 1 ? "\n<size=75%><color=#999999>Enter: preskoči uputstvo</color></size>" : string.Empty;
            _text.text = $"<size=75%><color=#BBBBBB>Uputstvo {step + 1}/{Steps.Length}</color></size>\n{Steps[step].Text}{skip}";
        }

        private void Finish()
        {
            PlayerPrefs.SetInt(PrefsDone, 1);
            PlayerPrefs.Save();
            _step = -1;
            _box.SetActive(false);
        }
    }
}
