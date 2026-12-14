using System;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class NetworkCommandGateway : NetworkBehaviour, ICommandGateway
{
    public static NetworkCommandGateway Instance { get; private set; }

    public event Action<PlayerView> ViewChanged;
    public event Action<CommandResult> CommandCompleted;

    private PlayerView _currentView;
    private IGameEngine _gameEngine;

    public PlayerView CurrentView => _currentView;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.OnViewSynchronized += HandleViewUpdated;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.OnViewSynchronized -= HandleViewUpdated;
        }
    }

    public void BindGameEngine(IGameEngine engine)
    {
        _gameEngine = engine;
    }

    /// <summary>
    /// UI veya Kart sistemi bir hamle yapmak istediğinde bu metodu çağırır.
    /// Komutu ağ üzerinden Sunucuya (Host) iletir.
    /// </summary>
    public void Send(GameCommand command)
    {
        if (command == null)
        {
            Debug.LogWarning("Boş GameCommand gönderilmeye çalışıldı.");
            return;
        }

        if (!IsSpawned)
        {
            Debug.LogError("Ağ bağlantısı aktif değil, komut gönderilemedi.");
            return;
        }

        string commandJson = JsonUtility.ToJson(command);
        SubmitCommandServerRpc(commandJson);
    }

    /// <summary>
    /// İstemciden gelen komutu sunucuda doğrular ve GameEngine üzerinde çalıştırır.
    /// </summary>
    [ServerRpc(RequireOwnership = false)]
    private void SubmitCommandServerRpc(string commandJson, ServerRpcParams serverRpcParams = default)
    {
        if (_gameEngine == null)
        {
            Debug.LogError("Sunucuda IGameEngine bağlı değil!");
            return;
        }

        ulong senderClientId = serverRpcParams.Receive.SenderClientId;
        int authenticatedPlayerId = GetSeatIdByClientId(senderClientId);

        if (authenticatedPlayerId < 0)
        {
            Debug.LogWarning($"Yetkisiz veya koltuğu olmayan istemciden komut geldi: {senderClientId}");
            return;
        }

        GameCommand command = JsonUtility.FromJson<GameCommand>(commandJson);

        // Hile koruması: Oyuncunun kendi koltuk kimliğini (authenticatedPlayerId) sunucu belirler
        CommandResult result = _gameEngine.Execute(authenticatedPlayerId, command);

        // Komut sonucunu sadece komutu gönderen oyuncuya geri bildir
        string resultJson = JsonUtility.ToJson(result);
        ClientRpcParams replyParams = new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new[] { senderClientId }
            }
        };
        NotifyCommandResultClientRpc(resultJson, replyParams);

        // Eğer hamle kabul edildiyse tüm oyuncuların ekranını (gizlilik filtreli) güncelle
        if (result != null && result.Accepted && StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.BroadcastStateToAllPlayers();
        }
    }

    [ClientRpc]
    private void NotifyCommandResultClientRpc(string resultJson, ClientRpcParams clientRpcParams = default)
    {
        CommandResult result = JsonUtility.FromJson<CommandResult>(resultJson);
        CommandCompleted?.Invoke(result);
    }

    private void HandleViewUpdated(PlayerView newView)
    {
        _currentView = newView;
        ViewChanged?.Invoke(_currentView);
    }

    private int GetSeatIdByClientId(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
            client.PlayerObject != null &&
            client.PlayerObject.TryGetComponent(out NetworkPlayer netPlayer))
        {
            return netPlayer.SeatPlayerId.Value;
        }
        return -1;
    }
}