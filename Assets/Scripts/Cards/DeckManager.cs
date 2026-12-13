// Dosya: Assets/Scripts/Cards/DeckManager.cs
// Deste kurma, karıştırma ve kart çekme. Durumu kendisi tutmaz; Core'un verdiği PlayerState'i değiştirir.

using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public static class DeckManager
    {
        /// <summary>
        /// DeckDefinition'a göre oyuncunun destesini sıfırdan kurar (kart instance'larını oluşturur).
        /// Oyuncunun deste, el, saha, mezarlık ve mulligan alanları temizlenir.
        /// </summary>
        public static void BuildDeck(PlayerState player, DeckDefinition definition)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            player.Deck.Clear();
            player.Hand.Clear();
            player.Board.Clear();
            player.Graveyard.Clear();
            player.MulliganBuffer.Clear();

            int serial = 0;
            foreach (var entry in definition.Entries)
            {
                if (entry == null || entry.Card == null) continue;
                for (int i = 0; i < entry.Count; i++)
                {
                    serial++;
                    player.Deck.Add(new CardInstance
                    {
                        // Örnek: "p0-archer-07". Oyuncu numarası içinde olduğu için iki oyuncu arasında çakışmaz.
                        InstanceId = $"p{player.PlayerId}-{entry.Card.CardId}-{serial:00}",
                        CardId = entry.Card.CardId,
                        OwnerId = player.PlayerId,
                        CurrentPower = entry.Card.BasePower,
                        Zone = CardZone.Deck
                    });
                }
            }
        }

        /// <summary>Fisher-Yates karıştırma. Rastgelelik dışarıdan (host'tan) verilir.</summary>
        public static void Shuffle(List<CardInstance> cards, Random rng)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = cards[i];
                cards[i] = cards[j];
                cards[j] = temp;
            }
        }

        /// <summary>
        /// Destenin üstünden (0. indeks) en fazla count kart çekip ele koyar.
        /// Deste yetmezse çekebildiği kadar çeker; boş destede hiçbir şey yapmaz. Çekilen kart sayısını döndürür.
        /// </summary>
        public static int Draw(PlayerState player, int count)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            int drawn = 0;
            while (drawn < count && player.Deck.Count > 0)
            {
                var card = player.Deck[0];
                player.Deck.RemoveAt(0);
                card.Zone = CardZone.Hand;
                player.Hand.Add(card);
                drawn++;
            }
            return drawn;
        }

        /// <summary>Kartı destenin altına geri koyar (karıştırmaz) ve gücünü sıfırlar.</summary>
        public static void ReturnToDeck(PlayerState player, CardInstance card, CardDatabase database)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (card == null) throw new ArgumentNullException(nameof(card));

            var data = database?.Get(card.CardId);
            if (data != null) card.CurrentPower = data.BasePower;
            card.Zone = CardZone.Deck;
            player.Deck.Add(card);
        }
    }
}
