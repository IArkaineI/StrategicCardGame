using System;
using StrategicCardGame.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("UI References")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image artworkImage;
        [SerializeField] private Image highlightFrame;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private TMP_Text descriptionText;

        [Header("Visual Settings")]
        [SerializeField] private Color normalPowerColor = Color.white;
        [SerializeField] private Color boostedPowerColor = new Color(0.35f, 0.92f, 0.45f, 1f);
        [SerializeField] private Color damagedPowerColor = new Color(0.95f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color missingArtworkColor = new Color(0.16f, 0.20f, 0.28f, 1f);
        [SerializeField] private Color disabledTintMultiplier = new Color(0.65f, 0.65f, 0.65f, 0.9f);
        [SerializeField, Min(1f)] private float hoverScale = 1.05f;

        public event Action<CardView> Clicked;
        public event Action<CardView> Hovered;
        public event Action<CardView> Unhovered;
        public event Action<CardView, bool> HoverChanged;

        public string InstanceId { get; private set; }
        public string CardId { get; private set; }
        public CardInstance BoundInstance { get; private set; }
        public CardVisualInfo BoundVisualInfo { get; private set; }
        public bool IsInteractable { get; private set; } = true;

        private Color _defaultBackgroundColor = new Color(0.12f, 0.15f, 0.21f, 1f);
        private bool _hasCapturedDefaultColor;
        private bool _isHovered;

        private void Awake()
        {
            CaptureDefaultBackgroundColor();
            if (highlightFrame != null)
            {
                highlightFrame.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
            if (_isHovered)
            {
                _isHovered = false;
                Unhovered?.Invoke(this);
                HoverChanged?.Invoke(this, false);
            }
        }

        public void Bind(CardInstance instance, CardVisualInfo visualInfo)
        {
            BoundInstance = instance;
            BoundVisualInfo = visualInfo;

            if (instance == null)
            {
                InstanceId = string.Empty;
                CardId = string.Empty;
                ApplyText(nameText, string.Empty);
                ApplyText(powerText, string.Empty);
                ApplyText(descriptionText, string.Empty);
                ApplyArtwork(null);
                SetNameVisible(true);
                return;
            }

            InstanceId = instance.InstanceId ?? string.Empty;
            CardId = instance.CardId ?? string.Empty;

            Sprite artwork = visualInfo != null ? visualInfo.Artwork : null;
            bool hasArtwork = artwork != null;
            string displayName = visualInfo != null ? visualInfo.CardName : CardId;
            string displayDesc = visualInfo != null ? visualInfo.Description : string.Empty;
            int basePower = visualInfo != null ? visualInfo.BasePower : instance.CurrentPower;

            // Artwork images already include the card title; show nameText only as fallback when artwork is missing.
            ApplyArtwork(artwork);
            ApplyText(nameText, displayName);
            SetNameVisible(!hasArtwork);
            ApplyText(descriptionText, displayDesc);
            ApplyPower(instance.CurrentPower, basePower);
        }

        public void SetHighlight(bool isHighlighted, Color color)
        {
            if (highlightFrame == null) return;

            highlightFrame.gameObject.SetActive(isHighlighted);
            highlightFrame.enabled = isHighlighted;
            if (isHighlighted)
            {
                highlightFrame.color = color;
            }
        }

        public void SetInteractable(bool interactable)
        {
            IsInteractable = interactable;
            if (!interactable)
            {
                transform.localScale = Vector3.one;
            }

            CaptureDefaultBackgroundColor();
            if (backgroundImage != null)
            {
                backgroundImage.color = interactable
                    ? _defaultBackgroundColor
                    : _defaultBackgroundColor * disabledTintMultiplier;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsInteractable || eventData == null) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;

            Clicked?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (BoundInstance == null) return;

            _isHovered = true;
            if (IsInteractable)
            {
                transform.localScale = Vector3.one * hoverScale;
            }

            Hovered?.Invoke(this);
            HoverChanged?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = Vector3.one;
            if (!_isHovered) return;

            _isHovered = false;
            Unhovered?.Invoke(this);
            HoverChanged?.Invoke(this, false);
        }

        private void ApplyPower(int currentPower, int basePower)
        {
            if (powerText == null) return;

            powerText.text = currentPower.ToString();
            if (currentPower > basePower)
            {
                powerText.color = boostedPowerColor;
            }
            else if (currentPower < basePower)
            {
                powerText.color = damagedPowerColor;
            }
            else
            {
                powerText.color = normalPowerColor;
            }
        }

        private void ApplyArtwork(Sprite sprite)
        {
            if (artworkImage == null) return;

            artworkImage.sprite = sprite;
            artworkImage.preserveAspect = true;
            artworkImage.color = sprite != null ? Color.white : missingArtworkColor;
        }

        private void SetNameVisible(bool visible)
        {
            if (nameText != null)
            {
                nameText.gameObject.SetActive(visible);
            }
        }

        private static void ApplyText(TMP_Text label, string value)
        {
            if (label != null)
            {
                label.text = value ?? string.Empty;
            }
        }

        private void CaptureDefaultBackgroundColor()
        {
            if (_hasCapturedDefaultColor || backgroundImage == null) return;

            _defaultBackgroundColor = backgroundImage.color;
            _hasCapturedDefaultColor = true;
        }
    }
}
