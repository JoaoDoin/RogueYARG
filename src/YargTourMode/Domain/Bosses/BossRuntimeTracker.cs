using System;

namespace YargTourMode.Domain.Bosses
{
    /// <summary>
    /// Tracks real-time boss modifiers and evaluates goal progress/completion.
    /// </summary>
    public sealed class BossRuntimeTracker
    {
        public BossDefinition ActiveBoss { get; private set; }
        public int SetIndex { get; private set; }
        public bool ModifierNeutralized { get; private set; }
        public float EffectivePrimaryGoal { get; private set; }
        public float EffectiveSecondaryGoal { get; private set; }
        public float CurrentDynamicSpeed { get; private set; } = 1.0f;

        public void BeginSong(BossDefinition boss, int setIndex, bool modifierNeutralized)
        {
            ActiveBoss = boss;
            SetIndex = setIndex;
            ModifierNeutralized = modifierNeutralized;

            if (boss != null)
            {
                (EffectivePrimaryGoal, EffectiveSecondaryGoal) = BossRegistry.GetEffectiveGoals(boss, setIndex);
                CurrentDynamicSpeed = modifierNeutralized ? 1.0f : boss.BaseSpeed;
            }
            else
            {
                EffectivePrimaryGoal = 0f;
                EffectiveSecondaryGoal = 0f;
                CurrentDynamicSpeed = 1.0f;
            }
        }

        public void Reset()
        {
            ActiveBoss = null;
            SetIndex = 0;
            ModifierNeutralized = false;
            EffectivePrimaryGoal = 0f;
            EffectiveSecondaryGoal = 0f;
            CurrentDynamicSpeed = 1.0f;
        }

        public float GetRockMeterDamageMultiplier()
        {
            if (ActiveBoss == null || ModifierNeutralized)
                return 1.0f;
            return ActiveBoss.RockMeterDamageMultiplier;
        }

        /// <summary>
        /// Computes stepped speed for Accelerando (5% steps or smooth steps) so audio pitch/tempo stays clean.
        /// Returns true if the target speed changed noticeably.
        /// </summary>
        public bool TryComputeDynamicSpeed(double songTime, double songLength, out float newSpeed)
        {
            newSpeed = CurrentDynamicSpeed;
            if (ActiveBoss == null || ModifierNeutralized || ActiveBoss.ModifierKind != BossModifierKind.Accelerando)
                return false;

            if (songLength <= 1.0)
                return false;

            double progress = Math.Clamp(songTime / songLength, 0.0, 1.0);
            // Step in 6 stages from 1.00 to 1.18 (0.03 per step) to avoid continuous resampling jitter
            int step = (int)Math.Floor(progress * 6.0);
            step = Math.Clamp(step, 0, 6);
            float target = (float)Math.Round(ActiveBoss.BaseSpeed + (step / 6.0f) * (ActiveBoss.MaxDynamicSpeed - ActiveBoss.BaseSpeed), 2);

            if (Math.Abs(target - CurrentDynamicSpeed) >= 0.01f)
            {
                CurrentDynamicSpeed = target;
                newSpeed = target;
                return true;
            }

            return false;
        }

        public bool EvaluateGoal(float stars, int maxCombo, float accuracyPercent)
        {
            if (ActiveBoss == null)
                return true;

            return ActiveBoss.GoalKind switch
            {
                BossGoalKind.MinStars => stars + 0.001f >= EffectivePrimaryGoal,
                BossGoalKind.MinMaxCombo => maxCombo >= (int)Math.Round(EffectivePrimaryGoal),
                BossGoalKind.MinAccuracyPercent => accuracyPercent + 0.01f >= EffectivePrimaryGoal,
                BossGoalKind.MinStarsAndAccuracy =>
                    stars + 0.001f >= EffectivePrimaryGoal &&
                    accuracyPercent + 0.01f >= EffectiveSecondaryGoal,
                _ => true
            };
        }
    }
}
