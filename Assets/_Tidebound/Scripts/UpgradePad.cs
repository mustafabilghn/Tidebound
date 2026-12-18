using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Sırası gelince beliren satın alma noktası. Üzerinde kısa süre durunca, altın yetiyorsa satın alır.
    /// </summary>
    public sealed class UpgradePad : MonoBehaviour
    {
        private const float PopSeconds = 0.4f;

        private static readonly Color ReadyText = new Color(1f, 0.87f, 0.35f);
        private static readonly Color IdleText = new Color(0.93f, 0.95f, 0.97f);
        private static readonly Color MissingText = new Color(1f, 0.55f, 0.48f);

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private UpgradeId upgrade;
        [Tooltip("Yeni nokta haber verilirken yazılan ad.")]
        [SerializeField] private string title;
        [Tooltip("Boş değilse nokta, bu iskele bitmeden görünmez (Levrek Koyu yükseltmeleri).")]
        [SerializeField] private PierExpansion gate;
        [SerializeField, Min(0.3f)] private float radius = 0.9f;
        [Tooltip("Noktanın bütün görünür parçaları.")]
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer pad;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material readyMaterial;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Image holdFill;
        [Tooltip("Noktanın üstünde dönen örnek.")]
        [SerializeField] private Transform preview;

        private float hold;
        private float pop;
        // Nokta oyuncunun altında belirirse, önce üstünden çıkması gerekir; art arda istemeden alım olmaz.
        private bool armed;

        /// <summary>Nokta şu an görünür ve satışta.</summary>
        public bool Offering => visual.gameObject.activeInHierarchy;
        public UpgradeId Upgrade => upgrade;
        public string Title => title;

        private void Start()
        {
            holdFill.fillAmount = 0f;
            visual.gameObject.SetActive(false);
        }

        private void Update()
        {
            bool next = harbor.NextUpgrade == upgrade && (gate == null || gate.IsOpen);
            if (visual.gameObject.activeSelf != next)
            {
                visual.gameObject.SetActive(next);
                pop = 0f;
                hold = 0f;
                armed = false;
                if (next && Time.timeSinceLevelLoad > 0.5f) effects.Sparkle(transform.position + Vector3.up * 0.6f, 16);
            }

            if (!next) return;

            pop = Mathf.MoveTowards(pop, 1f, Time.deltaTime / PopSeconds);
            visual.localScale = Vector3.one * (Mathf.Sin(pop * Mathf.PI * 0.5f) + Mathf.Sin(pop * Mathf.PI) * 0.2f);

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= radius * radius;
            int price = harbor.PriceOf(upgrade);
            bool affordable = harbor.Gold >= price;

            pad.sharedMaterial = affordable ? readyMaterial : idleMaterial;
            if (inside && !affordable)
            {
                priceText.text = $"Not enough gold  {GoldText.Short(harbor.Gold)}/{GoldText.Short(price)}";
                priceText.color = MissingText;
            }
            else
            {
                priceText.text = $"{GoldText.Short(price)} Gold";
                priceText.color = affordable ? ReadyText : IdleText;
            }

            if (!inside) armed = true;
            hold = armed && inside && affordable ? hold + Time.deltaTime / harbor.Config.purchaseHoldSeconds : 0f;
            holdFill.fillAmount = Mathf.Clamp01(hold);

            preview.Rotate(0f, 50f * Time.deltaTime, 0f, Space.World);
            float lift = affordable ? Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.18f : 0f;
            preview.localPosition = new Vector3(0f, 0.55f + lift, 0f);

            if (hold >= 1f) harbor.TryPurchase(upgrade);
        }
    }
}
