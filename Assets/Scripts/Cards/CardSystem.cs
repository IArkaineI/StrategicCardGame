// Dosya: Assets/Scripts/Cards/CardSystem.cs
// Ortak sözleşmedeki ICardSystem'in uygulaması. Core (Geliştirici 2) yalnızca bu sınıfı kullanır:
//
//     ICardSystem cards = new CardSystem(config.Deck);
//
// Önkoşulları (sıra kimde, faz doğru mu vb.) Core doğrular. Bu sınıf yine de geçersiz isteklerde
// durumu bozmaz: false döner ya da hiçbir şey yapmaz.

using System;
using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public sealed class CardSystem : ICardSystem
    {
        public CardDatabase Database { get; }

        public CardSystem(CardDatabase database)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>Kolaylık: destedeki kart türlerinden veritabanı kurar.</summary>
        public CardSystem(DeckDefinition deck) : this(CardDatabase.FromDeck(deck)) { }

        public CardData GetDefinition(string cardId) => Database.Get(cardId);

        /// <summary>Desteyi kurar ve karıştırır. Kart dağıtmaz; Core ardından Draw(player, 10) çağırır.</summary>
        public void InitializeDeck(PlayerState player, DeckDefinition definition, Random rng)
        {
            Database.RegisterDeck(definition);
            DeckManager.BuildDeck(player, definition);
            DeckManager.Shuffle(player.Deck, rng);
            player.MulligansRemaining = GameConfig.MaxMulligans;
            player.IsReady = false;
            player.HasPassed = false;
        }

        public int Draw(PlayerState player, int count) => DeckManager.Draw(player, count);

        public bool Mulligan(PlayerState player, string instanceId) => MulliganManager.TrySwap(player, instanceId);

        public void FinishMulligan(PlayerState player, Random rng) => MulliganManager.Finish(player, rng, Database);

        public void ResolveAbility(MatchState state, CardInstance playedCard, string targetInstanceId)
        {
            if (playedCard == null) return;
            AbilityResolver.Resolve(state, playedCard, GetDefinition(playedCard.CardId), targetInstanceId);
        }
    }
}
