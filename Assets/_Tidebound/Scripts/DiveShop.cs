using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>Dükkânda satılanlar. İlk dördü dalıcının, son dördü denizaltının; sıra kayıtta da kullanılır.</summary>
    public enum DiveUpgrade { HarpoonPower, QuickReload, Flippers, SilentDiver, SubHarpoon, Engine, Headlight, Sonar }

    /// <summary>
    /// Akvaryum girişinin sağındaki tezgâhta "Dive Shop": halkasında E ile açılan menüden dalıcı ve denizaltı ayrı sekmelerde
    /// yükseltilir. Seviyeleri ve oyundaki karşılıklarını bu parça tutar; dalış bölgeleri değerleri buradan okur.
    /// </summary>
    public sealed class DiveShop : MonoBehaviour
    {
        public const int Count = 8;
        public const int PerTab = 4;
        public const int Levels = 3;
        private const float PromptReach = 4.5f;
        private const float RingRadius = 1.3f;

        // Seviyeye göre değerler (0 = yükseltmesiz).
        private static readonly float[] Damage = { 1f, 1.5f, 2f, 3f };
        private static readonly float[] Reload = { Harpoon.BaseReload, 1.15f, 0.95f, 0.8f };
        private static readonly float[] Kick = { 1f, 1.15f, 1.3f, 1.45f };
        private static readonly float[] Spook = { 1f, 0.85f, 0.7f, 0.55f };
        private static readonly int[] DriveMetres = { 12, 14, 16, 18 };
        private static readonly int[] LampMetres = { 38, 46, 55, 65 };
        private static readonly float[] LampPower = { 1f, 1.25f, 1.55f, 1.9f };
        private static readonly float[] LampFog = { 1f, 0.9f, 0.82f, 0.74f };

        private static readonly string[] Names =
            { "Harpoon Power", "Quick Reload", "Flippers", "Silent Diver", "Sub Harpoon", "Engine", "Headlight", "Sonar" };

        [Serializable]
        public sealed class Row
        {
            public GameObject root;
            public TMP_Text name;
            public TMP_Text effect;
            public Image[] pips;
            public Button button;
            public Image back;
            public TMP_Text price;
            public GameObject coin;
            public Image iconBack;
            public Image icon;
            public GameObject check;
        }

        // Satır sırasına göre simgenin zemin rengi.
        private static readonly Color[] Tints =
        {
            new Color(0.86f, 0.40f, 0.30f), new Color(0.93f, 0.66f, 0.18f), new Color(0.20f, 0.60f, 0.72f), new Color(0.46f, 0.42f, 0.74f)
        };

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [Header("Tezgâhtaki işaretler")]
        [SerializeField] private GameObject signs;
        [Tooltip("Tabeladaki yazı; tezgâh kurulunca görünür.")]
        [SerializeField] private GameObject nameplate;
        [SerializeField] private Transform spot;
        [SerializeField] private Transform ring;
        [SerializeField] private GameObject prompt;
        [SerializeField] private RectTransform keyCap;
        [Header("Menü")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Row[] rows = new Row[PerTab];
        [SerializeField] private Button diverTab;
        [SerializeField] private Image diverBack;
        [SerializeField] private Button subTab;
        [SerializeField] private Image subBack;
        [SerializeField] private TMP_Text lockText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button closeZone;
        [Tooltip("Yükseltme sırasıyla satır simgeleri.")]
        [SerializeField] private Sprite[] icons = new Sprite[Count];
        [Header("Soldaki resim")]
        [SerializeField] private Image portrait;
        [SerializeField] private Sprite diverPortrait;
        [SerializeField] private Sprite subPortrait;
        [SerializeField] private TMP_Text levelTitle;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private RectTransform levelFill;

        private readonly int[] levels = new int[Count];
        private int tab;
        private float refreshIn;

        /// <summary>Bir yükseltme alındı (kayıt için).</summary>
        public event Action Changed;

        /// <summary>Menü açık.</summary>
        public bool IsOpen => panel != null && panel.activeSelf;
        /// <summary>Dükkân açık mı: akvaryum açık ve dalış istasyonu alınmış.</summary>
        public bool Available => aquarium.IsOpen && aquarium.DiveOwned;
        public Transform Spot => spot;

        public int Level(DiveUpgrade upgrade) => levels[(int)upgrade];
        public static int MaxLevel(DiveUpgrade upgrade) => upgrade == DiveUpgrade.Sonar ? 1 : Levels;
        private static bool Submarine(DiveUpgrade upgrade) => (int)upgrade >= PerTab;

        /// <summary>Dalıcının zıpkınının bir vuruşta götürdüğü can.</summary>
        public float DiverDamage => Damage[Level(DiveUpgrade.HarpoonPower)];
        public float DiverReload => Reload[Level(DiveUpgrade.QuickReload)];
        /// <summary>Yüzme hızı çarpanı.</summary>
        public float DiverSpeed => Kick[Level(DiveUpgrade.Flippers)];
        /// <summary>Balıkların dalıcıyı fark etme mesafesinin çarpanı.</summary>
        public float DiverSpook => Spook[Level(DiveUpgrade.SilentDiver)];
        public float SubDamage => Damage[Level(DiveUpgrade.SubHarpoon)];
        /// <summary>Denizaltı hız çarpanı.</summary>
        public float SubSpeed => DriveMetres[Level(DiveUpgrade.Engine)] / (float)DriveMetres[0];
        /// <summary>Farın menzil çarpanı.</summary>
        public float LampReach => LampMetres[Level(DiveUpgrade.Headlight)] / (float)LampMetres[0];
        public float LampStrength => LampPower[Level(DiveUpgrade.Headlight)];
        /// <summary>Far yanarken su altı sisinin çarpanı: uzağı gösteren far.</summary>
        public float LampClear => LampFog[Level(DiveUpgrade.Headlight)];
        /// <summary>Farın huzmesine eklenen derece.</summary>
        public float LampWiden => Level(DiveUpgrade.Headlight) * 4f;
        public bool HasSonar => Level(DiveUpgrade.Sonar) > 0;

        /// <summary>Sıradaki seviyenin fiyatı; en üst seviyedeyse 0.</summary>
        public int PriceOf(DiveUpgrade upgrade)
        {
            int level = Level(upgrade);
            if (level >= MaxLevel(upgrade)) return 0;
            HarborConfig config = harbor.Config;
            if (upgrade == DiveUpgrade.Sonar) return config.sonarPrice;
            return (Submarine(upgrade) ? config.subUpgradePrices : config.diverUpgradePrices)[level];
        }

        public bool TryBuy(DiveUpgrade upgrade)
        {
            if (Submarine(upgrade) && !aquarium.SubReady) return false;
            if (Level(upgrade) >= MaxLevel(upgrade) || !harbor.TrySpend(PriceOf(upgrade))) return false;
            levels[(int)upgrade]++;
            sounds.PlayPurchase();
            effects.Sparkle(spot.position + Vector3.up * 2.4f, 30);
            Changed?.Invoke();
            if (IsOpen) Refresh();
            return true;
        }

        /// <summary>Sahne kurulurken: menüdeki satırlar.</summary>
        public void ConfigureRows(Row[] list) => rows = list;

        private void Awake()
        {
            diverTab.onClick.AddListener(() => Show(0));
            subTab.onClick.AddListener(() => Show(1));
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                rows[i].button.onClick.AddListener(() => TryBuy((DiveUpgrade)(tab * PerTab + row)));
            }

            closeButton.onClick.AddListener(Close);
            closeZone.onClick.AddListener(Close);
            panel.SetActive(false);
            prompt.SetActive(false);
            signs.SetActive(false);
            nameplate.SetActive(false);
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        private void Update()
        {
            bool available = Available;
            if (signs.activeSelf != available) signs.SetActive(available);
            // Tezgâh salonun parçasıdır: yeni bölüm yapılırken de yerinde durur, yazısı da.
            if (nameplate.activeSelf != aquarium.DiveOwned) nameplate.SetActive(aquarium.DiveOwned);
            if (!available)
            {
                prompt.SetActive(false);
                return;
            }

            Keyboard keys = SettingsMenu.Blocking || RewardedAd.Showing ? null : Keyboard.current;
            if (IsOpen)
            {
                // Günlük açılırsa menü kapanır; girdiyi artık günlük tutar.
                if (journal.IsOpen) panel.SetActive(false);
                else if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)) Close();
                else if ((refreshIn -= Time.deltaTime) <= 0f) Refresh();
                return;
            }

            Vector3 offset = player.transform.position - spot.position;
            offset.y = 0f;
            bool underwater = DiveFish.Diver != null;
            bool near = !underwater && offset.sqrMagnitude <= PromptReach * PromptReach;
            bool inside = !underwater && offset.sqrMagnitude <= RingRadius * RingRadius;
            prompt.SetActive(near);
            float pulse = inside ? 1f : 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            ring.localScale = new Vector3(pulse, 1f, pulse);
            if (near) keyCap.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.07f * (inside ? 1.6f : 1f));

            if (inside && !HarborPlayer.InputBlocked && keys != null && keys.eKey.wasPressedThisFrame) Open();
        }

        public void Open()
        {
            prompt.SetActive(false);
            panel.SetActive(true);
            HarborPlayer.InputBlocked = true;
            // Denizaltı hazırken açılınca son bakılan sekme kalır.
            Show(aquarium.SubReady ? tab : 0);
        }

        public void Close()
        {
            panel.SetActive(false);
            HarborPlayer.InputBlocked = false;
        }

        /// <summary>0 dalıcı, 1 denizaltı sekmesi.</summary>
        public void Show(int which)
        {
            tab = which;
            Refresh();
        }

        private void Refresh()
        {
            refreshIn = 0.25f;
            bool locked = tab == 1 && !aquarium.SubReady;
            diverBack.color = tab == 0 ? new Color(0.20f, 0.52f, 0.78f) : new Color(0.13f, 0.22f, 0.33f);
            subBack.color = tab == 1 ? new Color(0.20f, 0.52f, 0.78f) : new Color(0.13f, 0.22f, 0.33f);
            // Denizaltı alınana kadar resmi ve seviyesi hiç görünmez: nasıl bir şey olduğu merak konusu kalsın.
            portrait.transform.parent.gameObject.SetActive(!locked);
            if (!locked) RefreshPortrait();
            lockText.gameObject.SetActive(locked);
            goldText.text = GoldText.Short(harbor.Gold);

            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                row.root.SetActive(!locked);
                if (locked) continue;

                var upgrade = (DiveUpgrade)(tab * PerTab + i);
                int level = Level(upgrade), max = MaxLevel(upgrade), price = PriceOf(upgrade);
                bool full = level >= max, affordable = !full && harbor.Gold >= price;
                row.name.text = Names[(int)upgrade];
                row.icon.sprite = icons[(int)upgrade];
                row.iconBack.color = Tints[i];
                row.effect.text = EffectText(upgrade);
                for (int pip = 0; pip < row.pips.Length; pip++)
                {
                    row.pips[pip].gameObject.SetActive(pip < max);
                    row.pips[pip].color = pip < level ? HarborHud.GoldColor : new Color(1f, 1f, 1f, 0.16f);
                }

                row.price.text = full ? "MAX" : GoldText.Short(price);
                row.price.color = full ? HarborHud.GoldColor : Color.white;
                row.coin.SetActive(!full);
                row.check.SetActive(full);
                row.button.interactable = affordable;
                row.back.color = full ? new Color(1f, 0.84f, 0.28f, 0.16f)
                    : affordable ? new Color(0.24f, 0.62f, 0.32f)
                    : new Color(0.45f, 0.47f, 0.50f);
            }
        }

        // Soldaki resim ve sekmenin toplam seviyesi.
        private void RefreshPortrait()
        {
            portrait.sprite = tab == 0 ? diverPortrait : subPortrait;
            int have = 0, total = 0;
            for (int i = tab * PerTab; i < (tab + 1) * PerTab; i++)
            {
                have += levels[i];
                total += MaxLevel((DiveUpgrade)i);
            }

            levelTitle.text = tab == 0 ? "Diver level" : "Submarine level";
            levelText.text = have + " / " + total;
            levelFill.gameObject.SetActive(have > 0);
            levelFill.sizeDelta = new Vector2(((RectTransform)levelFill.parent).sizeDelta.x * have / total, levelFill.sizeDelta.y);
        }

        // Satırın açıklaması: şimdiki değer ve alınırsa olacağı.
        private string EffectText(DiveUpgrade upgrade)
        {
            int level = Level(upgrade);
            int next = Mathf.Min(level + 1, MaxLevel(upgrade));
            string Step(Func<int, string> value) => level == next ? value(level) : $"{value(level)}  >  {value(next)}";

            switch (upgrade)
            {
                // Örnek balık: dalışta en dayanıklılardan manta, derinde kaşalot.
                case DiveUpgrade.HarpoonPower: return "Manta Ray: " + Step(l => Hits(5, Damage[l])) + " hits";
                case DiveUpgrade.QuickReload: return "Reload: " + Step(l => Reload[l].ToString("0.00", CultureInfo.InvariantCulture) + " s");
                case DiveUpgrade.Flippers: return "Swim speed: " + Step(l => "+" + Mathf.RoundToInt((Kick[l] - 1f) * 100f) + "%");
                case DiveUpgrade.SilentDiver: return "Fish notice you: " + Step(l => Mathf.RoundToInt(Spook[l] * 100f) + "%");
                case DiveUpgrade.SubHarpoon: return "Sperm Whale: " + Step(l => Hits(10, Damage[l])) + " hits";
                case DiveUpgrade.Engine: return "Speed: " + Step(l => DriveMetres[l] + " m/s");
                case DiveUpgrade.Headlight: return "Light: " + Step(l => LampMetres[l] + " m");
                default: return "Points to the fish you need";
            }
        }

        private static string Hits(int health, float damage) => Mathf.CeilToInt(health / damage).ToString();

        // ---------------------------------------------------------------- Kayıt

        public void WriteTo(SaveData data) => data.diveShop = (int[])levels.Clone();

        public void Restore(SaveData data)
        {
            for (int i = 0; i < Count; i++)
                levels[i] = data.diveShop != null && i < data.diveShop.Length
                    ? Mathf.Clamp(data.diveShop[i], 0, MaxLevel((DiveUpgrade)i))
                    : 0;
        }
    }
}
