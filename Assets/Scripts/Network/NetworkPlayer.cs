using System;
using StrategicCardGame.Shared;
using Unity.Netcode;
using UnityEngine;

public class NetworkPlayer : NetworkBehaviour
{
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

    public void SendPrivateViewToOwner(PlayerView view)
    {
        if (!IsServer) return;

        string json = JsonUtility.ToJson(view);
        Debug.Log($"[NetworkPlayer] View gönderiliyor -> ClientId: {OwnerClientId}, uzunluk: {json?.Length}");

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
        if (string.IsNullOrEmpty(viewJson))
        {
            Debug.LogError("[NetworkPlayer] Boş view geldi!");
            return;
        }

        LatestView = JsonUtility.FromJson<PlayerView>(viewJson);

        if (LatestView == null)
        {
            Debug.LogError("[NetworkPlayer] View çözülemedi! Uzunluk: " + viewJson.Length);
            return;
        }

        int handCount = LatestView.OwnHand != null ? LatestView.OwnHand.Length : -1;
        Debug.Log($"[NetworkPlayer] View geldi. Rev: {LatestView.Revision}, Faz: {LatestView.Phase}, El: {handCount}");

        OnLocalViewUpdated?.Invoke(LatestView);

        if (StateSynchronizer.Instance != null)
        {
            StateSynchronizer.Instance.NotifyLocalViewChanged(LatestView);
        }
    }
}