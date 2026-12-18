using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Saklanan oyun. Yükseltmeler ve türler adlarıyla yazılır: listelerin sırası değişse de eski kayıt bozulmaz.
    /// Sayı dizileri <see cref="FishKind"/> sırasıyladır; yeni tür yalnızca sona eklenebilir.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int gold;
        public List<string> upgrades = new List<string>();
        public int[] carried = new int[0];
        public int[] haul = new int[0];
        public int[] premium = new int[0];
        public int craneSold;
        public int[] stock = new int[0];
        public int[] money = new int[0];
        public int[] caught = new int[0];
        public int[] delivered = new int[0];
        public int[] collected = new int[0];
        public List<string> speciesFound = new List<string>();
        public List<string> speciesClaimed = new List<string>();
        /// <summary>Akvaryumun satın alınanları: "Hall", "Tank1".."Tank4", "Fish:Sardine"...</summary>
        public List<string> aquarium = new List<string>();
        public List<string> orders = new List<string>();
        /// <summary>Dalış dükkânındaki seviyeler (<see cref="DiveUpgrade"/> sırasıyla).</summary>
        public int[] diveShop = new int[0];
        /// <summary>Görevi reklamla yeniden alabilmeye kalan oyun süresi (saniye).</summary>
        public float missionAdWait;
        /// <summary>Reklamla bedelsiz alıma kalan bekleme (sn).</summary>
        public float skipAdWait;
        public int[] journalMisses = new int[0];
        public bool horizonShown;
        public float dayTime;
    }

    /// <summary>
    /// Oyunu kendiliğinden saklar ve açılışta geri yükler (PlayerPrefs; sitede <see cref="Platform"/> kaydı). Her satın almada,
    /// birkaç saniyede bir ve oyun arka plana geçince ya da kapanınca yazar. Konuklar, yoldaki tekneler, tuzakların
    /// doluluğu ve oyuncunun yeri saklanmaz; bunlar baştan başlar.
    /// </summary>
    // Bütün nesnelerin Start'ı çalıştıktan sonra yüklenir.
    [DefaultExecutionOrder(200)]
    public sealed class HarborSave : MonoBehaviour
    {
        public const string Key = "Tidebound.Save";
        /// <summary>Editördeki "şuradan başla" denemesinin işareti.</summary>
        public const string TestStartKey = "Tidebound.TestStart.Place";
        private const float AutoSeconds = 5f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborProgression progression;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private DiveShop shop;
        [SerializeField] private QuickUpgrade quick;

        private float timer;
        // Yükleme bitmeden yazılmaz; yoksa boş oyun kaydın üstüne yazılırdı.
        private bool ready;
        // Site henüz hazır değil; hazır olunca yüklenecek.
        private bool waiting;

        /// <summary>Editörde bir deneme başlangıcı seçiliyken gerçek kayıt ne okunur ne de değiştirilir.</summary>
        private static bool Disabled
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetInt(TestStartKey, 0) != 0;
#else
                return false;
#endif
            }
        }

        public static bool HasSave => !Disabled && (PlayerPrefs.HasKey(Key) ||
                                                    Platform.Current is { Ready: true } site && !string.IsNullOrEmpty(site.Load(Key)));

        private void OnEnable()
        {
            harbor.Purchased += OnPurchased;
            aquarium.Changed += SaveNow;
            shop.Changed += SaveNow;
        }

        private void OnDisable()
        {
            harbor.Purchased -= OnPurchased;
            aquarium.Changed -= SaveNow;
            shop.Changed -= SaveNow;
        }

        private void SaveNow() => Save();

        private void Start()
        {
            if (Disabled) return;
            waiting = Platform.Current is { Ready: false };
            if (!waiting) ready = Load();
        }

        private void Update()
        {
            if (waiting && Platform.Current.Ready)
            {
                waiting = false;
                ready = Load();
            }

            timer += Time.unscaledDeltaTime;
            if (timer >= AutoSeconds) Save();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();

        private void OnPurchased(UpgradeId id)
        {
            if (!harbor.Restoring) Save();
        }

        private void Save()
        {
            if (!ready) return;
            timer = 0f;
            var data = new SaveData
            {
                horizonShown = progression.HorizonShown,
                dayTime = cycle.Fraction
            };
            harbor.WriteTo(data);
            journal.WriteTo(data);
            aquarium.WriteTo(data);
            shop.WriteTo(data);
            quick.WriteTo(data);
            string json = JsonUtility.ToJson(data);
            if (Platform.Current != null) Platform.Current.Store(Key, json);
            else
            {
                PlayerPrefs.SetString(Key, json);
                PlayerPrefs.Save();
            }
        }

        /// <returns>Üzerine yazılabilir mi: kayıt yoksa ya da yüklendiyse true.</returns>
        private bool Load()
        {
            string json = Platform.Current != null ? Platform.Current.Load(Key) : PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return true;

            SaveData data = null;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                // Aşağıda bozuk kayıt olarak ele alınır.
            }

            if (data == null || data.version < 1)
            {
                // Okunamayan kayıt kaybolmasın diye kenara alınır ve oyun baştan başlar.
                PlayerPrefs.SetString(Key + ".bozuk", json);
                Debug.LogWarning("Tidebound: kayıt okunamadı, oyun baştan başlıyor.");
                return true;
            }

            // Daha yeni bir sürümün kaydı bu sürümle ezilmez.
            if (data.version > SaveData.CurrentVersion) return false;

            harbor.Restore(data);
            if (data.horizonShown) progression.RestoreHorizon();
            journal.Restore(data);
            aquarium.Restore(data);
            shop.Restore(data);
            quick.Restore(data);
            cycle.Show(data.dayTime);
            return true;
        }
    }
}
