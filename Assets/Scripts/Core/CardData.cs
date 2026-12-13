using UnityEngine;

namespace Core
{
    [CreateAssetMenu(fileName = "NewCard", menuName = "Cards/CardData")]
    public class CardData : ScriptableObject
    {
        [Header("Temel Bilgiler")]
        public string cardId;
        public string cardName;
        [TextArea]
        public string description;

        [Header("Görsel")]
        public Sprite artwork;

        [Header("Oyun Mekanikleri")]
        public int basePower;
        public AbilityType abilityType;
        public int abilityValue;
        public TargetType targetType;
    }
}