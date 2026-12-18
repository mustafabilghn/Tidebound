using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Reklamla hızlı alım: sol üstteki film düğmesi (ya da R) oyunu duraklatıp bir pencere açar; ödüllü reklam izlenirse
    /// sıradaki ana satın alma bedelsiz verilir. Yalnız noktası o an açık olan şey verilir (aynı anda tek alım); balığı
    /// yakalanmamış tank ve akvaryum binası verilmez. Alımlar arasında oyun süresiyle bekleme vardır; kalan süre
    /// gösterilmez, düğme o sürece sönük durur ve tıklanmaz.
    /// Düğme reklamı doğrudan başlatmaz: reklam isteme düğmesi oynanış ekranında durmamalıdır (CrazyGames kuralı).
    /// </summary>
    public sealed class QuickUpgrade : MonoBehaviour
    {
        private static bool open;
        private static int closedFrame = -1;

        /// <summary>Pencere açık ya da bu karede kapandı: diğer pencereler tuşları yok sayar.</summary>
        public static bool Blocking => open || closedFrame == Time.frameCount;

        [SerializeField] private Harbor harbor;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborHud hud;
        [SerializeField] private RewardedAd ad;
        [SerializeField] private FinaleShow finale;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private FishOrders orders;
        [SerializeField] private DiveShop shop;

        [SerializeField] private Button openButton;
        [SerializeField] private Image openIcon;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text worthText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private Button watchButton;
        [SerializeField] private CanvasGroup watchGroup;
        [SerializeField] private Button closeButton;

        private struct Choice
        {
            public string title;
            public int price;
            public UpgradeId? upgrade;
            public int item;
            public string blocked;
        }

        private UpgradePad[] pads = new UpgradePad[0];
        private float wait;
        private float scaleBefore = 1f;
        private bool blockedBefore;

        /// <summary>Sıradaki bedelsiz alıma kalan süre (sn).</summary>
        public float Wait => wait;
        public bool IsOpen => open;

        private void Awake()
        {
            open = false;
            closedFrame = -1;
            // Yeni oyunda hemen değil: ilk ucuz yükseltmeler için reklam teklif edilmez.
            wait = harbor.Config.skipAdFirstSeconds;
            pads = FindObjectsByType<UpgradePad>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            openButton.onClick.AddListener(Open);
            watchButton.onClick.AddListener(Watch);
            closeButton.onClick.AddListener(Close);
            panel.SetActive(false);
        }

        private void OnDisable()
        {
            if (open) Restore();
        }

        private void Update()
        {
            // Bekleme yalnız oyun süresiyle akar.
            if (wait > 0f) wait = Mathf.Max(0f, wait - Time.deltaTime);

            bool shown = harbor.Config.adsEnabled && !aquarium.Complete && !finale.Playing && !player.Riding && DiveFish.Diver == null;
            if (openButton.gameObject.activeSelf != shown) openButton.gameObject.SetActive(shown);

            Keyboard keys = SettingsMenu.Blocking || RewardedAd.Showing ? null : Keyboard.current;
            if (keys != null)
            {
                if (open && (keys.escapeKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame)) Close();
                else if (!open && shown && keys.rKey.wasPressedThisFrame) Open();
            }

            bool ready = wait <= 0f;
            openButton.interactable = ready;
            openIcon.color = ready ? HarborHud.GoldColor : new Color(1f, 1f, 1f, 0.3f);

            if (open) Refresh();
        }

        public void Open()
        {
            if (open || wait > 0f || SettingsMenu.IsOpen || RewardedAd.Showing || HarborPlayer.InputBlocked) return;
            if (journal.IsOpen || orders.IsOpen || shop.IsOpen) return;
            open = true;
            blockedBefore = HarborPlayer.InputBlocked;
            HarborPlayer.InputBlocked = true;
            scaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            if (!open) return;
            Restore();
            closedFrame = Time.frameCount;
            panel.SetActive(false);
        }

        private void Restore()
        {
            open = false;
            HarborPlayer.InputBlocked = blockedBefore;
            Time.timeScale = scaleBefore;
        }

        // Sıradaki ana satın alma: adada sıradaki yükseltme, akvaryumda sıradaki tank, fener kademesi ya da denizaltı.
        private bool Find(out Choice choice)
        {
            choice = default;
            if (harbor.NextUpgrade.HasValue)
            {
                foreach (UpgradePad pad in pads)
                {
                    if (!pad.Offering || pad.Upgrade != harbor.NextUpgrade.Value) continue;
                    choice = new Choice { title = pad.Title, price = harbor.PriceOf(pad.Upgrade), upgrade = pad.Upgrade };
                    return true;
                }

                return false;
            }

            for (int i = 0; i < Aquarium.Pads; i++)
            {
                // Akvaryum binasının parası gömülü hazineden gelir; bedelsiz verilirse hazine elde kalırdı.
                if (i == Aquarium.HallPad) continue;
                Aquarium.Offer offer = aquarium.OfferAt(i);
                if (!offer.Valid) continue;
                choice = new Choice
                {
                    title = offer.title,
                    price = offer.price,
                    item = offer.item,
                    blocked = offer.Locked ? $"Catch its fish first ({offer.have}/{offer.need})" : null
                };
                return true;
            }

            return false;
        }

        private void Refresh()
        {
            bool any = Find(out Choice next);
            nameText.text = any ? next.title : "Nothing to buy yet";
            worthText.text = any ? $"Worth {GoldText.Short(next.price)} Gold" : string.Empty;
            bool ready = any && next.blocked == null;
            infoText.text = !any ? "Come back when a new spot appears."
                : next.blocked != null ? next.blocked
                : "Watch a short ad to get it now,\nor buy it with gold at its spot.";
            watchButton.interactable = ready;
            watchGroup.alpha = ready ? 1f : 0.4f;
        }

        private void Watch()
        {
            if (wait > 0f || !Find(out Choice choice) || choice.blocked != null) return;
            ad.Show(() => Give(choice));
        }

        private void Give(Choice choice)
        {
            Close();
            // Bekleme satın almadan önce yazılır: satın alma oyunu kaydeder.
            wait = harbor.Config.skipAdCooldownSeconds;
            bool given = choice.upgrade.HasValue ? harbor.TryGrant(choice.upgrade.Value) : aquarium.TryGrant(choice.item);
            if (given) hud.Toast($"Free upgrade: {choice.title}", 4f);
            else wait = 0f;
        }

        public void WriteTo(SaveData data) => data.skipAdWait = wait;

        public void Restore(SaveData data) => wait = Mathf.Clamp(data.skipAdWait, 0f, harbor.Config.skipAdCooldownSeconds);
    }
}
