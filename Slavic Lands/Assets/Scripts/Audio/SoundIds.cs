namespace GameAudio
{
    /// <summary>One-shot sound effects. Values are stored in SoundLibrarySO - only append.</summary>
    public enum SoundId
    {
        Chop = 0,
        Mine = 1,
        TreeFall = 2,
        RockBreak = 3,
        Swing = 4,
        HitFlesh = 5,
        Immune = 6,
        Block = 7,
        GuardBreak = 8,
        BowDraw = 9,
        BowRelease = 10,
        PlayerHurt = 11,
        PlayerDeath = 12,
        Pickup = 13,
        LevelUp = 14,
        Eat = 15,
        MobShot = 16,
        Slam = 17,
        Thunder = 18,
        EnemyDeath = 19
    }

    /// <summary>Music contexts (Phase 6). The AudioManager picks one from where the player is.</summary>
    public enum MusicTrack
    {
        None = 0,
        Village = 1,
        Forest = 2,
        Dungeon = 3,
        Boss = 4
    }

    /// <summary>Looping ambience layers mixed under the music.</summary>
    public enum AmbienceId
    {
        Wind = 0,
        Night = 1,
        Rain = 2,
        Cave = 3,
        Birds = 4
    }
}
