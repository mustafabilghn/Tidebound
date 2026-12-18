using UnityEngine;

namespace Tidebound
{
    /// <summary>Prototipin bütün ayarlanabilir sayıları.</summary>
    [CreateAssetMenu(menuName = "Tidebound/Liman Ayarları", fileName = "HarborConfig")]
    public sealed class HarborConfig : ScriptableObject
    {
        [Header("Oyuncu")]
        [Tooltip("Oyun başındaki yürüme hızı.")]
        [Min(0.5f)] public float startMoveSpeed = 3.5f;
        [Tooltip("Hızlı Çizmeler alındıktan sonraki yürüme hızı.")]
        [Min(0.5f)] public float moveSpeed = 4.8f;
        [Min(90f)] public float turnSpeed = 720f;
        [Min(0.1f)] public float playerRadius = 0.35f;

        [Header("Balık tutma ve taşıma")]
        [Tooltip("Balık başına saniye.")]
        [Min(0.3f)] public float fishSeconds = 1.5f;
        [Tooltip("Gelişmiş Balıkçılık Ağı alındıktan sonra.")]
        [Min(0.3f)] public float netFishSeconds = 1f;
        [Min(1)] public int basketCapacity = 5;
        [Tooltip("Büyük Sepet alındıktan sonra.")]
        [Min(1)] public int bigBasketCapacity = 8;
        [Tooltip("Tezgâha bırakırken iki balık arası süre.")]
        [Min(0.02f)] public float transferSeconds = 0.09f;

        [Header("Satış")]
        [Min(1)] public int goldPerFish = 1;
        [Tooltip("İlk müşterinin iskeleye vardığı an (oyun başından itibaren sn).")]
        [Min(3f)] public float firstCustomerArrival = 11f;
        [Tooltip("İki müşteri teknesinin iskeleye varışı arasındaki en kısa süre (sn).")]
        [Min(1f)] public float customerMinInterval = 13f;
        [Tooltip("İki müşteri teknesinin iskeleye varışı arasındaki en uzun süre (sn).")]
        [Min(1f)] public float customerMaxInterval = 15f;

        [Header("Müşteri alımı: tezgâhtakinden fazla olmayan rastgele miktar (iki balıkta da)")]
        [Tooltip("Müşterinin tezgâhtaki her şeyi alma olasılığı.")]
        [Range(0f, 1f)] public float buyAllChance = 0.25f;
        [Tooltip("Hepsini almadığında en az tezgâhın bu oranını alır; üst sınır tamamıdır.")]
        [Range(0f, 1f)] public float smallestBuyShare = 0.2f;
        [Tooltip("Kalamar müşterisi için: hepsini alma olasılığı (tezgâh boş kalmasın diye daha düşük).")]
        [Range(0f, 1f)] public float squidBuyAllChance = 0.1f;
        [Tooltip("Kalamar müşterisi için: hepsini almadığında en az tezgâhın bu oranı (0 = en az 1 balık).")]
        [Range(0f, 1f)] public float squidSmallestBuyShare = 0f;

        [Header("Balık günlüğü")]
        [Tooltip("Her yakalamada, o sayfada henüz bulunmamış nadir türlerden birini bulma olasılığı (başlangıç).")]
        [Range(0f, 1f)] public float rareFindChance = 0.0002f;
        [Tooltip("O sayfada nadir bulunamayan her yakalama için olasılığa eklenen pay (şans birikimi).")]
        [Range(0f, 0.01f)] public float rareFindPity = 0.000005f;
        [Tooltip("Birikimle bile aşılmayan en yüksek bulma olasılığı.")]
        [Range(0f, 1f)] public float rareFindMax = 0.0015f;
        [Tooltip("Sayfa başına çarpan (Pier, Sea Bass, Crab, Squid): o bölgede dakikada az balık yakalandığı için çarpan büyüktür.")]
        public float[] rareFindScale = { 1f, 1f, 2f, 1.5f };
        [Tooltip("Tür ödülleri, SpeciesId sırasıyla (sayfa başına 4: başlangıç balığı 0, sonra üç nadir tür).")]
        public int[] speciesReward =
        {
            0, 100, 150, 200,
            0, 100, 350, 400,
            0, 700, 800, 900,
            0, 400, 1300, 1800,
            2000, 2200, 2400, 2700, 3000, 3400, 4000, 4300, 4600, 5000,
            // Derin deniz (yeni türlerin ödülleri geçicidir).
            3600, 4800, 5000, 5400, 6000, 6500,
            5200, 5600, 6000, 6400, 6800, 7200, 7600, 8000,
            8400, 8800, 9200, 9600, 10000, 11000
        };

        [Header("Müşteri teknesi")]
        [Min(1f)] public float customerArriveSeconds = 4.2f;
        [Min(1f)] public float customerLeaveSeconds = 3.8f;
        [Tooltip("Yanaştıktan sonra alışverişten önceki kısa bekleme.")]
        [Min(0f)] public float customerSettleSeconds = 0.6f;
        [Tooltip("Tezgâh boşsa müşterinin cezasız ayrılmadan önce beklediği süre.")]
        [Min(0f)] public float emptyCounterWaitSeconds = 6f;

        [Header("Geliştirmeler (sırayla açılır)")]
        [Min(0)] public int basketPrice = 8;
        [Min(0)] public int netPrice = 14;
        [Min(0)] public int bootsPrice = 18;
        [Min(0)] public int cashierPrice = 22;
        [Min(0)] public int boatPrice = 35;
        [Min(0)] public int boatNetPrice = 45;
        [Min(0)] public int boatEnginePrice = 60;
        [Min(0)] public int levrekPierPrice = 90;
        [Tooltip("Satın alma noktasında beklenmesi gereken süre.")]
        [Min(0.1f)] public float purchaseHoldSeconds = 1f;

        [Header("Otomatik balıkçı teknesi")]
        [Min(1)] public int boatCatch = 6;
        [Tooltip("Büyük Tekne Ağı alındıktan sonra.")]
        [Min(1)] public int bigBoatCatch = 12;
        [Tooltip("Limandan av alanına (ve geri) yolculuk süresi.")]
        [Min(1f)] public float boatSailSeconds = 6.5f;
        [Min(1f)] public float boatFishSeconds = 6f;
        [Tooltip("Güçlü Motor alındıktan sonra.")]
        [Min(1f)] public float fastBoatSailSeconds = 4f;
        [Tooltip("Güçlü Motor alındıktan sonra (motorlu vinç ağı daha çabuk toplar).")]
        [Min(1f)] public float fastBoatFishSeconds = 4f;
        [Min(0.5f)] public float boatUnloadSeconds = 1.2f;

        [Header("Levrek Koyu")]
        [Tooltip("Levrek başına saniye.")]
        [Min(0.3f)] public float bassFishSeconds = 2f;
        [Min(1)] public int bassGold = 4;
        [Tooltip("Sürü bu kadar balıktan sonra başka yere kayar.")]
        [Min(1)] public int bassCatchesPerSpot = 4;
        [Tooltip("Sürünün yeni yerine yüzme süresi.")]
        [Min(0.2f)] public float schoolMoveSeconds = 1.5f;
        [Tooltip("İskele açıldıktan sonra ilk levrek alıcısının varışı (sn).")]
        [Min(3f)] public float bassFirstCustomer = 12f;
        [Min(1f)] public float bassMinInterval = 13f;
        [Min(1f)] public float bassMaxInterval = 16f;
        [Header("Levrek Koyu yükseltmeleri (sırayla)")]
        [Min(0)] public int bassRodPrice = 60;
        [Tooltip("Çift Olta alındıktan sonra levrek başına saniye.")]
        [Min(0.3f)] public float bassRodSeconds = 1.4f;
        [Min(0)] public int bassBaitPrice = 110;
        [Tooltip("Yem Sepeti alındıktan sonra sürü bu kadar balıkta bir kayar.")]
        [Min(1)] public int bassBaitCatchesPerSpot = 8;
        [Min(0)] public int bassCashierPrice = 170;
        [Min(0)] public int goldenBassPrice = 200;
        [Min(0)] public int bassBoatPrice = 250;
        [Tooltip("Levrek teknesinin seferde getirdiği balık.")]
        [Min(1)] public int bassBoatCatch = 3;
        [Min(1f)] public float bassBoatSailSeconds = 5.5f;
        [Min(1f)] public float bassBoatFishSeconds = 5.5f;
        [Min(0)] public int bassBoatNetPrice = 320;
        [Tooltip("Bigger Bass Net alındıktan sonra levrek teknesinin seferde getirdiği balık.")]
        [Min(1)] public int bigBassBoatCatch = 6;
        [Min(0)] public int bassBoatEnginePrice = 400;
        [Tooltip("Powerful Bass Engine alındıktan sonra.")]
        [Min(1f)] public float fastBassBoatSailSeconds = 3.5f;
        [Tooltip("Powerful Bass Engine alındıktan sonra.")]
        [Min(1f)] public float fastBassBoatFishSeconds = 3.5f;

        [Header("Altın Levrek: sürüde ara sıra parlayan levrek; o sırada halkada tutulan balık ek altın verir")]
        [Min(1)] public int goldenBassGold = 30;
        [Tooltip("Yükseltme alındıktan sonra ilk altın levreğin gelişi (sn).")]
        [Min(1f)] public float goldenBassFirstDelay = 5f;
        [Tooltip("Gidip sonraki gelişine kadar en kısa süre (sn).")]
        [Min(1f)] public float goldenBassMinWait = 18f;
        [Min(1f)] public float goldenBassMaxWait = 30f;
        [Tooltip("Yakalanmazsa sürüde kaldığı süre (sn).")]
        [Min(3f)] public float goldenBassStaySeconds = 13f;

        [Header("Yengeç Koyu: tuzak bırak, dolsun, çek, tezgâha götür")]
        [Min(0)] public int crabCovePrice = 650;
        [Min(1)] public int crabGold = 8;
        [Tooltip("Tuzağı bırakmak için halkada beklenen süre (sn).")]
        [Min(0.2f)] public float trapDropSeconds = 0.8f;
        [Tooltip("Dolan tuzağı çekmek için halkada beklenen süre (sn).")]
        [Min(0.2f)] public float trapHaulSeconds = 1f;
        [Tooltip("Suya bırakılan tuzağın dolma süresi (sn).")]
        [Min(1f)] public float trapSoakSeconds = 12f;
        [Tooltip("Tasty Bait alındıktan sonra.")]
        [Min(1f)] public float baitedTrapSeconds = 7f;
        [Tooltip("Dolu bir tuzaktaki yengeç.")]
        [Min(1)] public int trapCatch = 2;
        [Tooltip("Bigger Traps alındıktan sonra.")]
        [Min(1)] public int bigTrapCatch = 4;
        [Tooltip("Koy açıldıktan sonra ilk yengeç alıcısının varışı (sn).")]
        [Min(3f)] public float crabFirstCustomer = 16f;
        [Min(1f)] public float crabMinInterval = 13f;
        [Min(1f)] public float crabMaxInterval = 16f;
        [Min(0)] public int moreTrapsPrice = 300;
        [Min(0)] public int tastyBaitPrice = 380;
        [Min(0)] public int biggerTrapsPrice = 500;
        [Min(0)] public int crabCashierPrice = 600;
        [Min(0)] public int crabHelperPrice = 750;
        [Tooltip("Yardımcının yürüme hızı.")]
        [Min(0.5f)] public float helperSpeed = 2.4f;
        [Tooltip("Yardımcının bir tuzakla uğraşma süresi (sn).")]
        [Min(0.2f)] public float helperWorkSeconds = 11f;
        [Tooltip("Pack Basket alındıktan sonra sepet.")]
        [Min(1)] public int packBasketCapacity = 16;
        [Min(0)] public int packBasketPrice = 450;
        [Min(0)] public int helperCratePrice = 850;
        [Tooltip("Bigger Crate ile yardımcının bir tuzaktan getirdiği yengeç bu kadarla çarpılır.")]
        [Min(1f)] public float helperCrateYield = 1.25f;
        [Min(0)] public int quickHelperPrice = 1000;
        [Tooltip("Quick Helper alındıktan sonra.")]
        [Min(0.5f)] public float quickHelperSpeed = 3.4f;
        [Min(0.2f)] public float quickHelperWorkSeconds = 8f;

        [Header("Kalamar Suları: kayıkla açıl, sürünün üstünde dur, ambarı doldur, iskeleye dön")]
        [Min(0)] public int squidWatersPrice = 1500;
        [Min(1)] public int squidGold = 20;
        [Tooltip("Kayığın hızı.")]
        [Min(0.5f)] public float rowSpeed = 3.8f;
        [Tooltip("Faster Oars alındıktan sonra.")]
        [Min(0.5f)] public float fastRowSpeed = 5.2f;
        [Min(1)] public int holdCapacity = 8;
        [Tooltip("Bigger Hold alındıktan sonra.")]
        [Min(1)] public int bigHoldCapacity = 14;
        [Tooltip("Gündüz bir kalamarı toplama süresi (sn).")]
        [Min(0.1f)] public float scoopSeconds = 0.85f;
        [Tooltip("Gece (sn).")]
        [Min(0.1f)] public float nightScoopSeconds = 0.5f;
        [Tooltip("Bright Lantern alındıktan sonra toplama süresi bu kadarla çarpılır.")]
        [Range(0.2f, 1f)] public float lanternScoopFactor = 0.65f;
        [Tooltip("Gündüz bir sürüdeki kalamar.")]
        [Min(1)] public int shoalSize = 6;
        [Min(1)] public int nightShoalSize = 8;
        [Tooltip("Biten sürünün başka yerde yeniden belirme süresi (sn).")]
        [Min(0.5f)] public float shoalReturnSeconds = 5f;
        [Tooltip("İskele halkasında binmek ve bağlama halkasında inmek için beklenen süre (sn).")]
        [Min(0.2f)] public float boardSeconds = 0.7f;
        [Tooltip("Koy açıldıktan sonra ilk kalamar alıcısının varışı (sn).")]
        [Min(3f)] public float squidFirstCustomer = 20f;
        [Min(1f)] public float squidMinInterval = 12f;
        [Min(1f)] public float squidMaxInterval = 15f;
        [Min(0)] public int biggerHoldPrice = 1100;
        [Min(0)] public int fasterOarsPrice = 1500;
        [Min(0)] public int brightLanternPrice = 1900;
        [Min(0)] public int squidCashierPrice = 2300;
        [Min(0)] public int deckhandPrice = 2800;

        [Header("Dev kalamar: yalnızca gece")]
        [Min(1)] public int giantSquidGold = 170;
        [Min(0.5f)] public float giantScoopSeconds = 2.2f;
        [Tooltip("Gece başladıktan sonra ilk gelişi (sn).")]
        [Min(1f)] public float giantFirstDelay = 10f;
        [Min(1f)] public float giantMinWait = 18f;
        [Min(1f)] public float giantMaxWait = 28f;
        [Min(3f)] public float giantStaySeconds = 18f;

        [Header("Deckhand: ikinci kayık")]
        [Min(1)] public int deckhandHold = 8;
        [Min(0.5f)] public float deckhandSpeed = 2.8f;
        [Min(0.2f)] public float deckhandScoopSeconds = 5f;
        [Min(0)] public int deckhandNetPrice = 3200;
        [Min(0)] public int deckhandMotorPrice = 3500;
        [Tooltip("Deckhand's Net alındıktan sonra.")]
        [Min(1)] public int bigDeckhandHold = 16;
        [Tooltip("Deckhand's Net ile bir atışta toplanan kalamar.")]
        [Min(1)] public int netScoopCatch = 2;
        [Tooltip("Outboard Motor alındıktan sonra.")]
        [Min(0.5f)] public float fastDeckhandSpeed = 4f;
        [Min(0.2f)] public float fastDeckhandScoopSeconds = 4f;
        [Tooltip("Gece tayfanın atış süresi bu kadarla çarpılır (oyuncunun gece hızına yakın).")]
        [Range(0.2f, 1f)] public float deckhandNightFactor = 0.6f;

        [Header("Sahil Restoranı: konuk gelir, pişir, masaya götür, hesabı topla")]
        [Min(0)] public int restaurantPrice = 5500;
        [Tooltip("Yemek fiyatları, malzemesine göre.")]
        [Min(1)] public int sardineDishGold = 25;
        [Min(1)] public int bassDishGold = 55;
        [Min(1)] public int crabDishGold = 85;
        [Min(1)] public int squidDishGold = 120;
        [Tooltip("Oyuncunun mutfakta bir yemeği pişirme süresi (sn).")]
        [Min(0.2f)] public float cookSeconds = 3.5f;
        [Tooltip("Aşçının bir yemeği pişirme süresi (sn).")]
        [Min(0.2f)] public float chefCookSeconds = 0.8f;
        [Tooltip("Oyuncunun aynı anda taşıyabildiği tabak.")]
        [Min(1)] public int plateLimit = 2;
        [Min(0.5f)] public float guestWalkSpeed = 2.4f;
        [Min(0.5f)] public float eatSeconds = 4.5f;
        [Tooltip("Siparişi pişirilmeyen konuğun beklediği süre (sn); sonra cezasız gider.")]
        [Min(5f)] public float guestPatienceSeconds = 45f;
        [Tooltip("Terasa yeni konuk (başta üç kişilik grup) gelme aralığı (sn).")]
        [Min(1f)] public float guestInterval = 17f;
        [Tooltip("More Tables alınana kadar turist teknesinden bir seferde gelen konuk sayısı.")]
        [Min(1)] public int startGuestGroup = 3;
        [Tooltip("Gruptaki konukların birbirinin ardından gelme aralığı (sn).")]
        [Min(0.2f)] public float groupGapSeconds = 1.2f;
        [Tooltip("More Tables alındıktan sonra.")]
        [Min(1f)] public float tablesGuestInterval = 4f;
        [Tooltip("Terrace Lights alındıktan sonra.")]
        [Min(1f)] public float fullTerraceGuestInterval = 2.6f;
        [Tooltip("Teras açıldıktan sonra ilk konuğun gelme süresi (sn).")]
        [Min(0f)] public float firstGuestDelay = 3f;
        [Tooltip("Kalkan konuktan sonra masanın yeniden hazır olma süresi (sn).")]
        [Min(0f)] public float tableClearSeconds = 1.5f;
        [Min(0.5f)] public float waiterSpeed = 1.5f;
        [Tooltip("Quick Waiter alındıktan sonra.")]
        [Min(0.5f)] public float quickWaiterSpeed = 2.2f;
        [Min(0)] public int chefPrice = 3500;
        [Min(0)] public int moreTablesPrice = 4200;
        [Min(0)] public int restaurantCashierPrice = 5500;
        [Min(0)] public int terraceLightsPrice = 5000;
        [Min(0)] public int waiterPrice = 6000;
        [Min(0)] public int vipGuestsPrice = 6500;
        [Min(0)] public int waiterTrayPrice = 7000;
        [Min(0)] public int quickWaiterPrice = 7500;

        [Header("VIP konuk: VIP Guests yükseltmesinden sonra ara sıra gelir, yemeğini yalnız oyuncu pişirip götürür")]
        [Min(0)] public int vipGold = 1000;
        [Tooltip("İki VIP gelişi arasındaki süre (sn).")]
        [Min(5f)] public float vipInterval = 40f;
        [Tooltip("Yemeği pişirilmeye başlanmazsa VIP bu kadar bekleyip gider (sn).")]
        [Min(5f)] public float vipPatienceSeconds = 30f;
        [Tooltip("VIP Guests alındıktan sonra ilk VIP'e kadar (sn).")]
        [Min(0f)] public float vipFirstDelay = 8f;

        [Header("Tersane ve vapur: restoran zinciri bitince, parça parça")]
        [Min(0)] public int shipyardPrice = 13000;
        [Min(0)] public int shipHullPrice = 11000;
        [Min(0)] public int shipCabinPrice = 18000;
        [Min(0)] public int shipFunnelPrice = 25000;

        [Header("Ağlı vinç (tersane)")]
        [Tooltip("Vinçle tutulan balık tezgâhına bırakılınca ödenen altın. Bu evre restorandan fazla kazandırmalı.")]
        [Min(0)] public int craneSardineGold = 60;
        [Min(0)] public int craneBassGold = 120;
        [Min(0)] public int craneCrabGold = 180;
        [Min(0)] public int craneSquidGold = 240;
        [Tooltip("Ağı çekmek için E'ye kesintisiz basılması gereken süre.")]
        [Min(0.5f)] public float craneHaulSeconds = 3f;

        [Header("Akvaryum (ufuk adası): salon, tanklar ve her tür ayrı satın alınır; ziyaretçi biletleri gelir")]
        [Tooltip("Akvaryum salonu: havuz ve bilet masası. Tanklar tek tek satın alınır.")]
        [Min(0)] public int aquariumHallPrice = 500000;
        [Tooltip("Tank fiyatları, nokta numarasıyla: 0 Coral Reef, 1 Sea Bass, 2 Rock Pool, 3 Night Waters, 4 Deep Sea Abyss, 5 Grand Oceanarium (en pahalısı, bedava olamaz), 6 Open Sea, 7 Lagoon, 8 Ray, 9 Coastal, 10 Jellyfish, 11 Midnight, 12 Trench. Listede olmayan ya da 0 olan tank sırası gelince bedava açılır.")]
        public int[] aquariumTankPrices = { 40000, 120000, 180000, 240000, 1800000, 4000000, 60000, 90000, 150000, 210000, 270000, 600000, 1000000 };
        [Tooltip("Türün sergi değeri, SpeciesId sırasıyla: balık satılmaz, günlükteki tür tanka bedava girer; bilet geliri bu değerden hesaplanır.")]
        public int[] aquariumFishPrices =
        {
            0, 25000, 35000, 45000,
            55000, 65000, 75000, 85000,
            95000, 110000, 125000, 140000,
            160000, 180000, 200000, 220000,
            230000, 240000, 250000, 270000, 300000, 320000, 350000, 375000, 400000, 430000,
            // Derin deniz (geçici fiyatlar): alacakaranlık, gece yarısı, dip.
            450000, 650000, 800000, 850000, 900000, 1000000,
            500000, 520000, 560000, 600000, 640000, 680000, 720000, 760000,
            700000, 750000, 800000, 850000, 950000, 1100000
        };
        [Tooltip("Salon açılınca dakikada gelen bilet altını (sergilenen balıklar bunun üstüne ekler).")]
        [Min(0f)] public float aquariumBaseIncome = 10000f;
        [Tooltip("Her sergilenen türün dakikada eklediği gelir, fiyatının bu oranı kadardır.")]
        [Min(0f)] public float aquariumFishIncome = 0.02f;
        [Tooltip("Ziyaretçi sayısı: salon açılınca dakikada kaç kişi gelir.")]
        [Min(0.1f)] public float aquariumBaseVisitors = 4f;
        [Tooltip("Sergilenen her tür dakikadaki ziyaretçi sayısını bu kadar artırır.")]
        [Min(0f)] public float aquariumFishVisitors = 0.4f;
        [Tooltip("Satın alınan her tank (ve açılan havuz) dakikadaki ziyaretçi sayısını bu kadar artırır.")]
        [Min(0f)] public float aquariumTankVisitors = 1f;
        [Tooltip("Bilet masasında en fazla bu kadar dakikalık gelir birikir; sonra oyuncu uğrayıp toplamalı.")]
        [Min(1f)] public float aquariumPileMinutes = 10f;
        [Tooltip("Adada gomulu hazineden cikan altin: tam olarak salonu kurmaya yeter.")]
        [Min(0)] public int aquariumTreasureGold = 500000;
        [Tooltip("Dive Missions ödülü, tablosunda ödülü 0 olan türler için yedek: istenen balık başına sabit altın.")]
        [Min(0)] public int missionFishReward = 4000;
        [Min(0)] public int missionDeepFishReward = 25000;
        [Tooltip("Görev ödülü, akvaryumun bu kadar dakikada kazandığı bilet gelirinin altına düşmez (balık ödülleri azsa bu verilir).")]
        [Min(0f)] public float missionRewardFloorMinutes = 0.5f;
        [Tooltip("Ödüllü reklam düğmeleri görünür. CrazyGames Basic Launch sürümünde reklam yoktur: kapatıp sahneyi yeniden kurun.")]
        public bool adsEnabled = true;
        [Tooltip("Reklamla bedelsiz alımlar arasındaki bekleme (sn, oyun süresi).")]
        [Min(0f)] public float skipAdCooldownSeconds = 600f;
        [Tooltip("Yeni oyunda ilk bedelsiz alım teklifine kadar geçen süre (sn).")]
        [Min(0f)] public float skipAdFirstSeconds = 180f;
        [Tooltip("Dive Missions ödülü, SpeciesId sırasıyla: istenen o türden her balık için altın (zor tür daha çok öder). 0 ise yukarıdaki yedek değer. Ev suları türleri siparişe girmez.")]
        public int[] missionSpeciesReward =
        {
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
            // Açık deniz (dalış): kolaydan zora.
            4000, 4000, 3000, 3000, 5000, 3000, 3000, 2000, 5000, 6000,
            // Derin deniz ödülleri dalış ödüllerinin beş katıdır: denizaltı bölgesi görevleri bu yüzden gerçek bir gelir kaynağıdır.
            // Alacakaranlık: Shark, Sunfish, Oarfish, Hammerhead, Coelacanth, Sperm Whale.
            40000, 30000, 30000, 40000, 30000, 50000,
            // Gece yarısı: Anglerfish, Viperfish, Nautilus, Gulper Eel, Vampire Squid, Barreleye, Frilled Shark, Goblin Shark.
            30000, 25000, 30000, 25000, 25000, 25000, 40000, 40000,
            // Dip: Giant Isopod, Tripod Fish, Dumbo Octopus, Blobfish, Chimaera, Spider Crab.
            25000, 25000, 25000, 25000, 30000, 25000
        };

        /// <summary>Dive Missions'ta istenen bir balığın ödülü.</summary>
        public int MissionRewardOf(int species, bool deep)
        {
            int own = species >= 0 && species < missionSpeciesReward.Length ? missionSpeciesReward[species] : 0;
            return own > 0 ? own : deep ? missionDeepFishReward : missionFishReward;
        }
        [Tooltip("Denizaltı tek seferde satın alınır; iskele, gövde, kubbe ve motor ardından sırayla kurulur.")]
        [Min(0)] public int submarinePrice = 500000;
        [Tooltip("Deniz feneri: kademe kademe fiyatlar (lamba, mercek, büyük fener). Night Waters açılınca satışa çıkar.")]
        public int[] lighthousePrices = { 400000, 550000, 1200000 };
        [Tooltip("O kademede ziyaretçi ve gelirin toplam artış oranı (0,2 = %20 fazla).")]
        public float[] lighthouseBonus = { 0.2f, 0.4f, 0.7f };

        [Header("Dalış dükkânı: dalıcının ve denizaltının yükseltmeleri (seviye seviye)")]
        public int[] diverUpgradePrices = { 10000, 30000, 80000 };
        public int[] subUpgradePrices = { 50000, 150000, 350000 };
        [Min(0)] public int sonarPrice = 150000;
        [Tooltip("Görev ödülünü reklamla iki alış arasında geçmesi gereken oyun süresi (saniye).")]
        [Min(0f)] public float missionAdCooldownSeconds = 300f;

        [Header("Ufuk")]
        [Tooltip("Levrek Koyu açıldıktan en az bu kadar sonra (ve ilk levrek parası toplanınca) uzaktaki ada gösterilir.")]
        [Min(1f)] public float horizonDelaySeconds = 12f;
    }
}
