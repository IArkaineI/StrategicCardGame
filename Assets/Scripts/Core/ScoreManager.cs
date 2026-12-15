using UnityEngine;

namespace Core
{
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private BoardManager boardManager;

        private int[] playerScores;

        public int[] PlayerScores => playerScores;

        private void Awake()
        {
            playerScores = new int[2];
        }

        private void OnEnable()
        {
            GameEvents.OnCardPlayedToBoard += OnCardZoneChanged;
            GameEvents.OnCardDestroyed += OnCardDestroyed;
            GameEvents.OnCardPowerChanged += OnCardPowerChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCardPlayedToBoard -= OnCardZoneChanged;
            GameEvents.OnCardDestroyed -= OnCardDestroyed;
            GameEvents.OnCardPowerChanged -= OnCardPowerChanged;
        }

        public void ResetScores()
        {
            playerScores[0] = 0;
            playerScores[1] = 0;
            GameEvents.OnScoreChanged?.Invoke(playerScores[0], playerScores[1]);
        }

        public void RecalculateScores()
        {
            playerScores[0] = CalculatePlayerScore(0);
            playerScores[1] = CalculatePlayerScore(1);
            Debug.Log($"[ScoreManager] Puanlar: Oyuncu 1 = {playerScores[0]}, Oyuncu 2 = {playerScores[1]}");
            GameEvents.OnScoreChanged?.Invoke(playerScores[0], playerScores[1]);
        }

        public int GetScore(int playerId)
        {
            if (playerId == 0) return playerScores[0];
            if (playerId == 1) return playerScores[1];
            return 0;
        }
        
        private int CalculatePlayerScore(int playerId)
        {
            int score = 0;
            foreach (var card in boardManager.GetPlayerCards(playerId))
            {
                if (!card.isDestroyed)
                {
                    score += card.currentPower;
                }
            }
            return score;
        }

        private void OnCardZoneChanged(CardInstance card, int playerId)
        {
            RecalculateScores();
        }

        private void OnCardDestroyed(CardInstance card)
        {
            RecalculateScores();
        }

        private void OnCardPowerChanged(CardInstance card, int newPower)
        {
            RecalculateScores();
        }
    }
}