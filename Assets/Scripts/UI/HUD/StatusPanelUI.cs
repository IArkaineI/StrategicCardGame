using System;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class StatusPanelUI : MonoBehaviour
    {
        [Header("Text References")]
        [SerializeField] private TMP_Text enemyStatsText;
        [SerializeField] private TMP_Text ownStatsText;
        [SerializeField] private TMP_Text turnPhaseText;
        [SerializeField] private TMP_Text bannerText;

        [Header("Button References")]
        [SerializeField] private Button passButton;
        [SerializeField] private Button cancelTargetButton;

        [Header("Status Colors")]
        [SerializeField] private Color localTurnColor = new Color(0.45f, 0.90f, 0.98f, 1f);
        [SerializeField] private Color opponentTurnColor = new Color(0.95f, 0.62f, 0.45f, 1f);
        [SerializeField] private Color neutralPhaseColor = Color.white;
        [SerializeField] private Color promptBannerColor = new Color(0.96f, 0.82f, 0.40f, 1f);
        [SerializeField] private Color errorBannerColor = new Color(0.96f, 0.36f, 0.36f, 1f);

        public event Action PassClicked;
        public event Action CancelTargetClicked;

        private void Awake()
        {
            if (passButton != null)
            {
                passButton.onClick.AddListener(HandlePassClicked);
            }

            if (cancelTargetButton != null)
            {
                cancelTargetButton.onClick.AddListener(HandleCancelTargetClicked);
            }
        }

        private void OnDestroy()
        {
            if (passButton != null)
            {
                passButton.onClick.RemoveListener(HandlePassClicked);
            }

            if (cancelTargetButton != null)
            {
                cancelTargetButton.onClick.RemoveListener(HandleCancelTargetClicked);
            }
        }

        public void UpdateView(PlayerView view, bool isLocalTurn, bool isSelectingTarget, string bannerMessage)
        {
            if (view == null) return;

            PublicPlayerView own = FindPlayer(view, view.ViewerId);
            PublicPlayerView enemy = FindOpponent(view, view.ViewerId);

            UpdateStatsText(enemyStatsText, "Enemy", enemy);
            UpdateStatsText(ownStatsText, "You", own);
            UpdateTurnPhaseText(view, isLocalTurn);

            SetBanner(bannerMessage, false);

            bool canPass = view.Phase == GamePhase.Playing
                && isLocalTurn
                && !isSelectingTarget
                && own != null
                && !own.HasPassed;

            if (passButton != null)
            {
                passButton.interactable = canPass;
            }

            if (cancelTargetButton != null)
            {
                cancelTargetButton.gameObject.SetActive(isSelectingTarget);
            }
        }

        public void SetBanner(string message, bool isError)
        {
            if (bannerText == null) return;

            bannerText.text = message ?? string.Empty;
            bannerText.color = isError ? errorBannerColor : promptBannerColor;
        }

        private void UpdateTurnPhaseText(PlayerView view, bool isLocalTurn)
        {
            if (turnPhaseText == null) return;

            switch (view.Phase)
            {
                case GamePhase.Mulligan:
                    turnPhaseText.text = "PHASE: MULLIGAN";
                    turnPhaseText.color = neutralPhaseColor;
                    break;

                case GamePhase.Playing:
                    turnPhaseText.text = isLocalTurn
                        ? $"TURN {view.TurnNumber} - YOUR TURN"
                        : $"TURN {view.TurnNumber} - OPPONENT TURN";
                    turnPhaseText.color = isLocalTurn ? localTurnColor : opponentTurnColor;
                    break;

                case GamePhase.GameOver:
                    turnPhaseText.text = "MATCH OVER";
                    turnPhaseText.color = neutralPhaseColor;
                    break;

                case GamePhase.Aborted:
                    turnPhaseText.text = "MATCH ABORTED";
                    turnPhaseText.color = errorBannerColor;
                    break;

                default:
                    turnPhaseText.text = $"PHASE: {view.Phase.ToString().ToUpperInvariant()}";
                    turnPhaseText.color = neutralPhaseColor;
                    break;
            }
        }

        private static void UpdateStatsText(TMP_Text label, string prefix, PublicPlayerView stats)
        {
            if (label == null) return;

            if (stats == null)
            {
                label.text = $"{prefix} | Score: 0 | Deck: 0 | Grave: 0";
                return;
            }

            string passedTag = stats.HasPassed ? " [PASSED]" : string.Empty;
            label.text = $"{prefix} | Score: {stats.Score} | Deck: {stats.DeckCount} | Grave: {stats.GraveyardCount}{passedTag}";
        }

        private static PublicPlayerView FindPlayer(PlayerView view, int playerId)
        {
            if (view.Players == null) return null;

            for (int i = 0; i < view.Players.Length; i++)
            {
                if (view.Players[i] != null && view.Players[i].PlayerId == playerId)
                {
                    return view.Players[i];
                }
            }

            return null;
        }

        private static PublicPlayerView FindOpponent(PlayerView view, int viewerId)
        {
            if (view.Players == null) return null;

            for (int i = 0; i < view.Players.Length; i++)
            {
                if (view.Players[i] != null && view.Players[i].PlayerId != viewerId)
                {
                    return view.Players[i];
                }
            }

            return null;
        }

        private void HandlePassClicked() => PassClicked?.Invoke();
        private void HandleCancelTargetClicked() => CancelTargetClicked?.Invoke();
    }
}
