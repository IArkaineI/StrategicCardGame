// Dosya: Assets/Scripts/Cards/CardDeck.cs
// Başlangıç destesinin içeriği: hangi karttan kaç adet. İki oyuncu da aynı desteyi kullanır.
// Oluşturma: Tools → Card System → Create Starter Deck Assets (ya da Create → Cards → Card Deck)

using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace StrategicCardGame.Cards
{
    [Serializable]
    public class CardDeckEntry
    {
        public CardData card;
        [Min(1)] public int count = 1;
    }

    [CreateAssetMenu(fileName = "StarterDeck", menuName = "Cards/Card Deck")]
    public class CardDeck : ScriptableObject
    {
        public List<CardDeckEntry> entries = new List<CardDeckEntry>();

        public int TotalCount
        {
            get
            {
                int total = 0;
                foreach (var e in entries)
                    if (e != null && e.card != null) total += e.count;
                return total;
            }
        }

        /// <summary>Destedeki farklı kart türleri (her biri bir kez).</summary>
        public CardData[] DistinctCards()
        {
            var list = new List<CardData>();
            foreach (var e in entries)
                if (e != null && e.card != null && !list.Contains(e.card)) list.Add(e.card);
            return list.ToArray();
        }
    }
}
