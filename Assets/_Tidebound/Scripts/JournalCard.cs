using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>Günlükteki tek bir tür kartı. Yalnızca görünümü tutar; kuralları <see cref="HarborJournal"/> bilir.</summary>
    public sealed class JournalCard : MonoBehaviour
    {
        private static readonly Color PlateNormal = new Color(0.78f, 0.62f, 0.40f);
        private static readonly Color PlateFound = new Color(1f, 0.80f, 0.22f);
        private static readonly Color WindowSeen = new Color(0.30f, 0.66f, 0.80f);
        private static readonly Color WindowUnseen = new Color(0.12f, 0.27f, 0.37f);
        private static readonly Color IconUnseen = new Color(0.138f, 0.292f, 0.402f);
        private static readonly Color NameSeen = new Color(0.29f, 0.20f, 0.13f);
        private static readonly Color NameUnseen = new Color(0.55f, 0.45f, 0.32f);

        [SerializeField] private Image glow;
        [SerializeField] private Image plate;
        [SerializeField] private Image window;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text question;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text unseenText;
        [SerializeField] private GameObject foundRoot;
        [SerializeField] private RectTransform foundPill;
        [SerializeField] private TMP_Text foundText;
        [SerializeField] private GameObject doneRoot;
        [SerializeField] private TMP_Text doneText;
        [SerializeField] private Button button;

        private float pulse;

        public Button Button => button;

        /// <param name="state">0 bulunmadı, 1 bulundu (ödül bekliyor), 2 alındı.</param>
        public void Apply(Sprite sprite, string label, int state, string unseenLine, string doneLine, int reward)
        {
            bool seen = state > 0;
            icon.sprite = sprite;
            icon.color = seen ? Color.white : IconUnseen;
            window.color = seen ? WindowSeen : WindowUnseen;
            plate.color = state == 1 ? PlateFound : PlateNormal;
            glow.gameObject.SetActive(state == 1);
            question.gameObject.SetActive(!seen);
            nameText.text = seen ? label : "???";
            nameText.color = seen ? NameSeen : NameUnseen;
            unseenText.gameObject.SetActive(state == 0);
            unseenText.text = unseenLine;
            foundRoot.SetActive(state == 1);
            foundText.text = "+" + GoldText.Short(reward);
            doneRoot.SetActive(state == 2);
            doneText.text = doneLine;
            // Yalnızca ödülü beklenen kart tıklanabilir.
            button.interactable = state == 1;
        }

        private void Update()
        {
            if (!foundRoot.activeSelf) return;
            pulse += Time.unscaledDeltaTime * 4f;
            float wave = 1f + Mathf.Sin(pulse) * 0.06f;
            foundPill.localScale = Vector3.one * wave;
            Color color = glow.color;
            color.a = 0.45f + Mathf.Sin(pulse) * 0.2f;
            glow.color = color;
        }
    }
}
