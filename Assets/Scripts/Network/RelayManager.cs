using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instance { get; private set; }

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

    public async Task EnsureInitializedAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            // Aynı bilgisayarda 2 pencere test edilirken kimlik çakışmasını önler
            AuthenticationService.Instance.SwitchProfile($"Player_{UnityEngine.Random.Range(10000, 99999)}");
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async Task<string> CreateRelayAsync(int maxConnections = 1)
    {
        try
        {
            await EnsureInitializedAsync();

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            // "dtls" güvenli UDP bağlantısıdır (Relay için standart seçenek)
            var relayServerData = allocation.ToRelayServerData("dtls");
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(relayServerData);

            Debug.Log($"Relay odası oluşturuldu! Join Code: {joinCode}");
            return joinCode;
        }
        catch (Exception e)
        {
            Debug.LogError($"Relay oluşturma hatası: {e.Message}");
            return null;
        }
    }

    public async Task<bool> JoinRelayAsync(string joinCode)
    {
        try
        {
            await EnsureInitializedAsync();

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            var relayServerData = joinAllocation.ToRelayServerData("dtls");
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(relayServerData);

            Debug.Log($"Relay odasına başarıyla katılındı: {joinCode}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Relay katılma hatası: {e.Message}");
            return false;
        }
    }
}