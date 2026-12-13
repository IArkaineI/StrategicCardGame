using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    public class BoardManager : MonoBehaviour
    {
        private List<CardInstance>[] playerBoard;
        private List<CardInstance> graveyard;

        public IReadOnlyList<CardInstance>[] PlayerBoard => playerBoard;
        public IReadOnlyList<CardInstance> Graveyard => graveyard;

        private void Awake()
        {
            playerBoard = new List<CardInstance>[2];
            playerBoard[0] = new List<CardInstance>();
            playerBoard[1] = new List<CardInstance>();
            graveyard = new List<CardInstance>();
        }

        public void ResetBoard()
        {
            playerBoard[0].Clear();
            playerBoard[1].Clear();
            graveyard.Clear();
        }

        public void PlayCard(CardInstance card, int playerId)
        {
            if (card == null)
            {
                Debug.LogError("[BoardManager] Kart null olamaz");
                return;
            }

            card.ChangeZone(CardZone.Board);
            playerBoard[playerId].Add(card);
            Debug.Log($"[BoardManager] Oyuncu {playerId + 1} kart oynadı: {card.cardId}");
            GameEvents.OnCardPlayedToBoard?.Invoke(card, playerId);
        }

        public void DestroyCard(CardInstance card)
        {
            if (card == null) return;

            for (int i = 0; i < 2; i++)
            {
                if (playerBoard[i].Contains(card))
                {
                    playerBoard[i].Remove(card);
                    break;
                }
            }

            card.Destroy();
            graveyard.Add(card);
            Debug.Log($"[BoardManager] Kart yok edildi: {card.cardId}");
            GameEvents.OnCardDestroyed?.Invoke(card);
        }

        public List<CardInstance> GetPlayerCards(int playerId)
        {
            return playerBoard[playerId];
        }

        public bool IsCardOnBoard(CardInstance card)
        {
            return playerBoard[0].Contains(card) || playerBoard[1].Contains(card);
        }
    }
}