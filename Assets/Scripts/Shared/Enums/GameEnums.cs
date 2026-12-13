namespace StrategicCardGame.Shared
{
    public enum GamePhase { WaitingForPlayers, Initializing, DrawingCards, Mulligan, CoinFlip, Playing, ResolvingAbility, GameOver, Aborted }
    public enum CardZone { Deck, Hand, MulliganBuffer, Board, Graveyard }
    public enum AbilityType { None, Damage, Boost, AreaDamage, AreaBoost, DrawCard }
    public enum TargetType { None, FriendlyCard, EnemyCard, AllFriendlyCards, AllEnemyCards }
    public enum CommandType { Mulligan, FinishMulligan, PlayCard, Pass }
    public enum MatchResult { Pending, Player0Wins, Player1Wins, Draw, Aborted }
}
