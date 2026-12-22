using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using YARG;
using YARG.Core;
using YARG.Core.Game;
using YARG.Core.Song;
using YARG.Gameplay.HUD;
using YARG.Player;
using YARG.Settings;
using YARG.Song;
using YargTourMode.Config;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.Core
{
    /// <summary>
    /// Bridges the pure Tour Mode domain state machine with YARG's runtime singletons,
    /// profiles, song library, and scene transitions.
    /// </summary>
    public static class TourRunManager
    {
        private static RunPersistence _persistence;
        private static Random _runRng;

        public static TourRunState ActiveRun { get; private set; }
        public static TourPhase CurrentUiPhase { get; set; } = TourPhase.Idle;
        public static bool IsTourGameplayActive { get; private set; }
        public static bool HasHandledCurrentSongEnd { get; set; }
        public static bool PendingScoreScreenSkip { get; set; }
        public static bool IsDevMode => TourConfig.DevMode != null && TourConfig.DevMode.Value;
        public static bool IsAutoStrummingEnabled => TourConfig.AutoStrumming != null && TourConfig.AutoStrumming.Value;

        public static void SetAutoStrummingEnabled(bool enabled)
        {
            TourConfig.SetAutoStrumming(enabled);
        }

        public static PedalRuntimeContext PedalRuntime { get; } = new PedalRuntimeContext();
        public static BossRuntimeTracker BossTracker { get; } = new BossRuntimeTracker();

        // Snapshot of user settings/profile modified temporarily during a Tour song
        private static NoFailMode? _savedNoFailMode;
        private static Guid? _modifiedProfileId;
        private static Instrument? _savedInstrument;
        private static Difficulty? _savedDifficulty;
        private static Modifier _addedBossModifier = Modifier.None;
        private static float? _savedSongSpeed;

        public static RunPersistence Persistence
        {
            get
            {
                if (_persistence == null)
                {
                    string dir = Path.Combine(Paths.ConfigPath, "YargTourMode");
                    _persistence = new RunPersistence(dir);
                }
                return _persistence;
            }
        }

        public static bool HasSavedRun() => Persistence.HasActiveRun();

        public static List<RunHistoryEntry> GetHistory() => Persistence.LoadHistory();

        public static YargPlayer GetPrimaryPlayer()
        {
            if (PlayerContainer.Players == null || PlayerContainer.Players.Count == 0)
                return null;

            return PlayerContainer.Players.FirstOrDefault(p => p != null && p.Profile != null && !p.Profile.IsBot)
                   ?? PlayerContainer.Players[0];
        }

        public static Instrument ToYargInstrument(TourInstrument inst) => inst switch
        {
            TourInstrument.FiveFretGuitar => Instrument.FiveFretGuitar,
            TourInstrument.FiveFretBass => Instrument.FiveFretBass,
            TourInstrument.FiveFretRhythm => Instrument.FiveFretRhythm,
            TourInstrument.FiveFretCoopGuitar => Instrument.FiveFretCoopGuitar,
            TourInstrument.Keys => Instrument.Keys,
            _ => Instrument.FiveFretGuitar
        };

        public static Difficulty ToYargDifficulty(TourDifficulty diff) => diff switch
        {
            TourDifficulty.Easy => Difficulty.Easy,
            TourDifficulty.Medium => Difficulty.Medium,
            TourDifficulty.Hard => Difficulty.Hard,
            TourDifficulty.Expert => Difficulty.Expert,
            _ => Difficulty.Hard
        };

        public static List<SongCandidate> BuildSongPool(TourInstrument instrument, TourDifficulty difficulty)
        {
            var songs = SongContainer.Songs;
            if (songs == null || songs.Length == 0)
                return new List<SongCandidate>();

            var yargInst = ToYargInstrument(instrument);
            var yargDiff = ToYargDifficulty(difficulty);
            var pool = new List<SongCandidate>(songs.Length / 2 + 16);

            foreach (var entry in songs)
            {
                if (entry == null) continue;
                if (!entry.HasInstrument(yargInst)) continue;
                if (!entry.HasDifficultyForInstrument(yargInst, yargDiff)) continue;

                var part = entry[yargInst];
                string hash = Convert.ToBase64String(entry.Hash.HashBytes);

                pool.Add(new SongCandidate
                {
                    HashBase64 = hash,
                    Name = entry.Name.ToString() ?? "Unknown",
                    Artist = entry.Artist.ToString() ?? "Unknown",
                    LengthSeconds = entry.SongLengthSeconds,
                    Intensity = part.Intensity,
                    IsAvailable = true
                });
            }

            return pool;
        }

        public static SongEntry FindSongEntryByHash(string hashBase64)
        {
            if (string.IsNullOrEmpty(hashBase64) || SongContainer.Songs == null)
                return null;

            foreach (var entry in SongContainer.Songs)
            {
                if (entry == null) continue;
                if (Convert.ToBase64String(entry.Hash.HashBytes) == hashBase64)
                    return entry;
            }
            return null;
        }

        public static int GetTotalInstalledSongs()
        {
            try
            {
                int count = SongContainer.Count;
                if (count >= 0)
                    return count;
            }
            catch
            {
                // Fallback below
            }

            return SongContainer.Songs?.Length ?? 0;
        }

        public static int GetConfiguredTourSongCount()
        {
            int raw = TourConfig.TourSongsCount?.Value ?? TourSettingsRules.DefaultSongCount;
            return TourSettingsRules.NormalizeConfiguredSongCount(raw);
        }

        public static int GetEffectiveTourSongCount()
        {
            return TourSettingsRules.GetEffectiveSongCount(GetConfiguredTourSongCount(), GetTotalInstalledSongs());
        }

        /// <summary>
        /// Saves the desired song count for FUTURE runs only without modifying any active run.
        /// Rejects options exceeding the total installed songs in the player's library.
        /// </summary>
        public static bool TrySetNextRunSongCount(int songCount)
        {
            if (!TourSettingsRules.IsOptionSelectable(songCount, GetTotalInstalledSongs()))
                return false;

            TourConfig.SetTourSongsCount(songCount);
            return true;
        }

        public static bool StartNewRun(TourInstrument instrument, TourDifficulty difficulty, out string errorKey)
        {
            errorKey = null;
            var player = GetPrimaryPlayer();
            if (player == null || player.Profile == null)
            {
                errorKey = "setup_no_profile";
                return false;
            }

            int installedSongs = GetTotalInstalledSongs();
            int effectiveSongs = TourSettingsRules.GetEffectiveSongCount(GetConfiguredTourSongCount(), installedSongs);
            if (effectiveSongs < TourSettingsRules.MinAllowedSongCount)
            {
                errorKey = "setup_not_enough_installed_songs";
                return false;
            }

            var pool = BuildSongPool(instrument, difficulty);
            if (pool.Count == 0)
            {
                errorKey = "setup_no_songs";
                return false;
            }

            int totalSets = TourSettingsRules.ToSetsCount(effectiveSongs);
            int songsPerSet = TourSettingsRules.StandardSongsPerSet;
            int seed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
            ActiveRun = TourRunStateMachine.CreateNewRun(
                player.Profile.Id.ToString(),
                player.Profile.Name,
                instrument,
                difficulty,
                totalSets,
                songsPerSet,
                pool,
                seed);

            _runRng = new Random(seed ^ 0x5A17);
            if (IsDevMode)
                ActiveRun.Cash = TourConfig.DevStartingCash.Value;

            CurrentUiPhase = ActiveRun.Phase;
            Persistence.SaveActiveRun(ActiveRun);
            return true;
        }

        public static bool ContinueSavedRun()
        {
            var loaded = Persistence.LoadActiveRun();
            if (loaded == null) return false;

            ActiveRun = loaded;
            _runRng = new Random(loaded.Seed ^ (loaded.GlobalSongNumber * 7919));

            // Repair missing draft if app closed mid-transition
            if (ActiveRun.Phase == TourPhase.InGameplay)
                ActiveRun.Phase = TourPhase.SongDraft;

            if (ActiveRun.Phase == TourPhase.SongDraft && (ActiveRun.CurrentDraft == null || ActiveRun.CurrentDraft.Count == 0))
            {
                var pool = BuildSongPool(ActiveRun.Instrument, ActiveRun.Difficulty);
                TourRunStateMachine.PrepareNextDraftAndBoss(ActiveRun, pool, _runRng);
            }

            CurrentUiPhase = ActiveRun.Phase;
            Persistence.SaveActiveRun(ActiveRun);
            return true;
        }

        public static void AbandonSavedRun()
        {
            ActiveRun = null;
            Persistence.ClearActiveRun();
        }

        public static void SelectDraftSong(string hashBase64)
        {
            if (ActiveRun == null) return;
            ActiveRun.SelectedSongHash = hashBase64;
            Persistence.SaveActiveRun(ActiveRun);
        }

        public static bool TogglePreSongConsumable(string pedalId)
        {
            if (ActiveRun == null) return false;
            bool armed = TourRunStateMachine.ToggleArmedConsumable(ActiveRun, pedalId);
            Persistence.SaveActiveRun(ActiveRun);
            return armed;
        }

        public static PurchaseResult BuyShopOffer(int offerIndex, int? replaceSlotIndex = null)
        {
            if (ActiveRun == null) return PurchaseResult.NotFound;
            var result = PedalShopService.TryBuyOffer(ActiveRun, offerIndex, replaceSlotIndex);
            if (result == PurchaseResult.Success)
                Persistence.SaveActiveRun(ActiveRun);
            return result;
        }

        public static bool SellOwnedPedal(PedalKind kind, int slotIndex)
        {
            if (ActiveRun == null) return false;
            bool ok = PedalShopService.TrySellOwned(ActiveRun, kind, slotIndex);
            if (ok) Persistence.SaveActiveRun(ActiveRun);
            return ok;
        }

        public static bool RerollShop()
        {
            if (ActiveRun == null) return false;
            _runRng ??= new Random(ActiveRun.Seed);

            if (IsDevMode)
            {
                ActiveRun.CurrentShopOffers = PedalShopService.GenerateOffers(
                    ActiveRun,
                    _runRng,
                    TourConfig.ShopOffersCount.Value);
                Persistence.SaveActiveRun(ActiveRun);
                return true;
            }

            bool ok = PedalShopService.TryReroll(
                ActiveRun,
                _runRng,
                TourConfig.BaseRerollCost.Value,
                TourConfig.ShopOffersCount.Value);
            if (ok) Persistence.SaveActiveRun(ActiveRun);
            return ok;
        }

        public static void DevAddCash(int amount)
        {
            if (!IsDevMode || ActiveRun == null) return;
            ActiveRun.Cash = Math.Max(0, ActiveRun.Cash + amount);
            Persistence.SaveActiveRun(ActiveRun);
        }

        public static void DevOpenShopNow()
        {
            if (!IsDevMode || ActiveRun == null) return;
            _runRng ??= new Random(ActiveRun.Seed ^ (ActiveRun.GlobalSongNumber * 7919));
            ActiveRun.ShopRerollCount = 0;
            ActiveRun.CurrentShopOffers = PedalShopService.GenerateOffers(
                ActiveRun,
                _runRng,
                TourConfig.ShopOffersCount.Value);
            ActiveRun.Phase = TourPhase.PedalShop;
            CurrentUiPhase = TourPhase.PedalShop;
            Persistence.SaveActiveRun(ActiveRun);
        }

        public static void ProceedFromShopToDraft()
        {
            if (ActiveRun == null) return;
            ActiveRun.Phase = TourPhase.SongDraft;
            CurrentUiPhase = TourPhase.SongDraft;
            Persistence.SaveActiveRun(ActiveRun);
        }

        public static void ProceedFromSongResult()
        {
            if (ActiveRun == null) return;

            if (ActiveRun.Phase == TourPhase.RunVictory || ActiveRun.Phase == TourPhase.RunGameOver)
            {
                bool victory = ActiveRun.Phase == TourPhase.RunVictory;
                Persistence.RecordCompletedRun(ActiveRun, victory);
                ActiveRun = null;
                CurrentUiPhase = TourPhase.RunSetup;
                return;
            }

            if (ActiveRun.LastResult != null && (ActiveRun.LastResult.UsedSecondChance || ActiveRun.LastResult.SavedByDevMode))
            {
                ActiveRun.LastResult = null;
                ActiveRun.Phase = TourPhase.SongDraft;
                CurrentUiPhase = TourPhase.SongDraft;
                Persistence.SaveActiveRun(ActiveRun);
                return;
            }

            var pool = BuildSongPool(ActiveRun.Instrument, ActiveRun.Difficulty);
            _runRng ??= new Random(ActiveRun.Seed);
            TourRunStateMachine.AdvanceAfterSongResult(
                ActiveRun,
                pool,
                _runRng,
                TourConfig.ShopOffersCount.Value,
                openShop: true);

            CurrentUiPhase = ActiveRun.Phase;
            Persistence.SaveActiveRun(ActiveRun);
        }

        /// <summary>
        /// Configures YARG's state, profile, NoFail, modifiers, and speed, then launches SceneIndex.Gameplay.
        /// </summary>
        public static bool LaunchSelectedSong(out string errorMessage)
        {
            errorMessage = null;
            if (ActiveRun == null)
            {
                errorMessage = "No active run.";
                return false;
            }

            var songEntry = FindSongEntryByHash(ActiveRun.SelectedSongHash);
            if (songEntry == null)
            {
                errorMessage = "Selected song not found in SongContainer.";
                return false;
            }

            var player = GetPrimaryPlayer();
            if (player == null || player.Profile == null)
            {
                errorMessage = TourLoc.Get("setup_no_profile");
                return false;
            }

            // Initialize runtime contexts
            PedalRuntime.BeginSong(ActiveRun);
            var boss = ActiveRun.IsBossSong ? BossRegistry.GetById(ActiveRun.CurrentBossId) : null;
            BossTracker.BeginSong(boss, ActiveRun.CurrentSetIndex, PedalRuntime.BossModifierNeutralized);

            // Snapshot & override NoFailMode
            if (!_savedNoFailMode.HasValue)
                _savedNoFailMode = SettingsManager.Settings.NoFail.Value;
            SettingsManager.Settings.NoFail.Value = NoFailMode.Off;

            // Snapshot & override player profile instrument, difficulty, and boss modifiers
            var profile = player.Profile;
            if (!_modifiedProfileId.HasValue)
            {
                _modifiedProfileId = profile.Id;
                _savedInstrument = profile.CurrentInstrument;
                _savedDifficulty = profile.CurrentDifficulty;
                _addedBossModifier = Modifier.None;
            }

            profile.CurrentInstrument = ToYargInstrument(ActiveRun.Instrument);
            profile.CurrentDifficulty = ToYargDifficulty(ActiveRun.Difficulty);

            if (boss != null && !PedalRuntime.BossModifierNeutralized)
            {
                Modifier bossMod = boss.ModifierKind switch
                {
                    BossModifierKind.AllStrums => Modifier.AllStrums,
                    BossModifierKind.NoteShuffle => Modifier.NoteShuffle,
                    _ => Modifier.None
                };

                if (bossMod != Modifier.None && !profile.IsModifierActive(bossMod))
                {
                    profile.AddSingleModifier(bossMod);
                    _addedBossModifier |= bossMod;
                }
            }

            // Snapshot & override PersistentState (struct!)
            var state = GlobalVariables.State;
            if (!_savedSongSpeed.HasValue)
                _savedSongSpeed = state.SongSpeed <= 0f ? 1.0f : state.SongSpeed;

            state.CurrentSong = songEntry;
            state.CurrentReplay = null;
            state.PlayingWithReplay = false;
            state.IsPractice = false;
            state.ScoreScreenStats = null;
            state.SongSpeed = BossTracker.CurrentDynamicSpeed;
            GlobalVariables.State = state;

            IsTourGameplayActive = true;
            HasHandledCurrentSongEnd = false;
            PendingScoreScreenSkip = false;
            ActiveRun.Phase = TourPhase.InGameplay;
            CurrentUiPhase = TourPhase.InGameplay;
            Persistence.SaveActiveRun(ActiveRun);

            SongPreviewPlayer.Stop();
            SongPreviewPlayer.StopMenuMusicPlayer();

            TourPlugin.LogInfo($"Launching Tour song '{songEntry.Name.ToString()}' (Set {ActiveRun.CurrentSetIndex + 1}, Song {ActiveRun.CurrentSongIndex + 1}, Speed {state.SongSpeed:0.00}x, Boss={boss?.Id ?? "none"})");
            GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay);
            return true;
        }

        public static void CompleteSongOutcome(
            SongEntry song,
            int score,
            float rawStars,
            int notesHit,
            int totalNotes,
            int maxCombo,
            bool isFullCombo,
            bool failedRockMeter,
            int starPowerActivations = 0)
        {
            if (!IsTourGameplayActive || ActiveRun == null || HasHandledCurrentSongEnd)
                return;

            HasHandledCurrentSongEnd = true;

            string hash = song != null ? Convert.ToBase64String(song.Hash.HashBytes) : ActiveRun.SelectedSongHash;
            string name = song?.Name.ToString() ?? "Song";
            string artist = song?.Artist.ToString() ?? string.Empty;

            TourRunStateMachine.ProcessSongOutcome(
                ActiveRun,
                PedalRuntime,
                BossTracker,
                hash,
                name,
                artist,
                score,
                rawStars,
                notesHit,
                totalNotes,
                maxCombo,
                isFullCombo,
                failedRockMeter,
                starPowerActivations: starPowerActivations,
                devNoDefeat: IsDevMode);

            CurrentUiPhase = ActiveRun.Phase;
            Persistence.SaveActiveRun(ActiveRun);

            RestoreYargState();
        }

        public static void HandleManualQuitFromSong()
        {
            if (!IsTourGameplayActive || ActiveRun == null || HasHandledCurrentSongEnd)
                return;

            HasHandledCurrentSongEnd = true;

            if (IsDevMode)
            {
                TourPlugin.LogInfo("[DEV] Quit song without defeat; returning to SongDraft.");
                ActiveRun.Phase = TourPhase.SongDraft;
                CurrentUiPhase = TourPhase.SongDraft;
                Persistence.SaveActiveRun(ActiveRun);
                RestoreYargState();
                return;
            }

            PedalRuntime.CommitConsumedItems(ActiveRun);
            ActiveRun.GameOverReasonKey = "gameover_quit_song";
            ActiveRun.LastResult = new SongPerformanceResult
            {
                SongHashBase64 = ActiveRun.SelectedSongHash,
                FailedRockMeter = true,
                WasBossSong = ActiveRun.IsBossSong,
                BossId = ActiveRun.CurrentBossId,
                BossGoalPassed = false
            };
            ActiveRun.Phase = TourPhase.RunGameOver;
            CurrentUiPhase = TourPhase.RunGameOver;
            Persistence.SaveActiveRun(ActiveRun);

            RestoreYargState();
        }

        public static void RestoreYargState()
        {
            try
            {
                if (_savedNoFailMode.HasValue)
                {
                    SettingsManager.Settings.NoFail.Value = _savedNoFailMode.Value;
                    _savedNoFailMode = null;
                }

                if (_modifiedProfileId.HasValue)
                {
                    var profile = PlayerContainer.GetProfileById(_modifiedProfileId.Value);
                    if (profile != null)
                    {
                        if (_savedInstrument.HasValue) profile.CurrentInstrument = _savedInstrument.Value;
                        if (_savedDifficulty.HasValue) profile.CurrentDifficulty = _savedDifficulty.Value;
                        if (_addedBossModifier != Modifier.None)
                            profile.RemoveModifiers(_addedBossModifier);
                    }
                    _modifiedProfileId = null;
                    _savedInstrument = null;
                    _savedDifficulty = null;
                    _addedBossModifier = Modifier.None;
                }

                if (_savedSongSpeed.HasValue)
                {
                    var state = GlobalVariables.State;
                    state.SongSpeed = _savedSongSpeed.Value;
                    GlobalVariables.State = state;
                    _savedSongSpeed = null;
                }
            }
            catch (Exception ex)
            {
                TourPlugin.LogError($"Failed to restore YARG state: {ex}");
            }
            finally
            {
                IsTourGameplayActive = false;
                PedalRuntime.Reset();
                BossTracker.Reset();
            }
        }
    }
}
