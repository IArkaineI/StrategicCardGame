using System;
using System.Collections.Generic;
using Core;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace StrategicCardGame.UI
{
    public sealed class CoreCardCatalogAdapter : MonoBehaviour, ICardCatalog
    {
        private const string DefaultCardsFolder = "Assets/ScriptableObjects/Cards";

        [Header("Card Assets (Core.CardData)")]
        [SerializeField] private List<CardData> cardAssets = new List<CardData>();

        [Header("Fallback Visuals")]
        [SerializeField] private Sprite fallbackArtwork;

        private readonly Dictionary<string, CardVisualInfo> _cardsById =
            new Dictionary<string, CardVisualInfo>(StringComparer.Ordinal);
        private readonly List<CardVisualInfo> _allCards = new List<CardVisualInfo>();
        private bool _isInitialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        public bool TryGetCard(string cardId, out CardVisualInfo info)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(cardId))
            {
                info = null;
                return false;
            }

            return _cardsById.TryGetValue(cardId, out info);
        }

        public IReadOnlyList<CardVisualInfo> GetAllCards()
        {
            EnsureInitialized();
            return _allCards;
        }

        public void RebuildCache()
        {
            _cardsById.Clear();
            _allCards.Clear();

            if (cardAssets != null)
            {
                for (int i = 0; i < cardAssets.Count; i++)
                {
                    CardData asset = cardAssets[i];
                    if (asset == null) continue;

                    if (string.IsNullOrWhiteSpace(asset.cardId))
                    {
                        Debug.LogWarning($"[CoreCardCatalogAdapter] Skipping card asset with empty cardId: {asset.name}", this);
                        continue;
                    }

                    if (_cardsById.ContainsKey(asset.cardId))
                    {
                        Debug.LogWarning($"[CoreCardCatalogAdapter] Duplicate cardId skipped: '{asset.cardId}'", this);
                        continue;
                    }

                    var visualInfo = new CardVisualInfo(
                        asset.cardId,
                        asset.cardName,
                        asset.description,
                        asset.artwork != null ? asset.artwork : fallbackArtwork,
                        asset.basePower,
                        MapAbility(asset.abilityType),
                        asset.abilityValue,
                        MapTarget(asset.targetType));

                    _cardsById.Add(visualInfo.CardId, visualInfo);
                    _allCards.Add(visualInfo);
                }
            }

            _isInitialized = true;
        }

        private void EnsureInitialized()
        {
            if (!_isInitialized)
            {
                RebuildCache();
            }
        }

        private static StrategicCardGame.Shared.AbilityType MapAbility(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.Damage:
                    return StrategicCardGame.Shared.AbilityType.Damage;
                case AbilityType.Boost:
                    return StrategicCardGame.Shared.AbilityType.Boost;
                case AbilityType.AreaDamage:
                    return StrategicCardGame.Shared.AbilityType.AreaDamage;
                case AbilityType.AreaBoost:
                    return StrategicCardGame.Shared.AbilityType.AreaBoost;
                case AbilityType.DrawCard:
                    return StrategicCardGame.Shared.AbilityType.DrawCard;
                default:
                    return StrategicCardGame.Shared.AbilityType.None;
            }
        }

        private static StrategicCardGame.Shared.TargetType MapTarget(TargetType target)
        {
            switch (target)
            {
                case TargetType.FriendlyCard:
                    return StrategicCardGame.Shared.TargetType.FriendlyCard;
                case TargetType.EnemyCard:
                    return StrategicCardGame.Shared.TargetType.EnemyCard;
                case TargetType.AllFriendlyCards:
                    return StrategicCardGame.Shared.TargetType.AllFriendlyCards;
                case TargetType.AllEnemyCards:
                    return StrategicCardGame.Shared.TargetType.AllEnemyCards;
                default:
                    return StrategicCardGame.Shared.TargetType.None;
            }
        }

#if UNITY_EDITOR
        private void Reset()
        {
            PopulateFromCardsFolder();
        }

        [ContextMenu("Populate From Cards Folder")]
        public void PopulateFromCardsFolder()
        {
            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { DefaultCardsFolder });
            var loadedCards = new List<CardData>(guids.Length);
            int missingArtworkCount = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                CardData card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card == null) continue;

                loadedCards.Add(card);
                if (card.artwork == null)
                {
                    missingArtworkCount++;
                }
            }

            loadedCards.Sort((a, b) => string.Compare(a.cardId, b.cardId, StringComparison.Ordinal));
            cardAssets = loadedCards;
            _isInitialized = false;
            EditorUtility.SetDirty(this);

            Debug.Log($"[CoreCardCatalogAdapter] Loaded {cardAssets.Count} card assets from '{DefaultCardsFolder}' (missing artwork: {missingArtworkCount}).", this);
        }
#endif
    }
}
