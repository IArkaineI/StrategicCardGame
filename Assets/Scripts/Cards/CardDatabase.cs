// Dosya: Assets/Scripts/Cards/CardDatabase.cs
// Kart türlerinin (Core.CardData) cardId ile bulunmasını sağlar. Saf C# sınıfı.

using System;
using System.Collections.Generic;
using Core;

namespace StrategicCardGame.Cards
{
    public sealed class CardDatabase
    {
        private readonly Dictionary<string, CardData> _byId = new Dictionary<string, CardData>();

        public CardDatabase() { }

        public CardDatabase(IEnumerable<CardData> cards)
        {
            if (cards == null) return;
            foreach (var card in cards) Register(card);
        }

        public static CardDatabase FromDeck(CardDeck deck)
        {
            var db = new CardDatabase();
            if (deck != null) foreach (var e in deck.entries) if (e != null) db.Register(e.card);
            return db;
        }

        public int Count => _byId.Count;
        public IEnumerable<CardData> AllCards => _byId.Values;

        public void Register(CardData card)
        {
            if (card == null) return;
            if (string.IsNullOrWhiteSpace(card.cardId))
                throw new ArgumentException($"cardId boş olan bir kart var: '{card.cardName}'.");

            if (_byId.TryGetValue(card.cardId, out var existing))
            {
                if (!ReferenceEquals(existing, card))
                    throw new ArgumentException($"Aynı cardId iki farklı kartta kullanılmış: '{card.cardId}'.");
                return;
            }
            _byId.Add(card.cardId, card);
        }

        /// <summary>Kart türünü döndürür; bulunamazsa null.</summary>
        public CardData Get(string cardId)
        {
            if (cardId == null) return null;
            return _byId.TryGetValue(cardId, out var card) ? card : null;
        }
    }
}
