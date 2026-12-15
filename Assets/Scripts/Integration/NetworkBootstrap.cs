using StrategicCardGame.Cards;
using Unity.Netcode;
using UnityEngine;

namespace StrategicCardGame.Integration
{
    /// <summary>
    /// Ağ sahnesinde GameEngineAdapter'ı otomatik kurar.
    /// Sadece sunucu (Host) tarafında çalışır. Inspector bağlantısı gerekmez.
    /// </summary>
    public class NetworkBootstrap : MonoBehaviour
    {
        private bool _initialized;

        private void Update()
        {
            if (_initialized) return;

            // Sadece sunucuda çalış
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

            // Adaptör sahnede zaten varsa dokunma
            var adapter = FindFirstObjectByType<GameEngineAdapter>();
            if (adapter != null)
            {
                _initialized = true;
                return;
            }

            var gameManager = FindFirstObjectByType<Core.GameManager>();
            var gameEngine = FindFirstObjectByType<Core.GameEngine>();
            var turnManager = FindFirstObjectByType<Core.TurnManager>();
            var boardManager = FindFirstObjectByType<Core.BoardManager>();
            var scoreManager = FindFirstObjectByType<Core.ScoreManager>();
            var cardSystem = FindFirstObjectByType<CardSystem>();

            if (gameManager == null || gameEngine == null || turnManager == null ||
                boardManager == null || scoreManager == null || cardSystem == null)
            {
                Debug.LogWarning("[NetworkBootstrap] Core nesneleri sahnede henüz yok, bekleniyor...");
                return;
            }

            adapter = gameObject.AddComponent<GameEngineAdapter>();
            adapter.Initialize(gameManager, gameEngine, turnManager, boardManager, scoreManager, cardSystem);
            Debug.Log("[NetworkBootstrap] GameEngineAdapter kuruldu.");

            _initialized = true;
        }
    }
}