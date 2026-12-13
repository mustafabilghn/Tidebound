using UnityEngine;

namespace Tidebound
{
    /// <summary>Görevleri ve oku ilerletir; geliştirmelerin limandaki etkilerini açar.</summary>
    public sealed class HarborProgression : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private FishingRig rig;
        [SerializeField] private FishingSpot fishingSpot;
        [SerializeField] private FishingSpot bassSpot;
        [SerializeField] private AutoFishingBoat autoBoat;
        [SerializeField] private PierExpansion expansion;
        [SerializeField] private GuideArrow arrow;
        [SerializeField] private HarborJournal journal;

        [Header("Geliştirmelerle görünenler")]
        [SerializeField] private GameObject smallBasket;
        [SerializeField] private GameObject bigBasket;
        [SerializeField] private GameObject packBasket;
        [Tooltip("Bigger Crate: yardımcının büyük kasası.")]
        [SerializeField] private GameObject[] helperCrate = new GameObject[0];
        [SerializeField] private GameObject[] deckhandNetParts = new GameObject[0];
        [SerializeField] private GameObject[] deckhandMotorParts = new GameObject[0];
        [SerializeField] private GameObject[] basicGear = new GameObject[0];
        [SerializeField] private GameObject[] upgradedGear = new GameObject[0];
        [SerializeField] private GameObject cashier;
        [Tooltip("Büyük Tekne Ağı ile teknede beliren parçalar.")]
        [SerializeField] private GameObject boatNetParts;
        [Tooltip("Güçlü Motor ile teknede beliren parçalar.")]
        [SerializeField] private GameObject boatEngineParts;
        [Tooltip("Levrek Koyu açılınca beliren tezgâh, halka, para noktası ve sürü.")]
        [SerializeField] private GameObject[] pierLife = new GameObject[0];
        [SerializeField] private CustomerBoatDirector bassBuyers;
        [Tooltip("Yem Sepeti ile beliren yem kovası ve ek zıplayan balıklar.")]
        [SerializeField] private GameObject[] baitParts = new GameObject[0];
        [SerializeField] private GameObject bassCashier;
        [SerializeField] private AutoFishingBoat bassBoat;
        [Tooltip("Bigger Bass Net ile levrek teknesinde beliren parçalar.")]
        [SerializeField] private GameObject bassBoatNetParts;
        [Tooltip("Powerful Bass Engine ile levrek teknesinde beliren parçalar.")]
        [SerializeField] private GameObject bassBoatEngineParts;
        [Tooltip("Altın Levrek ile çalışmaya başlayan yönetim nesnesi.")]
        [SerializeField] private GameObject goldenBass;
        [Tooltip("Oyuncu karakterinin parçaları; Hızlı Çizmeler ile çizmeler renk değiştirir.")]
        [SerializeField] private Renderer[] playerSkin = new Renderer[0];
        [SerializeField] private Material fastBootsMaterial;

        [Header("Yengeç Koyu")]
        [SerializeField] private PierExpansion crabExpansion;
        [Tooltip("Koy açılınca beliren tezgâh, bırakma halkası, para noktası ve ilk iki tuzak.")]
        [SerializeField] private GameObject[] crabLife = new GameObject[0];
        [SerializeField] private CustomerBoatDirector crabBuyers;
        [Tooltip("Bütün tuzaklar; ok hedefleri aynı sırayla.")]
        [SerializeField] private CrabTrap[] traps = new CrabTrap[0];
        [SerializeField] private Transform[] trapTargets = new Transform[0];
        [Tooltip("More Traps ile beliren tuzaklar.")]
        [SerializeField] private GameObject[] extraTraps = new GameObject[0];
        [Tooltip("Tasty Bait ile beliren yem kovaları.")]
        [SerializeField] private GameObject[] trapBait = new GameObject[0];
        [SerializeField] private GameObject crabCashier;
        [SerializeField] private GameObject crabHelper;
        [SerializeField] private Transform crabCounterTarget;
        [SerializeField] private Transform crabMoneyTarget;
        [SerializeField] private Transform crabView;

        [Header("Kalamar Suları")]
        [SerializeField] private PierExpansion squidExpansion;
        [Tooltip("İskele yapılınca beliren tezgâh, para noktası, binme halkası, kayık ve açık su.")]
        [SerializeField] private GameObject[] squidLife = new GameObject[0];
        [SerializeField] private CustomerBoatDirector squidBuyers;
        [SerializeField] private Rowboat rowboat;
        [SerializeField] private SquidWaters squidWaters;
        [Tooltip("Bigger Hold ile kayıkta beliren parçalar.")]
        [SerializeField] private GameObject[] holdParts = new GameObject[0];
        [Tooltip("Faster Oars ile kayıkta beliren parçalar.")]
        [SerializeField] private GameObject[] oarParts = new GameObject[0];
        [SerializeField] private GameObject squidCashier;
        [SerializeField] private GameObject deckhand;
        [SerializeField] private Transform squidBoardTarget;
        [SerializeField] private Transform squidMooringTarget;
        [SerializeField] private Transform squidMoneyTarget;
        [SerializeField] private Transform squidView;

        [Header("Sahil Restoranı")]
        [SerializeField] private PierExpansion restaurantExpansion;
        [Tooltip("Teras yapılınca beliren ilk masalar, mutfak, para noktası ve turist teknesi.")]
        [SerializeField] private GameObject[] restaurantLife = new GameObject[0];
        [SerializeField] private Restaurant restaurant;
        [Tooltip("Bütün masalar (engel olarak da); ilk üçü açılışta gelir.")]
        [SerializeField] private RestaurantTable[] tables = new RestaurantTable[0];
        [Tooltip("More Tables ile beliren masalar.")]
        [SerializeField] private GameObject[] extraTables = new GameObject[0];
        [SerializeField] private GameObject chef;
        [SerializeField] private GameObject waiter;
        [SerializeField] private GameObject restaurantCashier;
        [Tooltip("Terrace Lights ile beliren süsler.")]
        [SerializeField] private GameObject[] terraceLights = new GameObject[0];
        [SerializeField] private Transform kitchenCounter;
        [SerializeField] private Transform kitchenTarget;
        [SerializeField] private Transform restaurantMoneyTarget;
        [SerializeField] private Transform restaurantView;

        [Header("Tersane")]
        [SerializeField] private PierExpansion shipyard;
        [SerializeField] private SteamerBuild steamer;
        [SerializeField] private Transform shipView;
        [SerializeField] private NetCrane crane;
        [SerializeField] private ShipVoyage voyage;
        [Tooltip("Ufuk adasındaki akvaryum: adadayken görev ve ipucu ondan gelir.")]
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private DiveZone dive;
        [SerializeField] private SubZone deep;
        [SerializeField] private Transform craneTarget;
        [SerializeField] private Transform squidCounterTarget;

        [Header("Ok hedefleri")]
        [SerializeField] private Transform fishingTarget;
        [SerializeField] private Transform counterTarget;
        [SerializeField] private Transform moneyTarget;
        [Tooltip("Geliştirme sırasıyla.")]
        [SerializeField] private Transform[] padTargets = new Transform[0];
        [SerializeField] private Transform bassTarget;
        [SerializeField] private Transform bassCounterTarget;
        [SerializeField] private Transform bassMoneyTarget;

        [Header("Kamera bakışları")]
        [SerializeField] private Transform expansionView;
        [SerializeField] private Transform horizonView;

        private string step;
        // Ufuk adasında akvaryumun verdiği "şimdi ne yapmalıyım" satırı.
        // Yeni bir olay (ödül, altın balık, dev kalamar) ilk görüldüğünde alttaki bildirimle anlatılır.
        private GoldenBass golden;
        private bool rewardTold;
        private bool goldenSeen;
        private bool giantSeen;
        private int goldenTold;
        private int giantTold;
        private bool vipSeen;
        private int vipTold;
        private float openFor;
        private bool horizonShown;

        private void Awake()
        {
            golden = goldenBass.GetComponent<GoldenBass>();
            smallBasket.SetActive(true);
            bigBasket.SetActive(false);
            packBasket.SetActive(false);
            foreach (GameObject item in helperCrate) item.SetActive(false);
            foreach (GameObject item in deckhandNetParts) item.SetActive(false);
            foreach (GameObject item in deckhandMotorParts) item.SetActive(false);
            foreach (GameObject item in basicGear) item.SetActive(true);
            foreach (GameObject item in upgradedGear) item.SetActive(false);
            cashier.SetActive(false);
            boatNetParts.SetActive(false);
            boatEngineParts.SetActive(false);
            bassBoatNetParts.SetActive(false);
            bassBoatEngineParts.SetActive(false);
            foreach (GameObject item in pierLife) item.SetActive(false);
            bassBuyers.enabled = false;
            foreach (GameObject item in baitParts) item.SetActive(false);
            bassCashier.SetActive(false);
            goldenBass.SetActive(false);
            foreach (GameObject item in crabLife) item.SetActive(false);
            foreach (GameObject item in extraTraps) item.SetActive(false);
            foreach (GameObject item in trapBait) item.SetActive(false);
            crabBuyers.enabled = false;
            crabCashier.SetActive(false);
            crabHelper.SetActive(false);
            foreach (GameObject item in squidLife) item.SetActive(false);
            foreach (GameObject item in holdParts) item.SetActive(false);
            foreach (GameObject item in oarParts) item.SetActive(false);
            squidBuyers.enabled = false;
            squidCashier.SetActive(false);
            deckhand.SetActive(false);
            foreach (GameObject item in restaurantLife) item.SetActive(false);
            foreach (GameObject item in extraTables) item.SetActive(false);
            foreach (GameObject item in terraceLights) item.SetActive(false);
            chef.SetActive(false);
            waiter.SetActive(false);
            restaurantCashier.SetActive(false);
        }

        /// <summary>Ufuktaki ada daha önce gösterildi mi (kayıt için).</summary>
        public bool HorizonShown => horizonShown;

        /// <summary>Ufku gösterilmiş sayar; kamera oraya dönmez.</summary>
        public void RestoreHorizon()
        {
            horizonShown = true;
        }

        private void Start()
        {
            rig.SetUpgraded(false);
            if (!HarborSave.HasSave) hud.Toast("Move with WASD or the arrow keys", 4f);
        }

        // Kayıt yüklenirken ses, kıvılcım ve kamera bakışı yoktur.
        private void Sparkle(Vector3 at, int count)
        {
            if (!harbor.Restoring) effects.Sparkle(at, count);
        }

        private void Fanfare()
        {
            if (!harbor.Restoring) sounds.PlayPurchase();
        }

        private void Look(Vector3 at, float seconds, float zoomOut = 1f)
        {
            if (!harbor.Restoring) cameraRig.Peek(at, seconds, zoomOut);
        }

        private void Construct(PierExpansion site, Vector3 view)
        {
            if (harbor.Restoring)
            {
                site.BuildNow();
                // Sonraki yükseltmeler açık bölgeyi bulsun diye alan hemen döşenir.
                OpenBuiltAreas();
                return;
            }

            site.Build();
            Look(view, 5f);
        }

        private void Launch(AutoFishingBoat boat, Vector3 viewOffset)
        {
            if (harbor.Restoring)
            {
                boat.ActivateDocked();
                return;
            }

            boat.Activate();
            Look(boat.DockPosition + viewOffset, 3f, 1.1f);
        }

        private void OnEnable()
        {
            harbor.Purchased += OnPurchased;
        }

        private void OnDisable()
        {
            harbor.Purchased -= OnPurchased;
        }

        private void OnPurchased(UpgradeId id)
        {
            Fanfare();
            Sparkle(padTargets[(int)id].position + Vector3.down * 2.8f, 30);

            switch (id)
            {
                case UpgradeId.Basket:
                    smallBasket.SetActive(false);
                    bigBasket.SetActive(true);
                    break;

                case UpgradeId.Net:
                    rig.SetUpgraded(true);
                    foreach (GameObject item in basicGear) item.SetActive(false);
                    Reveal(upgradedGear);
                    break;

                case UpgradeId.Boots:
                    foreach (Renderer part in playerSkin) part.sharedMaterial = fastBootsMaterial;
                    break;

                case UpgradeId.Cashier:
                    cashier.SetActive(true);
                    walkArea.AddBlocker(cashier.transform.position, 0.28f);
                    Sparkle(cashier.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.Boat:
                    Launch(autoBoat, new Vector3(-1f, 0f, 4f));
                    break;

                case UpgradeId.BoatNet:
                    UpgradeBoat(autoBoat, boatNetParts);
                    break;

                case UpgradeId.BoatEngine:
                    UpgradeBoat(autoBoat, boatEngineParts);
                    break;

                case UpgradeId.LevrekPier:
                    Construct(expansion, expansionView.position);
                    break;

                case UpgradeId.BassRod:
                    rig.SetBassRodOwned(true);
                    break;

                case UpgradeId.BassBait:
                    Reveal(baitParts);
                    break;

                case UpgradeId.BassCashier:
                    bassCashier.SetActive(true);
                    walkArea.AddBlocker(bassCashier.transform.position, 0.28f);
                    Sparkle(bassCashier.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.GoldenBass:
                    goldenBass.SetActive(true);
                    break;

                case UpgradeId.BassBoat:
                    Launch(bassBoat, new Vector3(-1f, 0f, 3f));
                    break;

                case UpgradeId.BassBoatNet:
                    UpgradeBoat(bassBoat, bassBoatNetParts);
                    break;

                case UpgradeId.BassBoatEngine:
                    UpgradeBoat(bassBoat, bassBoatEngineParts);
                    break;

                case UpgradeId.CrabCove:
                    Construct(crabExpansion, crabView.position);
                    break;

                case UpgradeId.MoreTraps:
                    Reveal(extraTraps);
                    break;

                case UpgradeId.TastyBait:
                    Reveal(trapBait);
                    break;

                case UpgradeId.BiggerTraps:
                    foreach (CrabTrap trap in traps)
                        if (trap.isActiveAndEnabled) Sparkle(trap.transform.position + Vector3.up, 18);
                    break;

                case UpgradeId.CrabCashier:
                    crabCashier.SetActive(true);
                    walkArea.AddBlocker(crabCashier.transform.position, 0.28f);
                    Sparkle(crabCashier.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.PackBasket:
                    bigBasket.SetActive(false);
                    packBasket.SetActive(true);
                    Sparkle(packBasket.transform.position + Vector3.up * 0.6f, 30);
                    break;

                case UpgradeId.HelperCrate:
                    Reveal(helperCrate);
                    break;

                case UpgradeId.QuickHelper:
                    Sparkle(crabHelper.transform.position + Vector3.up, 30);
                    break;

                case UpgradeId.DeckhandNet:
                    Reveal(deckhandNetParts);
                    break;

                case UpgradeId.DeckhandMotor:
                    Reveal(deckhandMotorParts);
                    break;

                case UpgradeId.CrabHelper:
                    crabHelper.SetActive(true);
                    Sparkle(crabHelper.transform.position + Vector3.up, 30);
                    break;

                case UpgradeId.SquidWaters:
                    Construct(squidExpansion, squidView.position);
                    break;

                case UpgradeId.BiggerHold:
                    Reveal(holdParts);
                    break;

                case UpgradeId.FasterOars:
                    Reveal(oarParts);
                    break;

                case UpgradeId.BrightLantern:
                    Sparkle(rowboat.transform.position + Vector3.up * 1.5f, 30);
                    break;

                case UpgradeId.SquidCashier:
                    squidCashier.SetActive(true);
                    walkArea.AddBlocker(squidCashier.transform.position, 0.28f);
                    Sparkle(squidCashier.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.Deckhand:
                    deckhand.SetActive(true);
                    Sparkle(deckhand.transform.position + Vector3.up, 30);
                    break;

                case UpgradeId.SeasideRestaurant:
                    Construct(restaurantExpansion, restaurantView.position);
                    break;

                case UpgradeId.MoreTables:
                    Reveal(extraTables);
                    foreach (GameObject item in extraTables) walkArea.AddBlocker(item.transform.position, 0.45f);
                    break;

                case UpgradeId.Chef:
                    chef.SetActive(true);
                    Sparkle(chef.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.Waiter:
                    waiter.SetActive(true);
                    Sparkle(waiter.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.WaiterTray:
                case UpgradeId.QuickWaiter:
                    Sparkle(waiter.transform.position + Vector3.up, 30);
                    break;

                case UpgradeId.VipGuests:
                    // Yeni bir şey görünmez; ilk VIP kısa süre sonra gelir ve ipucu yazısı ne yapılacağını söyler.
                    break;

                case UpgradeId.RestaurantCashier:
                    restaurantCashier.SetActive(true);
                    walkArea.AddBlocker(restaurantCashier.transform.position, 0.28f);
                    Sparkle(restaurantCashier.transform.position + Vector3.up, 24);
                    break;

                case UpgradeId.TerraceLights:
                    Reveal(terraceLights);
                    break;

                case UpgradeId.Shipyard:
                    Construct(shipyard, shipView.position);
                    if (harbor.Restoring) steamer.PlaceNow(SteamerPart.Ribs);
                    // İskele bitince kaburgalar da çakılır; kamera ikisini de izler.
                    Look(shipView.position, 7.5f);
                    break;

                case UpgradeId.ShipHull:
                    Raise(SteamerPart.Hull);
                    break;

                case UpgradeId.ShipCabin:
                    Raise(SteamerPart.Cabin);
                    break;

                case UpgradeId.ShipFunnel:
                    Raise(SteamerPart.Funnel);
                    break;
            }
        }

        private void Raise(SteamerPart part)
        {
            if (harbor.Restoring)
            {
                steamer.PlaceNow(part);
                return;
            }

            float seconds = steamer.Place(part);
            Look(shipView.position, seconds + 1.2f, 0.78f);
        }

        /// <summary>Teras bitince masalar, mutfak ve tekne belirir; masalar ve mutfak tezgâhı engel olur.</summary>
        private void OpenRestaurant()
        {
            walkArea.RestaurantOpen = true;
            Reveal(restaurantLife);
            foreach (RestaurantTable table in tables)
                if (table.gameObject.activeInHierarchy) walkArea.AddBlocker(table.transform.position, 0.45f);
            walkArea.AddBlocker(kitchenCounter.position + Vector3.left * 0.45f, 0.42f);
            walkArea.AddBlocker(kitchenCounter.position + Vector3.right * 0.45f, 0.42f);
            Fanfare();
        }

        private void UpgradeBoat(AutoFishingBoat boat, GameObject parts)
        {
            parts.SetActive(true);
            Sparkle(boat.Position + Vector3.up * 1.5f, 40);
        }

        private void Reveal(GameObject[] items)
        {
            foreach (GameObject item in items)
            {
                item.SetActive(true);
                Sparkle(item.transform.position + Vector3.up, 18);
            }
        }

        /// <summary>İnşaatı biten bölgeyi yürünebilir yapar ve içindekileri gösterir.</summary>
        private void OpenBuiltAreas()
        {
            if (expansion.IsOpen && !walkArea.ExpansionOpen)
            {
                walkArea.ExpansionOpen = true;
                Reveal(pierLife);
                bassBuyers.enabled = true;
                Fanfare();
            }

            if (crabExpansion.IsOpen && !walkArea.CrabOpen)
            {
                walkArea.CrabOpen = true;
                Reveal(crabLife);
                crabBuyers.enabled = true;
                Fanfare();
            }

            if (squidExpansion.IsOpen && !walkArea.SquidOpen)
            {
                walkArea.SquidOpen = true;
                Reveal(squidLife);
                squidBuyers.enabled = true;
                Fanfare();
            }

            if (restaurantExpansion.IsOpen && !walkArea.RestaurantOpen) OpenRestaurant();

            if (shipyard.IsOpen && !walkArea.ShipyardOpen)
            {
                walkArea.ShipyardOpen = true;
                Fanfare();
            }
        }

        private void Update()
        {
            OpenBuiltAreas();

            if (expansion.IsOpen)
            {
                openFor += Time.deltaTime;
                // Önce oyuncu yeni alanı tanısın: ilk levrek parası toplanmadan ufka bakılmaz.
                if (!horizonShown && openFor >= harbor.Config.horizonDelaySeconds && harbor.CollectedCount(FishKind.Bass) > 0)
                {
                    horizonShown = true;
                    sounds.PlayHorn();
                    cameraRig.Peek(horizonView.position, 6f, 1.25f);
                }
            }

            UpdateGoal();
            Explain();
        }

        /// <summary>Kendiliğinden anlaşılmayan olaylar: ne olduğunu ve ne yapılacağını söyler.</summary>
        private void Explain()
        {
            // Su altında yalnızca dalışın kendi bildirimleri çıkar; ödül bildirimi yüzeye dönünce gelir.
            if (dive != null && dive.Diving || deep != null && deep.Diving) return;

            bool reward = journal.HasReward;
            if (reward && !rewardTold)
                hud.Toast("New fish found! Press J and click its card to claim your reward", 6f);
            rewardTold = reward;

            // Evin olayları (altın balık, dev kalamar, VIP konuk) yalnızca evdeyken bildirilir; adada ada bilgisi görünür.
            if (voyage.Away || voyage.Where != ShipVoyage.Place.Home) return;

            bool shining = golden != null && golden.Present;
            if (shining && !goldenSeen && goldenTold < 2)
            {
                goldenTold++;
                hud.Toast("A Golden Bass! Catch a fish in the bass ring now for bonus gold", 5f);
            }

            goldenSeen = shining;

            bool giant = squidWaters.isActiveAndEnabled && squidWaters.GiantAvailable;
            if (giant && !giantSeen && giantTold < 2)
            {
                giantTold++;
                hud.Toast("A giant squid! Row your boat over it and hold still for bonus gold", 5f);
            }

            giantSeen = giant;

            bool vip = VipTable() != null;
            if (vip && !vipSeen && vipTold < 2)
            {
                vipTold++;
                hud.Toast("A VIP guest! Cook their dish yourself at the kitchen window for a big reward", 6f);
            }

            vipSeen = vip;
        }

        private void UpdateGoal()
        {
            UpgradeId? next = harbor.NextUpgrade;
            bool beginner = !harbor.Owns(UpgradeId.Basket);
            string key;
            string text;
            Transform target;

            if (harbor.CaughtByHand(FishKind.Sardine) == 0)
            {
                key = "catch";
                text = "Stand in the ring to fish";
                target = fishingTarget;
            }
            else if (beginner && harbor.DeliveredByHand(FishKind.Sardine) == 0)
            {
                key = "deliver";
                text = harbor.BasketFull
                    ? "Take your fish to the stall"
                    : "Fill your basket";
                target = harbor.BasketFull ? counterTarget : fishingTarget;
            }
            else if (beginner && harbor.CollectedCount(FishKind.Sardine) == 0)
            {
                key = "collect";
                bool waiting = harbor.MoneyOf(FishKind.Sardine) == 0;
                text = waiting ? "A buyer is coming, keep fishing" : "Collect your money";
                target = waiting ? WorkTarget() : moneyTarget;
            }
            else if (next >= UpgradeId.BassRod && !expansion.IsOpen)
            {
                key = "building";
                text = "Building Sea Bass Cove...";
                target = null;
            }
            else if (expansion.IsOpen && harbor.CollectedCount(FishKind.Bass) == 0)
            {
                BassGoal(out key, out text, out target);
            }
            else if (next >= UpgradeId.MoreTraps && !crabExpansion.IsOpen)
            {
                key = "crab-building";
                text = "Building Crab Cove...";
                target = null;
            }
            else if (crabExpansion.IsOpen && harbor.CollectedCount(FishKind.Crab) == 0)
            {
                CrabGoal(out key, out text, out target);
            }
            else if (next >= UpgradeId.BiggerHold && !squidExpansion.IsOpen)
            {
                key = "squid-building";
                text = "Building Squid Dock...";
                target = null;
            }
            else if (squidExpansion.IsOpen && harbor.CollectedCount(FishKind.Squid) == 0)
            {
                SquidGoal(out key, out text, out target);
            }
            else if (next > UpgradeId.SeasideRestaurant && !restaurantExpansion.IsOpen)
            {
                key = "restaurant-building";
                text = "Building the Seaside Restaurant...";
                target = null;
            }
            else if (restaurantExpansion.IsOpen && harbor.CollectedCount(FishKind.Dish) == 0)
            {
                RestaurantGoal(out key, out text, out target);
            }
            else if (next > UpgradeId.Shipyard && !shipyard.IsOpen)
            {
                key = "shipyard-building";
                text = "Building the Shipyard...";
                target = null;
            }
            else if (shipyard.IsOpen && harbor.CraneSold == 0 && next.HasValue && harbor.Gold < harbor.PriceOf(next.Value))
            {
                // İlk vinç turu: çekiş, her balık kendi tezgâhına, sonra alıcılar öder.
                bool loaded = harbor.CraneCarriedTotal > 0;
                bool selling = !loaded && harbor.CraneOnStalls > 0;
                key = loaded ? "crane-deliver" : selling ? "crane-sell" : "crane-haul";
                text = loaded ? "Take each catch to its own stall"
                    : selling ? "Buyers pay extra for your crane catch"
                    : "Earn ship money with the net crane";
                target = CraneWorkTarget();
            }
            else if (next.HasValue)
            {
                key = next.Value.ToString();
                int price = harbor.PriceOf(next.Value);
                text = $"Next: {Harbor.NameOf(next.Value)}  ({GoldText.Short(Mathf.Min(harbor.Gold, price))}/{GoldText.Short(price)} Gold)";
                target = NextTarget(next.Value, price);
            }
            else if (deep != null && deep.Diving)
            {
                key = "deep";
                text = deep.Goal;
                target = null;
            }
            else if (dive != null && dive.Diving)
            {
                key = "diving";
                text = dive.Goal;
                target = null;
            }
            else if (!voyage.Away && voyage.Where == ShipVoyage.Place.Island)
            {
                // Ufuk adası: görevi ve ipucunu akvaryum söyler.
                aquarium.Describe(out key, out text, out _, out target);
            }
            else
            {
                key = voyage.Away ? "voyage" : "done";
                text = voyage.Away ? "Voyage under way" : "Your steamer is ready! Sail to the island on the horizon";
                target = harbor.CraneCarriedTotal > 0 && !voyage.Away ? CraneCounter() : voyage.GuideTarget;
            }

            bool changed = key != step;
            if (changed && step != null) sounds.PlayGoal();
            step = key;
            hud.SetGoal(text, changed);

            // Oyuncu zaten balık tutuyorsa ok dikkat dağıtmasın.
            if (target == fishingTarget && fishingSpot.IsFishing || target == bassTarget && bassSpot.IsFishing) target = null;
            if (target == craneTarget && crane.Busy) target = null;
            arrow.SetTarget(target);
        }

        /// <summary>VIP konuğun yemek beklediği masa; yoksa null.</summary>
        private RestaurantTable VipTable() => restaurant.isActiveAndEnabled ? restaurant.VipWaiting : null;

        /// <summary>Levrek Koyu'nda ilk tur adım adım gösterilir, sonra oyuncu serbest kalır.</summary>
        private void BassGoal(out string key, out string text, out Transform target)
        {
            const FishKind bass = FishKind.Bass;
            bool carrying = harbor.CarriedOf(bass) > 0;

            if (harbor.CaughtByHand(bass) == 0)
            {
                key = "bass-catch";
                // Sepette sardalya kalmışsa önce o boşalmalı.
                bool full = harbor.BasketFull;
                text = full ? "Empty your basket, then head to Sea Bass Cove" : "Fish in the ring by the school at Sea Bass Cove";
                target = full ? counterTarget : bassTarget;
            }
            else if (harbor.DeliveredByHand(bass) == 0)
            {
                key = "bass-deliver";
                bool ready = harbor.BasketFull && carrying;
                text = ready ? "Take the sea bass to the bass stall" : "Fill your basket with sea bass";
                target = ready ? bassCounterTarget : bassTarget;
            }
            else if (harbor.CollectedCount(bass) == 0)
            {
                key = "bass-collect";
                bool waiting = harbor.MoneyOf(bass) == 0;
                text = waiting ? "A bass buyer is coming, keep fishing" : "Collect your bass money";
                target = !waiting ? bassMoneyTarget : harbor.BasketFull && carrying ? bassCounterTarget : bassTarget;
            }
            else
            {
                key = "bass-wait";
                text = "Collect your bass money";
                target = bassMoneyTarget;
            }
        }

        /// <summary>Levrek yükseltmesi için altın biriktirirken gidilecek yer.</summary>
        private Transform BassWorkTarget(int price)
        {
            bool carrying = harbor.CarriedOf(FishKind.Bass) > 0;
            int waiting = harbor.MoneyOf(FishKind.Bass);
            bool collects = !harbor.Owns(UpgradeId.BassCashier);
            if (collects && waiting > 0 && (harbor.Gold + waiting >= price || waiting >= 6)) return bassMoneyTarget;
            if (!harbor.BasketFull) return bassTarget;
            return carrying ? bassCounterTarget : counterTarget;
        }

        /// <summary>Yengeç Koyu'nda ilk tur: tuzak bırak, çek, tezgâha götür, parayı topla.</summary>
        private void CrabGoal(out string key, out string text, out Transform target)
        {
            const FishKind crab = FishKind.Crab;
            Transform full = TrapTarget(trap => trap.IsReady);
            Transform empty = TrapTarget(trap => trap.IsEmpty);

            if (harbor.CaughtByHand(crab) == 0)
            {
                if (full != null && harbor.BasketFull)
                {
                    key = "crab-room";
                    text = "Empty your basket, then haul up your trap";
                    target = CarriedCounter();
                }
                else if (full != null)
                {
                    key = "crab-haul";
                    text = "Haul up your full trap";
                    target = full;
                }
                else
                {
                    bool soaking = TrapTarget(trap => trap.IsSoaking) != null;
                    key = soaking ? "crab-wait" : "crab-drop";
                    text = !soaking ? "Stand in the ring to drop a crab trap"
                        : empty != null ? "Drop another trap while this one fills"
                        : "Your traps are filling. Come back when they're full";
                    target = empty;
                }
            }
            else if (harbor.DeliveredByHand(crab) == 0)
            {
                key = "crab-deliver";
                text = "Take the crabs to the crab stall";
                target = crabCounterTarget;
            }
            else
            {
                bool waiting = harbor.MoneyOf(crab) == 0;
                key = "crab-collect";
                text = waiting ? "A crab buyer is coming, keep your traps busy" : "Collect your crab money";
                target = waiting ? CrabWorkTarget(int.MaxValue) : crabMoneyTarget;
            }
        }

        /// <summary>Koşula uyan ilk açık tuzağın ok hedefi.</summary>
        private Transform TrapTarget(System.Predicate<CrabTrap> wanted)
        {
            for (int i = 0; i < traps.Length; i++)
                if (traps[i].isActiveAndEnabled && wanted(traps[i])) return trapTargets[i];
            return null;
        }

        /// <summary>Sepetteki yükün gideceği tezgâh.</summary>
        private Transform CarriedCounter() => harbor.CarriedOf(FishKind.Crab) > 0 ? crabCounterTarget
            : harbor.CarriedOf(FishKind.Bass) > 0 ? bassCounterTarget
            : counterTarget;

        /// <summary>Yengeç yükseltmesi için altın biriktirirken gidilecek yer; yapılacak iş yoksa ok kaybolur.</summary>
        private Transform CrabWorkTarget(int price)
        {
            int waiting = harbor.MoneyOf(FishKind.Crab);
            bool collects = !harbor.Owns(UpgradeId.CrabCashier);
            if (collects && waiting > 0 && ((long)harbor.Gold + waiting >= price || waiting >= 16)) return crabMoneyTarget;

            Transform full = TrapTarget(trap => trap.IsReady);
            Transform empty = TrapTarget(trap => trap.IsEmpty);
            bool carrying = harbor.CarriedOf(FishKind.Crab) > 0;
            if (harbor.BasketFull) return CarriedCounter();
            if (full != null) return full;
            if (empty != null) return empty;
            return carrying ? crabCounterTarget : null;
        }

        /// <summary>Kalamar Suları'nda ilk tur: kayığa bin, topla, iskeleye dön, parayı topla.</summary>
        private void SquidGoal(out string key, out string text, out Transform target)
        {
            const FishKind squid = FishKind.Squid;
            bool aboard = rowboat.Aboard;

            if (harbor.CaughtByHand(squid) == 0)
            {
                key = aboard ? "squid-scoop" : "squid-board";
                text = aboard ? "Row over a squid school and hold still" : "Board your boat at the end of Squid Dock";
                target = aboard ? ShoalTarget() : squidBoardTarget;
            }
            else if (harbor.DeliveredByHand(squid) == 0)
            {
                if (!aboard)
                {
                    key = "squid-unload";
                    text = "Unloading your catch...";
                    target = harbor.Hold > 0 ? null : squidBoardTarget;
                }
                else
                {
                    key = harbor.HoldFull ? "squid-return" : "squid-fill";
                    text = harbor.HoldFull ? "Hold full! Row back to the mooring ring" : "Fill your hold, then row back to the dock";
                    target = harbor.HoldFull ? squidMooringTarget : ShoalTarget();
                }
            }
            else
            {
                bool waiting = harbor.MoneyOf(squid) == 0;
                key = "squid-collect";
                text = waiting ? "A squid buyer is coming" : "Collect your squid money";
                target = waiting ? null : aboard ? squidMooringTarget : squidMoneyTarget;
            }
        }

        /// <summary>Kayığa en yakın sürünün üstü; sürü yoksa bağlama yeri.</summary>
        private Transform ShoalTarget()
        {
            SquidShoal shoal = squidWaters.Nearest(rowboat.transform.position);
            return shoal != null ? shoal.Marker : squidMooringTarget;
        }

        /// <summary>Kalamar yükseltmesi için altın biriktirirken gidilecek yer.</summary>
        private Transform SquidWorkTarget(int price)
        {
            int waiting = harbor.MoneyOf(FishKind.Squid);
            bool collects = !harbor.Owns(UpgradeId.SquidCashier);
            bool fetch = collects && waiting > 0 && ((long)harbor.Gold + waiting >= price || waiting >= 60);
            if (!rowboat.Aboard) return fetch ? squidMoneyTarget : squidBoardTarget;
            if (fetch || harbor.HoldFull) return squidMooringTarget;
            return squidWaters.GiantAvailable ? squidWaters.GiantMarker : ShoalTarget();
        }

        /// <summary>Restoranda ilk tur: pişir, masaya götür, hesabı topla.</summary>
        private void RestaurantGoal(out string key, out string text, out Transform target)
        {
            RestaurantTable held = restaurant.HeldTable;
            if (held != null)
            {
                key = "dish-serve";
                text = "Take the plate to the table";
                target = held.Marker;
            }
            else if (harbor.MoneyOf(FishKind.Dish) > 0)
            {
                key = "dish-collect";
                text = "Collect the restaurant money";
                target = restaurantMoneyTarget;
            }
            else if (restaurant.NextCookable() != null)
            {
                key = "dish-cook";
                text = "Cook at the kitchen window";
                target = kitchenTarget;
            }
            else
            {
                key = "dish-wait";
                text = "Guests are on their way to the terrace";
                target = null;
            }
        }

        /// <summary>Restoran yükseltmesi için altın biriktirirken gidilecek yer.</summary>
        private Transform RestaurantWorkTarget(int price)
        {
            RestaurantTable vip = VipTable();
            if (vip != null && restaurant.Holds(vip)) return vip.Marker;
            RestaurantTable held = restaurant.HeldTable;
            if (held != null) return held.Marker;
            if (vip != null) return rowboat.Aboard ? squidMooringTarget : kitchenTarget;
            int waiting = harbor.MoneyOf(FishKind.Dish);
            bool collects = !harbor.Owns(UpgradeId.RestaurantCashier);
            if (collects && waiting > 0 && ((long)harbor.Gold + waiting >= price || waiting >= 500)) return restaurantMoneyTarget;
            if (restaurant.ReadyCount > 0 && !harbor.Owns(UpgradeId.Waiter)) return kitchenTarget;
            if (!harbor.Owns(UpgradeId.Chef) && restaurant.NextCookable() != null) return kitchenTarget;
            return null;
        }

        /// <summary>Sıradaki geliştirmeye en hızlı götüren yer.</summary>
        private Transform NextTarget(UpgradeId next, int price)
        {
            if (harbor.Gold >= price) return rowboat.Aboard ? squidMooringTarget : padTargets[(int)next];
            if (next > UpgradeId.Shipyard) return CraneWorkTarget();
            if (next > UpgradeId.SeasideRestaurant) return RestaurantWorkTarget(price);
            if (next >= UpgradeId.BiggerHold) return SquidWorkTarget(price);
            if (next >= UpgradeId.MoreTraps) return CrabWorkTarget(price);
            if (next >= UpgradeId.BassRod) return BassWorkTarget(price);

            bool collects = !harbor.Owns(UpgradeId.Cashier);
            int waiting = harbor.MoneyOf(FishKind.Sardine);
            if (collects && waiting > 0 && (harbor.Gold + waiting >= price || waiting >= 5))
                return moneyTarget;

            return WorkTarget();
        }

        /// <summary>Gemi parası biriktirirken: yük varsa tezgâhı, yoksa vinç.</summary>
        private Transform CraneWorkTarget()
        {
            if (rowboat.Aboard) return squidMooringTarget;
            if (harbor.CraneCarriedTotal > 0) return CraneCounter();
            return harbor.Capacity - harbor.Carried < 4 ? CarriedCounter() : craneTarget;
        }

        // Adayı tek turda dolaştıran sıra: sardalya, kalamar, yengeç, levrek.
        private Transform CraneCounter() => harbor.CraneCarried(FishKind.Sardine) > 0 ? counterTarget
            : harbor.CraneCarried(FishKind.Squid) > 0 ? squidCounterTarget
            : harbor.CraneCarried(FishKind.Crab) > 0 ? crabCounterTarget
            : bassCounterTarget;

        private Transform WorkTarget() => harbor.BasketFull ? counterTarget : fishingTarget;
    }
}
