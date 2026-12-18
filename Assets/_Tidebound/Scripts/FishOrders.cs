using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumun önündeki görev panosu ("Dive Missions"). Gece çıkanı da dahil bütün dalış balıkları bulununca açılır. Panoda
    /// tek bir görev asılıdır: üç kâğıdın her biri bir balığı ve adedini söyler. Üçü de tamamlanınca ödül panoda alınır ve yeni
    /// görev asılır. Görev geçilemez ya da değiştirilemez; avlanmadan ödülünü almak isteyen reklam izler (arada bekleme süresi vardır). Dalış ve derin deniz türleri istenir: denizaltı alındıktan sonra her görev
    /// rastgele bir bölgeden gelir (bir görevde iki bölge karışmaz) ve panoda hangisi olduğu yazar. Bulunmuş bir
    /// tür, görev beklediği sürece yeniden vurulabilir. Ödül, istenen balık başına sabit bir altındır;
    /// akvaryum büyüdükçe önemsizleşmesin diye yarım dakikalık bilet gelirinin altına da düşmez.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class FishOrders : MonoBehaviour
    {
        /// <summary>Panodaki kâğıt sayısı: siparişteki balık çeşidi.</summary>
        public const int Slots = 3;
        private const int MaxFish = 3;
        private const int Listed = 3;
        // Derin deniz görevleri bu kadar tür bulununca başlar: daha azında hep aynı balıklar istenirdi.
        private const int DeepUnlock = 5;
        private const float RingRadius = 1.1f;
        private const float PromptReach = 2.8f;

        /// <summary>Bir sipariş kâğıdı: istenen balığın resmi, yakalanan/istenen adet ve tamam damgası.</summary>
        [Serializable]
        public class Note
        {
            public GameObject root;
            public Image icon;
            public TMP_Text count;
            public GameObject stamp;
        }

        /// <summary>Ekrandaki penceredeki kâğıt: balığın adı da yazar.</summary>
        [Serializable]
        public sealed class Card : Note
        {
            public TMP_Text label;
        }

        private sealed class Order
        {
            public readonly List<int> species = new List<int>();
            public readonly List<int> need = new List<int>();
            public readonly List<int> have = new List<int>();

            public bool Complete
            {
                get
                {
                    for (int i = 0; i < species.Count; i++)
                        if (have[i] < need[i]) return false;
                    return true;
                }
            }
        }

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [Header("Dünyadaki pano")]
        [SerializeField] private Transform spot;
        [SerializeField] private Transform ring;
        [SerializeField] private Transform target;
        [SerializeField] private GameObject prompt;
        [SerializeField] private RectTransform keyCap;
        [SerializeField] private GameObject worldRoot;
        [SerializeField] private Note[] worldNotes = new Note[Slots];
        [SerializeField] private GameObject worldRewardRow;
        [SerializeField] private TMP_Text worldReward;
        [SerializeField] private GameObject worldEmpty;
        [SerializeField] private Image worldAreaBack;
        [SerializeField] private TMP_Text worldArea;
        [Header("Sipariş penceresi")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Card[] panelNotes = new Card[Slots];
        [SerializeField] private GameObject panelRewardRow;
        [SerializeField] private TMP_Text panelReward;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionBack;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private GameObject panelEmpty;
        [SerializeField] private Image panelAreaBack;
        [SerializeField] private TMP_Text panelArea;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button closeZone;
        [SerializeField] private Sprite[] icons = new Sprite[0];
        [SerializeField] private RewardedAd ad;

        private Order order;
        private readonly int[] individuals = new int[FishSpecies.Count];
        private readonly bool[] nightOnly = new bool[FishSpecies.Count];
        private float refreshIn;
        private float adWait;

        /// <summary>Reklamla yeniden ödül alınabilmesine kalan oyun süresi (saniye).</summary>
        public float AdWait => adWait;

        /// <summary>Sipariş asıldı, ilerledi ya da teslim edildi (kayıt için).</summary>
        public event Action Changed;

        /// <summary>Açılış için gereken dalış türlerinden bulunanlar.</summary>
        public int Found { get; private set; }
        /// <summary>Açılış için gereken dalış türü sayısı.</summary>
        public int Required { get; private set; }
        public bool Unlocked => Required > 0 && Found >= Required;

        /// <summary>Panoda sipariş asılı mı.</summary>
        public bool Active => order != null;

        /// <summary>Ödülü alınmayı bekleyen sipariş var mı.</summary>
        public bool Ready => order != null && order.Complete;
        /// <summary>Görev penceresi açık.</summary>
        public bool IsOpen => panel != null && panel.activeSelf;

        /// <summary>Okun gösterdiği yer (panonun önü).</summary>
        public Transform Target => target;

        /// <summary>Siparişte yalnız derin deniz balığı mı kaldı (yol göstermek için).</summary>
        public bool NeedsSubmarine => Wanted(false).Length == 0 && Wanted(true).Length > 0;

        /// <summary>Siparişte eksik kalanlar.</summary>
        public string Progress => NeedsSubmarine ? Wanted(true) : Wanted(false);

        /// <summary>Siparişte yakalanmayı bekleyen balık sayısı.</summary>
        public int Remaining
        {
            get
            {
                int sum = 0;
                for (int species = 0; species < FishSpecies.Count; species++) sum += Missing(species);
                return sum;
            }
        }

        /// <summary>"Mahi-Mahi x3, Dolphin x1" biçiminde, dalışta ya da derinde eksik kalanlar.</summary>
        public string Wanted(bool deep)
        {
            string text = "";
            int shown = 0, more = 0;
            for (int species = 0; species < FishSpecies.Count; species++)
            {
                int missing = IsDeep(species) == deep ? Missing(species) : 0;
                if (missing == 0) continue;
                if (shown < Listed) text += (shown++ > 0 ? ", " : "") + $"{Label(species)} x{missing}";
                else more++;
            }

            return more > 0 ? $"{text} +{more} more" : text;
        }

        private int Missing(int species)
        {
            int i = order == null ? -1 : order.species.IndexOf(species);
            return i < 0 ? 0 : order.need[i] - order.have[i];
        }

        private string Label(int species) => FishSpecies.NameOf(species) + (nightOnly[species] ? " (night)" : "");

        /// <summary>Sipariş bu türden hâlâ bekliyor mu; zıpkın bulunmuş türe yalnız o zaman kilitlenir.</summary>
        public bool Wants(int species) => species >= 0 && Missing(species) > 0;

        /// <summary>İstenen balık yakalandı; ekrana yazılacak cümleyi döner.</summary>
        public string Record(int species)
        {
            if (!Wants(species)) return null;
            int i = order.species.IndexOf(species);
            order.have[i]++;
            Refresh();
            Changed?.Invoke();
            return order.Complete
                ? "Mission complete! Claim it at the Dive Missions board"
                : $"Mission: {FishSpecies.NameOf(species)} {order.have[i]}/{order.need[i]}";
        }

        /// <summary>Sahne kurulurken: panodaki ve penceredeki sipariş kâğıtları.</summary>
        public void ConfigureNotes(Note[] board, Card[] screen)
        {
            worldNotes = board;
            panelNotes = screen;
        }

        private void Awake()
        {
            // Bir türden aynı anda kaç balık yakalanabileceği: sipariş yeniden doğmasını bekletmesin.
            foreach (DiveFish fish in FindObjectsByType<DiveFish>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (fish.Species < 0) continue;
                individuals[fish.Species]++;
                nightOnly[fish.Species] |= fish.NightOnly;
            }

            actionButton.onClick.AddListener(Act);
            closeButton.onClick.AddListener(Close);
            closeZone.onClick.AddListener(Close);
            panel.SetActive(false);
            prompt.SetActive(false);
            ring.gameObject.SetActive(false);
            worldRoot.SetActive(false);
        }

        private void OnDisable()
        {
            if (panel != null && panel.activeSelf) Close();
        }

        private static bool IsDeep(int species) => FishSpecies.PageOf(species) >= FishSpecies.FirstDeepPage;

        // İlk dalış sayfasından sonrakiler: ev sularının türleri siparişe girmez.
        private bool Eligible(int species) => FishSpecies.PageOf(species) >= Aquarium.FirstHuntPage && individuals[species] > 0
            && journal.IsDiscovered(species) && (!IsDeep(species) || aquarium.SubReady);

        private void CountFound()
        {
            int found = 0, required = 0;
            for (int species = 0; species < FishSpecies.Count; species++)
            {
                if (FishSpecies.PageOf(species) != Aquarium.FirstHuntPage || individuals[species] == 0) continue;
                required++;
                if (journal.IsDiscovered(species)) found++;
            }

            Found = found;
            Required = required;
        }

        // Tek bölgeden üç ayrı tür seçilir; değiştirilen siparişin türleri, yeterince başka tür varsa yeniden gelmez.
        // Derin denizde yeterli tür bulunduysa bölge her görevde rastgele seçilir: oyuncu tek göreve iki yolculuk yapmaz.
        private Order Make(Order replaced)
        {
            var dive = new List<int>();
            var deep = new List<int>();
            for (int species = 0; species < FishSpecies.Count; species++)
                if (Eligible(species)) (IsDeep(species) ? deep : dive).Add(species);
            List<int> pool = deep.Count >= DeepUnlock && (dive.Count < Slots || UnityEngine.Random.value < 0.5f) ? deep : dive;
            if (replaced != null)
                for (int i = 0; i < replaced.species.Count && pool.Count > Slots; i++) pool.Remove(replaced.species[i]);
            if (pool.Count < Slots) return null;

            var made = new Order();
            for (int i = 0; i < Slots; i++)
            {
                int pick = UnityEngine.Random.Range(0, pool.Count);
                int species = pool[pick];
                pool.RemoveAt(pick);
                int count = UnityEngine.Random.Range(1, Mathf.Min(individuals[species], MaxFish) + 1);
                made.species.Add(species);
                made.need.Add(count);
                made.have.Add(0);
            }

            return made;
        }

        private int RewardOf(Order order)
        {
            HarborConfig config = harbor.Config;
            int reward = 0;
            for (int i = 0; i < order.species.Count; i++)
                reward += order.need[i] * config.MissionRewardOf(order.species[i], IsDeep(order.species[i]));
            // Alt sınır yuvarlak binlik: panoda yazanla verilen aynı olsun.
            int floor = Mathf.RoundToInt(aquarium.IncomePerMinute * config.missionRewardFloorMinutes / 1000f) * 1000;
            return Mathf.Max(reward, floor);
        }

        private void Fill()
        {
            CountFound();
            if (!Unlocked)
            {
                // Şart sağlanmadan asılmış sipariş kalmasın (eski kayıtlar).
                order = null;
                return;
            }

            if (order != null) return;
            order = Make(null);
            if (order == null) return;
            hud.Toast("Dive Missions unlocked! Check the board by the entrance", 5f);
            Changed?.Invoke();
        }

        // Penceredeki tek düğme: görev bittiyse ödülü alır; bitmediyse reklam izlenince aynı ödülü avlanmadan verir
        // (son reklamla alımın üstünden bekleme süresi geçtiyse).
        private void Act()
        {
            if (order == null) return;
            if (order.Complete)
            {
                Pay("Mission complete!");
                return;
            }

            if (adWait > 0f || !harbor.Config.adsEnabled) return;
            Order shown = order;
            ad.Show(() =>
            {
                if (order != shown) return;
                // Ödülle birlikte kayda girsin diye önce süre başlar.
                adWait = harbor.Config.missionAdCooldownSeconds;
                Pay("Reward claimed!");
            });
        }

        // Ödülü verir ve yeni görevi asar.
        private void Pay(string message)
        {
            int reward = RewardOf(order);
            harbor.AddBonus(reward);
            sounds.PlayCoins();
            effects.Sparkle(spot.position + Vector3.up * 2.2f, 36);
            hud.Toast($"{message} +{GoldText.Short(reward)} Gold", 4f);
            order = Make(order);
            Refresh();
            Changed?.Invoke();
        }

        private void Update()
        {
            bool open = aquarium.IsOpen;
            if (worldRoot.activeSelf != open) worldRoot.SetActive(open);
            if (ring.gameObject.activeSelf != open) ring.gameObject.SetActive(open);
            if (!open)
            {
                prompt.SetActive(false);
                refreshIn = 0f;
                return;
            }

            // Yalnız oyun süresi sayılır: oyun duraklatılmışken ve kapalıyken beklemez.
            if (adWait > 0f) adWait = Mathf.Max(0f, adWait - Time.deltaTime);

            // Pano her zaman güncellenir: kilitliyken yazı, bütün balıklar bulununca hemen görev.
            refreshIn -= Time.deltaTime;
            if (refreshIn <= 0f)
            {
                refreshIn = 0.5f;
                Fill();
                Refresh();
            }

            Keyboard keys = SettingsMenu.Blocking || RewardedAd.Showing ? null : Keyboard.current;
            if (panel.activeSelf)
            {
                // Günlük açılırsa pencere kapanır; girdiyi artık günlük tutar.
                if (journal.IsOpen) panel.SetActive(false);
                else if (keys != null && (keys.escapeKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)) Close();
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

        private void Open()
        {
            prompt.SetActive(false);
            panel.SetActive(true);
            HarborPlayer.InputBlocked = true;
            Fill();
            Refresh();
        }

        private void Close()
        {
            panel.SetActive(false);
            HarborPlayer.InputBlocked = false;
        }

        // ---------------------------------------------------------------- Görünüm

        private void Refresh()
        {
            CountFound();
            for (int i = 0; i < Slots; i++)
            {
                Show(worldNotes[i], i);
                Show(panelNotes[i], i);
            }

            bool any = order != null;
            ShowArea(any);
            worldRewardRow.SetActive(any);
            panelRewardRow.SetActive(any);
            actionButton.gameObject.SetActive(any && (order.Complete || harbor.Config.adsEnabled));
            if (any)
            {
                string reward = GoldText.Short(RewardOf(order));
                worldReward.text = reward;
                panelReward.text = reward;
                bool waiting = !order.Complete && adWait > 0f;
                // Kalan süre yazılmaz: düğme gri ve kapalı durur, süre dolunca yeniden açılır.
                actionText.text = order.Complete ? "CLAIM" : "WATCH AD TO CLAIM";
                actionBack.color = order.Complete ? new Color(0.24f, 0.62f, 0.32f)
                    : waiting ? new Color(0.45f, 0.47f, 0.50f)
                    : new Color(0.42f, 0.34f, 0.70f);
                actionButton.interactable = !waiting;
            }

            string locked = $"Catch all dive fish\nto unlock missions\n{Found}/{Required}";
            foreach (GameObject empty in new[] { worldEmpty, panelEmpty })
            {
                empty.SetActive(!any);
                if (!any) empty.GetComponentInChildren<TMP_Text>(true).text = locked;
            }
        }

        // Balığın hangi bölgede yaşadığı unutulabilir: görevin yeri panoda ve pencerede yazar. İki bölgeli görev yalnız
        // eski kayıttan gelebilir.
        private void ShowArea(bool any)
        {
            worldAreaBack.gameObject.SetActive(any);
            panelAreaBack.gameObject.SetActive(any);
            if (!any) return;
            bool deep = false, dive = false;
            foreach (int species in order.species)
                if (IsDeep(species)) deep = true;
                else dive = true;
            worldArea.text = deep && dive ? "PIER + SUB" : deep ? "SUBMARINE" : "DIVE PIER";
            panelArea.text = deep && dive ? "DIVE PIER + SUBMARINE" : deep ? "TAKE THE SUBMARINE" : "DIVE FROM THE PIER";
            worldAreaBack.color = panelAreaBack.color = deep ? new Color(0.19f, 0.25f, 0.55f) : new Color(0.08f, 0.50f, 0.55f);
        }

        private void Show(Note note, int index)
        {
            bool used = order != null && index < order.species.Count;
            note.root.SetActive(used);
            if (!used) return;
            int species = order.species[index];
            note.icon.sprite = icons[species];
            note.count.text = $"{order.have[index]}/{order.need[index]}";
            note.stamp.SetActive(order.have[index] >= order.need[index]);
            if (note is Card card) card.label.text = Label(species);
        }

        // ---------------------------------------------------------------- Kayıt

        public void WriteTo(SaveData data)
        {
            data.orders.Clear();
            data.missionAdWait = adWait;
            if (order == null) return;
            var parts = new string[order.species.Count];
            for (int k = 0; k < parts.Length; k++) parts[k] = $"{(SpeciesId)order.species[k]}:{order.need[k]}:{order.have[k]}";
            data.orders.Add(string.Join(",", parts));
        }

        // Üç çeşitli olmayan kayıtlar (kâğıt başına ayrı görevli eski biçim) okunmaz; yerine yeni sipariş asılır.
        public void Restore(SaveData data)
        {
            order = null;
            adWait = Mathf.Clamp(data.missionAdWait, 0f, harbor.Config.missionAdCooldownSeconds);
            foreach (string entry in data.orders)
            {
                // Eski kayıtlarda balıklardan sonra "|" ile ödül bilgisi gelir; artık ödül balıklardan hesaplanır.
                var read = new Order();
                foreach (string part in entry.Split('|')[0].Split(','))
                {
                    string[] bits = part.Split(':');
                    if (bits.Length != 3 || !Enum.TryParse(bits[0], out SpeciesId id)
                        || !int.TryParse(bits[1], out int need) || !int.TryParse(bits[2], out int have)) continue;
                    read.species.Add((int)id);
                    read.need.Add(need);
                    read.have.Add(have);
                }

                if (read.species.Count != Slots) continue;
                order = read;
                return;
            }
        }
    }
}
