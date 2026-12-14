// Dosya: Assets/Scripts/Cards/AbilityResolver.cs
// Kart yeteneklerini uygular (Core modelleriyle). Kart sahaya konduktan SONRA çağrılır.
// Sahalar (board) Core'daki BoardManager'da tutulduğu için listeler dışarıdan verilir.
// - Hasar/güçlendirme yalnızca sahadaki kartlara. Geçersiz hedefte etkisiz.
// - Gücü 0'a düşen kart için destroyCard çağrılır (Core'da: boardManager.DestroyCard).
// - Alan güçlendirmesi oynanan kartın kendisini hariç tutar. Boş desteden çekme etkisiz.

using System;
using System.Collections.Generic;
using Core;

namespace StrategicCardGame.Cards
{
    public static class AbilityResolver
    {
        public static bool RequiresTarget(CardData data) =>
            data != null && (data.targetType == TargetType.EnemyCard || data.targetType == TargetType.FriendlyCard);

        /// <summary>Hedef seçilebilecek kartlar. Hedef gerekmiyorsa boş liste.</summary>
        public static List<CardInstance> GetValidTargets(CardData data, CardInstance playedCard,
                                                         IList<CardInstance> ownBoard, IList<CardInstance> enemyBoard)
        {
            var result = new List<CardInstance>();
            if (data == null) return result;

            if (data.targetType == TargetType.EnemyCard && enemyBoard != null)
                result.AddRange(enemyBoard);
            else if (data.targetType == TargetType.FriendlyCard && ownBoard != null)
                foreach (var c in ownBoard) if (c != playedCard) result.Add(c);   // "diğer" dost kart
            return result;
        }

        /// <summary>
        /// Yeteneği uygular.
        /// owner: kart çekme için oynayan oyuncunun destesi/eli.
        /// destroyCard: gücü 0'a düşen kart için çağrılır; null ise kart listeden çıkarılıp card.Destroy() yapılır.
        /// </summary>
        public static void Resolve(CardData data, CardInstance playedCard, string targetInstanceId,
                                   List<CardInstance> ownBoard, List<CardInstance> enemyBoard,
                                   PlayerCards owner, Action<CardInstance> destroyCard = null)
        {
            if (data == null || playedCard == null) return;
            int value = data.abilityValue;

            switch (data.abilityType)
            {
                case AbilityType.Damage:
                {
                    var target = FindTarget(data, playedCard, targetInstanceId, ownBoard, enemyBoard);
                    if (target != null) Damage(target, value, enemyBoard, destroyCard);
                    break;
                }
                case AbilityType.Boost:
                {
                    var target = FindTarget(data, playedCard, targetInstanceId, ownBoard, enemyBoard);
                    if (target != null) Boost(target, value);
                    break;
                }
                case AbilityType.AreaDamage:
                    if (enemyBoard != null)
                        foreach (var c in enemyBoard.ToArray()) Damage(c, value, enemyBoard, destroyCard);
                    break;
                case AbilityType.AreaBoost:
                    if (ownBoard != null)
                        foreach (var c in ownBoard) if (c != playedCard) Boost(c, value);
                    break;
                case AbilityType.DrawCard:
                    if (owner != null) DeckManager.Draw(owner, value);
                    break;
            }
        }

        private static CardInstance FindTarget(CardData data, CardInstance playedCard, string targetInstanceId,
                                               IList<CardInstance> ownBoard, IList<CardInstance> enemyBoard)
        {
            if (string.IsNullOrEmpty(targetInstanceId)) return null;
            foreach (var c in GetValidTargets(data, playedCard, ownBoard, enemyBoard))
                if (c.instanceId == targetInstanceId) return c;
            return null;
        }

        private static void Damage(CardInstance target, int amount, List<CardInstance> board, Action<CardInstance> destroyCard)
        {
            target.ModifyPower(-amount);
            GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
            if (target.currentPower > 0) return;

            if (destroyCard != null) destroyCard(target);
            else
            {
                board?.Remove(target);
                target.Destroy();
            }
        }

        private static void Boost(CardInstance target, int amount)
        {
            target.ModifyPower(amount);
            GameEvents.OnCardPowerChanged?.Invoke(target, target.currentPower);
        }
    }
}
