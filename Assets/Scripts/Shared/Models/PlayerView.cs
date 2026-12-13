using System;
namespace StrategicCardGame.Shared
{
    [Serializable] public sealed class PublicPlayerView
    {
        public int PlayerId;
        public int Score;
        public int HandCount;
        public int DeckCount;
        public int GraveyardCount;
        public bool IsReady;
        public bool HasPassed;
        public CardInstance[] Board = new CardInstance[0];
    }
    [Serializable] public sealed class PlayerView
    {
        public int ViewerId;
        public long Revision;
        public GamePhase Phase;
        public int CurrentPlayerId;
        public int TurnNumber;
        public int MulligansRemaining;
        public MatchResult Result;
        public CardInstance[] OwnHand = new CardInstance[0];
        public PublicPlayerView[] Players = new PublicPlayerView[0];
    }
}
