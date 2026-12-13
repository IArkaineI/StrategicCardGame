using UnityEngine;
namespace StrategicCardGame.Shared
{
    [CreateAssetMenu(menuName = "Strategic Card Game/Card")]
    public sealed class CardData : ScriptableObject
    {
        public string CardId;
        public string CardName;
        [TextArea] public string Description;
        public Sprite Artwork;
        [Min(1)] public int BasePower = 1;
        public AbilityType Ability;
        [Min(0)] public int AbilityValue;
        public TargetType Target;
    }
}
