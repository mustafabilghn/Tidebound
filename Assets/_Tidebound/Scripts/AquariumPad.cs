using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumdaki satın alma noktası: o noktada satılan şey (salon, tank, tür) varken görünür, üzerinde kısa süre
    /// durunca altın yetiyorsa alınır. Satılan şey değişince yazısı da değişir.
    /// </summary>
    public sealed class AquariumPad : MonoBehaviour
    {
        private const float PopSeconds = 0.4f;

        private static readonly Color ReadyText = new Color(1f, 0.87f, 0.35f);
        private static readonly Color IdleText = new Color(0.93f, 0.95f, 0.97f);
        private static readonly Color MissingText = new Color(1f, 0.55f, 0.48f);

        [SerializeField] private Aquarium aquarium;
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [Tooltip("Aquarium.Pads içindeki numarası: 0-12 tanklar, sonra salon, denizaltı ve fener.")]
        [SerializeField, Min(0)] private int pad;
        [SerializeField, Min(0.3f)] private float radius = 0.9f;
        [SerializeField] private Transform visual;
        [SerializeField] private Renderer disc;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material readyMaterial;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private Image holdFill;
        [Tooltip("Noktanın üstünde dönen örnek.")]
        [SerializeField] private Transform preview;

        private float hold;
        private float pop;
        private bool armed;
        private int shownItem = -2;
        private int shownHave = -1;

        /// <summary>Noktada şu an görünen satışın numarası; yoksa -1.</summary>
        public int Item => visual.gameObject.activeInHierarchy ? shownItem : -1;
        public int Pad => pad;
        public string Title => titleText.text;

        private void Start()
        {
            holdFill.fillAmount = 0f;
            visual.gameObject.SetActive(false);
        }

        private void Update()
        {
            Aquarium.Offer offer = aquarium.OfferAt(pad);
            bool next = offer.Valid;
            if (visual.gameObject.activeSelf != next || offer.item != shownItem)
            {
                bool appearing = next && !visual.gameObject.activeSelf;
                visual.gameObject.SetActive(next);
                shownItem = offer.item;
                shownHave = -1;
                hold = 0f;
                armed = false;
                if (next)
                {
                    titleText.text = offer.title;
                    // Yeni teklif yeniden büyüyerek belirir.
                    pop = 0f;
                    if (appearing && Time.timeSinceLevelLoad > 0.5f) effects.Sparkle(transform.position + Vector3.up * 0.6f, 16);
                }
            }

            if (!next) return;

            if (offer.have != shownHave)
            {
                shownHave = offer.have;
                hintText.text = offer.Locked ? $"{offer.hint}  {offer.have}/{offer.need}" : offer.hint;
            }

            pop = Mathf.MoveTowards(pop, 1f, Time.deltaTime / PopSeconds);
            visual.localScale = Vector3.one * (Mathf.Sin(pop * Mathf.PI * 0.5f) + Mathf.Sin(pop * Mathf.PI) * 0.2f);

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= radius * radius;
            int price = offer.price;
            bool locked = offer.Locked;
            bool affordable = !locked && harbor.Gold >= price;

            disc.sharedMaterial = affordable ? readyMaterial : idleMaterial;
            if (inside && locked)
            {
                priceText.text = $"Not caught yet  {offer.have}/{offer.need}";
                priceText.color = MissingText;
            }
            else if (inside && !affordable)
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

            if (hold >= 1f)
            {
                hold = 0f;
                aquarium.TryBuy(offer.item);
            }
        }
    }
}
