using System.Collections.Generic;
using System.Linq;

namespace YargTourMode.Domain.Pedals
{
    /// <summary>
    /// Authoritative catalog of all passive and consumable pedals (22 passives + 5 consumables).
    /// </summary>
    public static class PedalRegistry
    {
        private static readonly List<PedalDefinition> _all = new List<PedalDefinition>
        {
            // Common Passives (7)
            new PedalDefinition
            {
                Id = PedalIds.GreenOverdrive, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_green_overdrive_name", DescKey = "pedal_green_overdrive_desc", ShortBadge = "GRN+"
            },
            new PedalDefinition
            {
                Id = PedalIds.RedFuzz, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_red_fuzz_name", DescKey = "pedal_red_fuzz_desc", ShortBadge = "RED+"
            },
            new PedalDefinition
            {
                Id = PedalIds.YellowWah, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_yellow_wah_name", DescKey = "pedal_yellow_wah_desc", ShortBadge = "YLW+"
            },
            new PedalDefinition
            {
                Id = PedalIds.BlueChorus, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_blue_chorus_name", DescKey = "pedal_blue_chorus_desc", ShortBadge = "BLU+"
            },
            new PedalDefinition
            {
                Id = PedalIds.OrangeDistortion, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_orange_distortion_name", DescKey = "pedal_orange_distortion_desc", ShortBadge = "ORG+"
            },
            new PedalDefinition
            {
                Id = PedalIds.MercyBuffer, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_mercy_buffer_name", DescKey = "pedal_mercy_buffer_desc", ShortBadge = "MRC"
            },
            new PedalDefinition
            {
                Id = PedalIds.MerchBooth, Kind = PedalKind.Passive, Rarity = PedalRarity.Common,
                NameKey = "pedal_merch_booth_name", DescKey = "pedal_merch_booth_desc", ShortBadge = "MERCH"
            },

            // Rare Passives (9)
            new PedalDefinition
            {
                Id = PedalIds.SpTurboCharger, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_sp_turbo_name", DescKey = "pedal_sp_turbo_desc", ShortBadge = "SP+"
            },
            new PedalDefinition
            {
                Id = PedalIds.SpExtendedSustain, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_sp_delay_name", DescKey = "pedal_sp_delay_desc", ShortBadge = "SP~"
            },
            new PedalDefinition
            {
                Id = PedalIds.HopoShredder, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_hopo_shredder_name", DescKey = "pedal_hopo_shredder_desc", ShortBadge = "HOPO+"
            },
            new PedalDefinition
            {
                Id = PedalIds.ChordHarmonizer, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_chord_harmonizer_name", DescKey = "pedal_chord_harmonizer_desc", ShortBadge = "CHRD+"
            },
            new PedalDefinition
            {
                Id = PedalIds.SustainReverb, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_sustain_reverb_name", DescKey = "pedal_sustain_reverb_desc", ShortBadge = "SUST+"
            },
            new PedalDefinition
            {
                Id = PedalIds.StarMagnet, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_star_magnet_name", DescKey = "pedal_star_magnet_desc", ShortBadge = "STAR+"
            },
            new PedalDefinition
            {
                Id = PedalIds.VipBackstagePass, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_vip_pass_name", DescKey = "pedal_vip_pass_desc", ShortBadge = "VIP"
            },
            new PedalDefinition
            {
                Id = PedalIds.CrowdsurfingTipJar, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_tip_jar_name", DescKey = "pedal_tip_jar_desc", ShortBadge = "TIP$"
            },
            new PedalDefinition
            {
                Id = PedalIds.RecordLabelDeal, Kind = PedalKind.Passive, Rarity = PedalRarity.Rare,
                NameKey = "pedal_record_label_name", DescKey = "pedal_record_label_desc", ShortBadge = "LBL$"
            },

            // Epic Passives (6)
            new PedalDefinition
            {
                Id = PedalIds.OverdriveCap, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_overdrive_cap_name", DescKey = "pedal_overdrive_cap_desc", ShortBadge = "MAX+1"
            },
            new PedalDefinition
            {
                Id = PedalIds.SpMedic, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_sp_medic_name", DescKey = "pedal_sp_medic_desc", ShortBadge = "MED"
            },
            new PedalDefinition
            {
                Id = PedalIds.GlassCannon, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_glass_cannon_name", DescKey = "pedal_glass_cannon_desc", ShortBadge = "GLS"
            },
            new PedalDefinition
            {
                Id = PedalIds.BossSlayer, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_boss_slayer_name", DescKey = "pedal_boss_slayer_desc", ShortBadge = "SLAY"
            },
            new PedalDefinition
            {
                Id = PedalIds.StreakAccelerator, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_streak_accel_name", DescKey = "pedal_streak_accel_desc", ShortBadge = "7x"
            },
            new PedalDefinition
            {
                Id = PedalIds.SelloutHeadliner, Kind = PedalKind.Passive, Rarity = PedalRarity.Epic,
                NameKey = "pedal_sellout_headliner_name", DescKey = "pedal_sellout_headliner_desc", ShortBadge = "CASH%"
            },

            // Consumables (5)
            new PedalDefinition
            {
                Id = PedalIds.ComboShield, Kind = PedalKind.Consumable, Rarity = PedalRarity.Rare,
                Trigger = ConsumableTrigger.Automatic, ShopCost = 400,
                NameKey = "pedal_combo_shield_name", DescKey = "pedal_combo_shield_desc", ShortBadge = "SHLD"
            },
            new PedalDefinition
            {
                Id = PedalIds.SecondChanceEncore, Kind = PedalKind.Consumable, Rarity = PedalRarity.Epic,
                Trigger = ConsumableTrigger.Automatic, ShopCost = 700,
                NameKey = "pedal_encore_name", DescKey = "pedal_encore_desc", ShortBadge = "ENC"
            },
            new PedalDefinition
            {
                Id = PedalIds.EmergencyMedkit, Kind = PedalKind.Consumable, Rarity = PedalRarity.Common,
                Trigger = ConsumableTrigger.Automatic, ShopCost = 250,
                NameKey = "pedal_medkit_name", DescKey = "pedal_medkit_desc", ShortBadge = "AID"
            },
            new PedalDefinition
            {
                Id = PedalIds.OverchargeBattery, Kind = PedalKind.Consumable, Rarity = PedalRarity.Rare,
                Trigger = ConsumableTrigger.PreSong, ShopCost = 400,
                NameKey = "pedal_battery_name", DescKey = "pedal_battery_desc", ShortBadge = "FULLSP"
            },
            new PedalDefinition
            {
                Id = PedalIds.NoiseGate, Kind = PedalKind.Consumable, Rarity = PedalRarity.Epic,
                Trigger = ConsumableTrigger.PreSong, ShopCost = 600, BossOnlyPreSong = true,
                NameKey = "pedal_noise_gate_name", DescKey = "pedal_noise_gate_desc", ShortBadge = "GATE"
            }
        };

        private static readonly Dictionary<string, PedalDefinition> _byId = _all.ToDictionary(p => p.Id);

        public static IReadOnlyList<PedalDefinition> All => _all;

        public static PedalDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _byId.TryGetValue(id, out var def) ? def : null;
        }
    }
}
