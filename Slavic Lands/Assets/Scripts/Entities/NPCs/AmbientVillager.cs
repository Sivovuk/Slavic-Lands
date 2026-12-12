using Data.Interaction;
using Gameplay.Interaction;
using Gameplay.Player;
using TMPro;
using UI.Runtime;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Ambient villager (Phase 3): does a job (wander, run errands, chop, mine, smith, cook, chat) and drops
    /// short small-talk lines that hint at mobs and the dungeon. Speech bubbles appear when the player is near;
    /// E (through NPCDialogueTrigger) gives one random tip.
    /// Work animations are placeholders (a swinging tool) until real sprites / animator states exist -
    /// if the NPC has an Animator with a matching bool parameter (Cutting, Mining, Smithing, Cooking, Talking, Running),
    /// it is switched on as well.
    /// </summary>
    public class AmbientVillager : MonoBehaviour, IDialogueProvider
    {
        public enum Gender
        {
            Man,
            Woman
        }

        public enum Activity
        {
            Idle,
            Wander,
            Run,
            Cutting,
            Mining,
            Smithing,
            Cooking,
            Talking
        }

        [SerializeField] private string _displayName = "Meštanin";
        [SerializeField] private Gender _gender = Gender.Man;
        [SerializeField] private Activity _activity = Activity.Wander;

        [Header("Run (errands)")]
        [SerializeField] private float _runSpeed = 3.5f;
        [SerializeField] private float _runRange = 6f;

        [Header("Small talk")]
        [SerializeField] private float _bubbleRange = 4f;
        [SerializeField] private Vector2 _bubbleInterval = new Vector2(6f, 11f);
        [SerializeField] private float _bubbleDuration = 3.5f;

        [TextArea(1, 3)]
        [SerializeField] private string[] _smallTalk =
        {
            "Drekavac uvek zasvetli pre skoka. Tada podigni štit!",
            "Rusalke te usporavaju. Bolje ih gađaj lukom izdaleka.",
            "Milosnica nikad ne sleće. Samo strela može da je obori.",
            "Ako pogineš, vrati se po svoje stvari pre nego što opet nastradaš.",
            "Kovač otkupljuje rude, a trgovac sve ostalo.",
            "Kuvano meso vredi triput više od sirovog."
        };

        private NPCMovement _wander;
        private Animator _animator;
        private Transform _tool;
        private TextMeshPro _bubble;
        private TextMeshPro _nameLabel;
        private float _homeX;
        private float _runTarget;
        private float _runPause;
        private float _nextBubble;
        private float _hideBubbleAt;
        private bool _inDialogue;

        public Gender VillagerGender { get => _gender; set => _gender = value; }
        public Activity CurrentActivity { get => _activity; set => _activity = value; }
        public string DisplayName { get => _displayName; set => _displayName = value; }
        public string[] SmallTalk { get => _smallTalk; set => _smallTalk = value; }

        private void Awake()
        {
            _wander = GetComponent<NPCMovement>();
            _animator = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            _homeX = _runTarget = transform.position.x;
            _nextBubble = Time.time + Random.Range(_bubbleInterval.x, _bubbleInterval.y);

            // Only wandering villagers use the generic wander logic; the others are driven here.
            if (_wander != null) _wander.enabled = _activity == Activity.Wander;

            if (TryGetComponent(out Rigidbody2D rb))
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = Vector2.zero;
            }

            BuildLabels();
            BuildTool();
            SetAnimatorFlag(_activity.ToString(), true);

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.DialogueStarted += HandleDialogueStarted;
                DialogueManager.Instance.DialogueClosed += HandleDialogueClosed;
            }
        }

        private void OnDestroy()
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.DialogueStarted -= HandleDialogueStarted;
                DialogueManager.Instance.DialogueClosed -= HandleDialogueClosed;
            }
        }

        private void HandleDialogueStarted(GameObject source)
        {
            if (source == gameObject) _inDialogue = true;
        }

        private void HandleDialogueClosed(GameObject source)
        {
            if (source == gameObject) _inDialogue = false;
        }

        // --- VISUALS ---

        private void BuildLabels()
        {
            float top = GetTopY();

            _nameLabel = CreateLabel("NameLabel", new Vector3(0f, top + 0.35f, 0f), 2.2f);
            _nameLabel.text = _displayName;
            _nameLabel.color = new Color(1f, 0.92f, 0.75f);

            _bubble = CreateLabel("Bubble", new Vector3(0f, top + 1.1f, 0f), 2.4f);
            _bubble.rectTransform.sizeDelta = new Vector2(7f, 2f);
            _bubble.textWrappingMode = TextWrappingModes.Normal;
            _bubble.gameObject.SetActive(false);
        }

        private TextMeshPro CreateLabel(string objectName, Vector3 localPosition, float size)
        {
            var existing = transform.Find(objectName);
            var label = existing != null ? existing.GetComponent<TextMeshPro>() : new GameObject(objectName).AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.localPosition = localPosition;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(5f, 1f);
            label.GetComponent<MeshRenderer>().sortingOrder = 20;
            return label;
        }

        private float GetTopY()
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            return sr != null ? sr.bounds.max.y - transform.position.y : 1f;
        }

        private void BuildTool()
        {
            Color color;
            switch (_activity)
            {
                case Activity.Cutting: color = new Color(0.55f, 0.4f, 0.25f); break;   // axe handle
                case Activity.Mining: color = new Color(0.5f, 0.5f, 0.55f); break;     // pickaxe
                case Activity.Smithing: color = new Color(0.3f, 0.3f, 0.32f); break;   // hammer
                case Activity.Cooking: color = new Color(0.7f, 0.6f, 0.45f); break;    // ladle
                default: return;
            }

            var pivot = new GameObject("ToolPivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0.35f, GetTopY() * 0.55f, 0f);

            var tool = new GameObject("Tool").AddComponent<SpriteRenderer>();
            tool.transform.SetParent(pivot, false);
            tool.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            tool.transform.localScale = new Vector3(0.12f, 0.7f, 1f);
            tool.sprite = RuntimeUIFactory.WhiteSprite;
            tool.color = color;
            var body = GetComponentInChildren<SpriteRenderer>();
            tool.sortingOrder = body != null ? body.sortingOrder + 1 : 5;
            _tool = pivot;
        }

        private void SetAnimatorFlag(string parameter, bool value)
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var p in _animator.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == parameter)
                    _animator.SetBool(parameter, value);
        }

        // --- BEHAVIOUR ---

        private void Update()
        {
            if (!_inDialogue)
            {
                AnimateWork();
                if (_activity == Activity.Run) UpdateRun();
            }

            UpdateBubble();
        }

        private void AnimateWork()
        {
            if (_tool == null) return;

            float t = Time.time;
            switch (_activity)
            {
                case Activity.Cutting:
                case Activity.Mining:
                case Activity.Smithing:
                    // Raise slowly, strike fast.
                    float phase = Mathf.Repeat(t * 0.9f, 1f);
                    float angle = phase < 0.75f ? Mathf.Lerp(-20f, 70f, phase / 0.75f) : Mathf.Lerp(70f, -40f, (phase - 0.75f) / 0.25f);
                    _tool.localRotation = Quaternion.Euler(0f, 0f, angle);
                    break;
                case Activity.Cooking:
                    _tool.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f) * 25f);
                    break;
            }
        }

        private void UpdateRun()
        {
            if (_runPause > 0f)
            {
                _runPause -= Time.deltaTime;
                return;
            }

            float x = Mathf.MoveTowards(transform.position.x, _runTarget, _runSpeed * Time.deltaTime);
            Face(_runTarget - transform.position.x);
            transform.position = new Vector3(x, transform.position.y, transform.position.z);

            if (Mathf.Approximately(x, _runTarget))
            {
                _runTarget = _homeX + Random.Range(-_runRange, _runRange);
                _runPause = Random.Range(1f, 3f);
            }
        }

        private void Face(float direction)
        {
            if (Mathf.Abs(direction) < 0.01f) return;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
                if (sr.transform == transform) sr.flipX = direction < 0f;
        }

        private void UpdateBubble()
        {
            if (_bubble == null) return;

            if (_bubble.gameObject.activeSelf && Time.time >= _hideBubbleAt)
                _bubble.gameObject.SetActive(false);

            if (_inDialogue || Time.time < _nextBubble || _smallTalk == null || _smallTalk.Length == 0) return;

            var player = PlayerController.Instance;
            bool near = player != null && Vector2.Distance(player.transform.position, transform.position) <= _bubbleRange;
            // Talking villagers chat even when the player is not around.
            if (!near && _activity != Activity.Talking) return;

            _bubble.text = _smallTalk[Random.Range(0, _smallTalk.Length)];
            _bubble.gameObject.SetActive(true);
            _hideBubbleAt = Time.time + _bubbleDuration;
            _nextBubble = Time.time + Random.Range(_bubbleInterval.x, _bubbleInterval.y);
        }

        // --- DIALOGUE ---

        public DialogueDataSO BuildDialogue()
        {
            string greeting = _gender == Gender.Woman ? "Zdravo, junače." : "Pomaže Bog.";
            string tip = _smallTalk != null && _smallTalk.Length > 0 ? _smallTalk[Random.Range(0, _smallTalk.Length)] : "Lep dan, zar ne?";
            if (_bubble != null) _bubble.gameObject.SetActive(false);
            return DialogueDataSO.CreateRuntime($"{greeting} {tip}");
        }
    }
}
