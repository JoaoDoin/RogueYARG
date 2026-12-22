using System;
using System.Collections.Generic;
using System.Linq;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Domain.Core
{
    /// <summary>
    /// Pure state-transition logic for Tour Mode runs (library/Unity-agnostic for unit testing).
    /// </summary>
    public static class TourRunStateMachine
    {
        public static TourRunState CreateNewRun(
            string profileId,
            string profileName,
            TourInstrument instrument,
            TourDifficulty difficulty,
            int totalSets,
            int songsPerSet,
            IReadOnlyList<SongCandidate> songPool,
            int? seed = null)
        {
            int actualSeed = seed ?? Environment.TickCount;
            var rng = new Random(actualSeed);

            var state = new TourRunState
            {
                Seed = actualSeed,
                ProfileId = profileId ?? string.Empty,
                ProfileName = profileName ?? "Player",
                Instrument = instrument,
                Difficulty = difficulty,
                TotalSets = Math.Max(1, totalSets),
                SongsPerSet = Math.Max(1, songsPerSet),
                Phase = TourPhase.SongDraft
            };

            PrepareNextDraftAndBoss(state, songPool, rng);
            return state;
        }

        public static void PrepareNextDraftAndBoss(TourRunState state, IReadOnlyList<SongCandidate> songPool, Random rng)
        {
            var played = new HashSet<string>(state.PlayedSongHashes, StringComparer.Ordinal);
            state.CurrentDraft = SongDraftService.GenerateDraft(
                songPool,
                played,
                state.CurrentSetIndex,
                state.TotalSets,
                rng);

            state.SelectedSongHash = state.CurrentDraft.Count > 0 ? state.CurrentDraft[0].HashBase64 : string.Empty;

            if (state.IsBossSong)
            {
                var boss = BossRegistry.PickBossForSet(state.CurrentSetIndex, state.TotalSets, state.UsedBossIds, rng);
                state.CurrentBossId = boss?.Id ?? string.Empty;
            }
            else
            {
                state.CurrentBossId = string.Empty;
            }
        }

        public static bool ToggleArmedConsumable(TourRunState state, string pedalId)
        {
            if (state == null || string.IsNullOrEmpty(pedalId)) return false;
            if (!state.OwnedConsumables.Contains(pedalId)) return false;

            var def = PedalRegistry.GetById(pedalId);
            if (def == null || def.Trigger != ConsumableTrigger.PreSong) return false;
            if (def.BossOnlyPreSong && !state.IsBossSong) return false;

            if (state.ArmedConsumables.Contains(pedalId))
            {
                state.ArmedConsumables.Remove(pedalId);
                return false;
            }

            state.ArmedConsumables.Add(pedalId);
            return true;
        }

        /// <summary>
        /// Processes the outcome of a finished or failed song, updating stars, consumed items, and phase.
        /// If Second Chance / Encore can save the player, marks UsedSecondChance = true and keeps the player
        /// on the same song slot without advancing or ending the run.
        /// </summary>
        public static SongPerformanceResult ProcessSongOutcome(
            TourRunState state,
            PedalRuntimeContext pedalRuntime,
            BossRuntimeTracker bossTracker,
            string songHash,
            string songName,
            string artistName,
            int score,
            float rawStars,
            int notesHit,
            int totalNotes,
            int maxCombo,
            bool isFullCombo,
            bool failedRockMeter,
            int starPowerActivations = 0,
            bool devNoDefeat = false)
        {
            float accuracy = totalNotes > 0 ? (notesHit * 100f) / totalNotes : 100f;
            bool isBoss = state.IsBossSong && bossTracker?.ActiveBoss != null;
            bool bossPassed = !isBoss || (!failedRockMeter && bossTracker.EvaluateGoal(rawStars, maxCombo, accuracy));

            var result = new SongPerformanceResult
            {
                SongHashBase64 = songHash ?? string.Empty,
                SongName = songName ?? string.Empty,
                ArtistName = artistName ?? string.Empty,
                Score = score,
                RawStars = rawStars,
                NotesHit = notesHit,
                TotalNotes = totalNotes,
                MaxCombo = maxCombo,
                IsFullCombo = isFullCombo,
                FailedRockMeter = failedRockMeter,
                WasBossSong = isBoss,
                BossId = state.CurrentBossId,
                BossGoalPassed = bossPassed,
                StarPowerActivations = starPowerActivations
            };

            pedalRuntime?.CommitConsumedItems(state);

            if (failedRockMeter || !bossPassed)
            {
                // Check Second Chance / Encore consumable
                if (state.OwnedConsumables.Contains(PedalIds.SecondChanceEncore))
                {
                    state.OwnedConsumables.Remove(PedalIds.SecondChanceEncore);
                    state.ArmedConsumables.Remove(PedalIds.SecondChanceEncore);
                    result.UsedSecondChance = true;
                    state.LastResult = result;
                    state.Phase = TourPhase.SongResult;
                    return result;
                }

                if (devNoDefeat)
                {
                    result.SavedByDevMode = true;
                    state.LastResult = result;
                    state.GameOverReasonKey = failedRockMeter ? "gameover_rock_meter" : "gameover_boss_goal";
                    state.Phase = TourPhase.SongResult;
                    return result;
                }

                state.LastResult = result;
                state.GameOverReasonKey = failedRockMeter ? "gameover_rock_meter" : "gameover_boss_goal";
                state.Phase = TourPhase.RunGameOver;
                return result;
            }

            // Song cleared!
            var payout = StarEconomyService.CalculateSongPayout(
                state.CurrentSetIndex,
                score,
                notesHit,
                totalNotes,
                rawStars,
                isFullCombo,
                isBoss,
                starPowerActivations,
                state.Cash,
                state.OwnedPassives);

            result.BaseStarsEarned = payout.SongStars;
            result.EffectiveStarsUsed = payout.EffectiveStarsUsed;
            result.StarMagnetApplied = payout.StarMagnetApplied;
            result.StageBaseCashEarned = payout.StageBaseCash;
            result.PerformanceCashEarned = payout.PerformanceCash;
            result.MilestoneCashEarned = payout.MilestoneCash;
            result.InterestCashEarned = payout.InterestCash;
            result.PedalBonusCashEarned = payout.PedalBonusCash;

            state.Cash += payout.TotalCash;
            state.TotalCashEarned += payout.TotalCash;
            state.TotalStarsEarned += payout.SongStars;
            state.TotalScore += score;
            state.SongsCleared++;
            if (isFullCombo) state.FullCombosCount++;

            if (!string.IsNullOrEmpty(songHash) && !state.PlayedSongHashes.Contains(songHash))
                state.PlayedSongHashes.Add(songHash);

            if (isBoss && !string.IsNullOrEmpty(state.CurrentBossId) && !state.UsedBossIds.Contains(state.CurrentBossId))
                state.UsedBossIds.Add(state.CurrentBossId);

            state.LastResult = result;

            bool isLastSongOfRun = (state.CurrentSetIndex >= state.TotalSets - 1) && (state.CurrentSongIndex >= state.SongsPerSet - 1);
            state.Phase = isLastSongOfRun ? TourPhase.RunVictory : TourPhase.SongResult;
            return result;
        }

        /// <summary>
        /// Advances from SongResult into PedalShop (with freshly rolled offers) or directly to next SongDraft.
        /// </summary>
        public static void AdvanceAfterSongResult(
            TourRunState state,
            IReadOnlyList<SongCandidate> songPool,
            Random rng,
            int shopOfferCount = PedalShopService.DefaultOfferCount,
            bool openShop = true)
        {
            if (state == null) return;

            // If Encore or Dev Mode saved the player, replay the same song slot without advancing or opening shop
            if (state.LastResult != null && (state.LastResult.UsedSecondChance || state.LastResult.SavedByDevMode))
            {
                state.Phase = TourPhase.SongDraft;
                return;
            }

            // Advance song/set pointer
            state.CurrentSongIndex++;
            if (state.CurrentSongIndex >= state.SongsPerSet)
            {
                state.CurrentSongIndex = 0;
                state.CurrentSetIndex++;
            }

            if (state.CurrentSetIndex >= state.TotalSets)
            {
                state.Phase = TourPhase.RunVictory;
                return;
            }

            PrepareNextDraftAndBoss(state, songPool, rng);

            if (openShop)
            {
                state.ShopRerollCount = 0;
                state.CurrentShopOffers = PedalShopService.GenerateOffers(state, rng, shopOfferCount);
                state.Phase = TourPhase.PedalShop;
            }
            else
            {
                state.Phase = TourPhase.SongDraft;
            }
        }
    }
}
