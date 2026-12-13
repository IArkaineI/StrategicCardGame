// Dosya: Assets/Scripts/Cards/MulliganManager.cs
// Mulligan (kart değiştirme) kuralları — GAME_RULES.md:
// - Değiştirilen kart geçici alana (MulliganBuffer) gider, desteden yeni kart çekilir.
// - Aynı instance mulligan bitene kadar tekrar çekilemez (çünkü destede değil, geçici alanda).
// - Yeni çekilen kart da değiştirilebilir. Hazır olan oyuncu artık değiştiremez.
// - Mulligan bitince geçici alandaki kartlar desteye döner ve deste karıştırılır.

using System;
using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public static class MulliganManager
    {
        /// <summary>
        /// Elden bir kartı değiştirir. Başarılıysa true.
        /// Hak yoksa, oyuncu hazırsa, kart elde değilse veya destede kart kalmadıysa hiçbir şey değişmez ve false döner.
        /// </summary>
        public static bool TrySwap(PlayerState player, string instanceId)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsReady) return false;
            if (player.MulligansRemaining <= 0) return false;
            if (player.Deck.Count == 0) return false;   // yerine çekilecek kart yoksa el 10'un altına düşmesin

            var card = HandManager.FindInHand(player, instanceId);
            if (card == null) return false;

            player.Hand.Remove(card);
            card.Zone = CardZone.MulliganBuffer;
            player.MulliganBuffer.Add(card);

            DeckManager.Draw(player, 1);
            player.MulligansRemaining--;
            return true;
        }

        /// <summary>Geçici alandaki kartları desteye geri koyar, desteyi karıştırır ve oyuncuyu hazır yapar.</summary>
        public static void Finish(PlayerState player, Random rng, CardDatabase database)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.IsReady) return;

            foreach (var card in player.MulliganBuffer)
                DeckManager.ReturnToDeck(player, card, database);
            player.MulliganBuffer.Clear();

            DeckManager.Shuffle(player.Deck, rng);
            player.IsReady = true;
        }
    }
}
