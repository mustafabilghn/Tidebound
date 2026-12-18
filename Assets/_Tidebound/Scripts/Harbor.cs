using System;
using UnityEngine;

namespace Tidebound
{
    public enum FishKind
    {
        Sardine,
        /// <summary>Levrek: Levrek Koyu'nda tutulur, daha pahalıdır.</summary>
        Bass,
        /// <summary>Yengeç: Yengeç Koyu'nda tuzakla yakalanır.</summary>
        Crab,
        /// <summary>Kalamar: kayıkla açık suda toplanır; sepete değil kayığın ambarına girer.</summary>
        Squid,
        /// <summary>Restoran hesabı: yalnızca para yığını ve kasiyeri için.</summary>
        Dish,
        /// <summary>Akvaryum biletleri: yalnızca para yığını için; kasiyeri yoktur, oyuncu yürüyerek toplar.</summary>
        Tickets
    }

    /// <summary>Geliştirmeler bu sırayla açılır.</summary>
    public enum UpgradeId
    {
        Basket,
        Net,
        /// <summary>Hızlı Çizmeler: yavaş başlayan balıkçı hızlanır.</summary>
        Boots,
        Cashier,
        Boat,
        BoatNet,
        BoatEngine,
        LevrekPier,
        /// <summary>Çift Olta: levrek daha çabuk gelir.</summary>
        BassRod,
        /// <summary>Yem Sepeti: sürü daha geç kayar.</summary>
        BassBait,
        BassCashier,
        /// <summary>Altın Levrek: sürüde ara sıra çok değerli bir levrek belirir.</summary>
        GoldenBass,
        BassBoat,
        /// <summary>Levrek teknesi seferde daha çok levrek getirir.</summary>
        BassBoatNet,
        /// <summary>Levrek teknesi daha çabuk avlanır, seferi kısalır.</summary>
        BassBoatEngine,
        /// <summary>Yengeç Koyu: tuzaklar, yengeç tezgâhı ve alıcıları.</summary>
        CrabCove,
        /// <summary>İki tuzak daha.</summary>
        MoreTraps,
        /// <summary>Tuzaklar daha çabuk dolar.</summary>
        TastyBait,
        /// <summary>Sırt küfesi: sepet iki kat balık alır ve görünüşü değişir.</summary>
        PackBasket,
        /// <summary>Her tuzaktan daha çok yengeç çıkar.</summary>
        BiggerTraps,
        CrabCashier,
        /// <summary>Yardımcı tuzakları çekip tezgâha taşır.</summary>
        CrabHelper,
        /// <summary>Yardımcı büyük kasayla her tuzaktan daha çok yengeç getirir ve iki tuzak taşır.</summary>
        HelperCrate,
        /// <summary>Yardımcı daha hızlı yürür ve çalışır.</summary>
        QuickHelper,
        /// <summary>Kalamar Suları: iskele, kayık, tezgâh ve alıcılar.</summary>
        SquidWaters,
        /// <summary>Kayık daha çok kalamar taşır.</summary>
        BiggerHold,
        /// <summary>Kayık hızlanır.</summary>
        FasterOars,
        /// <summary>Kalamar daha hızlı toplanır.</summary>
        BrightLantern,
        SquidCashier,
        /// <summary>İkinci bir kayık kendi başına avlanır.</summary>
        Deckhand,
        /// <summary>Tayfa seferde daha çok kalamar getirir.</summary>
        DeckhandNet,
        /// <summary>Tayfanın kayığına motor: daha hızlı gider ve toplar.</summary>
        DeckhandMotor,
        /// <summary>Sahil restoranı: teras, masalar, mutfak ve turist teknesi.</summary>
        SeasideRestaurant,
        /// <summary>Aşçı yemekleri kendi pişirir.</summary>
        Chef,
        /// <summary>Üç masa daha; konuk akını artar.</summary>
        MoreTables,
        /// <summary>Süslü teras: konuklar daha sık gelir.</summary>
        TerraceLights,
        RestaurantCashier,
        /// <summary>Garson tabakları masaya götürür.</summary>
        Waiter,
        /// <summary>VIP konuklar gelmeye başlar; yemeklerini yalnız oyuncu pişirip götürür.</summary>
        VipGuests,
        /// <summary>Garson iki tabak birden taşır.</summary>
        WaiterTray,
        /// <summary>Garson daha hızlı yürür.</summary>
        QuickWaiter,
        /// <summary>Tersane: iskele, vinç ve geminin kaburgaları.</summary>
        Shipyard,
        ShipHull,
        ShipCabin,
        /// <summary>Baca: vapur biter, ışıkları yanar.</summary>
        ShipFunnel
    }

    /// <summary>
    /// Limanın tek doğruluk kaynağı. Her balık türü aynı yoldan geçer: oyuncunun sepeti (sardalyada otomatik tekne
    /// de) → o türün satış tezgâhı → müşteri → para yığını → altın. Sepet ve altın ortaktır.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Harbor : MonoBehaviour
    {
        private const int UpgradeCount = 45;
        private const int KindCount = 6;

        [SerializeField] private HarborConfig config;

        private readonly bool[] owned = new bool[UpgradeCount];
        private readonly int[] carried = new int[KindCount];
        private readonly int[] stock = new int[KindCount];
        private readonly int[] money = new int[KindCount];
        private readonly int[] caught = new int[KindCount];
        private readonly int[] delivered = new int[KindCount];
        private readonly int[] collected = new int[KindCount];
        // Vinçle tutulup hâlâ sepette duran, tezgâhına götürülecek balıklar (FishKind sırası, kalamar dâhil).
        private readonly int[] haul = new int[KindCount];
        // Tezgâhta satılmayı bekleyen vinç balığı: alıcı önce bunu alır ve pahalı öder.
        private readonly int[] premium = new int[KindCount];

        public HarborConfig Config => config;
        public int Gold { get; private set; }
        /// <summary>Oyuncunun sepetindeki bütün balıklar.</summary>
        public int Carried => carried[0] + carried[1] + carried[2] + CraneCarriedTotal;
        public int CarriedOf(FishKind kind) => carried[(int)kind];
        /// <summary>O türün satış tezgâhındaki balık (vinçten gelen dâhil).</summary>
        public int CounterOf(FishKind kind) => stock[(int)kind] + premium[(int)kind];
        /// <summary>Müşterilerin bıraktığı, henüz toplanmamış altın.</summary>
        public int MoneyOf(FishKind kind) => money[(int)kind];
        public int CaughtByHand(FishKind kind) => caught[(int)kind];
        public int DeliveredByHand(FishKind kind) => delivered[(int)kind];
        public int CollectedCount(FishKind kind) => collected[(int)kind];

        // ---------------------------------------------------------------- Ağlı vinç

        public int CraneCarried(FishKind kind) => haul[(int)kind];
        public int CraneCarriedTotal => haul[0] + haul[1] + haul[2] + haul[3];
        /// <summary>Alıcıların satın aldığı vinç balığı.</summary>
        public int CraneSold { get; private set; }
        /// <summary>Tezgâhlarda alıcı bekleyen vinç balığı.</summary>
        public int CraneOnStalls => premium[0] + premium[1] + premium[2] + premium[3];
        /// <summary>O türün vinç balığından bekleyen.</summary>
        public int CraneOnStall(FishKind kind) => premium[(int)kind];
        /// <summary>Vinçle tutulan balığın alıcıya satış fiyatı.</summary>
        public int CraneGold(FishKind kind) => kind == FishKind.Squid ? config.craneSquidGold
            : kind == FishKind.Crab ? config.craneCrabGold
            : kind == FishKind.Bass ? config.craneBassGold
            : config.craneSardineGold;

        public bool TryTakeFromCrane(FishKind kind, Vector3 at = default)
        {
            if (BasketFull) return false;
            haul[(int)kind]++;
            caught[(int)kind]++;
            Landed?.Invoke(kind, at);
            return true;
        }

        public bool TryDeliverCraneFish(FishKind kind)
        {
            if (haul[(int)kind] <= 0) return false;
            haul[(int)kind]--;
            premium[(int)kind]++;
            return true;
        }

        public float MoveSpeed => Owns(UpgradeId.Boots) ? config.moveSpeed : config.startMoveSpeed;
        public int Capacity => Owns(UpgradeId.PackBasket) ? config.packBasketCapacity
            : Owns(UpgradeId.Basket) ? config.bigBasketCapacity
            : config.basketCapacity;
        public bool BasketFull => Carried >= Capacity;
        public float CatchSeconds(FishKind kind) => kind == FishKind.Bass
            ? (Owns(UpgradeId.BassRod) ? config.bassRodSeconds : config.bassFishSeconds)
            : Owns(UpgradeId.Net) ? config.netFishSeconds : config.fishSeconds;
        public int GoldPer(FishKind kind) => kind == FishKind.Squid ? config.squidGold
            : kind == FishKind.Crab ? config.crabGold
            : kind == FishKind.Bass ? config.bassGold
            : config.goldPerFish;
        /// <summary>O türün parasını toplayan kasiyer yükseltmesi.</summary>
        public static UpgradeId CashierFor(FishKind kind) => kind == FishKind.Dish ? UpgradeId.RestaurantCashier
            : kind == FishKind.Squid ? UpgradeId.SquidCashier
            : kind == FishKind.Crab ? UpgradeId.CrabCashier
            : kind == FishKind.Bass ? UpgradeId.BassCashier
            : UpgradeId.Cashier;

        /// <summary>Terasa yeni konuk gelme aralığı: ek masalar, sonra süsler akını artırır.</summary>
        public float GuestInterval => Owns(UpgradeId.TerraceLights) ? config.fullTerraceGuestInterval
            : Owns(UpgradeId.MoreTables) ? config.tablesGuestInterval
            : config.guestInterval;

        /// <summary>Turist teknesinden bir seferde inen konuk: başta küçük grup, ek masalardan sonra tek tek.</summary>
        public int GuestGroup => Owns(UpgradeId.MoreTables) ? 1 : config.startGuestGroup;

        /// <summary>Garsonun bir seferde taşıdığı tabak.</summary>
        public int WaiterPlates => Owns(UpgradeId.WaiterTray) ? 2 : 1;
        public float WaiterSpeed => Owns(UpgradeId.QuickWaiter) ? config.quickWaiterSpeed : config.waiterSpeed;

        // ---------------------------------------------------------------- Kayık ve kalamar

        /// <summary>Oyuncunun kayığındaki kalamar; sepetten ayrıdır, iskelede doğrudan kalamar tezgâhına boşalır.</summary>
        public int Hold { get; private set; }
        public int HoldCapacity => Owns(UpgradeId.BiggerHold) ? config.bigHoldCapacity : config.holdCapacity;
        public bool HoldFull => Hold >= HoldCapacity;
        public float RowSpeed => Owns(UpgradeId.FasterOars) ? config.fastRowSpeed : config.rowSpeed;
        /// <summary>Bir kalamarı toplama süresi; gece daha kısadır.</summary>
        public float ScoopSeconds(bool night) => (night ? config.nightScoopSeconds : config.scoopSeconds) *
            (Owns(UpgradeId.BrightLantern) ? config.lanternScoopFactor : 1f);

        public bool TryScoop(Vector3 at = default)
        {
            if (HoldFull) return false;
            Hold++;
            caught[(int)FishKind.Squid]++;
            Landed?.Invoke(FishKind.Squid, at);
            return true;
        }

        /// <summary>Bir balık dünyada yakalandı (olta, tuzak, kayık, yardımcı); balık günlüğü buradan nadir tür arar.</summary>
        public event Action<FishKind, Vector3> Landed;

        /// <summary>Özel bir olay bir türü buldurdu (Altın Levrek, Dev Kalamar).</summary>
        public event Action<SpeciesId, Vector3> Special;

        public void FoundSpecial(SpeciesId id, Vector3 at) => Special?.Invoke(id, at);

        public bool TryUnloadHold()
        {
            if (Hold <= 0) return false;
            Hold--;
            stock[(int)FishKind.Squid]++;
            delivered[(int)FishKind.Squid]++;
            return true;
        }
        /// <summary>Yardımcının bir tuzaktan getirdiği yengeç; büyük kasayla artar.</summary>
        public int HelperHaul(int fromTrap) =>
            Owns(UpgradeId.HelperCrate) ? Mathf.RoundToInt(fromTrap * config.helperCrateYield) : fromTrap;
        /// <summary>Yardımcının tezgâha dönmeden boşalttığı tuzak.</summary>
        public int HelperHauls => Owns(UpgradeId.HelperCrate) ? 2 : 1;
        public float HelperSpeed => Owns(UpgradeId.QuickHelper) ? config.quickHelperSpeed : config.helperSpeed;
        public float HelperWorkSeconds =>
            Owns(UpgradeId.QuickHelper) ? config.quickHelperWorkSeconds : config.helperWorkSeconds;
        public int DeckhandHold => Owns(UpgradeId.DeckhandNet) ? config.bigDeckhandHold : config.deckhandHold;
        /// <summary>Tayfanın bir atışta topladığı kalamar.</summary>
        public int DeckhandPerScoop => Owns(UpgradeId.DeckhandNet) ? config.netScoopCatch : 1;
        public float DeckhandSpeed => Owns(UpgradeId.DeckhandMotor) ? config.fastDeckhandSpeed : config.deckhandSpeed;
        /// <summary>Tayfanın bir atış süresi; oyuncu gibi gece daha kısadır.</summary>
        public float DeckhandScoopSeconds(bool night) =>
            (Owns(UpgradeId.DeckhandMotor) ? config.fastDeckhandScoopSeconds : config.deckhandScoopSeconds) *
            (night ? config.deckhandNightFactor : 1f);

        public float TrapSoakSeconds => Owns(UpgradeId.TastyBait) ? config.baitedTrapSeconds : config.trapSoakSeconds;
        /// <summary>Dolan bir tuzaktaki yengeç.</summary>
        public int TrapCatch => Owns(UpgradeId.BiggerTraps) ? config.bigTrapCatch : config.trapCatch;
        /// <summary>Levrek sürüsü bu kadar balıktan sonra başka yere kayar.</summary>
        public int CatchesPerSpot => Owns(UpgradeId.BassBait) ? config.bassBaitCatchesPerSpot : config.bassCatchesPerSpot;
        public int BoatCatch => Owns(UpgradeId.BoatNet) ? config.bigBoatCatch : config.boatCatch;
        public float BoatSailSeconds => Owns(UpgradeId.BoatEngine) ? config.fastBoatSailSeconds : config.boatSailSeconds;
        public float BoatFishSeconds => Owns(UpgradeId.BoatEngine) ? config.fastBoatFishSeconds : config.boatFishSeconds;
        public int BassBoatCatch => Owns(UpgradeId.BassBoatNet) ? config.bigBassBoatCatch : config.bassBoatCatch;
        public float BassBoatSailSeconds =>
            Owns(UpgradeId.BassBoatEngine) ? config.fastBassBoatSailSeconds : config.bassBoatSailSeconds;
        public float BassBoatFishSeconds =>
            Owns(UpgradeId.BassBoatEngine) ? config.fastBassBoatFishSeconds : config.bassBoatFishSeconds;

        /// <summary>
        /// Yeni gelen müşterinin alacağı balık: tezgâhtakinden fazla olmayan rastgele bir miktar, bazen hepsi.
        /// Alım tezgâhla orantılı olduğu için stok durmadan yığılmaz.
        /// </summary>
        public int CustomerOrderSize(FishKind kind)
        {
            int available = CounterOf(kind);
            if (available <= 0) return 0;
            // Vinç balığı bekletilmez: gelen alıcı en az onların hepsini alır.
            int wanted = premium[(int)kind];
            bool squid = kind == FishKind.Squid;
            if (UnityEngine.Random.value < (squid ? config.squidBuyAllChance : config.buyAllChance)) return available;
            float share = squid ? config.squidSmallestBuyShare : config.smallestBuyShare;
            int least = Mathf.Max(1, Mathf.CeilToInt(available * share));
            return Mathf.Max(wanted, UnityEngine.Random.Range(least, available + 1));
        }

        /// <summary>Sıradaki geliştirme; hepsi alındıysa null.</summary>
        public UpgradeId? NextUpgrade
        {
            get
            {
                for (int i = 0; i < UpgradeCount; i++)
                    if (!owned[i]) return (UpgradeId)i;
                return null;
            }
        }

        public event Action<UpgradeId> Purchased;

        public bool Owns(UpgradeId id) => owned[(int)id];

        // ---------------------------------------------------------------- Kayıt

        /// <summary>Kayıt geri yüklenirken true: satın almalar sessizce ve hemen uygulanır.</summary>
        public bool Restoring { get; private set; }

        public void WriteTo(SaveData data)
        {
            data.gold = Gold;
            data.upgrades.Clear();
            for (int i = 0; i < UpgradeCount; i++)
                if (owned[i]) data.upgrades.Add(((UpgradeId)i).ToString());

            data.carried = (int[])carried.Clone();
            data.stock = (int[])stock.Clone();
            // Yüklenince oyuncu kıyıda başlar; kayıktaki kalamar tezgâha sayılır.
            data.stock[(int)FishKind.Squid] += Hold;
            data.money = (int[])money.Clone();
            data.caught = (int[])caught.Clone();
            data.delivered = (int[])delivered.Clone();
            data.collected = (int[])collected.Clone();
            data.haul = (int[])haul.Clone();
            data.premium = (int[])premium.Clone();
            data.craneSold = CraneSold;
        }

        public void Restore(SaveData data)
        {
            Gold = Mathf.Max(0, data.gold);
            Read(data.carried, carried);
            Read(data.stock, stock);
            Read(data.money, money);
            Read(data.caught, caught);
            Read(data.delivered, delivered);
            Read(data.collected, collected);
            Read(data.haul, haul);
            Read(data.premium, premium);
            CraneSold = Mathf.Max(0, data.craneSold);

            Restoring = true;
            try
            {
                for (int i = 0; i < UpgradeCount; i++)
                {
                    UpgradeId id = (UpgradeId)i;
                    if (owned[i] || !data.upgrades.Contains(id.ToString())) continue;
                    owned[i] = true;
                    Purchased?.Invoke(id);
                }
            }
            finally
            {
                Restoring = false;
            }
        }

        private static void Read(int[] from, int[] to)
        {
            for (int i = 0; i < to.Length; i++) to[i] = from != null && i < from.Length ? Mathf.Max(0, from[i]) : 0;
        }

        public float NextCustomerInterval(FishKind kind)
        {
            float shortest = kind == FishKind.Squid ? config.squidMinInterval
                : kind == FishKind.Crab ? config.crabMinInterval
                : kind == FishKind.Bass ? config.bassMinInterval : config.customerMinInterval;
            float longest = kind == FishKind.Squid ? config.squidMaxInterval
                : kind == FishKind.Crab ? config.crabMaxInterval
                : kind == FishKind.Bass ? config.bassMaxInterval : config.customerMaxInterval;
            return UnityEngine.Random.Range(shortest, Mathf.Max(shortest, longest));
        }

        /// <summary>İlk alıcının varışı: oyun (veya o koy) açıldıktan sonra saniye.</summary>
        public float FirstCustomer(FishKind kind) => kind == FishKind.Squid ? config.squidFirstCustomer
            : kind == FishKind.Crab ? config.crabFirstCustomer
            : kind == FishKind.Bass ? config.bassFirstCustomer : config.firstCustomerArrival;

        public bool TryCatchFish(FishKind kind, Vector3 at = default)
        {
            if (BasketFull) return false;
            carried[(int)kind]++;
            caught[(int)kind]++;
            Landed?.Invoke(kind, at);
            return true;
        }

        public bool TryDeliverToCounter(FishKind kind)
        {
            if (carried[(int)kind] <= 0) return false;
            carried[(int)kind]--;
            stock[(int)kind]++;
            delivered[(int)kind]++;
            return true;
        }

        public void AddToCounter(FishKind kind, int count, Vector3 at = default)
        {
            count = Mathf.Max(0, count);
            stock[(int)kind] += count;
            for (int i = 0; i < count; i++) Landed?.Invoke(kind, at);
        }

        /// <summary>Müşteri tezgâhtan bir balık alır, önce vinçten geleni; <paramref name="gold"/> o balığın fiyatı.</summary>
        public bool TrySellFish(FishKind kind, out int gold)
        {
            int i = (int)kind;
            gold = 0;
            if (premium[i] > 0)
            {
                premium[i]--;
                CraneSold++;
                gold = CraneGold(kind);
                return true;
            }

            if (stock[i] <= 0) return false;
            stock[i]--;
            gold = GoldPer(kind);
            return true;
        }

        /// <summary>Müşteri satın aldığı balıkların parasını bırakır.</summary>
        public void LeavePayment(FishKind kind, int gold) => money[(int)kind] += Mathf.Max(0, gold);

        /// <param name="most">En çok bu kadarı alınır (altın tepesi parça parça toplanır).</param>
        public int CollectMoney(FishKind kind, int most = int.MaxValue)
        {
            int gold = Mathf.Min(money[(int)kind], most);
            if (gold <= 0) return 0;
            money[(int)kind] -= gold;
            Gold += gold;
            // Toplama sayısı yığın bitince artar.
            if (money[(int)kind] == 0) collected[(int)kind]++;
            return gold;
        }

        /// <summary>Restoranda yemeğini bitiren konuk hesabı masanın para yığınına bırakır.</summary>
        public void LeaveBill(int gold) => money[(int)FishKind.Dish] += Mathf.Max(0, gold);

        /// <summary>Bir yemeğin fiyatı; malzemesine göre.</summary>
        public int DishGold(FishKind kind) => kind == FishKind.Squid ? config.squidDishGold
            : kind == FishKind.Crab ? config.crabDishGold
            : kind == FishKind.Bass ? config.bassDishGold
            : config.sardineDishGold;

        /// <summary>Satış dışı ödül (Altın Levrek): doğrudan altına eklenir.</summary>
        public void AddBonus(int gold) => Gold += Mathf.Max(0, gold);

        /// <summary>Sıralı geliştirme dışı bir harcama (akvaryum): altın yetiyorsa düşer.</summary>
        public bool TrySpend(int gold)
        {
            if (gold < 0 || Gold < gold) return false;
            Gold -= gold;
            return true;
        }

        public int PriceOf(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Basket: return config.basketPrice;
                case UpgradeId.Net: return config.netPrice;
                case UpgradeId.Boots: return config.bootsPrice;
                case UpgradeId.Cashier: return config.cashierPrice;
                case UpgradeId.Boat: return config.boatPrice;
                case UpgradeId.BoatNet: return config.boatNetPrice;
                case UpgradeId.BoatEngine: return config.boatEnginePrice;
                case UpgradeId.LevrekPier: return config.levrekPierPrice;
                case UpgradeId.BassRod: return config.bassRodPrice;
                case UpgradeId.BassBait: return config.bassBaitPrice;
                case UpgradeId.BassCashier: return config.bassCashierPrice;
                case UpgradeId.GoldenBass: return config.goldenBassPrice;
                case UpgradeId.BassBoat: return config.bassBoatPrice;
                case UpgradeId.BassBoatNet: return config.bassBoatNetPrice;
                case UpgradeId.BassBoatEngine: return config.bassBoatEnginePrice;
                case UpgradeId.CrabCove: return config.crabCovePrice;
                case UpgradeId.MoreTraps: return config.moreTrapsPrice;
                case UpgradeId.TastyBait: return config.tastyBaitPrice;
                case UpgradeId.BiggerTraps: return config.biggerTrapsPrice;
                case UpgradeId.CrabCashier: return config.crabCashierPrice;
                case UpgradeId.CrabHelper: return config.crabHelperPrice;
                case UpgradeId.PackBasket: return config.packBasketPrice;
                case UpgradeId.HelperCrate: return config.helperCratePrice;
                case UpgradeId.QuickHelper: return config.quickHelperPrice;
                case UpgradeId.SquidWaters: return config.squidWatersPrice;
                case UpgradeId.BiggerHold: return config.biggerHoldPrice;
                case UpgradeId.FasterOars: return config.fasterOarsPrice;
                case UpgradeId.BrightLantern: return config.brightLanternPrice;
                case UpgradeId.SquidCashier: return config.squidCashierPrice;
                case UpgradeId.Deckhand: return config.deckhandPrice;
                case UpgradeId.DeckhandNet: return config.deckhandNetPrice;
                case UpgradeId.DeckhandMotor: return config.deckhandMotorPrice;
                case UpgradeId.SeasideRestaurant: return config.restaurantPrice;
                case UpgradeId.MoreTables: return config.moreTablesPrice;
                case UpgradeId.Chef: return config.chefPrice;
                case UpgradeId.RestaurantCashier: return config.restaurantCashierPrice;
                case UpgradeId.Waiter: return config.waiterPrice;
                case UpgradeId.VipGuests: return config.vipGuestsPrice;
                case UpgradeId.WaiterTray: return config.waiterTrayPrice;
                case UpgradeId.QuickWaiter: return config.quickWaiterPrice;
                case UpgradeId.Shipyard: return config.shipyardPrice;
                case UpgradeId.ShipHull: return config.shipHullPrice;
                case UpgradeId.ShipCabin: return config.shipCabinPrice;
                case UpgradeId.ShipFunnel: return config.shipFunnelPrice;
                default: return config.terraceLightsPrice;
            }
        }

        public static string NameOf(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Basket: return "Big Basket";
                case UpgradeId.Net: return "Advanced Fishing Net";
                case UpgradeId.Boots: return "Speed Boots";
                case UpgradeId.Cashier: return "Cashier";
                case UpgradeId.Boat: return "Auto Fishing Boat";
                case UpgradeId.BoatNet: return "Bigger Boat Net";
                case UpgradeId.BoatEngine: return "Powerful Engine";
                case UpgradeId.LevrekPier: return "Sea Bass Cove";
                case UpgradeId.BassRod: return "Double Rod";
                case UpgradeId.BassBait: return "Bait Bucket";
                case UpgradeId.BassCashier: return "Sea Bass Cashier";
                case UpgradeId.GoldenBass: return "Golden Bass";
                case UpgradeId.BassBoat: return "Sea Bass Boat";
                case UpgradeId.BassBoatNet: return "Bigger Bass Net";
                case UpgradeId.BassBoatEngine: return "Powerful Bass Engine";
                case UpgradeId.CrabCove: return "Crab Cove";
                case UpgradeId.MoreTraps: return "More Traps";
                case UpgradeId.TastyBait: return "Tasty Bait";
                case UpgradeId.BiggerTraps: return "Bigger Traps";
                case UpgradeId.CrabCashier: return "Crab Cashier";
                case UpgradeId.CrabHelper: return "Crab Helper";
                case UpgradeId.PackBasket: return "Pack Basket";
                case UpgradeId.HelperCrate: return "Bigger Crate";
                case UpgradeId.QuickHelper: return "Quick Helper";
                case UpgradeId.SquidWaters: return "Squid Waters";
                case UpgradeId.BiggerHold: return "Bigger Hold";
                case UpgradeId.FasterOars: return "Faster Oars";
                case UpgradeId.BrightLantern: return "Bright Lantern";
                case UpgradeId.SquidCashier: return "Squid Cashier";
                case UpgradeId.Deckhand: return "Deckhand";
                case UpgradeId.DeckhandNet: return "Deckhand's Net";
                case UpgradeId.DeckhandMotor: return "Outboard Motor";
                case UpgradeId.SeasideRestaurant: return "Seaside Restaurant";
                case UpgradeId.MoreTables: return "More Tables";
                case UpgradeId.Chef: return "Chef";
                case UpgradeId.RestaurantCashier: return "Restaurant Cashier";
                case UpgradeId.Waiter: return "Waiter";
                case UpgradeId.VipGuests: return "VIP Guests";
                case UpgradeId.WaiterTray: return "Bigger Tray";
                case UpgradeId.QuickWaiter: return "Quick Waiter";
                case UpgradeId.Shipyard: return "Shipyard";
                case UpgradeId.ShipHull: return "Steamer Hull";
                case UpgradeId.ShipCabin: return "Steamer Cabin";
                case UpgradeId.ShipFunnel: return "Steamer Funnel";
                default: return "Terrace Lights";
            }
        }

        /// <summary>Sıradaki yükseltmeyi bedelsiz verir (ödüllü reklam). Sırada olmayan verilmez.</summary>
        public bool TryGrant(UpgradeId id)
        {
            if (NextUpgrade != id) return false;

            owned[(int)id] = true;
            Purchased?.Invoke(id);
            return true;
        }

        public bool TryPurchase(UpgradeId id)
        {
            int price = PriceOf(id);
            if (NextUpgrade != id || Gold < price) return false;

            Gold -= price;
            owned[(int)id] = true;
            Purchased?.Invoke(id);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Yalnızca editörde, deneme için: <paramref name="last"/> dahil o geliştirmeye kadar hepsini bedelsiz alır ve
        /// atlanan bölgelerin ilk tur adımlarını yapılmış sayar.
        /// </summary>
        public void TestSkipTo(UpgradeId last)
        {
            foreach (FishKind kind in new[] { FishKind.Sardine, FishKind.Bass, FishKind.Crab, FishKind.Squid })
                if ((kind != FishKind.Crab || last > UpgradeId.QuickHelper) && (kind != FishKind.Squid || last > UpgradeId.DeckhandMotor))
                    caught[(int)kind] = delivered[(int)kind] = collected[(int)kind] = 1;
            if (last > UpgradeId.SeasideRestaurant) collected[(int)FishKind.Dish] = 1;

            while (NextUpgrade.HasValue && NextUpgrade.Value <= last)
            {
                UpgradeId id = NextUpgrade.Value;
                owned[(int)id] = true;
                Purchased?.Invoke(id);
            }
        }
#endif
    }
}
