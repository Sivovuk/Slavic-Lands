using System;
using System.Collections.Generic;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UnityEngine;

namespace UI.HUD
{
    public class ResourceDisplay : MonoBehaviour
    {
        [SerializeField] private Transform _container;
        [SerializeField] private TMP_Text _resourcePrefab;

        private readonly Dictionary<ResourceType, TMP_Text> _resourceTexts = new();

        public void Initialize(PlayerResource playerResource)
        {
            playerResource.OnResourceChanged -= UpdateResource;
            playerResource.OnResourceChanged += UpdateResource;

            // Placeholder rows from the prefab are only there for editing the layout.
            foreach (Transform child in _container)
                Destroy(child.gameObject);
            _resourceTexts.Clear();

            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
                CreateResourceUI(type, playerResource.GetResource(type));
        }

        private void CreateResourceUI(ResourceType type, int amount)
        {
            var textElement = Instantiate(_resourcePrefab, _container);
            _resourceTexts[type] = textElement;
            SetText(type, amount);
        }

        private void UpdateResource(ResourceType type, int amount)
        {
            if (_resourceTexts.ContainsKey(type))
                SetText(type, amount);
            else
                CreateResourceUI(type, amount);
        }

        /// <summary>Shows only what the player owns, so the list stays short.</summary>
        private void SetText(ResourceType type, int amount)
        {
            var text = _resourceTexts[type];
            text.text = $"{ResourceNames.GetDisplayName(type)}: {amount}";
            text.gameObject.SetActive(amount > 0);
        }
    }
}
