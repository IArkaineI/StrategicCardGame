using Unity.Netcode;
using UnityEngine;

public class NetworkDebugUI : MonoBehaviour
{
    private string _joinCodeInput = "";
    private string _statusMessage = "Hazır";
    private bool _callbacksRegistered;
    private bool _waitingForClientConnection;
    private float _connectTimer;

    private const float ConnectTimeoutSeconds = 15f;

    private void Update()
    {
        // NetworkManager hazır olunca olaylara abone ol
        if (!_callbacksRegistered && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            _callbacksRegistered = true;
        }

        // Client gerçekten bağlanamazsa zaman aşımı
        if (_waitingForClientConnection)
        {
            _connectTimer += Time.deltaTime;
            if (_connectTimer >= ConnectTimeoutSeconds)
            {
                _waitingForClientConnection = false;
                _statusMessage = "Bağlantı zaman aşımına uğradı!";
                Debug.LogError("Client Relay'e bağlanamadı (zaman aşımı).");
                if (NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown();
            }
        }
    }

    private void OnDestroy()
    {
        if (_callbacksRegistered && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        var nm = NetworkManager.Singleton;
        Debug.Log($"[UI] Bağlanan ClientId: {clientId}");

        if (nm.IsServer && clientId != nm.LocalClientId)
        {
            _statusMessage = "Rakip bağlandı!";
        }
        else if (!nm.IsServer && clientId == nm.LocalClientId)
        {
            _waitingForClientConnection = false;
            _statusMessage = "Sunucuya GERÇEKTEN bağlanıldı!";
        }
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        Debug.LogWarning($"[UI] Bağlantı koptu: {clientId}");
        _waitingForClientConnection = false;
        _statusMessage = "Bağlantı koptu.";
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(20, 20, 320, 300));
        GUILayout.Label($"Durum: {_statusMessage}");

        var nm = NetworkManager.Singleton;
        bool isConnected = nm != null && (nm.IsServer || nm.IsConnectedClient);

        if (!isConnected)
        {
            if (GUILayout.Button("1. Oda Kur (Host)", GUILayout.Height(35)))
            {
                HostGame();
            }

            GUILayout.Space(10);
            GUILayout.Label("Oda Kodu Gir:");
            _joinCodeInput = GUILayout.TextField(_joinCodeInput, GUILayout.Height(30));

            if (GUILayout.Button("2. Odaya Katıl (Client)", GUILayout.Height(35)))
            {
                JoinGame();
            }
        }
        else
        {
            string role = nm.IsHost ? "Host (Oyuncu 0)" : "Client (Oyuncu 1)";
            // Sunucuda gerçek sayı; client'ta sunucuya bağlıysa host + ben = 2
            int playerCount = nm.IsServer ? nm.ConnectedClientsIds.Count : 2;

            GUILayout.Label($"Rol: {role}");
            GUILayout.Label($"Bağlı Oyuncu Sayısı: {playerCount}");
        }

        GUILayout.EndArea();
    }

    private async void HostGame()
    {
        _statusMessage = "Oda kuruluyor...";
        string code = await LobbyManager.Instance.CreateLobbyAsync();
        if (!string.IsNullOrEmpty(code))
        {
            _joinCodeInput = code;
            _statusMessage = $"Oda kuruldu! Kod: {code}";
            GUIUtility.systemCopyBuffer = code;
        }
        else
        {
            _statusMessage = "Oda kurulamadı!";
        }
    }

    private async void JoinGame()
    {
        if (string.IsNullOrWhiteSpace(_joinCodeInput))
        {
            _statusMessage = "Lütfen oda kodu girin!";
            return;
        }

        _statusMessage = "Odaya bağlanılıyor...";
        bool started = await LobbyManager.Instance.JoinLobbyByCodeAsync(_joinCodeInput.Trim());

        if (started)
        {
            // StartClient() sadece denemeyi başlatır; gerçek bağlantıyı callback bekler
            _statusMessage = "Sunucuyla el sıkışılıyor...";
            _connectTimer = 0f;
            _waitingForClientConnection = true;
        }
        else
        {
            _statusMessage = "Bağlantı başarısız!";
        }
    }
}
