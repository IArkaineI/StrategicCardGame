using System;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class BoardUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform ownBoardContainer;
        [SerializeField] private Transform enemyBoardContainer;
        [SerializeField] private CardView cardViewPrefab;
        [SerializeField] private HorizontalLayoutGroup ownLayoutGroup;
        [SerializeField] private HorizontalLayoutGroup enemyLayoutGroup;

        [Header("Layout & Targeting")]
        [SerializeField] private float defaultSpacing = 12f;
        [SerializeField] private float compactSpacing = -16f;
        [SerializeField] private int compactThreshold = 11;
        [SerializeField] private Color targetHighlightColor = new Color(0.98f, 0.85f, 0.25f, 1f);

        public event Action<CardView> TargetCardClicked;
        public event Action<CardView> CardHovered;
        public event Action<CardView> CardUnhovered;

        private readonly List<CardView> _ownPool = new List<CardView>();
        private readonly List<CardView> _enemyPool = new List<CardView>();
        private int _ownActiveCount;
        private int _enemyActiveCount;
        private bool _isTargetMode;

        private void OnDestroy()
        {
            UnsubscribePool(_ownPool);
            UnsubscribePool(_enemyPool);
        }

        public void Render(CardInstance[] ownBoard, CardInstance[] enemyBoard, ICardCatalog catalog)
        {
            _isTargetMode = false;
            _ownActiveCount = RenderBoardRow(ownBoard, ownBoardContainer, ownLayoutGroup, _ownPool, catalog);
            _enemyActiveCount = RenderBoardRow(enemyBoard, enemyBoardContainer, enemyLayoutGroup, _enemyPool, catalog);
        }

        public void EnterTargetMode(TargetType targetType, int localPlayerId)
        {
            ExitTargetMode();
            _isTargetMode = true;

            if (targetType == TargetType.FriendlyCard)
            {
                ApplyTargetState(_ownPool, _ownActiveCount, true);
            }
            else if (targetType == TargetType.EnemyCard)
            {
                ApplyTargetState(_enemyPool, _enemyActiveCount, true);
            }
        }

        public void ExitTargetMode()
        {
            _isTargetMode = false;
            ApplyTargetState(_ownPool, _ownActiveCount, false);
            ApplyTargetState(_enemyPool, _enemyActiveCount, false);
        }

        private int RenderBoardRow(
            CardInstance[] cards,
            Transform container,
            HorizontalLayoutGroup layoutGroup,
            List<CardView> pool,
            ICardCatalog catalog)
        {
            if (container == null || cardViewPrefab == null)
            {
                Debug.LogError("[BoardUI] Board container or cardViewPrefab is not assigned in Inspector.", this);
                return 0;
            }

            int count = cards != null ? cards.Length : 0;
            while (pool.Count < count)
            {
                CardView instance = Instantiate(cardViewPrefab, container);
                instance.transform.localScale = Vector3.one;
                instance.Clicked += HandleBoardCardClicked;
                instance.Hovered += HandleBoardCardHovered;
                instance.Unhovered += HandleBoardCardUnhovered;
                pool.Add(instance);
            }

            int activeCount = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                CardView cardView = pool[i];
                if (cardView == null) continue;

                bool active = i < count && cards[i] != null;
                cardView.gameObject.SetActive(active);
                if (!active) continue;

                CardInstance card = cards[i];
                CardVisualInfo info = null;
                catalog?.TryGetCard(card.CardId, out info);

                cardView.Bind(card, info);
                cardView.SetInteractable(false);
                cardView.SetHighlight(false, Color.clear);
                activeCount++;
            }

            if (layoutGroup != null)
            {
                layoutGroup.spacing = activeCount >= compactThreshold ? compactSpacing : defaultSpacing;
            }

            return activeCount;
        }

        private void ApplyTargetState(List<CardView> pool, int activeCount, bool isTargetable)
        {
            int limit = Mathf.Min(activeCount, pool.Count);
            for (int i = 0; i < limit; i++)
            {
                CardView cardView = pool[i];
                if (cardView == null || !cardView.gameObject.activeSelf) continue;

                cardView.SetInteractable(isTargetable);
                cardView.SetHighlight(isTargetable, targetHighlightColor);
            }
        }

        private void HandleBoardCardClicked(CardView cardView)
        {
            if (!_isTargetMode || cardView == null) return;

            TargetCardClicked?.Invoke(cardView);
        }

        private void HandleBoardCardHovered(CardView cardView) => CardHovered?.Invoke(cardView);
        private void HandleBoardCardUnhovered(CardView cardView) => CardUnhovered?.Invoke(cardView);

        private void UnsubscribePool(List<CardView> pool)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] != null)
                {
                    pool[i].Clicked -= HandleBoardCardClicked;
                    pool[i].Hovered -= HandleBoardCardHovered;
                    pool[i].Unhovered -= HandleBoardCardUnhovered;
                }
            }

            pool.Clear();
        }
    }
}
