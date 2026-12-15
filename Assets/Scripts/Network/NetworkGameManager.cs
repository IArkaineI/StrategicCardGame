using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class NetworkGameManager : NetworkBehaviour
{
    private const int MaxPlayers = 2;

    public static NetworkGameManager Instance { get; private set; }

    [Header("Oyun Ayarları")]
    [SerializeField] private GameConfig defaultGameConfig;

    public event Action OnMatchStarted;
    public event Action<string> OnPlayerDisconnected;

    // Server yazar, herkes okur. Client tarafında doğru oyuncu sayısı için.
    public NetworkVariable<int> ConnectedPlayerCount = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private IGameEngine _gameEngine;
    private bool _matchInProgress;
    private readonly Dictionary<ulong, int> _clientToSeatMap = new Dictionary<ulong, int>();

    public bool IsMatchInProgress => _matchInProgress;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // DontDestroyOnLoad bilerek kaldırıldı (sahneye yerleştirilmiş NetworkObject).
    }

    public override void OnDestroy()
    {
        base.OnDestroy();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void OnNetworkSpawn()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

        if (IsServer)
        {
            ConnectedPlayerCount.Value = NetworkManager.Singleton.ConnectedClientsIds.Count;
            TryStartMatch();
        }
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    /// <summary>
    /// Core ekibinin yazdığı GameEngine örneğini ağ yöneticisine bağlar.
    /// </summary>
    public void RegisterGameEngine(IGameEngine engine)
    {
        _gameEngine = engine;

        if (StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.BindGameEngine(engine);
        }

        if (NetworkCommandGateway.Instance != null)
        {
            NetworkCommandGateway.Instance.BindGameEngine(engine);
        }
    }

    /// <summary>NetworkPlayer spawn olunca sunucuda çağrılır.</summary>
    public void AssignSeat(ulong clientId, NetworkPlayer player)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        if (!_clientToSeatMap.TryGetValue(clientId, out int seatId))
        {
            seatId = FindFreeSeat();

            if (seatId < 0)
            {
                Debug.LogWarning("Oda dolu! Yeni oyuncu kabul edilmiyor.");
                nm.DisconnectClient(clientId);
                return;
            }

            _clientToSeatMap[clientId] = seatId;
        }

        player.SeatPlayerId.Value = seatId;
        Debug.Log($"Koltuk atandı -> ClientId: {clientId}, Koltuk: {seatId}");

        UpdatePlayerCount();
        TryStartMatch();
    }

    /// <summary>En küçük boş koltuk numarasını döndürür. Boş yoksa -1.</summary>
    private int FindFreeSeat()
    {
        for (int seat = 0; seat < MaxPlayers; seat++)
        {
            if (!_clientToSeatMap.ContainsValue(seat))
            {
                return seat;
            }
        }
        return -1;
    }

    private void HandleClientConnected(ulong clientId)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        Debug.Log($"Client bağlandı: {clientId}, toplam: {nm.ConnectedClientsIds.Count}");
        UpdatePlayerCount();
        TryStartMatch();
    }

    private void UpdatePlayerCount()
    {
        if (IsSpawned && IsServer)
        {
            ConnectedPlayerCount.Value = NetworkManager.Singleton.ConnectedClientsIds.Count;
        }
    }

    private void TryStartMatch()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer || !IsSpawned || _matchInProgress) return;

        // Hem 2 bağlantı hem 2 koltuk hazır olmalı
        if (nm.ConnectedClientsIds.Count == MaxPlayers && _clientToSeatMap.Count == MaxPlayers)
        {
            StartMultiplayerMatch();
        }
    }

    private void StartMultiplayerMatch()
    {
        _matchInProgress = true;
        int randomSeed = UnityEngine.Random.Range(1, int.MaxValue);
        Debug.Log($"2 oyuncu bağlandı! Maç başlatılıyor... Seed: {randomSeed}");

        if (_gameEngine != null)
        {
            _gameEngine.StartMatch(defaultGameConfig, randomSeed);
            if (StateSynchronizer.Instance != null)
            {
                StateSynchronizer.Instance.BroadcastStateToAllPlayers();
            }
        }
        else
        {
            Debug.LogWarning("IGameEngine henüz atanmadı, ağ bağlantısı hazır ancak oyun motoru bekleniyor.");
        }

        NotifyMatchStartedClientRpc();
    }

    [ClientRpc]
    private void NotifyMatchStartedClientRpc()
    {
        _matchInProgress = true;
        Debug.Log("İstemci tarafında maç başladı!");
        OnMatchStarted?.Invoke();
    }

    /// <summary>
    /// Herhangi bir oyuncunun bağlantısı koptuğunda (veya Host kapattığında) devreye girer.
    /// </summary>
    private void HandleClientDisconnected(ulong clientId)
    {
        Debug.LogWarning($"Bağlantı koptu! ClientId: {clientId}");

        var nm = NetworkManager.Singleton;
        if (nm == null) return;

        if (nm.IsServer)
        {
            _clientToSeatMap.Remove(clientId);
            UpdatePlayerCount();

            if (_matchInProgress)
            {
                _matchInProgress = false;
                _gameEngine?.AbortMatch();
                if (IsSpawned)
                {
                    NotifyMatchAbortedClientRpc("Rakibin bağlantısı koptu. Maç sonlandırıldı.");
                }
            }
        }
        else if (clientId == NetworkManager.ServerClientId || clientId == nm.LocalClientId)
        {
            _matchInProgress = false;
            OnPlayerDisconnected?.Invoke("Sunucu ile bağlantı kesildi.");
        }
    }

    [ClientRpc]
    private void NotifyMatchAbortedClientRpc(string reason)
    {
        _matchInProgress = false;
        Debug.LogWarning($"Maç iptal edildi: {reason}");
        OnPlayerDisconnected?.Invoke(reason);
    }
}