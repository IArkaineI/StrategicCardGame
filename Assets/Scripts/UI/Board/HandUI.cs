using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class HandUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private CardView cardViewPrefab;
        [SerializeField] private HorizontalLayoutGroup layoutGroup;

        [Header("Layout & Highlight")]
        [SerializeField] private float defaultSpacing = 6f;
        [SerializeField] private float compactSpacing = -20f;
        [SerializeField] private int compactThreshold = 11;
        [SerializeField] private Color selectedCardColor = new Color(0.96f, 0.82f, 0.30f, 1f);

        public event Action<CardView> CardClicked;
        public event Action<CardView> CardHovered;
        public event Action<CardView> CardUnhovered;

        private readonly List<CardView> _pool = new List<CardView>();

        private void OnDestroy()
        {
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

        public void Render(CardInstance[] ownHand, ICardCatalog catalog, bool canPlayCards, string selectedInstanceId = null)
        {
            if (cardsContainer == null || cardViewPrefab == null)
            {
                Debug.LogError("[HandUI] cardsContainer or cardViewPrefab is not assigned in Inspector.", this);
                return;
            }

            int count = ownHand != null ? ownHand.Length : 0;
            EnsurePoolSize(count);

            for (int i = 0; i < _pool.Count; i++)
            {
                CardView cardView = _pool[i];
                if (cardView == null) continue;

                bool active = i < count && ownHand[i] != null;
                cardView.gameObject.SetActive(active);
                if (!active) continue;

                CardInstance instance = ownHand[i];
                CardVisualInfo info = null;
                catalog?.TryGetCard(instance.CardId, out info);

                cardView.Bind(instance, info);
                cardView.SetInteractable(canPlayCards);

                bool isSelected = !string.IsNullOrEmpty(selectedInstanceId)
                    && string.Equals(instance.InstanceId, selectedInstanceId, StringComparison.Ordinal);
                cardView.SetHighlight(isSelected, selectedCardColor);
            }

            if (layoutGroup != null)
            {
                layoutGroup.spacing = count >= compactThreshold ? compactSpacing : defaultSpacing;
            }
        }

        private void EnsurePoolSize(int requiredCount)
        {
            while (_pool.Count < requiredCount)
            {
                CardView instance = Instantiate(cardViewPrefab, cardsContainer);
                instance.transform.localScale = Vector3.one;
                instance.Clicked += HandleCardClicked;
                instance.Hovered += HandleCardHovered;
                instance.Unhovered += HandleCardUnhovered;
                _pool.Add(instance);
            }
        }

        private void HandleCardClicked(CardView cardView) => CardClicked?.Invoke(cardView);
        private void HandleCardHovered(CardView cardView) => CardHovered?.Invoke(cardView);
        private void HandleCardUnhovered(CardView cardView) => CardUnhovered?.Invoke(cardView);
    }
}
