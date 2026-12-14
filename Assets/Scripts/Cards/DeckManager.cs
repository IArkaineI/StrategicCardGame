// Dosya: Assets/Scripts/Cards/DeckManager.cs
// Deste kurma, karıştırma ve kart çekme. Durumu kendisi tutmaz; verilen PlayerCards'ı değiştirir.

using System;
using System.Collections.Generic;
using Core;

namespace StrategicCardGame.Cards
{
    public static class DeckManager
    {
        /// <summary>Desteye göre oyuncunun destesini sıfırdan kurar. Deste, el ve mulligan alanı temizlenir.</summary>
        public static void BuildDeck(PlayerCards player, CardDeck deck)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (deck == null) throw new ArgumentNullException(nameof(deck));

            player.Deck.Clear();
            player.Hand.Clear();
            player.MulliganBuffer.Clear();

            foreach (var entry in deck.entries)
            {
                if (entry == null || entry.card == null) continue;
                for (int i = 0; i < entry.count; i++)
                    player.Deck.Add(new CardInstance(entry.card.cardId, entry.card.basePower)); // zone: Deck
            }
        }

        /// <summary>Fisher-Yates karıştırma.</summary>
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
        /// Destenin üstünden en fazla count kart çekip ele koyar. Boş destede hiçbir şey yapmaz.
        /// Her çekilen kart için Core'daki GameEvents.OnCardDrawn tetiklenir. Çekilen kart sayısını döndürür.
        /// </summary>
        public static int Draw(PlayerCards player, int count)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            int drawn = 0;
            while (drawn < count && player.Deck.Count > 0)
            {
                var card = player.Deck[0];
                player.Deck.RemoveAt(0);
                card.ChangeZone(CardZone.Hand);
                player.Hand.Add(card);
                drawn++;
                GameEvents.OnCardDrawn?.Invoke(card);
            }
            return drawn;
        }

        /// <summary>Kartı destenin altına geri koyar (karıştırmaz).</summary>
        public static void ReturnToDeck(PlayerCards player, CardInstance card)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (card == null) throw new ArgumentNullException(nameof(card));
            card.ChangeZone(CardZone.Deck);
            player.Deck.Add(card);
        }
    }
}
