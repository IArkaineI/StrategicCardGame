// Dosya: Assets/Scripts/Cards/MulliganManager.cs
// Mulligan kuralları:
// - Değiştirilen kart geçici alana gider, desteden yeni kart çekilir; el yine 10 kart kalır.
// - Aynı kopya mulligan bitene kadar tekrar çekilemez (destede değil, geçici alanda).
// - Mulligan'ı bitiren oyuncu artık değiştiremez.
// - Bitince geçici alandaki kartlar desteye döner ve deste karıştırılır.

using System;
using Core;

namespace StrategicCardGame.Cards
{
    public static class MulliganManager
    {
        public static bool TrySwap(PlayerCards player, string instanceId)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsMulliganDone) return false;
            if (player.MulligansRemaining <= 0) return false;
            if (player.Deck.Count == 0) return false;

            var card = player.FindInHand(instanceId);
            if (card == null) return false;

            player.Hand.Remove(card);
            card.ChangeZone(CardZone.Deck);   // Core'da ayrı bir "geçici alan" bölgesi yok
            player.MulliganBuffer.Add(card);

            DeckManager.Draw(player, 1);
            player.MulligansRemaining--;
            return true;
        }

        public static void Finish(PlayerCards player, Random rng)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsMulliganDone) return;

            foreach (var card in player.MulliganBuffer)
                DeckManager.ReturnToDeck(player, card);
            player.MulliganBuffer.Clear();

            DeckManager.Shuffle(player.Deck, rng);
            player.IsMulliganDone = true;
        }
    }
}
