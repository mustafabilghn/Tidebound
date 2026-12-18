using TMPro;
using UnityEngine;

namespace Tidebound
{
    /// <summary>Altın, tek satır görev, geçici bildirim ve dünyaya bağlı küçük yazılar.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class HarborHud : MonoBehaviour
    {
        public static readonly Color GoldColor = new Color(1f, 0.84f, 0.28f);
        public static readonly Color FishColor = new Color(0.68f, 0.93f, 1f);

        [SerializeField] private Harbor harbor;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private RectTransform goldPanel;
        [SerializeField] private TMP_Text goalText;
        [SerializeField] private RectTransform goalPanel;
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private TMP_Text[] popups = new TMP_Text[0];

        private Vector3[] popupWorld;
        private float[] popupAge;
        private float[] popupLife;
        private int nextPopup;
        private int shownGold = -1;
        private float goldPunch;
        private float goalPunch;
        private float toastLeft;
        private string goal;

        private void Awake()
        {
            popupWorld = new Vector3[popups.Length];
            popupAge = new float[popups.Length];
            popupLife = new float[popups.Length];
            foreach (TMP_Text popup in popups) popup.gameObject.SetActive(false);
            toastGroup.alpha = 0f;
        }

        public void SetGoal(string text, bool highlight)
        {
            if (highlight) goalPunch = 1f;
            if (text == goal) return;
            goal = text;
            goalText.text = text;
        }

        public void Toast(string text, float seconds)
        {
            toastText.text = text;
            toastLeft = seconds;
        }

        public void Popup(Vector3 world, string text, Color color, float scale = 1f)
        {
            if (popups.Length == 0) return;
            int i = nextPopup;
            nextPopup = (nextPopup + 1) % popups.Length;

            popupWorld[i] = world;
            popupAge[i] = 0f;
            popupLife[i] = 1.1f + (scale - 1f);
            popups[i].text = text;
            popups[i].color = color;
            popups[i].rectTransform.localScale = Vector3.one * scale;
            popups[i].gameObject.SetActive(true);
            Place(i);
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;

            if (harbor.Gold != shownGold)
            {
                if (harbor.Gold > shownGold && shownGold >= 0 && goldPunch < 0.15f) goldPunch = 1f;
                shownGold = harbor.Gold;
                goldText.text = $"{GoldText.Short(shownGold)} Gold";
            }

            goldPunch = Mathf.MoveTowards(goldPunch, 0f, deltaTime * 2.5f);
            goldPanel.localScale = Vector3.one * (1f + Mathf.Sin(goldPunch * Mathf.PI) * 0.18f);
            goalPunch = Mathf.MoveTowards(goalPunch, 0f, deltaTime * 2f);
            goalPanel.localScale = Vector3.one * (1f + Mathf.Sin(goalPunch * Mathf.PI) * 0.1f);

            toastLeft -= deltaTime;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastLeft > 0f ? 1f : 0f, deltaTime * 4f);

            for (int i = 0; i < popups.Length; i++)
            {
                if (!popups[i].gameObject.activeSelf) continue;
                popupAge[i] += deltaTime;
                if (popupAge[i] >= popupLife[i]) popups[i].gameObject.SetActive(false);
                else Place(i);
            }
        }

        private void Place(int i)
        {
            float t = popupAge[i] / popupLife[i];
            Vector3 viewport = worldCamera.WorldToViewportPoint(popupWorld[i]);
            Vector2 size = canvasRect.rect.size;
            // Ekran dışındaki kazanç yazıları da görünsün diye kenarda tutulur.
            float x = Mathf.Clamp(viewport.x, 0.08f, 0.92f);
            float y = Mathf.Clamp(viewport.y, 0.1f, 0.84f);
            popups[i].rectTransform.anchoredPosition = new Vector2((x - 0.5f) * size.x, (y - 0.5f) * size.y + t * 90f);
            popups[i].alpha = Mathf.Clamp01((1f - t) * 2.5f);
        }
    }
}
