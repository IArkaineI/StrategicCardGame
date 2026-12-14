namespace Core
{
    /// <summary>
    /// Bir oyuncunun durumuna tek yerden bakmak için salt okunur görünüm.
    /// Veri saklamaz, her değeri ilgili manager'dan okur.
    /// </summary>
    public class PlayerState
    {
        private readonly TurnManager turnManager;
        private readonly ScoreManager scoreManager;
        private readonly BoardManager boardManager;

        public int PlayerId { get; }

        public PlayerState(int playerId, TurnManager turnManager, ScoreManager scoreManager, BoardManager boardManager)
        {
            PlayerId = playerId;
            this.turnManager = turnManager;
            this.scoreManager = scoreManager;
            this.boardManager = boardManager;
        }

        public int Score => scoreManager.PlayerScores[PlayerId];
        public bool HasPassed => turnManager.HasPassed(PlayerId);
        public bool IsMyTurn => turnManager.CurrentPlayerId == PlayerId;
        public int BoardCardCount => boardManager.GetPlayerCards(PlayerId).Count;
    }
}