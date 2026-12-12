using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gameplay.Player
{
    /// <summary>
    /// Phase 1 hotkeys that are not (yet) in InputSystem_Actions: C = craft arrows, F = eat, V = plant sapling.
    /// Defined in code so the generated Controls.cs does not have to be regenerated.
    /// TODO (polish): move these actions into InputSystem_Actions.inputactions for rebinding support.
    /// </summary>
    public class PlayerExtraInput : MonoBehaviour
    {
        public event Action OnCraftArrows;
        public event Action OnEat;
        public event Action OnPlant;

        private InputAction _craft;
        private InputAction _eat;
        private InputAction _plant;

        private void Awake()
        {
            _craft = new InputAction("CraftArrows", InputActionType.Button, "<Keyboard>/c");
            _eat = new InputAction("Eat", InputActionType.Button, "<Keyboard>/f");
            _plant = new InputAction("PlantSapling", InputActionType.Button, "<Keyboard>/v");

            _craft.performed += _ => OnCraftArrows?.Invoke();
            _eat.performed += _ => OnEat?.Invoke();
            _plant.performed += _ => OnPlant?.Invoke();
        }

        private void OnEnable()
        {
            _craft.Enable();
            _eat.Enable();
            _plant.Enable();
        }

        private void OnDisable()
        {
            _craft.Disable();
            _eat.Disable();
            _plant.Disable();
        }

        private void OnDestroy()
        {
            _craft.Dispose();
            _eat.Dispose();
            _plant.Dispose();
        }
    }
}
