namespace YargTourMode.Domain.Bosses
{
    public enum BossModifierKind
    {
        None = 0,
        FixedSpeed = 1,
        Accelerando = 2,
        StageBlackoutTop = 3,
        SpotlightFadeBottom = 4,
        AllStrums = 5,
        NoteShuffle = 6,
        HostileCrowd = 7,
        HeadlinerCombined = 8
    }

    public enum BossGoalKind
    {
        MinStars = 0,
        MinMaxCombo = 1,
        MinAccuracyPercent = 2,
        MinStarsAndAccuracy = 3
    }

    public static class BossIds
    {
        public const string TurboEncore = "turbo_encore";
        public const string StageBlackout = "stage_blackout";
        public const string AllStrumGauntlet = "all_strum_gauntlet";
        public const string Accelerando = "accelerando";
        public const string SpotlightFade = "spotlight_fade";
        public const string ChaosFretboard = "chaos_fretboard";
        public const string HostileCrowd = "hostile_crowd";
        public const string HeadlinerFinale = "headliner_finale";
    }

    public sealed class BossDefinition
    {
        public string Id { get; set; } = string.Empty;
        public int MinSetIndex { get; set; }
        public int MaxSetIndex { get; set; }
        public BossModifierKind ModifierKind { get; set; }
        public float BaseSpeed { get; set; } = 1.0f;
        public float MaxDynamicSpeed { get; set; } = 1.0f;
        public float RockMeterDamageMultiplier { get; set; } = 1.0f;
        public BossGoalKind GoalKind { get; set; }
        public float GoalPrimaryThreshold { get; set; }
        public float GoalSecondaryThreshold { get; set; }
        public string NameKey { get; set; } = string.Empty;
        public string DescKey { get; set; } = string.Empty;
    }
}
