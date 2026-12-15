using System;
using Unity.Netcode;
using UnityEngine;
using StrategicCardGame.Shared;

public class NetworkDebugUI : MonoBehaviour
{
    private string _joinCodeInput = "";
    private string _statusMessage = "Hazır";
    private bool _callbacksRegistered;
    private bool _waitingForClientConnection;
    private float _connectTimer;
    private int mySeat = -1;
    private Vector2 _scroll;

    private const float ConnectTimeoutSeconds = 15f;

    private void Update()
    {
        if (!_callbacksRegistered && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
            _callbacksRegistered = true;
        }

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
        GUILayout.BeginArea(new Rect(20, 20, 340, 650));
        _scroll = GUILayout.BeginScrollView(_scroll);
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
            int playerCount = nm.IsServer ? nm.ConnectedClientsIds.Count : 2;

            GUILayout.Label($"Rol: {role}");
            GUILayout.Label($"Bağlı Oyuncu Sayısı: {playerCount}");
            GUILayout.Space(10);

            DrawView();
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawView()
    {
        var view = NetworkPlayer.LocalPlayer != null ? NetworkPlayer.LocalPlayer.LatestView : null;

        if (NetworkPlayer.LocalPlayer != null && NetworkPlayer.LocalPlayer.SeatPlayerId.Value >= 0)
        {
            mySeat = NetworkPlayer.LocalPlayer.SeatPlayerId.Value;
        }

        if (view == null)
        {
            GUILayout.Label("View bekleniyor...");
            return;
        }

        GUILayout.Label($"Rev: {view.Revision}  Faz: {view.Phase}");
        GUILayout.Label($"Sıra: Oyuncu {view.CurrentPlayerId}  Tur: {view.TurnNumber}");

        if (view.Players != null && view.Players.Length >= 2)
        {
            GUILayout.Label($"Puan: {view.Players[0].Score} - {view.Players[1].Score}");
        }

        GUILayout.Space(8);
        GUILayout.Label("--- Elin ---");

        if (view.OwnHand == null)
        {
            GUILayout.Label("(el yok)");
        }
        else
        {
            foreach (var card in view.OwnHand)
            {
                if (card != null)
                    GUILayout.Label($"{card.CardId} ({card.CurrentPower})");
            }
        }

        GUILayout.Space(8);
        GUILayout.Label("--- Sahalar ---");

        if (view.Players != null)
        {
            for (int id = 0; id < view.Players.Length; id++)
            {
                var p = view.Players[id];
                if (p == null) continue;

                GUILayout.Label($"Oyuncu {id} (El: {p.HandCount}, Deste: {p.DeckCount})");

                if (p.Board != null)
                {
                    foreach (var card in p.Board)
                    {
                        if (card != null)
                            GUILayout.Label($"  {card.CardId} ({card.CurrentPower})");
                    }
                }
            }
        }

        GUILayout.Space(10);
        GUILayout.Label("--- Hamle ---");

        if (view.CurrentPlayerId != mySeat)
        {
            GUILayout.Label("Bekle: Sende değil");
        }
        else
        {
            if (view.OwnHand != null)
            {
                foreach (var card in view.OwnHand)
                {
                    if (card == null) continue;

                    if (GUILayout.Button($"Oyna: {card.CardId} ({card.CurrentPower})", GUILayout.Height(28)))
                    {
                        SendPlayCard(card.InstanceId);
                    }
                }
            }

            GUILayout.Space(6);

            if (GUILayout.Button("PAS", GUILayout.Height(30)))
            {
                SendPass();
            }
        }
    }

    private void SendPlayCard(string instanceId)
    {
        if (NetworkCommandGateway.Instance == null)
        {
            Debug.LogError("[UI] NetworkCommandGateway yok!");
            return;
        }

        var view = NetworkPlayer.LocalPlayer != null ? NetworkPlayer.LocalPlayer.LatestView : null;

        var cmd = new GameCommand
        {
            CommandId = Guid.NewGuid().ToString(),
            Type = CommandType.PlayCard,
            CardInstanceId = instanceId,
            TargetInstanceId = null,
            ExpectedRevision = view != null ? view.Revision : 0
        };

        Debug.Log($"[UI] Kart oynama komutu gönderildi: {instanceId}");
        NetworkCommandGateway.Instance.Send(cmd);
    }

    private void SendPass()
    {
        if (NetworkCommandGateway.Instance == null)
        {
            Debug.LogError("[UI] NetworkCommandGateway yok!");
            return;
        }

        var view = NetworkPlayer.LocalPlayer != null ? NetworkPlayer.LocalPlayer.LatestView : null;

        var cmd = new GameCommand
        {
            CommandId = Guid.NewGuid().ToString(),
            Type = CommandType.Pass,
            CardInstanceId = null,
            TargetInstanceId = null,
            ExpectedRevision = view != null ? view.Revision : 0
        };

        Debug.Log("[UI] PAS komutu gönderildi");
        NetworkCommandGateway.Instance.Send(cmd);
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