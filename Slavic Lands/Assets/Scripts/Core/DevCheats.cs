using UnityEngine;

namespace Core
{
    /// <summary>
    /// Switches of the cheat panel (F1, <see cref="UI.Runtime.CheatPanelUI"/>). Gameplay code only reads them.
    /// The panel exists only in the editor and in development builds, so in the released game they all stay off.
    /// They are never saved: every session starts with everything off.
    /// </summary>
    public static class DevCheats
    {
        public static bool GodMode;
        public static bool InfiniteStamina;
        public static bool InfiniteArrows;
        public static bool NoCooldowns;
        public static bool OneHitKill;
        public static bool FastMovement;
        public static bool BlockDungeonMobs;
        public static bool BlockAnimals;

        /// <summary>Damage of every player hit while <see cref="OneHitKill"/> is on.</summary>
        public const float OneHitDamage = 99999f;

        public const float FastMovementMultiplier = 2.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            GodMode = InfiniteStamina = InfiniteArrows = NoCooldowns = false;
            OneHitKill = FastMovement = BlockDungeonMobs = BlockAnimals = false;
        }
    }
}
