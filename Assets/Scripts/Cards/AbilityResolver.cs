// Dosya: Assets/Scripts/Cards/AbilityResolver.cs
// Kart yeteneklerini uygular. Kart sahaya konduktan SONRA Core tarafından çağrılır.
// Kurallar (GAME_RULES.md):
// - Yetenek bir kez, oynandığında çalışır.
// - Hasar ve güçlendirme yalnızca sahadaki kartlara uygulanır.
// - Hedef geçersizse veya yoksa yetenek etkisiz kalır (hata yok).
// - Gücü 0 veya altına düşen kart mezarlığa gider.
// - Alan güçlendirmesi oynanan kartın kendisini hariç tutar.
// - Boş desteden çekme etkisizdir.

using System.Collections.Generic;
using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public static class AbilityResolver
    {
        /// <summary>Bu kartın yeteneği oyuncunun bir hedef seçmesini gerektiriyor mu?</summary>
        public static bool RequiresTarget(CardData data)
        {
            if (data == null) return false;
            return data.Target == TargetType.EnemyCard || data.Target == TargetType.FriendlyCard;
        }

        /// <summary>
        /// Oynanan kart için seçilebilecek hedefler. UI vurgulama için, Core doğrulama için kullanabilir.
        /// Hedef gerektirmeyen kartlarda boş liste döner.
        /// </summary>
        public static List<CardInstance> GetValidTargets(MatchState state, CardInstance playedCard, CardData data)
        {
            var result = new List<CardInstance>();
            if (state == null || playedCard == null || data == null) return result;

            var owner = GetPlayer(state, playedCard.OwnerId);
            var opponent = GetPlayer(state, 1 - playedCard.OwnerId);
            if (owner == null || opponent == null) return result;

            if (data.Target == TargetType.EnemyCard)
            {
                result.AddRange(opponent.Board);
            }
            else if (data.Target == TargetType.FriendlyCard)
            {
                foreach (var card in owner.Board)
                    if (card != playedCard) result.Add(card);   // "seçilen DİĞER dost kart"
            }
            return result;
        }

        public static bool IsValidTarget(MatchState state, CardInstance playedCard, CardData data, string targetInstanceId)
        {
            if (string.IsNullOrEmpty(targetInstanceId)) return false;
            foreach (var card in GetValidTargets(state, playedCard, data))
                if (card.InstanceId == targetInstanceId) return true;
            return false;
        }

        /// <summary>Yeteneği uygular. Geçersiz veya eksik hedefte hiçbir şey yapmaz.</summary>
        public static void Resolve(MatchState state, CardInstance playedCard, CardData data, string targetInstanceId)
        {
            if (state == null || playedCard == null || data == null) return;
            if (playedCard.Zone != CardZone.Board) return;   // sözleşme: kart önce sahaya konur

            var owner = GetPlayer(state, playedCard.OwnerId);
            var opponent = GetPlayer(state, 1 - playedCard.OwnerId);
            if (owner == null || opponent == null) return;

            int value = data.AbilityValue;

            switch (data.Ability)
            {
                case AbilityType.Damage:
                {
                    var target = FindValidTarget(state, playedCard, data, targetInstanceId);
                    if (target != null) Damage(opponent, target, value);
                    break;
                }
                case AbilityType.Boost:
                {
                    var target = FindValidTarget(state, playedCard, data, targetInstanceId);
                    if (target != null) target.CurrentPower += value;
                    break;
                }
                case AbilityType.AreaDamage:
                {
                    // Liste değişeceği için kopyası üzerinde dönülür
                    foreach (var card in opponent.Board.ToArray())
                        Damage(opponent, card, value);
                    break;
                }
                case AbilityType.AreaBoost:
                {
                    foreach (var card in owner.Board)
                        if (card != playedCard) card.CurrentPower += value;
                    break;
                }
                case AbilityType.DrawCard:
                {
                    DeckManager.Draw(owner, value);
                    break;
                }
                case AbilityType.None:
                default:
                    break;
            }
        }

        // ---------- yardımcılar ----------

        private static CardInstance FindValidTarget(MatchState state, CardInstance playedCard, CardData data, string targetInstanceId)
        {
            if (string.IsNullOrEmpty(targetInstanceId)) return null;
            foreach (var card in GetValidTargets(state, playedCard, data))
                if (card.InstanceId == targetInstanceId) return card;
            return null;
        }

        private static void Damage(PlayerState boardOwner, CardInstance target, int amount)
        {
            target.CurrentPower -= amount;
            if (target.CurrentPower <= 0)
            {
                boardOwner.Board.Remove(target);
                target.Zone = CardZone.Graveyard;
                boardOwner.Graveyard.Add(target);
            }
        }

        private static PlayerState GetPlayer(MatchState state, int playerId)
        {
            if (playerId < 0 || playerId >= state.Players.Length) return null;
            return state.Players[playerId];
        }
    }
}
