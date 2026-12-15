using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

public class LobbyManager : MonoBehaviour
{
    public static LobbyManager Instance { get; private set; }

    private Lobby _currentLobby;
    private float _heartbeatTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        HandleLobbyHeartbeat();
    }

    private async void HandleLobbyHeartbeat()
    {
        if (_currentLobby == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost) return;

        _heartbeatTimer -= Time.deltaTime;
        if (_heartbeatTimer <= 0f)
        {
            _heartbeatTimer = 15f;
            try
            {
                await LobbyService.Instance.SendHeartbeatPingAsync(_currentLobby.Id);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Lobby heartbeat hatası: {e.Message}");
            }
        }
    }

    public async Task<string> CreateLobbyAsync()
    {
        try
        {
            // Host dışında 1 kişi daha bağlanacak
            string relayJoinCode = await RelayManager.Instance.CreateRelayAsync(1);
            if (string.IsNullOrEmpty(relayJoinCode)) return null;

            var options = new CreateLobbyOptions
            {
                IsPrivate = false,
                Data = new Dictionary<string, DataObject>
                {
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Member, relayJoinCode) }
                }
            };

            _currentLobby = await LobbyService.Instance.CreateLobbyAsync("KartOyunuOdasi", 2, options);

            bool hostStarted = NetworkManager.Singleton.StartHost();
            if (!hostStarted)
            {
                Debug.LogError("StartHost başarısız oldu.");
                return null;
            }

            Debug.Log($"Oda oluşturuldu! Oda Kodu: {_currentLobby.LobbyCode}");
            return _currentLobby.LobbyCode;
        }
        catch (Exception e)
        {
            Debug.LogError($"Oda kurma hatası: {e.Message}");
            return null;
        }
    }

    public async Task<bool> JoinLobbyByCodeAsync(string lobbyCode)
    {
        try
        {
            await RelayManager.Instance.EnsureInitializedAsync();

            _currentLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode);

            if (_currentLobby.Data != null && _currentLobby.Data.TryGetValue("RelayJoinCode", out var relayData))
            {
                bool relayJoined = await RelayManager.Instance.JoinRelayAsync(relayData.Value);
                if (!relayJoined)
                {
                    Debug.LogError("Relay odasına bağlanılamadı.");
                    return false;
                }

                // StartClient sadece bağlanma denemesini başlatır; gerçek bağlantı callback ile anlaşılır
                bool clientStarted = NetworkManager.Singleton.StartClient();
                Debug.Log($"StartClient sonucu: {clientStarted}");
                return clientStarted;
            }

            Debug.LogError("Lobide RelayJoinCode bulunamadı.");
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError($"Odaya katılma hatası: {e.Message}");
            return false;
        }
    }
}