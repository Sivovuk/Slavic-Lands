using System;
using System.Collections;
using System.Collections.Generic;
using Data.Interaction;
using Gameplay.Player;
using TMPro;
using UnityEngine;

namespace Gameplay.Interaction
{
    /// <summary>
    /// Singleton class that manages displaying dialogue lines on the screen.
    /// Handles typing effect, sentence progression, and UI visibility.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        [SerializeField] private GameObject _dialogueBox;     // UI container for dialogue
        [SerializeField] private TMP_Text _dialogueText;      // Text component for showing sentences

        [Header("Responses")]
        [Tooltip("Container where response buttons are spawned.")]
        [SerializeField] private Transform _responsesContainer;
        [Tooltip("Button prefab used for each response. Needs a TMP_Text child for the label.")]
        [SerializeField] private UnityEngine.UI.Button _responseButtonPrefab;
        [Tooltip("Optional hint shown while the player can continue (e.g. 'Klikni / E za nastavak').")]
        [SerializeField] private GameObject _continueHint;

        [Header("Typing")]
        [Tooltip("Seconds between typed characters.")]
        [SerializeField] private float _typingDelay = 0.02f;

        private DialogueDataSO _currentDialogue;
        private Data.Shop.ShopSO _currentShop;
        private readonly List<GameObject> _spawnedResponses = new List<GameObject>();
        private bool _isShowingResponses;

        private string[] _sentences;      // Sentences from the dialogue script
        private int _index;               // Tracks current sentence index
        private bool _isTyping;           // Is a sentence currently being typed?

        private Coroutine _typingCoroutine;

        // Singleton instance for global access
        public static DialogueManager Instance { get; private set; }

        public bool IsDialogueActive { get; private set; }
        public GameObject DialogueSource { get; private set; }
        public event Action<GameObject> DialogueStarted;
        public event Action<GameObject> DialogueClosed;

        private void Awake()
        {
            // Simple singleton enforcement
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);
        }

        /// <summary>
        /// True while response buttons are displayed and the player must pick one.
        /// </summary>
        public bool IsWaitingForResponse => _isShowingResponses;

        /// <summary>
        /// Begins a new dialogue session by activating UI and starting the typing effect.
        /// </summary>
        /// <param name="dialogueData">Dialogue to show.</param>
        /// <param name="source">Speaking NPC (used by listeners such as NPCMovement).</param>
        /// <param name="shop">Optional shop opened by an OpenShop response.</param>
        public void StartDialogue(DialogueDataSO dialogueData, GameObject source = null, Data.Shop.ShopSO shop = null)
        {
            if (!IsValid(dialogueData))
            {
                Debug.LogError("Cannot start a dialogue without at least one sentence.", this);
                return;
            }

            if (IsDialogueActive)
                CloseDialogue();

            DialogueSource = source;
            _currentShop = shop;
            IsDialogueActive = true;
            _dialogueBox.SetActive(true);

            if (PlayerController.Instance != null && PlayerController.Instance.PlayerMovement != null)
            {
                PlayerController.Instance.PlayerMovement.SetMovementLock(true);
            }

            BeginDialogue(dialogueData);
            DialogueStarted?.Invoke(DialogueSource);
        }

        /// <summary>
        /// Ends the dialogue, resets state, and hides the UI.
        /// </summary>
        public void CloseDialogue()
        {
            if (!IsDialogueActive)
                return;

            GameObject source = DialogueSource;
            IsDialogueActive = false;
            DialogueSource = null;
            _currentShop = null;
            _currentDialogue = null;

            StopTyping();
            ClearResponses();
            _sentences = null;
            _index = 0;
            _dialogueText.text = "";
            _dialogueBox.SetActive(false);

            if (PlayerController.Instance != null && PlayerController.Instance.PlayerMovement != null)
            {
                PlayerController.Instance.PlayerMovement.SetMovementLock(false);
            }

            DialogueClosed?.Invoke(source);
        }

        /// <summary>
        /// Called when the player clicks the dialogue box or presses the interaction button.
        /// Finishes typing, or continues to the next sentence. Ignored while responses are shown.
        /// </summary>
        public void SkipAnimation()
        {
            if (!IsDialogueActive || _isShowingResponses)
                return;

            if (_isTyping)
            {
                StopTyping();
                _dialogueText.text = _sentences[_index];
                OnSentenceFinished();
            }
            else
            {
                NextSentence();
            }
        }

        /// <summary>
        /// Replaces the open dialogue with another one (same speaker). Used by runtime dialogues
        /// such as quests ("Accept" -> next lines). Starts a new dialogue if none is open.
        /// </summary>
        public void ContinueWith(DialogueDataSO dialogueData)
        {
            if (!IsValid(dialogueData)) return;
            if (!IsDialogueActive)
            {
                StartDialogue(dialogueData, DialogueSource, _currentShop);
                return;
            }

            BeginDialogue(dialogueData);
        }

        /// <summary>
        /// Loads a dialogue into the open dialogue box without firing start/close events.
        /// Used for the first dialogue and for chained ContinueDialogue responses.
        /// </summary>
        private void BeginDialogue(DialogueDataSO dialogueData)
        {
            StopTyping();
            ClearResponses();

            _currentDialogue = dialogueData;
            _sentences = dialogueData.Sentences;
            _index = 0;
            _typingCoroutine = StartCoroutine(TypeSentence(_sentences[_index]));
        }

        /// <summary>
        /// Advances to the next sentence, or closes when finished and there are no responses.
        /// </summary>
        private void NextSentence()
        {
            if (_index < _sentences.Length - 1)
            {
                _index++;
                StopTyping();
                _typingCoroutine = StartCoroutine(TypeSentence(_sentences[_index]));
                return;
            }

            if (HasVisibleResponses())
                ShowResponses();
            else
                CloseDialogue();
        }

        /// <summary>
        /// Types out a sentence character by character for a typing effect.
        /// </summary>
        private IEnumerator TypeSentence(string sentence)
        {
            _isTyping = true;
            SetContinueHint(false);
            _dialogueText.text = "";

            var wait = new WaitForSeconds(_typingDelay);
            foreach (var letter in sentence)
            {
                _dialogueText.text += letter;
                yield return wait;
            }

            _typingCoroutine = null;
            OnSentenceFinished();
        }

        private void OnSentenceFinished()
        {
            _isTyping = false;

            bool isLastSentence = _index >= _sentences.Length - 1;
            if (isLastSentence && HasVisibleResponses())
                ShowResponses();
            else
                SetContinueHint(true);
        }

        private void StopTyping()
        {
            if (_typingCoroutine != null)
                StopCoroutine(_typingCoroutine);

            _typingCoroutine = null;
            _isTyping = false;
        }

        // --- Responses ---

        private bool HasVisibleResponses()
        {
            if (_currentDialogue == null || !_currentDialogue.HasResponses)
                return false;

            foreach (var response in _currentDialogue.Responses)
            {
                if (IsResponseAvailable(response))
                    return true;
            }

            return false;
        }

        private bool IsResponseAvailable(DialogueResponse response)
        {
            if (response == null)
                return false;

            // Trading is only offered by NPCs that actually have a shop.
            return response.Action != DialogueResponseAction.OpenShop || _currentShop != null;
        }

        private void ShowResponses()
        {
            ClearResponses();
            SetContinueHint(false);

            if (_responsesContainer == null || _responseButtonPrefab == null)
            {
                Debug.LogError("DialogueManager is missing the responses container or response button prefab.", this);
                return;
            }

            int number = 1;
            foreach (var response in _currentDialogue.Responses)
            {
                if (!IsResponseAvailable(response))
                    continue;

                var button = Instantiate(_responseButtonPrefab, _responsesContainer);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.text = number + ". " + response.Text;

                DialogueResponse captured = response;
                button.onClick.AddListener(() => SelectResponse(captured));
                _spawnedResponses.Add(button.gameObject);
                number++;
            }

            _responsesContainer.gameObject.SetActive(true);
            _isShowingResponses = true;
        }

        private void ClearResponses()
        {
            foreach (var go in _spawnedResponses)
            {
                if (go != null)
                    Destroy(go);
            }

            _spawnedResponses.Clear();
            _isShowingResponses = false;

            if (_responsesContainer != null)
                _responsesContainer.gameObject.SetActive(false);
        }

        private void SelectResponse(DialogueResponse response)
        {
            if (!IsDialogueActive || response == null)
                return;

            switch (response.Action)
            {
                case DialogueResponseAction.ContinueDialogue:
                    if (IsValid(response.NextDialogue))
                        BeginDialogue(response.NextDialogue);
                    else
                        CloseDialogue();
                    break;

                case DialogueResponseAction.OpenShop:
                    Data.Shop.ShopSO shop = _currentShop;
                    CloseDialogue();
                    if (shop != null && Gameplay.Shop.ShopManager.Instance != null)
                        Gameplay.Shop.ShopManager.Instance.OpenShop(shop);
                    else
                        Debug.LogWarning("OpenShop response selected but no shop or ShopManager is available.", this);
                    break;

                case DialogueResponseAction.EndDialogue:
                    CloseDialogue();
                    break;

                case DialogueResponseAction.OpenUpgrades:
                    CloseDialogue();
                    UI.Runtime.UpgradeUI.Open();
                    break;

                case DialogueResponseAction.CookMeat:
                    CloseDialogue();
                    Gameplay.Cooking.CookingService.CookAtCook();
                    break;

                case DialogueResponseAction.Custom:
                    var callback = response.Callback;
                    var before = _currentDialogue;
                    callback?.Invoke();
                    // The callback may have chained another dialogue (BeginDialogue / StartDialogue); otherwise close.
                    if (IsDialogueActive && _currentDialogue == before)
                        CloseDialogue();
                    break;
            }
        }

        private void SetContinueHint(bool visible)
        {
            if (_continueHint != null)
                _continueHint.SetActive(visible);
        }

        private static bool IsValid(DialogueDataSO data)
        {
            return data != null && data.Sentences != null && data.Sentences.Length > 0;
        }
    }
}
