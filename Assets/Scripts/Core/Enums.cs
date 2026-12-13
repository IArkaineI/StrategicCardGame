namespace Core
{
    /// <summary>
    /// Oyun durumları - State machine tarafından yönetilir
    /// </summary>
    public enum GameState
    {
        WaitingForPlayers,
        InitializingGame,
        DrawingCards,
        Mulligan,
        CoinFlip,
        Playing,
        ResolvingAbility,
        GameOver
    }

    /// <summary>
    /// Kartın bulunabileceği bölgeler
    /// </summary>
    public enum CardZone
    {
        Deck,
        Hand,
        Board,
        Graveyard
    }

    /// <summary>
    /// Kart yetenek türleri
    /// </summary>
    public enum AbilityType
    {
        None,
        Damage,
        Boost,
        AreaDamage,
        AreaBoost,
        DrawCard
    }

    /// <summary>
    /// Yetenek hedef türleri
    /// </summary>
    public enum TargetType
    {
        None,
        FriendlyCard,
        EnemyCard,
        AllFriendlyCards,
        AllEnemyCards,
        Self
    }
}