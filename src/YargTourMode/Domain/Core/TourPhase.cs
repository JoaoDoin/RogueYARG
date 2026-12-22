namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// High-level state machine phases for a Tour Mode session.
    /// </summary>
    public enum TourPhase
    {
        Idle = 0,
        RunSetup = 1,
        SongDraft = 2,
        InGameplay = 3,
        SongResult = 4,
        PedalShop = 5,
        RunVictory = 6,
        RunGameOver = 7,
        RunHistory = 8,
        Settings = 9
    }

    public enum TourInstrument
    {
        FiveFretGuitar = 0,
        FiveFretBass = 1,
        FiveFretRhythm = 2,
        FiveFretCoopGuitar = 3,
        Keys = 4
    }

    public enum TourDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
        Expert = 3
    }
}
