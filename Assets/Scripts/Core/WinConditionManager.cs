using UnityEngine;

namespace Core
{
    public class WinConditionManager : MonoBehaviour
    {
        [SerializeField] private ScoreManager scoreManager;

        public int DetermineWinner()
        {
            int score1 = scoreManager.PlayerScores[0];
            int score2 = scoreManager.PlayerScores[1];

            Debug.Log($"[WinConditionManager] Puanlar: Oyuncu 1 = {score1}, Oyuncu 2 = {score2}");

            if (score1 > score2)
            {
                Debug.Log("[WinConditionManager] Oyuncu 1 kazandı!");
                return 1;
            }
            else if (score2 > score1)
            {
                Debug.Log("[WinConditionManager] Oyuncu 2 kazandı!");
                return 2;
            }
            else
            {
                Debug.Log("[WinConditionManager] Beraberlik!");
                return 0;
            }
        }
    }
}