using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using YargTourMode.Domain.Core;

namespace YargTourMode.Tests
{
    public class SongDraftServiceTests
    {
        private static List<SongCandidate> BuildSampleLibrary()
        {
            var list = new List<SongCandidate>();
            for (int tier = 0; tier <= 7; tier++)
            {
                for (int i = 0; i < 4; i++)
                {
                    list.Add(new SongCandidate
                    {
                        HashBase64 = $"hash_t{tier}_{i}",
                        Name = $"Song T{tier}-{i}",
                        Artist = "Artist",
                        LengthSeconds = 180 + tier * 15,
                        Intensity = tier
                    });
                }
            }
            return list;
        }

        [Theory]
        [InlineData(0, 4, 0, 1)]
        [InlineData(1, 4, 2, 3)]
        [InlineData(2, 4, 4, 5)]
        [InlineData(3, 4, 6, 99)]
        public void TargetIntensityScalesAcross4Sets(int setIdx, int totalSets, int expectedMin, int expectedMax)
        {
            var (min, max) = SongDraftService.GetTargetIntensityRange(setIdx, totalSets);
            Assert.Equal(expectedMin, min);
            Assert.Equal(expectedMax, max);
        }

        [Fact]
        public void GenerateDraftPicksTargetTierWithoutRepeats()
        {
            var library = BuildSampleLibrary();
            var played = new HashSet<string> { "hash_t0_0", "hash_t1_0" };
            var rng = new Random(123);

            var draft = SongDraftService.GenerateDraft(library, played, setIndex: 0, totalSets: 4, rng);

            Assert.Equal(3, draft.Count);
            Assert.All(draft, s => Assert.InRange(s.Intensity, 0, 1));
            Assert.All(draft, s => Assert.DoesNotContain(s.HashBase64, played));
            Assert.Equal(3, draft.Select(s => s.HashBase64).Distinct().Count());
        }

        [Fact]
        public void GenerateDraftFallsBackToAdjacentTiersAndUnratedWhenSparse()
        {
            var library = new List<SongCandidate>
            {
                new SongCandidate { HashBase64 = "h1", Name = "Easy", Intensity = 0 },
                new SongCandidate { HashBase64 = "h2", Name = "Unrated1", Intensity = -1 },
                new SongCandidate { HashBase64 = "h3", Name = "Hard", Intensity = 6 }
            };

            var draft = SongDraftService.GenerateDraft(library, new HashSet<string>(), setIndex: 1, totalSets: 4, new Random(7));

            Assert.Equal(3, draft.Count);
            Assert.Equal(3, draft.Select(s => s.HashBase64).Distinct().Count());
        }

        [Fact]
        public void GenerateDraftAllowsRepeatsOnlyWhenUnplayedPoolTooSmall()
        {
            var library = new List<SongCandidate>
            {
                new SongCandidate { HashBase64 = "a", Name = "A", Intensity = 2 },
                new SongCandidate { HashBase64 = "b", Name = "B", Intensity = 3 },
                new SongCandidate { HashBase64 = "c", Name = "C", Intensity = 4 }
            };

            var played = new HashSet<string> { "a", "b" };
            var draft = SongDraftService.GenerateDraft(library, played, setIndex: 1, totalSets: 4, new Random(9));

            Assert.Equal(3, draft.Count);
        }
    }
}
