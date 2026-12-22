using System;
using System.Collections.Generic;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Domain.Core
{
    public sealed class SongCashPayout
    {
        public int SongStars { get; set; }
        public float EffectiveStarsUsed { get; set; }
        public bool StarMagnetApplied { get; set; }
        public int StageBaseCash { get; set; }
        public int PerformanceCash { get; set; }
        public int MilestoneCash { get; set; }
        public int InterestCash { get; set; }
        public int PedalBonusCash { get; set; }
        public int TotalCash => StageBaseCash + PerformanceCash + MilestoneCash + InterestCash + PedalBonusCash;
    }

    /// <summary>
    /// Computes cash ($) show payouts, tour interest, economic pedal bonuses, sale discounts, and shop pricing.
    /// </summary>
    public static class StarEconomyService
    {
        public const int CommonPassiveCost = 300;
        public const int RarePassiveCost = 550;
        public const int EpicPassiveCost = 950;

        public const int DefaultBaseRerollCost = 100;
        public const int RerollIncrement = 75;

        public const int GoldStarBonusCash = 75;
        public const int FullComboBonusCash = 100;
        public const int BossDefeatBonusCash = 250;

        public const int InterestPer100 = 20;
        public const int BaseInterestCap = 120;
        public const int RecordLabelInterestCap = 240;

        public const int MerchBoothCashPer10Notes = 1;
        public const int MerchBoothCap = 150;
        public const int VipPassAccuracyBonus = 150;
        public const int VipPassFcBonus = 250;
        public const int TipJarCashPerActivation = 65;

        public static int GetStageBaseCash(int setIndex)
        {
            return 150 + (Math.Max(0, setIndex) * 50);
        }

        public static (float effectiveStars, bool starMagnetApplied) ComputeEffectivePerformanceStars(
            float rawStars,
            bool hasStarMagnet)
        {
            float clamped = Math.Max(1f, Math.Min(6f, rawStars));
            bool applied = hasStarMagnet && rawStars >= 3.9999f;
            return (applied ? clamped + 1f : clamped, applied);
        }

        public static int CalculatePerformanceCash(int score, int totalNotes, float rawStars, bool hasStarMagnet)
        {
            if (score <= 0)
                return 0;

            double ppn = (double)score / Math.Max(1, totalNotes);
            double effectivePpn = ppn <= 500.0 ? ppn : 500.0 + ((ppn - 500.0) * 0.5);
            var (effectiveStars, _) = ComputeEffectivePerformanceStars(rawStars, hasStarMagnet);

            return Math.Max(0, (int)Math.Round((effectivePpn / 10.0) * effectiveStars, MidpointRounding.AwayFromZero));
        }

        public static int CalculateInterest(int currentCashBeforePayout, bool hasRecordLabel)
        {
            if (currentCashBeforePayout < 100)
                return 0;

            int cap = hasRecordLabel ? RecordLabelInterestCap : BaseInterestCap;
            return Math.Min(cap, (currentCashBeforePayout / 100) * InterestPer100);
        }

        public static int CalculatePedalBonusCash(
            int notesHit,
            float accuracyPercent,
            bool isFullCombo,
            int starPowerActivations,
            IReadOnlyCollection<string> ownedPassives)
        {
            if (ownedPassives == null || ownedPassives.Count == 0)
                return 0;

            bool hasMerch = false;
            bool hasVip = false;
            bool hasTipJar = false;

            foreach (var id in ownedPassives)
            {
                if (id == PedalIds.MerchBooth) hasMerch = true;
                else if (id == PedalIds.VipBackstagePass) hasVip = true;
                else if (id == PedalIds.CrowdsurfingTipJar) hasTipJar = true;
            }

            int bonus = 0;
            if (hasMerch)
                bonus += Math.Min(MerchBoothCap, (Math.Max(0, notesHit) / 10) * MerchBoothCashPer10Notes);

            if (hasVip)
            {
                if (isFullCombo)
                    bonus += VipPassFcBonus;
                else if (accuracyPercent >= 94.9999f)
                    bonus += VipPassAccuracyBonus;
            }

            if (hasTipJar)
                bonus += Math.Max(0, starPowerActivations) * TipJarCashPerActivation;

            return bonus;
        }

        public static SongCashPayout CalculateSongPayout(
            int setIndex,
            int score,
            int notesHit,
            int totalNotes,
            float rawStars,
            bool isFullCombo,
            bool isBossSong,
            int starPowerActivations,
            int currentCashBeforePayout,
            IReadOnlyCollection<string> ownedPassives)
        {
            bool hasStarMagnet = false;
            bool hasRecordLabel = false;
            if (ownedPassives != null)
            {
                foreach (var id in ownedPassives)
                {
                    if (id == PedalIds.StarMagnet) hasStarMagnet = true;
                    else if (id == PedalIds.RecordLabelDeal) hasRecordLabel = true;
                }
            }

            int songStars = Math.Clamp((int)Math.Floor(rawStars + 0.0001f), 1, 6);
            var (effectiveStars, starMagnetApplied) = ComputeEffectivePerformanceStars(rawStars, hasStarMagnet);
            int stageBase = GetStageBaseCash(setIndex);
            int performance = CalculatePerformanceCash(score, totalNotes, rawStars, hasStarMagnet);

            int milestones = 0;
            if (songStars >= 6) milestones += GoldStarBonusCash;
            if (isFullCombo) milestones += FullComboBonusCash;
            if (isBossSong) milestones += BossDefeatBonusCash;

            int interest = CalculateInterest(currentCashBeforePayout, hasRecordLabel);
            float accuracy = totalNotes > 0 ? (notesHit * 100f) / totalNotes : 100f;
            int pedalBonus = CalculatePedalBonusCash(notesHit, accuracy, isFullCombo, starPowerActivations, ownedPassives);

            return new SongCashPayout
            {
                SongStars = songStars,
                EffectiveStarsUsed = effectiveStars,
                StarMagnetApplied = starMagnetApplied,
                StageBaseCash = stageBase,
                PerformanceCash = performance,
                MilestoneCash = milestones,
                InterestCash = interest,
                PedalBonusCash = pedalBonus
            };
        }

        public static int GetPedalBuyCost(PedalDefinition pedal)
        {
            if (pedal == null) return 0;
            if (pedal.Kind == PedalKind.Consumable)
                return pedal.ShopCost;

            return pedal.Rarity switch
            {
                PedalRarity.Common => CommonPassiveCost,
                PedalRarity.Rare => RarePassiveCost,
                PedalRarity.Epic => EpicPassiveCost,
                _ => CommonPassiveCost
            };
        }

        public static int GetPedalSellValue(PedalDefinition pedal)
        {
            int buy = GetPedalBuyCost(pedal);
            return Math.Max(25, buy / 2);
        }

        public static int ApplySaleDiscount(int originalCost)
        {
            if (originalCost <= 0)
                return 0;

            return Math.Max(5, (int)Math.Round((originalCost * 0.75) / 5.0, MidpointRounding.AwayFromZero) * 5);
        }

        public static int GetRerollCost(int baseCost, int rerollCount, bool hasRecordLabel = false)
        {
            int raw = Math.Max(25, baseCost + (Math.Max(0, rerollCount) * RerollIncrement));
            if (!hasRecordLabel)
                return raw;

            return Math.Max(25, (int)Math.Round((raw * 0.75) / 5.0, MidpointRounding.AwayFromZero) * 5);
        }
    }
}