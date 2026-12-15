using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    public class GameEngine : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private TurnManager turnManager;
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private ScoreManager scoreManager;

        [Header("Kart Veritabanı")]
        [SerializeField] private CardData[] cardDatabase;

        private CardInstance pendingAbilityCard;
        private CardData pendingAbilityData;
        private bool waitingForTarget;

        public bool TryPlayCard(CardInstance card, int playerId)
        {
            if (!ValidatePlayCard(card, playerId))
            {
                return false;
            }

            boardManager.PlayCard(card, playerId);
            turnManager.OnCardPlayed();

            CardData cardData = GetCardData(card.cardId);
            if (cardData != null && cardData.abilityType != AbilityType.None)
            {
                ResolveAbility(card, cardData, playerId);
                return true;
            }

            EndTurnSafely();
            return true;
        }

        public bool TryPass(int playerId)
        {
            // Hedef seçimi bitmeden pas geçilemez
            if (waitingForTarget) return false;

            if (gameManager.CurrentState != GameState.Playing)
            {
                Debug.LogWarning("[GameEngine] Oyun Playing durumunda değil");
                return false;
            }

            if (turnManager.CurrentPlayerId != playerId)
            {
                Debug.LogWarning("[GameEngine] Bu oyuncunun sırası değil");
                return false;
            }

            if (turnManager.HasPassed(playerId))
            {
                Debug.LogWarning("[GameEngine] Oyuncu zaten pas geçti");
                return false;
            }

            turnManager.Pass(playerId);
            Debug.Log($"[GameEngine] Oyuncu {playerId + 1} pas geçti");

            EndTurnSafely();
            return true;
        }

        private bool ValidatePlayCard(CardInstance card, int playerId)
        {
            if (gameManager.CurrentState != GameState.Playing)
            {
                Debug.LogWarning("[GameEngine] Oyun Playing durumunda değil");
                return false;
            }

            if (turnManager.CurrentPlayerId != playerId)
            {
                Debug.LogWarning("[GameEngine] Bu oyuncunun sırası değil");
                return false;
            }

            if (turnManager.HasPassed(playerId))
            {
                Debug.LogWarning("[GameEngine] Oyuncu zaten pas geçti");
                return false;
            }

            if (turnManager.HasPlayedCardThisTurn)
            {
                Debug.LogWarning("[GameEngine] Bu turda zaten kart oynandı");
                return false;
            }

            if (card == null || card.isDestroyed)
            {
                Debug.LogWarning("[GameEngine] Kart geçersiz");
                return false;
            }

            if (card.currentZone != CardZone.Hand)
            {
                Debug.LogWarning("[GameEngine] Kart elinde değil");
                return false;
            }

            return true;
        }

        private void ResolveAbility(CardInstance card, CardData cardData, int playerId)
        {
            Debug.Log($"[GameEngine] Yetenek çözülüyor: {cardData.cardName} - {cardData.abilityType}");

            switch (cardData.abilityType)
            {
                case AbilityType.Damage:
                case AbilityType.Boost:
                    ResolveSingleTargetAbility(card, cardData, playerId);
                    break;

                case AbilityType.AreaDamage:
                    ResolveAreaDamage(card, cardData, playerId);
                    break;

                case AbilityType.AreaBoost:
                    ResolveAreaBoost(card, cardData, playerId);
                    break;

                case AbilityType.DrawCard:
                    ResolveDrawCard(card, cardData, playerId);
                    break;

                default:
                    EndTurnSafely();
                    break;
            }
        }

        private void ResolveSingleTargetAbility(CardInstance card, CardData cardData, int playerId)
        {
            // Oynanan kartı hedef listesinden çıkar (Boost kendi kendini hedef alamaz)
            List<CardInstance> validTargets = GetValidTargets(cardData.targetType, playerId, card);

            if (validTargets.Count == 0)
            {
                Debug.Log("[GameEngine] Geçerli hedef yok, yetenek atlanıyor");
                EndTurnSafely();
                return;
            }

            pendingAbilityCard = card;
            pendingAbilityData = cardData;
            waitingForTarget = true;
            gameManager.BeginAbilityResolution();
            GameEvents.OnTargetSelectionRequired?.Invoke(card, cardData.targetType);
        }

        public bool OnTargetSelected(int playerId, CardInstance target)
        {
            if (!waitingForTarget || pendingAbilityCard == null || pendingAbilityData == null)
            {
                Debug.LogWarning("[GameEngine] Hedef seçimi beklenmiyor");
                return false;
            }

            if (playerId != turnManager.CurrentPlayerId || target == null)
            {
                Debug.LogWarning("[GameEngine] Geçersiz hedef seçimi isteği");
                return false;
            }

            int enemyId = (playerId == 0) ? 1 : 0;

            switch (pendingAbilityData.abilityType)
            {
                case AbilityType.Damage:
                    if (!boardManager.GetPlayerCards(enemyId).Contains(target))
                    {
                        Debug.LogWarning("[GameEngine] Geçersiz hedef");
                        return false;
                    }
                    target.ModifyPower(-pendingAbilityData.abilityValue);
                    GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
                    Debug.Log($"[GameEngine] {target.cardId} kartına {pendingAbilityData.abilityValue} hasar verildi");
                    if (target.currentPower <= 0)
                    {
                        boardManager.DestroyCard(target);
                    }
                    break;

                case AbilityType.Boost:
                    if (target == pendingAbilityCard || !boardManager.GetPlayerCards(playerId).Contains(target))
                    {
                        Debug.LogWarning("[GameEngine] Geçersiz hedef");
                        return false;
                    }
                    target.ModifyPower(pendingAbilityData.abilityValue);
                    GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
                    Debug.Log($"[GameEngine] {target.cardId} kartına {pendingAbilityData.abilityValue} güç eklendi");
                    break;
            }

            waitingForTarget = false;
            pendingAbilityCard = null;
            pendingAbilityData = null;
            gameManager.EndAbilityResolution();
            EndTurnSafely();
            return true;
        }

        private void ResolveAreaDamage(CardInstance card, CardData cardData, int playerId)
        {
            int enemyId = (playerId == 0) ? 1 : 0;
            var enemyCards = new List<CardInstance>(boardManager.GetPlayerCards(enemyId));

            foreach (var target in enemyCards)
            {
                target.ModifyPower(-cardData.abilityValue);
                GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
                if (target.currentPower <= 0)
                {
                    boardManager.DestroyCard(target);
                }
            }

            Debug.Log($"[GameEngine] Alan hasarı: {enemyCards.Count} karta {cardData.abilityValue} hasar");
            EndTurnSafely();
        }

        private void ResolveAreaBoost(CardInstance card, CardData cardData, int playerId)
        {
            var friendlyCards = new List<CardInstance>(boardManager.GetPlayerCards(playerId));

            foreach (var target in friendlyCards)
            {
                if (target != card)
                {
                    target.ModifyPower(cardData.abilityValue);
                    GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
                }
            }

            Debug.Log($"[GameEngine] Alan güçlendirmesi: {friendlyCards.Count - 1} karta {cardData.abilityValue} güç");
            EndTurnSafely();
        }

        private void ResolveDrawCard(CardInstance card, CardData cardData, int playerId)
        {
            GameEvents.OnCardsDrawing?.Invoke(playerId);
            // Kartı çeken taraf (CardSystem) bu olayı dinler
            GameEvents.OnDrawRequested?.Invoke(playerId, cardData.abilityValue);
            EndTurnSafely();
        }

        private void EndTurnSafely()
        {
            if (gameManager.CurrentState != GameState.Playing) return;

            AutoPassEmptyHands();

            if (turnManager.BothPlayersPassed())
            {
                gameManager.EndGameNow();
                return;
            }

            turnManager.EndTurn();
        }

        // Elinde kart kalmayan oyuncu otomatik pas geçer
        private void AutoPassEmptyHands()
        {
            for (int id = 0; id < 2; id++)
            {
                if (!turnManager.HasPassed(id) && GameEvents.IsHandEmpty?.Invoke(id) == true)
                {
                    turnManager.Pass(id);
                }
            }
        }

        private List<CardInstance> GetValidTargets(TargetType targetType, int playerId, CardInstance exclude = null)
        {
            List<CardInstance> targets = new List<CardInstance>();
            int enemyId = (playerId == 0) ? 1 : 0;

            switch (targetType)
            {
                case TargetType.EnemyCard:
                    targets.AddRange(boardManager.GetPlayerCards(enemyId));
                    break;

                case TargetType.FriendlyCard:
                    foreach (var t in boardManager.GetPlayerCards(playerId))
                        if (t != exclude) targets.Add(t);
                    break;

                case TargetType.AllEnemyCards:
                    targets.AddRange(boardManager.GetPlayerCards(enemyId));
                    break;

                case TargetType.AllFriendlyCards:
                    foreach (var t in boardManager.GetPlayerCards(playerId))
                        if (t != exclude) targets.Add(t);
                    break;
            }

            return targets;
        }

        private CardData GetCardData(string cardId)
        {
            if (cardDatabase == null) return null;

            foreach (var data in cardDatabase)
            {
                if (data != null && data.cardId == cardId)
                {
                    return data;
                }
            }
            return null;
        }
    }
}