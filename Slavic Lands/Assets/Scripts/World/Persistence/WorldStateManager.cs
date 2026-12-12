using System;
using System.Collections.Generic;
using System.Globalization;
using SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace World.Persistence
{
    [Serializable]
    public class WorldSaveData
    {
        public int SchemaVersion = 1;
        public List<string> DestroyedIds = new();
        public List<NodeStockSaveData> NodeStocks = new();
        public List<SaplingSaveData> Saplings = new();
    }

    [Serializable]
    public class NodeStockSaveData
    {
        public string Id;
        public int Stock;
        public double LastRegrowUtc;
    }

    [Serializable]
    public class SaplingSaveData
    {
        public string Id;
        public string SceneName;
        public float X;
        public float Y;
        public int TreeIndex;
        public double PlantedUtc;
        public float GrowSeconds;
    }

    /// <summary>
    /// Remembers changes the player made to the outside world so they survive a restart:
    /// cut trees (trees never respawn by themselves), rock stock (phased regrowth) and planted saplings.
    /// Lives for the whole session (DontDestroyOnLoad) and writes world_save.json next to the player save.
    /// Timers use real UTC time, so rocks regrow and saplings grow while the game is closed.
    /// </summary>
    public class WorldStateManager : MonoBehaviour
    {
        public static WorldStateManager Instance { get; private set; }

        private const float SaveDebounceSeconds = 1f;

        private WorldSaveData _data = new WorldSaveData();
        private HashSet<string> _destroyed = new HashSet<string>();
        private bool _dirty;
        private float _dirtySince;

        public static double UtcNowSeconds => DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;

        /// <summary>Creates the manager if it does not exist yet (called by the bootstrap before the first scene loads).</summary>
        public static WorldStateManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[WorldState]");
            DontDestroyOnLoad(go);
            return go.AddComponent<WorldStateManager>();
        }

        /// <summary>Deterministic id for an object placed in a scene: scene + prefab name + rounded position.</summary>
        public static string BuildSceneId(GameObject go)
        {
            var pos = go.transform.position;
            string cleanName = go.name.Replace("(Clone)", string.Empty).Trim();
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2:F1}|{3:F1}",
                go.scene.name, cleanName, pos.x, pos.y);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Load();
        }

        private void Load()
        {
            if (SaveManager.TryLoadJson(SaveManager.WorldSaveFileName, out WorldSaveData loaded))
                _data = loaded;

            _data.DestroyedIds ??= new List<string>();
            _data.NodeStocks ??= new List<NodeStockSaveData>();
            _data.Saplings ??= new List<SaplingSaveData>();
            _destroyed = new HashSet<string>(_data.DestroyedIds);
        }

        // --- DESTROYED NODES (trees) ---

        public bool IsDestroyed(string id) => !string.IsNullOrEmpty(id) && _destroyed.Contains(id);

        public void MarkDestroyed(string id)
        {
            if (string.IsNullOrEmpty(id)) return;

            // A planted tree that gets cut simply stops existing - drop its sapling record.
            if (_data.Saplings.RemoveAll(s => s.Id == id) > 0)
            {
                MarkDirty();
                return;
            }

            if (_destroyed.Add(id))
            {
                _data.DestroyedIds.Add(id);
                MarkDirty();
            }
        }

        // --- REGROWING NODES (rocks) ---

        public bool TryGetNodeStock(string id, out int stock, out double lastRegrowUtc)
        {
            var entry = _data.NodeStocks.Find(n => n.Id == id);
            stock = entry?.Stock ?? 0;
            lastRegrowUtc = entry?.LastRegrowUtc ?? 0;
            return entry != null;
        }

        public void SetNodeStock(string id, int stock, double lastRegrowUtc)
        {
            if (string.IsNullOrEmpty(id)) return;
            var entry = _data.NodeStocks.Find(n => n.Id == id);
            if (entry == null)
            {
                entry = new NodeStockSaveData { Id = id };
                _data.NodeStocks.Add(entry);
            }

            entry.Stock = stock;
            entry.LastRegrowUtc = lastRegrowUtc;
            MarkDirty();
        }

        // --- SAPLINGS ---

        public IEnumerable<SaplingSaveData> GetSaplings(string sceneName)
        {
            foreach (var sapling in _data.Saplings)
                if (sapling.SceneName == sceneName)
                    yield return sapling;
        }

        public void AddSapling(SaplingSaveData sapling)
        {
            _data.Saplings.Add(sapling);
            MarkDirty();
        }

        // --- SAVING ---

        private void MarkDirty()
        {
            if (!_dirty) _dirtySince = Time.unscaledTime;
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (_dirty && Time.unscaledTime - _dirtySince >= SaveDebounceSeconds)
                SaveNow();
        }

        public void SaveNow()
        {
            _dirty = false;
            SaveManager.SaveJson(SaveManager.WorldSaveFileName, _data);
        }

        /// <summary>Forgets all world changes (used together with deleting the player save).</summary>
        public void ResetWorld()
        {
            _data = new WorldSaveData();
            _destroyed.Clear();
            SaveNow();
        }

        private void OnApplicationQuit()
        {
            if (_dirty) SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _dirty) SaveNow();
        }

        public static string CurrentSceneName => SceneManager.GetActiveScene().name;
    }
}
