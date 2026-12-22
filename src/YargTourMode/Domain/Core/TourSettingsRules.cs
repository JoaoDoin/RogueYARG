using System;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Pure rules for configurable Tour Mode run lengths (12, 15, 18, or 21 songs).
    /// Applies strictly to newly started runs and enforces the player's installed song count.
    /// </summary>
    public static class TourSettingsRules
    {
        public const int StandardSongsPerSet = 3;
        public const int DefaultSongCount = 15;
        public const int MinAllowedSongCount = 12;

        public static readonly int[] AllowedSongCounts = { 12, 15, 18, 21 };

        public static bool IsAllowedSongCount(int songCount)
        {
            for (int i = 0; i < AllowedSongCounts.Length; i++)
            {
                if (AllowedSongCounts[i] == songCount)
                    return true;
            }
            return false;
        }

        public static bool IsOptionSelectable(int songCount, int installedSongsCount)
        {
            return IsAllowedSongCount(songCount) && songCount <= installedSongsCount;
        }

        public static int NormalizeConfiguredSongCount(int configuredSongCount)
        {
            return IsAllowedSongCount(configuredSongCount) ? configuredSongCount : DefaultSongCount;
        }

        /// <summary>
        /// Returns the effective song count to use for a new run given the configured preference
        /// and total installed songs. Returns 0 if fewer than <see cref="MinAllowedSongCount"/> songs exist.
        /// </summary>
        public static int GetEffectiveSongCount(int configuredSongCount, int installedSongsCount)
        {
            int target = NormalizeConfiguredSongCount(configuredSongCount);
            if (target <= installedSongsCount)
                return target;

            for (int i = AllowedSongCounts.Length - 1; i >= 0; i--)
            {
                int candidate = AllowedSongCounts[i];
                if (candidate <= installedSongsCount)
                    return candidate;
            }

            return 0;
        }

        public static int ToSetsCount(int songCount)
        {
            return Math.Max(1, songCount / StandardSongsPerSet);
        }

        /// <summary>
        /// Determines whether a GH3 PS2-style auto-strum should be triggered for the current input.
        /// Guards against fret releases (pull-offs), duplicate strums, and active strum leniency
        /// (preventing false overstrums on slightly staggered chords).
        /// </summary>
        public static bool ShouldTriggerAutoStrum(
            bool autoStrummingEnabled,
            bool isFretPress,
            bool alreadyStrummed,
            bool strumLeniencyActive)
        {
            return autoStrummingEnabled && isFretPress && !alreadyStrummed && !strumLeniencyActive;
        }
    }
}
