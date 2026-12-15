using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class NetworkCommandGateway : NetworkBehaviour, ICommandGateway
{
    // Bir istemci saniyede en fazla bu kadar komut gönderebilir.
    private const int MaxCommandsPerSecond = 10;

    public static NetworkCommandGateway Instance { get; private set; }

    public event Action<PlayerView> ViewChanged;
    public event Action<CommandResult> CommandCompleted;

    private PlayerView _currentView;
    private IGameEngine _gameEngine;

    // Sunucu tarafı hız sınırı sayaçları (istemci başına)
    private readonly Dictionary<ulong, float> _windowStart = new Dictionary<ulong, float>();
    private readonly Dictionary<ulong, int> _windowCount = new Dictionary<ulong, int>();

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

        SubmitCommandRpc(JsonUtility.ToJson(command));
    }

    /// <summary>
    /// İstemciden gelen komutu sunucuda doğrular ve GameEngine üzerinde çalıştırır.
    /// InvokePermission.Everyone = eski RequireOwnership = false davranışı.
    /// </summary>
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitCommandRpc(string commandJson, RpcParams rpcParams = default)
    {
        if (_gameEngine == null)
        {
            Debug.LogError("Sunucuda IGameEngine bağlı değil!");
            return;
        }

        ulong senderClientId = rpcParams.Receive.SenderClientId;

        if (!IsWithinRateLimit(senderClientId))
        {
            Debug.LogWarning($"Komut hız sınırı aşıldı, komut yok sayıldı. Client: {senderClientId}");
            return;
        }

        int authenticatedPlayerId = GetSeatIdByClientId(senderClientId);

        if (authenticatedPlayerId < 0)
        {
            Debug.LogWarning($"Yetkisiz veya koltuğu olmayan istemciden komut geldi: {senderClientId}");
            return;
        }

        if (NetworkGameManager.Instance != null && !NetworkGameManager.Instance.IsMatchInProgress)
        {
            Debug.LogWarning($"Maç başlamadı, komut reddedildi. Client: {senderClientId}");
            return;
        }

        GameCommand command = JsonUtility.FromJson<GameCommand>(commandJson);

        if (command == null)
        {
            Debug.LogWarning($"Geçersiz komut verisi. Client: {senderClientId}");
            return;
        }

        // Hile koruması: oyuncunun koltuk kimliğini (authenticatedPlayerId) sunucu belirler
        CommandResult result = _gameEngine.Execute(authenticatedPlayerId, command);

        // Komut sonucunu sadece komutu gönderen oyuncuya geri bildir
        if (result != null)
        {
            ClientRpcParams replyParams = new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { senderClientId }
                }
            };
            NotifyCommandResultClientRpc(JsonUtility.ToJson(result), replyParams);
        }

        // Hamle kabul edildiyse tüm oyuncuların ekranını (gizlilik filtreli) güncelle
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

    private bool IsWithinRateLimit(ulong clientId)
    {
        float now = Time.unscaledTime;

        if (!_windowStart.TryGetValue(clientId, out float start) || now - start >= 1f)
        {
            _windowStart[clientId] = now;
            _windowCount[clientId] = 1;
            return true;
        }

        _windowCount.TryGetValue(clientId, out int count);
        count++;
        _windowCount[clientId] = count;
        return count <= MaxCommandsPerSecond;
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