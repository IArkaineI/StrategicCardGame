// Dosya: Assets/Scripts/Cards/HandManager.cs
// Eldeki kartlarla ilgili küçük yardımcılar.

using System;
using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public static class HandManager
    {
        public static CardInstance FindInHand(PlayerState player, string instanceId)
        {
            if (player == null || string.IsNullOrEmpty(instanceId)) return null;
            return player.Hand.Find(c => c.InstanceId == instanceId);
        }

        public static bool IsInHand(PlayerState player, string instanceId) => FindInHand(player, instanceId) != null;

        /// <summary>Kartı elden çıkarır. Kart elde değilse false döner ve hiçbir şey değişmez.</summary>
        public static bool RemoveFromHand(PlayerState player, CardInstance card)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            return card != null && player.Hand.Remove(card);
        }

        public static bool IsEmpty(PlayerState player) => player == null || player.Hand.Count == 0;
    }
}
