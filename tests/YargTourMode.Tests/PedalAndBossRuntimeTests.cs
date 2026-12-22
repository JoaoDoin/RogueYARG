using System;
using Xunit;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Tests
{
    public class PedalAndBossRuntimeTests
    {
        [Fact]
        public void CatalogHasExpectedV1Counts()
        {
            int passives = 0, consumables = 0;
            foreach (var p in PedalRegistry.All)
            {
                if (p.Kind == PedalKind.Passive) passives++;
                else consumables++;
            }

            Assert.Equal(22, passives);
            Assert.Equal(5, consumables);
            Assert.Equal(8, BossRegistry.All.Count);
        }

        [Fact]
        public void NoteColorAndChordAndHopoBonusesStackCorrectly()
        {
            var state = new TourRunState
            {
                OwnedPassives =
                {
                    PedalIds.GreenOverdrive,
                    PedalIds.OrangeDistortion,
                    PedalIds.HopoShredder,
                    PedalIds.ChordHarmonizer
                }
            };

            var ctx = new PedalRuntimeContext();
            ctx.BeginSong(state);

            // Green + Orange chord that is also HOPO: 25 + 35 + 40 + 50 = 150
            int mask = (1 << 0) | (1 << 4);
            int bonus = ctx.ComputeNoteBonusPoints(mask, isHopoOrTap: true, isChord: true);
            Assert.Equal(150, bonus);
        }

        [Fact]
        public void ComboShieldAbsorbsUpTo5BreaksAndConsumesItem()
        {
            var state = new TourRunState
            {
                OwnedConsumables = { PedalIds.ComboShield }
            };
            var ctx = new PedalRuntimeContext();
            ctx.BeginSong(state);

            for (int i = 0; i < 5; i++)
                Assert.True(ctx.TryAbsorbComboBreak());

            Assert.False(ctx.TryAbsorbComboBreak());
            ctx.CommitConsumedItems(state);
            Assert.DoesNotContain(PedalIds.ComboShield, state.OwnedConsumables);
        }

        [Fact]
        public void NoiseGateAndOverchargeBatteryWorkWhenArmedOnBossSong()
        {
            var state = new TourRunState
            {
                TotalSets = 4,
                SongsPerSet = 3,
                CurrentSetIndex = 1,
                CurrentSongIndex = 2, // Boss song
                CurrentBossId = BossIds.HostileCrowd,
                OwnedConsumables = { PedalIds.NoiseGate, PedalIds.OverchargeBattery },
                ArmedConsumables = { PedalIds.NoiseGate, PedalIds.OverchargeBattery }
            };

            var ctx = new PedalRuntimeContext();
            ctx.BeginSong(state);

            var boss = BossRegistry.GetById(BossIds.HostileCrowd);
            var bossTracker = new BossRuntimeTracker();
            bossTracker.BeginSong(boss, state.CurrentSetIndex, ctx.BossModifierNeutralized);

            Assert.True(ctx.BossModifierNeutralized);
            Assert.True(ctx.StartWithFullStarPower);
            Assert.Equal(1.0f, bossTracker.GetRockMeterDamageMultiplier());

            ctx.CommitConsumedItems(state);
            Assert.Empty(state.OwnedConsumables);
            Assert.Empty(state.ArmedConsumables);
        }

        [Fact]
        public void AccelerandoStepsUpSpeedAndEvaluatesGoals()
        {
            var boss = BossRegistry.GetById(BossIds.Accelerando);
            var tracker = new BossRuntimeTracker();
            tracker.BeginSong(boss, setIndex: 2, modifierNeutralized: false);

            Assert.Equal(1.0f, tracker.CurrentDynamicSpeed);
            Assert.True(tracker.TryComputeDynamicSpeed(90.0, 180.0, out float midSpeed));
            Assert.InRange(midSpeed, 1.08f, 1.12f);

            Assert.True(tracker.TryComputeDynamicSpeed(180.0, 180.0, out float endSpeed));
            Assert.Equal(1.18f, endSpeed);

            Assert.False(tracker.EvaluateGoal(stars: 4f, maxCombo: 100, accuracyPercent: 84.9f));
            Assert.True(tracker.EvaluateGoal(stars: 4f, maxCombo: 100, accuracyPercent: 85.0f));
        }

        [Fact]
        public void PickBossForFinalSetAlwaysReturnsHeadlinerFinale()
        {
            var boss = BossRegistry.PickBossForSet(setIndex: 3, totalSets: 4, usedBossIds: Array.Empty<string>(), new Random(1));
            Assert.NotNull(boss);
            Assert.Equal(BossIds.HeadlinerFinale, boss.Id);
        }

        [Fact]
        public void StreakAcceleratorMapsComboRingToSevenNoteCycle()
        {
            var normalCtx = new PedalRuntimeContext();
            normalCtx.BeginSong(new TourRunState());
            Assert.Equal(0, normalCtx.MapComboForVisualMeter(0));
            Assert.Equal(1, normalCtx.MapComboForVisualMeter(1));
            Assert.Equal(7, normalCtx.MapComboForVisualMeter(7));
            Assert.Equal(10, normalCtx.MapComboForVisualMeter(10));
            Assert.Equal(14, normalCtx.MapComboForVisualMeter(14));

            var accelState = new TourRunState
            {
                OwnedPassives = { PedalIds.StreakAccelerator }
            };
            var accelCtx = new PedalRuntimeContext();
            accelCtx.BeginSong(accelState);

            Assert.Equal(0, accelCtx.MapComboForVisualMeter(0));
            Assert.Equal(1, accelCtx.MapComboForVisualMeter(1));
            Assert.Equal(3, accelCtx.MapComboForVisualMeter(2));
            Assert.Equal(4, accelCtx.MapComboForVisualMeter(3));
            Assert.Equal(6, accelCtx.MapComboForVisualMeter(4));
            Assert.Equal(7, accelCtx.MapComboForVisualMeter(5));
            Assert.Equal(9, accelCtx.MapComboForVisualMeter(6));
            Assert.Equal(10, accelCtx.MapComboForVisualMeter(7));
            Assert.Equal(1, accelCtx.MapComboForVisualMeter(8));
            Assert.Equal(9, accelCtx.MapComboForVisualMeter(13));
            Assert.Equal(10, accelCtx.MapComboForVisualMeter(14));
            Assert.Equal(10, accelCtx.MapComboForVisualMeter(21));
        }

        [Fact]
        public void SelloutHeadlinerScalesScoreMultiplierWithWalletCashAndCapsAt40Percent()
        {
            var state = new TourRunState
            {
                Cash = 550,
                OwnedPassives = { PedalIds.SelloutHeadliner }
            };

            var ctx = new PedalRuntimeContext();
            ctx.BeginSong(state);
            // $550 -> 5 * 2% = +10%
            Assert.Equal(0.10f, ctx.GetSelloutHeadlinerScoreBonus(), precision: 4);
            Assert.Equal(1.10f, ctx.GetScoreMultiplier(), precision: 4);

            state.Cash = 5000;
            ctx.BeginSong(state);
            // Capped at +40% ($2,000)
            Assert.Equal(0.40f, ctx.GetSelloutHeadlinerScoreBonus(), precision: 4);
            Assert.Equal(1.40f, ctx.GetScoreMultiplier(), precision: 4);

            // Stacks multiplicatively with Glass Cannon (1.40 * 1.40 = 1.96)
            state.OwnedPassives.Add(PedalIds.GlassCannon);
            ctx.BeginSong(state);
            Assert.Equal(1.96f, ctx.GetScoreMultiplier(), precision: 4);
        }
    }
}
