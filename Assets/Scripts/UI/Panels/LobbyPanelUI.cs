using System;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class LobbyPanelUI : MonoBehaviour
    {
        [Header("Panel References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text roomCodeText;
        [SerializeField] private TMP_InputField roomCodeInput;

        [Header("Buttons")]
        [SerializeField] private Button offlineDemoButton;
        [SerializeField] private Button createRoomButton;
        [SerializeField] private Button copyCodeButton;
        [SerializeField] private Button joinRoomButton;

        [Header("Online Scene Integration")]
        [SerializeField] private bool disableLegacyNetworkDebugUI = true;

        [Header("Status Colors")]
        [SerializeField] private Color normalStatusColor = new Color(0.84f, 0.89f, 0.96f, 1f);
        [SerializeField] private Color successStatusColor = new Color(0.38f, 0.90f, 0.50f, 1f);
        [SerializeField] private Color errorStatusColor = new Color(0.95f, 0.38f, 0.38f, 1f);

        public event Action OfflineDemoRequested;
        public event Action OnlineMatchReady;

        private string _currentRoomCode = string.Empty;
        private bool _isBusy;
        private bool _isWaitingInOnlineSession;
        private bool _isHiddenByMatch;
        private bool _isSubscribedToNetwork;
        private NetworkGameManager _boundNetworkGameManager;
        private NetworkCommandGateway _boundNetworkGateway;

        private void Awake()
        {
            if (offlineDemoButton != null)
            {
                offlineDemoButton.onClick.AddListener(HandleOfflineDemoClicked);
            }

            if (createRoomButton != null)
            {
                createRoomButton.onClick.AddListener(HandleCreateRoomClicked);
            }

            if (copyCodeButton != null)
            {
                copyCodeButton.onClick.AddListener(HandleCopyCodeClicked);
            }

            if (joinRoomButton != null)
            {
                joinRoomButton.onClick.AddListener(HandleJoinRoomClicked);
            }
        }

        private void OnEnable()
        {
            DisableLegacyDebugOverlayIfConfigured();
            TryBindNetworkEvents();
        }

        private void Start()
        {
            if (!_isHiddenByMatch)
            {
                Show();
            }
        }

        private void Update()
        {
            if (!_isSubscribedToNetwork && panelRoot != null && panelRoot.activeSelf)
            {
                TryBindNetworkEvents();
            }
        }

        private void OnDestroy()
        {
            if (offlineDemoButton != null)
            {
                offlineDemoButton.onClick.RemoveListener(HandleOfflineDemoClicked);
            }

            if (createRoomButton != null)
            {
                createRoomButton.onClick.RemoveListener(HandleCreateRoomClicked);
            }

            if (copyCodeButton != null)
            {
                copyCodeButton.onClick.RemoveListener(HandleCopyCodeClicked);
            }

            if (joinRoomButton != null)
            {
                joinRoomButton.onClick.RemoveListener(HandleJoinRoomClicked);
            }

            UnbindNetworkEvents();
        }

        public void Show(string initialStatus = null)
        {
            _isHiddenByMatch = false;
            _isBusy = false;
            _isWaitingInOnlineSession = false;
            DisableLegacyDebugOverlayIfConfigured();
            _currentRoomCode = string.Empty;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            if (titleText != null)
            {
                titleText.text = "STRATEGIC CARD GAME";
            }

            UpdateRoomCodeDisplay(string.Empty);
            SetInteractableState(true);
            SetStatus(
                string.IsNullOrWhiteSpace(initialStatus)
                    ? "Offline demo başlatabilir veya oda koduyla çevrimiçi maça bağlanabilirsiniz."
                    : initialStatus,
                normalStatusColor);

            TryBindNetworkEvents();
        }

        public void Hide()
        {
            _isHiddenByMatch = true;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleOfflineDemoClicked()
        {
            if (_isBusy) return;

            Hide();
            OfflineDemoRequested?.Invoke();
        }

        private async void HandleCreateRoomClicked()
        {
            if (_isBusy || _isWaitingInOnlineSession) return;

            LobbyManager lobbyManager = ResolveLobbyManager();
            if (lobbyManager == null)
            {
                SetStatus("Çevrimiçi lobi bu sahnede kurulu değil (LobbyManager bulunamadı). Offline Demo ile oynayabilirsiniz.", errorStatusColor);
                return;
            }

            _isBusy = true;
            SetInteractableState(false);
            SetStatus("Çevrimiçi oda oluşturuluyor...", normalStatusColor);

            bool created = false;
            try
            {
                string code = await lobbyManager.CreateLobbyAsync();
                if (!this) return;

                if (!string.IsNullOrWhiteSpace(code))
                {
                    created = true;
                    _isWaitingInOnlineSession = true;
                    _currentRoomCode = code;
                    UpdateRoomCodeDisplay(code);
                    SetStatus("Oda kodu hazır! Rakibin bağlanması bekleniyor...", successStatusColor);
                    TryBindNetworkEvents();
                }
                else
                {
                    SetStatus("Oda oluşturulamadı. Bağlantınızı veya Unity Services ayarlarını kontrol edin.", errorStatusColor);
                }
            }
            catch (Exception ex)
            {
                if (!this) return;
                Debug.LogError($"[LobbyPanelUI] CreateLobbyAsync failed: {ex.Message}", this);
                SetStatus("Oda oluşturulurken beklenmeyen bir hata oluştu.", errorStatusColor);
            }
            finally
            {
                if (this)
                {
                    _isBusy = false;
                    // Keep Create/Join locked once room is active so a second click cannot trigger StartHost failure.
                    SetInteractableState(!created);
                }
            }
        }

        private void HandleCopyCodeClicked()
        {
            if (string.IsNullOrWhiteSpace(_currentRoomCode)) return;

            GUIUtility.systemCopyBuffer = _currentRoomCode;
            SetStatus($"Oda kodu panoya kopyalandı: {_currentRoomCode}", successStatusColor);
        }

        private async void HandleJoinRoomClicked()
        {
            if (_isBusy || _isWaitingInOnlineSession) return;

            string enteredCode = roomCodeInput != null ? roomCodeInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(enteredCode))
            {
                SetStatus("Lütfen katılmak için geçerli bir oda kodu girin.", errorStatusColor);
                return;
            }

            LobbyManager lobbyManager = ResolveLobbyManager();
            if (lobbyManager == null)
            {
                SetStatus("Çevrimiçi lobi bu sahnede kurulu değil (LobbyManager bulunamadı).", errorStatusColor);
                return;
            }

            _isBusy = true;
            SetInteractableState(false);
            SetStatus($"Odaya bağlanılıyor ({enteredCode})...", normalStatusColor);

            bool joined = false;
            try
            {
                joined = await lobbyManager.JoinLobbyByCodeAsync(enteredCode);
                if (!this) return;

                if (joined)
                {
                    _isWaitingInOnlineSession = true;
                    SetStatus("Bağlantı başlatıldı! Maçın başlaması bekleniyor...", successStatusColor);
                    TryBindNetworkEvents();
                }
                else
                {
                    SetStatus("Odaya katılınamadı. Oda kodunu kontrol edip tekrar deneyin.", errorStatusColor);
                }
            }
            catch (Exception ex)
            {
                if (!this) return;
                Debug.LogError($"[LobbyPanelUI] JoinLobbyByCodeAsync failed: {ex.Message}", this);
                SetStatus("Odaya katılırken beklenmeyen bir hata oluştu.", errorStatusColor);
            }
            finally
            {
                if (this)
                {
                    _isBusy = false;
                    // Keep Join/Create locked while connecting to avoid duplicate StartClient/StartHost calls.
                    SetInteractableState(!joined);
                }
            }
        }

        private void TryBindNetworkEvents()
        {
            bool anyBound = false;

            if (_boundNetworkGameManager == null && NetworkGameManager.Instance != null)
            {
                _boundNetworkGameManager = NetworkGameManager.Instance;
                _boundNetworkGameManager.OnMatchStarted += HandleOnlineMatchStarted;
                _boundNetworkGameManager.OnPlayerDisconnected += HandleNetworkDisconnected;
                anyBound = true;
            }

            if (_boundNetworkGateway == null && NetworkCommandGateway.Instance != null)
            {
                _boundNetworkGateway = NetworkCommandGateway.Instance;
                _boundNetworkGateway.ViewChanged += HandleNetworkViewReceived;
                anyBound = true;
            }

            if (_boundNetworkGameManager != null && _boundNetworkGateway != null)
            {
                _isSubscribedToNetwork = true;
            }

            if (anyBound && _boundNetworkGateway != null && _boundNetworkGateway.CurrentView != null)
            {
                HandleOnlineMatchStarted();
            }
        }

        private void UnbindNetworkEvents()
        {
            if (_boundNetworkGameManager != null)
            {
                _boundNetworkGameManager.OnMatchStarted -= HandleOnlineMatchStarted;
                _boundNetworkGameManager.OnPlayerDisconnected -= HandleNetworkDisconnected;
                _boundNetworkGameManager = null;
            }

            if (_boundNetworkGateway != null)
            {
                _boundNetworkGateway.ViewChanged -= HandleNetworkViewReceived;
                _boundNetworkGateway = null;
            }

            _isSubscribedToNetwork = false;
        }

        private void HandleNetworkViewReceived(PlayerView view)
        {
            if (view == null) return;
            HandleOnlineMatchStarted();
        }

        private void HandleOnlineMatchStarted()
        {
            DisableLegacyDebugOverlayIfConfigured();
            if (panelRoot == null || !panelRoot.activeSelf) return;

            _isWaitingInOnlineSession = false;
            Hide();
            OnlineMatchReady?.Invoke();
        }

        private void HandleNetworkDisconnected(string reason)
        {
            _isWaitingInOnlineSession = false;
            if (panelRoot != null && panelRoot.activeSelf)
            {
                SetInteractableState(true);
                SetStatus(string.IsNullOrWhiteSpace(reason) ? "Bağlantı kesildi." : reason, errorStatusColor);
            }
        }

        private void UpdateRoomCodeDisplay(string code)
        {
            bool hasCode = !string.IsNullOrWhiteSpace(code);
            if (roomCodeText != null)
            {
                roomCodeText.text = hasCode ? $"Oda Kodu: {code}" : "Oda Kodu: -";
            }

            if (copyCodeButton != null)
            {
                copyCodeButton.gameObject.SetActive(hasCode);
                copyCodeButton.interactable = hasCode;
            }
        }

        private void SetInteractableState(bool interactable)
        {
            if (offlineDemoButton != null) offlineDemoButton.interactable = interactable;
            if (createRoomButton != null) createRoomButton.interactable = interactable;
            if (joinRoomButton != null) joinRoomButton.interactable = interactable;
            if (roomCodeInput != null) roomCodeInput.interactable = interactable;
        }

        private void SetStatus(string message, Color color)
        {
            if (statusText == null) return;

            statusText.text = message ?? string.Empty;
            statusText.color = color;
        }

        private void DisableLegacyDebugOverlayIfConfigured()
        {
            if (!disableLegacyNetworkDebugUI) return;

            GameUIController.DisableAllLegacyDebugOverlays();
        }

        private static LobbyManager ResolveLobbyManager()
        {
            if (LobbyManager.Instance != null) return LobbyManager.Instance;
            return FindFirstObjectByType<LobbyManager>();
        }
    }
}
