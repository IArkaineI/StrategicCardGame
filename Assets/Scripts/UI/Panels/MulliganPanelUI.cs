using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class MulliganPanelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private CardView cardViewPrefab;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text remainingText;
        [SerializeField] private Button finishMulliganButton;
        [SerializeField] private TMP_Text finishButtonLabel;

        [Header("Visual Settings")]
        [SerializeField] private Color swappableHighlightColor = new Color(0.40f, 0.82f, 0.96f, 0.85f);

        public event Action<string> CardSwapRequested;
        public event Action FinishMulliganRequested;
        public event Action<CardView> CardHovered;
        public event Action<CardView> CardUnhovered;

        private readonly List<CardView> _pool = new List<CardView>();
        private bool _canSwap;

        private void Awake()
        {
            if (finishMulliganButton != null)
            {
                finishMulliganButton.onClick.AddListener(HandleFinishClicked);
            }
        }

        private void OnDestroy()
        {
            if (finishMulliganButton != null)
            {
                finishMulliganButton.onClick.RemoveListener(HandleFinishClicked);
            }

            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null)
                {
                    _pool[i].Clicked -= HandleCardClicked;
                    _pool[i].Hovered -= HandleCardHovered;
                    _pool[i].Unhovered -= HandleCardUnhovered;
                }
            }

            _pool.Clear();
        }

        public void Hide()
        {
            _canSwap = false;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        public void UpdateView(PlayerView view, ICardCatalog catalog)
        {
            bool visible = view != null && view.Phase == GamePhase.Mulligan;
            if (panelRoot != null)
            {
                panelRoot.SetActive(visible);
            }

            if (!visible)
            {
                _canSwap = false;
                return;
            }

            bool isReady = IsViewerReady(view);
            _canSwap = !isReady && view.MulligansRemaining > 0;

            if (titleText != null)
            {
                titleText.text = "MULLIGAN PHASE";
            }

            if (remainingText != null)
            {
                if (isReady)
                {
                    remainingText.text = "Waiting for opponent...";
                }
                else if (view.MulligansRemaining > 0)
                {
                    remainingText.text = $"Click a card to redraw  |  Remaining: {view.MulligansRemaining}";
                }
                else
                {
                    remainingText.text = "No mulligans remaining. Click Finish Mulligan.";
                }
            }

            if (finishMulliganButton != null)
            {
                finishMulliganButton.interactable = !isReady;
            }

            if (finishButtonLabel != null)
            {
                finishButtonLabel.text = isReady ? "Waiting..." : "Finish Mulligan";
            }

            RenderHandCards(view.OwnHand, catalog);
        }

        private void RenderHandCards(CardInstance[] hand, ICardCatalog catalog)
        {
            if (cardsContainer == null || cardViewPrefab == null)
            {
                Debug.LogError("[MulliganPanelUI] cardsContainer or cardViewPrefab is not assigned in Inspector.", this);
                return;
            }

            int count = hand != null ? hand.Length : 0;
            while (_pool.Count < count)
            {
                CardView instance = Instantiate(cardViewPrefab, cardsContainer);
                instance.transform.localScale = Vector3.one;
                instance.Clicked += HandleCardClicked;
                instance.Hovered += HandleCardHovered;
                instance.Unhovered += HandleCardUnhovered;
                _pool.Add(instance);
            }

            for (int i = 0; i < _pool.Count; i++)
            {
                CardView cardView = _pool[i];
                if (cardView == null) continue;

                bool active = i < count && hand[i] != null;
                cardView.gameObject.SetActive(active);
                if (!active) continue;

                CardInstance card = hand[i];
                CardVisualInfo info = null;
                catalog?.TryGetCard(card.CardId, out info);

                cardView.Bind(card, info);
                cardView.SetInteractable(_canSwap);
                cardView.SetHighlight(_canSwap, swappableHighlightColor);
            }
        }

        private static bool IsViewerReady(PlayerView view)
        {
            if (view.Players == null) return false;

            for (int i = 0; i < view.Players.Length; i++)
            {
                if (view.Players[i] != null && view.Players[i].PlayerId == view.ViewerId)
                {
                    return view.Players[i].IsReady;
                }
            }

            return false;
        }

        private void HandleCardClicked(CardView cardView)
        {
            if (!_canSwap || cardView == null || string.IsNullOrEmpty(cardView.InstanceId)) return;

            CardSwapRequested?.Invoke(cardView.InstanceId);
        }

        private void HandleCardHovered(CardView cardView) => CardHovered?.Invoke(cardView);
        private void HandleCardUnhovered(CardView cardView) => CardUnhovered?.Invoke(cardView);
        private void HandleFinishClicked() => FinishMulliganRequested?.Invoke();
    }
}
