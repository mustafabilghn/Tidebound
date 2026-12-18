using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Tidebound_Prototype sahnesini sıfırdan kurar. Yalnızca Assets/_Tidebound altına yazar; açık olan diğer
    /// sahneleri kaydetmez, Build Settings'e dokunmaz.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        public const string ScenePath = HarborAssets.Root + "/Scenes/Tidebound_Prototype.unity";
        private const float DeckY = 0.62f;
        private const string NatureModels = "Assets/ThirdParty/KayKit/ForestNaturePack/Models/";

        private static readonly Color Sky = new Color(0.60f, 0.83f, 0.90f);
        private static readonly Vector2 HomeIsland = new Vector2(-8.2f, 2.2f);
        // Ufuk adasının feneri yanar mı: lamba camı, gece parıltısı ve dönen hüzme. Şimdilik hayır.
        private const float LighthouseScale = 2.8f;
        // Ufuk adasının iskelesinin yeri (adanın merkezi artık HorizonCenter).
        private static readonly Vector2 HorizonIsland = new Vector2(14.5f, 37f + HorizonShift);

        private readonly List<WalkArea.Blocker> blockers = new List<WalkArea.Blocker>();
        private HarborPalette p;
        private HarborUi ui;
        private Transform world;
        private Camera camera;
        private Light sunLight;
        private DayNightCycle cycle;
        private HarborCamera cameraRig;
        private Harbor harbor;
        private WalkArea walkArea;
        private HarborAudio sounds;
        private HarborEffects effects;
        private HarborHud hud;
        private Mesh fishMesh;
        private Material[] fishMaterials;
        private Material[] bassMaterials;
        private Mesh crabMesh;
        private Material[] crabMaterials;
        private Mesh squidMesh;
        private Material[] squidMaterials;
        private Mesh dropMesh;
        private Mesh flakeMesh;
        private Renderer[] playerSkin;

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sahne kurmadan önce Play modundan çıkın.");

            // Unity'de sahne kaydetmek, bellekte kaydedilmemiş duran diğer assetleri de diske yazar.
            List<string> unsaved = UnsavedAssetsOutside();
            if (unsaved.Count > 0)
                throw new InvalidOperationException(
                    "Kurulum yapılmadı: Tidebound dışında kaydedilmemiş assetler var ve sahne kaydı onları da yazardı. " +
                    "Önce bunları kaydedin veya geri alın:\n- " + string.Join("\n- ", unsaved));

            List<Scene> others = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(s => s.path != ScenePath).ToList();
            Scene previous = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyOpen = previous.IsValid() && previous.isLoaded;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            if (alreadyOpen) EditorSceneManager.CloseScene(previous, true);

            new TideboundSceneBuilder().Populate();

            HarborAssets.EnsureFolder(HarborAssets.Root + "/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Sahne kaydedilemedi: " + ScenePath);

            // Değişiklik içermeyen diğer sahneler kapatılır; kaydedilmemiş olanlara dokunulmaz.
            foreach (Scene other in others)
                if (other.IsValid() && other.isLoaded && !other.isDirty)
                    EditorSceneManager.CloseScene(other, true);

            return "Sahne kuruldu: " + ScenePath + "\n" + TideboundReferenceCheck.Run(scene);
        }

        private static List<string> UnsavedAssetsOutside()
        {
            string[] writable =
            {
                ".mat", ".asset", ".prefab", ".controller", ".overrideController", ".anim", ".physicMaterial",
                ".physicsMaterial2D", ".renderTexture", ".lighting", ".mixer", ".playable", ".spriteatlas"
            };
            return Resources.FindObjectsOfTypeAll<UnityEngine.Object>()
                .Where(o => EditorUtility.IsPersistent(o) && EditorUtility.IsDirty(o))
                .Select(AssetDatabase.GetAssetPath)
                .Where(path => path.StartsWith("ProjectSettings/") ||
                               path.StartsWith("Assets/") && !path.StartsWith(HarborAssets.Root + "/"))
                .Where(path => writable.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
                .Distinct()
                .ToList();
        }

        private void Populate()
        {
            p = new HarborPalette();
            ui = new HarborUi();
            HarborConfig config = HarborAssets.Config();
            BuildSharedMeshes();
            BuildLighting();
            BuildCamera();

            var systems = Empty("Liman", null);
            harbor = systems.AddComponent<Harbor>();
            Set(harbor, "config", config);
            walkArea = systems.AddComponent<WalkArea>();
            var audio = Empty("Sesler", systems.transform);
            audio.AddComponent<AudioSource>();
            sounds = audio.AddComponent<HarborAudio>();

            world = Empty("Dunya", null).transform;
            effects = BuildEffects();
            hud = BuildHud();
            BuildJournal();

            BuildOcean();
            BuildHomeIsland();
            BuildPier();
            BuildHorizon();
            BuildAmbience();

            HarborPlayer player = BuildPlayer(out FishingRig rig);
            FishStack basket = BuildBasket(player, out GameObject smallBasket, out GameObject bigBasket,
                out GameObject packBasket);
            FishStack counter = BuildCounter("SatisTezgahi", FishKind.Sardine, CounterPosition, p.Teal, p.FishBody,
                fishMaterials, "SalesCounter");
            BuildDropZone("TezgahaBirak", FishKind.Sardine, CounterDrop, player, basket, counter);
            GameObject cashier = BuildCashier("Kasiyer", CashierPosition, 190f, Townsfolk.Cashier, out Transform cashierPocket);
            Transform playerPocket = Empty("Cep", player.transform, new Vector3(0f, 1f, 0f)).transform;
            MoneyPile money = BuildMoney("ParaNoktasi", FishKind.Sardine, MoneyPosition, player, playerPocket, cashierPocket);
            FishingSpot spot = BuildFishing(player, rig, basket, out GameObject[] basicGear, out GameObject[] upgradedGear);
            CustomerBoatDirector sardineBuyers = BuildCustomerBoat("MusteriTeknesi", FishKind.Sardine, systems.transform, counter, money, new[]
            {
                new Vector3(27f, 0f, -12f), new Vector3(15f, 0f, -9f), new Vector3(8.9f, 0f, -4.6f), CustomerDock
            }, new[]
            {
                CustomerDock, new Vector3(8.2f, 0f, 4.0f), new Vector3(13.5f, 0f, 5.6f), new Vector3(28f, 0f, 3.5f)
            });
            AutoFishingBoat autoBoat = BuildAutoBoat("OtomatikTekne", FishKind.Sardine, BoatDock, Vector3.right, systems.transform,
                counter, new[]
                {
                    new Vector3(-14f, 0f, 40f), new Vector3(-5f, 0f, 22f), new Vector3(-0.2f, 0f, 10f),
                    new Vector3(-0.9f, 0f, 6f), BoatDock
                }, new[] { BoatDock, new Vector3(4.5f, 0f, 5.7f), new Vector3(8.0f, 0f, 7.8f), BoatGround }, new[]
                {
                    // Squid Dock'un doğusundan geçer.
                    BoatGround, new Vector3(7.2f, 0f, 13.4f), new Vector3(1.8f, 0f, 10.4f), new Vector3(-0.9f, 0f, 6.7f),
                    BoatDock
                }, out GameObject boatNetParts,
                out GameObject boatEngineParts);
            Transform[] pads = BuildPads(player);
            PierExpansion expansion = BuildExpansion();
            LevrekBay bay = BuildLevrekBay(systems.transform, player, rig, basket, playerPocket);
            PierExpansion crabPier = BuildCrabPier();
            CrabBay crabBay = BuildCrabCove(systems.transform, player, basket, playerPocket);
            PierExpansion squidPier = BuildSquidPier();
            SquidBay squidBay = BuildSquidWaters(systems.transform, player, playerPocket);
            // Koy yükseltme noktaları kendi koyu bitmeden görünmez. Yeni bir koyun kendisi ise açık yerden satın alınır.
            for (int i = (int)UpgradeId.BassRod; i < (int)UpgradeId.CrabCove; i++)
                Set(pads[i].GetComponent<UpgradePad>(), "gate", expansion);
            for (int i = (int)UpgradeId.MoreTraps; i < (int)UpgradeId.SquidWaters; i++)
                Set(pads[i].GetComponent<UpgradePad>(), "gate", crabPier);
            for (int i = (int)UpgradeId.BiggerHold; i < (int)UpgradeId.SeasideRestaurant; i++)
                Set(pads[i].GetComponent<UpgradePad>(), "gate", squidPier);
            PierExpansion terrace = BuildTerrace();
            DiningBay dining = BuildRestaurant(systems.transform, player, playerPocket);
            for (int i = (int)UpgradeId.SeasideRestaurant + 1; i <= (int)UpgradeId.QuickWaiter; i++)
                Set(pads[i].GetComponent<UpgradePad>(), "gate", terrace);
            PierExpansion shipyard = BuildShipyard();
            SteamerBuild steamer = BuildSteamer(shipyard);
            NetCrane crane = BuildNetCrane(shipyard.transform.Find("TersaneSusleri"), player, basket);
            ShipVoyage voyage = BuildVoyage(steamer, player, sardineBuyers);
            // Kalamar tezgâhı yaya olarak yalnız vinç kalamarı alır; halkası o zaman görünür.
            GameObject squidDrop = BuildDropZone("KalamarTezgahaBirak", FishKind.Squid, SquidDrop, player, basket,
                world.Find("KalamarTezgahi").GetComponent<FishStack>());
            Set(squidDrop.GetComponent<TransferZone>(), "hideWhenEmpty", true);
            for (int i = (int)UpgradeId.ShipHull; i <= (int)UpgradeId.ShipFunnel; i++)
                Set(pads[i].GetComponent<UpgradePad>(), "gate", shipyard);
            Aquarium aquarium = BuildAquarium(player, playerPocket);
            // Günlük akvaryumdan önce kurulur; derin sayfaların kilidi ona bakar.
            Set(journal, "aquarium", aquarium);
            GuideArrow arrow = BuildArrow(player.transform);
            BuildLife(player.transform);
            BuildNight(systems, player.transform);
            DiveZone dive = BuildDive(player, aquarium);
            SubZone deep = BuildSubmarine(player, aquarium);
            BuildOrders(aquarium, player, dive, deep);
            DiveShop shop = BuildShop(aquarium, player, dive, deep);
            BuildSettings();
            BuildFinale(aquarium, player);
            QuickUpgrade quick = BuildQuickUpgrade(aquarium, player);
            BuildSpotlight(aquarium, player);
            // Döngü gece ışıklarıyla birlikte kurulur.
            Set(squidBay.Waters, "cycle", cycle);
            BuildSoundscape(sounds.gameObject, player.transform);

            var progression = systems.AddComponent<HarborProgression>();
            BuildPlatformLink(systems);
            var save = systems.AddComponent<HarborSave>();
            Set(save, "harbor", harbor);
            Set(save, "progression", progression);
            Set(save, "journal", journal);
            Set(save, "aquarium", aquarium);
            Set(save, "cycle", cycle);
            Set(save, "shop", shop);
            Set(save, "quick", quick);
            Set(progression, "harbor", harbor);
            Set(progression, "hud", hud);
            Set(progression, "cameraRig", cameraRig);
            Set(progression, "sounds", sounds);
            Set(progression, "effects", effects);
            Set(progression, "walkArea", walkArea);
            Set(progression, "rig", rig);
            Set(progression, "fishingSpot", spot);
            Set(progression, "autoBoat", autoBoat);
            Set(progression, "expansion", expansion);
            Set(progression, "arrow", arrow);
            Set(progression, "journal", journal);
            Set(progression, "basicGear", basicGear);
            Set(progression, "upgradedGear", upgradedGear);

            Set(progression, "smallBasket", smallBasket);
            Set(progression, "bigBasket", bigBasket);
            Set(progression, "packBasket", packBasket);
            Set(progression, "helperCrate", crabBay.HelperCrate);
            Set(progression, "deckhandNetParts", squidBay.DeckhandNet);
            Set(progression, "deckhandMotorParts", squidBay.DeckhandMotor);
            Set(progression, "cashier", cashier);
            Set(progression, "boatNetParts", boatNetParts);
            Set(progression, "boatEngineParts", boatEngineParts);
            Set(progression, "pierLife", bay.Reveal);
            Set(progression, "bassSpot", bay.Spot);
            Set(progression, "bassBuyers", bay.Buyers);
            Set(progression, "baitParts", bay.BaitParts);
            Set(progression, "bassCashier", bay.Cashier);
            Set(progression, "bassBoat", bay.Boat);
            Set(progression, "bassBoatNetParts", bay.BoatNetParts);
            Set(progression, "bassBoatEngineParts", bay.BoatEngineParts);
            Set(progression, "goldenBass", bay.Golden);
            Set(progression, "playerSkin", playerSkin);
            Set(progression, "fastBootsMaterial", FishermanLook.FastBootsMaterial());
            Set(progression, "bassTarget", bay.SpotTarget);
            Set(progression, "bassCounterTarget", bay.CounterTarget);
            Set(progression, "bassMoneyTarget", bay.MoneyTarget);
            Set(progression, "crabExpansion", crabPier);
            Set(progression, "crabLife", crabBay.Reveal);
            Set(progression, "crabBuyers", crabBay.Buyers);
            Set(progression, "traps", crabBay.Traps);
            Set(progression, "trapTargets", crabBay.TrapTargets);
            Set(progression, "extraTraps", crabBay.ExtraTraps);
            Set(progression, "trapBait", crabBay.Bait);
            Set(progression, "crabCashier", crabBay.Cashier);
            Set(progression, "crabHelper", crabBay.Helper);
            Set(progression, "crabCounterTarget", crabBay.CounterTarget);
            Set(progression, "crabMoneyTarget", crabBay.MoneyTarget);
            Set(progression, "squidExpansion", squidPier);
            Set(progression, "squidLife", squidBay.Reveal);
            Set(progression, "squidBuyers", squidBay.Buyers);
            Set(progression, "rowboat", squidBay.Boat);
            Set(progression, "squidWaters", squidBay.Waters);
            Set(progression, "holdParts", squidBay.HoldParts);
            Set(progression, "oarParts", squidBay.OarParts);
            Set(progression, "squidCashier", squidBay.Cashier);
            Set(progression, "deckhand", squidBay.Deckhand);
            Set(progression, "squidBoardTarget", squidBay.BoardTarget);
            Set(progression, "squidMooringTarget", squidBay.MooringTarget);
            Set(progression, "squidMoneyTarget", squidBay.MoneyTarget);

            Transform targets = Empty("Hedefler", world).transform;
            Vector3 spotAt = spot.transform.position;
            Set(progression, "fishingTarget", Marker(targets, "Hedef_BalikNoktasi", new Vector3(spotAt.x, 3.3f, spotAt.z)));
            Set(progression, "counterTarget", Marker(targets, "Hedef_Tezgah", CounterDrop + Vector3.up * 2.7f));
            Set(progression, "moneyTarget", Marker(targets, "Hedef_Para", MoneyPosition + Vector3.up * 2.2f));
            Set(progression, "padTargets",
                pads.Select((pad, i) => Marker(targets, "Hedef_Nokta" + i, pad.position + Vector3.up * 4.2f)).ToArray());
            Set(progression, "expansionView", Marker(targets, "Bakis_YeniIskele", new Vector3(-4.6f, 0.6f, -7.6f)));
            Set(progression, "horizonView", Marker(targets, "Bakis_Ufuk", new Vector3(12.5f, 0.6f, 31.5f + HorizonShift)));
            Set(progression, "crabView", Marker(targets, "Bakis_YengecKoyu", new Vector3(-18.5f, 0.6f, 3.2f)));
            Set(progression, "squidView", Marker(targets, "Bakis_KalamarSulari", new Vector3(-4.5f, 0.6f, 13f)));
            Set(progression, "restaurantExpansion", terrace);
            Set(progression, "restaurantLife", dining.Reveal);
            Set(progression, "restaurant", dining.Kitchen);
            Set(progression, "tables", dining.Tables);
            Set(progression, "extraTables", dining.ExtraTables);
            Set(progression, "chef", dining.Chef);
            Set(progression, "waiter", dining.Waiter);
            Set(progression, "restaurantCashier", dining.Cashier);
            Set(progression, "terraceLights", dining.Lights);
            Set(progression, "kitchenCounter", dining.Counter);
            Set(progression, "kitchenTarget", dining.KitchenTarget);
            Set(progression, "restaurantMoneyTarget", dining.MoneyTarget);
            Set(progression, "restaurantView", Marker(targets, "Bakis_Restoran", new Vector3(-8.2f, 0.6f, -0.8f)));

            Set(progression, "shipyard", shipyard);
            Set(progression, "steamer", steamer);
            Set(progression, "crane", crane);
            Set(progression, "voyage", voyage);
            Set(progression, "aquarium", aquarium);
            Set(progression, "dive", dive);
            Set(progression, "deep", deep);
            Set(progression, "craneTarget", Marker(targets, "Hedef_Vinc", CraneSpot + Vector3.up * 2.7f));
            Set(progression, "squidCounterTarget", Marker(targets, "Hedef_KalamarTezgahi", SquidDrop + Vector3.up * 2.7f));
            Set(progression, "shipView", Marker(targets, "Bakis_Tersane", new Vector3(10f, 1f, -11.2f)));

            BuildHorizonWalking();
            ConfigureWalkArea();
            BuildAquariumPaths();
            Set(cameraRig, "target", player.transform);
            cameraRig.Snap();
            EditorUtility.SetDirty(walkArea);
        }

        private static Transform Marker(Transform parent, string name, Vector3 position) =>
            Empty(name, parent, position).transform;

        private void ConfigureWalkArea()
        {
            // Komşu bölgeler en az bir oyuncu çapı (0,7) kadar üst üste biner.
            walkArea.Configure(
                new[]
                {
                    new WalkArea.Zone(-10.8f, -0.6f, -5.0f, 2.9f), // ada
                    new WalkArea.Zone(-6.5f, -0.8f, -4.0f, 3.0f), // ada - iskele geçişi
                    new WalkArea.Zone(-5.0f, -1.6f, 6.0f, 3.2f), // ana iskele
                    new WalkArea.Zone(2.75f, -6.25f, 5.05f, -0.4f), // balık tutma iskelesi
                    // Ufuk adasına yalnız vapurla gidilir; alan her zaman açıktır.
                    HorizonZones[0],
                    HorizonZones[1]
                },
                new[]
                {
                    new WalkArea.Zone(-3.6f, -6.4f, -1.2f, -0.6f), // levrek iskelesine geçiş
                    new WalkArea.Zone(-8.65f, -9.85f, -1.2f, -5.45f), // Levrek Koyu güvertesi
                    new WalkArea.Zone(-3.6f, -12.45f, -1.2f, -8.9f) // güneydeki av ucu
                },
                new[]
                {
                    new WalkArea.Zone(-17.9f, 0.0f, -10.0f, 1.8f), // adadan batıya tahta yol
                    new WalkArea.Zone(-22.8f, -0.35f, -16.9f, 7.35f) // Yengeç Koyu güvertesi
                },
                new[]
                {
                    new WalkArea.Zone(-4.75f, 2.4f, -3.05f, 9.6f), // ana iskeleden kuzeye yol
                    new WalkArea.Zone(-8.7f, 8.75f, -2.9f, 13.15f) // Squid Dock güvertesi
                },
                new[]
                {
                    new WalkArea.Zone(-12.35f, -4.8f, -5.0f, 0.2f) // restoran terası
                },
                new[]
                {
                    new WalkArea.Zone(4.35f, -4.6f, 6.9f, -3.1f), // balık iskelesinden tersaneye geçiş
                    new WalkArea.Zone(5.35f, -10.3f, 6.9f, -3.1f), // güneye yol
                    new WalkArea.Zone(5.35f, -10.3f, 13f, -8.3f) // tersane güvertesi
                },
                blockers.ToArray());
        }

        private void Block(float x, float z, float radius) => blockers.Add(new WalkArea.Blocker(x, z, radius));

        // ---------------------------------------------------------------- Temel

        private void BuildSharedMeshes()
        {
            var fish = new MeshKit();
            Fish(fish, p, Vector3.zero, Quaternion.identity, 1f);
            fishMesh = HarborAssets.Save("Fish", fish.ToMesh("Fish"));
            fishMaterials = fish.Materials;
            bassMaterials = (Material[])fishMaterials.Clone();
            bassMaterials[0] = p.Levrek;

            var crab = new MeshKit();
            CatchCrab(crab, p, Vector3.zero, 1.15f);
            crabMesh = HarborAssets.Save("CatchCrab", crab.ToMesh("CatchCrab"));
            crabMaterials = crab.Materials;

            var squid = new MeshKit();
            CatchSquid(squid, p, Vector3.zero, 1.1f);
            squidMesh = HarborAssets.Save("CatchSquid", squid.ToMesh("CatchSquid"));
            squidMaterials = squid.Materials;
            BuildDishes();

            var drop = new MeshKit();
            drop.Ball(p.Foam, Vector3.zero, Vector3.one * 0.5f);
            dropMesh = HarborAssets.Save("ParticleDrop", drop.ToMesh("ParticleDrop"));

            var flake = new MeshKit();
            flake.Ball(p.Foam, Vector3.zero, new Vector3(0.5f, 0.12f, 0.5f));
            flakeMesh = HarborAssets.Save("ParticleFoam", flake.ToMesh("ParticleFoam"));
        }

        private void BuildLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.77f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.62f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.36f, 0.30f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 48f;
            RenderSettings.fogEndDistance = 130f;

            var sun = new GameObject("Gunes").AddComponent<Light>();
            sunLight = sun;
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.80f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(48f, 52f, 0f);
            RenderSettings.sun = sun;
        }

        private void BuildCamera()
        {
            var go = new GameObject("Kamera") { tag = "MainCamera" };
            camera = go.AddComponent<Camera>();
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 220f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            go.AddComponent<AudioListener>();
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderPostProcessing = false;
            cameraRig = go.AddComponent<HarborCamera>();
            cameraRig.Snap();
        }

        private HarborEffects BuildEffects()
        {
            var go = Empty("Efektler", null);
            var component = go.AddComponent<HarborEffects>();

            ParticleSystem splash = Burst("Sicrama", go.transform, dropMesh, p.Foam, new Vector2(0.4f, 0.75f),
                new Vector2(1.6f, 3.6f), new Vector2(0.08f, 0.2f), 1.4f, 32f);
            ParticleSystem sparkle = Burst("Parilti", go.transform, dropMesh, p.Gold, new Vector2(0.5f, 0.9f),
                new Vector2(1.4f, 3.2f), new Vector2(0.07f, 0.17f), 0.7f, 55f);
            GameObject template = Instance("UcanBalik", go.transform, fishMesh, fishMaterials, Vector3.zero);
            GameObject bass = Instance("UcanLevrek", go.transform, fishMesh, bassMaterials, Vector3.zero);
            GameObject crab = Instance("UcanYengec", go.transform, crabMesh, crabMaterials, Vector3.zero);
            GameObject squid = Instance("UcanKalamar", go.transform, squidMesh, squidMaterials, Vector3.zero);
            bass.SetActive(false);
            crab.SetActive(false);
            squid.SetActive(false);
            template.SetActive(false);

            var coin = new MeshKit();
            coin.Cylinder(p.Gold, new Vector3(0f, -0.03f, 0f), 0.15f, 0.06f, 10, p.Straw);
            GameObject coinTemplate = Part("UcanPara", go.transform, coin, default, false, "CoinFlying");
            coinTemplate.SetActive(false);

            Set(component, "splash", splash);
            Set(component, "sparkle", sparkle);
            Set(component, "fishTemplate", template.transform);
            Set(component, "bassTemplate", bass.transform);
            Set(component, "crabTemplate", crab.transform);
            Set(component, "squidTemplate", squid.transform);
            Set(component, "coinTemplate", coinTemplate.transform);
            return component;
        }

        private static ParticleSystem Particles(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = Empty(name, parent);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.alignment = ParticleSystemRenderSpace.World;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.05f));
            return system;
        }

        private static ParticleSystem Burst(string name, Transform parent, Mesh mesh, Material material, Vector2 life,
            Vector2 speed, Vector2 size, float gravity, float angle)
        {
            ParticleSystem system = Particles(name, parent, mesh, material);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.18f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            return system;
        }

        private ParticleSystem Wake(Transform boat, Vector3 localPosition, float width)
        {
            ParticleSystem system = Particles("Iz", boat, flakeMesh, p.Foam);
            system.transform.localPosition = localPosition;
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.48f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 22f;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.01f, 0.4f);
            return system;
        }

        private HarborHud BuildHud()
        {
            var go = new GameObject("Arayuz", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = go.transform;
            var component = go.AddComponent<HarborHud>();

            var gold = ui.Image("AltinPaneli", root, new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(320f, 92f), ui.Panel, HarborUi.Ink);
            ui.Image("Simge", gold.transform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(60f, 60f), ui.Coin, Color.white);
            var goldText = ui.Text("Altin", gold.transform, new Vector2(0f, 0.5f), new Vector2(94f, 0f), new Vector2(212f, 70f),
                "0 Gold", 46f, HarborHud.GoldColor, TMPro.TextAlignmentOptions.Left);
            HarborUi.Fit(goldText, 28f);

            var goal = ui.Image("GorevPaneli", root, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(920f, 76f), ui.Panel, HarborUi.Ink);
            var goalText = ui.Text("Gorev", goal.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 60f),
                "Stand in the ring to fish", 34f, Color.white);
            HarborUi.Fit(goalText, 20f);

            var toast = ui.Image("Bildirim", root, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1120f, 80f), ui.Panel, HarborUi.Ink);
            var group = toast.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var toastText = ui.Text("Metin", toast.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 64f),
                "", 34f, Color.white);
            HarborUi.Fit(toastText, 22f);

            var popups = new TMPro.TMP_Text[10];
            for (int i = 0; i < popups.Length; i++)
            {
                popups[i] = ui.Text("Yazi" + i, root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 80f), "", 48f,
                    Color.white, TMPro.TextAlignmentOptions.Center, true);
                popups[i].gameObject.SetActive(false);
            }

            Set(component, "harbor", harbor);
            Set(component, "worldCamera", camera);
            Set(component, "canvasRect", (RectTransform)root);
            Set(component, "goldText", goldText);
            Set(component, "goldPanel", gold.rectTransform);
            Set(component, "goalText", goalText);
            Set(component, "goalPanel", goal.rectTransform);
            Set(component, "toastGroup", group);
            Set(component, "toastText", toastText);
            Set(component, "popups", popups);
            return component;
        }

        // ---------------------------------------------------------------- Dünya

        private void BuildOcean()
        {
            // Akvaryum adası büyük: deniz kuzeye de uzanır.
            Mesh grid = HarborAssets.OceanGrid(360f, 180, new Vector3(10f, 0f, 50f));
            Material water = HarborAssets.Ocean(new Vector4(HomeIsland.x, HomeIsland.y, 7.2f, 6.1f),
                new Vector4(HorizonCenter.x, HorizonCenter.y, HorizonRadius.x * 1.19f, HorizonRadius.y * 1.19f));
            Instance("Okyanus", world, grid, new[] { water }, Vector3.zero, false);
        }

        private GameObject Nature(Transform parent, string model, Vector3 position, float yaw, float scale)
        {
            var prefab = HarborAssets.Load<GameObject>(NatureModels + model + "_Color1.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
            go.transform.localScale = prefab.transform.localScale * scale;
            foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => p.Nature).ToArray();

            // Ağaçlar, çalılar ve otlar rüzgârda sallanır; ağaçlardan kuş sesi gelir.
            if (!model.StartsWith("Rock"))
            {
                var sway = go.AddComponent<Sway>();
                if (model.StartsWith("Grass")) Set(sway, "degrees", 5f);
                if (model.StartsWith("Tree")) treeVoices.Add(go.transform);
            }

            return go;
        }

        private void BuildHomeIsland()
        {
            Transform island = Empty("Ada", world).transform;

            var ground = new MeshKit();
            ground.Island(p.Sand, new[] { p.RockLight, p.RockDark }, HomeIsland, new Vector2(6.4f, 5.4f),
                new[] { 0.6f, 0.1f, -1.4f }, new[] { 1f, 1.09f, 1.22f }, 18, 0.09f, 7);
            ground.Island(p.Grass, new[] { p.Grass }, new Vector2(-9.7f, 3.15f), new Vector2(3.7f, 3.0f),
                new[] { 0.632f, 0.55f }, new[] { 1f, 1.07f }, 15, 0.13f, 3);
            Part("AdaZemini", island, ground, default, true, "HomeIsland");

            var hut = new MeshKit();
            Hut(hut, p);
            Part("Kulube", island, hut, new Vector3(-9.1f, 0.6f, 4.45f), true, "Hut").transform.localRotation =
                Quaternion.Euler(0f, 14f, 0f);

            var props = new MeshKit();
            Barrel(props, p, new Vector3(-6.75f, 0.6f, 3.75f));
            Barrel(props, p, new Vector3(-6.15f, 0.6f, 4.05f), 0.8f);
            Crate(props, p, new Vector3(-11.45f, 0.6f, 2.7f), 0.7f, 22f);
            Crate(props, p, new Vector3(-11.55f, 0.6f, 2.2f), 0.5f, -12f);
            Lantern(props, p, new Vector3(-5.35f, 0.6f, 3.5f), 1.6f);
            Part("AdaEsyalari", island, props, default, true, "HomeProps");

            // Güney avlusu: restoran terası yapılırken kalkar.
            oldYard = Empty("EskiAvlu", island).transform;
            var nets = new MeshKit();
            // Ağ kurutma sırığı.
            nets.Beam(p.WoodDark, new Vector3(-11.4f, 0.55f, -0.9f), new Vector3(-11.4f, 1.85f, -0.9f), 0.12f);
            nets.Beam(p.WoodDark, new Vector3(-9.8f, 0.55f, -1.5f), new Vector3(-9.8f, 1.85f, -1.5f), 0.12f);
            nets.Beam(p.WoodDark, new Vector3(-11.45f, 1.8f, -0.88f), new Vector3(-9.75f, 1.8f, -1.52f), 0.09f);
            NetGrid(nets, p.Net, new Vector3(-11.35f, 1.76f, -0.92f), new Vector3(1.5f, 0f, -0.56f), new Vector3(0f, -0.9f, 0f), 7, 4, 0.15f);
            Part("AgSirigi", oldYard, nets, default, true, "NetFrame");

            var rowboat = new MeshKit();
            rowboat.Hull(p.Teal, p.PlankB, CustomerHull);
            Rim(rowboat, p.White, CustomerHull, 0.02f, 0.12f);
            GameObject upturned = Part("TersKayik", oldYard, rowboat, new Vector3(-7.35f, 1.0f, -1.75f), true, "Rowboat");
            upturned.transform.localRotation = Quaternion.Euler(0f, 68f, 180f);
            upturned.transform.localScale = Vector3.one * 0.62f;

            Nature(island, "Tree_3_A", new Vector3(-12.9f, 0.6f, 3.7f), 20f, 0.85f);
            // Tahta yolun güneyinde ağaç yok: kameraya yakın olduğu için yürüyeni kapatıyordu.
            Nature(oldYard, "Grass_1_C", new Vector3(-13.1f, 0.58f, -0.8f), 140f, 0.75f);
            // Kuzeye giden yolun güneybatısında ağaç yok: yürüyeni kapatıyordu.
            Nature(island, "Grass_1_A", new Vector3(-6.2f, 0.62f, 6.1f), 0f, 0.75f);
            Nature(island, "Tree_1_A", new Vector3(-11.6f, 0.6f, 6.0f), 250f, 0.58f);
            Nature(island, "Bush_4_B", new Vector3(-12.1f, 0.6f, 4.9f), 40f, 0.9f);
            Nature(island, "Bush_4_B", new Vector3(-7.3f, 0.6f, 6.3f), 190f, 0.8f);
            // Batıya, Yengeç Koyu'na giden tahta yol (z 0 – 1,8) açık kalır.
            Nature(oldYard, "Bush_1_A", new Vector3(-12.2f, 0.6f, -1.15f), 10f, 1.7f);
            Nature(oldYard, "Grass_1_C", new Vector3(-11.9f, 0.62f, -0.4f), 0f, 0.8f);
            Nature(island, "Grass_1_A", new Vector3(-7.4f, 0.62f, 3.4f), 60f, 0.8f);
            Nature(island, "Grass_1_C", new Vector3(-5.5f, 0.6f, 4.6f), 200f, 0.7f);
            Nature(island, "Grass_1_A", new Vector3(-10.6f, 0.62f, 3.0f), 120f, 0.75f);
            Nature(oldYard, "Rock_1_A", new Vector3(-5.1f, 0.6f, -1.55f), 15f, 0.9f);

            string[] rocks = { "Rock_1_E", "Rock_3_F", "Rock_1_A", "Rock_3_A" };
            float[] angles = { 52f, 78f, 108f, 140f, 163f, 188f, 214f, 238f, 262f, 292f };
            for (int i = 0; i < angles.Length; i++)
            {
                // Tahta yolların geçtiği yerler: batıda Yengeç Koyu, kuzeyde Squid Dock.
                if (angles[i] == 188f || angles[i] == 52f || angles[i] == 78f) continue;
                float a = angles[i] * Mathf.Deg2Rad;
                var at = new Vector3(HomeIsland.x + Mathf.Cos(a) * 6.95f, -0.05f, HomeIsland.y + Mathf.Sin(a) * 5.9f);
                // Güney ve güneybatı kıyısındaki kayalar restoran terasıyla birlikte kalkar.
                Nature(angles[i] > 200f ? oldYard : island, rocks[i % rocks.Length], at, i * 67f, 1.05f + (i % 3) * 0.35f);
            }

            Nature(island, "Rock_3_F", new Vector3(-19.5f, -0.1f, -6.5f), 30f, 2.1f);
            Nature(island, "Rock_1_E", new Vector3(-18.4f, -0.2f, -7.6f), 200f, 1.1f);
            Nature(island, "Rock_3_F", new Vector3(-19f, -0.1f, 15f), 120f, 1.8f);
            Nature(island, "Rock_1_E", new Vector3(19f, -0.25f, -15.5f), 80f, 1.3f);
        }

        private void BuildPier()
        {
            Transform pier = Empty("AnaIskele", world).transform;
            var kit = new MeshKit();
            Material[] shades = { p.PlankA, p.PlankB, p.PlankA, p.PlankC };
            var random = new System.Random(11);
            const float width = 0.5f;
            for (int i = 0; i < 22; i++)
            {
                float x = -5.1f + i * width + width * 0.5f;
                float extra = (float)random.NextDouble() * 0.16f;
                kit.Box(shades[(i * 3 + random.Next(2)) % shades.Length], new Vector3(x, DeckY - 0.07f, 0.8f),
                    new Vector3(width - 0.045f, 0.14f, 5.0f + extra));
            }

            kit.Box(p.WoodDark, new Vector3(0.4f, 0.4f, -1.52f), new Vector3(11.0f, 0.2f, 0.22f));
            kit.Box(p.WoodDark, new Vector3(0.4f, 0.4f, 3.12f), new Vector3(11.0f, 0.2f, 0.22f));
            kit.Box(p.WoodDark, new Vector3(5.85f, 0.4f, 0.8f), new Vector3(0.22f, 0.2f, 4.8f));
            foreach (float x in new[] { -3.9f, -1.4f, 1.1f, 3.6f, 5.95f })
            foreach (float z in new[] { -1.72f, 3.32f })
            {
                kit.Cylinder(p.WoodDark, new Vector3(x, -1.3f, z), 0.17f, 2.06f, 8, p.PlankC);
                kit.Cylinder(p.Rope, new Vector3(x, 0.52f, z), 0.2f, 0.09f, 8);
            }

            // Müşteri iskelesi: babalar, usturmaçalar ve halat.
            foreach (float z in new[] { -0.55f, 1.15f })
            {
                kit.Cylinder(p.Navy, new Vector3(5.86f, DeckY, z), 0.13f, 0.34f, 8, p.Yellow);
                kit.Cylinder(p.Yellow, new Vector3(5.86f, DeckY + 0.34f, z), 0.18f, 0.08f, 8);
                Block(5.86f, z, 0.12f);
            }

            foreach (float z in new[] { -0.9f, 0.35f, 1.6f })
            {
                kit.Cylinder(p.RockDark, new Vector3(6.2f, 0.05f, z), 0.17f, 0.46f, 8);
                kit.Beam(p.Rope, new Vector3(6.2f, 0.5f, z), new Vector3(5.98f, 0.62f, z), 0.04f);
            }

            Vector3 RopePoint(float t) =>
                new Vector3(5.9f, DeckY + 0.3f - Mathf.Sin(t * Mathf.PI) * 0.18f, Mathf.Lerp(-0.55f, 1.15f, t));
            for (int i = 0; i < 8; i++) kit.Beam(p.Rope, RopePoint(i / 8f), RopePoint((i + 1) / 8f), 0.05f);

            // Soldaki fener uzun: kuzeye, Squid Dock'a giden yol ampullerin altından geçer.
            Lantern(kit, p, new Vector3(-5f, DeckY, 3.05f), 2.1f);
            Lantern(kit, p, new Vector3(5.8f, DeckY, 3.02f), 1.7f);
            Block(-5f, 3.05f, 0.12f);
            Block(5.8f, 3.02f, 0.12f);
            Barrel(kit, p, new Vector3(-2.45f, DeckY, 2.85f), 0.85f);
            Block(-2.45f, 2.85f, 0.32f);
            Part("IskeleGovdesi", pier, kit, default, true, "MainPier");

            // Balık tutma iskelesi: ana iskeleden öne uzanır, tezgâhla arasında yürüme mesafesi vardır.
            var jetty = new MeshKit();
            for (int i = 0; i < 10; i++)
            {
                float z = -1.72f - i * 0.48f - 0.24f;
                float extra = (float)random.NextDouble() * 0.12f;
                jetty.Box(shades[(i * 3 + random.Next(2)) % shades.Length], new Vector3(3.9f, DeckY - 0.072f, z),
                    new Vector3(2.55f + extra, 0.14f, 0.435f));
            }

            jetty.Box(p.WoodDark, new Vector3(2.8f, 0.4f, -4.05f), new Vector3(0.2f, 0.2f, 4.7f));
            jetty.Box(p.WoodDark, new Vector3(5.0f, 0.4f, -4.05f), new Vector3(0.2f, 0.2f, 4.7f));
            foreach (float x in new[] { 2.62f, 5.2f })
            foreach (float z in new[] { -3.0f, -4.7f, -6.35f })
            {
                jetty.Cylinder(p.WoodDark, new Vector3(x, -1.3f, z), 0.16f, 2.06f, 8, p.PlankC);
                jetty.Cylinder(p.Rope, new Vector3(x, 0.52f, z), 0.19f, 0.09f, 8);
            }

            Lantern(jetty, p, new Vector3(5.2f, DeckY, -6.35f), 1.5f);
            Part("BalikIskelesi", pier, jetty, default, true, "FishingJetty");
        }

        private void BuildHorizon()
        {
            Transform horizon = Empty("UfukAdasi", world).transform;
            // Adanın kendisi (kumsal, çimen, sığ su) akvaryumla birlikte kurulur: kıyı çizgisi onun görselinden gelir.
            var kit = new MeshKit();

            // Deniz feneri.
            // Akvaryumun yanında küçük kalmasın diye fener büyütüldü (LighthouseScale).
            float k = LighthouseScale;
            var foot = new Vector3(HorizonLighthouse.x, 1.1f, HorizonLighthouse.y);
            kit.Frustum(p.White, foot, 0.95f * k, 0.62f * k, 3.9f * k, 12, Quaternion.identity);
            kit.Frustum(p.Red, foot + Vector3.up * 0.9f * k, 0.9f * k, 0.84f * k, 0.75f * k, 12, Quaternion.identity);
            kit.Frustum(p.Red, foot + Vector3.up * 2.5f * k, 0.77f * k, 0.71f * k, 0.75f * k, 12, Quaternion.identity);
            kit.Cylinder(p.Navy, foot + Vector3.up * 3.9f * k, 0.88f * k, 0.18f * k, 12);
            // Lamba camı sönük halde koyudur; satın alınan ışık (BuildBeacon) üstüne gelir.
            kit.Cylinder(p.Navy, foot + Vector3.up * 4.08f * k, 0.45f * k, 0.65f * k, 10);
            kit.Frustum(p.Coral, foot + Vector3.up * 4.73f * k, 0.7f * k, 0.03f * k, 0.65f * k, 12, Quaternion.identity);

            // Küçük tahta rıhtım.
            for (int i = 0; i < 7; i++)
                kit.Box(i % 2 == 0 ? p.PlankA : p.PlankB, new Vector3(HorizonIsland.x - 2.4f, 0.55f, HorizonIsland.y - 4.6f - i * 0.55f),
                    new Vector3(1.9f, 0.14f, 0.5f));
            for (int s = -1; s <= 1; s += 2)
                kit.Cylinder(p.WoodDark, new Vector3(HorizonIsland.x - 2.4f + s * 0.9f, -1f, HorizonIsland.y - 7.8f), 0.14f, 1.9f, 8, p.PlankC);
            Part("UfukFeneri", horizon, kit, default, true, "HorizonIsland");

            Nature(horizon, "Rock_3_F", new Vector3(38f, 0f, 29.8f + HorizonShift), 30f, 2.2f);
            Nature(horizon, "Rock_1_E", new Vector3(-9.5f, -0.1f, 30f + HorizonShift), 130f, 1.7f);

            FishingGround("UfukAvAlani", new Vector3(6.8f, 0f, 29f), 2.6f, 3, 0.08f);
        }

        /// <summary>Şamandıralar ve zıplayan balıklarla işaretlenmiş av alanı.</summary>
        private void FishingGround(string name, Vector3 center, float radius, int buoys, float turn)
        {
            Transform root = Empty(name, world, center).transform;
            var kit = new MeshKit();
            Buoy(kit, p, Vector3.zero);
            Mesh buoy = HarborAssets.Save("Buoy", kit.ToMesh("Buoy"));
            for (int i = 0; i < buoys; i++)
            {
                float a = (i / (float)buoys + turn) * Mathf.PI * 2f;
                GameObject go = Instance("Samandira" + i, root, buoy, kit.Materials,
                    new Vector3(Mathf.Cos(a) * radius, 0.02f, Mathf.Sin(a) * radius));
                go.AddComponent<Bobber>();
                buoyVoices.Add(go.transform);
            }

            var jumper = Empty("ZiplayanBalik", root).AddComponent<FishJumper>();
            GameObject fish = Instance("Balik", jumper.transform, fishMesh, fishMaterials, Vector3.zero);
            fish.transform.localScale = Vector3.one * 1.15f;
            Set(jumper, "fish", fish.transform);
            Set(jumper, "effects", effects);
            Set(jumper, "sounds", sounds);
            Set(jumper, "radius", radius * 0.55f);
        }

        private void BuildAmbience()
        {
            BuildGullMeshes();
            FishingGround("AvAlani", new Vector3(11.2f, 0f, 11f), 3.2f, 4, 0f);

            Transform flock = Empty("Martilar", world).transform;
            Gull(flock, new Vector3(-1f, 6.5f, 7f), 6.5f, 20f, 0f);
            Gull(flock, new Vector3(-10f, 6f, 3f), 4f, -27f, 130f);
            Gull(flock, new Vector3(13f, 6.2f, 4f), 5f, 23f, 250f);
            Gull(flock, new Vector3(-5f, 5.2f, -9f), 5.5f, -19f, 60f);
            Gull(flock, new Vector3(4f, 7.4f, -2f), 8f, 15f, 200f);
        }

        private void Gull(Transform parent, Vector3 center, float radius, float speed, float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            GameObject gull = GullModel(parent, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius,
                out Transform left, out Transform right);
            var circler = gull.AddComponent<Circler>();
            Set(circler, "center", center);
            Set(circler, "radius", radius);
            Set(circler, "degreesPerSecond", speed);
            Set(circler, "startAngle", angle);
            Set(circler, "leftWing", left);
            Set(circler, "rightWing", right);
        }
    }
}
