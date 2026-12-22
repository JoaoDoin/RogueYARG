using BepInEx.Configuration;
using UnityEngine.InputSystem;
using YargTourMode.Domain.Core;

namespace YargTourMode.Config
{
    public static class TourConfig
    {
        private static ConfigFile _configFile;

        public static ConfigEntry<int> TourSongsCount { get; private set; }
        public static ConfigEntry<int> SetsPerRun { get; private set; }
        public static ConfigEntry<int> SongsPerSet { get; private set; }
        public static ConfigEntry<int> ShopOffersCount { get; private set; }
        public static ConfigEntry<int> BaseRerollCost { get; private set; }
        public static ConfigEntry<Key> ToggleMenuKey { get; private set; }
        public static ConfigEntry<bool> VerboseLogs { get; private set; }
        public static ConfigEntry<bool> DevMode { get; private set; }
        public static ConfigEntry<int> DevStartingCash { get; private set; }
        public static ConfigEntry<bool> AutoStrumming { get; private set; }

        public static void Bind(ConfigFile config)
        {
            _configFile = config;

            TourSongsCount = config.Bind(
                "Run",
                "TourSongsCount",
                TourSettingsRules.DefaultSongCount,
                new ConfigDescription(
                    "Total number of songs in a new Tour Mode run (applies to future runs only).",
                    new AcceptableValueList<int>(TourSettingsRules.AllowedSongCounts)));

            SetsPerRun = config.Bind(
                "Run",
                "SetsPerRun",
                TourSettingsRules.ToSetsCount(TourSettingsRules.DefaultSongCount),
                new ConfigDescription("Number of sets/stages in a Tour Mode run.", new AcceptableValueRange<int>(1, 8)));

            SongsPerSet = config.Bind(
                "Run",
                "SongsPerSet",
                TourSettingsRules.StandardSongsPerSet,
                new ConfigDescription("Number of songs per set (last song in each set is a Boss Song).", new AcceptableValueRange<int>(2, 6)));

            ShopOffersCount = config.Bind(
                "Economy",
                "ShopOffersCount",
                4,
                new ConfigDescription("Number of pedal offers shown in the Pedal Shop.", new AcceptableValueRange<int>(2, 6)));

            BaseRerollCost = config.Bind(
                "Economy",
                "BaseRerollCashCost",
                StarEconomyService.DefaultBaseRerollCost,
                new ConfigDescription("Base cash ($) cost for rerolling the Pedal Shop.", new AcceptableValueRange<int>(25, 1000)));

            ToggleMenuKey = config.Bind(
                "UI",
                "ToggleMenuKey",
                Key.F9,
                "Fallback hotkey to open/toggle Tour Mode from the Main Menu.");

            VerboseLogs = config.Bind(
                "Debug",
                "VerboseLogs",
                false,
                "Enable detailed diagnostic logging for Harmony patches and state transitions.");

            DevMode = config.Bind(
                "Debug",
                "DevMode",
                false,
                "Enable Dev Mode: quitting mid-song does not cause defeat, free shop rerolls, instant shop/stars buttons, and high starting stars.");

            DevStartingCash = config.Bind(
                "Debug",
                "DevStartingCash",
                99999,
                new ConfigDescription("Starting cash ($) granted when starting a new run in Dev Mode.", new AcceptableValueRange<int>(0, 999999)));

            AutoStrumming = config.Bind(
                "Gameplay",
                "AutoStrumming",
                false,
                "Enable Guitar Hero 3 PS2-style Auto Strumming for controller/keyboard players (pressing a fret automatically strums without enabling All Taps).");
        }

        public static void SetAutoStrumming(bool enabled)
        {
            if (AutoStrumming != null)
                AutoStrumming.Value = enabled;

            _configFile?.Save();
        }

        public static void SetTourSongsCount(int songCount)
        {
            if (!TourSettingsRules.IsAllowedSongCount(songCount))
                return;

            if (TourSongsCount != null)
                TourSongsCount.Value = songCount;
            if (SetsPerRun != null)
                SetsPerRun.Value = TourSettingsRules.ToSetsCount(songCount);
            if (SongsPerSet != null)
                SongsPerSet.Value = TourSettingsRules.StandardSongsPerSet;

            _configFile?.Save();
        }
    }
}
