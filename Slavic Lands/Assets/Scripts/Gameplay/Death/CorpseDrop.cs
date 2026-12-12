using System.Collections.Generic;
using Gameplay.Player;
using Gameplay.Resources;
using TMPro;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Death
{
    /// <summary>
    /// The pile of resources left where the player died. Walking into it gives everything back.
    /// Only one exists at a time - dying again destroys the previous one for good.
    /// </summary>
    public class CorpseDrop : MonoBehaviour
    {
        private readonly Dictionary<ResourceType, int> _resources = new Dictionary<ResourceType, int>();
        private PlayerDeathController _owner;
        private bool _collected;
        private SpriteRenderer _glow;
        private SpriteRenderer _beam;

        /// <summary>The corpse waiting to be collected, if any (Phase 5: HUD arrow points at it).</summary>
        public static CorpseDrop Active { get; private set; }

        public IReadOnlyDictionary<ResourceType, int> Resources => _resources;

        public int TotalAmount
        {
            get
            {
                int total = 0;
                foreach (var amount in _resources.Values) total += amount;
                return total;
            }
        }

        public static CorpseDrop Create(Vector3 position, Dictionary<ResourceType, int> resources, PlayerDeathController owner)
        {
            var go = new GameObject("PlayerCorpse");
            go.transform.position = position;

            var corpse = go.AddComponent<CorpseDrop>();
            corpse._owner = owner;
            foreach (var pair in resources)
                if (pair.Value > 0) corpse._resources[pair.Key] = pair.Value;

            corpse.BuildVisual();
            Active = corpse;

            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            trigger.offset = new Vector2(0f, 0.5f);

            return corpse;
        }

        private void BuildVisual()
        {
            // Placeholder art: a dark mound with a pulsing glow and a label. Swap for a sprite later.
            var mound = new GameObject("Mound").AddComponent<SpriteRenderer>();
            mound.transform.SetParent(transform, false);
            mound.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            mound.transform.localScale = new Vector3(1.2f, 0.4f, 1f);
            mound.sprite = RuntimeUIFactory.WhiteSprite;
            mound.color = new Color(0.25f, 0.2f, 0.18f);
            mound.sortingOrder = 6;

            _glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
            _glow.transform.SetParent(transform, false);
            _glow.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            _glow.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            _glow.sprite = RuntimeUIFactory.WhiteSprite;
            _glow.color = new Color(0.6f, 0.9f, 1f, 0.8f);
            _glow.sortingOrder = 7;

            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.text = "Tvoji resursi";

            // Phase 5: a tall light beam so the corpse is visible from far away.
            _beam = new GameObject("Beam").AddComponent<SpriteRenderer>();
            _beam.transform.SetParent(transform, false);
            _beam.transform.localPosition = new Vector3(0f, 4f, 0f);
            _beam.transform.localScale = new Vector3(0.5f, 8f, 1f);
            _beam.sprite = RuntimeUIFactory.WhiteSprite;
            _beam.color = new Color(0.6f, 0.9f, 1f, 0.18f);
            _beam.sortingOrder = 5;
            label.rectTransform.sizeDelta = new Vector2(6f, 1f);
            label.GetComponent<MeshRenderer>().sortingOrder = 8;
        }

        private void Update()
        {
            if (_glow == null) return;
            float pulse = 0.3f + Mathf.PingPong(Time.time * 0.6f, 0.15f);
            _glow.transform.localScale = new Vector3(pulse, pulse, 1f);
            if (_beam != null)
            {
                float a = 0.12f + Mathf.PingPong(Time.time * 0.25f, 0.12f);
                _beam.color = new Color(0.6f, 0.9f, 1f, a);
                _beam.transform.localScale = new Vector3(0.4f + a, 8f, 1f);
            }
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        private void TryCollect(Collider2D other)
        {
            if (_collected) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player == null || player.PlayerHealth.IsDead) return;

            _collected = true;
            foreach (var pair in _resources)
                player.PlayerResources.AddResource(pair.Value, pair.Key);

            ScreenMessageUI.Show("Vratio si svoje resurse!", 2f);
            GameAudio.AudioManager.Play(GameAudio.SoundId.Pickup);
            _owner?.NotifyCorpseCollected(this);
            player.SavePlayer();
            Destroy(gameObject);
        }
    }
}
