using TMPro;
using UnityEngine;

namespace Combat.Feedback
{
    /// <summary>
    /// Readable enemy attack warnings (Phase 5). The colour tells the player how to answer:
    ///  - <see cref="Kind.Melee"/>    red "!"   - blockable: raise the shield or dash,
    ///  - <see cref="Kind.Charge"/>   red "!!" + arrow on the ground - blockable, but dashing through is safer,
    ///  - <see cref="Kind.Ranged"/>   blue "!"  - a projectile is coming: block, dash or break line of sight,
    ///  - <see cref="Kind.Unblockable"/> orange "!!" + growing ground ring - the shield won't help: get out of the ring.
    /// Added on demand by the attacker (animals, dungeon mobs, bosses). Purely visual.
    /// </summary>
    public class AttackTelegraph : MonoBehaviour
    {
        public enum Kind
        {
            Melee,
            Charge,
            Ranged,
            Unblockable
        }

        private TextMeshPro _mark;
        private SpriteRenderer _ring;
        private SpriteRenderer _arrow;
        private Renderer[] _bodyRenderers;
        private Kind _kind;
        private float _start;
        private float _duration;
        private float _radius;
        private float _direction;
        private bool _active;
        private Entities.EntityBase _entity;

        public bool IsActive => _active;

        public static AttackTelegraph For(GameObject owner)
        {
            return owner.TryGetComponent(out AttackTelegraph t) ? t : owner.AddComponent<AttackTelegraph>();
        }

        public static Color ColorOf(Kind kind) => kind switch
        {
            Kind.Ranged => new Color(0.35f, 0.75f, 1f),
            Kind.Unblockable => new Color(1f, 0.55f, 0.1f),
            _ => new Color(1f, 0.2f, 0.2f)
        };

        /// <param name="radius">Unblockable: radius of the danger zone.</param>
        /// <param name="direction">Charge: -1 / +1 along x.</param>
        public void Show(Kind kind, float duration, float radius = 0f, float direction = 0f)
        {
            Build();
            _kind = kind;
            _start = Time.time;
            _duration = Mathf.Max(0.05f, duration);
            _radius = radius;
            _direction = direction;
            _active = true;

            var color = ColorOf(kind);
            _mark.text = kind is Kind.Charge or Kind.Unblockable ? "!!" : "!";
            _mark.color = color;
            _mark.gameObject.SetActive(true);
            PlaceMark();

            _ring.gameObject.SetActive(kind == Kind.Unblockable && radius > 0f);

            // Phase 6: the creature's own cry warns by ear too (throttled per creature).
            if (_entity != null || TryGetComponent(out _entity))
                GameAudio.AudioManager.PlayCry(_entity.KindName, transform.position, this,
                    kind == Kind.Unblockable ? 0f : 3.5f, kind == Kind.Unblockable ? 1f : 0.7f);
            _arrow.gameObject.SetActive(kind == Kind.Charge && !Mathf.Approximately(direction, 0f));
            Update();
        }

        public void Hide()
        {
            _active = false;
            if (_mark != null) _mark.gameObject.SetActive(false);
            if (_ring != null) _ring.gameObject.SetActive(false);
            if (_arrow != null) _arrow.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();

        private void Build()
        {
            if (_mark != null) return;

            _bodyRenderers = GetComponentsInChildren<SpriteRenderer>(true);

            _mark = new GameObject("TelegraphMark").AddComponent<TextMeshPro>();
            _mark.transform.SetParent(transform, false);
            _mark.fontSize = 7f;
            _mark.fontStyle = FontStyles.Bold;
            _mark.alignment = TextAlignmentOptions.Center;
            _mark.rectTransform.sizeDelta = new Vector2(3f, 1.5f);
            _mark.outlineWidth = 0.3f;
            _mark.outlineColor = new Color32(0, 0, 0, 230);
            _mark.GetComponent<MeshRenderer>().sortingOrder = 35;

            // World-space ring / arrow live outside the (possibly scaled / flipped) body.
            _ring = new GameObject("TelegraphRing").AddComponent<SpriteRenderer>();
            _ring.sprite = FeedbackSprites.Ring;
            _ring.sortingOrder = 2;

            _arrow = new GameObject("TelegraphArrow").AddComponent<SpriteRenderer>();
            _arrow.sprite = Fx.WhiteSprite;
            _arrow.sortingOrder = 2;

            Hide();
        }

        private void PlaceMark()
        {
            float top = 1.4f;
            if (_bodyRenderers != null)
                foreach (var r in _bodyRenderers)
                    if (r != null && r.enabled && r.gameObject.name != "TelegraphArrow")
                        top = Mathf.Max(top, r.bounds.max.y - transform.position.y);

            // Compensate the owner's scale so the mark keeps its size on big bosses.
            float scale = Mathf.Abs(transform.lossyScale.y) > 0.01f ? 1f / Mathf.Abs(transform.lossyScale.y) : 1f;
            _mark.transform.localScale = new Vector3(Mathf.Sign(transform.lossyScale.x) * scale, scale, 1f);
            _mark.transform.position = transform.position + new Vector3(0f, top + 0.45f, 0f);
        }

        private void Update()
        {
            if (!_active) return;

            float t = Mathf.Clamp01((Time.time - _start) / _duration);
            var color = ColorOf(_kind);

            // Mark: pops in, then pulses faster as the hit gets closer.
            float pulse = 1f + Mathf.Sin(Time.time * Mathf.Lerp(10f, 28f, t)) * 0.12f;
            float pop = t < 0.15f ? Mathf.Lerp(0.3f, 1.2f, t / 0.15f) : 1f;
            float baseScale = Mathf.Abs(transform.lossyScale.y) > 0.01f ? 1f / Mathf.Abs(transform.lossyScale.y) : 1f;
            _mark.transform.localScale = new Vector3(Mathf.Sign(transform.lossyScale.x) * baseScale, baseScale, 1f) * (pop * pulse);

            if (_ring.gameObject.activeSelf)
            {
                // Fills up to the real danger radius exactly when the slam lands.
                float size = _radius * 2f * Mathf.Lerp(0.35f, 1f, t);
                _ring.transform.position = transform.position + new Vector3(0f, 0.1f, 0f);
                _ring.transform.localScale = new Vector3(size, size * 0.35f, 1f);
                _ring.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.35f, 0.9f, t));
            }

            if (_arrow.gameObject.activeSelf)
            {
                float length = Mathf.Lerp(1f, 4f, t);
                _arrow.transform.position = transform.position + new Vector3(_direction * (0.5f + length / 2f), 0.12f, 0f);
                _arrow.transform.localScale = new Vector3(length, 0.12f, 1f);
                _arrow.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.3f, 0.8f, t));
            }
        }

        private void OnDestroy()
        {
            if (_ring != null) Destroy(_ring.gameObject);
            if (_arrow != null) Destroy(_arrow.gameObject);
        }

        private static class Fx
        {
            public static Sprite WhiteSprite => UI.Runtime.RuntimeUIFactory.WhiteSprite;
        }
    }
}
