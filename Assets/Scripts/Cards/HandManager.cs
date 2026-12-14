// Dosya: Assets/Scripts/Cards/HandManager.cs
// Eldeki kartlarla ilgili küçük yardımcılar.

using Core;

namespace StrategicCardGame.Cards
{
    public static class HandManager
    {
        public static bool IsInHand(PlayerCards player, CardInstance card) =>
            player != null && card != null && player.Hand.Contains(card);

        /// <summary>Kartı elden çıkarır. Kart elde değilse false döner ve hiçbir şey değişmez.</summary>
        public static bool RemoveFromHand(PlayerCards player, CardInstance card) =>
            player != null && card != null && player.Hand.Remove(card);

        public static bool IsEmpty(PlayerCards player) => player == null || player.Hand.Count == 0;
    }
}
