using UnityEngine;
namespace StrategicCardGame.Shared
{
    [CreateAssetMenu(menuName = "Strategic Card Game/Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public const int DeckSize = 25;
        public const int StartingHandSize = 10;
        public const int MaxMulligans = 3;
        public const int RoundCount = 1;
        public DeckDefinition Deck;
    }
}
