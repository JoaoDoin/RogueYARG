using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Localization;
using YargTourMode.UI.Views;

namespace YargTourMode.UI
{
    /// <summary>
    /// Persistent DontDestroyOnLoad uGUI host that manages all Tour Mode menu overlays.
    /// </summary>
    public sealed class TourUiManager : MonoBehaviour
    {
        private static TourUiManager _instance;

        private GameObject _backdrop;
        private TextMeshProUGUI _footerHints;
        private GameObject _abandonModal;
        private GameObject _gameplayQuitModal;
        private TextMeshProUGUI _gameplayQuitDesc;
        private Action _pendingGameplayQuitConfirm;
        private float _gameplayModalAcceptAfter;
        private RunSetupView _setupView;
        private SongDraftView _draftView;
        private PedalShopView _shopView;
        private SongResultView _resultView;
        private RunHistoryView _historyView;
        private TourSettingsView _settingsView;
        private static TourPhase _settingsReturnPhase = TourPhase.RunSetup;

        public static bool IsOpen => _instance != null && _instance._backdrop != null && _instance._backdrop.activeSelf;

        public static void EnsureInitialized()
        {
            if (_instance != null) return;

            var rootObj = new GameObject("YargTourMode_UI");
            DontDestroyOnLoad(rootObj);
            _instance = rootObj.AddComponent<TourUiManager>();
            _instance.BuildCanvas();
            _instance.HideOverlayInternal();
        }

        private void BuildCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10000;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            _backdrop = TourUiTheme.CreatePanel(transform, "TourBackdrop", TourUiTheme.Backdrop).gameObject;
            TourUiTheme.StretchFull(_backdrop.GetComponent<RectTransform>());

            var mainWindow = TourUiTheme.CreatePanel(_backdrop.transform, "TourWindow", TourUiTheme.PanelBg);
            mainWindow.anchorMin = new Vector2(0.06f, 0.06f);
            mainWindow.anchorMax = new Vector2(0.94f, 0.94f);
            mainWindow.offsetMin = Vector2.zero;
            mainWindow.offsetMax = Vector2.zero;
            mainWindow.gameObject.AddComponent<RectMask2D>();
            TourUiTheme.AddOutline(mainWindow.gameObject, TourUiTheme.AccentCyan, 2f);

            var contentArea = new GameObject("ContentArea", typeof(RectTransform), typeof(RectMask2D));
            contentArea.transform.SetParent(mainWindow, false);
            var contentRt = (RectTransform)contentArea.transform;
            contentRt.anchorMin = new Vector2(0f, 0.06f);
            contentRt.anchorMax = Vector2.one;
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var footerBar = TourUiTheme.CreatePanel(mainWindow, "FooterHintsBar", new Color(0.05f, 0.07f, 0.11f, 0.95f));
            footerBar.anchorMin = Vector2.zero;
            footerBar.anchorMax = new Vector2(1f, 0.06f);
            footerBar.offsetMin = Vector2.zero;
            footerBar.offsetMax = Vector2.zero;

            _footerHints = TourUiTheme.CreateText(footerBar, "Hints", "", 15f, TourUiTheme.TextMuted, TextAlignmentOptions.Center);
            TourUiTheme.StretchFull(_footerHints.rectTransform, 6f);

            _setupView = new RunSetupView();
            _setupView.Build(contentRt);

            _draftView = new SongDraftView();
            _draftView.Build(contentRt);

            _shopView = new PedalShopView();
            _shopView.Build(contentRt);

            _resultView = new SongResultView();
            _resultView.Build(contentRt);

            _historyView = new RunHistoryView();
            _historyView.Build(contentRt);

            _settingsView = new TourSettingsView();
            _settingsView.Build(contentRt);

            _abandonModal = BuildConfirmationModal(
                mainWindow,
                "AbandonTourModal",
                TourLoc.Get("abandon_confirm_desc"),
                ConfirmAbandonTour,
                CancelAbandonModal,
                out _);

            _gameplayQuitModal = BuildConfirmationModal(
                transform,
                "GameplayQuitModal",
                TourLoc.Get("abandon_gameplay_desc"),
                OnGameplayQuitConfirmed,
                CloseGameplayQuitConfirm,
                out _gameplayQuitDesc);

            TourNavigationHelper.SetGlobalOrangeHandler(RequestAbandonTour);
        }

        private static GameObject BuildConfirmationModal(
            Transform parent,
            string name,
            string initialDescription,
            Action onConfirm,
            Action onCancel,
            out TextMeshProUGUI descLabel)
        {
            var overlay = TourUiTheme.CreatePanel(parent, name, new Color(0.02f, 0.03f, 0.06f, 0.84f));
            TourUiTheme.StretchFull(overlay);
            overlay.GetComponent<Image>().raycastTarget = true;

            var dialog = TourUiTheme.CreatePanel(overlay, "DialogBox", TourUiTheme.PanelBg);
            dialog.anchorMin = new Vector2(0.5f, 0.5f);
            dialog.anchorMax = new Vector2(0.5f, 0.5f);
            dialog.pivot = new Vector2(0.5f, 0.5f);
            dialog.sizeDelta = new Vector2(700f, 300f);
            TourUiTheme.AddOutline(dialog.gameObject, TourUiTheme.BossRed, 2.5f);
            TourUiTheme.AddVLayout(dialog.gameObject, 16f, new RectOffset(32, 32, 26, 24));

            var title = TourUiTheme.CreateText(
                dialog,
                "Title",
                TourLoc.Get("abandon_confirm_title"),
                28f,
                TourUiTheme.BossRed,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            TourUiTheme.AddLayout(title.gameObject, minH: 38f, prefH: 38f);

            descLabel = TourUiTheme.CreateText(
                dialog,
                "Description",
                initialDescription,
                19f,
                TourUiTheme.TextPrimary,
                TextAlignmentOptions.Center,
                FontStyles.Normal);
            TourUiTheme.AddLayout(descLabel.gameObject, minH: 72f, prefH: 80f);

            TourUiTheme.AddFlexibleSpacer(dialog);

            var btnRow = new GameObject("Buttons", typeof(RectTransform));
            btnRow.transform.SetParent(dialog, false);
            TourUiTheme.AddHLayout(btnRow, 18f);
            TourUiTheme.AddLayout(btnRow, minH: 56f, prefH: 56f);

            TourUiTheme.CreateButton(
                btnRow.transform,
                "ConfirmBtn",
                TourLoc.Get("abandon_confirm_yes"),
                TourUiTheme.ButtonDangerBg,
                onConfirm,
                20f);

            TourUiTheme.CreateButton(
                btnRow.transform,
                "CancelBtn",
                TourLoc.Get("abandon_confirm_no"),
                TourUiTheme.ButtonBg,
                onCancel,
                20f);

            var go = overlay.gameObject;
            go.SetActive(false);
            return go;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame &&
                _gameplayQuitModal != null && _gameplayQuitModal.activeSelf)
            {
                CloseGameplayQuitConfirm();
                return;
            }

            if (!IsOpen) return;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_abandonModal != null && _abandonModal.activeSelf)
                {
                    CancelAbandonModal();
                    return;
                }

                if (TourRunManager.CurrentUiPhase == TourPhase.Settings)
                    CloseSettings();
                else if (TourRunManager.CurrentUiPhase == TourPhase.RunHistory)
                    ShowPhase(TourPhase.RunSetup);
                else if (TourRunManager.CurrentUiPhase == TourPhase.RunSetup ||
                         TourRunManager.CurrentUiPhase == TourPhase.SongDraft)
                    CloseMenu();
            }
        }

        public static void OpenTourEntry()
        {
            EnsureInitialized();
            if (TourRunManager.ActiveRun != null &&
                TourRunManager.ActiveRun.Phase != TourPhase.Idle &&
                TourRunManager.ActiveRun.Phase != TourPhase.InGameplay)
            {
                TourRunManager.CurrentUiPhase = TourRunManager.ActiveRun.Phase;
            }
            else
            {
                TourRunManager.CurrentUiPhase = TourPhase.RunSetup;
            }

            OpenForCurrentPhase();
        }

        public static void ToggleFromMainMenu()
        {
            if (IsOpen) CloseMenu();
            else OpenTourEntry();
        }

        public static void OpenForCurrentPhase()
        {
            EnsureInitialized();
            ShowPhase(TourRunManager.CurrentUiPhase == TourPhase.Idle ? TourPhase.RunSetup : TourRunManager.CurrentUiPhase);
        }

        public static void OpenForCurrentPhaseDeferred()
        {
            EnsureInitialized();
            _instance.StartCoroutine(_instance.OpenNextFrameCoroutine());
        }

        private IEnumerator OpenNextFrameCoroutine()
        {
            yield return null;
            OpenForCurrentPhase();
        }

        public static void ShowPhase(TourPhase phase)
        {
            EnsureInitialized();
            CancelAbandonModal();
            TourRunManager.CurrentUiPhase = phase;
            _instance._backdrop.SetActive(true);

            _instance._setupView.Hide();
            _instance._draftView.Hide();
            _instance._shopView.Hide();
            _instance._resultView.Hide();
            _instance._historyView.Hide();
            _instance._settingsView.Hide();

            switch (phase)
            {
                case TourPhase.RunSetup:
                    _instance._setupView.Show();
                    break;
                case TourPhase.SongDraft:
                    _instance._draftView.Show();
                    break;
                case TourPhase.PedalShop:
                    _instance._shopView.Show();
                    break;
                case TourPhase.SongResult:
                case TourPhase.RunVictory:
                case TourPhase.RunGameOver:
                    _instance._resultView.Show();
                    break;
                case TourPhase.RunHistory:
                    _instance._historyView.Show();
                    break;
                case TourPhase.Settings:
                    _instance._settingsView.Show();
                    break;
                default:
                    _instance._setupView.Show();
                    break;
            }

            string hints =
                $"<color=#22C55E>[GREEN]</color> {TourLoc.Get("nav_confirm")}   •   " +
                $"<color=#EF4444>[RED]</color> {TourLoc.Get("nav_back")}   •   " +
                $"<color=#EAB308>[YELLOW]</color> {TourLoc.Get("nav_reroll")}   •   " +
                $"<color=#3B82F6>[BLUE]</color> {TourLoc.Get("nav_manage")}";

            if (CanAbandonTour())
                hints += $"   •   <color=#F97316>[ORANGE]</color> {TourLoc.Get("nav_abandon")}";

            _instance._footerHints.text = hints;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_instance._backdrop.transform);
        }

        public static bool CanAbandonTour()
        {
            if (TourRunManager.CurrentUiPhase == TourPhase.RunVictory ||
                TourRunManager.CurrentUiPhase == TourPhase.RunGameOver)
            {
                return false;
            }

            var active = TourRunManager.ActiveRun;
            if (active != null &&
                active.Phase != TourPhase.Idle &&
                active.Phase != TourPhase.RunVictory &&
                active.Phase != TourPhase.RunGameOver)
            {
                return true;
            }

            return TourRunManager.HasSavedRun();
        }

        public static void RequestAbandonTour()
        {
            if (_instance == null || !IsOpen || !CanAbandonTour())
                return;

            if (_instance._abandonModal != null && _instance._abandonModal.activeSelf)
                return;

            if (_instance._abandonModal != null)
            {
                _instance._abandonModal.SetActive(true);
                _instance._abandonModal.transform.SetAsLastSibling();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_instance._abandonModal.transform);
            }

            TourNavigationHelper.PushModal(ConfirmAbandonTour, CancelAbandonModal);
        }

        private static void ConfirmAbandonTour()
        {
            CancelAbandonModal();
            SongPreviewPlayer.Stop();
            TourRunManager.AbandonSavedRun();
            ShowPhase(TourPhase.RunSetup);
        }

        private static void CancelAbandonModal()
        {
            if (_instance != null && _instance._abandonModal != null)
                _instance._abandonModal.SetActive(false);

            TourNavigationHelper.PopModal();
        }

        public static void ShowGameplayQuitConfirm(Action onConfirm)
        {
            EnsureInitialized();
            if (_instance._gameplayQuitModal != null && _instance._gameplayQuitModal.activeSelf)
                return;

            _instance._pendingGameplayQuitConfirm = onConfirm;
            if (_instance._gameplayQuitDesc != null)
            {
                _instance._gameplayQuitDesc.text = TourLoc.Get(
                    TourRunManager.IsDevMode ? "abandon_gameplay_desc_dev" : "abandon_gameplay_desc");
            }

            _instance._gameplayModalAcceptAfter = Time.unscaledTime + 0.15f;

            if (_instance._gameplayQuitModal != null)
            {
                _instance._gameplayQuitModal.SetActive(true);
                _instance._gameplayQuitModal.transform.SetAsLastSibling();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_instance._gameplayQuitModal.transform);
            }

            TourNavigationHelper.PushModal(OnGameplayQuitConfirmed, CloseGameplayQuitConfirm);
        }

        public static void CloseGameplayQuitConfirm()
        {
            if (_instance == null)
                return;

            bool wasOpen = _instance._gameplayQuitModal != null && _instance._gameplayQuitModal.activeSelf;
            if (_instance._gameplayQuitModal != null)
                _instance._gameplayQuitModal.SetActive(false);

            _instance._pendingGameplayQuitConfirm = null;

            if (wasOpen)
                TourNavigationHelper.PopIfPushed();
        }

        private static void OnGameplayQuitConfirmed()
        {
            if (_instance == null || Time.unscaledTime < _instance._gameplayModalAcceptAfter)
                return;

            var cb = _instance._pendingGameplayQuitConfirm;
            CloseGameplayQuitConfirm();
            cb?.Invoke();
        }

        public static void OpenSettings(TourPhase returnPhase = TourPhase.RunSetup)
        {
            _settingsReturnPhase = returnPhase == TourPhase.Settings ? TourPhase.RunSetup : returnPhase;
            ShowPhase(TourPhase.Settings);
        }

        public static void CloseSettings()
        {
            ShowPhase(_settingsReturnPhase == TourPhase.Settings ? TourPhase.RunSetup : _settingsReturnPhase);
        }

        public static void HideOverlayOnly()
        {
            SongPreviewPlayer.Stop();
            if (_instance != null)
                _instance.HideOverlayInternal();
        }

        public static void CloseMenu()
        {
            SongPreviewPlayer.Stop();
            TourRunManager.CurrentUiPhase = TourPhase.Idle;
            if (_instance != null)
                _instance.HideOverlayInternal();
            TourNavigationHelper.PopIfPushed();
        }

        private void HideOverlayInternal()
        {
            CloseGameplayQuitConfirm();
            CancelAbandonModal();
            if (_backdrop != null) _backdrop.SetActive(false);
            _setupView?.Hide();
            _draftView?.Hide();
            _shopView?.Hide();
            _resultView?.Hide();
            _historyView?.Hide();
            _settingsView?.Hide();
        }
    }
}
