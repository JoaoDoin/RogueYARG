using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class SongResultView
    {
        private TextMeshProUGUI _bannerText;
        private TextMeshProUGUI _songTitleText;
        private TextMeshProUGUI _statsText;
        private RectTransform _receiptCard;
        private TextMeshProUGUI _receiptText;
        private TextMeshProUGUI _payoutText;
        private TextMeshProUGUI _summaryText;
        private Button _primaryBtn;
        private TextMeshProUGUI _primaryBtnLabel;

        public GameObject Root { get; private set; }

        public void Build(Transform parent)
        {
            Root = new GameObject("SongResultView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 16f, new RectOffset(48, 48, 34, 28));

            _bannerText = TourUiTheme.CreateText(Root.transform, "Banner", "", 36f, TourUiTheme.SuccessGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.AddLayout(_bannerText.gameObject, minH: 52f, prefH: 52f);

            _songTitleText = TourUiTheme.CreateText(Root.transform, "SongTitle", "", 24f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.AddLayout(_songTitleText.gameObject, minH: 34f, prefH: 34f);

            var bodyRow = new GameObject("BodyRow", typeof(RectTransform));
            bodyRow.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(bodyRow, 20f);
            TourUiTheme.AddLayout(bodyRow, minH: 210f, flexH: 1f);

            var statsCard = TourUiTheme.CreatePanel(bodyRow.transform, "StatsCard", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(statsCard.gameObject, flexW: 1f, flexH: 1f);
            TourUiTheme.AddOutline(statsCard.gameObject, TourUiTheme.AccentCyan, 1.5f);

            _statsText = TourUiTheme.CreateText(statsCard, "StatsText", "", 21f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center);
            TourUiTheme.StretchFull(_statsText.rectTransform, 18f);

            _receiptCard = TourUiTheme.CreatePanel(bodyRow.transform, "ReceiptCard", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(_receiptCard.gameObject, flexW: 1.15f, flexH: 1f);
            TourUiTheme.AddOutline(_receiptCard.gameObject, TourUiTheme.SuccessGreen, 1.5f);

            _receiptText = TourUiTheme.CreateText(_receiptCard, "ReceiptText", "", 20f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left);
            TourUiTheme.StretchFull(_receiptText.rectTransform, 18f);

            _payoutText = TourUiTheme.CreateText(Root.transform, "PayoutEarned", "", 28f, TourUiTheme.SuccessGreen, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.AddLayout(_payoutText.gameObject, minH: 40f, prefH: 40f);

            _summaryText = TourUiTheme.CreateText(Root.transform, "Summary", "", 20f, TourUiTheme.TextMuted, TextAlignmentOptions.Center);
            TourUiTheme.AddLayout(_summaryText.gameObject, minH: 48f, prefH: 48f);

            _primaryBtn = TourUiTheme.CreateButton(Root.transform, "PrimaryBtn", "", TourUiTheme.ButtonPrimaryBg, OnPrimaryClicked, 24f);
            TourUiTheme.AddLayout(_primaryBtn.gameObject, minH: 60f, prefH: 60f);
            _primaryBtnLabel = _primaryBtn.GetComponentInChildren<TextMeshProUGUI>();
        }

        public void Show()
        {
            Root.SetActive(true);
            Refresh();
            BindNavigation();
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        public void Refresh()
        {
            var run = TourRunManager.ActiveRun;
            if (run == null) return;

            var res = run.LastResult;
            bool isVictory = run.Phase == TourPhase.RunVictory;
            bool isGameOver = run.Phase == TourPhase.RunGameOver;
            bool isEncore = res != null && res.UsedSecondChance;
            bool isDevSaved = res != null && res.SavedByDevMode;

            if (isVictory)
            {
                _bannerText.text = TourLoc.Get("result_victory_banner");
                _bannerText.color = TourUiTheme.StarGold;
                _primaryBtnLabel.text = TourLoc.Get("result_back_setup");
            }
            else if (isGameOver)
            {
                _bannerText.text = TourLoc.Get("result_gameover_banner");
                _bannerText.color = TourUiTheme.BossRed;
                _primaryBtnLabel.text = TourLoc.Get("result_back_setup");
            }
            else if (isEncore)
            {
                _bannerText.text = TourLoc.Get("result_encore_title");
                _bannerText.color = new Color(0.66f, 0.33f, 0.97f, 1f);
                _primaryBtnLabel.text = TourLoc.Get("result_encore_retry");
            }
            else if (isDevSaved)
            {
                _bannerText.text = "[DEV] NO DEFEAT - RETRY STAGE";
                _bannerText.color = new Color(0.66f, 0.33f, 0.97f, 1f);
                _primaryBtnLabel.text = "RETRY / BACK TO DRAFT";
            }
            else
            {
                _bannerText.text = TourLoc.Get("result_cleared");
                _bannerText.color = TourUiTheme.SuccessGreen;
                _primaryBtnLabel.text = TourLoc.Get("result_continue_shop");
            }

            if (res != null)
            {
                _songTitleText.text = string.IsNullOrEmpty(res.ArtistName)
                    ? res.SongName
                    : $"{res.SongName} - {res.ArtistName}";

                var sb = new StringBuilder();
                sb.AppendLine(TourLoc.Format("result_score", res.Score));
                sb.AppendLine(TourLoc.Format("result_stars_raw", res.RawStars));
                sb.AppendLine(TourLoc.Format("result_accuracy", res.AccuracyPercent, res.NotesHit, res.TotalNotes));
                sb.AppendLine(TourLoc.Format("result_combo", res.MaxCombo));
                if (res.IsFullCombo)
                    sb.AppendLine($"<color=#FACC15>{TourLoc.Get("result_fc_yes")}</color>");
                if (res.WasBossSong && res.BossGoalPassed && !res.FailedRockMeter)
                    sb.AppendLine($"<color=#34D399>{TourLoc.Get("result_boss_passed")}</color>");

                _statsText.text = sb.ToString();
            }
            else
            {
                _songTitleText.text = string.Empty;
                _statsText.text = string.Empty;
            }

            if (isEncore)
            {
                _receiptCard.gameObject.SetActive(false);
                _payoutText.text = string.Empty;
                _summaryText.text = TourLoc.Get("result_encore_desc");
            }
            else if (isDevSaved)
            {
                _receiptCard.gameObject.SetActive(false);
                _payoutText.text = TourLoc.Get(run.GameOverReasonKey);
                _payoutText.color = TourUiTheme.BossRed;
                _summaryText.text = "[DEV] DevMode prevented Game Over. Your run stays active.";
            }
            else if (isGameOver)
            {
                _receiptCard.gameObject.SetActive(false);
                _payoutText.text = TourLoc.Get(run.GameOverReasonKey);
                _payoutText.color = TourUiTheme.BossRed;
                _summaryText.text = TourLoc.Format("result_victory_summary", run.SongsCleared, run.TotalScore, run.TotalStarsEarned, run.TotalCashEarned);
            }
            else
            {
                _receiptCard.gameObject.SetActive(res != null);
                if (res != null)
                {
                    var rsb = new StringBuilder();
                    rsb.AppendLine($"<color=#38BDF8><b>{TourLoc.Get("result_receipt_header")}</b></color>");
                    rsb.AppendLine(TourLoc.Format("result_receipt_base", res.StageBaseCashEarned));
                    float perfStars = res.EffectiveStarsUsed > 0f
                        ? res.EffectiveStarsUsed
                        : Mathf.Clamp(res.RawStars, 1f, 6f);
                    string perfKey = res.StarMagnetApplied ? "result_receipt_perf_magnet" : "result_receipt_perf";
                    rsb.AppendLine(TourLoc.Format(perfKey, perfStars, res.PerformanceCashEarned));
                    rsb.AppendLine(TourLoc.Format("result_receipt_milestones", res.MilestoneCashEarned));
                    rsb.AppendLine(TourLoc.Format("result_receipt_interest", res.InterestCashEarned));
                    if (res.PedalBonusCashEarned > 0)
                        rsb.AppendLine($"<color=#FACC15>{TourLoc.Format("result_receipt_pedals", res.PedalBonusCashEarned)}</color>");
                    else
                        rsb.AppendLine(TourLoc.Format("result_receipt_pedals", 0));

                    _receiptText.text = rsb.ToString();
                    _payoutText.text = TourLoc.Format("result_cash_earned", res.TotalCashEarned);
                }
                else
                {
                    _receiptText.text = string.Empty;
                    _payoutText.text = string.Empty;
                }

                _payoutText.color = TourUiTheme.SuccessGreen;
                _summaryText.text = isVictory
                    ? TourLoc.Format("result_victory_summary", run.SongsCleared, run.TotalScore, run.TotalStarsEarned, run.TotalCashEarned)
                    : TourLoc.Format("result_wallet_balance", run.Cash, run.TotalStarsEarned);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
        }

        private void OnPrimaryClicked()
        {
            TourRunManager.ProceedFromSongResult();
            TourUiManager.OpenForCurrentPhase();
        }

        private void BindNavigation()
        {
            TourNavigationHelper.SetHandlers(
                onConfirm: OnPrimaryClicked,
                onBack: OnPrimaryClicked);
        }
    }
}
