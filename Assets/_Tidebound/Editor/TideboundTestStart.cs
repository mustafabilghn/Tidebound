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
            AllFish,
            Finale,
            Section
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
        private const string FinaleMenu = "Tidebound/Test - Finalden Hemen Önce (Son Satın Alma)";
        private const string FinalePlayMenu = "Tidebound/Test - Final Kutlamasını Oynat (Play'de)";
        private const string GoldMenu = "Tidebound/Test - 10k Altın Ekle (Play'de)";
        private const string BigGoldMenu = "Tidebound/Test - 100k Altın Ekle (Play'de)";
        private const string MillionMenu = "Tidebound/Test - 1M Altın Ekle (Play'de)";
        private const string NightMenu = "Tidebound/Test - Geceye Geç (Play'de)";
        // Satış sırasıyla (bkz. Aquarium.TestStartFrom): her biri o satıştan hemen önce başlar.
        private const string SectionMenu = "Tidebound/Akvaryum Bölümünden Başla/";
        private const string Section0 = SectionMenu + "1 - Coral Reef Tank'tan Başla";
        private const string Section1 = SectionMenu + "2 - Open Sea Tank'tan Başla";
        private const string Section2 = SectionMenu + "3 - Tropical Lagoon'dan Başla";
        private const string Section3 = SectionMenu + "4 - Sea Bass Cove'dan Başla";
        private const string Section4 = SectionMenu + "5 - Ray Touch Tank'tan Başla";
        private const string Section5 = SectionMenu + "6 - Rock Pool'dan Başla";
        private const string Section6 = SectionMenu + "7 - Coastal Pool'dan Başla";
        private const string Section7 = SectionMenu + "8 - Night Waters'tan Başla";
        private const string Section8 = SectionMenu + "9 - Jellyfish Sanctum'dan Başla";
        private const string Section9 = SectionMenu + "10 - Lighthouse Lamp'tan Başla";
        private const string Section10 = SectionMenu + "11 - Denizaltı Satışından Başla";
        private const string Section11 = SectionMenu + "12 - Lighthouse Lens'ten Başla";
        private const string Section12 = SectionMenu + "13 - Midnight Waters'tan Başla";
        private const string Section13 = SectionMenu + "14 - The Trench'ten Başla";
        private const string Section14 = SectionMenu + "15 - Grand Beacon'dan Başla";
        private const string Section15 = SectionMenu + "16 - Deep Sea Abyss'ten Başla";
        private const string Section16 = SectionMenu + "17 - Grand Oceanarium'dan Başla";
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

        [MenuItem(FinaleMenu, priority = 48)]
        private static void ToggleFinale() => Toggle(Place.Finale);

        [MenuItem(FinaleMenu, true)]
        private static bool ShowFinale() => Show(FinaleMenu, Place.Finale);

        // ---------------------------------------------------------------- Akvaryumda bölüm bölüm başlama

        [MenuItem(Section0, priority = 20)]
        private static void ToggleSection0() => ToggleSection(0);

        [MenuItem(Section1, priority = 21)]
        private static void ToggleSection1() => ToggleSection(1);

        [MenuItem(Section2, priority = 22)]
        private static void ToggleSection2() => ToggleSection(2);

        [MenuItem(Section3, priority = 23)]
        private static void ToggleSection3() => ToggleSection(3);

        [MenuItem(Section4, priority = 24)]
        private static void ToggleSection4() => ToggleSection(4);

        [MenuItem(Section5, priority = 25)]
        private static void ToggleSection5() => ToggleSection(5);

        [MenuItem(Section6, priority = 26)]
        private static void ToggleSection6() => ToggleSection(6);

        [MenuItem(Section7, priority = 27)]
        private static void ToggleSection7() => ToggleSection(7);

        [MenuItem(Section8, priority = 28)]
        private static void ToggleSection8() => ToggleSection(8);

        [MenuItem(Section9, priority = 29)]
        private static void ToggleSection9() => ToggleSection(9);

        [MenuItem(Section10, priority = 30)]
        private static void ToggleSection10() => ToggleSection(10);

        [MenuItem(Section11, priority = 31)]
        private static void ToggleSection11() => ToggleSection(11);

        [MenuItem(Section12, priority = 32)]
        private static void ToggleSection12() => ToggleSection(12);

        [MenuItem(Section13, priority = 33)]
        private static void ToggleSection13() => ToggleSection(13);

        [MenuItem(Section14, priority = 34)]
        private static void ToggleSection14() => ToggleSection(14);

        [MenuItem(Section15, priority = 35)]
        private static void ToggleSection15() => ToggleSection(15);

        [MenuItem(Section16, priority = 36)]
        private static void ToggleSection16() => ToggleSection(16);

        [MenuItem(Section0, true)]
        [MenuItem(Section1, true)]
        [MenuItem(Section2, true)]
        [MenuItem(Section3, true)]
        [MenuItem(Section4, true)]
        [MenuItem(Section5, true)]
        [MenuItem(Section6, true)]
        [MenuItem(Section7, true)]
        [MenuItem(Section8, true)]
        [MenuItem(Section9, true)]
        [MenuItem(Section10, true)]
        [MenuItem(Section11, true)]
        [MenuItem(Section12, true)]
        [MenuItem(Section13, true)]
        [MenuItem(Section14, true)]
        [MenuItem(Section15, true)]
        [MenuItem(Section16, true)]
        private static bool ShowSections()
        {
            string[] menus =
            {
                Section0, Section1, Section2, Section3, Section4, Section5, Section6, Section7, Section8,
                Section9, Section10, Section11, Section12, Section13, Section14, Section15, Section16
            };
            for (int i = 0; i < menus.Length; i++) Menu.SetChecked(menus[i], Selected == Place.Section && SectionIndex == i);
            return !EditorApplication.isPlaying;
        }

        private static int SectionIndex
        {
            get => EditorPrefs.GetInt(Key + ".Section", 0);
            set => EditorPrefs.SetInt(Key + ".Section", value);
        }

        private static void ToggleSection(int index)
        {
            Selected = Selected == Place.Section && SectionIndex == index ? Place.None : Place.Section;
            SectionIndex = index;
        }

        [MenuItem(FinalePlayMenu, priority = 62)]
        private static void PlayFinale()
        {
            var finale = Object.FindFirstObjectByType<FinaleShow>();
            if (finale != null) finale.Play();
        }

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
        [MenuItem(FinalePlayMenu, true)]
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
                if (OnIsland(place))
                {
                    harbor.TestSkipTo(UpgradeId.ShipFunnel);
                    var journal = Object.FindFirstObjectByType<HarborJournal>();
                    if (journal != null)
                    {
                        journal.TestDiscover();
                        if (place == Place.Dive) journal.TestDiscoverDive();
                        if (place == Place.AllFish || place == Place.Finale) journal.TestDiscoverAll();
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
            RestoreVolume();

            // Ufuk adasında gemi bitince oyuncu adanın iskelesine konur.
            if (OnIsland(place))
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
                else if (place == Place.Section)
                {
                    var aquarium = Object.FindFirstObjectByType<Aquarium>();
                    if (aquarium != null)
                    {
                        (Vector3 pad, int price) = aquarium.TestStartFrom(SectionIndex);
                        // Sıradaki satış hemen alınabilsin.
                        harbor.AddBonus(price);
                        // Noktanın hemen güneyi: halkanın dışı, aynı katta.
                        player.Dismount(new Vector3(pad.x, 0.62f, pad.z - 1.2f));
                    }
                }
                else if (place == Place.Finale)
                {
                    var aquarium = Object.FindFirstObjectByType<Aquarium>();
                    if (aquarium != null)
                    {
                        // Son satış (Grand Oceanarium): alınınca final gelir.
                        (Vector3 pad, int price) = aquarium.TestStartFrom(Aquarium.SaleSteps - 1);
                        harbor.AddBonus(price);
                        // Noktanın iki adım güneyi.
                        player.Dismount(new Vector3(pad.x, 0.62f, pad.z - 2.2f));
                    }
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

        private static bool OnIsland(Place place) => place == Place.Island || place == Place.Dive || place == Place.Submarine
            || place == Place.AllFish || place == Place.Finale || place == Place.Section;

        private static void Finish()
        {
            EditorApplication.update -= Step;
            RestoreVolume();
        }

        // Deneme başlarken kısılan ses, oyuncunun ayarına döner.
        private static void RestoreVolume()
        {
            GameSettings.Load();
            AudioListener.volume = GameSettings.Master;
        }
    }
}
