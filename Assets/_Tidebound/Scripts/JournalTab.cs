using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>Günlüğün sağ kenarındaki sayfa sekmesi.</summary>
    public sealed class JournalTab : MonoBehaviour
    {
        private static readonly Color Idle = new Color(0.62f, 0.45f, 0.28f);
        private static readonly Color Selected = new Color(0.96f, 0.88f, 0.66f);

        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [Tooltip("Kilitli sayfada balık resmi yerine görünen soru işareti.")]
        [SerializeField] private GameObject mystery;
        [SerializeField] private GameObject badge;
        [SerializeField] private RectTransform rect;
        [SerializeField] private Button button;

        private float baseX = float.NaN;

        public Button Button => button;

        public void Apply(bool selected, bool locked, bool hasReward)
        {
            if (float.IsNaN(baseX)) baseX = rect.anchoredPosition.x;
            background.color = selected ? Selected : Idle;
            icon.enabled = !locked;
            mystery.SetActive(locked);
            badge.SetActive(hasReward);
            Vector2 position = rect.anchoredPosition;
            position.x = baseX + (selected ? 14f : 0f);
            rect.anchoredPosition = position;
        }
    }
}
