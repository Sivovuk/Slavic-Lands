using System;
using System.IO;
using UnityEngine;

namespace SaveSystem
{
    /// <summary>
    /// Static class responsible for saving, loading, and deleting player save data.
    /// Uses JSON serialization with Unity's JsonUtility and stores the file in persistent data path.
    /// </summary>
    public static class SaveManager
    {
        private const string SaveFileName = "player_save.json";
        private const string TemporarySaveFileName = "player_save.tmp";
        private const string BackupSaveFileName = "player_save.bak";

        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        private static string TemporarySaveFilePath => Path.Combine(Application.persistentDataPath, TemporarySaveFileName);
        private static string BackupSaveFilePath => Path.Combine(Application.persistentDataPath, BackupSaveFileName);

        /// <summary>
        /// Serializes PlayerProfileSaveData to JSON and writes it to disk.
        /// </summary>
        /// <param name="saveData">The player's profile data to save.</param>
        public static bool SavePlayer(PlayerProfileSaveData saveData)
        {
            if (saveData == null)
            {
                Debug.LogError("Cannot save player data because the data is null.");
                return false;
            }

            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string json = JsonUtility.ToJson(saveData, true);
                File.WriteAllText(TemporarySaveFilePath, json);

                if (File.Exists(SaveFilePath))
                {
                    File.Replace(TemporarySaveFilePath, SaveFilePath, BackupSaveFilePath, true);
                }
                else
                {
                    File.Move(TemporarySaveFilePath, SaveFilePath);
                }

                Debug.Log($"Player saved to: {SaveFilePath}");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to save player data: {exception}");
                TryDeleteFile(TemporarySaveFilePath);
                return false;
            }
        }

        /// <summary>True when a player save (or its backup) exists - the main menu offers "Nastavi".</summary>
        public static bool HasPlayerSave => File.Exists(SaveFilePath) || File.Exists(BackupSaveFilePath);

        /// <summary>
        /// Attempts to load a save file and deserialize it into PlayerProfileSaveData.
        /// </summary>
        /// <param name="saveData">The output loaded save data (null if not found).</param>
        /// <returns>True if save file exists and loads successfully, false otherwise.</returns>
        public static bool TryLoadPlayer(out PlayerProfileSaveData saveData)
        {
            if (!TryReadSaveFile(SaveFilePath, out saveData) &&
                !TryReadSaveFile(BackupSaveFilePath, out saveData))
            {
                saveData = null;
                Debug.LogWarning("No valid save file found.");
                return false;
            }

            Debug.Log("Game loaded.");
            return true;
        }

        /// <summary>
        /// Deletes all save files and legacy PlayerPrefs data.
        /// </summary>
        public static void DeleteAllSavedData()
        {
            TryDeleteFile(Path.Combine(Application.persistentDataPath, WorldSaveFileName));
            TryDeleteFile(SaveFilePath);
            TryDeleteFile(TemporarySaveFilePath);
            TryDeleteFile(BackupSaveFilePath);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("All saved player data deleted.");
        }

        // --- GENERIC JSON FILES (world state, future: chests, quests) ---

        public const string WorldSaveFileName = "world_save.json";

        /// <summary>Writes any JsonUtility-serializable object to persistentDataPath/fileName (atomic replace).</summary>
        public static bool SaveJson<T>(string fileName, T data)
        {
            string path = Path.Combine(Application.persistentDataPath, fileName);
            string tmp = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path))
                    File.Replace(tmp, path, path + ".bak", true);
                else
                    File.Move(tmp, path);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to save '{fileName}': {exception}");
                TryDeleteFile(tmp);
                return false;
            }
        }

        /// <summary>Reads a JSON file written by <see cref="SaveJson{T}"/>. Falls back to the .bak copy.</summary>
        public static bool TryLoadJson<T>(string fileName, out T data) where T : class
        {
            string path = Path.Combine(Application.persistentDataPath, fileName);
            foreach (var candidate in new[] { path, path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    data = JsonUtility.FromJson<T>(File.ReadAllText(candidate));
                    if (data != null) return true;
                }
                catch (Exception exception)
                {
                    Debug.LogError($"Failed to load '{candidate}': {exception}");
                }
            }

            data = null;
            return false;
        }

        private static bool TryReadSaveFile(string path, out PlayerProfileSaveData saveData)
        {
            saveData = null;

            if (!File.Exists(path))
                return false;

            try
            {
                string json = File.ReadAllText(path);
                saveData = JsonUtility.FromJson<PlayerProfileSaveData>(json);
                return saveData != null && saveData.Skills != null && saveData.Abilities != null;
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to load save file '{path}': {exception}");
                return false;
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception exception)
            {
                Debug.LogError($"Failed to delete save file '{path}': {exception}");
            }
        }
    }
}
