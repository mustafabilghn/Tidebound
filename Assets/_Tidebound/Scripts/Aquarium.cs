using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki akvaryum. Bölüm bölüm kurulur ve sırayla doldurulur: salon alınınca meydan ve sol kanat yükselir;
    /// bir bölümün bütün tankları dolunca sonraki bölüm kendiliğinden kurulur (sol kanat, ön havuzlar, sağ kanat). Dev okyanus
    /// tankının arka bölümü ise en sonda, en pahalı alım olarak satılır. Aynı anda tek şey satılır: tank ya da
    /// denizaltı parçası. Dalış istasyonu salonla birlikte gelir. Bir tank, içinde yaşayacak türlerin hepsi yakalanmadan satılmaz; alınınca hepsi birden dökülür.
    /// Ziyaretçi ve gelir, ilk tank açılınca başlar. Sergilenen her tür ziyaretçi geliri getirir; gelir kapının yanında birikir ve oyuncu yürüyerek toplar.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class Aquarium : MonoBehaviour
    {
        /// <summary>Tanklar ve havuzlar; her birinin kendi satın alma noktası vardır.</summary>
        public const int Spots = 13;
        /// <summary>Ortadaki dev okyanus tankı: son bölümle birlikte gelir.</summary>
        public const int OceanSpot = 5;
        /// <summary>Akvaryumda sergilenecek yeri olmayan tür.</summary>
        public const int NoSpot = -1;
        /// <summary>Salonun satın alma noktasının numarası (tank noktalarından sonra).</summary>
        public const int HallPad = Spots;
        /// <summary>Denizaltı alanı: iskele ve denizaltının aşamaları sırayla aynı noktadan alınır.</summary>
        public const int SubPad = Spots + 1;
        /// <summary>Deniz fenerinin dibindeki nokta: ışığın kademeleri sırayla buradan alınır.</summary>
        public const int LighthousePad = Spots + 2;
        public const int Pads = Spots + 3;
        public const int LighthouseLevels = 3;
        // Satış sırasında fener kademeleri bu numaradan başlar (LightStep, +1, +2); hepsi aynı noktadan alınır.
        private const int LightStep = 100;
        /// <summary>Yapının bölümleri: 0 meydan, 1 sol kanat, 2 ön havuzlar, 3 sağ kanat, 4 arka bölüm.</summary>
        public const int Rooms = 6;
        /// <summary>Meydan ile sol kanat birlikte kurulur; inşaat ipi sonradan açılan bölümlerdedir.</summary>
        public const int FirstRopedRoom = 2;

        // Satış sırası, bölüm bölüm: bir bölümdeki her şey bitmeden sonraki kurulmaz. Aynı anda yalnız tek şey satılır;
        // deniz fenerinin kademeleri de bu sıradadır.
        private static readonly int[][] RoomSteps =
        {
            new int[0],
            new[] { 0, 6, 7, 1, 8 },
            new[] { 2 },
            new[] { 9 },
            new[] { 3, 10, LightStep, SubPad, LightStep + 1, 11, 12, LightStep + 2, 4 },
            new[] { OceanSpot }
        };

        private static readonly string[] RoomNames = { "Aquarium", "Left Wing", "Rock Pool", "Coastal Pool", "Right Wing", "Grand Oceanarium" };
        // Kayıtta kurulu bölüm sayısı. Eski "Rooms:" kayıtlarında iki havuz tek bölümdü (bkz. SavedRooms).
        private const string RoomsMark = "Rooms2:";

        private const int Tanks = 5;
        // Coral Reef artık satın alınıyor; bu işareti taşımayan eski kayıtlarda salonla birlikte gelmişti.
        private const string ReefSoldMark = "ReefSold";
        /// <summary>Bu sayfa ve sonrakiler (dalış ve denizaltı türleri) tankını dolana kadar bekletir.</summary>
        public const int FirstHuntPage = 4;
        // Satılan şeyin numarası: tanklar kendi nokta numarası (0 = Coral Reef), sonra denizaltı aşamaları, en sonda salon.
        // Salonun numarası hiçbir tankla çakışmamalı: eskiden 0'dı ve Coral Reef alınamıyordu.
        private const int HallItem = SubItem + SubmarineYard.Stages;
        private const int SubItem = Spots;
        // Fenerin kademeleri salondan sonraki numaralardır.
        private const int LightItem = HallItem + 1;
        private const float StageGap = 1.15f;
        private const float RiseSeconds = 1.0f;
        private const float TankRiseSeconds = 1.1f;
        private const float PopSeconds = 0.7f;

        private const string SubName = "Submarine";
        private const string SubHint = "Your own submarine and its pier. Dive deeper";

        private static readonly string[] LightNames = { "Lighthouse Lamp", "Lighthouse Lens", "Grand Beacon" };

        private static readonly string[] SpotNames =
        {
            "Coral Reef Tank", "Sea Bass Cove", "Rock Pool", "Night Waters", "Deep Sea Abyss", "Grand Oceanarium", "Open Sea Tank",
            "Tropical Lagoon", "Ray Touch Tank", "Coastal Pool", "Jellyfish Sanctum", "Midnight Waters", "The Trench"
        };

        public readonly struct Offer
        {
            public readonly int item;
            public readonly string title;
            public readonly string hint;
            public readonly int price;
            /// <summary>Tankta: yakalanan ve gereken tür sayısı; diğer satışlarda 0.</summary>
            public readonly int have;
            public readonly int need;

            public Offer(int item, string title, string hint, int price, int have = 0, int need = 0)
            {
                this.item = item;
                this.title = title;
                this.hint = hint;
                this.price = price;
                this.have = have;
                this.need = need;
            }

            public bool Valid => item >= 0;
            /// <summary>Balıkları tamamlanmadığı için henüz alınamaz.</summary>
            public bool Locked => have < need;
            public static Offer None => new Offer(-1, "", "", 0);
        }

        /// <summary>Yapım evresi: bölümün bir meshi; parçaları sırayla gelip yerine oturur.</summary>
        [System.Serializable]
        public struct Stage
        {
            public int room;
            public Transform node;
            public MeshFilter model;
            public int[] ends;
            [Tooltip("Parçaların düştüğü yükseklik ve evrenin süresi (saniye).")]
            public float drop;
            public float seconds;
            [Tooltip("Kameranın salon merkezine göre baktığı yer ve geri çekilmesi.")]
            public Vector3 look;
            public float zoom;
        }

        private sealed class Riser
        {
            public Transform node;
            public Vector3 rest;
            public Vector3 start;
            public float time;
            public float seconds;
        }

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborCamera cameraRig;
        [Header("Salon")]
        [Tooltip("Yapım evreleri, bölüm sırasıyla.")]
        [SerializeField] private Stage[] stages = new Stage[0];
        [Tooltip("Bölümü kurulana kadar duran inşaat ipleri, FirstRopedRoom'dan başlayarak.")]
        [SerializeField] private GameObject[] ropes = new GameObject[0];
        [Header("Ziyaretçiler")]
        [SerializeField] private AquariumVisitors visitors;
        [Header("Hazine")]
        [SerializeField] private TreasureDig dig;
        [SerializeField] private FishOrders orders;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private GameObject ticketPile;
        [Tooltip("Ortadaki çeşmenin akan suyu: yapım bitince açılır.")]
        [SerializeField] private GameObject fountain;
        [SerializeField] private Transform ticketTarget;
        [SerializeField] private Transform[] padTargets = new Transform[Pads];
        [Tooltip("Adadaki vapur halkası: eve dönüp balık tutmak gerekince ok oraya gösterir.")]
        [SerializeField] private Transform homeTarget;
        [Tooltip("Dalış istasyonunun iskele ucundaki halkası: ok oraya gösterir.")]
        [SerializeField] private Transform diveTarget;
        [Tooltip("Salon kurulunca iskelede beliren dalış donanımı.")]
        [SerializeField] private Transform diveGear;
        [Header("Denizaltı")]
        [SerializeField] private SubmarineYard yard;
        [Tooltip("Denizaltı iskelesindeki binme halkası: ok oraya gösterir.")]
        [SerializeField] private Transform subTarget;
        [Header("Deniz feneri")]
        [SerializeField] private LighthouseBeacon beacon;
        [Header("Tanklar ve türler")]
        [Tooltip("Her noktanın tankı; 0. tank ve okyanus aynı zamanda yapım evresidir.")]
        [SerializeField] private Transform[] tanks = new Transform[Spots];
        [Tooltip("Her türün kökü; altındaki her çocuk o türden bir canlıdır.")]
        [SerializeField] private Transform[] fish = new Transform[FishSpecies.Count];
        [Tooltip("Akvaryumun yerdeki merkezi ve yarım genişlik ile derinliği: oyuncu buradayken kamera içeri görünümüne geçer.")]
        [SerializeField] private Vector3 hallCenter;
        [SerializeField] private Vector2 hallHalf = new Vector2(29.8f, 26.4f);

        private bool hall;
        private bool built;
        private bool restoring;
        private bool spotsChecked;
        private int subStage;
        private int lightLevel;
        private bool finaleSeen;
        private readonly bool[] open = new bool[Spots];
        private readonly bool[] shown = new bool[FishSpecies.Count];
        private readonly List<Riser> risers = new List<Riser>();
        private readonly float[] pop = new float[FishSpecies.Count];
        private PieceAssembly assembly;
        private int stageNow;
        private int stageFirst;
        private float stagePause;
        private bool building;
        private float arrivals;
        /// <summary>Kurulan bölüm sayısı (yapım sürerken kurulmakta olanlar da sayılır).</summary>
        private int rooms;
        /// <summary>Sıradaki adım: satış noktasının numarası; yapım sürerken ya da hepsi bitince -1.</summary>
        private int current = -1;
        private float flow;

        /// <summary>Alım, yapım ya da tamamlanma olunca (kayıt için).</summary>
        public event System.Action Changed;

        public bool HallOwned => hall;
        public bool Built => built;
        public int RoomsBuilt => rooms;
        public bool DiveOwned => built;
        /// <summary>Denizaltının bütün parçaları alındı ve yerine oturdu.</summary>
        public bool SubReady => subStage >= SubmarineYard.Stages && yard.Settled;
        /// <summary>Alınacak hiçbir şey kalmadı: bütün bölümler kurulu, tanklar dolu ve fener en üst kademede.</summary>
        public bool Complete => built && !building && current < 0 && rooms >= Rooms && lightLevel >= LighthouseLevels;
        /// <summary>Final kutlaması oynandı (kayıtta durur; bir kez oynar).</summary>
        public bool FinaleSeen => finaleSeen;

        public void MarkFinaleSeen()
        {
            finaleSeen = true;
            Changed?.Invoke();
        }

        /// <summary>Nokta akvaryum adasında mı (salon, fener ve iskele; ana liman dışarıda kalır).</summary>
        public bool Near(Vector3 point) => Mathf.Abs(point.x - hallCenter.x) < hallHalf.x + 12f
            && Mathf.Abs(point.z - hallCenter.z) < hallHalf.y + 8f;

        /// <summary>Fenerin alınmış kademesi (0: sönük).</summary>
        public int LighthouseLevel => lightLevel;
        /// <summary>Gömülü hazine çıkarıldı: salon artık alınabilir.</summary>
        public bool TreasureFound => dig.Found;
        /// <summary>Fenerin ziyaretçi ve gelir çarpanı.</summary>
        public float LighthouseBoost => lightLevel > 0 ? 1f + Config.lighthouseBonus[lightLevel - 1] : 1f;
        /// <summary>Dakikada gelen bilet altını.</summary>
        public float IncomePerMinute { get; private set; }
        /// <summary>Dakikada gelen ziyaretçi sayısı.</summary>
        public float VisitorsPerMinute { get; private set; }

        /// <summary>Türün gösterileceği tank ya da havuz.</summary>
        public static int SpotOf(int slot)
        {
            switch ((SpeciesId)slot)
            {
                case SpeciesId.Shark:
                case SpeciesId.SpermWhale:
                case SpeciesId.Hammerhead:
                case SpeciesId.Sunfish:
                case SpeciesId.Oarfish:
                case SpeciesId.Coelacanth:
                case SpeciesId.Swordfish:
                case SpeciesId.Tuna:
                case SpeciesId.Dolphin: return OceanSpot;
                case SpeciesId.Barracuda:
                case SpeciesId.MahiMahi: return 6;
                case SpeciesId.Lionfish:
                case SpeciesId.Moray: return 7;
                case SpeciesId.Ray: return 8;
                case SpeciesId.SeaTurtle: return 9;
                case SpeciesId.GlowJelly:
                case SpeciesId.MoonJelly: return 10;
                case SpeciesId.Anglerfish:
                case SpeciesId.Viperfish:
                case SpeciesId.VampireSquid:
                case SpeciesId.Barreleye: return 11;
                case SpeciesId.GoblinShark:
                case SpeciesId.FrilledShark:
                case SpeciesId.GulperEel:
                case SpeciesId.Nautilus: return 12;
                case SpeciesId.Squid:
                case SpeciesId.GiantSquid:
                case SpeciesId.Octopus: return 3;
            }

            // İlk üç günlük sayfası kendi tankında; derin dibin canlıları Deep Sea Abyss'te.
            int page = FishSpecies.PageOf(slot);
            return page < 3 ? page : page >= FishSpecies.FirstDeepPage ? 4 : NoSpot;
        }

        private HarborConfig Config => harbor.Config;

        /// <summary>Akvaryum kuruldu ve şu an yapım sürmüyor.</summary>
        public bool IsOpen => built && !building;

        /// <summary>Sahne kurulurken: yapım evreleri ve bölümlerin inşaat ipleri.</summary>
        public void ConfigureStages(Stage[] list, GameObject[] ropeList)
        {
            stages = list;
            ropes = ropeList;
        }

        private void Awake()
        {
            visitors.Paid += PayTicket;
            foreach (Stage stage in stages) stage.node.gameObject.SetActive(false);
            foreach (GameObject rope in ropes) rope.SetActive(false);
            foreach (Transform tank in tanks) tank.gameObject.SetActive(false);
            for (int i = 0; i < fish.Length; i++) fish[i].gameObject.SetActive(false);
            ticketPile.SetActive(false);
            fountain.SetActive(false);
            if (diveGear != null) diveGear.gameObject.SetActive(false);
            dig.Finished += OnTreasure;
            orders.Changed += () => Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Satın alma

        private static int PadOfItem(int item)
        {
            if (item == HallItem) return HallPad;
            if (item >= LightItem) return LighthousePad;
            if (item >= SubItem) return SubPad;
            return item;
        }

        // Fiyatı olmayan tank (0 ya da listede yok) sırası gelince kendiliğinden yükselir.
        private int TankPrice(int spot) => spot < Config.aquariumTankPrices.Length ? Config.aquariumTankPrices[spot] : 0;

        /// <summary>Türün tankı açıksa adı; yakalanınca oraya gideceği söylenebilsin diye.</summary>
        public string OpenTankFor(int slot)
        {
            int spot = SpotOf(slot);
            return spot != NoSpot && open[spot] ? SpotNames[spot] : null;
        }

        /// <summary>Bu noktada şu an satılan şey; yoksa geçersiz.</summary>
        public Offer OfferAt(int pad)
        {
            if (pad == HallPad)
                return hall ? Offer.None : new Offer(HallItem, "Aquarium", "Build the aquarium hall", Config.aquariumHallPrice);
            if (!built || building) return Offer.None;
            if (pad == LighthousePad)
            {
                if (current < LightStep) return Offer.None;
                int percent = Mathf.RoundToInt(Config.lighthouseBonus[lightLevel] * 100f);
                return new Offer(LightItem + lightLevel, LightNames[lightLevel], $"Visitors and income +{percent}%",
                    Config.lighthousePrices[lightLevel]);
            }

            if (pad == SubPad)
            {
                if (current != SubPad) return Offer.None;
                return subStage >= SubmarineYard.Stages ? Offer.None : new Offer(SubItem, SubName, SubHint, Config.submarinePrice);
            }

            if (pad != current || open[pad] || TankPrice(pad) <= 0) return Offer.None;
            Unfound(pad, out int have, out int need);
            return new Offer(pad, SpotNames[pad], have < need ? "Catch its fish first" : "Your catch moves in at once", TankPrice(pad), have, need);
        }

        // ---------------------------------------------------------------- Sıra

        private static bool Blocks(int slot, int spot) => SpotOf(slot) == spot && FishSpecies.PageOf(slot) >= FirstHuntPage;

        // Tank, içinde yaşayacak türlerin hepsi yakalanmadan satılmaz. Dev kalamar derin denizde yaşar, Night Waters ise
        // denizaltıdan önce satılır: şarta girmez.
        private static bool Gates(int slot, int spot) => SpotOf(slot) == spot && slot != (int)SpeciesId.GiantSquid;

        // Noktanın şarta giren ilk yakalanmamış türü (hepsi tamamsa -1) ve yakalanan/gereken sayısı.
        private int Unfound(int spot, out int have, out int need)
        {
            have = 0;
            need = 0;
            int first = -1;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
            {
                if (!Gates(slot, spot)) continue;
                need++;
                if (journal.IsDiscovered(slot)) have++;
                else if (first < 0) first = slot;
            }

            return first;
        }

        // Satış sırasındaki adımın satın alma noktası.
        private static int PadOf(int step) => step >= LightStep ? LighthousePad : step;

        private bool Done(int step)
        {
            if (step >= LightStep) return lightLevel > step - LightStep;
            if (step == SubPad) return subStage >= SubmarineYard.Stages;
            if (!open[step]) return false;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (Blocks(slot, step) && !shown[slot]) return false;
            return true;
        }

        // Kurulan bölümlerdeki ilk bitmemiş adım; hepsi bittiyse -1.
        private int NextStep()
        {
            for (int room = 1; room < rooms; room++)
                foreach (int step in RoomSteps[room])
                    if (!Done(step)) return step;
            // Dev tankın bölümü kendiliğinden kurulmaz: ondan önceki her şey bitince satışa çıkar.
            return rooms == Rooms - 1 ? OceanSpot : -1;
        }

        private void Recount() => current = built && !building ? NextStep() : -1;

        // Açık tanklara günlükte bulunmuş türlerin hepsi birden dökülür; yeni gelen olduysa true.
        private bool Fill(bool animate)
        {
            bool any = false;
            int ocean = -1;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
            {
                int spot = SpotOf(slot);
                if (shown[slot] || spot == NoSpot || !open[spot] || !journal.IsDiscovered(slot)) continue;
                shown[slot] = true;
                Show(slot, animate);
                any = true;
                if (spot == OceanSpot) ocean = slot;
            }

            if (!any || !animate) return any;
            sounds.PlayCoins();
            // Dev tanktaki canlılar uzakta ve yüksektedir: kamera bir an onlara bakar.
            if (ocean >= 0 && Inside()) cameraRig.Peek(FishAt(ocean), 2f, 1.4f);
            return true;
        }

        // Önce tanklar dolar; sonra sıra ilerler: bölüm bittiyse sonraki kurulur, sırası gelen bedava tank yükselir.
        private void Advance()
        {
            if (Fill(true))
            {
                Recount();
                flow = 1.4f;
                Changed?.Invoke();
                return;
            }

            Recount();
            if (current >= 0) OpenCurrent();
            else if (rooms < Rooms) StartBuild(rooms, rooms + 1);
        }

        private void OpenCurrent()
        {
            if (current < 0 || current >= Spots || open[current] || TankPrice(current) > 0) return;
            open[current] = true;
            if (restoring)
            {
                tanks[current].gameObject.SetActive(true);
                return;
            }

            Rise(tanks[current], new Vector3(0f, -4f, 0f), TankRiseSeconds * 1.6f);
            flow = 2f;
            sounds.PlayPurchase();
            if (Inside() && padTargets[current] != null) cameraRig.Peek(padTargets[current].position + Vector3.down * 2.5f, 2.2f, 1.1f);
            Changed?.Invoke();
        }

        public bool TryBuy(int item) => Acquire(item, false);

        /// <summary>Sıradaki satışı bedelsiz verir (ödüllü reklam). Balığı yakalanmamış tank ve akvaryum binası verilmez.</summary>
        public bool TryGrant(int item) => item != HallItem && Acquire(item, true);

        private bool Acquire(int item, bool free)
        {
            Offer offer = OfferAt(PadOfItem(item));
            if (!offer.Valid || offer.item != item || offer.Locked || !free && !harbor.TrySpend(offer.price)) return false;

            if (item == HallItem)
            {
                hall = true;
                // İlk yapım: meydan ve sol kanat birlikte.
                StartBuild(0, 2);
            }
            else if (item >= LightItem)
            {
                lightLevel++;
                beacon.Show(lightLevel, true);
            }
            else if (item == OceanSpot)
            {
                // Arka bölüm ve dev tank şimdi kurulur.
                StartBuild(rooms, Rooms);
            }
            else if (item >= SubItem)
            {
                // Tek ödeme: iskele, gövde, kubbe ve motor ardından sırayla kurulur.
                subStage = SubmarineYard.Stages;
                yard.Show(subStage, true);
            }
            else
            {
                open[item] = true;
                Rise(tanks[item], new Vector3(0f, -4f, 0f), TankRiseSeconds);
            }

            // Tank yerine otursun, balıklar ardından dökülsün.
            Recount();
            flow = 1.4f;
            sounds.PlayPurchase();
            Changed?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- Yapım

        private void StartBuild(int from, int to)
        {
            building = true;
            // Bölümün duvarları ve döşemeleri yürüme alanına girer, ipi kalkar.
            SetRooms(to);
            Recount();
            stageFirst = 0;
            while (stageFirst < stages.Length - 1 && stages[stageFirst].room < from) stageFirst++;
            stageNow = stageFirst - 1;
            stagePause = 0.4f;
            cameraRig.Peek(hallCenter + stages[stageFirst].look, 0.6f, stages[stageFirst].zoom);
        }

        // Kurulmamış bölümler boş zemindir: duvarsız, ipin ardında.
        private void SetRooms(int count)
        {
            rooms = count;
            walkArea.HallRooms = count;
            for (int i = 0; i < ropes.Length; i++) ropes[i].SetActive(count > 0 && FirstRopedRoom + i >= count);
        }

        private void FinishBuild()
        {
            building = false;
            if (!built)
            {
                built = true;
                ticketPile.SetActive(true);
                fountain.SetActive(true);
                // Dalış istasyonu salonla birlikte gelir: ilk tankın balıkları hemen avlanabilsin.
                ShowDiveGear(!restoring);
            }

            // Dev tank son bölümün yapısıyla birlikte dolar.
            if (rooms >= Rooms) open[OceanSpot] = true;
            Recount();
            flow = 2f;
            if (!restoring) Changed?.Invoke();
        }

        private void Rise(Transform node, Vector3 start, float seconds)
        {
            node.gameObject.SetActive(true);
            risers.Add(new Riser { node = node, rest = node.localPosition, start = start, time = 0f, seconds = seconds });
            node.localPosition += start;
            if (!restoring) effects.Sparkle(node.position + Vector3.up, 14);
        }

        // Dalış donanımı iskelede belirir: yeni alındıysa küçükten büyüyerek.
        private void ShowDiveGear(bool animate)
        {
            if (diveGear == null) return;
            diveGear.gameObject.SetActive(true);
            if (!animate) return;
            Rise(diveGear, new Vector3(0f, -2.5f, 0f), 0.9f);
            effects.Sparkle(diveGear.position + Vector3.up * 0.8f, 18);
            cameraRig.Peek(diveGear.position, 2.2f, 1.2f);
        }

        private Vector3 FishAt(int slot) => fish[slot].childCount > 0 ? fish[slot].GetChild(0).position : fish[slot].position;

        // Tür tankta görünür; yeni geldiyse büyüyerek belirir.
        private void Show(int slot, bool animate)
        {
            fish[slot].gameObject.SetActive(true);
            pop[slot] = animate ? 0.0001f : 0f;
            Scale(slot, animate ? 0f : 1f);
            if (!animate) return;
            foreach (Transform one in fish[slot]) effects.Sparkle(one.position, 16);
        }

        private void Scale(int slot, float scale)
        {
            foreach (Transform one in fish[slot]) one.localScale = Vector3.one * scale;
        }

        // ---------------------------------------------------------------- Kayıt

        public void WriteTo(SaveData data)
        {
            orders.WriteTo(data);
            data.aquarium.Clear();
            if (dig.Found) data.aquarium.Add("Treasure");
            if (!hall) return;
            data.aquarium.Add("Hall");
            data.aquarium.Add(ReefSoldMark);
            data.aquarium.Add(RoomsMark + rooms);
            for (int spot = 0; spot < Spots; spot++)
                if (open[spot] && spot != OceanSpot) data.aquarium.Add("Tank" + spot);
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (shown[slot]) data.aquarium.Add("Fish:" + (SpeciesId)slot);
            for (int stage = 1; stage <= subStage; stage++) data.aquarium.Add("Sub" + stage);
            for (int level = 1; level <= lightLevel; level++) data.aquarium.Add("Light" + level);
            if (finaleSeen) data.aquarium.Add("Finale");
        }

#if UNITY_EDITOR
        /// <summary>Yalnızca editörde, deneme için: salon yeni kurulmuş gibi gelir (hiçbir tank açık değil; dalış istasyonu hazır).</summary>
        public void TestOwnHall()
        {
            if (hall) return;
            var data = new SaveData();
            data.aquarium.Add("Hall");
            data.aquarium.Add(ReefSoldMark);
            data.aquarium.Add(RoomsMark + 2);
            Restore(data);
        }

        /// <summary>Yalnızca editörde, deneme için: sağ kanatta sıra Midnight Waters'ta, denizaltı hazır gelir.</summary>
        public void TestOwnSub()
        {
            if (hall) return;
            var data = new SaveData();
            data.aquarium.Add("Hall");
            data.aquarium.Add(RoomsMark + 5);
            for (int stage = 1; stage <= SubmarineYard.Stages; stage++) data.aquarium.Add("Sub" + stage);
            // Satış sırasında denizaltıdan önce fenerin ilk kademesi gelir.
            data.aquarium.Add("Light1");
            TestFill(data, 0, 1, 6, 7, 8, 2, 9, 3, 10);
            Restore(data);
        }

        /// <summary>Satış sırasındaki adım sayısı (dev tank dahil; deneme menüsü son satışı bununla bulur).</summary>
        public static int SaleSteps
        {
            get
            {
                int count = 0;
                foreach (int[] room in RoomSteps) count += room.Length;
                return count;
            }
        }

        /// <summary>
        /// Yalnızca editörde, deneme için: satış sırasında <paramref name="index"/>. adıma kadar her şey alınmış ve dolu
        /// gelir, o adımın balıkları yakalanmıştır. Adım kendi bölümünün ilkiyse bölüm henüz kurulmamıştır: açılışta
        /// yapımı izlenir. Adımın satın alma noktasını ve fiyatını döndürür.
        /// </summary>
        public (Vector3 pad, int price) TestStartFrom(int index)
        {
            var order = new System.Collections.Generic.List<int>();
            var roomOf = new System.Collections.Generic.List<int>();
            for (int room = 1; room < RoomSteps.Length; room++)
                foreach (int step in RoomSteps[room])
                {
                    order.Add(step);
                    roomOf.Add(room);
                }

            int target = order[index], last = roomOf[index];
            int built = target == OceanSpot || last >= FirstRopedRoom && RoomSteps[last][0] == target ? last : Mathf.Max(2, last + 1);
            journal.TestDiscover(slot => order.IndexOf(SpotOf(slot)) >= 0 && order.IndexOf(SpotOf(slot)) <= index);

            var data = new SaveData();
            data.aquarium.Add("Hall");
            data.aquarium.Add(ReefSoldMark);
            data.aquarium.Add(RoomsMark + built);
            for (int i = 0; i < index; i++)
            {
                if (order[i] >= LightStep)
                    data.aquarium.Add("Light" + (order[i] - LightStep + 1));
                else if (order[i] == SubPad)
                    for (int stage = 1; stage <= SubmarineYard.Stages; stage++) data.aquarium.Add("Sub" + stage);
                else
                {
                    data.aquarium.Add("Tank" + order[i]);
                    TestFill(data, order[i]);
                }
            }

            Restore(data);
            int price = target >= LightStep ? Config.lighthousePrices[target - LightStep]
                : target == SubPad ? Config.submarinePrice : TankPrice(target);
            return (padTargets[PadOf(target)].position + Vector3.down * 4.2f, price);
        }

        private static void TestFill(SaveData data, params int[] spots)
        {
            foreach (int spot in spots)
            {
                if (spot > 0) data.aquarium.Add("Tank" + spot);
                for (int slot = 1; slot < FishSpecies.Count; slot++)
                    if (SpotOf(slot) == spot && !FishSpecies.FoundByEvent(slot)) data.aquarium.Add("Fish:" + (SpeciesId)slot);
            }
        }
#endif

        public void Restore(SaveData data)
        {
            orders.Restore(data);
            if (data.aquarium.Contains("Treasure")) dig.Restore();
            if (!data.aquarium.Contains("Hall")) return;
            if (!dig.Found) dig.Restore();
            restoring = true;
            hall = true;

            bool reefCameWithHall = !data.aquarium.Contains(ReefSoldMark);
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (data.aquarium.Contains("Fish:" + (SpeciesId)slot) || reefCameWithHall && slot == (int)SpeciesId.Sardine)
                {
                    shown[slot] = true;
                    Show(slot, false);
                }

            // Eskiden parça parça alınırdı: bir parçası bile alınmış kayıtta denizaltı tamamlanmış sayılır.
            if (data.aquarium.Contains("Sub1"))
            {
                subStage = SubmarineYard.Stages;
                yard.Show(subStage, false);
            }

            SetRooms(SavedRooms(data));
            foreach (Stage stage in stages)
                if (stage.room < rooms) stage.node.gameObject.SetActive(true);
            for (int spot = 0; spot < Spots; spot++)
            {
                bool owned = data.aquarium.Contains("Tank" + spot);
                for (int slot = 0; slot < FishSpecies.Count && !owned; slot++)
                    owned = shown[slot] && SpotOf(slot) == spot;
                if (!owned) continue;
                open[spot] = true;
                tanks[spot].gameObject.SetActive(true);
            }

            while (lightLevel < LighthouseLevels && data.aquarium.Contains("Light" + (lightLevel + 1))) lightLevel++;
            beacon.Show(lightLevel, false);
            finaleSeen = data.aquarium.Contains("Finale");

            FinishBuild();
            OpenCurrent();
            Fill(false);
            Recount();
            restoring = false;
        }

        // Bölüm sayısı kayıtta yoksa (yapının tek seferde kurulduğu eski kayıt) sahip olunanlardan çıkarılır.
        private int SavedRooms(SaveData data)
        {
            foreach (string entry in data.aquarium)
            {
                if (entry.StartsWith(RoomsMark) && int.TryParse(entry.Substring(RoomsMark.Length), out int count))
                    return Mathf.Clamp(count, 2, Rooms);
                // Eski numaralamada 2'den sonraki her bölüm bir ileri kayar (havuzlar ikiye ayrıldı).
                if (entry.StartsWith("Rooms:") && int.TryParse(entry.Substring(6), out int old))
                    return Mathf.Clamp(old >= 3 ? old + 1 : old, 2, Rooms);
            }

            int last = 1;
            for (int room = 2; room < Rooms; room++)
                foreach (int step in RoomSteps[room])
                {
                    bool used = step == SubPad ? subStage > 0 : step < Spots && data.aquarium.Contains("Tank" + step);
                    for (int slot = 0; slot < FishSpecies.Count && !used; slot++)
                        used = shown[slot] && SpotOf(slot) == step;
                    if (used) last = room;
                }

            return last + 1;
        }

        // ---------------------------------------------------------------- Her kare

        private void Update() => Step(Time.deltaTime);

        private void Step(float deltaTime)
        {
            if (building) Construct(deltaTime);
            Animate(deltaTime);

            if (!built)
            {
                if (building) cameraRig.SetInHall(true);
                return;
            }

            // Su altındayken beklenir: tanklar oyuncu yüzeye çıkınca dolar, yapım onun gözü önünde olur.
            if (!building && DiveFish.Diver == null)
            {
                flow -= deltaTime;
                if (flow <= 0f)
                {
                    flow = 0.5f;
                    Advance();
                }
            }

            // İlk tank açılmadan gezilecek bir şey yoktur: ziyaretçi gelmez, gelir de olmaz.
            bool anyTank = false;
            for (int spot = 0; spot < Spots; spot++)
                if (open[spot]) anyTank = true;
            if (anyTank) Visit(deltaTime);
            else
            {
                IncomePerMinute = 0f;
                VisitorsPerMinute = 0f;
                // İlk tank açılınca ilk ziyaretçi birkaç saniye sonra gelsin.
                arrivals = 0.7f;
            }

            cameraRig.SetInHall(building || Inside());
        }

        private void Visit(float deltaTime)
        {
            IncomePerMinute = Config.aquariumBaseIncome;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (shown[slot]) IncomePerMinute += Config.aquariumFishPrices[slot] * Config.aquariumFishIncome;

            // Ziyaretçiler az sayıda gelir; her yükseltme sıklığı artırır. Biletin tutarı, dakikada kazanılan parayı korur.
            int shownFish = 0;
            for (int slot = 0; slot < FishSpecies.Count; slot++) if (shown[slot]) shownFish++;
            int boughtTanks = 0;
            for (int t = 0; t < Tanks; t++) if (open[t]) boughtTanks++;
            VisitorsPerMinute = Mathf.Max(0.2f, Config.aquariumBaseVisitors + Config.aquariumFishVisitors * shownFish + Config.aquariumTankVisitors * boughtTanks);
            // Fener ziyaretçiyi ve geliri birlikte artırır: bilet tutarı aynı kalır, daha çok kişi gelir.
            IncomePerMinute *= LighthouseBoost;
            VisitorsPerMinute *= LighthouseBoost;
            int ticket = Mathf.Max(1, Mathf.RoundToInt(IncomePerMinute / VisitorsPerMinute));
            arrivals += VisitorsPerMinute / 60f * deltaTime;
            if (arrivals >= 1f)
            {
                arrivals -= 1f;
                if (!visitors.Send(ticket, open)) PayTicket(ticket);
            }
        }

        private bool Inside()
        {
            Vector3 at = player.transform.position - hallCenter;
            return Mathf.Abs(at.x) < hallHalf.x && Mathf.Abs(at.z) < hallHalf.y;
        }

        // Evreler sırayla kurulur: her evrede parçalar teker teker yukarıdan düşüp yerine oturur.
        private void Construct(float deltaTime)
        {
            // Kamera yapılan evreye bakar.
            Stage view = stages[Mathf.Clamp(stageNow, stageFirst, stages.Length - 1)];
            cameraRig.Peek(hallCenter + view.look, 0.6f, view.zoom);
            if (assembly == null)
            {
                stagePause -= deltaTime;
                if (stagePause > 0f) return;
                stageNow++;
                if (stageNow >= stages.Length || stages[stageNow].room >= rooms)
                {
                    sounds.PlayGoal();
                    FinishBuild();
                    return;
                }

                Stage stage = stages[stageNow];
                stage.node.gameObject.SetActive(true);
                assembly = new PieceAssembly(stage.model, stage.ends, stage.drop, stage.seconds);
            }

            if (!assembly.Tick(deltaTime, Landed)) return;
            assembly = null;
            stagePause = 0f;
        }

        // Bir parça yerine oturdu: gemideki gibi tok bir "tak"; evre ilerledikçe tizleşir, büyük parçalar daha kalın çıkar.
        // Ziyaretçi bileti ödedi: altın kapının yanındaki yığına düşer (yığın dolduysa üstü boşa gider).
        private void PayTicket(int gold)
        {
            int room = Mathf.Max(0, Mathf.RoundToInt(IncomePerMinute * Config.aquariumPileMinutes) - harbor.MoneyOf(FishKind.Tickets));
            harbor.LeavePayment(FishKind.Tickets, Mathf.Min(gold, room));
        }

        private void Landed(Vector3 at, int index, float size)
        {
            float progress = assembly == null ? 1f : index / (float)Mathf.Max(1, assembly.Count - 1);
            float weight = size > 4f ? 0.6f : size > 2f ? 0.78f : 1f;
            sounds.PlayKnock(at, Mathf.Lerp(0.85f, 1.3f, progress) * weight);
        }

        private void Animate(float deltaTime)
        {
            for (int i = risers.Count - 1; i >= 0; i--)
            {
                Riser riser = risers[i];
                riser.time += deltaTime;
                float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(riser.time / riser.seconds));
                riser.node.localPosition = riser.rest + riser.start * (1f - eased);
                if (riser.time >= riser.seconds) risers.RemoveAt(i);
            }

            for (int slot = 0; slot < pop.Length; slot++)
            {
                if (pop[slot] <= 0f) continue;
                pop[slot] += deltaTime / PopSeconds;
                float u = Mathf.Clamp01(pop[slot]);
                float scale = Mathf.Sin(u * Mathf.PI * 0.5f) + Mathf.Sin(u * Mathf.PI) * 0.25f;
                Scale(slot, scale);
                if (pop[slot] >= 1f) pop[slot] = 0f;
            }
        }

        private void OnTreasure()
        {
            harbor.AddBonus(Config.aquariumTreasureGold);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Yol gösterme

        // Sıradaki tankın beklediği, henüz bulunmamış ilk tür; yoksa -1.
        private int Missing()
        {
            if (current < 0 || current >= Spots || !open[current]) return -1;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (Blocks(slot, current) && !shown[slot] && !journal.IsDiscovered(slot)) return slot;
            return -1;
        }

        /// <summary>Ufuk adasındayken ekrandaki görev satırı, altındaki ipucu ve okun gösterdiği yer.</summary>
        public void Describe(out string key, out string goal, out string hint, out Transform target)
        {
            int gold = harbor.Gold;
            hint = null;
            target = null;

            if (!dig.Found && !hall)
            {
                key = dig.Digging ? "aq-treasure-dig" : "aq-treasure";
                goal = "Next: Find the buried treasure";
                target = dig.Target;
                hint = dig.Hint;
                return;
            }

            Offer hallOffer = OfferAt(HallPad);
            if (hallOffer.Valid)
            {
                key = "aq-hall";
                goal = $"Next: Aquarium  ({GoldText.Short(Mathf.Min(gold, hallOffer.price))}/{GoldText.Short(hallOffer.price)} Gold)";
                target = padTargets[HallPad];
                hint = gold >= hallOffer.price
                    ? "You have enough gold! Stand on the glowing pad to build the aquarium"
                    : "Not enough gold yet. Earn a little more, then build the aquarium";
                return;
            }

            if (!built || building)
            {
                key = "aq-building" + rooms;
                goal = $"Building the {RoomNames[rooms <= 2 ? 0 : rooms - 1]}...";
                hint = "Watch it take shape";
                return;
            }

            int pile = harbor.MoneyOf(FishKind.Tickets);
            Offer offer = current >= 0 ? OfferAt(PadOf(current)) : Offer.None;
            if (orders.Ready && !(offer.Valid && !offer.Locked && gold >= offer.price))
            {
                key = "aq-order-ready";
                goal = "Next: Claim your reward at the Dive Missions board";
                target = orders.Target;
                return;
            }

            if (offer.Valid && !offer.Locked)
            {
                key = "aq-" + offer.item;
                goal = $"Next: {offer.title}  ({GoldText.Short(Mathf.Min(gold, offer.price))}/{GoldText.Short(offer.price)} Gold)";
                if (gold >= offer.price)
                {
                    target = padTargets[PadOf(current)];
                    hint = current >= LightStep ? "You have enough gold! Stand on the glowing pad by the lighthouse"
                        : "You have enough gold! Stand on the glowing pad to buy it";
                }
                else
                {
                    // Para beklerken yapılacak iş: önce dalış türlerini tamamlamak, sonra panodaki görev.
                    bool hunting = !orders.Unlocked;
                    if (orders.Active) goal += $"  -  Mission: {orders.Remaining} fish to catch";
                    else if (hunting) goal += $"  -  Dive fish {orders.Found}/{orders.Required}";
                    target = pile > 0 ? ticketTarget : orders.Active ? orders.NeedsSubmarine ? subTarget : diveTarget
                        : hunting ? diveTarget : null;
                    hint = pile > 0 ? "Visitors left tickets! Walk over the gold by the gate to collect"
                        : IncomePerMinute <= 0f ? "No visitors until your first tank is open. Dive and find new species to earn the gold"
                        : "Visitors are on their way. Their tickets pile up by the gate";
                }

                return;
            }

            // Sıradaki tank av bekliyor: satılmadan önce balıkları yakalanır. (Alınmış ama dolmamış tank yalnız eski kayıtta olur.)
            int slot = offer.Valid ? Unfound(current, out _, out _) : Missing();
            if (slot >= 0)
            {
                int page = FishSpecies.PageOf(slot);
                bool deep = page >= FishSpecies.FirstDeepPage;
                string trip = deep ? "take the submarine down" : "dive off the pier";
                string name = FishSpecies.NameOf(slot);
                key = "aq-find" + slot;
                goal = pile > 0 ? $"Collect the tickets, then {trip} to catch: {name}"
                    : $"Next: {char.ToUpper(trip[0]) + trip.Substring(1)} and catch: {name}";
                string where = page < FirstHuntPage ? "Spear it in the dive waters, or catch it at home" : FishSpecies.PlaceOfPage(page);
                hint = offer.Valid ? $"{where}. Needed to buy the {offer.title} ({offer.have}/{offer.need})"
                    : $"{where}. It goes into the {SpotNames[current]}";
                target = pile > 0 ? ticketTarget : deep ? subTarget : diveTarget;
                return;
            }

            if (orders.Remaining > 0)
            {
                key = "aq-order";
                goal = $"Mission: {(orders.NeedsSubmarine ? "take the submarine down" : "dive off the pier")} and catch {orders.Progress}";
                target = pile > 0 ? ticketTarget : orders.NeedsSubmarine ? subTarget : diveTarget;
                return;
            }

            key = current < 0 && rooms >= Rooms ? "aq-complete" : "aq-open";
            goal = current < 0 && rooms >= Rooms
                ? $"The aquarium is complete!  (about {GoldText.Short(Mathf.RoundToInt(IncomePerMinute))} Gold per minute)"
                : $"The aquarium is open  (about {GoldText.Short(Mathf.RoundToInt(IncomePerMinute))} Gold per minute)";
            hint = pile > 0 ? "Collect the tickets by the gate" : null;
            target = pile > 0 ? ticketTarget : null;
        }
    }
}
