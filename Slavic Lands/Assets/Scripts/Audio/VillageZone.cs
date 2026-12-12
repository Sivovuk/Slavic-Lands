using UnityEngine;

namespace GameAudio
{
    /// <summary>
    /// Trigger area of the village (Phase 6). Inside it the village music plays instead of the forest music.
    /// Trigger box around the village NPCs (object "Zona sela (muzika)") - resize the BoxCollider2D as needed.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class VillageZone : MonoBehaviour
    {
        private static int _inside;

        public static bool PlayerInside => _inside > 0;

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(40f, 12f);
        }

        private void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _inside++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player")) _inside = Mathf.Max(0, _inside - 1);
        }

        private void OnDisable() => _inside = 0;

        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.25f);
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
    }
}
