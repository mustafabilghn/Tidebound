using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki akvaryum. Salon bir kez satın alınır ve parça parça yükselir; sonra her tank ve her tür ayrı
    /// satın alınır. Bir tür yalnızca günlükte bulunduysa sergilenebilir. Sergilenen her tür ziyaretçi geliri
    /// getirir; gelir bilet masasında birikir ve oyuncu yürüyerek toplar. Oyuncu salonun içindeyken cam çatı silinir.
    /// </summary>
    [DefaultExecutionOrder(160)]
    public sealed class Aquarium : MonoBehaviour
    {
        /// <summary>Beş tank ve havuz; her biri tek bir satın alma noktasında satılır.</summary>
        public const int Spots = 6;
        public const int PoolSpot = 5;
        /// <summary>Salonun satın alma noktasının numarası (tank ve havuz noktalarından sonra).</summary>
        public const int HallPad = 6;
        /// <summary>Ufuk adasının iskelesindeki dalış istasyonunun satın alma noktası.</summary>
        public const int DivePad = 7;
        public const int Pads = 8;

        private const int Tanks = 5;
        private const int HallItem = 0;
        private const int FishItems = 5;
        private const int DiveItem = FishItems + FishSpecies.Count;
        private const float StageGap = 1.15f;
        private const float RiseSeconds = 1.0f;
        private const float TankRiseSeconds = 0.9f;
        private const float PopSeconds = 0.7f;
        private const float RoofSpeed = 2.4f;

        private static readonly string[] SpotNames =
        {
            "Pier Shallows Tank", "Sea Bass Cove Tank", "Rocky Shore Tank", "Night Waters Tank", "Deep Sea Tank", "Open Sea Pool"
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
        [Tooltip("Salonun evreleri, yapım sırasıyla: salon, donanım, ilk tank, çatı. Her evre bir öncekinin sonunda başlar.")]
        [SerializeField] private Transform[] stages = new Transform[0];
        [Tooltip("Her evrenin tek meshi; parçaları sırayla gelip yerine oturur.")]
        [SerializeField] private MeshFilter[] stageModels = new MeshFilter[0];
        [SerializeField] private int[] shellEnds = new int[0];
        [SerializeField] private int[] furnishEnds = new int[0];
        [SerializeField] private int[] tankEnds = new int[0];
        [SerializeField] private int[] roofEnds = new int[0];
        [Tooltip("Parçaların düştüğü yükseklik ve her evrenin süresi (saniye).")]
        [SerializeField] private float[] stageDrops = new float[0];
        [SerializeField] private float[] stageSeconds = new float[0];
        [Header("Ziyaretçiler")]
        [SerializeField] private AquariumVisitors visitors;
        [Header("Hazine")]
        [SerializeField] private TreasureDig dig;
        [Header("Havuz")]
        [Tooltip("Havuz: bu turler gunlukte bulununca yukselir.")]
        [SerializeField] private Transform pool;
        [SerializeField] private WalkArea walkArea;
        [Tooltip("Salonla gelen engeller (saksilar, palmiyeler, ciceklik): x, y, z ve yaricap.")]
        [SerializeField] private Vector4[] hallBlockers = new Vector4[0];
        [Tooltip("Taşınabilir eşyaların (banklar, saksılar, fıçılar) engel noktaları: salon kurulurken bu noktaların o anki yerinde engel konur. Eşyayı taşırsan engeli de beraber gider.")]
        [SerializeField] private Transform[] blockerPoints = new Transform[0];
        [SerializeField] private float[] blockerRadii = new float[0];
        [SerializeField] private GameObject ticketPile;
        [SerializeField] private Transform ticketTarget;
        [SerializeField] private Transform[] padTargets = new Transform[Pads];
        [Tooltip("Dalış istasyonunun iskele ucundaki halkası: ok oraya gösterir.")]
        [SerializeField] private Transform diveTarget;
        [Tooltip("Dalış istasyonu alınınca iskelede beliren donanım.")]
        [SerializeField] private Transform diveGear;
        [Header("Tanklar ve türler")]
        [Tooltip("1-4. tanklar; 0. tank salonla gelir ve burada boştur.")]
        [SerializeField] private Transform[] tanks = new Transform[Tanks];
        [SerializeField] private Transform[] fish = new Transform[FishSpecies.Count];
        [Header("Çatı")]
        [SerializeField] private Renderer[] roof = new Renderer[0];
        [Tooltip("Salonun yerdeki merkezi ve içindeki yarım genişlik ile derinlik: oyuncu burada oldukça çatı görünmez.")]
        [SerializeField] private Vector3 hallCenter;
        [SerializeField] private Vector2 hallHalf = new Vector2(9.9f, 7.3f);

        private bool hall;
        private bool built;
        private bool restoring;
        private bool poolBuilt;
        private bool poolChecked;
        private bool diveOwned;
        private readonly bool[] tankOwned = new bool[Tanks];
        private readonly bool[] shown = new bool[FishSpecies.Count];
        private readonly List<Riser> risers = new List<Riser>();
        private readonly float[] pop = new float[FishSpecies.Count];
        private PieceAssembly assembly;
        private int stageNow;
        private float stagePause;
        private Vector3[] fishScale;
        private bool building;
        private float arrivals;
        private float pending;
        private float roofAlpha = 1f;
        private Material[] roofMaterials = new Material[0];
        private Color[] roofColors = new Color[0];
        private float poolTimer;

        /// <summary>Alım, yapım ya da tamamlanma olunca (kayıt için).</summary>
        public event System.Action Changed;

        public bool HallOwned => hall;
        public bool Built => built;
        public bool DiveOwned => diveOwned;
        /// <summary>Dakikada gelen bilet altını.</summary>
        public float IncomePerMinute { get; private set; }
        /// <summary>Dakikada gelen ziyaretçi sayısı.</summary>
        public float VisitorsPerMinute { get; private set; }

        /// <summary>Türün gösterileceği tank ya da havuz: 0-4 tank, 5 havuz.</summary>
        public static int SpotOf(int slot)
        {
            int page = FishSpecies.PageOf(slot);
            if (page < 4) return page;
            return slot == (int)SpeciesId.Anglerfish ? 4 : PoolSpot;
        }

        private HarborConfig Config => harbor.Config;

        private void Awake()
        {
            visitors.Paid += PayTicket;
            foreach (Transform stage in stages) stage.gameObject.SetActive(false);

            fishScale = new Vector3[fish.Length];
            for (int i = 0; i < fish.Length; i++)
            {
                fishScale[i] = fish[i].localScale;
                fish[i].gameObject.SetActive(false);
            }

            for (int t = 1; t < tanks.Length; t++) tanks[t].gameObject.SetActive(false);
            ticketPile.SetActive(false);
            if (diveGear != null) diveGear.gameObject.SetActive(false);
            dig.Finished += OnTreasure;
            pool.gameObject.SetActive(false);

            var materials = new List<Material>();
            var colors = new List<Color>();
            foreach (Renderer renderer in roof)
                foreach (Material material in renderer.materials)
                {
                    materials.Add(material);
                    colors.Add(material.GetColor("_BaseColor"));
                }

            roofMaterials = materials.ToArray();
            roofColors = colors.ToArray();
        }

        // ---------------------------------------------------------------- Satın alma

        private static int PadOfItem(int item)
        {
            if (item == HallItem) return HallPad;
            if (item == DiveItem) return DivePad;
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
            if (pad == PoolSpot && !poolBuilt) return Offer.None;

            if (pad > 0 && pad < Tanks && !tankOwned[pad])
                return new Offer(pad, SpotNames[pad], "A new tank for new species", Config.aquariumTankPrices[pad]);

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
            else if (item < FishItems)
            {
                tankOwned[item] = true;
                Rise(tanks[item], new Vector3(0f, -3f, 0f), TankRiseSeconds);
            }
            else
            {
                int slot = item - FishItems;
                shown[slot] = true;
                Show(slot, true);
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

        // Salon alinca duvarlar ve esyalar yurume alanina girer; once ada bos ve serbesttir.
        private void OpenHallWalking()
        {
            walkArea.HallOpen = true;
            foreach (Vector4 b in hallBlockers) walkArea.AddBlocker(new Vector3(b.x, b.y, b.z), b.w);
            for (int i = 0; i < blockerPoints.Length && i < blockerRadii.Length; i++)
                if (blockerPoints[i] != null) walkArea.AddBlocker(blockerPoints[i].position, blockerRadii[i]);
        }

        private void FinishBuild()
        {
            building = false;
            built = true;
            tankOwned[0] = true;
            if (!restoring) arrivals = 0.7f;
            ticketPile.SetActive(true);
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

        // Tür tankta görünür; yeni alındıysa büyüyerek belirir.
        private void Show(int slot, bool animate)
        {
            fish[slot].gameObject.SetActive(true);
            pop[slot] = animate ? 0.0001f : 0f;
            fish[slot].localScale = animate ? Vector3.zero : fishScale[slot];
            if (!animate) return;
            effects.Sparkle(fish[slot].position, 24);
            sounds.PlayCoins();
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

            FinishBuild();
            restoring = false;
        }

        // ---------------------------------------------------------------- Her kare

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (building) Construct(deltaTime);
            Animate(deltaTime);

            if (!built) return;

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
                if (!visitors.Send(ticket, tankOwned)) PayTicket(ticket);
            }

            Fade(deltaTime);
            poolTimer -= deltaTime;
            if (poolTimer <= 0f)
            {
                poolTimer = 0.5f;
                CheckPool();
                }
        }

        // Evreler sırayla kurulur: her evrede parçalar teker teker yukarıdan düşüp yerine oturur.
        private void Construct(float deltaTime)
        {
            // Kamera yapılan evreye bakar: salon ortada, donanım önde, tank arkada, çatı yukarıda.
            Vector3[] looks = { new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, -4f), new Vector3(0f, 1.5f, 0.5f), new Vector3(0f, 4f, 0f) };
            cameraRig.Peek(hallCenter + looks[Mathf.Clamp(stageNow, 0, 3)], 0.6f, stageNow == 3 ? 1.35f : 1.2f);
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
                int[] ends = stageNow == 0 ? shellEnds : stageNow == 1 ? furnishEnds : stageNow == 2 ? tankEnds : roofEnds;
                assembly = new PieceAssembly(stageModels[stageNow], ends, stageDrops[stageNow], stageSeconds[stageNow]);
            }

            if (!assembly.Tick(deltaTime, Landed)) return;
            assembly = null;
            stagePause = 0f;
        }

        // Bir parça yerine oturdu: gemideki gibi tok bir "tak"; evre ilerledikçe tizleşir, büyük parçalar daha kalın çıkar.
        // Ziyaretçi bileti ödedi: altın kulübenin yanındaki yığına düşer (yığın dolduysa üstü boşa gider).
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
                fish[slot].localScale = fishScale[slot] * scale;
                if (pop[slot] >= 1f) pop[slot] = 0f;
            }
        }

        // Oyuncu salonun içindeyken cam çatı silinir, dışarı çıkınca geri gelir.
        private void Fade(float deltaTime)
        {
            Vector3 at = player.transform.position - hallCenter;
            bool inside = Mathf.Abs(at.x) < hallHalf.x && Mathf.Abs(at.z) < hallHalf.y;
            cameraRig.SetInHall(inside);
            roofAlpha = Mathf.MoveTowards(roofAlpha, inside ? 0f : 1f, deltaTime * RoofSpeed);
            for (int i = 0; i < roofMaterials.Length; i++)
            {
                Color color = roofColors[i];
                color.a *= roofAlpha;
                roofMaterials[i].SetColor("_BaseColor", color);
            }

            bool visible = roofAlpha > 0.01f;
            foreach (Renderer renderer in roof)
                if (renderer.enabled != visible) renderer.enabled = visible;
        }

        private void OnTreasure()
        {
            harbor.AddBonus(Config.aquariumTreasureGold);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Havuz

        // Havuz, buyuk turlerden biri gunlukte bulununca yukselir (turleri acik denizden yakalanir).
        private bool PoolDiscovered()
        {
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (SpotOf(slot) == PoolSpot && journal.IsDiscovered(slot)) return true;
            return false;
        }

        private void CheckPool()
        {
            bool found = PoolDiscovered();
            if (!poolChecked)
            {
                // Kayit yuklenirken havuz animasyonsuz gelir.
                if (Time.timeSinceLevelLoad < 1.5f) return;
                poolChecked = true;
                if (found) ShowPool(false);
                return;
            }

            if (found && !poolBuilt) ShowPool(true);
        }

        private void ShowPool(bool animate)
        {
            poolBuilt = true;
            walkArea.PoolOpen = true;
            if (animate)
            {
                Rise(pool, new Vector3(0f, -7f, 0f), 1.8f);
                cameraRig.Peek(hallCenter + Vector3.up, 6f, 1.4f);
                sounds.PlayPurchase();
            }
            else
            {
                pool.gameObject.SetActive(true);
            }

        }

        // ---------------------------------------------------------------- Yol gösterme

        // Açık deniz türlerinden (denizaltı gelince derin deniz de eklenir) günlükte henüz bulunmamış var mı.
        private bool UndiscoveredDiveSpecies()
        {
            for (int slot = FishSpecies.PageStart(4); slot < FishSpecies.PageStart(4) + FishSpecies.PageSize(4); slot++)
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
                if (diveOwned && UndiscoveredDiveSpecies())
                {
                    key = "aq-dive";
                    goal = pile > 0 ? "Collect the tickets, then dive for new species" : "Next: Dive off the pier to find new species";
                    target = pile > 0 ? ticketTarget : diveTarget;
                    return;
                }

                key = "aq-open";
                goal = $"The aquarium is open  (about {GoldText.Short(Mathf.RoundToInt(IncomePerMinute))} Gold per minute)";
                hint = pile > 0 ? "Collect the tickets at the booth" : "Catch new fish to find new species, then show them here";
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
                hint = pile > 0 ? "Visitors left tickets! Walk over the gold at the booth to collect" : "Visitors are on their way. Their tickets pile up at the booth";
            }
        }
    }
}
