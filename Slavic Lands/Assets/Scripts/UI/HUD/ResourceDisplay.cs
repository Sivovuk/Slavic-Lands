using System;
using System.Collections.Generic;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UI.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace UI.HUD
{
    /// <summary>
    /// Small HUD list in the top-left corner. Since Phase 9 the full list is in the inventory (I),
    /// so the HUD only shows Groš (with the coin from UIArt) and arrows, plus a hint for the inventory key.
    /// </summary>
    public class ResourceDisplay : MonoBehaviour
    {
        private static readonly ResourceType[] HudTypes = { ResourceType.Gros, ResourceType.Arrows };

        [SerializeField] private Transform _container;
        [SerializeField] private TMP_Text _resourcePrefab;

        private readonly Dictionary<ResourceType, TMP_Text> _resourceTexts = new();
        private bool _grosHasCoin;

        public void Initialize(PlayerResource playerResource)
        {
            playerResource.OnResourceChanged -= UpdateResource;
            playerResource.OnResourceChanged += UpdateResource;

            // Placeholder rows from the prefab are only there for editing the layout.
            foreach (Transform child in _container)
                Destroy(child.gameObject);
            _resourceTexts.Clear();

            AddBackdrop();

            foreach (var type in HudTypes)
                CreateResourceUI(type, playerResource.GetResource(type));

            var hint = Instantiate(_resourcePrefab, _container);
            hint.text = "<size=80%><color=#BBBBBB>I - inventar</color></size>";
        }

        /// <summary>Dark box that fits the rows, so the text stays readable over bright trees.</summary>
        private void AddBackdrop()
        {
            if (_container.TryGetComponent(out Image _) || !_container.TryGetComponent(out VerticalLayoutGroup layout)) return;

            ((RectTransform)_container).anchoredPosition = new Vector2(20f, -20f);
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 4f;
            layout.childControlWidth = layout.childControlHeight = true;

            var fitter = _container.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var backdrop = _container.gameObject.AddComponent<Image>();
            backdrop.color = RuntimeUIFactory.HudBackdrop;
            backdrop.raycastTarget = false;
        }

        private void CreateResourceUI(ResourceType type, int amount)
        {
            var textElement = Instantiate(_resourcePrefab, _container);
            _resourceTexts[type] = textElement;

            // Groš gets the coin instead of its name.
            if (type == ResourceType.Gros && UIArt.Instance != null)
                _grosHasCoin = RuntimeUIFactory.AddLeadingIcon(textElement, UIArt.Instance.Coin, textElement.fontSize * 1.1f) != null;

            SetText(type, amount);
        }

        private void UpdateResource(ResourceType type, int amount)
        {
            if (_resourceTexts.ContainsKey(type))
                SetText(type, amount);
        }

        /// <summary>Groš is always shown; arrows only when the player has some.</summary>
        private void SetText(ResourceType type, int amount)
        {
            var text = _resourceTexts[type];
            text.text = type == ResourceType.Gros && _grosHasCoin
                ? amount.ToString()
                : $"{ResourceNames.GetDisplayName(type)}: {amount}";
            text.gameObject.SetActive(type == ResourceType.Gros || amount > 0);
        }
    }
}
