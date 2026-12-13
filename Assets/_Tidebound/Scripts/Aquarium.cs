using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki akvaryum. Yapı bir kez satın alınır ve parça parça yükselir; sonra her tür ayrı satın alınır.
    /// İlk tanklar (0 salonla, 1-4 parayla) satın alınır; diğerleri türlerinden biri günlükte bulununca kendiliğinden
    /// yükselir. Sergilenen her tür ziyaretçi geliri getirir; gelir kapının yanında birikir ve oyuncu yürüyerek toplar.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class Aquarium : MonoBehaviour
    {
        /// <summary>Tanklar ve havuzlar; her birinin kendi satın alma noktası vardır.</summary>
        public const int Spots = 13;
        /// <summary>Ortadaki dev okyanus tankı: yapıyla birlikte gelir.</summary>
        public const int OceanSpot = 5;
        /// <summary>Akvaryumda sergilenecek yeri olmayan tür.</summary>
        public const int NoSpot = -1;
        /// <summary>Salonun satın alma noktasının numarası (tank noktalarından sonra).</summary>
        public const int HallPad = Spots;
        /// <summary>Ufuk adasının iskelesindeki dalış istasyonunun satın alma noktası.</summary>
        public const int DivePad = Spots + 1;
        /// <summary>Denizaltı alanı: iskele ve denizaltının aşamaları sırayla aynı noktadan alınır.</summary>
        public const int SubPad = Spots + 2;
        public const int Pads = Spots + 3;

        private const int Tanks = 5;
        private const int HallItem = 0;
        private const int FishItems = 5;
        private const int DiveItem = FishItems + FishSpecies.Count;
        private const int SubItem = DiveItem + 1;
        private const float StageGap = 1.15f;
        private const float RiseSeconds = 1.0f;
        private const float TankRiseSeconds = 1.1f;
        private const float PopSeconds = 0.7f;

        private static readonly string[] SubNames = { "Submarine Dock", "Submarine Hull", "Glass Dome", "Engine & Lights" };
        private static readonly string[] SubHints =
        {
            "A pier for your own submarine", "Build the submarine, part by part", "A round window into the deep",
            "Finish the submarine and dive deeper"
        };

        private static readonly string[] SpotNames =
        {
            "Coral Reef Tank", "Sea Bass Cove", "Rock Pool", "Rocky Shore", "Deep Sea Abyss", "Grand Oceanarium", "Open Sea Tank",
            "Tropical Lagoon", "Ray Touch Tank", "Coastal Pool", "Jellyfish Sanctum", "Midnight Waters", "The Trench"
        };

        public readonly struct Offer
        {
            public readonly int item;
            public readonly string title;
            public readonly string hint;
            public readonly int price;

            public Offer(int item, string title, string hint, int price)
            {
                this.item = item;
                this.title = title;
                this.hint = hint;
                this.price = price;
            }

            public bool Valid => item >= 0;
            public static Offer None => new Offer(-1, "", "", 0);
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
        [Tooltip("Yapım evreleri sırasıyla: döşeme ve duvarlar, eşyalar, okyanus tankı, ilk tank.")]
        [SerializeField] private Transform[] stages = new Transform[0];
        [Tooltip("Her evrenin tek meshi; parçaları sırayla gelip yerine oturur.")]
        [SerializeField] private MeshFilter[] stageModels = new MeshFilter[0];
        [SerializeField] private int[] shellEnds = new int[0];
        [SerializeField] private int[] furnishEnds = new int[0];
        [SerializeField] private int[] oceanEnds = new int[0];
        [SerializeField] private int[] tankEnds = new int[0];
        [Tooltip("Parçaların düştüğü yükseklik ve her evrenin süresi (saniye).")]
        [SerializeField] private float[] stageDrops = new float[0];
        [SerializeField] private float[] stageSeconds = new float[0];
        [Header("Ziyaretçiler")]
        [SerializeField] private AquariumVisitors visitors;
        [Header("Hazine")]
        [SerializeField] private TreasureDig dig;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private GameObject ticketPile;
        [Tooltip("Ortadaki çeşmenin akan suyu: yapım bitince açılır.")]
        [SerializeField] private GameObject fountain;
        [SerializeField] private Transform ticketTarget;
        [SerializeField] private Transform[] padTargets = new Transform[Pads];
        [Tooltip("Dalış istasyonunun iskele ucundaki halkası: ok oraya gösterir.")]
        [SerializeField] private Transform diveTarget;
        [Tooltip("Dalış istasyonu alınınca iskelede beliren donanım.")]
        [SerializeField] private Transform diveGear;
        [Header("Denizaltı")]
        [SerializeField] private SubmarineYard yard;
        [Tooltip("Denizaltı iskelesindeki binme halkası: ok oraya gösterir.")]
        [SerializeField] private Transform subTarget;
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
        private bool diveOwned;
        private int subStage;
        private readonly bool[] tankOwned = new bool[Tanks];
        private readonly bool[] open = new bool[Spots];
        private readonly bool[] shown = new bool[FishSpecies.Count];
        private readonly List<Riser> risers = new List<Riser>();
        private readonly float[] pop = new float[FishSpecies.Count];
        private PieceAssembly assembly;
        private int stageNow;
        private float stagePause;
        private bool building;
        private float arrivals;
        private float spotTimer;

        /// <summary>Alım, yapım ya da tamamlanma olunca (kayıt için).</summary>
        public event System.Action Changed;

        public bool HallOwned => hall;
        public bool Built => built;
        public bool DiveOwned => diveOwned;
        /// <summary>Denizaltının bütün parçaları alındı ve yerine oturdu.</summary>
        public bool SubReady => subStage >= SubmarineYard.Stages && yard.Settled;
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

        private void Awake()
        {
            visitors.Paid += PayTicket;
            foreach (Transform stage in stages) stage.gameObject.SetActive(false);
            foreach (Transform tank in tanks) tank.gameObject.SetActive(false);
            for (int i = 0; i < fish.Length; i++) fish[i].gameObject.SetActive(false);
            ticketPile.SetActive(false);
            fountain.SetActive(false);
            if (diveGear != null) diveGear.gameObject.SetActive(false);
            dig.Finished += OnTreasure;
        }

        // ---------------------------------------------------------------- Satın alma

        private static int PadOfItem(int item)
        {
            if (item == HallItem) return HallPad;
            if (item == DiveItem) return DivePad;
            if (item >= SubItem) return SubPad;
            if (item < FishItems) return item;
            return SpotOf(item - FishItems);
        }

        /// <summary>Bu noktada şu an satılan şey; yoksa geçersiz.</summary>
        public Offer OfferAt(int pad)
        {
            if (pad == HallPad)
                return hall ? Offer.None : new Offer(HallItem, "Aquarium", "Build the aquarium hall", Config.aquariumHallPrice);
            if (!built) return Offer.None;
            if (pad == DivePad)
                return diveOwned ? Offer.None : new Offer(DiveItem, "Dive Station", "Dive gear and a harpoon to find new species", Config.diveStationPrice);
            if (pad == SubPad)
            {
                if (!diveOwned || subStage >= SubmarineYard.Stages) return Offer.None;
                int cost = subStage == 0 ? Config.submarineDockPrice
                    : subStage == 1 ? Config.submarineHullPrice
                    : subStage == 2 ? Config.submarineDomePrice
                    : Config.submarineEnginePrice;
                return new Offer(SubItem + subStage, SubNames[subStage], SubHints[subStage], cost);
            }

            if (pad > 0 && pad < Tanks && !tankOwned[pad])
                return new Offer(pad, SpotNames[pad], "A new tank for new species", Config.aquariumTankPrices[pad]);
            if (!open[pad]) return Offer.None;

            for (int slot = 0; slot < FishSpecies.Count; slot++)
            {
                if (SpotOf(slot) != pad || shown[slot] || !journal.IsDiscovered(slot)) continue;
                int price = Config.aquariumFishPrices[slot];
                return new Offer(FishItems + slot, FishSpecies.NameOf(slot),
                    $"Visitors pay about {GoldText.Short(Mathf.RoundToInt(price * Config.aquariumFishIncome))} Gold more per minute",
                    price);
            }

            return Offer.None;
        }

        public bool TryBuy(int item)
        {
            Offer offer = OfferAt(PadOfItem(item));
            if (!offer.Valid || offer.item != item || !harbor.TrySpend(offer.price)) return false;

            if (item == HallItem)
            {
                hall = true;
                StartBuild();
            }
            else if (item == DiveItem)
            {
                diveOwned = true;
                ShowDiveGear(true);
            }
            else if (item >= SubItem)
            {
                subStage = item - SubItem + 1;
                yard.Show(subStage, true);
            }
            else if (item < FishItems)
            {
                tankOwned[item] = true;
                open[item] = true;
                Rise(tanks[item], new Vector3(0f, -4f, 0f), TankRiseSeconds);
            }
            else
            {
                int slot = item - FishItems;
                shown[slot] = true;
                Show(slot, true);
                // Dev tanktaki canlılar uzakta ve yüksektedir: kamera bir an onlara bakar.
                if (SpotOf(slot) == OceanSpot) cameraRig.Peek(FishAt(slot), 2f, 1.4f);
            }

            sounds.PlayPurchase();
            Changed?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- Yapım

        private void StartBuild()
        {
            building = true;
            OpenHallWalking();
            stageNow = -1;
            stagePause = 0.4f;
            cameraRig.Peek(hallCenter + Vector3.up, 0.6f, 1.5f);
        }

        // Yapı alınınca duvarlar, tanklar ve döşemeler yürüme alanına girer; önce ada boş ve serbesttir.
        private void OpenHallWalking() => walkArea.HallOpen = true;

        private void FinishBuild()
        {
            building = false;
            built = true;
            tankOwned[0] = true;
            open[0] = true;
            open[OceanSpot] = true;
            if (!restoring) arrivals = 0.7f;
            ticketPile.SetActive(true);
            fountain.SetActive(true);
            shown[0] = true;
            Show(0, !restoring);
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

        // Tür tankta görünür; yeni alındıysa büyüyerek belirir.
        private void Show(int slot, bool animate)
        {
            fish[slot].gameObject.SetActive(true);
            pop[slot] = animate ? 0.0001f : 0f;
            Scale(slot, animate ? 0f : 1f);
            if (!animate) return;
            foreach (Transform one in fish[slot]) effects.Sparkle(one.position, 16);
            sounds.PlayCoins();
        }

        private void Scale(int slot, float scale)
        {
            foreach (Transform one in fish[slot]) one.localScale = Vector3.one * scale;
        }

        // ---------------------------------------------------------------- Kayıt

        public void WriteTo(SaveData data)
        {
            data.aquarium.Clear();
            if (dig.Found) data.aquarium.Add("Treasure");
            if (!hall) return;
            data.aquarium.Add("Hall");
            for (int t = 1; t < Tanks; t++)
                if (tankOwned[t]) data.aquarium.Add("Tank" + t);
            for (int slot = 1; slot < FishSpecies.Count; slot++)
                if (shown[slot]) data.aquarium.Add("Fish:" + (SpeciesId)slot);
            if (diveOwned) data.aquarium.Add("Dive");
            for (int stage = 1; stage <= subStage; stage++) data.aquarium.Add("Sub" + stage);
        }

#if UNITY_EDITOR
        /// <summary>Yalnızca editörde, deneme için: salon ve dalış istasyonu hazır gelir (kayıtlı oyun gibi yüklenir).</summary>
        public void TestOwnDive()
        {
            if (hall) return;
            var data = new SaveData();
            data.aquarium.Add("Hall");
            data.aquarium.Add("Dive");
            Restore(data);
        }

        /// <summary>Yalnızca editörde, deneme için: dalış istasyonuyla birlikte denizaltı da hazır gelir.</summary>
        public void TestOwnSub()
        {
            if (hall) return;
            var data = new SaveData();
            data.aquarium.Add("Hall");
            data.aquarium.Add("Dive");
            for (int stage = 1; stage <= SubmarineYard.Stages; stage++) data.aquarium.Add("Sub" + stage);
            Restore(data);
        }
#endif

        public void Restore(SaveData data)
        {
            if (data.aquarium.Contains("Treasure")) dig.Restore();
            if (!data.aquarium.Contains("Hall")) return;
            if (!dig.Found) dig.Restore();
            restoring = true;
            hall = true;
            OpenHallWalking();
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i].gameObject.SetActive(true);
            }

            for (int t = 1; t < Tanks; t++)
            {
                if (!data.aquarium.Contains("Tank" + t)) continue;
                tankOwned[t] = true;
                open[t] = true;
                tanks[t].gameObject.SetActive(true);
            }

            for (int slot = 1; slot < FishSpecies.Count; slot++)
                if (data.aquarium.Contains("Fish:" + (SpeciesId)slot))
                {
                    shown[slot] = true;
                    Show(slot, false);
                }

            if (data.aquarium.Contains("Dive"))
            {
                diveOwned = true;
                ShowDiveGear(false);
            }

            while (subStage < SubmarineYard.Stages && data.aquarium.Contains("Sub" + (subStage + 1)))
                yard.Show(++subStage, false);

            FinishBuild();
            restoring = false;
        }

        // ---------------------------------------------------------------- Her kare

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (building) Construct(deltaTime);
            Animate(deltaTime);

            if (!built)
            {
                if (building) cameraRig.SetInHall(true);
                return;
            }

            IncomePerMinute = Config.aquariumBaseIncome;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (shown[slot]) IncomePerMinute += Config.aquariumFishPrices[slot] * Config.aquariumFishIncome;

            // Ziyaretçiler az sayıda gelir; her yükseltme sıklığı artırır. Biletin tutarı, dakikada kazanılan parayı korur.
            int shownFish = 0;
            for (int slot = 0; slot < FishSpecies.Count; slot++) if (shown[slot]) shownFish++;
            int boughtTanks = 0;
            for (int t = 1; t < Tanks; t++) if (tankOwned[t]) boughtTanks++;
            VisitorsPerMinute = Mathf.Max(0.2f, Config.aquariumBaseVisitors + Config.aquariumFishVisitors * shownFish + Config.aquariumTankVisitors * boughtTanks);
            int ticket = Mathf.Max(1, Mathf.RoundToInt(IncomePerMinute / VisitorsPerMinute));
            arrivals += VisitorsPerMinute / 60f * deltaTime;
            if (arrivals >= 1f)
            {
                arrivals -= 1f;
                if (!visitors.Send(ticket, open)) PayTicket(ticket);
            }

            cameraRig.SetInHall(Inside());
            spotTimer -= deltaTime;
            if (spotTimer <= 0f)
            {
                spotTimer = 0.5f;
                CheckSpots();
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
            // Kamera yapılan evreye bakar: önce bütün yapı, sonra meydan, okyanus tankı ve ilk tank.
            Vector3[] looks = { new Vector3(0f, 2f, -3f), new Vector3(0f, 2f, -10f), new Vector3(0f, 7f, 12f), new Vector3(-20f, 3f, -4f) };
            float[] back = { 2.3f, 1.7f, 1.5f, 1.2f };
            int look = Mathf.Clamp(stageNow, 0, 3);
            cameraRig.Peek(hallCenter + looks[look], 0.6f, back[look]);
            if (assembly == null)
            {
                stagePause -= deltaTime;
                if (stagePause > 0f) return;
                stageNow++;
                if (stageNow >= stages.Length)
                {
                    sounds.PlayGoal();
                    FinishBuild();
                    return;
                }

                stages[stageNow].gameObject.SetActive(true);
                int[] ends = stageNow == 0 ? shellEnds : stageNow == 1 ? furnishEnds : stageNow == 2 ? oceanEnds : tankEnds;
                assembly = new PieceAssembly(stageModels[stageNow], ends, stageDrops[stageNow], stageSeconds[stageNow]);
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

        // ---------------------------------------------------------------- Kendiliğinden gelen tanklar

        private bool Found(int spot)
        {
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (SpotOf(slot) == spot && (shown[slot] || journal.IsDiscovered(slot))) return true;
            return false;
        }

        // Parayla alınmayan tanklar, türlerinden biri günlükte bulununca yükselir.
        private void CheckSpots()
        {
            // Kayıt yüklenirken tanklar animasyonsuz gelir.
            if (!spotsChecked && Time.timeSinceLevelLoad < 1.5f) return;
            bool animate = spotsChecked;
            spotsChecked = true;
            bool inside = Inside();
            for (int spot = Tanks; spot < Spots; spot++)
            {
                if (open[spot] || !Found(spot)) continue;
                open[spot] = true;
                if (!animate)
                {
                    tanks[spot].gameObject.SetActive(true);
                    continue;
                }

                Rise(tanks[spot], new Vector3(0f, -4f, 0f), TankRiseSeconds * 1.6f);
                sounds.PlayPurchase();
                if (inside && padTargets[spot] != null) cameraRig.Peek(padTargets[spot].position + Vector3.down * 2.5f, 2.2f, 1.1f);
            }
        }

        // ---------------------------------------------------------------- Yol gösterme

        // Günlüğün bir sayfasında (4 açık deniz, 5-7 derin deniz) henüz bulunmamış tür var mı.
        private bool Undiscovered(int page)
        {
            for (int slot = FishSpecies.PageStart(page); slot < FishSpecies.PageStart(page) + FishSpecies.PageSize(page); slot++)
                if (!journal.IsDiscovered(slot)) return true;
            return false;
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

            if (!built)
            {
                key = "aq-building";
                goal = "Building the Aquarium...";
                hint = "Watch it take shape";
                return;
            }

            // Altını yetenler arasında en ucuzu; yetmiyorsa en ucuz teklif.
            Offer best = Offer.None;
            int bestPad = -1;
            bool affordable = false;
            for (int pad = 0; pad < Pads; pad++)
            {
                if (pad == HallPad) continue;
                Offer offer = OfferAt(pad);
                if (!offer.Valid) continue;
                bool can = gold >= offer.price;
                if (best.Valid && (affordable && !can || affordable == can && best.price <= offer.price)) continue;
                best = offer;
                bestPad = pad;
                affordable = can;
            }

            int pile = harbor.MoneyOf(FishKind.Tickets);
            if (!best.Valid)
            {
                if (SubReady && (Undiscovered(5) || Undiscovered(6) || Undiscovered(7)))
                {
                    key = "aq-sub";
                    goal = pile > 0 ? "Collect the tickets, then take the submarine down" : "Next: Take the submarine down to the deep sea";
                    target = pile > 0 ? ticketTarget : subTarget;
                    return;
                }

                if (diveOwned && Undiscovered(4))
                {
                    key = "aq-dive";
                    goal = pile > 0 ? "Collect the tickets, then dive for new species" : "Next: Dive off the pier to find new species";
                    target = pile > 0 ? ticketTarget : diveTarget;
                    return;
                }

                key = "aq-open";
                goal = $"The aquarium is open  (about {GoldText.Short(Mathf.RoundToInt(IncomePerMinute))} Gold per minute)";
                hint = pile > 0 ? "Collect the tickets by the gate" : "Catch new fish to find new species, then show them here";
                target = pile > 0 ? ticketTarget : null;
                return;
            }

            key = "aq-" + best.item;
            goal = $"Next: {best.title}  ({GoldText.Short(Mathf.Min(gold, best.price))}/{GoldText.Short(best.price)} Gold)";
            if (affordable)
            {
                target = padTargets[bestPad];
                hint = "You have enough gold! Stand on the glowing pad to buy it";
            }
            else
            {
                target = pile > 0 ? ticketTarget : null;
                hint = pile > 0 ? "Visitors left tickets! Walk over the gold by the gate to collect" : "Visitors are on their way. Their tickets pile up by the gate";
            }
        }
    }
}
