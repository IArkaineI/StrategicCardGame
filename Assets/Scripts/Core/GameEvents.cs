using System;

namespace Core
{
    /// <summary>
    /// Oyun event'leri - Tüm manager'lar bu event'leri dinler ve tetikler
    /// </summary>
    public static class GameEvents
    {
        // Oyun durumu değiştiğinde
        public static Action<GameState> OnGameStateChanged;

        // Sıra değiştiğinde (currentPlayerId, turnNumber)
        public static Action<int, int> OnTurnChanged;

        // Kart çizildiğinde
        public static Action<CardInstance> OnCardDrawn;

        // Kart savaş alanına yerleştirildiğinde
        public static Action<CardInstance, int> OnCardPlayedToBoard;

        // Kart mezarlığa gönderildiğinde
        public static Action<CardInstance> OnCardDestroyed;

        // Kartın gücü değiştiğinde
        public static Action<CardInstance, int> OnCardPowerChanged;

        // Puan değiştiğinde (player1Score, player2Score)
        public static Action<int, int> OnScoreChanged;

        // Mulligan tamamlandığında
        public static Action<int> OnMulliganCompleted;

        // Oyuncu pas geçtiğinde
        public static Action<int> OnPlayerPassed;

        // Oyun sona erdiğinde (winner: 0=draw, 1=player1, 2=player2)
        public static Action<int> OnGameEnded;

        // Yetenek çözümlenmesi gerektiğinde
        public static Action<CardInstance, bool> OnAbilityNeedsResolution;

        // Hedef seçimi gerektiğinde
        public static Action<CardInstance, TargetType> OnTargetSelectionRequired;

        // Kart çekme başladığında
        public static Action<int> OnCardsDrawing;

        // Kart çekme tamamlandığında (playerId, drawnCount)
        public static Action<int, int> OnCardsDrawn;

        // Core, kart sisteminden kart çekmesini ister (playerId, count)
        public static Action<int, int> OnDrawRequested;

        // Core, başlangıç ellerinin dağıtılmasını ister
        public static Action OnStartingCardsRequested;

        // Core, oyuncunun elinin boş olup olmadığını sorar (playerId)
        public static Func<int, bool> IsHandEmpty;

        // Yazı-tura sonucu (ilk başlayacak playerId)
        public static Action<int> OnCoinFlipResult;

        /// <summary>
        /// Event'leri temizle (sahne değişimlerinde çağrılmalı)
        /// </summary>
        public static void ClearAllEvents()
        {
            OnGameStateChanged = null;
            OnTurnChanged = null;
            OnCardDrawn = null;
            OnCardPlayedToBoard = null;
            OnCardDestroyed = null;
            OnCardPowerChanged = null;
            OnScoreChanged = null;
            OnMulliganCompleted = null;
            OnPlayerPassed = null;
            OnGameEnded = null;
            OnAbilityNeedsResolution = null;
            OnTargetSelectionRequired = null;
            OnCardsDrawing = null;
            OnCardsDrawn = null;
            OnDrawRequested = null;
            OnStartingCardsRequested = null;
            IsHandEmpty = null;
            OnCoinFlipResult = null;
        }
    }
}