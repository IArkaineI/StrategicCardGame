// Dosya: Assets/Scripts/Cards/PlayerCards.cs
// Bir oyuncunun destesi, eli ve mulligan bilgisi. Saha (board) burada değil, Core'daki BoardManager'da.

using System.Collections.Generic;
using Core;

namespace StrategicCardGame.Cards
{
    public class PlayerCards
    {
        public int PlayerId { get; }

        public readonly List<CardInstance> Deck = new List<CardInstance>();
        public readonly List<CardInstance> Hand = new List<CardInstance>();

        /// <summary>Mulligan'da değiştirilen kartların geçici alanı. Mulligan bitince desteye döner.</summary>
        public readonly List<CardInstance> MulliganBuffer = new List<CardInstance>();

        public int MulligansRemaining { get; set; }
        public bool IsMulliganDone { get; set; }

        public PlayerCards(int playerId)
        {
            PlayerId = playerId;
        }

        public void Clear()
        {
            Deck.Clear();
            Hand.Clear();
            MulliganBuffer.Clear();
            MulligansRemaining = 0;
            IsMulliganDone = false;
        }

        public CardInstance FindInHand(string instanceId) => Hand.Find(c => c.instanceId == instanceId);
    }
}
