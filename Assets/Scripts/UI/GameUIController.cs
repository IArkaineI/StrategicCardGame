using System;
using System.Collections;
using StrategicCardGame.Shared;
using StrategicCardGame.UI.Testing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace StrategicCardGame.UI
{
    public sealed class GameUIController : MonoBehaviour
    {
        [Header("Service Dependencies (Optional Override)")]
        [SerializeField] private MonoBehaviour gatewaySource;
        [SerializeField] private MonoBehaviour catalogSource;

        [Header("UI Panels")]
        [SerializeField] private StatusPanelUI statusPanel;
        [SerializeField] private HandUI handUI;
        [SerializeField] private EnemyHandUI enemyHandUI;
        [SerializeField] private BoardUI boardUI;
        [SerializeField] private MulliganPanelUI mulliganPanel;
        [SerializeField] private ResultPanelUI resultPanel;
        [SerializeField] private CardPreviewPanelUI cardPreviewPanel;
        [SerializeField] private LobbyPanelUI lobbyPanel;

        [Header("Feedback")]
        [SerializeField, Min(0.5f)] private float errorBannerDuration = 2.5f;

        [Header("Debug Cleanup")]
        [SerializeField] private bool suppressLegacyDebugOverlays = true;
        [SerializeField, Min(0f)] private float delayedSuppressionDuration = 5f;
        [SerializeField, Min(0.1f)] private float delayedSuppressionInterval = 0.5f;

        private ICommandGateway _gateway;
        private ICardCatalog _catalog;
        private PlayerView _currentView;

        private string _pendingCardInstanceId;
        private TargetType _pendingTargetType = TargetType.None;
        private Coroutine _errorBannerCoroutine;
        private Coroutine _debugSuppressionCoroutine;
        private NetworkGameManager _boundNetworkManager;

        private bool IsSelectingTarget => !string.IsNullOrEmpty(_pendingCardInstanceId);

        private void Awake()
        {
            EnsureEventSystemExists();
            SuppressLegacyDebugOverlaysIfEnabled();
            ResolveDependencies();
        }

        private void OnEnable()
        {
            ResolveDependencies();
            SubscribeUiEvents();
            SubscribeGatewayEvents();
        }

        private void Start()
        {
            SuppressLegacyDebugOverlaysIfEnabled();
            StartDelayedDebugSuppression();

            if (_gateway != null && _gateway.CurrentView != null)
            {
                lobbyPanel?.Hide();
                HandleViewChanged(_gateway.CurrentView);
            }
        }

        private void OnDisable()
        {
            UnsubscribeUiEvents();
            UnsubscribeGatewayEvents();
            UnbindNetworkDisconnect();
            StopErrorBannerCoroutine();
            StopDelayedDebugSuppression();
        }

        private void OnDestroy()
        {
            UnsubscribeUiEvents();
            UnsubscribeGatewayEvents();
            UnbindNetworkDisconnect();
            StopErrorBannerCoroutine();
            StopDelayedDebugSuppression();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (gatewaySource != null && !(gatewaySource is ICommandGateway))
            {
                Debug.LogWarning("[GameUIController] gatewaySource must implement ICommandGateway.", this);
                gatewaySource = null;
            }

            if (catalogSource != null && !(catalogSource is ICardCatalog))
            {
                Debug.LogWarning("[GameUIController] catalogSource must implement ICardCatalog.", this);
                catalogSource = null;
            }
        }
#endif

        public void SwitchGateway(ICommandGateway newGateway)
        {
            if (ReferenceEquals(_gateway, newGateway))
            {
                if (_gateway != null && _gateway.CurrentView != null)
                {
                    HandleViewChanged(_gateway.CurrentView);
                }
                return;
            }

            UnsubscribeGatewayEvents();
            _gateway = newGateway;
            SubscribeGatewayEvents();

            if (_gateway != null && _gateway.CurrentView != null)
            {
                HandleViewChanged(_gateway.CurrentView);
            }
        }

        private void ResolveDependencies()
        {
            if (_gateway == null)
            {
                if (NetworkCommandGateway.Instance != null && NetworkCommandGateway.Instance.IsSpawned)
                {
                    _gateway = NetworkCommandGateway.Instance;
                }
                else if (gatewaySource is ICommandGateway assignedGateway)
                {
                    _gateway = assignedGateway;
                }
                else if (NetworkCommandGateway.Instance != null && NetworkCommandGateway.Instance.isActiveAndEnabled)
                {
                    _gateway = NetworkCommandGateway.Instance;
                }
                else
                {
                    _gateway = FindFirstObjectByType<MockCommandGateway>();
                }
            }

            if (_catalog == null)
            {
                if (catalogSource is ICardCatalog assignedCatalog)
                {
                    _catalog = assignedCatalog;
                }
                else
                {
                    _catalog = FindFirstObjectByType<CoreCardCatalogAdapter>();
                }
            }
        }

        private void SubscribeGatewayEvents()
        {
            if (_gateway == null) return;

            _gateway.ViewChanged -= HandleViewChanged;
            _gateway.CommandCompleted -= HandleCommandCompleted;
            _gateway.ViewChanged += HandleViewChanged;
            _gateway.CommandCompleted += HandleCommandCompleted;
        }

        private void UnsubscribeGatewayEvents()
        {
            if (_gateway == null) return;

            _gateway.ViewChanged -= HandleViewChanged;
            _gateway.CommandCompleted -= HandleCommandCompleted;
        }

        private void SubscribeUiEvents()
        {
            if (statusPanel != null)
            {
                statusPanel.PassClicked += HandlePassClicked;
                statusPanel.CancelTargetClicked += HandleCancelTargetClicked;
            }

            if (handUI != null)
            {
                handUI.CardClicked += HandleHandCardClicked;
                handUI.CardHovered += HandleCardHovered;
                handUI.CardUnhovered += HandleCardUnhovered;
            }

            if (boardUI != null)
            {
                boardUI.TargetCardClicked += HandleBoardTargetClicked;
                boardUI.CardHovered += HandleCardHovered;
                boardUI.CardUnhovered += HandleCardUnhovered;
            }

            if (mulliganPanel != null)
            {
                mulliganPanel.CardSwapRequested += HandleMulliganSwapRequested;
                mulliganPanel.FinishMulliganRequested += HandleFinishMulliganRequested;
                mulliganPanel.CardHovered += HandleCardHovered;
                mulliganPanel.CardUnhovered += HandleCardUnhovered;
            }

            if (resultPanel != null)
            {
                resultPanel.RestartClicked += HandleRestartClicked;
                resultPanel.BackToLobbyClicked += HandleBackToLobbyClicked;
            }

            if (lobbyPanel != null)
            {
                lobbyPanel.OfflineDemoRequested += HandleOfflineDemoRequested;
                lobbyPanel.OnlineMatchReady += HandleOnlineMatchReady;
            }
        }

        private void UnsubscribeUiEvents()
        {
            if (statusPanel != null)
            {
                statusPanel.PassClicked -= HandlePassClicked;
                statusPanel.CancelTargetClicked -= HandleCancelTargetClicked;
            }

            if (handUI != null)
            {
                handUI.CardClicked -= HandleHandCardClicked;
                handUI.CardHovered -= HandleCardHovered;
                handUI.CardUnhovered -= HandleCardUnhovered;
            }

            if (boardUI != null)
            {
                boardUI.TargetCardClicked -= HandleBoardTargetClicked;
                boardUI.CardHovered -= HandleCardHovered;
                boardUI.CardUnhovered -= HandleCardUnhovered;
            }

            if (mulliganPanel != null)
            {
                mulliganPanel.CardSwapRequested -= HandleMulliganSwapRequested;
                mulliganPanel.FinishMulliganRequested -= HandleFinishMulliganRequested;
                mulliganPanel.CardHovered -= HandleCardHovered;
                mulliganPanel.CardUnhovered -= HandleCardUnhovered;
            }

            if (resultPanel != null)
            {
                resultPanel.RestartClicked -= HandleRestartClicked;
                resultPanel.BackToLobbyClicked -= HandleBackToLobbyClicked;
            }

            if (lobbyPanel != null)
            {
                lobbyPanel.OfflineDemoRequested -= HandleOfflineDemoRequested;
                lobbyPanel.OnlineMatchReady -= HandleOnlineMatchReady;
            }
        }

        private void HandleOfflineDemoRequested()
        {
            MockCommandGateway mock = gatewaySource as MockCommandGateway
                ?? GetComponent<MockCommandGateway>()
                ?? FindFirstObjectByType<MockCommandGateway>();
            if (mock == null)
            {
                Debug.LogError("[GameUIController] MockCommandGateway not found for Offline Demo.", this);
                lobbyPanel?.Show("Offline demo başlatılamadı (MockCommandGateway bulunamadı).");
                return;
            }

            UnbindNetworkDisconnect();
            ClearTargetSelectionState();
            StopErrorBannerCoroutine();
            cardPreviewPanel?.HideImmediate();
            SwitchGateway(mock);
            mock.StartNewMatch();
        }

        private void HandleOnlineMatchReady()
        {
            SuppressLegacyDebugOverlaysIfEnabled();

            if (NetworkCommandGateway.Instance == null)
            {
                Debug.LogWarning("[GameUIController] Online match started but NetworkCommandGateway.Instance is null.", this);
                return;
            }

            ClearTargetSelectionState();
            StopErrorBannerCoroutine();
            cardPreviewPanel?.HideImmediate();
            BindNetworkDisconnect();
            SwitchGateway(NetworkCommandGateway.Instance);
        }

        private void HandleBackToLobbyClicked()
        {
            UnbindNetworkDisconnect();
            ClearTargetSelectionState();
            StopErrorBannerCoroutine();
            cardPreviewPanel?.HideImmediate();
            mulliganPanel?.Hide();
            resultPanel?.Hide();
            lobbyPanel?.Show();
        }

        private void BindNetworkDisconnect()
        {
            UnbindNetworkDisconnect();
            if (NetworkGameManager.Instance == null) return;

            _boundNetworkManager = NetworkGameManager.Instance;
            _boundNetworkManager.OnPlayerDisconnected += HandleOnlineDisconnected;
        }

        private void UnbindNetworkDisconnect()
        {
            if (_boundNetworkManager == null) return;

            _boundNetworkManager.OnPlayerDisconnected -= HandleOnlineDisconnected;
            _boundNetworkManager = null;
        }

        private void HandleOnlineDisconnected(string reason)
        {
            if (!ReferenceEquals(_gateway, NetworkCommandGateway.Instance)) return;

            ClearTargetSelectionState();
            StopErrorBannerCoroutine();
            cardPreviewPanel?.HideImmediate();
            mulliganPanel?.Hide();
            resultPanel?.ShowAborted(reason, _currentView);
        }

        public static void DisableAllLegacyDebugOverlays()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null || !behaviour.enabled) continue;

                string typeName = behaviour.GetType().Name;
                if (typeName == "NetworkDebugUI"
                    || typeName == "GameDebugPanel"
                    || typeName == "CardSystemTester"
                    || typeName == "MulliganAutoSkip")
                {
                    behaviour.enabled = false;
                }
            }
        }

        private void SuppressLegacyDebugOverlaysIfEnabled()
        {
            if (!suppressLegacyDebugOverlays) return;
            DisableAllLegacyDebugOverlays();
        }

        private void StartDelayedDebugSuppression()
        {
            if (!suppressLegacyDebugOverlays || delayedSuppressionDuration <= 0f || !isActiveAndEnabled) return;

            StopDelayedDebugSuppression();
            _debugSuppressionCoroutine = StartCoroutine(DelayedDebugSuppressionRoutine());
        }

        private IEnumerator DelayedDebugSuppressionRoutine()
        {
            float elapsed = 0f;
            var wait = new WaitForSeconds(delayedSuppressionInterval);

            while (elapsed < delayedSuppressionDuration)
            {
                yield return wait;
                elapsed += delayedSuppressionInterval;
                SuppressLegacyDebugOverlaysIfEnabled();
            }

            _debugSuppressionCoroutine = null;
        }

        private void StopDelayedDebugSuppression()
        {
            if (_debugSuppressionCoroutine != null)
            {
                StopCoroutine(_debugSuppressionCoroutine);
                _debugSuppressionCoroutine = null;
            }
        }

        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventObj = new GameObject("EventSystem (Auto)");
            eventObj.AddComponent<EventSystem>();
            InputSystemUIInputModule inputModule = eventObj.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void HandleCardHovered(CardView cardView)
        {
            if (cardPreviewPanel == null || cardView == null || cardView.BoundInstance == null) return;

            cardPreviewPanel.Show(cardView.BoundInstance, cardView.BoundVisualInfo);
        }

        private void HandleCardUnhovered(CardView cardView)
        {
            if (cardPreviewPanel == null) return;

            cardPreviewPanel.Hide(cardView != null ? cardView.InstanceId : null);
        }

        private void HandleViewChanged(PlayerView view)
        {
            SuppressLegacyDebugOverlaysIfEnabled();
            _currentView = view;
            ClearTargetSelectionState();
            cardPreviewPanel?.HideImmediate();
            if (view != null)
            {
                lobbyPanel?.Hide();
            }
            RefreshAllPanels();
        }

        private void HandleCommandCompleted(CommandResult result)
        {
            if (result == null || result.Accepted) return;

            ClearTargetSelectionState();
            RefreshAllPanels();
            ShowTemporaryError(string.IsNullOrWhiteSpace(result.Error) ? "Command rejected." : result.Error);
        }

        private void HandleHandCardClicked(CardView cardView)
        {
            if (cardView == null || string.IsNullOrEmpty(cardView.InstanceId)) return;
            if (!CanLocalPlayerAct() || IsSelectingTarget) return;

            CardVisualInfo info = null;
            _catalog?.TryGetCard(cardView.CardId, out info);

            if (info != null && info.RequiresSingleTarget && HasValidTargetOnBoard(_currentView, info.Target))
            {
                EnterTargetSelection(cardView.InstanceId, info.Target);
                return;
            }

            SendCommand(CommandType.PlayCard, cardView.InstanceId, null);
        }

        private void HandleBoardTargetClicked(CardView targetCard)
        {
            if (!IsSelectingTarget || targetCard == null || string.IsNullOrEmpty(targetCard.InstanceId)) return;

            string cardToPlay = _pendingCardInstanceId;
            string targetId = targetCard.InstanceId;
            ClearTargetSelectionState();
            SendCommand(CommandType.PlayCard, cardToPlay, targetId);
        }

        private void HandleCancelTargetClicked()
        {
            if (!IsSelectingTarget) return;

            ClearTargetSelectionState();
            RefreshAllPanels();
        }

        private void HandlePassClicked()
        {
            if (!CanLocalPlayerAct() || IsSelectingTarget) return;

            SendCommand(CommandType.Pass);
        }

        private void HandleMulliganSwapRequested(string cardInstanceId)
        {
            if (_currentView == null || _currentView.Phase != GamePhase.Mulligan) return;
            if (string.IsNullOrEmpty(cardInstanceId)) return;

            SendCommand(CommandType.Mulligan, cardInstanceId);
        }

        private void HandleFinishMulliganRequested()
        {
            if (_currentView == null || _currentView.Phase != GamePhase.Mulligan) return;

            SendCommand(CommandType.FinishMulligan);
        }

        private void HandleRestartClicked()
        {
            ClearTargetSelectionState();
            StopErrorBannerCoroutine();
            cardPreviewPanel?.HideImmediate();

            if (_gateway is MockCommandGateway mockGateway)
            {
                mockGateway.StartNewMatch();
            }
            else
            {
                HandleBackToLobbyClicked();
            }
        }

        private void EnterTargetSelection(string cardInstanceId, TargetType targetType)
        {
            StopErrorBannerCoroutine();
            _pendingCardInstanceId = cardInstanceId;
            _pendingTargetType = targetType;

            RefreshAllPanels();
            if (boardUI != null && _currentView != null)
            {
                boardUI.EnterTargetMode(targetType, _currentView.ViewerId);
            }
        }

        private void ClearTargetSelectionState()
        {
            _pendingCardInstanceId = null;
            _pendingTargetType = TargetType.None;
            boardUI?.ExitTargetMode();
        }

        private void RefreshAllPanels()
        {
            if (_currentView == null) return;

            PublicPlayerView own = FindPlayer(_currentView, _currentView.ViewerId);
            PublicPlayerView enemy = FindOpponent(_currentView, _currentView.ViewerId);

            bool isLocalTurn = _currentView.Phase == GamePhase.Playing
                && _currentView.CurrentPlayerId == _currentView.ViewerId;
            bool canPlayFromHand = isLocalTurn && !IsSelectingTarget && (own == null || !own.HasPassed);

            string banner = BuildBannerMessage();

            statusPanel?.UpdateView(_currentView, isLocalTurn, IsSelectingTarget, banner);
            handUI?.Render(_currentView.OwnHand, _catalog, canPlayFromHand, _pendingCardInstanceId);
            enemyHandUI?.Render(enemy != null ? enemy.HandCount : 0);
            boardUI?.Render(own?.Board, enemy?.Board, _catalog);
            mulliganPanel?.UpdateView(_currentView, _catalog);
            resultPanel?.UpdateView(_currentView);
        }

        private string BuildBannerMessage()
        {
            if (!IsSelectingTarget) return string.Empty;

            return _pendingTargetType == TargetType.FriendlyCard
                ? "Kendi sahandan bir dost hedef kart seç..."
                : "Rakip sahadan bir düşman hedef kart seç...";
        }

        private bool CanLocalPlayerAct()
        {
            if (_currentView == null || _currentView.Phase != GamePhase.Playing) return false;
            if (_currentView.CurrentPlayerId != _currentView.ViewerId) return false;

            PublicPlayerView own = FindPlayer(_currentView, _currentView.ViewerId);
            return own == null || !own.HasPassed;
        }

        private static bool HasValidTargetOnBoard(PlayerView view, TargetType targetType)
        {
            if (view == null) return false;

            if (targetType == TargetType.FriendlyCard)
            {
                PublicPlayerView own = FindPlayer(view, view.ViewerId);
                return own != null && own.Board != null && own.Board.Length > 0;
            }

            if (targetType == TargetType.EnemyCard)
            {
                PublicPlayerView enemy = FindOpponent(view, view.ViewerId);
                return enemy != null && enemy.Board != null && enemy.Board.Length > 0;
            }

            return false;
        }

        private void SendCommand(CommandType type, string cardInstanceId = null, string targetInstanceId = null)
        {
            if (_gateway == null || _gateway.CurrentView == null) return;

            var command = new GameCommand
            {
                CommandId = Guid.NewGuid().ToString(),
                ExpectedRevision = _gateway.CurrentView.Revision,
                Type = type,
                CardInstanceId = cardInstanceId,
                TargetInstanceId = targetInstanceId
            };

            _gateway.Send(command);
        }

        private void ShowTemporaryError(string message)
        {
            if (statusPanel == null) return;

            StopErrorBannerCoroutine();
            statusPanel.SetBanner(message, true);
            if (isActiveAndEnabled)
            {
                _errorBannerCoroutine = StartCoroutine(ClearErrorBannerAfterDelay());
            }
        }

        private IEnumerator ClearErrorBannerAfterDelay()
        {
            yield return new WaitForSeconds(errorBannerDuration);
            _errorBannerCoroutine = null;
            if (statusPanel != null)
            {
                statusPanel.SetBanner(BuildBannerMessage(), false);
            }
        }

        private void StopErrorBannerCoroutine()
        {
            if (_errorBannerCoroutine != null)
            {
                StopCoroutine(_errorBannerCoroutine);
                _errorBannerCoroutine = null;
            }
        }

        private static PublicPlayerView FindPlayer(PlayerView view, int playerId)
        {
            if (view.Players == null) return null;

            for (int i = 0; i < view.Players.Length; i++)
            {
                if (view.Players[i] != null && view.Players[i].PlayerId == playerId)
                {
                    return view.Players[i];
                }
            }

            return null;
        }

        private static PublicPlayerView FindOpponent(PlayerView view, int viewerId)
        {
            if (view.Players == null) return null;

            for (int i = 0; i < view.Players.Length; i++)
            {
                if (view.Players[i] != null && view.Players[i].PlayerId != viewerId)
                {
                    return view.Players[i];
                }
            }

            return null;
        }
    }
}
