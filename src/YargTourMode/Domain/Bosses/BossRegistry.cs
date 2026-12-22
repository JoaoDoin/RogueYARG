using System;
using System.Collections.Generic;
using System.Linq;

namespace YargTourMode.Domain.Bosses
{
    /// <summary>
    /// Curated pool of 8 Boss archetypes escalating across Sets 1 to 4.
    /// </summary>
    public static class BossRegistry
    {
        private static readonly List<BossDefinition> _all = new List<BossDefinition>
        {
            // Tier 1 (Sets 1-2)
            new BossDefinition
            {
                Id = BossIds.TurboEncore, MinSetIndex = 0, MaxSetIndex = 1,
                ModifierKind = BossModifierKind.FixedSpeed, BaseSpeed = 1.10f,
                GoalKind = BossGoalKind.MinStars, GoalPrimaryThreshold = 3.5f,
                NameKey = "boss_turbo_encore_name", DescKey = "boss_turbo_encore_desc"
            },
            new BossDefinition
            {
                Id = BossIds.StageBlackout, MinSetIndex = 0, MaxSetIndex = 2,
                ModifierKind = BossModifierKind.StageBlackoutTop,
                GoalKind = BossGoalKind.MinStars, GoalPrimaryThreshold = 3.5f,
                NameKey = "boss_stage_blackout_name", DescKey = "boss_stage_blackout_desc"
            },
            new BossDefinition
            {
                Id = BossIds.AllStrumGauntlet, MinSetIndex = 0, MaxSetIndex = 1,
                ModifierKind = BossModifierKind.AllStrums,
                GoalKind = BossGoalKind.MinMaxCombo, GoalPrimaryThreshold = 60f,
                NameKey = "boss_all_strum_name", DescKey = "boss_all_strum_desc"
            },

            // Tier 2 (Sets 2-3)
            new BossDefinition
            {
                Id = BossIds.Accelerando, MinSetIndex = 1, MaxSetIndex = 2,
                ModifierKind = BossModifierKind.Accelerando, BaseSpeed = 1.00f, MaxDynamicSpeed = 1.18f,
                GoalKind = BossGoalKind.MinAccuracyPercent, GoalPrimaryThreshold = 85f,
                NameKey = "boss_accelerando_name", DescKey = "boss_accelerando_desc"
            },
            new BossDefinition
            {
                Id = BossIds.SpotlightFade, MinSetIndex = 1, MaxSetIndex = 2,
                ModifierKind = BossModifierKind.SpotlightFadeBottom,
                GoalKind = BossGoalKind.MinAccuracyPercent, GoalPrimaryThreshold = 82f,
                NameKey = "boss_spotlight_fade_name", DescKey = "boss_spotlight_fade_desc"
            },
            new BossDefinition
            {
                Id = BossIds.ChaosFretboard, MinSetIndex = 1, MaxSetIndex = 2,
                ModifierKind = BossModifierKind.NoteShuffle,
                GoalKind = BossGoalKind.MinStars, GoalPrimaryThreshold = 4.0f,
                NameKey = "boss_chaos_fretboard_name", DescKey = "boss_chaos_fretboard_desc"
            },
            new BossDefinition
            {
                Id = BossIds.HostileCrowd, MinSetIndex = 1, MaxSetIndex = 2,
                ModifierKind = BossModifierKind.HostileCrowd, RockMeterDamageMultiplier = 1.75f,
                GoalKind = BossGoalKind.MinStars, GoalPrimaryThreshold = 4.5f,
                NameKey = "boss_hostile_crowd_name", DescKey = "boss_hostile_crowd_desc"
            },

            // Tier 3 (Set 4 Final Boss)
            new BossDefinition
            {
                Id = BossIds.HeadlinerFinale, MinSetIndex = 3, MaxSetIndex = 99,
                ModifierKind = BossModifierKind.HeadlinerCombined, BaseSpeed = 1.12f, RockMeterDamageMultiplier = 1.50f,
                GoalKind = BossGoalKind.MinStarsAndAccuracy, GoalPrimaryThreshold = 4.5f, GoalSecondaryThreshold = 88f,
                NameKey = "boss_headliner_name", DescKey = "boss_headliner_desc"
            }
        };

        private static readonly Dictionary<string, BossDefinition> _byId = _all.ToDictionary(b => b.Id);

        public static IReadOnlyList<BossDefinition> All => _all;

        public static BossDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _byId.TryGetValue(id, out var def) ? def : null;
        }

        public static BossDefinition PickBossForSet(int setIndex, int totalSets, ICollection<string> usedBossIds, Random rng)
        {
            rng ??= new Random();
            bool isFinalSet = setIndex >= totalSets - 1;

            if (isFinalSet)
                return GetById(BossIds.HeadlinerFinale);

            var unused = _all
                .Where(b => b.Id != BossIds.HeadlinerFinale && setIndex >= b.MinSetIndex && setIndex <= b.MaxSetIndex && (usedBossIds == null || !usedBossIds.Contains(b.Id)))
                .ToList();

            if (unused.Count == 0)
            {
                unused = _all
                    .Where(b => b.MinSetIndex >= 1 && b.Id != BossIds.HeadlinerFinale && (usedBossIds == null || !usedBossIds.Contains(b.Id)))
                    .ToList();
            }

            if (unused.Count == 0)
            {
                unused = _all
                    .Where(b => b.Id != BossIds.HeadlinerFinale && (usedBossIds == null || !usedBossIds.Contains(b.Id)))
                    .ToList();
            }

            if (unused.Count == 0)
            {
                unused = _all.Where(b => b.Id != BossIds.HeadlinerFinale && setIndex >= b.MinSetIndex && setIndex <= b.MaxSetIndex).ToList();
            }

            if (unused.Count == 0)
                unused = _all.Where(b => b.Id != BossIds.HeadlinerFinale).ToList();

            return unused[rng.Next(unused.Count)];
        }

        /// <summary>
        /// Scales the goal threshold slightly when a Tier 1 boss rolls in Set 2.
        /// </summary>
        public static (float primary, float secondary) GetEffectiveGoals(BossDefinition boss, int setIndex)
        {
            if (boss == null) return (0f, 0f);
            float p = boss.GoalPrimaryThreshold;
            float s = boss.GoalSecondaryThreshold;

            if (boss.Id == BossIds.TurboEncore && setIndex >= 1) p = 4.0f;
            if (boss.Id == BossIds.AllStrumGauntlet && setIndex >= 1) p = 90f;

            return (p, s);
        }
    }
}
