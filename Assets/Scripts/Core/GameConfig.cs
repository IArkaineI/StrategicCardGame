using UnityEngine;

namespace Core
{
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Config/GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Deste Ayarları")]
        public int deckSize = 25;
        public int startingHandSize = 10;

        [Header("Mulligan Ayarları")]
        public int maxMulligans = 3;

        [Header("Oyun Ayarları")]
        public int roundCount = 1;
        public bool enableCoinFlipCompensation = false;
    }
}