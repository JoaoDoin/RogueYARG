using System;
using System.Collections.Generic;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Complete serializable state of an active Tour Mode run.
    /// </summary>
    public sealed class TourRunState
    {
        public string RunId { get; set; } = Guid.NewGuid().ToString("N");
        public int Seed { get; set; }
        public long CreatedUtcTicks { get; set; } = DateTime.UtcNow.Ticks;
        public string ProfileId { get; set; } = string.Empty;
        public string ProfileName { get; set; } = string.Empty;

        public TourInstrument Instrument { get; set; } = TourInstrument.FiveFretGuitar;
        public TourDifficulty Difficulty { get; set; } = TourDifficulty.Hard;

        public int TotalSets { get; set; } = 4;
        public int SongsPerSet { get; set; } = 3;
        public int MaxPassiveSlots { get; set; } = 5;
        public int MaxConsumableSlots { get; set; } = 2;

        public int CurrentSetIndex { get; set; } = 0;   // 0-based
        public int CurrentSongIndex { get; set; } = 0;  // 0-based within set
        public TourPhase Phase { get; set; } = TourPhase.SongDraft;

        public int Cash { get; set; } = 0;
        public int TotalCashEarned { get; set; } = 0;
        public int TotalStarsEarned { get; set; } = 0;
        public int TotalScore { get; set; } = 0;
        public int SongsCleared { get; set; } = 0;
        public int FullCombosCount { get; set; } = 0;

        public List<string> OwnedPassives { get; set; } = new List<string>();
        public List<string> OwnedConsumables { get; set; } = new List<string>();
        public List<string> ArmedConsumables { get; set; } = new List<string>();
        public List<string> PlayedSongHashes { get; set; } = new List<string>();

        public List<SongCandidate> CurrentDraft { get; set; } = new List<SongCandidate>();
        public string SelectedSongHash { get; set; } = string.Empty;
        public string CurrentBossId { get; set; } = string.Empty;
        public List<string> UsedBossIds { get; set; } = new List<string>();

        public List<ShopOfferEntry> CurrentShopOffers { get; set; } = new List<ShopOfferEntry>();
        public int ShopRerollCount { get; set; } = 0;

        public SongPerformanceResult LastResult { get; set; }
        public string GameOverReasonKey { get; set; } = string.Empty;

        public bool IsBossSong => CurrentSongIndex >= SongsPerSet - 1;
        public int GlobalSongNumber => (CurrentSetIndex * SongsPerSet) + CurrentSongIndex + 1;
        public int TotalSongsInRun => TotalSets * SongsPerSet;
    }

    public sealed class RunHistoryEntry
    {
        public string RunId { get; set; } = string.Empty;
        public long FinishedUtcTicks { get; set; }
        public bool Victory { get; set; }
        public string ProfileName { get; set; } = string.Empty;
        public TourInstrument Instrument { get; set; }
        public TourDifficulty Difficulty { get; set; }
        public int ReachedSet { get; set; }
        public int ReachedSongInSet { get; set; }
        public int TotalSets { get; set; }
        public int SongsPerSet { get; set; }
        public int SongsCleared { get; set; }
        public int TotalScore { get; set; }
        public int TotalCashEarned { get; set; }
        public int TotalStarsEarned { get; set; }
        public List<string> FinalPassives { get; set; } = new List<string>();
        public string EndReasonKey { get; set; } = string.Empty;
    }
}
