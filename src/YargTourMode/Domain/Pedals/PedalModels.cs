namespace YargTourMode.Domain.Pedals
{
    public enum PedalKind
    {
        Passive = 0,
        Consumable = 1
    }

    public enum PedalRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2
    }

    public enum ConsumableTrigger
    {
        None = 0,
        Automatic = 1,
        PreSong = 2
    }

    public static class PedalIds
    {
        // Passives - Common (7)
        public const string GreenOverdrive = "green_overdrive";
        public const string RedFuzz = "red_fuzz";
        public const string YellowWah = "yellow_wah";
        public const string BlueChorus = "blue_chorus";
        public const string OrangeDistortion = "orange_distortion";
        public const string MercyBuffer = "mercy_buffer";
        public const string MerchBooth = "merch_booth";

        // Passives - Rare (9)
        public const string SpTurboCharger = "sp_turbo_charger";
        public const string SpExtendedSustain = "sp_extended_sustain";
        public const string HopoShredder = "hopo_shredder";
        public const string ChordHarmonizer = "chord_harmonizer";
        public const string SustainReverb = "sustain_reverb";
        public const string StarMagnet = "star_magnet";
        public const string VipBackstagePass = "vip_backstage_pass";
        public const string CrowdsurfingTipJar = "crowdsurfing_tip_jar";
        public const string RecordLabelDeal = "record_label_deal";

        // Passives - Epic (6)
        public const string OverdriveCap = "overdrive_cap";
        public const string SpMedic = "sp_medic";
        public const string GlassCannon = "glass_cannon";
        public const string BossSlayer = "boss_slayer";
        public const string StreakAccelerator = "streak_accelerator";
        public const string SelloutHeadliner = "sellout_headliner";

        // Consumables (5)
        public const string ComboShield = "combo_shield";
        public const string SecondChanceEncore = "second_chance_encore";
        public const string EmergencyMedkit = "emergency_medkit";
        public const string OverchargeBattery = "overcharge_battery";
        public const string NoiseGate = "noise_gate";
    }

    public sealed class PedalDefinition
    {
        public string Id { get; set; } = string.Empty;
        public PedalKind Kind { get; set; }
        public PedalRarity Rarity { get; set; }
        public ConsumableTrigger Trigger { get; set; } = ConsumableTrigger.None;
        public int ShopCost { get; set; }
        public string NameKey { get; set; } = string.Empty;
        public string DescKey { get; set; } = string.Empty;
        public string ShortBadge { get; set; } = string.Empty;
        public bool BossOnlyPreSong { get; set; }
    }
}
