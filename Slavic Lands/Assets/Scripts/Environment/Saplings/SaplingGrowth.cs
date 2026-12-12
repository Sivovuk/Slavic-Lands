using System.Collections.Generic;
using Core;
using Gameplay.Player;
using Gameplay.Resources;
using UI.Runtime;
using UnityEngine;
using World.Persistence;

namespace Gameplay.Saplings
{
    /// <summary>
    /// A planted sapling. Grows (real time) and then replaces itself with the tree prefab.
    /// </summary>
    public class SaplingGrowth : MonoBehaviour
    {
        private SaplingSaveData _record;
        private SaplingConfigSO _config;
        private Transform _visual;

        public static void Spawn(SaplingSaveData record, SaplingConfigSO config)
        {
            if (record == null || config == null || config.TreePrefabs.Count == 0) return;

            var go = new GameObject("Sapling");
            go.transform.position = new Vector3(record.X, record.Y, 0f);
            var growth = go.AddComponent<SaplingGrowth>();
            growth._record = record;
            growth._config = config;
            growth.BuildVisual();
            growth.CheckGrown();
        }

        private void BuildVisual()
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            if (_config.SaplingSprite != null)
            {
                sr.sprite = _config.SaplingSprite;
            }
            else
            {
                sr.sprite = RuntimeUIFactory.WhiteSprite;
                sr.color = new Color(0.35f, 0.7f, 0.25f);
            }

            _visual = visual.transform;
            UpdateVisual();
        }

        private float Growth01 =>
            Mathf.Clamp01((float)((WorldStateManager.UtcNowSeconds - _record.PlantedUtc) / Mathf.Max(1f, _record.GrowSeconds)));

        private void UpdateVisual()
        {
            if (_visual == null) return;
            float g = Growth01;
            // Procedural sprout: thin stem that gets taller as it grows.
            Vector3 scale = _config.SaplingSprite != null
                ? Vector3.one * Mathf.Lerp(0.4f, 1f, g)
                : new Vector3(0.25f, Mathf.Lerp(0.3f, 1.2f, g), 1f);
            _visual.localScale = scale;
            _visual.localPosition = new Vector3(0f, scale.y * 0.5f, 0f);
        }

        private void Update()
        {
            UpdateVisual();
            CheckGrown();
        }

        private void CheckGrown()
        {
            if (Growth01 < 1f) return;

            int index = Mathf.Clamp(_record.TreeIndex, 0, _config.TreePrefabs.Count - 1);
            var prefab = _config.TreePrefabs[index];
            if (prefab != null)
            {
                var tree = Instantiate(prefab, transform.position, Quaternion.identity);
                tree.SetPersistentId(_record.Id); // cutting it removes the sapling record
            }

            Destroy(gameObject);
        }
    }
}
