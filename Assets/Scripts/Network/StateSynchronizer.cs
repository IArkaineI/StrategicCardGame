using System;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class StateSynchronizer : NetworkBehaviour
{
    public static StateSynchronizer Instance { get; private set; }

    // Temel oyun durumu değişkenleri (Tüm istemciler okuyabilir, sadece sunucu yazar)
    public NetworkVariable<int> CurrentTurnPlayerId = new NetworkVariable<int>(-1);
    public NetworkVariable<int> TurnNumber = new NetworkVariable<int>(0);
    public NetworkVariable<long> StateRevision = new NetworkVariable<long>(0);
    public NetworkVariable<int> Player0Score = new NetworkVariable<int>(0);
    public NetworkVariable<int> Player1Score = new NetworkVariable<int>(0);

    public event Action<PlayerView> OnViewSynchronized;

    private IGameEngine _gameEngine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Host tarafında GameEngine referansını bağlar ve durum değişimlerini dinlemeye başlar.
    /// </summary>
    public void BindGameEngine(IGameEngine engine)
    {
        if (_gameEngine != null)
        {
            _gameEngine.StateChanged -= HandleEngineStateChanged;
        }

        _gameEngine = engine;

        if (_gameEngine != null)
        {
            _gameEngine.StateChanged += HandleEngineStateChanged;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (_gameEngine != null)
        {
            _gameEngine.StateChanged -= HandleEngineStateChanged;
        }
    }

    /// <summary>
    /// Sunucuda oyun durumu her değiştiğinde tüm bağlı oyunculara kendi gizlilik filtreli görünümlerini yollar.
    /// </summary>
    public void BroadcastStateToAllPlayers()
    {
        if (!IsServer || _gameEngine == null) return;

        foreach (var clientPair in NetworkManager.Singleton.ConnectedClients)
        {
            if (clientPair.Value.PlayerObject != null &&
                clientPair.Value.PlayerObject.TryGetComponent(out NetworkPlayer netPlayer))
            {
                int viewerId = netPlayer.SeatPlayerId.Value;
                if (viewerId < 0) continue;

                // GameEngine her oyuncu için kendi elini açık, rakibin elini gizli oluşturur
                PlayerView personalizedView = _gameEngine.CreateView(viewerId);
                if (personalizedView == null) continue;

                // Özet NetworkVariable değerlerini güncelle
                CurrentTurnPlayerId.Value = personalizedView.CurrentPlayerId;
                TurnNumber.Value = personalizedView.TurnNumber;
                StateRevision.Value = personalizedView.Revision;

                if (personalizedView.Players != null && personalizedView.Players.Length >= 2)
                {
                    Player0Score.Value = personalizedView.Players[0].Score;
                    Player1Score.Value = personalizedView.Players[1].Score;
                }

                // Sadece o oyuncunun bilgisayarına özel görünümü gönder
                netPlayer.SendPrivateViewToOwner(personalizedView);
            }
        }
    }

    private void HandleEngineStateChanged()
    {
        BroadcastStateToAllPlayers();
    }

    public void NotifyLocalViewChanged(PlayerView newView)
    {
        OnViewSynchronized?.Invoke(newView);
    }
}
