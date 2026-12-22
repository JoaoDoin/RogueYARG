using Xunit;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Localization;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Tests
{
    public class LocalizationTests
    {
        [Fact]
        public void EnAndPtBrHaveExactKeyParity()
        {
            foreach (var key in TourLocTable.En.Keys)
                Assert.True(TourLocTable.PtBr.ContainsKey(key), $"Missing PT-BR key: {key}");

            foreach (var key in TourLocTable.PtBr.Keys)
                Assert.True(TourLocTable.En.ContainsKey(key), $"Missing EN key: {key}");
        }

        [Fact]
        public void AllPedalsAndBossesHaveLocalizedNamesAndDescriptions()
        {
            foreach (var pedal in PedalRegistry.All)
            {
                Assert.True(TourLocTable.En.ContainsKey(pedal.NameKey), $"Missing EN pedal name: {pedal.NameKey}");
                Assert.True(TourLocTable.En.ContainsKey(pedal.DescKey), $"Missing EN pedal desc: {pedal.DescKey}");
                Assert.True(TourLocTable.PtBr.ContainsKey(pedal.NameKey), $"Missing PT-BR pedal name: {pedal.NameKey}");
                Assert.True(TourLocTable.PtBr.ContainsKey(pedal.DescKey), $"Missing PT-BR pedal desc: {pedal.DescKey}");
            }

            foreach (var boss in BossRegistry.All)
            {
                Assert.True(TourLocTable.En.ContainsKey(boss.NameKey), $"Missing EN boss name: {boss.NameKey}");
                Assert.True(TourLocTable.En.ContainsKey(boss.DescKey), $"Missing EN boss desc: {boss.DescKey}");
                Assert.True(TourLocTable.PtBr.ContainsKey(boss.NameKey), $"Missing PT-BR boss name: {boss.NameKey}");
                Assert.True(TourLocTable.PtBr.ContainsKey(boss.DescKey), $"Missing PT-BR boss desc: {boss.DescKey}");
            }
        }
    }
}
