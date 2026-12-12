using System;
using System.Collections.Generic;
using UI.Runtime;
using UnityEngine;

namespace Gameplay.Dungeon
{
    /// <summary>
    /// Enum representing dungeon levels available in the game.
    /// Used for indexing levels and referencing them in UI or logic. Append new levels (Phase 4: up to 12).
    /// </summary>
    public enum DungeonLevels
    {
        Level1 = 0,
        Level2 = 1,
        Level3 = 2,
        Level4 = 3,
        Level5 = 4,
        Level6 = 5,
        Level7 = 6,
        Level8 = 7,
        Level9 = 8,
        Level10 = 9,
        Level11 = 10,
        Level12 = 11
    }

    /// <summary>
    /// Manages the dungeon loop (Phase 2):
    ///  - <see cref="Levels"/>[0] is the surface entrance, [1..N] are the start points of dungeon levels 1..N.
    ///  - Hand-made geometry, but resources and mobs are re-generated every time the player travels into a level.
    ///  - Reaching a level's exit (<see cref="DungeonLevelExit"/>) permanently unlocks the next level.
    ///  - E at any entrance / exit opens the travel menu: surface or any unlocked level.
    /// Progress is stored in the player save (DungeonUnlockedLevel).
    /// </summary>
    public class DungeonManager : MonoBehaviour
    {
        public const int SurfaceIndex = 0;

        // [0] = surface entrance, [1..] = dungeon level start points
        [field: SerializeField] public List<DungeonEntranceController> Levels = new List<DungeonEntranceController>();

        private DungeonResourcesController _dungeonResourcesController; // Handles spawning/updating dungeon resources
        private DungeonMobController _dungeonMobController;             // Handles spawning/updating dungeon mobs

        /// <summary>Deepest unlocked level (1-based). Level 1 is always open.</summary>
        public int UnlockedLevel { get; private set; } = 1;

        /// <summary>Level the player is currently in (0 = surface).</summary>
        public int CurrentLevel { get; private set; }

        public int LevelCount => Mathf.Max(0, Levels.Count - 1);

        public event Action<int> OnLevelUnlocked;

        // Singleton reference
        public static DungeonManager Instance { get; private set; }

        private void Awake()
        {
            // Ensure singleton instance
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);

            // Initialize dungeon systems (every level gets content once; travel re-generates it)
            _dungeonResourcesController = GetComponent<DungeonResourcesController>();
            _dungeonResourcesController.UpdateDungeonResources();

            _dungeonMobController = GetComponent<DungeonMobController>();
            _dungeonMobController.UpdateDungeonMobs();
        }

        // --- PROGRESS ---

        public void LoadProgress(int unlockedLevel)
        {
            UnlockedLevel = Mathf.Clamp(unlockedLevel, 1, Mathf.Max(1, LevelCount));
        }

        /// <summary>Save load (Phase 8): the player was saved inside this level (0 = surface).</summary>
        public void RestoreCurrentLevel(int levelNumber)
        {
            CurrentLevel = Mathf.Clamp(levelNumber, 0, LevelCount);
        }

        public bool IsUnlocked(int levelNumber) => levelNumber == SurfaceIndex || levelNumber <= UnlockedLevel;

        /// <summary>Called by a level exit. Unlocks the next level permanently.</summary>
        public void CompleteLevel(int levelNumber)
        {
            int next = levelNumber + 1;
            if (next > LevelCount)
            {
                ScreenMessageUI.Show($"Nivo {levelNumber} pređen! Dublje se još ne može (E za povratak).", 2.5f);
                return;
            }

            if (next <= UnlockedLevel) return;

            UnlockedLevel = next;
            ScreenMessageUI.Show($"Nivo {next} je otključan!\nE - putovanje", 2.5f);
            OnLevelUnlocked?.Invoke(next);
            Player.PlayerController.Instance?.SavePlayer();
        }

        // --- TRAVEL ---

        /// <summary>
        /// Gets the world position of the specified entry (0 = surface, 1..N = level start).
        /// </summary>
        public Vector2 GetLevelPoint(int level)
        {
            return Levels[level].gameObject.transform.position;
        }

        /// <summary>
        /// Returns the entrance controller for the specified level.
        /// </summary>
        public DungeonEntranceController GetLevel(int level)
        {
            return Levels[level];
        }

        /// <summary>
        /// Moves the player to the surface (0) or to the start of an unlocked level (1..N).
        /// Entering a level re-generates its resources and mobs.
        /// </summary>
        public bool TravelTo(int levelNumber, GameObject player)
        {
            if (player == null || levelNumber < 0 || levelNumber >= Levels.Count) return false;

            if (!IsUnlocked(levelNumber))
            {
                ScreenMessageUI.Show($"Nivo {levelNumber} je zaključan - stigni do izlaza nivoa {levelNumber - 1}", 2f);
                return false;
            }

            if (levelNumber != SurfaceIndex)
            {
                var level = (DungeonLevels)(levelNumber - 1);
                _dungeonResourcesController.UpdateDungeonResources(level);
                _dungeonMobController.UpdateDungeonMobs(level);
            }

            Vector2 point = GetLevelPoint(levelNumber);
            player.transform.position = new Vector3(point.x, point.y, player.transform.position.z);
            if (player.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;

            CurrentLevel = levelNumber;
            ScreenMessageUI.Show(levelNumber == SurfaceIndex ? "Površina" : $"Tamnica - nivo {levelNumber}", 1.5f);
            return true;
        }

        /// <summary>
        /// Kept for compatibility with older callers.
        /// </summary>
        public void EnterDungeon(DungeonEntranceController level)
        {
        }

        public static string GetLevelLabel(int levelNumber) => levelNumber switch
        {
            SurfaceIndex => "Površina",
            1 => "Nivo 1 - Kamen i Ugalj",
            2 => "Nivo 2 - Gvožđe",
            3 => "Nivo 3 - Zlato",
            4 => "Nivo 4 - Nežit",
            5 => "Nivo 5 - Talason",
            6 => "Nivo 6 - Patuljak (bos)",
            7 => "Nivo 7 - Psoglav",
            8 => "Nivo 8 - Kristali",
            9 => "Nivo 9 - Todorac",
            10 => "Nivo 10 - Leši",
            11 => "Nivo 11 - Ala",
            12 => "Nivo 12 - Zmaj (bos)",
            _ => $"Nivo {levelNumber}"
        };
    }
}
