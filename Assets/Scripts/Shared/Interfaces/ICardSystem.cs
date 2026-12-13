using System;
namespace StrategicCardGame.Shared
{
    public interface ICardSystem
    {
        CardData GetDefinition(string cardId);
        void InitializeDeck(PlayerState player, DeckDefinition definition, Random rng);
        int Draw(PlayerState player, int count);
        bool Mulligan(PlayerState player, string instanceId);
        void FinishMulligan(PlayerState player, Random rng);
        void ResolveAbility(MatchState state, CardInstance playedCard, string targetInstanceId);
    }
}
