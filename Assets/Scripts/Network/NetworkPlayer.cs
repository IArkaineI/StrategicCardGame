using System;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class NetworkPlayer : NetworkBehaviour
{
    // Ağ üzerindeki oyuncu koltuk numarası (0 = Host, 1 = Client)
    public NetworkVariable<int> SeatPlayerId = new NetworkVariable<int>(
        -1,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public static NetworkPlayer LocalPlayer { get; private set; }
    public PlayerView LatestView { get; private set; }

    public event Action<PlayerView> OnLocalViewUpdated;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            LocalPlayer = this;
            Debug.Log("Yerel oyuncu ağa bağlandı.");
        }

        SeatPlayerId.OnValueChanged += HandleSeatChanged;

        // Koltuk atamasını oyuncu objesi hazır olunca sunucu yapar
        if (IsServer && NetworkGameManager.Instance != null)
        {
            NetworkGameManager.Instance.AssignSeat(OwnerClientId, this);
        }
    }

    public override void OnNetworkDespawn()
    {
        SeatPlayerId.OnValueChanged -= HandleSeatChanged;

        if (IsOwner && LocalPlayer == this)
        {
            LocalPlayer = null;
        }
    }

    private void HandleSeatChanged(int oldId, int newId)
    {
        if (IsOwner)
        {
            Debug.Log($"Oyuncu koltuk numarası atandı: {newId}");
        }
    }

    /// <summary>
    /// Sunucu (Host) tarafından çağrılır; sadece ilgili oyuncunun bilgisayarına (Owner)
    /// kendi gizli kartlarını içeren PlayerView paketini gönderir.
    /// </summary>
    public void SendPrivateViewToOwner(PlayerView view)
    {
        if (!IsServer) return;

        string json = JsonUtility.ToJson(view);
        ClientRpcParams rpcParams = new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new[] { OwnerClientId }
            }
        };

        ReceivePlayerViewClientRpc(json, rpcParams);
    }

    [ClientRpc]
    private void ReceivePlayerViewClientRpc(string viewJson, ClientRpcParams clientRpcParams = default)
    {
        LatestView = JsonUtility.FromJson<PlayerView>(viewJson);
        OnLocalViewUpdated?.Invoke(LatestView);

        // Gelen özel görünümü UI katmanına ilet.
        // NetworkCommandGateway.ViewChanged buradan beslenir.
        if (StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.NotifyLocalViewChanged(LatestView);
        }
    }
}