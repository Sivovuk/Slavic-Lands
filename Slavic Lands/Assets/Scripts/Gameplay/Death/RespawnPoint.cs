using UnityEngine;

namespace Gameplay.Death
{
    /// <summary>
    /// Where the player wakes up after dying (e.g. the village fire).
    /// If the scene has none, the player respawns at their starting position in the scene.
    /// </summary>
    public class RespawnPoint : MonoBehaviour
    {
        [Tooltip("Higher priority wins when there are several (later: last visited shrine).")]
        public int Priority;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(0.8f, 2f, 0f));
        }
    }
}
