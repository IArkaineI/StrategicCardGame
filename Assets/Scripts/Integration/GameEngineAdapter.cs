// Dosya: Assets/Scripts/Integration/GameEngineAdapter.cs
// Ağ kodu (Shared.IGameEngine) ile Core + kart sistemi arasındaki tercüman.
//
// Neden burada?
//   Core.asmdef yüzünden Core, Shared'ı ve CardSystem'i göremez.
//   Bu klasör (Assembly-CSharp) ise üçünü de görür. Bu yüzden köprü burada durur;
//   Core, kart sistemi ve 25 kart asset'i hiç değişmez.
//
// Ne yapar?
//   - Ağdan gelen GameCommand'ı Core/CardSystem çağrılarına çevirir:
//       Mulligan       → CardSystem.Mulligan
//       FinishMulligan → CardSystem.FinishMulligan
//       PlayCard       → GameEngine.TryPlayCard (+ hedefli yetenekte GameEngine.OnTargetSelected)
//       Pass           → GameEngine.TryPass
//   - Core'un durumunu oyuncuya özel PlayerView'a çevirir (rakibin eli gizli kalır).
//   - Core'da bir şey değişince StateChanged ile ağ koduna haber verir (karede en fazla bir kez).
//
// Sahnede kurulum:
//   NetworkBootstrap bu script'i otomatik ekler ve Initialize ile bağlar.
//   Inspector'dan elle bağlamaya gerek yok.

using System;
using System.Collections.Generic;
using StrategicCardGame.Cards;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

using CoreCard = Core.CardInstance;
using NetCard = StrategicCardGame.Shared.CardInstance;

namespace StrategicCardGame.Integration
{
    public class GameEngineAdapter : MonoBehaviour, IGameEngine
    {
        [Header("Core")]
        [SerializeField] private Core.GameManager gameManager;
        [SerializeField] private Core.GameEngine gameEngine;
        [SerializeField] private Core.TurnManager turnManager;
        [SerializeField] private Core.BoardManager boardManager;
        [SerializeField] private Core.ScoreManager scoreManager;

        [Header("Kart sistemi")]
        [SerializeField] private CardSystem cardSystem;

        public event Action StateChanged;

        private long _revision;
        private bool _dirty;
        private bool _aborted;
        private bool _registered;
        private MatchResult _result = MatchResult.Pending;

        // Mezarlıktaki kartın kime ait olduğunu bilmek için: instanceId → oyuncu
        private readonly Dictionary<string, int> _owners = new Dictionary<string, int>();

        // ---------------------------------------------------------------- Unity

        private void OnEnable()
        {
            Core.GameEvents.OnGameStateChanged += HandleStateChanged;
            Core.GameEvents.OnTurnChanged += HandleTwoInts;
            Core.GameEvents.OnCardDrawn += HandleCard;
            Core.GameEvents.OnCardPlayedToBoard += HandleCardPlayed;
            Core.GameEvents.OnCardDestroyed += HandleCard;
            Core.GameEvents.OnCardPowerChanged += HandleCardInt;
            Core.GameEvents.OnScoreChanged += HandleTwoInts;
            Core.GameEvents.OnMulliganCompleted += HandleInt;
            Core.GameEvents.OnPlayerPassed += HandleInt;
            Core.GameEvents.OnGameEnded += HandleGameEnded;
        }

        private void OnDisable()
        {
            Core.GameEvents.OnGameStateChanged -= HandleStateChanged;
            Core.GameEvents.OnTurnChanged -= HandleTwoInts;
            Core.GameEvents.OnCardDrawn -= HandleCard;
            Core.GameEvents.OnCardPlayedToBoard -= HandleCardPlayed;
            Core.GameEvents.OnCardDestroyed -= HandleCard;
            Core.GameEvents.OnCardPowerChanged -= HandleCardInt;
            Core.GameEvents.OnScoreChanged -= HandleTwoInts;
            Core.GameEvents.OnMulliganCompleted -= HandleInt;
            Core.GameEvents.OnPlayerPassed -= HandleInt;
            Core.GameEvents.OnGameEnded -= HandleGameEnded;
        }

        private void Update()
        {
            // Ağ objeleri sahnede geç oluşabilir; hazır olana kadar kaydı dene.
            if (_registered) return;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
            var network = NetworkGameManager.Instance;
            if (network == null) return;
            network.RegisterGameEngine(this);
            _registered = StateSynchronizer.Instance != null && NetworkCommandGateway.Instance != null;
        }

        /// <summary>NetworkBootstrap tarafından çağrılır; Inspector'dan bağlamaya gerek kalmaz.</summary>
        public void Initialize(Core.GameManager gm, Core.GameEngine ge, Core.TurnManager tm,
            Core.BoardManager bm, Core.ScoreManager sm, CardSystem cs)
        {
            gameManager = gm;
            gameEngine = ge;
            turnManager = tm;
            boardManager = bm;
            scoreManager = sm;
            cardSystem = cs;
            _registered = false;
        }

        private void LateUpdate() => Flush();

        // ---------------------------------------------------------------- IGameEngine

        public void StartMatch(GameConfig config, int seed)
        {
            _aborted = false;
            _result = MatchResult.Pending;
            _owners.Clear();
            cardSystem.SetRandomSeed(seed);
            gameManager.StartGame();
            MarkDirty();
            Flush();
        }

        public CommandResult Execute(int authenticatedPlayerId, GameCommand command)
        {
            string error = Validate(authenticatedPlayerId, command);
            if (error == null)
            {
                error = Run(authenticatedPlayerId, command);
            }

            bool accepted = error == null;
            if (accepted)
            {
                MarkDirty();
                Flush();
            }
            else
            {
                Debug.LogWarning($"[GameEngineAdapter] Komut reddedildi ({command?.Type}): {error}");
            }

            return new CommandResult
            {
                CommandId = command?.CommandId,
                Accepted = accepted,
                Error = error,
                Revision = _revision
            };
        }

        public PlayerView CreateView(int viewerId)
        {
            if (viewerId < 0 || viewerId > 1) return null;

            var view = new PlayerView
            {
                ViewerId = viewerId,
                Revision = _revision,
                Phase = CurrentPhase(),
                CurrentPlayerId = turnManager.CurrentPlayerId,
                TurnNumber = turnManager.TurnNumber,
                MulligansRemaining = cardSystem.GetMulligansRemaining(viewerId),
                Result = _result,
                OwnHand = Convert(cardSystem.GetHand(viewerId), viewerId),
                Players = new PublicPlayerView[2]
            };

            for (int id = 0; id < 2; id++)
            {
                view.Players[id] = new PublicPlayerView
                {
                    PlayerId = id,
                    Score = scoreManager.PlayerScores[id],
                    HandCount = cardSystem.GetHand(id).Count,
                    DeckCount = cardSystem.GetDeckCount(id),
                    GraveyardCount = CountGraveyard(id),
                    IsReady = cardSystem.GetPlayer(id).IsMulliganDone,
                    HasPassed = turnManager.HasPassed(id),
                    Board = Convert(boardManager.GetPlayerCards(id), id)
                };
            }

            return view;
        }

        public void AbortMatch()
        {
            _aborted = true;
            _result = MatchResult.Aborted;
            MarkDirty();
            Flush();
        }

        // ---------------------------------------------------------------- Komutlar

        private string Validate(int playerId, GameCommand command)
        {
            if (command == null) return "Komut boş.";
            if (_aborted) return "Maç iptal edildi.";
            if (playerId < 0 || playerId > 1) return "Geçersiz oyuncu.";
            if (command.ExpectedRevision > 0 && command.ExpectedRevision != _revision)
                return "Eski durum: ekranı yenile ve tekrar dene.";
            return null;
        }

        // Hata yoksa null döner.
        private string Run(int playerId, GameCommand command)
        {
            var state = gameManager.CurrentState;
            var player = cardSystem.GetPlayer(playerId);

            switch (command.Type)
            {
                case CommandType.Mulligan:
                    if (state != Core.GameState.Mulligan) return "Mulligan aşamasında değiliz.";
                    if (player.IsMulliganDone) return "Mulligan zaten bitti.";
                    return cardSystem.Mulligan(playerId, command.CardInstanceId)
                        ? null
                        : "Kart değiştirilemedi (hak bitti, kart elde değil ya da deste boş).";

                case CommandType.FinishMulligan:
                    if (state != Core.GameState.Mulligan) return "Mulligan aşamasında değiliz.";
                    if (player.IsMulliganDone) return "Mulligan zaten bitti.";
                    cardSystem.FinishMulligan(playerId);
                    return null;

                case CommandType.PlayCard:
                    return PlayCard(playerId, command);

                case CommandType.Pass:
                    return gameEngine.TryPass(playerId) ? null : "Pas geçilemedi.";

                default:
                    return "Bilinmeyen komut.";
            }
        }

        private string PlayCard(int playerId, GameCommand command)
        {
            CoreCard card = cardSystem.GetPlayer(playerId).FindInHand(command.CardInstanceId);
            if (card == null) return "Kart elde değil.";

            // Hedefli yetenekte hedefi kart oynanmadan ÖNCE kontrol et.
            // Böylece geçersiz hedef yüzünden GameEngine "hedef bekliyor" durumunda takılmaz.
            CoreCard target = null;
            var data = cardSystem.GetCardData(card.cardId);
            var targets = SingleTargetOptions(data, playerId);
            if (targets != null && targets.Count > 0)
            {
                target = targets.Find(t => t.instanceId == command.TargetInstanceId);
                if (target == null) return "Bu kart için geçerli bir hedef seçilmeli.";
            }

            if (!gameEngine.TryPlayCard(card, playerId)) return "Kart oynanamadı.";

            if (target != null && !gameEngine.OnTargetSelected(playerId, target))
            {
                Debug.LogError("[GameEngineAdapter] Kart oynandı ama hedef kabul edilmedi.");
            }
            return null;
        }

        // Damage → rakibin sahası, Boost → kendi sahası (kart henüz sahada değil, kendini seçemez).
        // Diğer yeteneklerde null döner (hedef gerekmez).
        private List<CoreCard> SingleTargetOptions(Core.CardData data, int playerId)
        {
            if (data == null) return null;
            switch (data.abilityType)
            {
                case Core.AbilityType.Damage: return boardManager.GetPlayerCards(1 - playerId);
                case Core.AbilityType.Boost: return boardManager.GetPlayerCards(playerId);
                default: return null;
            }
        }

        // ---------------------------------------------------------------- Görünüm

        private GamePhase CurrentPhase()
        {
            if (_aborted) return GamePhase.Aborted;
            switch (gameManager.CurrentState)
            {
                case Core.GameState.InitializingGame: return GamePhase.Initializing;
                case Core.GameState.DrawingCards: return GamePhase.DrawingCards;
                case Core.GameState.Mulligan: return GamePhase.Mulligan;
                case Core.GameState.CoinFlip: return GamePhase.CoinFlip;
                case Core.GameState.Playing: return GamePhase.Playing;
                case Core.GameState.ResolvingAbility: return GamePhase.ResolvingAbility;
                case Core.GameState.GameOver: return GamePhase.GameOver;
                default: return GamePhase.WaitingForPlayers;
            }
        }

        private static NetCard[] Convert(IReadOnlyList<CoreCard> cards, int ownerId)
        {
            var result = new NetCard[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                result[i] = new NetCard
                {
                    InstanceId = cards[i].instanceId,
                    CardId = cards[i].cardId,
                    OwnerId = ownerId,
                    CurrentPower = cards[i].currentPower,
                    Zone = ConvertZone(cards[i].currentZone)
                };
            }
            return result;
        }

        private static CardZone ConvertZone(Core.CardZone zone)
        {
            switch (zone)
            {
                case Core.CardZone.Deck: return CardZone.Deck;
                case Core.CardZone.Hand: return CardZone.Hand;
                case Core.CardZone.Board: return CardZone.Board;
                default: return CardZone.Graveyard;
            }
        }

        private int CountGraveyard(int playerId)
        {
            int count = 0;
            foreach (var card in boardManager.Graveyard)
            {
                if (_owners.TryGetValue(card.instanceId, out int owner) && owner == playerId) count++;
            }
            return count;
        }

        // ---------------------------------------------------------------- Olaylar

        private void MarkDirty() => _dirty = true;

        // Aynı karede gelen olayları tek bir StateChanged'e toplar.
        private void Flush()
        {
            if (!_dirty) return;
            _dirty = false;
            _revision++;
            StateChanged?.Invoke();
        }

        private void HandleStateChanged(Core.GameState state) => MarkDirty();
        private void HandleCard(CoreCard card) => MarkDirty();
        private void HandleCardInt(CoreCard card, int value) => MarkDirty();
        private void HandleInt(int value) => MarkDirty();
        private void HandleTwoInts(int a, int b) => MarkDirty();

        private void HandleCardPlayed(CoreCard card, int playerId)
        {
            if (card != null) _owners[card.instanceId] = playerId;
            MarkDirty();
        }

        private void HandleGameEnded(int winner)
        {
            // Core: 0 = berabere, 1 = Oyuncu 1, 2 = Oyuncu 2
            _result = winner == 1 ? MatchResult.Player0Wins
                    : winner == 2 ? MatchResult.Player1Wins
                    : MatchResult.Draw;
            MarkDirty();
        }
    }
}