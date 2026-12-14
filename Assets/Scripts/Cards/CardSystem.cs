// Dosya: Assets/Scripts/Cards/CardSystem.cs
// Kart ve deste sisteminin sahnedeki kapısı. Core (GameManager / GameEngine) sadece bu sınıfla konuşur.
//
// Sahnede kurulum:
//   1. GameManager'ın olduğu sahnede boş bir GameObject oluştur, adı "CardSystem".
//   2. Bu script'i ekle. Inspector'da Starter Deck = Assets/ScriptableObjects/Decks/StarterDeck,
//      Game Config = Core'un GameConfig asset'i.
//
// Core'un çağıracağı yerler:
//   GameManager.DrawStartingCards()  → cardSystem.SetupMatch();
//   Mulligan ekranında kart değiştir → cardSystem.Mulligan(oyuncu, instanceId);
//   Mulligan ekranında "Hazırım"     → cardSystem.FinishMulligan(oyuncu);  (OnMulliganCompleted'ı tetikler)
//   GameEngine.ResolveDrawCard()     → cardSystem.Draw(oyuncu, cardData.abilityValue);
//   Kart verisi gerekiyorsa          → cardSystem.GetCardData(cardId)
// Kart sahaya konunca (OnCardPlayedToBoard) elden otomatik çıkarılır.

using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace StrategicCardGame.Cards
{
    public class CardSystem : MonoBehaviour
    {
        [SerializeField] private CardDeck starterDeck;
        [SerializeField] private GameConfig gameConfig;

        [Tooltip("0 = her maçta farklı karıştırma. Test için sabit bir sayı verilebilir.")]
        [SerializeField] private int randomSeed = 0;

        private readonly PlayerCards[] _players = { new PlayerCards(0), new PlayerCards(1) };
        private CardDatabase _database;
        private System.Random _rng;

        public CardDeck StarterDeck => starterDeck;
        public PlayerCards GetPlayer(int playerId) => _players[playerId];
        public IReadOnlyList<CardInstance> GetHand(int playerId) => _players[playerId].Hand;
        public int GetDeckCount(int playerId) => _players[playerId].Deck.Count;
        public int GetMulligansRemaining(int playerId) => _players[playerId].MulligansRemaining;

        /// <summary>Destedeki bütün kart türleri. GameEngine'in "Card Database" alanı bunlarla doldurulabilir.</summary>
        public CardData[] AllCardData => starterDeck != null ? starterDeck.DistinctCards() : new CardData[0];

        private int StartingHandSize => gameConfig != null ? gameConfig.startingHandSize : 10;
        private int MaxMulligans => gameConfig != null ? gameConfig.maxMulligans : 3;

        private void Awake()
        {
            _database = CardDatabase.FromDeck(starterDeck);
        }

        private void OnEnable() => GameEvents.OnCardPlayedToBoard += HandleCardPlayed;
        private void OnDisable() => GameEvents.OnCardPlayedToBoard -= HandleCardPlayed;

        public CardData GetCardData(string cardId) => _database?.Get(cardId);

        /// <summary>İki oyuncunun destesini kurar, ayrı ayrı karıştırır ve başlangıç elini dağıtır.</summary>
        public void SetupMatch()
        {
            if (starterDeck == null)
            {
                Debug.LogError("[CardSystem] Starter Deck atanmamış.");
                return;
            }
            _database = CardDatabase.FromDeck(starterDeck);
            _rng = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);

            foreach (var player in _players)
            {
                player.Clear();
                DeckManager.BuildDeck(player, starterDeck);
                DeckManager.Shuffle(player.Deck, _rng);
                player.MulligansRemaining = MaxMulligans;
                DeckManager.Draw(player, StartingHandSize);
            }
            Debug.Log($"[CardSystem] Desteler hazır. El: {_players[0].Hand.Count}/{_players[1].Hand.Count}, " +
                      $"deste: {_players[0].Deck.Count}/{_players[1].Deck.Count}");
        }

        public bool Mulligan(int playerId, string instanceId) => MulliganManager.TrySwap(_players[playerId], instanceId);

        /// <summary>Mulligan'ı bitirir ve Core'a GameEvents.OnMulliganCompleted ile haber verir.</summary>
        public void FinishMulligan(int playerId)
        {
            var player = _players[playerId];
            if (player.IsMulliganDone) return;
            MulliganManager.Finish(player, _rng ?? new System.Random());
            GameEvents.OnMulliganCompleted?.Invoke(playerId);
        }

        public int Draw(int playerId, int count) => DeckManager.Draw(_players[playerId], count);

        public bool IsHandEmpty(int playerId) => HandManager.IsEmpty(_players[playerId]);

        private void HandleCardPlayed(CardInstance card, int playerId)
        {
            if (playerId < 0 || playerId > 1) return;
            HandManager.RemoveFromHand(_players[playerId], card);
        }
    }
}
