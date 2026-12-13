// Dosya: Assets/Scripts/Cards/CardDatabase.cs
// Kart türlerinin (CardData) cardId ile bulunmasını sağlar.
// Saf C# sınıfıdır; sahnede bir GameObject'e eklenmez.

using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;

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

        /// <summary>Destedeki bütün kart türlerinden bir veritabanı kurar.</summary>
        public static CardDatabase FromDeck(DeckDefinition deck)
        {
            var db = new CardDatabase();
            db.RegisterDeck(deck);
            return db;
        }

        public int Count => _byId.Count;

        public IEnumerable<CardData> AllCards => _byId.Values;

        /// <summary>Kartı ekler. Aynı cardId farklı bir asset'e aitse hata verir.</summary>
        public void Register(CardData card)
        {
            if (card == null) return;
            if (string.IsNullOrWhiteSpace(card.CardId))
                throw new ArgumentException($"CardId boş olan bir kart var: '{card.CardName}'.");

            if (_byId.TryGetValue(card.CardId, out var existing))
            {
                if (!ReferenceEquals(existing, card))
                    throw new ArgumentException($"Aynı CardId iki farklı kartta kullanılmış: '{card.CardId}'.");
                return;
            }
            _byId.Add(card.CardId, card);
        }

        public void RegisterDeck(DeckDefinition deck)
        {
            if (deck == null || deck.Entries == null) return;
            foreach (var entry in deck.Entries)
                if (entry != null) Register(entry.Card);
        }

        /// <summary>Kart türünü döndürür; bulunamazsa null.</summary>
        public CardData Get(string cardId)
        {
            if (cardId == null) return null;
            return _byId.TryGetValue(cardId, out var card) ? card : null;
        }

        public bool Contains(string cardId) => cardId != null && _byId.ContainsKey(cardId);
    }
}
