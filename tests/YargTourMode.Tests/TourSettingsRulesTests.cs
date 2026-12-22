using System;
using System.Collections.Generic;
using Xunit;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Core;

namespace YargTourMode.Tests
{
    public class TourSettingsRulesTests
    {
        [Fact]
        public void DefaultSongCountIsFifteenAcrossFiveSets()
        {
            Assert.Equal(15, TourSettingsRules.DefaultSongCount);
            Assert.Equal(3, TourSettingsRules.StandardSongsPerSet);
            Assert.Equal(5, TourSettingsRules.ToSetsCount(TourSettingsRules.DefaultSongCount));
            Assert.Equal(new[] { 12, 15, 18, 21 }, TourSettingsRules.AllowedSongCounts);
        }

        [Theory]
        [InlineData(12, true)]
        [InlineData(15, true)]
        [InlineData(18, true)]
        [InlineData(21, true)]
        [InlineData(9, false)]
        [InlineData(24, false)]
        [InlineData(16, false)]
        public void OnlyConfiguredOptionsAreAllowed(int value, bool expected)
        {
            Assert.Equal(expected, TourSettingsRules.IsAllowedSongCount(value));
        }

        [Theory]
        [InlineData(12, 11, false)]
        [InlineData(12, 12, true)]
        [InlineData(15, 14, false)]
        [InlineData(15, 15, true)]
        [InlineData(18, 17, false)]
        [InlineData(18, 20, true)]
        [InlineData(21, 20, false)]
        [InlineData(21, 21, true)]
        [InlineData(16, 100, false)]
        public void OptionSelectabilityRespectsInstalledSongCount(int option, int installed, bool expected)
        {
            Assert.Equal(expected, TourSettingsRules.IsOptionSelectable(option, installed));
        }

        [Theory]
        [InlineData(15, 50, 15)]
        [InlineData(21, 50, 21)]
        [InlineData(15, 14, 12)]
        [InlineData(21, 19, 18)]
        [InlineData(18, 12, 12)]
        [InlineData(12, 11, 0)]
        [InlineData(99, 30, 15)]
        [InlineData(99, 13, 12)]
        public void EffectiveSongCountClampsToInstalledLibrary(int configured, int installed, int expected)
        {
            Assert.Equal(expected, TourSettingsRules.GetEffectiveSongCount(configured, installed));
        }

        [Fact]
        public void TwentyOneSongRunPicksSevenDistinctBossesEndingWithHeadliner()
        {
            int totalSets = TourSettingsRules.ToSetsCount(21);
            Assert.Equal(7, totalSets);

            var used = new HashSet<string>(StringComparer.Ordinal);
            var rng = new Random(42);
            for (int setIndex = 0; setIndex < totalSets; setIndex++)
            {
                var boss = BossRegistry.PickBossForSet(setIndex, totalSets, used, rng);
                Assert.NotNull(boss);
                Assert.True(used.Add(boss.Id), $"Boss '{boss.Id}' repeated at set {setIndex + 1}");

                if (setIndex == totalSets - 1)
                    Assert.Equal(BossIds.HeadlinerFinale, boss.Id);
                else
                    Assert.NotEqual(BossIds.HeadlinerFinale, boss.Id);
            }

            Assert.Equal(7, used.Count);
        }

        [Fact]
        public void ActiveRunStateKeepsOriginalLengthSnapshot()
        {
            var pool = new List<SongCandidate>();
            for (int i = 0; i < 20; i++)
            {
                pool.Add(new SongCandidate
                {
                    HashBase64 = $"hash_{i}",
                    Name = $"Song {i}",
                    Artist = "Artist",
                    Intensity = i % 7,
                    IsAvailable = true
                });
            }

            var activeRun = TourRunStateMachine.CreateNewRun(
                "profile-1",
                "Test Player",
                TourInstrument.FiveFretGuitar,
                TourDifficulty.Expert,
                totalSets: TourSettingsRules.ToSetsCount(12),
                songsPerSet: TourSettingsRules.StandardSongsPerSet,
                pool,
                seed: 123);

            Assert.Equal(4, activeRun.TotalSets);
            Assert.Equal(3, activeRun.SongsPerSet);
            Assert.Equal(12, activeRun.TotalSongsInRun);

            // Simulate user selecting 21 songs for future runs; active run remains 12 songs
            int nextRunSongs = TourSettingsRules.GetEffectiveSongCount(21, installedSongsCount: 100);
            Assert.Equal(21, nextRunSongs);
            Assert.Equal(4, activeRun.TotalSets);
            Assert.Equal(12, activeRun.TotalSongsInRun);
        }

        [Theory]
        [InlineData(false, true, false, false, false)]
        [InlineData(true, false, false, false, false)]
        [InlineData(true, true, true, false, false)]
        [InlineData(true, true, false, true, false)]
        [InlineData(true, true, false, false, true)]
        public void AutoStrumTriggerRespectsEnabledFretPressAndLeniency(
            bool enabled,
            bool isFretPress,
            bool alreadyStrummed,
            bool strumLeniencyActive,
            bool expected)
        {
            Assert.Equal(
                expected,
                TourSettingsRules.ShouldTriggerAutoStrum(
                    enabled,
                    isFretPress,
                    alreadyStrummed,
                    strumLeniencyActive));
        }
    }
}
