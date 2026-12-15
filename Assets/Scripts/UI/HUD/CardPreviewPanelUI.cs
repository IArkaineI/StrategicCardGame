using System;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class CardPreviewPanelUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image artworkImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private TMP_Text abilityText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("Visual Settings")]
        [SerializeField] private Color normalPowerColor = Color.white;
        [SerializeField] private Color boostedPowerColor = new Color(0.35f, 0.92f, 0.45f, 1f);
        [SerializeField] private Color damagedPowerColor = new Color(0.95f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color missingArtworkColor = new Color(0.16f, 0.20f, 0.28f, 1f);

        private string _activeInstanceId;

        private void Awake()
        {
            HideImmediate();
        }

        public void Show(CardInstance instance, CardVisualInfo visualInfo)
        {
            if (panelRoot == null || instance == null) return;

            _activeInstanceId = instance.InstanceId ?? string.Empty;
            panelRoot.SetActive(true);

            string cardName = visualInfo != null ? visualInfo.CardName : instance.CardId;
            int basePower = visualInfo != null ? visualInfo.BasePower : instance.CurrentPower;
            string description = visualInfo != null ? visualInfo.Description : string.Empty;
            Sprite artwork = visualInfo != null ? visualInfo.Artwork : null;

            if (artworkImage != null)
            {
                artworkImage.sprite = artwork;
                artworkImage.preserveAspect = true;
                artworkImage.color = artwork != null ? Color.white : missingArtworkColor;
            }

            if (nameText != null)
            {
                nameText.text = cardName ?? string.Empty;
            }

            if (powerText != null)
            {
                powerText.text = instance.CurrentPower == basePower
                    ? $"Güç: {instance.CurrentPower}"
                    : $"Güç: {instance.CurrentPower} (Temel: {basePower})";

                if (instance.CurrentPower > basePower)
                {
                    powerText.color = boostedPowerColor;
                }
                else if (instance.CurrentPower < basePower)
                {
                    powerText.color = damagedPowerColor;
                }
                else
                {
                    powerText.color = normalPowerColor;
                }
            }

            if (abilityText != null)
            {
                abilityText.text = FormatAbilitySummary(visualInfo);
            }

            if (descriptionText != null)
            {
                descriptionText.text = description;
            }
        }

        public void Hide(string instanceId)
        {
            if (string.IsNullOrEmpty(_activeInstanceId)) return;
            if (!string.IsNullOrEmpty(instanceId) && !string.Equals(_activeInstanceId, instanceId, StringComparison.Ordinal))
            {
                return;
            }

            HideImmediate();
        }

        public void HideImmediate()
        {
            _activeInstanceId = null;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private static string FormatAbilitySummary(CardVisualInfo info)
        {
            if (info == null || info.Ability == AbilityType.None)
            {
                return "Özel Yetenek Yok";
            }

            switch (info.Ability)
            {
                case AbilityType.Damage:
                    return $"Hasar: {info.AbilityValue} (Tek Rakip Kart)";
                case AbilityType.Boost:
                    return $"Güçlendirme: +{info.AbilityValue} (Tek Dost Kart)";
                case AbilityType.AreaDamage:
                    return $"Alan Hasarı: {info.AbilityValue} (Tüm Rakip Kartlar)";
                case AbilityType.AreaBoost:
                    return $"Alan Güçlendirme: +{info.AbilityValue} (Diğer Dost Kartlar)";
                case AbilityType.DrawCard:
                    return $"Kart Çekme: +{info.AbilityValue} Kart";
                default:
                    return info.Ability.ToString();
            }
        }
    }
}
