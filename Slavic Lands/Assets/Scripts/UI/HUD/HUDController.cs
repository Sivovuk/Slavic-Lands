using Gameplay.Player;
using Managers;
using UnityEngine;
using UnityEngine.UI;

namespace UI.HUD
{
    public class HUDController : MonoBehaviour
    {
        [field: SerializeField] public ResourceDisplay ResourceDisplay { get; private set; }
        
        [Header("Health")]
        [SerializeField] private Image _healthBar;

        [Header("Energy")]
        [SerializeField] private Image _energyBar;

        public static HUDController Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnPlayerInit += OnInit;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnPlayerInit -= OnInit;

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.PlayerHealth.OnHealthChanged -= UpdateHealthBar;
                PlayerController.Instance.PlayerEnergy.OnEnergyChanged -= UpdateEnergyBar;
            }
        }

        public void OnInit()
        {
            // Unsubscribe first so a repeated init never doubles the handlers.
            PlayerController.Instance.PlayerHealth.OnHealthChanged -= UpdateHealthBar;
            PlayerController.Instance.PlayerEnergy.OnEnergyChanged -= UpdateEnergyBar;
            PlayerController.Instance.PlayerHealth.OnHealthChanged += UpdateHealthBar;
            PlayerController.Instance.PlayerEnergy.OnEnergyChanged += UpdateEnergyBar;

            // Initialize resource UI
            ResourceDisplay.Initialize(PlayerController.Instance.PlayerResources);
        }

        public void UpdateHealthBar(float current, float max) =>
            _healthBar.fillAmount = current / max;

        public void UpdateEnergyBar(float current, float max) =>
            _energyBar.fillAmount = current / max;
    }
}