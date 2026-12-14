using UnityEngine;

namespace Core
{
    public class TurnManager : MonoBehaviour
    {
        private int currentPlayerId;
        private int turnNumber;
        private bool[] hasPassed;
        private bool hasPlayedCardThisTurn;
        private int firstPlayerId;

        public int CurrentPlayerId => currentPlayerId;
        public int TurnNumber => turnNumber;
        public bool HasPassed(int playerId) => hasPassed[playerId];
        public bool HasPlayedCardThisTurn => hasPlayedCardThisTurn;

        private void Awake()
        {
            hasPassed = new bool[2];
        }

        public void ResetTurns()
        {
            currentPlayerId = 0;
            turnNumber = 0;
            hasPassed[0] = false;
            hasPassed[1] = false;
            hasPlayedCardThisTurn = false;
        }

        public void SetFirstPlayer(int playerId)
        {
            firstPlayerId = playerId;
            currentPlayerId = playerId;
        }

        public void StartTurn()
        {
            turnNumber++;
            hasPlayedCardThisTurn = false;
            Debug.Log($"[TurnManager] Tur {turnNumber} başladı - Oyuncu {currentPlayerId + 1}'ın sırası");
            GameEvents.OnTurnChanged?.Invoke(currentPlayerId, turnNumber);
        }

        public void OnCardPlayed()
        {
            hasPlayedCardThisTurn = true;
        }

        public void EndTurn()
        {
            int opponentId = (currentPlayerId == 0) ? 1 : 0;

            // Rakip pas geçtiyse sıra aynı oyuncuda kalır
            if (!hasPassed[opponentId])
            {
                currentPlayerId = opponentId;
            }

            Debug.Log($"[TurnManager] Sıradaki oyuncu: {currentPlayerId + 1}");
            StartTurn();
        }

        public void Pass(int playerId)
        {
            hasPassed[playerId] = true;
            Debug.Log($"[TurnManager] Oyuncu {playerId + 1} pas geçti");
            GameEvents.OnPlayerPassed?.Invoke(playerId);
        }

        public bool BothPlayersPassed()
        {
            return hasPassed[0] && hasPassed[1];
        }
    }
}