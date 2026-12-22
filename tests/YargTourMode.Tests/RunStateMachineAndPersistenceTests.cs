using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Tests
{
    public class RunStateMachineAndPersistenceTests
    {
        private static List<SongCandidate> BuildLargeLibrary()
        {
            var list = new List<SongCandidate>();
            for (int tier = 0; tier <= 7; tier++)
            {
                for (int i = 0; i < 6; i++)
                {
                    list.Add(new SongCandidate
                    {
                        HashBase64 = $"song_t{tier}_{i}",
                        Name = $"Track {tier}-{i}",
                        Artist = "Band",
                        LengthSeconds = 200,
                        Intensity = tier
                    });
                }
            }
            return list;
        }

        [Fact]
        public void Full4x3RunReachesVictoryWithoutRepeatingSongs()
        {
            var pool = BuildLargeLibrary();
            var rng = new Random(55);
            var run = TourRunStateMachine.CreateNewRun(
                "p1", "Tester", TourInstrument.FiveFretGuitar, TourDifficulty.Expert,
                totalSets: 4, songsPerSet: 3, pool, seed: 55);

            for (int songNum = 0; songNum < 12; songNum++)
            {
                Assert.Equal(TourPhase.SongDraft, run.Phase);
                Assert.Equal(3, run.CurrentDraft.Count);

                var pedalCtx = new PedalRuntimeContext();
                pedalCtx.BeginSong(run);

                var boss = run.IsBossSong ? BossRegistry.GetById(run.CurrentBossId) : null;
                var bossTracker = new BossRuntimeTracker();
                bossTracker.BeginSong(boss, run.CurrentSetIndex, false);

                var pick = run.CurrentDraft[0];
                var res = TourRunStateMachine.ProcessSongOutcome(
                    run, pedalCtx, bossTracker,
                    pick.HashBase64, pick.Name, pick.Artist,
                    score: 250000, rawStars: 5.2f, notesHit: 495, totalNotes: 500, maxCombo: 220,
                    isFullCombo: false, failedRockMeter: false, starPowerActivations: 2);

                Assert.True(res.TotalCashEarned > 0);

                if (songNum < 11)
                {
                    Assert.Equal(TourPhase.SongResult, run.Phase);
                    TourRunStateMachine.AdvanceAfterSongResult(run, pool, rng, openShop: true);
                    Assert.Equal(TourPhase.PedalShop, run.Phase);
                    run.Phase = TourPhase.SongDraft;
                }
                else
                {
                    Assert.Equal(TourPhase.RunVictory, run.Phase);
                    Assert.True(res.BossGoalPassed);
                }
            }

            Assert.Equal(12, run.SongsCleared);
            Assert.Equal(12, run.PlayedSongHashes.Count);
            Assert.True(run.Cash > 0);
            Assert.Equal(run.Cash, run.TotalCashEarned);
        }

        [Fact]
        public void PermadeathTriggersWhenRockMeterFailsWithoutEncore()
        {
            var pool = BuildLargeLibrary();
            var run = TourRunStateMachine.CreateNewRun(
                "p1", "Tester", TourInstrument.FiveFretGuitar, TourDifficulty.Hard, 4, 3, pool, seed: 1);

            var pedalCtx = new PedalRuntimeContext();
            pedalCtx.BeginSong(run);
            var bossTracker = new BossRuntimeTracker();

            var res = TourRunStateMachine.ProcessSongOutcome(
                run, pedalCtx, bossTracker,
                run.CurrentDraft[0].HashBase64, "Hard Song", "Artist",
                score: 12000, rawStars: 1.0f, notesHit: 30, totalNotes: 100, maxCombo: 10,
                isFullCombo: false, failedRockMeter: true);

            Assert.False(res.UsedSecondChance);
            Assert.Equal(TourPhase.RunGameOver, run.Phase);
            Assert.Equal("gameover_rock_meter", run.GameOverReasonKey);
        }

        [Fact]
        public void EncoreSavesRunOnBossGoalFailureAndKeepsSameSongSlot()
        {
            var pool = BuildLargeLibrary();
            var rng = new Random(2);
            var run = TourRunStateMachine.CreateNewRun(
                "p1", "Tester", TourInstrument.FiveFretGuitar, TourDifficulty.Hard, 4, 3, pool, seed: 2);

            run.CurrentSongIndex = 2; // Boss
            run.CurrentBossId = BossIds.TurboEncore;
            run.OwnedConsumables.Add(PedalIds.SecondChanceEncore);

            var pedalCtx = new PedalRuntimeContext();
            pedalCtx.BeginSong(run);
            var bossTracker = new BossRuntimeTracker();
            bossTracker.BeginSong(BossRegistry.GetById(BossIds.TurboEncore), 0, false);

            // Goal is 3.5 stars, player got 3.0 stars
            var res = TourRunStateMachine.ProcessSongOutcome(
                run, pedalCtx, bossTracker,
                run.CurrentDraft[0].HashBase64, "Boss Song", "Artist",
                score: 90000, rawStars: 3.0f, notesHit: 80, totalNotes: 100, maxCombo: 40,
                isFullCombo: false, failedRockMeter: false);

            Assert.True(res.UsedSecondChance);
            Assert.Equal(TourPhase.SongResult, run.Phase);
            Assert.DoesNotContain(PedalIds.SecondChanceEncore, run.OwnedConsumables);

            TourRunStateMachine.AdvanceAfterSongResult(run, pool, rng, openShop: true);
            Assert.Equal(TourPhase.SongDraft, run.Phase);
            Assert.Equal(0, run.CurrentSetIndex);
            Assert.Equal(2, run.CurrentSongIndex);
        }

        [Fact]
        public void DevModePreventsGameOverOnRockMeterAndBossGoalFailure()
        {
            var pool = BuildLargeLibrary();
            var rng = new Random(3);
            var run = TourRunStateMachine.CreateNewRun(
                "p1", "Tester", TourInstrument.FiveFretGuitar, TourDifficulty.Hard, 4, 3, pool, seed: 3);

            run.CurrentSongIndex = 2; // Boss
            run.CurrentBossId = BossIds.TurboEncore;

            var pedalCtx = new PedalRuntimeContext();
            pedalCtx.BeginSong(run);
            var bossTracker = new BossRuntimeTracker();
            bossTracker.BeginSong(BossRegistry.GetById(BossIds.TurboEncore), 0, false);

            // Fail Rock Meter in Dev Mode
            var resRock = TourRunStateMachine.ProcessSongOutcome(
                run, pedalCtx, bossTracker,
                run.CurrentDraft[0].HashBase64, "Boss Song", "Artist",
                score: 5000, rawStars: 0.5f, notesHit: 10, totalNotes: 100, maxCombo: 5,
                isFullCombo: false, failedRockMeter: true, devNoDefeat: true);

            Assert.True(resRock.SavedByDevMode);
            Assert.Equal(TourPhase.SongResult, run.Phase);

            TourRunStateMachine.AdvanceAfterSongResult(run, pool, rng, openShop: true);
            Assert.Equal(TourPhase.SongDraft, run.Phase);
            Assert.Equal(0, run.CurrentSetIndex);
            Assert.Equal(2, run.CurrentSongIndex);

            // Fail Boss goal (without failing Rock Meter) in Dev Mode
            var resGoal = TourRunStateMachine.ProcessSongOutcome(
                run, pedalCtx, bossTracker,
                run.CurrentDraft[0].HashBase64, "Boss Song", "Artist",
                score: 50000, rawStars: 2.0f, notesHit: 75, totalNotes: 100, maxCombo: 25,
                isFullCombo: false, failedRockMeter: false, devNoDefeat: true);

            Assert.True(resGoal.SavedByDevMode);
            Assert.Equal(TourPhase.SongResult, run.Phase);
        }

        [Fact]
        public void RunPersistenceRoundTripsActiveRunAndHistory()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "YargTourModeTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var persistence = new RunPersistence(tempDir);
                var pool = BuildLargeLibrary();
                var run = TourRunStateMachine.CreateNewRun(
                    "p1", "Joao", TourInstrument.FiveFretGuitar, TourDifficulty.Expert, 4, 3, pool, seed: 77);
                run.Cash = 1450;
                run.TotalCashEarned = 2300;
                run.OwnedPassives.Add(PedalIds.GreenOverdrive);

                persistence.SaveActiveRun(run);
                Assert.True(persistence.HasActiveRun());

                var loaded = persistence.LoadActiveRun();
                Assert.NotNull(loaded);
                Assert.Equal(run.RunId, loaded.RunId);
                Assert.Equal(1450, loaded.Cash);
                Assert.Equal(2300, loaded.TotalCashEarned);
                Assert.Contains(PedalIds.GreenOverdrive, loaded.OwnedPassives);

                persistence.RecordCompletedRun(loaded, victory: true);
                Assert.False(persistence.HasActiveRun());

                var history = persistence.LoadHistory();
                Assert.Single(history);
                Assert.True(history[0].Victory);
                Assert.Equal("Joao", history[0].ProfileName);
                Assert.Equal(2300, history[0].TotalCashEarned);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);
            }
        }
    }
}
