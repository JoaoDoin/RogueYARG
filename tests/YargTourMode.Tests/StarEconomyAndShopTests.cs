using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Tests
{
    public class StarEconomyAndShopTests
    {
        [Fact]
        public void StageBaseCashScalesBySet()
        {
            Assert.Equal(150, StarEconomyService.GetStageBaseCash(0));
            Assert.Equal(200, StarEconomyService.GetStageBaseCash(1));
            Assert.Equal(250, StarEconomyService.GetStageBaseCash(2));
            Assert.Equal(300, StarEconomyService.GetStageBaseCash(3));
            Assert.Equal(350, StarEconomyService.GetStageBaseCash(4));
        }

        [Fact]
        public void PerformanceCashUsesPpnSoftCapAndStarMagnet()
        {
            // 200 PPN, 4.0* => (200 / 10) * 4 = $80
            Assert.Equal(80, StarEconomyService.CalculatePerformanceCash(200000, 1000, 4.0f, hasStarMagnet: false));

            // With Star Magnet at 4.0* => virtual 5.0* => (200 / 10) * 5 = $100
            Assert.Equal(100, StarEconomyService.CalculatePerformanceCash(200000, 1000, 4.0f, hasStarMagnet: true));

            // Below 4.0*, Star Magnet does not trigger
            Assert.Equal(60, StarEconomyService.CalculatePerformanceCash(200000, 1000, 3.0f, hasStarMagnet: true));

            // Soft-cap above 500 PPN: 800 PPN => effective 500 + (300 * 0.5) = 650 => (650 / 10) * 6 = $390
            Assert.Equal(390, StarEconomyService.CalculatePerformanceCash(800000, 1000, 6.0f, hasStarMagnet: false));
        }

        [Fact]
        public void CalculateSongPayoutExposesStarMagnetEffectiveStars()
        {
            var withMagnet = StarEconomyService.CalculateSongPayout(
                setIndex: 0,
                score: 128488,
                notesHit: 259,
                totalNotes: 259,
                rawStars: 6.0f,
                isFullCombo: true,
                isBossSong: false,
                starPowerActivations: 0,
                currentCashBeforePayout: 0,
                ownedPassives: new[] { PedalIds.StarMagnet });
            Assert.Equal(7.0f, withMagnet.EffectiveStarsUsed);
            Assert.True(withMagnet.StarMagnetApplied);
            Assert.Equal(347, withMagnet.PerformanceCash);

            var withoutMagnet = StarEconomyService.CalculateSongPayout(
                setIndex: 0,
                score: 128488,
                notesHit: 259,
                totalNotes: 259,
                rawStars: 6.0f,
                isFullCombo: true,
                isBossSong: false,
                starPowerActivations: 0,
                currentCashBeforePayout: 0,
                ownedPassives: Array.Empty<string>());
            Assert.Equal(6.0f, withoutMagnet.EffectiveStarsUsed);
            Assert.False(withoutMagnet.StarMagnetApplied);
            Assert.Equal(298, withoutMagnet.PerformanceCash);

            var belowThreshold = StarEconomyService.CalculateSongPayout(
                setIndex: 0,
                score: 100000,
                notesHit: 250,
                totalNotes: 259,
                rawStars: 3.5f,
                isFullCombo: false,
                isBossSong: false,
                starPowerActivations: 0,
                currentCashBeforePayout: 0,
                ownedPassives: new[] { PedalIds.StarMagnet });
            Assert.Equal(3.5f, belowThreshold.EffectiveStarsUsed);
            Assert.False(belowThreshold.StarMagnetApplied);
        }

        [Fact]
        public void InterestRespectsBaseCapAndRecordLabelDeal()
        {
            Assert.Equal(0, StarEconomyService.CalculateInterest(99, hasRecordLabel: false));
            Assert.Equal(20, StarEconomyService.CalculateInterest(100, hasRecordLabel: false));
            Assert.Equal(100, StarEconomyService.CalculateInterest(500, hasRecordLabel: false));
            Assert.Equal(120, StarEconomyService.CalculateInterest(600, hasRecordLabel: false));
            Assert.Equal(120, StarEconomyService.CalculateInterest(2000, hasRecordLabel: false));

            Assert.Equal(200, StarEconomyService.CalculateInterest(1000, hasRecordLabel: true));
            Assert.Equal(240, StarEconomyService.CalculateInterest(1200, hasRecordLabel: true));
            Assert.Equal(240, StarEconomyService.CalculateInterest(3000, hasRecordLabel: true));
        }

        [Fact]
        public void CalculateSongPayoutIncludesMilestonesInterestAndEconPedals()
        {
            var payout = StarEconomyService.CalculateSongPayout(
                setIndex: 4,
                score: 800000,
                notesHit: 1000,
                totalNotes: 1000,
                rawStars: 6.0f,
                isFullCombo: true,
                isBossSong: true,
                starPowerActivations: 3,
                currentCashBeforePayout: 1200,
                ownedPassives: new[]
                {
                    PedalIds.MerchBooth,
                    PedalIds.VipBackstagePass,
                    PedalIds.CrowdsurfingTipJar,
                    PedalIds.RecordLabelDeal
                });

            Assert.Equal(6, payout.SongStars);
            Assert.Equal(350, payout.StageBaseCash);
            Assert.Equal(390, payout.PerformanceCash);
            Assert.Equal(75 + 100 + 250, payout.MilestoneCash);
            Assert.Equal(240, payout.InterestCash);
            // Merch: 1000/10 = $100, VIP FC: $250, Tip Jar: 3*65 = $195 => $545
            Assert.Equal(545, payout.PedalBonusCash);
            Assert.Equal(350 + 390 + 425 + 240 + 545, payout.TotalCash);
        }

        [Fact]
        public void MerchBoothCapsAt150AndVipGives150At95Percent()
        {
            int merchBonus = StarEconomyService.CalculatePedalBonusCash(
                notesHit: 2500,
                accuracyPercent: 90f,
                isFullCombo: false,
                starPowerActivations: 0,
                ownedPassives: new[] { PedalIds.MerchBooth });
            Assert.Equal(150, merchBonus);

            int vipAccBonus = StarEconomyService.CalculatePedalBonusCash(
                notesHit: 950,
                accuracyPercent: 95f,
                isFullCombo: false,
                starPowerActivations: 0,
                ownedPassives: new[] { PedalIds.VipBackstagePass });
            Assert.Equal(150, vipAccBonus);

            int vipLowAcc = StarEconomyService.CalculatePedalBonusCash(
                notesHit: 940,
                accuracyPercent: 94.9f,
                isFullCombo: false,
                starPowerActivations: 0,
                ownedPassives: new[] { PedalIds.VipBackstagePass });
            Assert.Equal(0, vipLowAcc);
        }

        [Fact]
        public void ShopGenerateOffersRespectsCountExcludesOwnedAndAppliesSingleSale()
        {
            var state = new TourRunState
            {
                CurrentSetIndex = 1,
                OwnedPassives = { PedalIds.GreenOverdrive, PedalIds.RedFuzz },
                OwnedConsumables = { PedalIds.ComboShield }
            };

            var offers = PedalShopService.GenerateOffers(state, new Random(42), 4);

            Assert.Equal(4, offers.Count);
            Assert.DoesNotContain(offers, o => o.PedalId == PedalIds.GreenOverdrive);
            Assert.DoesNotContain(offers, o => o.PedalId == PedalIds.RedFuzz);
            Assert.DoesNotContain(offers, o => o.PedalId == PedalIds.ComboShield);

            var saleOffers = offers.Where(o => o.IsOnSale).ToList();
            Assert.Single(saleOffers);
            Assert.True(saleOffers[0].CostCash < saleOffers[0].OriginalCostCash);
            Assert.Equal(StarEconomyService.ApplySaleDiscount(saleOffers[0].OriginalCostCash), saleOffers[0].CostCash);
        }

        [Fact]
        public void BuyOfferEnforcesSlotsAndSupportsReplacementWithCashRefund()
        {
            var state = new TourRunState
            {
                Cash = 1000,
                MaxPassiveSlots = 5,
                OwnedPassives =
                {
                    PedalIds.GreenOverdrive,
                    PedalIds.RedFuzz,
                    PedalIds.YellowWah,
                    PedalIds.BlueChorus,
                    PedalIds.OrangeDistortion
                },
                CurrentShopOffers = new List<ShopOfferEntry>
                {
                    new ShopOfferEntry
                    {
                        PedalId = PedalIds.BossSlayer,
                        OriginalCostCash = 950,
                        CostCash = 950,
                        Purchased = false
                    }
                }
            };

            // Full slots without replacement index fails
            var fullRes = PedalShopService.TryBuyOffer(state, 0);
            Assert.Equal(PurchaseResult.SlotsFull, fullRes);
            Assert.Equal(1000, state.Cash);

            // Replace slot 0 (GreenOverdrive buy=$300 -> sell=$150)
            var replaceRes = PedalShopService.TryBuyOffer(state, 0, replaceSlotIndex: 0);
            Assert.Equal(PurchaseResult.Success, replaceRes);
            Assert.Equal(PedalIds.BossSlayer, state.OwnedPassives[0]);
            Assert.Equal(1000 + 150 - 950, state.Cash);
            Assert.True(state.CurrentShopOffers[0].Purchased);
        }

        [Fact]
        public void RerollIncrementsCostRespectsRecordLabelDiscountAndRefreshesOffers()
        {
            var state = new TourRunState { Cash = 1000, ShopRerollCount = 0 };
            var rng = new Random(100);

            // Base $100
            Assert.True(PedalShopService.TryReroll(state, rng, baseRerollCost: 100, offerCount: 4));
            Assert.Equal(900, state.Cash);
            Assert.Equal(1, state.ShopRerollCount);
            Assert.Equal(4, state.CurrentShopOffers.Count);

            // Next reroll costs $175
            Assert.True(PedalShopService.TryReroll(state, rng, baseRerollCost: 100, offerCount: 4));
            Assert.Equal(725, state.Cash);
            Assert.Equal(2, state.ShopRerollCount);

            // With Record Label Deal: raw $250 -> 25% off = $187.50 -> rounded to nearest $5 = $190
            state.OwnedPassives.Add(PedalIds.RecordLabelDeal);
            Assert.Equal(190, StarEconomyService.GetRerollCost(100, 2, hasRecordLabel: true));
            Assert.True(PedalShopService.TryReroll(state, rng, baseRerollCost: 100, offerCount: 4));
            Assert.Equal(535, state.Cash);
            Assert.Equal(3, state.ShopRerollCount);
        }
    }
}