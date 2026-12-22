using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Atomic JSON persistence for active runs and historical run summaries.
    /// </summary>
    public sealed class RunPersistence
    {
        private const int MaxHistoryEntries = 50;
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };

        private readonly string _directory;
        public string ActiveRunPath => Path.Combine(_directory, "active_run.json");
        public string HistoryPath => Path.Combine(_directory, "run_history.json");

        public RunPersistence(string directory)
        {
            _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        public bool HasActiveRun()
        {
            return File.Exists(ActiveRunPath);
        }

        public TourRunState LoadActiveRun()
        {
            if (!File.Exists(ActiveRunPath))
                return null;

            try
            {
                string json = File.ReadAllText(ActiveRunPath);
                return JsonConvert.DeserializeObject<TourRunState>(json, JsonSettings);
            }
            catch
            {
                return null;
            }
        }

        public void SaveActiveRun(TourRunState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Directory.CreateDirectory(_directory);
            WriteAtomic(ActiveRunPath, JsonConvert.SerializeObject(state, JsonSettings));
        }

        public void ClearActiveRun()
        {
            if (File.Exists(ActiveRunPath))
                File.Delete(ActiveRunPath);
        }

        public List<RunHistoryEntry> LoadHistory()
        {
            if (!File.Exists(HistoryPath))
                return new List<RunHistoryEntry>();

            try
            {
                string json = File.ReadAllText(HistoryPath);
                return JsonConvert.DeserializeObject<List<RunHistoryEntry>>(json, JsonSettings)
                       ?? new List<RunHistoryEntry>();
            }
            catch
            {
                return new List<RunHistoryEntry>();
            }
        }

        public void RecordCompletedRun(TourRunState state, bool victory)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Directory.CreateDirectory(_directory);
            var history = LoadHistory();
            history.Insert(0, new RunHistoryEntry
            {
                RunId = state.RunId,
                FinishedUtcTicks = DateTime.UtcNow.Ticks,
                Victory = victory,
                ProfileName = state.ProfileName,
                Instrument = state.Instrument,
                Difficulty = state.Difficulty,
                ReachedSet = state.CurrentSetIndex + 1,
                ReachedSongInSet = state.CurrentSongIndex + 1,
                TotalSets = state.TotalSets,
                SongsPerSet = state.SongsPerSet,
                SongsCleared = state.SongsCleared,
                TotalScore = state.TotalScore,
                TotalCashEarned = state.TotalCashEarned,
                TotalStarsEarned = state.TotalStarsEarned,
                FinalPassives = new List<string>(state.OwnedPassives),
                EndReasonKey = victory ? "result_victory_banner" : (state.GameOverReasonKey ?? string.Empty)
            });

            if (history.Count > MaxHistoryEntries)
                history.RemoveRange(MaxHistoryEntries, history.Count - MaxHistoryEntries);

            WriteAtomic(HistoryPath, JsonConvert.SerializeObject(history, JsonSettings));
            ClearActiveRun();
        }

        private static void WriteAtomic(string targetPath, string content)
        {
            string tempPath = targetPath + ".tmp";
            File.WriteAllText(tempPath, content);
            if (File.Exists(targetPath))
                File.Delete(targetPath);
            File.Move(tempPath, targetPath);
        }
    }
}
