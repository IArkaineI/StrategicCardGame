using System;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class ResultPanelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button backToLobbyButton;

        [Header("Title Colors")]
        [SerializeField] private Color victoryColor = new Color(0.35f, 0.92f, 0.48f, 1f);
        [SerializeField] private Color defeatColor = new Color(0.95f, 0.36f, 0.36f, 1f);
        [SerializeField] private Color drawColor = new Color(0.95f, 0.80f, 0.42f, 1f);
        [SerializeField] private Color abortedColor = new Color(0.95f, 0.56f, 0.28f, 1f);

        public event Action RestartClicked;
        public event Action BackToLobbyClicked;

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(HandleRestartClicked);
            }

            if (backToLobbyButton != null)
            {
                backToLobbyButton.onClick.AddListener(HandleBackToLobbyClicked);
            }
        }

        private void OnDestroy()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(HandleRestartClicked);
            }

            if (backToLobbyButton != null)
            {
                backToLobbyButton.onClick.RemoveListener(HandleBackToLobbyClicked);
            }
        }

        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void ShowAborted(string reason, PlayerView lastView = null)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (lastView != null)
            {
                UpdateScores(lastView);
            }

            SetOutcome(
                "MATCH ABORTED",
                abortedColor,
                string.IsNullOrWhiteSpace(reason) ? "Opponent disconnected or match was aborted." : reason);
        }

        public void UpdateView(PlayerView view)
        {
            bool visible = view != null && (view.Phase == GamePhase.GameOver || view.Phase == GamePhase.Aborted);
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }

            if (!visible) return;

            UpdateScores(view);
            ApplyOutcome(view);
        }

        private void UpdateScores(PlayerView view)
        {
            int ownScore = 0;
            int enemyScore = 0;
            if (view.Players != null)
            {
                for (int i = 0; i < view.Players.Length; i++)
                {
                    PublicPlayerView p = view.Players[i];
                    if (p == null) continue;

                    if (p.PlayerId == view.ViewerId) ownScore = p.Score;
                    else enemyScore = p.Score;
                }
            }

            if (scoreText != null)
            {
                scoreText.text = $"You {ownScore}  -  {enemyScore} Enemy";
            }
        }

        private void ApplyOutcome(PlayerView view)
        {
            if (view.Phase == GamePhase.Aborted || view.Result == MatchResult.Aborted)
            {
                SetOutcome("MATCH ABORTED", abortedColor, "Opponent disconnected or match was aborted.");
                return;
            }

            if (view.Result == MatchResult.Draw)
            {
                SetOutcome("DRAW", drawColor, "Both players finished with equal board power.");
                return;
            }

            bool localWon = (view.Result == MatchResult.Player0Wins && view.ViewerId == 0)
                || (view.Result == MatchResult.Player1Wins && view.ViewerId == 1);

            if (localWon)
            {
                SetOutcome("VICTORY!", victoryColor, "You won the match with higher board power.");
            }
            else
            {
                SetOutcome("DEFEAT", defeatColor, "Your opponent finished with higher board power.");
            }
        }

        private void SetOutcome(string title, Color color, string detail)
        {
            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = color;
            }

            if (detailText != null)
            {
                detailText.text = detail;
            }
        }

        private void HandleRestartClicked() => RestartClicked?.Invoke();
        private void HandleBackToLobbyClicked() => BackToLobbyClicked?.Invoke();
    }
}
