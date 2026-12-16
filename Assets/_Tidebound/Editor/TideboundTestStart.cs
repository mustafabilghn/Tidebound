using UnityEditor;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Deneme kolaylığı (yalnızca editör; sahneyi, ayarları ve kayıtlı oyunu değiştirmez): bir başlangıç işaretliyken
    /// Play'e basınca o bölgeye kadar her şey alınmış olarak başlanır ve balıkçı oraya konur.
    /// </summary>
    [InitializeOnLoad]
    internal static class TideboundTestStart
    {
        private enum Place
        {
            None,
            CrabCove,
            SquidWaters,
            Restaurant,
            Shipyard,
            Island,
            Dive,
            Submarine,
            AllFish
        }

        private const string Key = HarborSave.TestStartKey;
        private const string DeleteSaveMenu = "Tidebound/Kayıtlı Oyunu Sil";
        private const string CrabMenu = "Tidebound/Test - Yengeç Koyu'ndan Başla";
        private const string SquidMenu = "Tidebound/Test - Kalamar Sularından Başla";
        private const string RestaurantMenu = "Tidebound/Test - Restorandan Başla";
        private const string ShipyardMenu = "Tidebound/Test - Tersaneden Başla";
        private const string IslandMenu = "Tidebound/Test - Ufuk Adası'ndan Başla (Akvaryum)";
        private const string DiveMenu = "Tidebound/Test - Dalıştaki Tüm Balıklar Yakalanmış (Ufuk Adası)";
        private const string SubMenu = "Tidebound/Test - Denizaltıdan Başla";
        private const string AllFishMenu = "Tidebound/Test - Tüm Balıklar Bulunmuş, Denizaltı Hazır (Ufuk Adası)";
        private const string GoldMenu = "Tidebound/Test - 10k Altın Ekle (Play'de)";
        private const string BigGoldMenu = "Tidebound/Test - 100k Altın Ekle (Play'de)";
        private const string MillionMenu = "Tidebound/Test - 1M Altın Ekle (Play'de)";
        private const string NightMenu = "Tidebound/Test - Geceye Geç (Play'de)";
        // Restoran denemesinde mutfak boş tezgâhla başlamasın.
        private const int StartingStock = 12;

        private static bool skipped;
        private static double muteUntil;

        static TideboundTestStart() => EditorApplication.playModeStateChanged += OnPlayMode;

        private static Place Selected
        {
            get => (Place)EditorPrefs.GetInt(Key, 0);
            set => EditorPrefs.SetInt(Key, (int)value);
        }

        private static void Toggle(Place place) => Selected = Selected == place ? Place.None : place;

        private static bool Show(string menu, Place place)
        {
            Menu.SetChecked(menu, Selected == place);
            return !EditorApplication.isPlaying;
        }

        [MenuItem(CrabMenu, priority = 40)]
        private static void ToggleCrab() => Toggle(Place.CrabCove);

        [MenuItem(CrabMenu, true)]
        private static bool ShowCrab() => Show(CrabMenu, Place.CrabCove);

        [MenuItem(SquidMenu, priority = 41)]
        private static void ToggleSquid() => Toggle(Place.SquidWaters);

        [MenuItem(SquidMenu, true)]
        private static bool ShowSquid() => Show(SquidMenu, Place.SquidWaters);

        [MenuItem(RestaurantMenu, priority = 42)]
        private static void ToggleRestaurant() => Toggle(Place.Restaurant);

        [MenuItem(RestaurantMenu, true)]
        private static bool ShowRestaurant() => Show(RestaurantMenu, Place.Restaurant);

        [MenuItem(ShipyardMenu, priority = 43)]
        private static void ToggleShipyard() => Toggle(Place.Shipyard);

        [MenuItem(ShipyardMenu, true)]
        private static bool ShowShipyard() => Show(ShipyardMenu, Place.Shipyard);

        [MenuItem(IslandMenu, priority = 44)]
        private static void ToggleIsland() => Toggle(Place.Island);

        [MenuItem(IslandMenu, true)]
        private static bool ShowIsland() => Show(IslandMenu, Place.Island);

        [MenuItem(DiveMenu, priority = 45)]
        private static void ToggleDive() => Toggle(Place.Dive);

        [MenuItem(DiveMenu, true)]
        private static bool ShowDive() => Show(DiveMenu, Place.Dive);

        [MenuItem(SubMenu, priority = 46)]
        private static void ToggleSub() => Toggle(Place.Submarine);

        [MenuItem(SubMenu, true)]
        private static bool ShowSub() => Show(SubMenu, Place.Submarine);

        [MenuItem(AllFishMenu, priority = 47)]
        private static void ToggleAllFish() => Toggle(Place.AllFish);

        [MenuItem(AllFishMenu, true)]
        private static bool ShowAllFish() => Show(AllFishMenu, Place.AllFish);

        [MenuItem(GoldMenu, priority = 60)]
        private static void AddGold()
        {
            var harbor = Object.FindFirstObjectByType<Harbor>();
            if (harbor != null) harbor.AddBonus(10000);
        }

        [MenuItem(BigGoldMenu, priority = 60)]
        private static void AddBigGold()
        {
            var harbor = Object.FindFirstObjectByType<Harbor>();
            if (harbor != null) harbor.AddBonus(100000);
        }

        [MenuItem(MillionMenu, priority = 60)]
        private static void AddMillion()
        {
            var harbor = Object.FindFirstObjectByType<Harbor>();
            if (harbor != null) harbor.AddBonus(1000000);
        }

        [MenuItem(NightMenu, priority = 61)]
        private static void JumpToNight()
        {
            var cycle = Object.FindFirstObjectByType<DayNightCycle>();
            // Döngünün gece başı.
            if (cycle != null) cycle.Show(0.62f);
        }

        [MenuItem(GoldMenu, true)]
        [MenuItem(BigGoldMenu, true)]
        [MenuItem(MillionMenu, true)]
        [MenuItem(NightMenu, true)]
        private static bool WhilePlaying() => EditorApplication.isPlaying;

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && Selected != Place.None)
            {
                skipped = false;
                EditorApplication.update += Step;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode) Finish();
        }

        [MenuItem(DeleteSaveMenu, priority = 80)]
        private static void DeleteSave()
        {
            PlayerPrefs.DeleteKey(HarborSave.Key);
            PlayerPrefs.Save();
            Debug.Log("Tidebound: kayıtlı oyun silindi.");
        }

        [MenuItem(DeleteSaveMenu, true)]
        private static bool WhileStopped() => !EditorApplication.isPlaying;

        private static void Step()
        {
            // Bütün nesnelerin Start'ı çalışmış olsun.
            if (!EditorApplication.isPlaying || Time.frameCount < 3) return;

            var harbor = Object.FindFirstObjectByType<Harbor>();
            var progression = Object.FindFirstObjectByType<HarborProgression>();
            var player = Object.FindFirstObjectByType<HarborPlayer>();
            var area = Object.FindFirstObjectByType<WalkArea>();
            if (harbor == null || progression == null || player == null || area == null)
            {
                Finish();
                return;
            }

            Place place = Selected;
            if (!skipped)
            {
                skipped = true;
                // Satın alma sesleri aynı anda çalmasın.
                AudioListener.volume = 0f;
                muteUntil = EditorApplication.timeSinceStartup + 1.5;
                if (place == Place.Island || place == Place.Dive || place == Place.Submarine || place == Place.AllFish)
                {
                    harbor.TestSkipTo(UpgradeId.ShipFunnel);
                    var journal = Object.FindFirstObjectByType<HarborJournal>();
                    if (journal != null)
                    {
                        journal.TestDiscover();
                        if (place == Place.Dive) journal.TestDiscoverDive();
                        if (place == Place.AllFish) journal.TestDiscoverAll();
                    }
                }
                else if (place == Place.Shipyard)
                {
                    harbor.TestSkipTo(UpgradeId.QuickWaiter);
                    harbor.AddBonus(harbor.Config.shipyardPrice);
                }
                else if (place == Place.Restaurant)
                {
                    harbor.TestSkipTo(UpgradeId.SeasideRestaurant);
                    harbor.AddBonus(harbor.Config.chefPrice);
                    foreach (FishKind kind in new[] { FishKind.Sardine, FishKind.Bass, FishKind.Crab, FishKind.Squid })
                        harbor.AddToCounter(kind, StartingStock);
                }
                else if (place == Place.SquidWaters)
                {
                    harbor.TestSkipTo(UpgradeId.SquidWaters);
                    harbor.AddBonus(harbor.Config.biggerHoldPrice);
                }
                else
                {
                    harbor.TestSkipTo(UpgradeId.CrabCove);
                    harbor.AddBonus(harbor.Config.moreTrapsPrice);
                }

                progression.RestoreHorizon();
                Debug.Log("Tidebound: deneme başlangıcı açık (" + place + "); Tidebound menüsünden kapatılır.");
            }

            if (EditorApplication.timeSinceStartup < muteUntil) return;
            AudioListener.volume = 1f;

            // Ufuk adasında gemi bitince oyuncu adanın iskelesine konur.
            if (place == Place.Island || place == Place.Dive || place == Place.Submarine || place == Place.AllFish)
            {
                var steamer = Object.FindFirstObjectByType<SteamerBuild>();
                var voyage = Object.FindFirstObjectByType<ShipVoyage>();
                if (steamer == null || voyage == null)
                {
                    Finish();
                    return;
                }

                if (!steamer.Sailable) return;
                voyage.TestArriveOnIsland();
                if (place == Place.Dive)
                {
                    var aquarium = Object.FindFirstObjectByType<Aquarium>();
                    if (aquarium != null) aquarium.TestOwnHall();
                    // İlk tank (Coral Reef 40k) hemen alınabilsin: gelir ilk tank açılınca başlar.
                    harbor.AddBonus(50000);
                    // Dalış iskelesinin ortası, halkanın hemen gerisi.
                    player.transform.position = new Vector3(28.5f, 0.62f, 31.4f + TideboundSceneBuilder.HorizonShift);
                }
                else if (place == Place.Submarine || place == Place.AllFish)
                {
                    var aquarium = Object.FindFirstObjectByType<Aquarium>();
                    if (aquarium != null) aquarium.TestOwnSub();
                    // Bütün türler bulunmuş: sıradaki tanklar yalnız parayla alınır.
                    if (place == Place.AllFish) harbor.AddBonus(100000);
                    // Denizaltı iskelesinin ortası, halkanın hemen gerisi.
                    player.transform.position = new Vector3(-1.8f, 0.62f, 31.4f + TideboundSceneBuilder.HorizonShift);
                }

                var islandView = Object.FindFirstObjectByType<HarborCamera>();
                if (islandView != null) islandView.Snap();
                Finish();
                return;
            }

            // Balıkçı ancak bölge döşenince oraya konabilir.
            bool open = place == Place.Restaurant || place == Place.Shipyard ? area.RestaurantOpen
                : place == Place.SquidWaters ? area.SquidOpen
                : area.CrabOpen;
            if (!open) return;
            player.transform.position = place == Place.Shipyard ? new Vector3(3.9f, 0.62f, -0.6f)
                : place == Place.Restaurant ? new Vector3(-7f, 0.62f, 0.7f)
                : place == Place.SquidWaters ? new Vector3(-3.9f, 0.62f, 11.3f)
                : new Vector3(-18.4f, 0.62f, 3.4f);
            var view = Object.FindFirstObjectByType<HarborCamera>();
            if (view != null) view.Snap();
            Finish();
        }

        private static void Finish()
        {
            EditorApplication.update -= Step;
            AudioListener.volume = 1f;
        }
    }
}
