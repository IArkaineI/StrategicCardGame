using System;
using UnityEngine;
namespace StrategicCardGame.Shared
{
    [Serializable] public sealed class DeckEntry
    {
        public CardData Card;
        [Min(1)] public int Count = 1;
    }
    [CreateAssetMenu(menuName = "Strategic Card Game/Deck")]
    public sealed class DeckDefinition : ScriptableObject
    {
        public DeckEntry[] Entries = new DeckEntry[0];
    }
}
