using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private TurnManager turnManager;
        [SerializeField] private BoardManager boardManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private GameEngine gameEngine;
        [SerializeField] private WinConditionManager winConditionManager;

        private GameState currentState;
        private int[] playerMulliganReady;

        public GameState CurrentState => currentState;
        public GameConfig Config => gameConfig;
        public PlayerState GetPlayerState(int playerId) =>
            new PlayerState(playerId, turnManager, scoreManager, boardManager);

        private void Awake()
        {
            playerMulliganReady = new int[2] { 0, 0 };
        }

        private void Start()
        {
            // Ağ sahnesinde maçı ağ kodu başlatır, burada otomatik başlatma yok.
            if (SceneManager.GetActiveScene().name == "NetworkTestScene")
            {
                Debug.Log("[GameManager] Ağ sahnesi: otomatik başlatma kapalı.");
                return;
            }

            // Test için otomatik başlat
            StartGame();
        }

        private void OnEnable()
        {
            GameEvents.OnMulliganCompleted += OnMulliganCompleted;
        }

        private void OnDisable()
        {
            GameEvents.OnMulliganCompleted -= OnMulliganCompleted;
        }

        [ContextMenu("Start Game")]
        public void StartGame()
        {
            ChangeState(GameState.InitializingGame);
        }

        // Hedef seçimi sırasında kullanılır: StartPlaying'i tekrar çalıştırmadan durum değiştirir
        public void BeginAbilityResolution() => SetState(GameState.ResolvingAbility);
        public void EndAbilityResolution() => SetState(GameState.Playing);

        private void SetState(GameState newState)
        {
            Debug.Log($"[GameManager] State değişti: {currentState} -> {newState}");
            currentState = newState;
            GameEvents.OnGameStateChanged?.Invoke(newState);
        }

        public void ChangeState(GameState newState)
        {
            SetState(newState);

            switch (newState)
            {
                case GameState.InitializingGame:
                    InitializeGame();
                    break;
                case GameState.DrawingCards:
                    DrawStartingCards();
                    break;
                case GameState.Mulligan:
                    StartMulligan();
                    break;
                case GameState.CoinFlip:
                    PerformCoinFlip();
                    break;
                case GameState.Playing:
                    StartPlaying();
                    break;
                case GameState.GameOver:
                    EndGame();
                    break;
            }
        }

        private void InitializeGame()
        {
            Debug.Log("[GameManager] Oyun başlatılıyor...");
            boardManager.ResetBoard();
            scoreManager.ResetScores();
            turnManager.ResetTurns();
            Invoke(nameof(OnGameInitialized), 0.5f);
        }

        private void OnGameInitialized()
        {
            ChangeState(GameState.DrawingCards);
        }

        private void DrawStartingCards()
        {
            Debug.Log("[GameManager] Başlangıç kartları çekiliyor...");
            if (GameEvents.OnStartingCardsRequested == null)
            {
                Debug.LogError("[GameManager] Kart sistemi olaya abone değil!");
                return;
            }

            GameEvents.OnCardsDrawing?.Invoke(0);
            GameEvents.OnCardsDrawing?.Invoke(1);
            GameEvents.OnStartingCardsRequested.Invoke();
            Invoke(nameof(OnCardsDrawn), 0.5f);
        }

        private void OnCardsDrawn()
        {
            for (int id = 0; id < 2; id++)
            {
                GameEvents.OnCardsDrawn?.Invoke(id, gameConfig.startingHandSize);
            }
            ChangeState(GameState.Mulligan);
        }

        private void StartMulligan()
        {
            Debug.Log("[GameManager] Mulligan aşaması başladı");
            playerMulliganReady[0] = 0;
            playerMulliganReady[1] = 0;
        }

        private void OnMulliganCompleted(int playerId)
        {
            playerMulliganReady[playerId] = 1;
            Debug.Log($"[GameManager] Oyuncu {playerId + 1} mulligan'ı tamamladı");

            if (playerMulliganReady[0] == 1 && playerMulliganReady[1] == 1)
            {
                Invoke(nameof(ChangeToCoinFlip), 0.5f);
            }
        }

        private void ChangeToCoinFlip()
        {
            ChangeState(GameState.CoinFlip);
        }

        private void PerformCoinFlip()
        {
            Debug.Log("[GameManager] Yazı-tura atılıyor...");
            int firstPlayer = Random.Range(0, 2);
            turnManager.SetFirstPlayer(firstPlayer);
            GameEvents.OnCoinFlipResult?.Invoke(firstPlayer);
            Debug.Log($"[GameManager] İlk oyuncu: Oyuncu {firstPlayer + 1}");
            Invoke(nameof(ChangeToPlaying), 1f);
        }

        private void ChangeToPlaying()
        {
            ChangeState(GameState.Playing);
        }

        private void StartPlaying()
        {
            Debug.Log("[GameManager] Oyun başladı");
            turnManager.StartTurn();
        }

        private void EndGame()
        {
            Debug.Log("[GameManager] Oyun bitti");
            int winner = winConditionManager.DetermineWinner();
            GameEvents.OnGameEnded?.Invoke(winner);
        }

        public void EndGameNow()
        {
            ChangeState(GameState.GameOver);
        }
    }
}