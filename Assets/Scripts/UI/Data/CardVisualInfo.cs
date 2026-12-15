using StrategicCardGame.Shared;
using UnityEngine;

namespace StrategicCardGame.UI
{
    public sealed class CardVisualInfo
    {
        public string CardId { get; }
        public string CardName { get; }
        public string Description { get; }
        public Sprite Artwork { get; }
        public int BasePower { get; }
        public AbilityType Ability { get; }
        public int AbilityValue { get; }
        public TargetType Target { get; }

        public bool RequiresSingleTarget =>
            Target == TargetType.FriendlyCard || Target == TargetType.EnemyCard;

        public CardVisualInfo(
            string cardId,
            string cardName,
            string description,
            Sprite artwork,
            int basePower,
            AbilityType ability,
            int abilityValue,
            TargetType target)
        {
            CardId = cardId ?? string.Empty;
            CardName = string.IsNullOrWhiteSpace(cardName) ? CardId : cardName;
            Description = description ?? string.Empty;
            Artwork = artwork;
            BasePower = Mathf.Max(1, basePower);
            Ability = ability;
            AbilityValue = Mathf.Max(0, abilityValue);
            Target = target;
        }
    }
}
