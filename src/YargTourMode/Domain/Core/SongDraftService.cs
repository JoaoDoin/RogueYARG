using System;
using System.Collections.Generic;
using System.Linq;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Selects escalating song drafts from the local library based on set index and intensity tiers.
    /// </summary>
    public static class SongDraftService
    {
        public const int DefaultDraftOptions = 3;

        /// <summary>
        /// Computes the target (min, max) intensity range for a 0-based set index.
        /// For 4 sets: Set 0 -> [0,1], Set 1 -> [2,3], Set 2 -> [4,5], Set 3 -> [6,99].
        /// </summary>
        public static (int minIntensity, int maxIntensity) GetTargetIntensityRange(int setIndex, int totalSets)
        {
            if (totalSets <= 1)
                return (0, 99);

            if (totalSets == 4)
            {
                return setIndex switch
                {
                    0 => (0, 1),
                    1 => (2, 3),
                    2 => (4, 5),
                    _ => (6, 99)
                };
            }

            float t = Math.Clamp((float)setIndex / (totalSets - 1), 0f, 1f);
            int center = (int)Math.Round(t * 6f);
            if (setIndex >= totalSets - 1)
                return (Math.Max(4, center), 99);

            return (Math.Max(0, center - 1), Math.Min(6, center + 1));
        }

        /// <summary>
        /// Picks up to <paramref name="count"/> distinct songs for the current set without repeating played songs
        /// unless the library is too small to satisfy the request.
        /// </summary>
        public static List<SongCandidate> GenerateDraft(
            IReadOnlyList<SongCandidate> library,
            ISet<string> playedSongHashes,
            int setIndex,
            int totalSets,
            Random rng,
            int count = DefaultDraftOptions)
        {
            if (library == null || library.Count == 0 || count <= 0)
                return new List<SongCandidate>();

            rng ??= new Random();
            var played = playedSongHashes ?? new HashSet<string>(StringComparer.Ordinal);

            var availableUnplayed = library
                .Where(s => s != null && s.IsAvailable && !string.IsNullOrEmpty(s.HashBase64) && !played.Contains(s.HashBase64))
                .ToList();

            var pool = availableUnplayed.Count >= count
                ? availableUnplayed
                : library.Where(s => s != null && s.IsAvailable && !string.IsNullOrEmpty(s.HashBase64)).ToList();

            if (pool.Count == 0)
                return new List<SongCandidate>();

            var (targetMin, targetMax) = GetTargetIntensityRange(setIndex, totalSets);
            var selected = new List<SongCandidate>(count);
            var chosenHashes = new HashSet<string>(StringComparer.Ordinal);

            // Step 1: exact tier match, then gradually widen +/- delta up to 6
            for (int delta = 0; delta <= 6 && selected.Count < count; delta++)
            {
                int min = Math.Max(0, targetMin - delta);
                int max = targetMax >= 99 ? 99 : targetMax + delta;

                var bucket = pool
                    .Where(s => s.Intensity >= min && s.Intensity <= max && !chosenHashes.Contains(s.HashBase64))
                    .ToList();

                PickRandomInto(bucket, count - selected.Count, rng, selected, chosenHashes);
            }

            // Step 2: include unrated songs (Intensity < 0)
            if (selected.Count < count)
            {
                var unrated = pool
                    .Where(s => s.Intensity < 0 && !chosenHashes.Contains(s.HashBase64))
                    .ToList();
                PickRandomInto(unrated, count - selected.Count, rng, selected, chosenHashes);
            }

            // Step 3: any remaining song in pool
            if (selected.Count < count)
            {
                var remaining = pool
                    .Where(s => !chosenHashes.Contains(s.HashBase64))
                    .ToList();
                PickRandomInto(remaining, count - selected.Count, rng, selected, chosenHashes);
            }

            return selected;
        }

        private static void PickRandomInto(
            List<SongCandidate> candidates,
            int needed,
            Random rng,
            List<SongCandidate> destination,
            HashSet<string> chosenHashes)
        {
            while (candidates.Count > 0 && needed > 0)
            {
                int idx = rng.Next(candidates.Count);
                var pick = candidates[idx];
                candidates.RemoveAt(idx);

                if (chosenHashes.Add(pick.HashBase64))
                {
                    destination.Add(pick);
                    needed--;
                }
            }
        }
    }
}
