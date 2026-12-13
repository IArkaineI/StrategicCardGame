using System.Collections.Generic;
namespace StrategicCardGame.Shared
{
    public sealed class PlayerState
    {
        public int PlayerId;
        public int MulligansRemaining = GameConfig.MaxMulligans;
        public bool IsReady;
        public bool HasPassed;
        public readonly List<CardInstance> Deck = new List<CardInstance>();
        public readonly List<CardInstance> Hand = new List<CardInstance>();
        public readonly List<CardInstance> Board = new List<CardInstance>();
        public readonly List<CardInstance> Graveyard = new List<CardInstance>();
        public readonly List<CardInstance> MulliganBuffer = new List<CardInstance>();
    }
    // Host only. Never serialize to clients.
    public sealed class MatchState
    {
        public GamePhase Phase = GamePhase.WaitingForPlayers;
        public int CurrentPlayerId = -1;
        public int TurnNumber;
        public long Revision;
        public MatchResult Result = MatchResult.Pending;
        public readonly PlayerState[] Players = { new PlayerState { PlayerId = 0 }, new PlayerState { PlayerId = 1 } };
    }
}
