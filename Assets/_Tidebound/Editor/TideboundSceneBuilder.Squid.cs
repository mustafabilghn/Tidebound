using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Kalamar Suları: ana iskeleden kuzeye uzanan Squid Dock, oyuncunun fenerli kayığı, açık sudaki sürüler ve dev
    /// kalamar, kalamar tezgâhı, batıdan yanaşan alıcılar, kasiyer ve ikinci kayık (Deckhand).
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Vector3 SquidWatersPadPosition = new Vector3(-3.9f, DeckY, 1.9f);
        private static readonly Vector3 SquidPadPosition = new Vector3(-3.9f, DeckY, 10f);
        private static readonly Vector3 SquidCounter = new Vector3(-7.2f, DeckY, 11.9f);
        private static readonly Vector3 SquidMoney = new Vector3(-6.1f, DeckY, 9.8f);
        private static readonly Vector3 SquidDrop = new Vector3(-7.35f, DeckY, 10.45f);
        private static readonly Vector3 SquidCashierPosition = new Vector3(-7.85f, DeckY, 9.7f);
        private static readonly Vector3 BoardRing = new Vector3(-4.2f, DeckY, 12.25f);
        private static readonly Vector3 Mooring = new Vector3(-4.2f, 0f, 15.5f);
        private static readonly Vector3 DeckhandMooring = new Vector3(-8.4f, 0f, 15.6f);
        private static readonly Vector3 SquidBuyerDock = new Vector3(-10.45f, 0f, 10.9f);
        // Açık su: güneyde iskele, doğuda sardalya teknesinin yolu, kuzeyde ufuk av alanı sınırlar.
        private static readonly Vector2 SquidMin = new Vector2(-12f, 14.4f);
        private static readonly Vector2 SquidMax = new Vector2(6.5f, 27f);

        /// <summary>İlerleme bileşeninin bağlanacağı parçalar.</summary>
        private sealed class SquidBay
        {
            public GameObject[] Reveal;
            public CustomerBoatDirector Buyers;
            public Rowboat Boat;
            public SquidWaters Waters;
            public GameObject[] HoldParts;
            public GameObject[] OarParts;
            public GameObject Cashier;
            public GameObject Deckhand;
            public GameObject[] DeckhandNet;
            public GameObject[] DeckhandMotor;
            public Transform BoardTarget;
            public Transform MooringTarget;
            public Transform MoneyTarget;
        }

        private SquidBay BuildSquidWaters(Transform systems, HarborPlayer player, Transform playerPocket)
        {
            FishStack counter = BuildCounter("KalamarTezgahi", FishKind.Squid, SquidCounter, p.Pink, p.Pink, squidMaterials,
                "SquidCounter");

            GameObject cashier = BuildCashier("KalamarKasiyeri", SquidCashierPosition, 165f, Townsfolk.SquidCashier,
                out Transform cashierPocket);
            MoneyPile money = BuildMoney("KalamarPara", FishKind.Squid, SquidMoney, player, playerPocket, cashierPocket);
            CustomerBoatDirector buyers = BuildCustomerBoat("KalamarAlicisi", FishKind.Squid, systems, counter, money, new[]
            {
                new Vector3(-40f, 0f, 32f), new Vector3(-22f, 0f, 20f), new Vector3(-13.9f, 0f, 14.7f), SquidBuyerDock
            }, new[]
            {
                SquidBuyerDock, new Vector3(-12.6f, 0f, 9.6f), new Vector3(-14.4f, 0f, 14f), new Vector3(-24f, 0f, 23f),
                new Vector3(-40f, 0f, 34f)
            });
            // Güvertenin batı kenarı boyunca, burnu güneye bakarak yanaşır.
            Set(buyers, "dockHeading", Vector3.back);
            buyers.enabled = false;

            SquidWaters waters = BuildOpenWater(playerPocket, out Transform open);
            Transform mooring = Marker(world, "KayikBaglama", Mooring);
            Set(waters, "mooring", mooring);

            Rowboat boat = BuildRowboat(player, waters, counter, mooring, out GameObject[] holdParts,
                out GameObject[] oarParts, out GameObject boardRing);
            GameObject deckhand = BuildDeckhand(waters, counter, out GameObject mateNet, out GameObject mateMotor);

            Transform targets = Empty("KalamarHedefleri", world).transform;
            var bay = new SquidBay
            {
                Reveal = new[] { counter.gameObject, money.gameObject, boardRing, boat.gameObject, open.gameObject },
                Buyers = buyers,
                Boat = boat,
                Waters = waters,
                HoldParts = holdParts,
                OarParts = oarParts,
                Cashier = cashier,
                Deckhand = deckhand,
                DeckhandNet = new[] { mateNet },
                DeckhandMotor = new[] { mateMotor },
                BoardTarget = Marker(targets, "Hedef_Binis", BoardRing + Vector3.up * 2.7f),
                MooringTarget = Marker(targets, "Hedef_Baglama", Mooring + Vector3.up * 3.2f),
                MoneyTarget = Marker(targets, "Hedef_Para", SquidMoney + Vector3.up * 2.2f)
            };

            // İskele yapılana kadar görünmez.
            foreach (GameObject item in bay.Reveal) item.SetActive(false);
            return bay;
        }

        private Material[] Painted(Material material)
        {
            var look = new Material[squidMaterials.Length];
            for (int i = 0; i < look.Length; i++) look[i] = material;
            return look;
        }

        private SquidWaters BuildOpenWater(Transform playerPocket, out Transform root)
        {
            root = Empty("KalamarSulari", world).transform;
            var waters = root.gameObject.AddComponent<SquidWaters>();

            Material[] shadow = Painted(HarborAssets.Unlit("SquidShadow", new Color(0.04f, 0.2f, 0.31f)));
            Material[] shine = Painted(HarborAssets.Unlit("SquidShine", new Color(0.4f, 0.97f, 0.9f)));
            Material[] pink = Painted(HarborAssets.Unlit("SquidGiant", new Color(1f, 0.56f, 0.72f)));

            NightMaterials();
            var pool = new GlowKit();
            pool.Pool(Vector3.zero, 1.7f, 1.7f, new Color(0.12f, 0.5f, 0.46f));
            pool.Halo(new Vector3(0f, 0.25f, 0f), 1.1f, new Color(0.1f, 0.35f, 0.34f), 0.2f);
            Mesh shoalGlow = pool.Save("SquidShoalGlow");

            // Sürüler: ilk üçü hep, son ikisi yalnızca gece.
            var shoals = new SquidShoal[5];
            Vector3[] starts =
            {
                new Vector3(-8.5f, 0f, 19.5f), new Vector3(-1.5f, 0f, 22.5f), new Vector3(2.8f, 0f, 17.8f),
                new Vector3(-8f, 0f, 24.8f), new Vector3(3.5f, 0f, 24f)
            };
            for (int i = 0; i < shoals.Length; i++)
            {
                var shoal = Empty("Suru" + i, root, starts[i]);
                Transform swimmers = Empty("Yuzenler", shoal.transform).transform;
                var bodies = new Renderer[Mathf.Max(harbor.Config.shoalSize, harbor.Config.nightShoalSize)];
                for (int k = 0; k < bodies.Length; k++)
                {
                    float a = k / (float)bodies.Length * Mathf.PI * 2f;
                    float r = k % 2 == 0 ? 0.82f : 0.52f;
                    GameObject body = Instance("Kalamar" + k, swimmers, squidMesh, shadow,
                        new Vector3(Mathf.Cos(a) * r, 0.1f + (k % 3) * 0.008f, Mathf.Sin(a) * r), false);
                    body.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    body.transform.localScale = new Vector3(1.35f, 0.35f, 1.35f);
                    bodies[k] = body.GetComponent<Renderer>();
                }

                GameObject glow = Instance("Isik", shoal.transform, shoalGlow, new[] { glowSoft }, new Vector3(0f, 0.13f, 0f), false);
                Transform marker = Empty("Hedef", shoal.transform, new Vector3(0f, 2.6f, 0f)).transform;

                var component = shoal.AddComponent<SquidShoal>();
                Set(component, "harbor", harbor);
                Set(component, "waters", waters);
                Set(component, "effects", effects);
                Set(component, "swimmers", swimmers);
                Set(component, "bodies", bodies);
                Set(component, "dayLook", shadow);
                Set(component, "nightLook", shine);
                Set(component, "glow", glow);
                Set(component, "marker", marker);
                shoals[i] = component;
            }

            var giant = Empty("DevKalamar", root, new Vector3(-3f, 0f, 20f));
            GameObject bulk = Instance("Govde", giant.transform, squidMesh, pink, new Vector3(0f, 0.2f, 0f));
            bulk.transform.localScale = new Vector3(4.2f, 2.2f, 4.2f);
            Instance("Isik", giant.transform, shoalGlow, new[] { glowSoft }, new Vector3(0f, 0.15f, 0f), false)
                .transform.localScale = Vector3.one * 1.5f;
            Transform giantMarker = Empty("Hedef", giant.transform, new Vector3(0f, 3.2f, 0f)).transform;
            giant.SetActive(false);

            // Gezilen suyu gösteren küçük şamandıralar.
            var float0 = new MeshKit();
            Buoy(float0, p, Vector3.zero, 0.55f);
            Mesh buoy = HarborAssets.Save("SquidBuoy", float0.ToMesh("SquidBuoy"));
            Vector2[] edge =
            {
                new Vector2(SquidMin.x, SquidMin.y + 1.2f), new Vector2(SquidMin.x, 20.6f), new Vector2(SquidMin.x, SquidMax.y),
                new Vector2(-5.8f, SquidMax.y), new Vector2(0.3f, SquidMax.y), new Vector2(SquidMax.x, SquidMax.y),
                new Vector2(SquidMax.x, 20.6f), new Vector2(SquidMax.x, SquidMin.y), new Vector2(0.8f, SquidMin.y - 0.2f)
            };
            var lamps = new Lights();
            for (int i = 0; i < edge.Length; i++)
            {
                var at = new Vector3(edge[i].x, 0.02f, edge[i].y);
                Instance("Samandira" + i, root, buoy, float0.Materials, at).AddComponent<Bobber>();
                lamps.Halo.Halo(at + Vector3.up * 0.5f, 0.34f, Warm * 0.8f);
                lamps.Soft.Pool(new Vector3(at.x, 0.11f, at.z), 0.7f, 0.7f, Warm * 0.12f);
            }

            PlaceLights("KalamarSamandiraIsik", root, lamps);

            // "cycle" gece ışıkları kurulduktan sonra Populate içinde bağlanır.
            Set(waters, "harbor", harbor);
            Set(waters, "effects", effects);
            Set(waters, "sounds", sounds);
            Set(waters, "min", SquidMin);
            Set(waters, "max", SquidMax);
            Set(waters, "shoals", shoals);
            Set(waters, "giant", giant.transform);
            Set(waters, "giantMarker", giantMarker);
            Set(waters, "playerPocket", playerPocket);
            return waters;
        }

        /// <summary>Küçük kayık gövdesi ve burnundaki fener direği.</summary>
        private void RowboatMesh(MeshKit kit, Material sides, Material trim)
        {
            var small = new MeshKit.Section[CustomerHull.Length];
            for (int i = 0; i < small.Length; i++)
            {
                MeshKit.Section s = CustomerHull[i];
                small[i] = new MeshKit.Section(s.z * 0.62f, s.halfWidth * 0.62f, s.deck * 0.62f, s.keel * 0.62f);
            }

            kit.Hull(sides, p.PlankB, small);
            Rim(kit, trim, small, 0.02f, 0.09f);
            kit.Box(p.WoodDark, new Vector3(0f, 0.36f, -0.5f), new Vector3(0.72f, 0.07f, 0.22f));
            kit.Beam(p.WoodDark, new Vector3(0f, 0.3f, 1.18f), new Vector3(0f, 1.5f, 1.18f), 0.07f);
            kit.Beam(p.WoodDark, new Vector3(0f, 1.5f, 1.18f), new Vector3(0f, 1.52f, 1.42f), 0.05f);
            kit.Box(p.Glow, new Vector3(0f, 1.33f, 1.42f), new Vector3(0.19f, 0.24f, 0.19f));
            kit.Box(p.WoodDark, new Vector3(0f, 1.47f, 1.42f), new Vector3(0.27f, 0.05f, 0.27f));
        }

        private void Oars(MeshKit kit, float z, Material blade, float reach)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var lock_ = new Vector3(side * 0.52f, 0.42f, z);
                var tip = new Vector3(side * reach, 0.1f, z - 0.34f);
                kit.Beam(p.PlankA, lock_ + new Vector3(-side * 0.22f, 0.12f, 0.1f), tip, 0.055f);
                kit.Box(blade, tip, new Vector3(0.3f, 0.04f, 0.17f), Quaternion.Euler(0f, side * 24f, -side * 12f));
            }
        }

        private GameObject LanternGlow(Transform hull, string name, float halo, float pool)
        {
            var lights = new Lights();
            lights.Halo.Halo(new Vector3(0f, 1.33f, 1.42f), halo, Warm * 0.8f, 0.8f);
            lights.Soft.Pool(new Vector3(0f, 0.12f, 0.7f), pool, pool, Warm * 0.17f);
            GameObject root = Empty(name, hull);
            PlaceLights(name, root.transform, lights);
            return root;
        }

        private Rowboat BuildRowboat(HarborPlayer player, SquidWaters waters, FishStack counter, Transform mooring,
            out GameObject[] holdParts, out GameObject[] oarParts, out GameObject boardRing)
        {
            // İskeledeki binme halkası.
            boardRing = Empty("BinisHalkasi", world, BoardRing);
            var ring = new MeshKit();
            ring.Ring(p.Blue, Vector3.zero, 0.76f, 0.9f, 26);
            Transform boardMarker = Part("Isaret", boardRing.transform, ring, new Vector3(0f, 0.014f, 0f), false, "BoardRing").transform;
            GameObject boardDial = Dial(boardRing.transform, "Ilerleme", BoardRing + new Vector3(1.2f, 1.75f, 0.3f), 90f,
                HarborHud.GoldColor, out Image boardFill);

            var root = Empty("Kayik", world, Mooring);
            Transform hull = Empty("Govde", root.transform).transform;
            var body = new MeshKit();
            RowboatMesh(body, p.Teal, p.Yellow);
            Oars(body, -0.05f, p.PlankB, 1.12f);
            Part("KayikGovdesi", hull, body, default, true, "PlayerRowboat");
            Transform seat = Empty("Oturak", hull, new Vector3(0f, 0.34f, -0.25f)).transform;

            // Bigger Hold: kıçta iki sandık.
            var crates = new MeshKit();
            Crate(crates, p, new Vector3(-0.24f, 0.3f, -0.98f), 0.38f, 8f);
            Crate(crates, p, new Vector3(0.22f, 0.3f, -0.93f), 0.34f, -12f);
            GameObject hold = Part("AmbarSandiklari", hull, crates, default, true, "RowboatCrates");
            // Faster Oars: kırmızı palalı ikinci kürek çifti.
            var oars = new MeshKit();
            Oars(oars, 0.55f, p.Red, 1.32f);
            GameObject fast = Part("HizliKurekler", hull, oars, default, true, "RowboatOars");
            hold.SetActive(false);
            fast.SetActive(false);

            LanternGlow(hull, "KayikFeneri", 0.75f, 1.9f);
            GameObject bright = LanternGlow(hull, "KayikParlakFeneri", 1.35f, 3.2f);
            bright.SetActive(false);

            Transform cargo = Empty("Ambar", hull, new Vector3(0f, 0.42f, 0.55f)).transform;
            var slots = new GameObject[Mathf.Max(harbor.Config.holdCapacity, harbor.Config.bigHoldCapacity)];
            for (int i = 0; i < slots.Length; i++)
            {
                var at = new Vector3((i % 3 - 1) * 0.2f, i / 3 * 0.1f, (i % 2) * 0.12f - 0.05f);
                slots[i] = Instance("AmbarKalamari" + i, cargo, squidMesh, squidMaterials, at);
                slots[i].transform.localRotation = Quaternion.Euler(0f, 70f + i * 47f, 0f);
                slots[i].transform.localScale = Vector3.one * 0.72f;
                slots[i].SetActive(false);
            }

            Transform mouth = Empty("Agiz", cargo, new Vector3(0f, 0.3f, 0f)).transform;
            FishStack stack = Stack(cargo.gameObject, FishSource.Hold, FishKind.Squid, cargo, mouth, slots);

            // Denizdeyken bağlama yerini gösteren halka.
            var home = new MeshKit();
            home.Ring(p.Blue, Vector3.zero, 1.45f, 1.66f, 30);
            GameObject mooringRing = Part("BaglamaHalkasi", world, home, Mooring + new Vector3(0f, 0.12f, 0f), false, "MooringRing");

            ParticleSystem wake = Wake(root.transform, new Vector3(0f, 0.1f, -1.45f), 0.7f);
            GameObject boatDial = Dial(root.transform, "KayikIlerleme", Mooring + new Vector3(0.9f, 2.6f, 0f), 84f,
                HarborHud.GoldColor, out Image boatFill);

            var boat = root.AddComponent<Rowboat>();
            Set(boat, "harbor", harbor);
            Set(boat, "player", player);
            Set(boat, "waters", waters);
            Set(boat, "effects", effects);
            Set(boat, "hud", hud);
            Set(boat, "sounds", sounds);
            Set(boat, "hull", hull);
            Set(boat, "seat", seat);
            Set(boat, "hold", stack);
            Set(boat, "counter", counter);
            Set(boat, "wake", wake);
            Set(boat, "boardRing", boardRing.transform);
            Set(boat, "boardMarker", boardMarker);
            Set(boat, "mooring", mooring);
            Set(boat, "mooringRing", mooringRing);
            Set(boat, "boardDial", boardDial);
            Set(boat, "boardFill", boardFill);
            Set(boat, "boatDial", boatDial);
            Set(boat, "boatFill", boatFill);
            Set(boat, "brightLantern", bright);
            mooringRing.SetActive(false);

            holdParts = new[] { hold };
            oarParts = new[] { fast };
            return boat;
        }

        private GameObject BuildDeckhand(SquidWaters waters, FishStack counter, out GameObject net, out GameObject motor)
        {
            Transform mooring = Marker(world, "TayfaBaglama", DeckhandMooring);
            var root = Empty("TayfaKayigi", world, DeckhandMooring);
            Transform hull = Empty("Govde", root.transform).transform;
            var body = new MeshKit();
            RowboatMesh(body, p.Coral, p.White);
            Oars(body, -0.05f, p.PlankB, 1.12f);
            Part("KayikGovdesi", hull, body, default, true, "DeckhandRowboat");

            var pivot = Empty("Tayfa", hull, new Vector3(0f, 0.34f, -0.3f));
            Character(pivot.transform, Townsfolk.Deckhand, out _);
            LanternGlow(hull, "TayfaFeneri", 0.65f, 1.7f);

            // Deckhand's Net: kıçta iki sandık, iki yanında turuncu mantarlı ağ.
            var gear = new MeshKit();
            Crate(gear, p, new Vector3(-0.23f, 0.3f, -0.96f), 0.36f, 10f);
            Crate(gear, p, new Vector3(0.22f, 0.3f, -0.9f), 0.32f, -14f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    var top = new Vector3(side * 0.6f, 0.44f, -0.45f + i * 0.28f);
                    gear.Ball(p.Orange, top, Vector3.one * 0.085f);
                    if (i == 3) continue;
                    var next = top + new Vector3(0f, 0f, 0.28f);
                    var low = new Vector3(side * 0.64f, 0.14f, top.z + 0.14f);
                    gear.Beam(p.Net, top, low, 0.03f);
                    gear.Beam(p.Net, low, next, 0.03f);
                    gear.Beam(p.Net, top, next, 0.035f);
                }
            }

            net = Part("TayfaAgi", hull, gear, default, true, "DeckhandNet");
            net.SetActive(false);
            // Outboard Motor: kıçta küçük dıştan takma motor.
            var engine = new MeshKit();
            OutboardMotor(engine, Vector3.zero);
            motor = Part("TayfaMotoru", hull, engine, new Vector3(0f, 0.52f, -1.3f), true, "DeckhandMotor");
            motor.transform.localScale = Vector3.one * 0.72f;
            motor.SetActive(false);

            var load = new GameObject[Mathf.Max(harbor.Config.deckhandHold, harbor.Config.bigDeckhandHold)];
            for (int i = 0; i < load.Length; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -0.15f : 0.15f), 0.42f + i / 4 * 0.1f + i % 2 * 0.04f,
                    0.46f + i % 4 / 2 * 0.24f);
                load[i] = Instance("TayfaKalamari" + i, hull, squidMesh, squidMaterials, at);
                load[i].transform.localRotation = Quaternion.Euler(0f, 100f + i * 47f, 0f);
                load[i].transform.localScale = Vector3.one * 0.72f;
                load[i].SetActive(false);
            }

            ParticleSystem wake = Wake(root.transform, new Vector3(0f, 0.1f, -1.45f), 0.7f);

            var deckhand = root.AddComponent<Deckhand>();
            Set(deckhand, "harbor", harbor);
            Set(deckhand, "waters", waters);
            Set(deckhand, "hull", hull);
            Set(deckhand, "mooring", mooring);
            Set(deckhand, "counter", counter);
            Set(deckhand, "load", load);
            Set(deckhand, "wake", wake);
            Set(deckhand, "effects", effects);
            Set(deckhand, "sounds", sounds);
            root.SetActive(false);
            return root;
        }

        // ---------------------------------------------------------------- İskele inşaatı

        private PierExpansion BuildSquidPier()
        {
            var root = Empty("KalamarIskelesi", world);

            var teaser = Empty("KalamarHazirlik", root.transform);
            var old = new MeshKit();
            Vector2[] stubs =
            {
                new Vector2(-4.8f, 7.4f), new Vector2(-3f, 8.8f), new Vector2(-8.7f, 8.8f), new Vector2(-8.7f, 13.1f),
                new Vector2(-5.9f, 13.1f), new Vector2(-2.9f, 13.1f)
            };
            for (int i = 0; i < stubs.Length; i++)
                old.Cylinder(p.WoodOld, new Vector3(stubs[i].x, -1.3f, stubs[i].y), 0.17f, 1.6f + (i * 7 % 4) * 0.12f, 7, p.PlankB);
            Part("KalamarEskiKaziklar", teaser.transform, old, default, true, "SquidOld");

            var frame = new MeshKit();
            Vector2[] posts =
            {
                new Vector2(-4.82f, 5.2f), new Vector2(-2.98f, 5.2f), new Vector2(-4.82f, 7.4f), new Vector2(-2.98f, 7.4f),
                new Vector2(-8.88f, 8.65f), new Vector2(-6.4f, 8.65f), new Vector2(-2.72f, 8.65f), new Vector2(-8.88f, 10.9f),
                new Vector2(-2.72f, 10.9f), new Vector2(-8.88f, 13.28f), new Vector2(-5.8f, 13.28f), new Vector2(-2.72f, 13.28f)
            };
            foreach (Vector2 post in posts)
            {
                frame.Cylinder(p.WoodDark, new Vector3(post.x, -1.3f, post.y), 0.16f, 2.04f, 8, p.PlankC);
                frame.Cylinder(p.Rope, new Vector3(post.x, 0.5f, post.y), 0.19f, 0.09f, 8);
            }

            frame.Box(p.WoodDark, new Vector3(-4.7f, 0.4f, 5.8f), new Vector3(0.18f, 0.2f, 5.6f));
            frame.Box(p.WoodDark, new Vector3(-3.1f, 0.4f, 5.8f), new Vector3(0.18f, 0.2f, 5.6f));
            frame.Box(p.WoodDark, new Vector3(-5.8f, 0.4f, 8.7f), new Vector3(6f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-5.8f, 0.4f, 13.2f), new Vector3(6f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-8.8f, 0.4f, 10.95f), new Vector3(0.2f, 0.2f, 4.6f));
            frame.Box(p.WoodDark, new Vector3(-2.8f, 0.4f, 10.95f), new Vector3(0.2f, 0.2f, 4.6f));
            Transform frameRoot = Empty("KalamarIskelet", root.transform).transform;
            Part("KalamarIskeletGovdesi", frameRoot, frame, default, true, "SquidFrame");

            Mesh PlankMesh(string name, Material material, Vector3 size, out Material[] materials)
            {
                var kit = new MeshKit();
                kit.Box(material, Vector3.zero, size);
                materials = kit.Materials;
                return HarborAssets.Save(name, kit.ToMesh(name));
            }

            Mesh walkA = PlankMesh("SquidWalkA", p.PlankC, new Vector3(1.72f, 0.14f, 0.47f), out Material[] walkAMaterials);
            Mesh walkB = PlankMesh("SquidWalkB", p.PlankA, new Vector3(1.82f, 0.14f, 0.47f), out Material[] walkBMaterials);
            Mesh deckA = PlankMesh("SquidDeckA", p.PlankC, new Vector3(0.47f, 0.14f, 4.6f), out Material[] deckAMaterials);
            Mesh deckB = PlankMesh("SquidDeckB", p.PlankA, new Vector3(0.47f, 0.14f, 4.7f), out Material[] deckBMaterials);

            // Döşeme sırası: ana iskeleden kuzeye yürüme yolu, sonra güverte doğudan batıya.
            const int walk = 11, floor = 12;
            var planks = new Transform[walk + floor];
            Transform deck = Empty("KalamarTahtalar", root.transform).transform;
            for (int i = 0; i < walk; i++)
            {
                bool odd = i % 2 == 1;
                planks[i] = Instance("Tahta" + i, deck, odd ? walkB : walkA, odd ? walkBMaterials : walkAMaterials,
                    new Vector3(-3.9f, DeckY - 0.068f, 3.32f + i * 0.505f)).transform;
            }

            for (int i = 0; i < floor; i++)
            {
                bool odd = i % 2 == 1;
                planks[walk + i] = Instance("Tahta" + (walk + i), deck, odd ? deckB : deckA, odd ? deckBMaterials : deckAMaterials,
                    new Vector3(-2.8f - 0.25f - i * 0.5f, DeckY - 0.07f, 10.95f)).transform;
            }

            var extras = new MeshKit();
            var lamps = new[]
            {
                new Vector3(-8.65f, DeckY, 13.05f), new Vector3(-2.95f, DeckY, 13.05f), new Vector3(-8.65f, DeckY, 8.8f)
            };
            foreach (Vector3 lamp in lamps)
            {
                Lantern(extras, p, lamp, 1.7f);
                Block(lamp.x, lamp.z, 0.12f);
            }

            Barrel(extras, p, new Vector3(-2.95f, DeckY, 8.95f), 0.7f);
            Block(-2.95f, 8.95f, 0.26f);
            // Binme yerinin yanında tabela direği ve üstünde kalamar.
            extras.Beam(p.WoodDark, new Vector3(-5.6f, DeckY, 13.05f), new Vector3(-5.6f, 2.1f, 13.05f), 0.1f);
            extras.Box(p.Cream, new Vector3(-5.6f, 2.2f, 13.05f), new Vector3(0.85f, 0.46f, 0.08f));
            CatchSquid(extras, p, new Vector3(-5.6f, 2.66f, 13.05f), 1.5f);
            Block(-5.6f, 13.05f, 0.08f);
            GameObject decorations = Part("KalamarSusler", root.transform, extras, default, true, "SquidDecor");
            SquidLights(decorations.transform);

            // Editörde başlangıç görünümü; Play modunda PierExpansion yönetir.
            frameRoot.gameObject.SetActive(false);
            foreach (Transform plank in planks) plank.gameObject.SetActive(false);
            decorations.SetActive(false);

            var component = root.AddComponent<PierExpansion>();
            Set(component, "effects", effects);
            Set(component, "sounds", sounds);
            Set(component, "teaser", teaser);
            Set(component, "frame", frameRoot);
            Set(component, "planks", planks);
            Set(component, "decorations", decorations);
            return component;
        }
    }
}
