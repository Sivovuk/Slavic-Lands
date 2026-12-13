using System.Collections;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Body of a dead animal / mob left behind by EntityAnimator: waits, fades out and removes itself.
    /// </summary>
    public class EntityCorpse : MonoBehaviour
    {
        public void Begin(float hold, float fade) => StartCoroutine(Run(hold, fade));

        private IEnumerator Run(float hold, float fade)
        {
            yield return new WaitForSeconds(hold);

            var renderers = GetComponentsInChildren<SpriteRenderer>();
            float t = 0f;
            while (t < fade)
            {
                t += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(t / fade);
                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    var c = r.color;
                    c.a = a;
                    r.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
