using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Lightweight global flag used by gameplay input (attacks, abilities) to ignore clicks while an
    /// overlay such as the radial wheel is open. Each overlay registers itself with a key.
    /// </summary>
    public static class UIInputBlocker
    {
        private static readonly HashSet<object> Blockers = new HashSet<object>();

        public static bool IsBlocked => Blockers.Count > 0;

        public static void SetBlocked(object owner, bool blocked)
        {
            if (owner == null) return;
            if (blocked) Blockers.Add(owner);
            else Blockers.Remove(owner);
        }

        public static void Clear() => Blockers.Clear();
    }
}
