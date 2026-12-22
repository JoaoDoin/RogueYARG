using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using YARG.Assets.Script.Gameplay.Player;
using YARG.Core.Chart;
using YARG.Core.Engine;
using YARG.Core.Engine.Guitar;
using YARG.Core.Engine.Guitar.Engines;
using YARG.Core.Engine.Keys;
using YARG.Core.Input;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.Patches
{
    /// <summary>
    /// Harmony patches on YARG's closed engine types to apply all passive and consumable pedal rules:
    /// note color bonuses, HOPO/chord/sustain bonuses, combo shield, multiplier cap/ramp,
    /// Star Power gain/drain, and Rock Meter damage scaling.
    /// </summary>
    internal static class GuitarEnginePatchState
    {
        // Prevents EngineContainer.AddHappiness from penalizing Rock Meter when Combo Shield absorbed the miss/overstrum
        internal static bool SuppressNextMissHappinessDamage;
    }

    [HarmonyPatch(typeof(BaseEngine), "ResetCombo")]
    internal static class BaseEngineResetComboPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(BaseEngine __instance)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return true;

            // Only shield actual gameplay combo breaks when combo > 0
            if (__instance.BaseStats != null && __instance.BaseStats.Combo > 0)
            {
                if (TourRunManager.PedalRuntime.TryAbsorbComboBreak())
                {
                    GuitarEnginePatchState.SuppressNextMissHappinessDamage = true;
                    TourPlugin.LogDebug($"Combo Shield absorbed combo break! Remaining: {TourRunManager.PedalRuntime.ComboShieldRemaining}");
                    return false;
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(EngineManager.EngineContainer), "AddHappiness")]
    internal static class EngineContainerHappinessPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref float delta)
        {
            if (!TourRunManager.IsTourGameplayActive || delta >= 0f)
                return;

            if (GuitarEnginePatchState.SuppressNextMissHappinessDamage)
            {
                GuitarEnginePatchState.SuppressNextMissHappinessDamage = false;
                delta = 0f;
                return;
            }

            float mult = TourRunManager.PedalRuntime.GetDamageMultiplier(
                TourRunManager.BossTracker.GetRockMeterDamageMultiplier());

            delta *= mult;
        }
    }

    [HarmonyPatch(typeof(GuitarEngine), "AddScore", new[] { typeof(GuitarNote) })]
    internal static class GuitarEngineAddScorePatch
    {
        private static readonly MethodInfo AddScoreIntMethod = AccessTools.Method(
            typeof(BaseEngine<GuitarNote, GuitarEngineParameters, GuitarStats>),
            "AddScore",
            new[] { typeof(int) });

        [HarmonyPrefix]
        private static void Prefix(GuitarEngine __instance, out int __state)
        {
            __state = __instance.BaseStats?.CommittedScore ?? 0;
        }

        [HarmonyPostfix]
        private static void Postfix(GuitarEngine __instance, GuitarNote note, int __state)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance.BaseStats == null || note == null)
                return;

            int baseGained = Math.Max(0, __instance.BaseStats.CommittedScore - __state);
            int colorMask = FiveFretNoteHelper.ExtractColorMask(note);
            bool isHopoOrTap = note.IsHopo || note.IsTap;
            bool isChord = note.IsChord;

            int flatBonus = TourRunManager.PedalRuntime.ComputeNoteBonusPoints(colorMask, isHopoOrTap, isChord);
            float mult = TourRunManager.PedalRuntime.GetScoreMultiplier();
            int extraFromMultiplier = mult > 1.001f ? (int)Math.Round(baseGained * (mult - 1f)) : 0;

            int totalExtra = flatBonus + extraFromMultiplier;
            if (totalExtra > 0 && AddScoreIntMethod != null)
            {
                AddScoreIntMethod.Invoke(__instance, new object[] { totalExtra });
                TourRunManager.PedalRuntime.BonusPointsEarnedThisSong += totalExtra;
            }
        }
    }

    internal static class FiveFretNoteHelper
    {
        public static int ExtractColorMask(GuitarNote note)
        {
            if (note == null) return 0;
            int mask = 0;
            foreach (var n in note.AllNotes)
            {
                int fret = n.Fret;
                if (fret >= (int)FiveFretGuitarFret.Green && fret <= (int)FiveFretGuitarFret.Orange)
                    mask |= 1 << (fret - (int)FiveFretGuitarFret.Green);
            }
            return mask;
        }
    }

    [HarmonyPatch(typeof(FiveLaneKeysEngine), "AddScore", new[] { typeof(GuitarNote) })]
    internal static class FiveLaneKeysAddScorePatch
    {
        private static readonly MethodInfo AddScoreIntMethod = AccessTools.Method(
            typeof(BaseEngine<GuitarNote, KeysEngineParameters, KeysStats>),
            "AddScore",
            new[] { typeof(int) });

        [HarmonyPrefix]
        private static void Prefix(FiveLaneKeysEngine __instance, out int __state)
        {
            __state = __instance.BaseStats?.CommittedScore ?? 0;
        }

        [HarmonyPostfix]
        private static void Postfix(FiveLaneKeysEngine __instance, GuitarNote note, int __state)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance.BaseStats == null || note == null)
                return;

            int baseGained = Math.Max(0, __instance.BaseStats.CommittedScore - __state);
            int colorMask = FiveFretNoteHelper.ExtractColorMask(note);
            int flatBonus = TourRunManager.PedalRuntime.ComputeNoteBonusPoints(colorMask, false, note.IsChord);
            float mult = TourRunManager.PedalRuntime.GetScoreMultiplier();
            int extraFromMultiplier = mult > 1.001f ? (int)Math.Round(baseGained * (mult - 1f)) : 0;

            int totalExtra = flatBonus + extraFromMultiplier;
            if (totalExtra > 0 && AddScoreIntMethod != null)
            {
                AddScoreIntMethod.Invoke(__instance, new object[] { totalExtra });
                TourRunManager.PedalRuntime.BonusPointsEarnedThisSong += totalExtra;
            }
        }
    }

    internal static class TourMultiplierHelper
    {
        private static readonly FieldInfo MaxMultiplierField =
            AccessTools.Field(typeof(BaseEngineParameters), "MaxMultiplier");
        private static readonly ConditionalWeakTable<BaseEngineParameters, object> AppliedParams =
            new ConditionalWeakTable<BaseEngineParameters, object>();

        internal static bool ApplyExtraMaxMultiplier(BaseEngineParameters parameters)
        {
            if (!TourRunManager.IsTourGameplayActive || parameters == null || MaxMultiplierField == null)
                return false;

            int extra = TourRunManager.PedalRuntime.GetExtraMaxMultiplier();
            if (extra <= 0 || AppliedParams.TryGetValue(parameters, out _))
                return false;

            int target = parameters.MaxMultiplier + extra;
            try
            {
                MaxMultiplierField.SetValue(parameters, target);
            }
            catch (Exception ex)
            {
                TourPlugin.LogWarning($"Failed to update BaseParameters.MaxMultiplier: {ex.Message}");
                return false;
            }

            if (parameters.MaxMultiplier != target)
                return false;

            AppliedParams.Add(parameters, new object());
            TourPlugin.LogDebug($"Applied OverdriveCap: BaseParameters.MaxMultiplier -> {target}");
            return true;
        }

        internal static bool IsApplied(BaseEngineParameters parameters) =>
            parameters != null && AppliedParams.TryGetValue(parameters, out _);

        internal static int GetEffectiveMaxMultiplier(BaseEngineParameters parameters)
        {
            if (parameters == null)
                return 4;

            return IsApplied(parameters)
                ? parameters.MaxMultiplier
                : parameters.MaxMultiplier + TourRunManager.PedalRuntime.GetExtraMaxMultiplier();
        }
    }

    [HarmonyPatch(typeof(FiveFretGuitarPlayer), "CreateEngine")]
    internal static class FiveFretCreateEnginePatch
    {
        [HarmonyPostfix]
        private static void Postfix(GuitarEngine __result)
        {
            TourMultiplierHelper.ApplyExtraMaxMultiplier(__result?.BaseParameters);
        }
    }

    [HarmonyPatch(typeof(FiveLaneKeysPlayer), "CreateEngine")]
    internal static class FiveLaneKeysCreateEnginePatch
    {
        [HarmonyPostfix]
        private static void Postfix(FiveLaneKeysEngine __result)
        {
            TourMultiplierHelper.ApplyExtraMaxMultiplier(__result?.BaseParameters);
        }
    }

    [HarmonyPatch(typeof(BaseEngine), "UpdateMultiplier")]
    internal static class BaseEngineUpdateMultiplierPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BaseEngine __instance)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance?.BaseStats == null || __instance.BaseParameters == null)
                return;

            int step = TourRunManager.PedalRuntime.GetNotesPerMultiplierStep();
            int extraMult = TourRunManager.PedalRuntime.GetExtraMaxMultiplier();
            bool alreadyApplied = TourMultiplierHelper.IsApplied(__instance.BaseParameters);

            if (step == 10 && (extraMult == 0 || alreadyApplied))
                return;

            int maxMult = TourMultiplierHelper.GetEffectiveMaxMultiplier(__instance.BaseParameters);
            int baseMult = Math.Min(maxMult, 1 + (__instance.BaseStats.Combo / step));
            __instance.BaseStats.ScoreMultiplier = __instance.BaseStats.IsStarPowerActive
                ? baseMult * 2
                : baseMult;
        }
    }

    [HarmonyPatch(typeof(ComboMeter), "SetCombo")]
    internal static class ComboMeterSetComboPatch
    {
        private static readonly FieldInfo ComboTextCacheField =
            AccessTools.Field(typeof(ComboMeter), "_textCache");
        private static readonly FieldInfo ComboMultiplierTextField =
            AccessTools.Field(typeof(ComboMeter), "_multiplierText");

        [HarmonyPrefix]
        private static void Prefix(ComboMeter __instance, int displayMultiplier, ref int combo, bool codaStarted)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance == null || codaStarted)
                return;

            combo = TourRunManager.PedalRuntime.MapComboForVisualMeter(combo);

            if (displayMultiplier <= 1)
                return;

            int idx = displayMultiplier - 2;
            var cache = ComboTextCacheField?.GetValue(__instance) as TextMeshPro[];
            if (cache != null && idx < cache.Length && cache[idx] != null)
                return;

            TextMeshPro template = ComboMultiplierTextField?.GetValue(__instance) as TextMeshPro;
            if (template == null && cache != null)
            {
                for (int i = 0; i < cache.Length; i++)
                {
                    if (cache[i] != null)
                    {
                        template = cache[i];
                        break;
                    }
                }
            }

            if (template == null)
                return;

            if (cache == null || idx >= cache.Length)
            {
                var newCache = new TextMeshPro[idx + 1];
                if (cache != null)
                    Array.Copy(cache, newCache, cache.Length);
                cache = newCache;
                ComboTextCacheField?.SetValue(__instance, cache);
            }

            var clone = UnityEngine.Object.Instantiate(template, template.transform.parent);
            clone.text = $"{displayMultiplier}<sub>x</sub>";
            clone.enabled = false;
            cache[idx] = clone;
        }
    }

    [HarmonyPatch]
    internal static class GuitarSustainPointsPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, GuitarEngineParameters, GuitarStats>),
            "CalculateSustainPoints");

        [HarmonyPostfix]
        private static void Postfix(ref double __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result <= 0.0)
                return;

            float mult = TourRunManager.PedalRuntime.GetScoreMultiplier();
            if (TourRunManager.PedalRuntime.HasPassive(PedalIds.SustainReverb))
                mult *= 1.50f;

            __result *= mult;
        }
    }

    [HarmonyPatch]
    internal static class KeysSustainPointsPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, KeysEngineParameters, KeysStats>),
            "CalculateSustainPoints");

        [HarmonyPostfix]
        private static void Postfix(ref double __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result <= 0.0)
                return;

            float mult = TourRunManager.PedalRuntime.GetScoreMultiplier();
            if (TourRunManager.PedalRuntime.HasPassive(PedalIds.SustainReverb))
                mult *= 1.50f;

            __result *= mult;
        }
    }

    [HarmonyPatch(typeof(BaseEngine), "GainStarPower", new[] { typeof(uint) })]
    internal static class BaseEngineGainStarPowerPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ref uint ticks)
        {
            if (!TourRunManager.IsTourGameplayActive || ticks == 0)
                return;

            float mult = TourRunManager.PedalRuntime.GetStarPowerGainMultiplier();
            if (mult > 1.001f)
                ticks = (uint)Math.Max(1, Math.Round(ticks * mult));
        }
    }

    [HarmonyPatch]
    internal static class GuitarStarPowerGainPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, GuitarEngineParameters, GuitarStats>),
            "CalculateStarPowerGain");

        [HarmonyPostfix]
        private static void Postfix(ref uint __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result == 0)
                return;

            float mult = TourRunManager.PedalRuntime.GetStarPowerGainMultiplier();
            if (mult > 1.001f)
                __result = (uint)Math.Max(1, Math.Round(__result * mult));
        }
    }

    [HarmonyPatch]
    internal static class GuitarStarPowerDrainPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, GuitarEngineParameters, GuitarStats>),
            "CalculateStarPowerDrain");

        [HarmonyPostfix]
        private static void Postfix(ref uint __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result == 0)
                return;

            float mult = TourRunManager.PedalRuntime.GetStarPowerDrainMultiplier();
            if (mult < 0.999f)
                __result = (uint)Math.Max(1, Math.Round(__result * mult));
        }
    }

    [HarmonyPatch]
    internal static class KeysStarPowerGainPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, KeysEngineParameters, KeysStats>),
            "CalculateStarPowerGain");

        [HarmonyPostfix]
        private static void Postfix(ref uint __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result == 0)
                return;

            float mult = TourRunManager.PedalRuntime.GetStarPowerGainMultiplier();
            if (mult > 1.001f)
                __result = (uint)Math.Max(1, Math.Round(__result * mult));
        }
    }

    [HarmonyPatch]
    internal static class KeysStarPowerDrainPatch
    {
        private static MethodBase TargetMethod() => AccessTools.Method(
            typeof(BaseEngine<GuitarNote, KeysEngineParameters, KeysStats>),
            "CalculateStarPowerDrain");

        [HarmonyPostfix]
        private static void Postfix(ref uint __result)
        {
            if (!TourRunManager.IsTourGameplayActive || __result == 0)
                return;

            float mult = TourRunManager.PedalRuntime.GetStarPowerDrainMultiplier();
            if (mult < 0.999f)
                __result = (uint)Math.Max(1, Math.Round(__result * mult));
        }
    }

    [HarmonyPatch(typeof(YargFiveFretGuitarEngine), "MutateStateWithInput")]
    internal static class FiveFretAutoStrummingPatch
    {
        private static readonly AccessTools.FieldRef<GuitarEngine, bool> HasFrettedRef =
            AccessTools.FieldRefAccess<GuitarEngine, bool>("HasFretted");
        private static readonly AccessTools.FieldRef<GuitarEngine, bool> IsFretPressRef =
            AccessTools.FieldRefAccess<GuitarEngine, bool>("IsFretPress");
        private static readonly AccessTools.FieldRef<GuitarEngine, bool> HasStrummedRef =
            AccessTools.FieldRefAccess<GuitarEngine, bool>("HasStrummed");
        private static readonly AccessTools.FieldRef<GuitarEngine, EngineTimer> StrumLeniencyTimerRef =
            AccessTools.FieldRefAccess<GuitarEngine, EngineTimer>("StrumLeniencyTimer");
        private static readonly AccessTools.FieldRef<GuitarEngine, EngineTimer> HopoLeniencyTimerRef =
            AccessTools.FieldRefAccess<GuitarEngine, EngineTimer>("HopoLeniencyTimer");

        [HarmonyPostfix]
        private static void Postfix(YargFiveFretGuitarEngine __instance, GameInput gameInput)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance == null || !gameInput.Button)
                return;

            bool isFretPress = HasFrettedRef(__instance) && IsFretPressRef(__instance);
            ref bool hasStrummed = ref HasStrummedRef(__instance);
            ref EngineTimer strumTimer = ref StrumLeniencyTimerRef(__instance);

            if (!TourSettingsRules.ShouldTriggerAutoStrum(
                TourRunManager.IsAutoStrummingEnabled,
                isFretPress,
                hasStrummed,
                strumTimer.IsActive))
            {
                return;
            }

            // Clear active HOPO leniency timer so a strum note right after a HOPO is never swallowed.
            ref EngineTimer hopoTimer = ref HopoLeniencyTimerRef(__instance);
            if (hopoTimer.IsActive)
                hopoTimer.Disable(__instance.CurrentTime, false);

            hasStrummed = true;
        }
    }

    [HarmonyPatch(typeof(EngineManager), "GetUnisonPhrases")]
    internal static class EngineManagerGetUnisonPhrasesPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ref List<Phrase> __result)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return true;

            __result = new List<Phrase>();
            return false;
        }
    }

    [HarmonyPatch(typeof(BaseEngine), "AwardUnisonBonus")]
    internal static class BaseEngineAwardUnisonBonusPatch
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            return !TourRunManager.IsTourGameplayActive;
        }
    }
}
