using System.Collections.Generic;
using UI.Runtime;
using UnityEngine;

namespace Entities
{
    /// <summary>
    /// Marks a dungeon boss (Patuljak on level 6, Zmaj on level 12). While a boss of a level is alive,
    /// that level's exit stays closed. Shows a boss health bar while the boss is fighting the player.
    /// </summary>
    [RequireComponent(typeof(EntityBase))]
    public class DungeonBoss : MonoBehaviour
    {
        [SerializeField] private string _displayName = "Bos";
        [Tooltip("1-based dungeon level this boss guards.")]
        [SerializeField, Min(1)] private int _levelNumber = 6;

        private static readonly List<DungeonBoss> Alive = new List<DungeonBoss>();

        private EntityBase _entity;
        private DungeonMobAI _ai;

        public string DisplayName { get => _displayName; set => _displayName = value; }
        public int LevelNumber { get => _levelNumber; set => _levelNumber = value; }
        public EntityBase Entity => _entity;
        public bool IsFighting => _ai != null && _ai.HasTarget && !_entity.IsDead;

        public static IReadOnlyList<DungeonBoss> AliveBosses => Alive;

        public static bool IsAliveOn(int levelNumber)
        {
            foreach (var boss in Alive)
                if (boss != null && boss._levelNumber == levelNumber && !boss._entity.IsDead) return true;
            return false;
        }

        private void Awake()
        {
            _entity = GetComponent<EntityBase>();
            _ai = GetComponent<DungeonMobAI>();
        }

        private void OnEnable()
        {
            Alive.Add(this);
            if (_entity != null) _entity.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            Alive.Remove(this);
            if (_entity != null) _entity.OnDeath -= HandleDeath;
        }

        private void Start() => BossHealthUI.EnsureExists();

        private void HandleDeath()
        {
            Alive.Remove(this);
            ScreenMessageUI.Show($"{_displayName} je pobeđen!\nIzlaz nivoa {_levelNumber} je otvoren.", 3f);
        }
    }
}
