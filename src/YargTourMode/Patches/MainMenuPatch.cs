using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG;
using YARG.Menu.Main;
using YARG.Menu.Navigation;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Localization;
using YargTourMode.UI;

namespace YargTourMode.Patches
{
    [HarmonyPatch(typeof(MainMenu))]
    internal static class MainMenuPatch
    {
        private const string TourButtonName = "TourModeButton";
        private static readonly FieldInfo NavButtonOnClickField =
            AccessTools.Field(typeof(NavigatableButton), "_onClick");
        private static readonly MethodInfo NavGroupInternalAddMethod =
            AccessTools.Method(typeof(NavigationGroup), "_AddNavigatable");
        private static readonly FieldInfo NavGroupNavigatablesField =
            AccessTools.Field(typeof(NavigationGroup), "_navigatables");
        private static readonly PropertyInfo NavGroupSelectedIndexProp =
            AccessTools.Property(typeof(NavigationGroup), "SelectedIndex");

        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        private static void StartPostfix(MainMenu __instance)
        {
            TryInjectTourButton(__instance);
        }

        [HarmonyPatch("OnEnable")]
        [HarmonyPostfix]
        private static void OnEnablePostfix(MainMenu __instance)
        {
            TryInjectTourButton(__instance);

            if (GlobalVariables.Instance != null &&
                GlobalVariables.Instance.CurrentScene == SceneIndex.Menu &&
                TourRunManager.CurrentUiPhase != TourPhase.Idle &&
                TourRunManager.CurrentUiPhase != TourPhase.InGameplay)
            {
                TourUiManager.OpenForCurrentPhaseDeferred();
            }
        }

        private static void TryInjectTourButton(MainMenu menu)
        {
            if (menu == null) return;

            try
            {
                var existing = menu.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == TourButtonName);

                Transform templateTransform = FindTemplateTransform(menu);

                if (existing != null)
                {
                    UpdateButtonText(existing.gameObject);
                    var existingNav = existing.GetComponent<NavigatableBehaviour>();
                    if (existingNav != null && templateTransform != null)
                    {
                        var existingGroup = templateTransform.GetComponentInParent<NavigationGroup>();
                        PositionAfterTemplateInNavGroup(existingGroup, templateTransform.GetComponent<NavigatableBehaviour>(), existingNav);
                    }
                    return;
                }

                if (templateTransform == null)
                {
                    TourPlugin.LogWarning("Could not find a template button in MainMenu. Use F9 fallback.");
                    return;
                }

                var clone = UnityEngine.Object.Instantiate(templateTransform.gameObject, templateTransform.parent);
                clone.name = TourButtonName;
                clone.transform.SetSiblingIndex(templateTransform.GetSiblingIndex() + 1);

                // Remove any localization component on cloned TMP_Text so YARG doesn't overwrite our label
                foreach (var locComp in clone.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (locComp != null && locComp.GetType().Name.Contains("Localize"))
                        UnityEngine.Object.DestroyImmediate(locComp);
                }

                UpdateButtonText(clone);

                // Replace the UnityEvent instances completely so serialized persistent Inspector listeners
                // (e.g. MainMenu.QuickPlay) do NOT fire behind the Tour Mode overlay!
                var navBtn = clone.GetComponent<NavigatableButton>();
                if (navBtn != null)
                {
                    if (NavButtonOnClickField != null)
                        NavButtonOnClickField.SetValue(navBtn, new Button.ButtonClickedEvent());
                    else
                        navBtn.RemoveOnClickListeners();

                    navBtn.SetOnClickEvent(OnTourModeClicked);

                    var navGroup = templateTransform.GetComponentInParent<NavigationGroup>();
                    if (navGroup != null)
                    {
                        if (NavGroupInternalAddMethod != null)
                            NavGroupInternalAddMethod.Invoke(navGroup, new object[] { navBtn });
                        else
                            navGroup.AddNavigatable(navBtn);

                        PositionAfterTemplateInNavGroup(navGroup, templateTransform.GetComponent<NavigatableBehaviour>(), navBtn);
                    }
                }

                var uBtn = clone.GetComponent<Button>();
                if (uBtn != null)
                {
                    uBtn.onClick = new Button.ButtonClickedEvent();
                    uBtn.onClick.AddListener(OnTourModeClicked);
                }

                TourPlugin.LogInfo("Injected Tour Mode button into MainMenu.");
            }
            catch (Exception ex)
            {
                TourPlugin.LogError($"Failed to inject MainMenu button: {ex}");
            }
        }

        private static Transform FindTemplateTransform(MainMenu menu)
        {
            var navButtons = menu.GetComponentsInChildren<NavigatableButton>(true);
            foreach (var nb in navButtons)
            {
                if (nb == null || nb.name == TourButtonName) continue;
                var label = nb.GetComponentInChildren<TMP_Text>(true)?.text ?? string.Empty;
                if (nb.name.IndexOf("QuickPlay", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    label.IndexOf("Quickplay", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    label.IndexOf("Play", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return nb.transform;
                }
            }

            var firstNav = navButtons.FirstOrDefault(nb => nb != null && nb.name != TourButtonName);
            if (firstNav != null)
                return firstNav.transform;

            var firstBtn = menu.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b => b != null && b.name != TourButtonName);
            return firstBtn != null ? firstBtn.transform : null;
        }

        private static void PositionAfterTemplateInNavGroup(
            NavigationGroup navGroup,
            NavigatableBehaviour templateNav,
            NavigatableBehaviour tourNav)
        {
            if (navGroup == null || templateNav == null || tourNav == null || NavGroupNavigatablesField == null)
                return;

            var list = NavGroupNavigatablesField.GetValue(navGroup) as List<NavigatableBehaviour>;
            if (list == null)
                return;

            int templateIdx = list.IndexOf(templateNav);
            int currentIdx = list.IndexOf(tourNav);
            if (templateIdx < 0 || currentIdx < 0)
                return;

            int targetIdx = templateIdx + 1;
            if (currentIdx == targetIdx)
                return;

            list.RemoveAt(currentIdx);
            if (currentIdx < targetIdx)
                targetIdx--;
            list.Insert(targetIdx, tourNav);

            if (navGroup.SelectedIndex.HasValue && NavGroupSelectedIndexProp != null)
            {
                int selected = navGroup.SelectedIndex.Value;
                if (selected == currentIdx)
                    NavGroupSelectedIndexProp.SetValue(navGroup, targetIdx);
                else if (selected >= targetIdx && currentIdx > selected)
                    NavGroupSelectedIndexProp.SetValue(navGroup, selected + 1);
            }
        }

        private static void UpdateButtonText(GameObject buttonObj)
        {
            var tmp = buttonObj.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
                tmp.text = TourLoc.Get("menu_button_tour");
        }

        private static void OnTourModeClicked()
        {
            TourUiManager.OpenTourEntry();
        }
    }
}
