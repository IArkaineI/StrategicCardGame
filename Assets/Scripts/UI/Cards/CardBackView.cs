using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StrategicCardGame.UI
{
    public sealed class CardBackView : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image emblemImage;
        [SerializeField] private TMP_Text labelText;

        public void SetTint(Color color)
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = color;
            }
        }

        public void SetLabel(string text)
        {
            if (labelText != null)
            {
                labelText.text = text ?? string.Empty;
            }
        }
    }
}
