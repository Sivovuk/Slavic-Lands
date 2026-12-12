using System.Collections.Generic;
using Data.Interaction;
using Gameplay.Interaction;
using Gameplay.Player;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Starts this NPC's dialogue when it is the closest available NPC to the interacting player.
    /// </summary>
    public class NPCDialogueTrigger : MonoBehaviour
    {
        [SerializeField] private string _npcName = "Mještanin";
        [SerializeField] private DialogueDataSO _dialogueData; // The dialogue script assigned to this NPC
        [SerializeField] private Data.Shop.ShopSO _shopData;   // Optional shop assigned to this NPC
        private static readonly HashSet<NPCDialogueTrigger> ActiveTriggers = new HashSet<NPCDialogueTrigger>();

        private readonly HashSet<Collider2D> _playerColliders = new HashSet<Collider2D>();
        private PlayerInputSystem _playerInputSystem;

        private void OnEnable()
        {
            ActiveTriggers.Add(this);
        }

        private void OnDisable()
        {
            ActiveTriggers.Remove(this);
            UnsubscribeFromPlayerInput();

            if (DialogueManager.Instance != null &&
                DialogueManager.Instance.DialogueSource == gameObject)
                DialogueManager.Instance.CloseDialogue();

            _playerColliders.Clear();
        }

        /// <summary>
        /// Triggered when the player presses the interaction button while near the NPC.
        /// Starts this NPC's dialogue; player responses (talk / trade / leave) are defined
        /// in the DialogueDataSO and handled by DialogueManager.
        /// </summary>
        private void OnInteraction()
        {
            if (Gameplay.Shop.ShopManager.Instance != null && Gameplay.Shop.ShopManager.Instance.IsShopOpen)
                return;

            DialogueManager dialogueManager = DialogueManager.Instance;
            if (dialogueManager == null)
                return;

            if (dialogueManager.IsDialogueActive)
            {
                if (dialogueManager.DialogueSource == gameObject)
                    dialogueManager.SkipAnimation();

                return;
            }

            if (FindClosestInRange() != this)
                return;

            // Runtime dialogue (quests, small talk, cook) wins over the fixed asset.
            DialogueDataSO data = null;
            if (TryGetComponent(out IDialogueProvider provider))
                data = provider.BuildDialogue();
            if (data == null)
                data = _dialogueData;

            if (data == null)
                return;

            dialogueManager.StartDialogue(data, gameObject, _shopData);
        }

        /// <summary>
        /// Detects when the player enters the NPC's interaction zone.
        /// </summary>
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !_playerColliders.Add(other))
                return;

            if (_playerInputSystem == null)
            {
                _playerInputSystem = other.GetComponentInParent<PlayerInputSystem>();
                if (_playerInputSystem == null)
                {
                    Debug.LogError("Player entered an NPC interaction zone without a PlayerInputSystem.", this);
                    _playerColliders.Remove(other);
                    return;
                }

                _playerInputSystem.OnInteractionClick += OnInteraction;
            }
        }

        /// <summary>
        /// Detects when the player leaves the NPC's interaction zone.
        /// Closes the dialogue if it was open.
        /// </summary>
        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || !_playerColliders.Remove(other))
                return;

            if (_playerColliders.Count > 0)
                return;

            UnsubscribeFromPlayerInput();

            if (DialogueManager.Instance != null &&
                DialogueManager.Instance.DialogueSource == gameObject)
                DialogueManager.Instance.CloseDialogue();

        }

        public string NpcName
        {
            get => _npcName;
            set => _npcName = value;
        }

        public DialogueDataSO DialogueData
        {
            get => _dialogueData;
            set => _dialogueData = value;
        }

        public Data.Shop.ShopSO ShopData
        {
            get => _shopData;
            set => _shopData = value;
        }

        private static NPCDialogueTrigger FindClosestInRange()
        {
            NPCDialogueTrigger closest = null;
            float closestDistance = float.PositiveInfinity;

            foreach (NPCDialogueTrigger trigger in ActiveTriggers)
            {
                if (trigger == null || trigger._playerColliders.Count == 0 ||
                    trigger._playerInputSystem == null ||
                    (trigger._dialogueData == null && trigger._shopData == null &&
                     !trigger.TryGetComponent<IDialogueProvider>(out _)))
                    continue;

                float distance = (trigger.transform.position - trigger._playerInputSystem.transform.position).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closest = trigger;
                    closestDistance = distance;
                }
            }

            return closest;
        }

        private void UnsubscribeFromPlayerInput()
        {
            if (_playerInputSystem == null)
                return;

            _playerInputSystem.OnInteractionClick -= OnInteraction;
            _playerInputSystem = null;
        }
    }
}
