using System;
using System.Collections.Generic;
using System.Linq;
using YargTourMode.Domain.Core;

namespace YargTourMode.Domain.Pedals
{
    /// <summary>
    /// Tracks active passive multipliers and consumable charges during a single song.
    /// </summary>
    public sealed class PedalRuntimeContext
    {
        public const int ComboShieldMaxCharges = 5;

        public bool IsActive { get; private set; }
        public bool IsBossSong { get; private set; }
        public bool BossModifierNeutralized { get; private set; }

        public HashSet<string> ActivePassives { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> ConsumedConsumablesThisSong { get; } = new HashSet<string>(StringComparer.Ordinal);

        public int ComboShieldRemaining { get; private set; }
        public bool ComboShieldTriggered { get; private set; }
        public bool EmergencyMedkitAvailable { get; private set; }
        public bool EmergencyMedkitUsed { get; private set; }
        public bool SecondChanceAvailable { get; private set; }
        public bool StartWithFullStarPower { get; private set; }

        public int BonusPointsEarnedThisSong { get; set; }
        public int ShieldAbsorbedBreaks { get; set; }
        public int SongStartingCash { get; private set; }

        public void BeginSong(TourRunState runState)
        {
            Reset();
            if (runState == null) return;

            IsActive = true;
            IsBossSong = runState.IsBossSong;
            SongStartingCash = Math.Max(0, runState.Cash);

            foreach (var p in runState.OwnedPassives)
                ActivePassives.Add(p);

            if (runState.OwnedConsumables.Contains(PedalIds.ComboShield))
                ComboShieldRemaining = ComboShieldMaxCharges;

            EmergencyMedkitAvailable = runState.OwnedConsumables.Contains(PedalIds.EmergencyMedkit);
            SecondChanceAvailable = runState.OwnedConsumables.Contains(PedalIds.SecondChanceEncore);

            if (runState.ArmedConsumables.Contains(PedalIds.OverchargeBattery) &&
                runState.OwnedConsumables.Contains(PedalIds.OverchargeBattery))
            {
                StartWithFullStarPower = true;
                ConsumedConsumablesThisSong.Add(PedalIds.OverchargeBattery);
            }

            if (IsBossSong &&
                runState.ArmedConsumables.Contains(PedalIds.NoiseGate) &&
                runState.OwnedConsumables.Contains(PedalIds.NoiseGate))
            {
                BossModifierNeutralized = true;
                ConsumedConsumablesThisSong.Add(PedalIds.NoiseGate);
            }
        }

        public void Reset()
        {
            IsActive = false;
            IsBossSong = false;
            BossModifierNeutralized = false;
            ActivePassives.Clear();
            ConsumedConsumablesThisSong.Clear();
            ComboShieldRemaining = 0;
            ComboShieldTriggered = false;
            EmergencyMedkitAvailable = false;
            EmergencyMedkitUsed = false;
            SecondChanceAvailable = false;
            StartWithFullStarPower = false;
            BonusPointsEarnedThisSong = 0;
            ShieldAbsorbedBreaks = 0;
            SongStartingCash = 0;
        }

        public bool HasPassive(string id) => IsActive && ActivePassives.Contains(id);

        /// <summary>
        /// Attempts to absorb a combo break using Combo Shield.
        /// Consumes the item on first activation for the rest of the song (up to 5 absorbed breaks).
        /// </summary>
        public bool TryAbsorbComboBreak()
        {
            if (!IsActive || ComboShieldRemaining <= 0)
                return false;

            ComboShieldRemaining--;
            ShieldAbsorbedBreaks++;
            if (!ComboShieldTriggered)
            {
                ComboShieldTriggered = true;
                ConsumedConsumablesThisSong.Add(PedalIds.ComboShield);
            }
            return true;
        }

        public bool TryTriggerEmergencyMedkit()
        {
            if (!IsActive || !EmergencyMedkitAvailable || EmergencyMedkitUsed)
                return false;

            EmergencyMedkitUsed = true;
            EmergencyMedkitAvailable = false;
            ConsumedConsumablesThisSong.Add(PedalIds.EmergencyMedkit);
            return true;
        }

        public float GetDamageMultiplier(float bossDamageMultiplier)
        {
            float mult = 1f;
            if (HasPassive(PedalIds.MercyBuffer))
                mult *= 0.75f;
            if (HasPassive(PedalIds.GlassCannon))
                mult *= 1.50f;
            if (!BossModifierNeutralized)
                mult *= bossDamageMultiplier;
            return mult;
        }

        public float GetSelloutHeadlinerScoreBonus()
        {
            if (!HasPassive(PedalIds.SelloutHeadliner))
                return 0f;

            return Math.Min(0.40f, (Math.Max(0, SongStartingCash) / 100) * 0.02f);
        }

        public float GetScoreMultiplier()
        {
            float mult = 1f;
            if (HasPassive(PedalIds.GlassCannon))
                mult *= 1.40f;
            if (IsBossSong && HasPassive(PedalIds.BossSlayer))
                mult *= 1.30f;

            float selloutBonus = GetSelloutHeadlinerScoreBonus();
            if (selloutBonus > 0f)
                mult *= 1f + selloutBonus;

            return mult;
        }

        public float GetStarPowerGainMultiplier()
        {
            float mult = 1f;
            if (HasPassive(PedalIds.SpTurboCharger))
                mult *= 1.35f;
            if (IsBossSong && HasPassive(PedalIds.BossSlayer))
                mult *= 1.20f;
            return mult;
        }

        public float GetStarPowerDrainMultiplier()
        {
            return HasPassive(PedalIds.SpExtendedSustain) ? 0.75f : 1f;
        }

        public int GetExtraMaxMultiplier() => HasPassive(PedalIds.OverdriveCap) ? 1 : 0;

        public int GetNotesPerMultiplierStep() => HasPassive(PedalIds.StreakAccelerator) ? 7 : 10;

        /// <summary>
        /// Maps raw combo count to an equivalent 0..10 visual meter value when
        /// Streak Accelerator changes the notes-per-multiplier step from 10 to 7.
        /// </summary>
        public int MapComboForVisualMeter(int combo)
        {
            int step = GetNotesPerMultiplierStep();
            if (step == 10 || step <= 0 || combo <= 0)
                return combo;

            int rem = combo % step;
            if (rem == 0)
                return 10; // Full 10/10 ring on the exact multiplier level-up note (7, 14, 21, ...)

            int scaled = (int)Math.Round(rem * 10.0 / step, MidpointRounding.AwayFromZero);
            return Math.Max(1, Math.Min(9, scaled));
        }

        public int ComputeNoteBonusPoints(int fretMask, bool isHopoOrTap, bool isChord)
        {
            if (!IsActive) return 0;

            int bonus = 0;
            // FiveFretGuitarFret bitmask: bit 0=Green, 1=Red, 2=Yellow, 3=Blue, 4=Orange
            if (HasPassive(PedalIds.GreenOverdrive) && (fretMask & (1 << 0)) != 0) bonus += 25;
            if (HasPassive(PedalIds.RedFuzz) && (fretMask & (1 << 1)) != 0) bonus += 25;
            if (HasPassive(PedalIds.YellowWah) && (fretMask & (1 << 2)) != 0) bonus += 25;
            if (HasPassive(PedalIds.BlueChorus) && (fretMask & (1 << 3)) != 0) bonus += 30;
            if (HasPassive(PedalIds.OrangeDistortion) && (fretMask & (1 << 4)) != 0) bonus += 35;

            if (HasPassive(PedalIds.HopoShredder) && isHopoOrTap) bonus += 40;
            if (HasPassive(PedalIds.ChordHarmonizer) && isChord) bonus += 50;

            return bonus;
        }

        public void CommitConsumedItems(TourRunState runState)
        {
            if (runState == null) return;

            foreach (var id in ConsumedConsumablesThisSong)
            {
                runState.OwnedConsumables.Remove(id);
                runState.ArmedConsumables.Remove(id);
            }
            // Clear any armed pre-song consumables even if song was skipped/ended
            foreach (var armed in runState.ArmedConsumables.ToList())
            {
                var def = PedalRegistry.GetById(armed);
                if (def != null && def.Trigger == ConsumableTrigger.PreSong && ConsumedConsumablesThisSong.Contains(armed))
                    runState.ArmedConsumables.Remove(armed);
            }
        }
    }
}
