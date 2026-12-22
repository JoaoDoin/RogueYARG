using System;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Lightweight song metadata projection used by the draft service so it can be unit-tested without YARG assemblies.
    /// </summary>
    public sealed class SongCandidate
    {
        public string HashBase64 { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public double LengthSeconds { get; set; }
        public int Intensity { get; set; } = -1;
        public bool IsAvailable { get; set; } = true;
    }

    /// <summary>
    /// Results captured at the end (or failure) of a Tour Mode song.
    /// </summary>
    public sealed class SongPerformanceResult
    {
        public string SongHashBase64 { get; set; } = string.Empty;
        public string SongName { get; set; } = string.Empty;
        public string ArtistName { get; set; } = string.Empty;
        public int Score { get; set; }
        public float RawStars { get; set; }
        public int NotesHit { get; set; }
        public int TotalNotes { get; set; }
        public int MaxCombo { get; set; }
        public bool IsFullCombo { get; set; }
        public bool FailedRockMeter { get; set; }
        public bool WasBossSong { get; set; }
        public string BossId { get; set; }
        public bool BossGoalPassed { get; set; } = true;
        public bool UsedSecondChance { get; set; }
        public bool SavedByDevMode { get; set; }
        public int StarPowerActivations { get; set; }
        public int BaseStarsEarned { get; set; }
        public float EffectiveStarsUsed { get; set; }
        public bool StarMagnetApplied { get; set; }
        public int StageBaseCashEarned { get; set; }
        public int PerformanceCashEarned { get; set; }
        public int MilestoneCashEarned { get; set; }
        public int InterestCashEarned { get; set; }
        public int PedalBonusCashEarned { get; set; }
        public int TotalCashEarned =>
            StageBaseCashEarned +
            PerformanceCashEarned +
            MilestoneCashEarned +
            InterestCashEarned +
            PedalBonusCashEarned;
        public float AccuracyPercent => TotalNotes > 0 ? (NotesHit * 100f) / TotalNotes : 100f;
    }

    public sealed class ShopOfferEntry
    {
        public string PedalId { get; set; } = string.Empty;
        public int CostCash { get; set; }
        public int OriginalCostCash { get; set; }
        public bool IsOnSale { get; set; }
        public bool Purchased { get; set; }
    }
}
