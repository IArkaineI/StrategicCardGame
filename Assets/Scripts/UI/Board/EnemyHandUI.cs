using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class EnemyHandUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private CardBackView cardBackPrefab;
        [SerializeField] private HorizontalLayoutGroup layoutGroup;

        [Header("Layout")]
        [SerializeField] private float defaultSpacing = 8f;
        [SerializeField] private float compactSpacing = -16f;
        [SerializeField] private int compactThreshold = 13;

        private readonly List<CardBackView> _pool = new List<CardBackView>();

        public void Render(int handCount)
        {
            if (cardsContainer == null || cardBackPrefab == null)
            {
                Debug.LogError("[EnemyHandUI] cardsContainer or cardBackPrefab is not assigned in Inspector.", this);
                return;
            }

            int count = Mathf.Max(0, handCount);
            while (_pool.Count < count)
            {
                CardBackView item = Instantiate(cardBackPrefab, cardsContainer);
                item.transform.localScale = Vector3.one;
                _pool.Add(item);
            }

            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i] != null)
                {
                    _pool[i].gameObject.SetActive(i < count);
                }
            }

            if (layoutGroup != null)
            {
                layoutGroup.spacing = count >= compactThreshold ? compactSpacing : defaultSpacing;
            }
        }
    }
}
