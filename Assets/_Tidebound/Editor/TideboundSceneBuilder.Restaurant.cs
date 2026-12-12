using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Sahil Restoranı: adanın güneyine uzanan teras, altı masa ve konukları, evin yanındaki mutfak tezgâhı,
    /// turist teknesi, hesap, aşçı, garson ve teras süsleri. Ada küçültülüp büyütülmez; eski avlu eşyaları ve
    /// güney kıyısının kayaları teras yapılırken kalkar.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Vector3 RestaurantPadPosition = new Vector3(-7.6f, 0.64f, 1f);
        private static readonly Vector3 DiningPadPosition = new Vector3(-9.9f, 0.64f, 1.5f);
        private static readonly Vector3 KitchenCounterPosition = new Vector3(-7f, DeckY, 2.72f);
        private static readonly Vector3 KitchenRing = new Vector3(-7f, 0.64f, 1.78f);
        private static readonly Vector3 ChefPosition = new Vector3(-7.05f, DeckY, 3.34f);
        private static readonly Vector3 WaiterHome = new Vector3(-8.3f, 0.64f, 1.9f);
        private static readonly Vector3 BillPosition = new Vector3(-5.6f, DeckY, 1.75f);
        private static readonly Vector3 BillCashierPosition = new Vector3(-5.65f, DeckY, 2.76f);
        private static readonly Vector3 GuestEntry = new Vector3(-12.15f, 0.62f, -2.5f);
        private static readonly Vector3 TourDock = new Vector3(-13.85f, 0f, -3.9f);
        private const float AisleZ = -2.5f;
        private const float WaiterCorridorX = -7.45f;

        // İlk üç masa kuzey sırada; More Tables güney sırayı ekler. Konuk masanın doğusuna oturur.
        private static readonly Vector3[] TablePositions =
        {
            new Vector3(-11.2f, DeckY, -1.35f), new Vector3(-8.75f, DeckY, -1.35f), new Vector3(-6.3f, DeckY, -1.35f),
            new Vector3(-11.2f, DeckY, -3.65f), new Vector3(-8.75f, DeckY, -3.65f), new Vector3(-6.3f, DeckY, -3.65f)
        };

        private Mesh[] dishMeshes;
        private Material[][] dishMaterials;
        private Transform oldYard;

        /// <summary>İlerleme bileşeninin bağlanacağı parçalar.</summary>
        private sealed class DiningBay
        {
            public GameObject[] Reveal;
            public Restaurant Kitchen;
            public RestaurantTable[] Tables;
            public GameObject[] ExtraTables;
            public GameObject Chef;
            public GameObject Waiter;
            public GameObject Cashier;
            public GameObject[] Lights;
            public Transform Counter;
            public Transform KitchenTarget;
            public Transform MoneyTarget;
        }

        /// <summary>Tabak ve üstündeki yemek; FishKind sırasıyla sardalya, levrek, yengeç, kalamar.</summary>
        private void DishMesh(MeshKit kit, int kind, Vector3 at, float scale)
        {
            kit.Cylinder(p.White, at, 0.25f * scale, 0.035f * scale, 14, p.Cream);
            Vector3 food = at + Vector3.up * (0.1f * scale);
            if (kind == 0) Fish(kit, p, food, Quaternion.Euler(0f, 90f, 78f), 0.68f * scale);
            else if (kind == 1) Fish(kit, p, food, Quaternion.Euler(0f, 90f, 78f), 0.82f * scale, p.Levrek);
            else if (kind == 2) CatchCrab(kit, p, food, 0.78f * scale);
            else CatchSquid(kit, p, food + new Vector3(0f, -0.02f, 0.02f) * scale, 0.66f * scale);
            kit.Ball(p.Green, at + new Vector3(0.15f, 0.06f, -0.1f) * scale, Vector3.one * (0.045f * scale));
        }

        private void BuildDishes()
        {
            dishMeshes = new Mesh[4];
            dishMaterials = new Material[4][];
            for (int kind = 0; kind < 4; kind++)
            {
                var kit = new MeshKit();
                DishMesh(kit, kind, Vector3.zero, 1f);
                dishMeshes[kind] = HarborAssets.Save("Dish" + kind, kit.ToMesh("Dish" + kind));
                dishMaterials[kind] = kit.Materials;
            }
        }

        /// <summary>Bir yerde dört yemekten biri; hepsi kapalı başlar.</summary>
        private GameObject[] DishSet(Transform parent, Vector3 localPosition, float scale, Quaternion turn)
        {
            var set = new GameObject[4];
            for (int kind = 0; kind < 4; kind++)
            {
                set[kind] = Instance("Yemek" + kind, parent, dishMeshes[kind], dishMaterials[kind], localPosition);
                set[kind].transform.localRotation = turn;
                set[kind].transform.localScale = Vector3.one * scale;
                set[kind].SetActive(false);
            }

            return set;
        }

        private DiningBay BuildRestaurant(Transform systems, HarborPlayer player, Transform playerPocket)
        {
            var tables = new RestaurantTable[TablePositions.Length];
            Transform entry = Marker(world, "KonukGirisi", GuestEntry);

            // Servis hesabı ve kasiyeri.
            GameObject cashier = BuildCashier("RestoranKasiyeri", BillCashierPosition, 195f, Townsfolk.BillCashier,
                out Transform cashierPocket);
            MoneyPile money = BuildMoney("RestoranHesabi", FishKind.Dish, BillPosition, player, playerPocket, cashierPocket);

            for (int i = 0; i < tables.Length; i++) tables[i] = BuildTable(i, entry, money.transform);

            // Mutfak tezgâhı: servis rafı ve çizgili küçük tente.
            var counter = Empty("MutfakTezgahi", world, KitchenCounterPosition);
            var kit = new MeshKit();
            kit.Box(p.PlankB, new Vector3(0f, 0.4f, 0f), new Vector3(1.55f, 0.8f, 0.5f));
            kit.Box(p.Teal, new Vector3(0f, 0.84f, -0.02f), new Vector3(1.72f, 0.09f, 0.66f));
            for (int x = -1; x <= 1; x += 2)
                kit.Beam(p.WoodDark, new Vector3(x * 0.82f, 0f, 0.28f), new Vector3(x * 0.82f, 2.12f, 0.28f), 0.08f);
            for (int i = 0; i < 7; i++)
                kit.Box(i % 2 == 0 ? p.White : p.Red, new Vector3(-0.72f + i * 0.24f, 2.14f, 0.18f), new Vector3(0.24f, 0.07f, 0.52f),
                    Quaternion.Euler(14f, 0f, 0f));
            kit.Cylinder(p.Metal, new Vector3(-0.52f, 0.89f, 0.1f), 0.15f, 0.13f, 10, p.RockDark);
            Part("Govde", counter.transform, kit, default, true, "KitchenCounter");
            var shelf = new List<GameObject>();
            for (int slot = 0; slot < 4; slot++)
                shelf.AddRange(DishSet(counter.transform, new Vector3(-0.48f + slot * 0.36f, 0.9f, -0.14f), 0.66f, Quaternion.identity));

            var ringRoot = Empty("MutfakHalkasi", world, KitchenRing);
            var ring = new MeshKit();
            ring.Ring(p.Orange, Vector3.zero, 0.7f, 0.84f, 26);
            Transform marker = Part("Isaret", ringRoot.transform, ring, new Vector3(0f, 0.014f, 0f), false, "KitchenRing").transform;
            GameObject dial = Dial(ringRoot.transform, "Ilerleme", KitchenRing + new Vector3(1.1f, 1.8f, 0.2f), 90f,
                HarborHud.GoldColor, out Image dialFill);

            // Oyuncunun elindeki tabaklar.
            CarryPose hands = BuildHands(player.gameObject, player.Model, out GameObject[] held);

            var manager = Empty("Restoran", systems);
            var restaurant = manager.AddComponent<Restaurant>();
            Set(restaurant, "harbor", harbor);
            Set(restaurant, "player", player);
            Set(restaurant, "effects", effects);
            Set(restaurant, "sounds", sounds);
            Set(restaurant, "tables", tables);
            Set(restaurant, "kitchen", ringRoot.transform);
            Set(restaurant, "marker", marker);
            Set(restaurant, "dial", dial);
            Set(restaurant, "dialFill", dialFill);
            Set(restaurant, "trayDishes", held);
            Set(restaurant, "pose", hands);
            Set(restaurant, "shelfDishes", shelf.ToArray());
            Set(restaurant, "vips", BuildVips());

            GameObject chef = BuildChef();
            GameObject waiter = BuildWaiter(restaurant);
            (GameObject boat, GameObject tour) = BuildTourBoat(systems);
            GameObject lights = BuildTerraceDecor();

            Transform targets = Empty("RestoranHedefleri", world).transform;
            var bay = new DiningBay
            {
                Reveal = new[]
                {
                    tables[0].gameObject, tables[1].gameObject, tables[2].gameObject, counter, ringRoot, money.gameObject,
                    manager, boat, tour
                },
                Kitchen = restaurant,
                Tables = tables,
                ExtraTables = new[] { tables[3].gameObject, tables[4].gameObject, tables[5].gameObject },
                Chef = chef,
                Waiter = waiter,
                Cashier = cashier,
                Lights = new[] { lights },
                Counter = counter.transform,
                KitchenTarget = Marker(targets, "Hedef_Mutfak", KitchenRing + Vector3.up * 2.9f),
                MoneyTarget = Marker(targets, "Hedef_Hesap", BillPosition + Vector3.up * 2.2f)
            };

            // Teras yapılana kadar görünmez.
            foreach (GameObject item in bay.Reveal) item.SetActive(false);
            foreach (GameObject item in bay.ExtraTables) item.SetActive(false);
            return bay;
        }

        private RestaurantTable BuildTable(int index, Transform entry, Transform money)
        {
            Vector3 position = TablePositions[index];
            var root = Empty("Masa" + index, world, position);

            var kit = new MeshKit();
            kit.Cylinder(p.WoodDark, Vector3.zero, 0.09f, 0.56f, 8);
            kit.Cylinder(p.WoodDark, Vector3.zero, 0.28f, 0.05f, 10);
            kit.Cylinder(index % 2 == 0 ? p.White : p.Cream, new Vector3(0f, 0.56f, 0f), 0.43f, 0.07f, 16, p.White);
            kit.Ring(index % 3 == 0 ? p.Coral : index % 3 == 1 ? p.Teal : p.Yellow, new Vector3(0f, 0.636f, 0f), 0.33f, 0.42f, 16);
            // Konuğun taburesi doğuda.
            kit.Cylinder(p.PlankC, new Vector3(0.72f, 0f, 0f), 0.2f, 0.26f, 10, p.PlankA);
            Part("Govde", root.transform, kit, default, true, "DiningTable" + index);
            GameObject[] meal = DishSet(root.transform, new Vector3(0f, 0.66f, 0f), 1.05f, Quaternion.identity);

            Transform seat = Empty("Oturak", root.transform, new Vector3(0.74f, 0f, 0f)).transform;
            Transform guest = Empty("Konuk", root.transform, seat.localPosition).transform;
            var pivot = Empty("Model", guest);
            pivot.transform.localRotation = Quaternion.Euler(0f, 270f, 0f);
            // Konuklar balıkçıdan biraz ufaktır; teras ferah görünsün.
            Character(pivot.transform, Townsfolk.Guests[index], out Animator animator, 0.72f);

            Transform wish = Empty("Istek", root.transform, new Vector3(0.5f, 2.35f, 0f)).transform;
            GameObject[] wishes = DishSet(wish, Vector3.zero, 1.55f, Quaternion.Euler(-28f, 0f, 0f));
            Transform marker = Empty("Hedef", root.transform, new Vector3(0f, 3.1f, 0f)).transform;

            var table = root.AddComponent<RestaurantTable>();
            Set(table, "harbor", harbor);
            Set(table, "effects", effects);
            Set(table, "sounds", sounds);
            Set(table, "guest", guest);
            Set(table, "guestModel", pivot.transform);
            Set(table, "guestAnimator", animator);
            Set(table, "entry", entry);
            Set(table, "aisleZ", AisleZ);
            Set(table, "seat", seat);
            Set(table, "wish", wish);
            Set(table, "wishDishes", wishes);
            Set(table, "tableDishes", meal);
            Set(table, "moneyPoint", money);
            Set(table, "marker", marker);
            return table;
        }

        /// <summary>
        /// Tabak tutan eller: modelin önünde iki tabak yeri ve kolları onlara uzatan poz. Yemekler yuva*4 + balık
        /// türü sırasıyla döner; hepsi kapalı başlar.
        /// </summary>
        private CarryPose BuildHands(GameObject owner, Transform model, out GameObject[] dishes)
        {
            var slots = new Transform[2];
            var all = new List<GameObject>();
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = Empty("TabakYeri" + i, model, Vector3.zero).transform;
                all.AddRange(DishSet(slots[i], Vector3.zero, 0.95f, Quaternion.identity));
            }

            var pose = owner.AddComponent<CarryPose>();
            Set(pose, "model", model);
            Set(pose, "upperArmRight", Bone(model, "upperarm.r"));
            Set(pose, "lowerArmRight", Bone(model, "lowerarm.r"));
            Set(pose, "handRight", Bone(model, "handslot.r"));
            Set(pose, "upperArmLeft", Bone(model, "upperarm.l"));
            Set(pose, "lowerArmLeft", Bone(model, "lowerarm.l"));
            Set(pose, "handLeft", Bone(model, "handslot.l"));
            Set(pose, "plates", slots);
            dishes = all.ToArray();
            return pose;
        }

        /// <summary>
        /// VIP konuklar: takım elbiseli, evrak çantalı iş adamları; başlarında dönen altın yıldız, ayaklarında altın
        /// halka. Hangi masaya oturacaklarını <see cref="Restaurant"/> seçer.
        /// </summary>
        private VipGuest[] BuildVips()
        {
            var vips = new VipGuest[Townsfolk.Vips.Length];
            for (int i = 0; i < vips.Length; i++)
            {
                var root = Empty("VipKonuk" + i, world, GuestEntry);
                var pivot = Empty("Model", root.transform);
                GameObject character = Character(pivot.transform, Townsfolk.Vips[i], out Animator animator, 0.8f);

                // Evrak çantası elinde.
                var bag = new MeshKit();
                bag.Box(p.WoodDark, new Vector3(0f, -0.2f, 0f), new Vector3(0.14f, 0.28f, 0.4f));
                bag.Box(p.Gold, new Vector3(0f, -0.11f, 0f), new Vector3(0.152f, 0.03f, 0.41f));
                bag.Box(p.Gold, new Vector3(0f, -0.04f, 0f), new Vector3(0.04f, 0.04f, 0.14f));
                Transform hand = Bone(character.transform, "handslot.r");
                GameObject briefcase = Part("EvrakCantasi", pivot.transform, bag, default, true, "VipBriefcase");
                briefcase.transform.position = hand.position;
                briefcase.transform.SetParent(hand, true);

                var star = new MeshKit();
                var points = new Vector3[10];
                for (int k = 0; k < 10; k++)
                {
                    float angle = (90f + k * 36f) * Mathf.Deg2Rad;
                    points[k] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (k % 2 == 0 ? 0.27f : 0.115f);
                }

                for (int k = 0; k < 10; k++)
                {
                    Vector3 a = points[k], b = points[(k + 1) % 10], deep = new Vector3(0f, 0f, 0.05f);
                    star.Triangle(p.Gold, Vector3.zero, a - deep, b - deep, -deep);
                    star.Triangle(p.Gold, Vector3.zero, a + deep, b + deep, deep);
                    star.Face(p.ArrowShade, Vector3.zero, a - deep, b - deep, b + deep, a + deep);
                }

                Transform badge = Part("Yildiz", root.transform, star, new Vector3(0f, 2.28f, 0f), false, "VipStar").transform;
                var ring = new MeshKit();
                ring.Ring(p.Gold, Vector3.zero, 0.4f, 0.52f, 22);
                Part("Halka", root.transform, ring, new Vector3(0f, 0.02f, 0f), false, "VipRing");

                var vip = root.AddComponent<VipGuest>();
                Set(vip, "model", pivot.transform);
                Set(vip, "animator", animator);
                Set(vip, "badge", badge);
                vips[i] = vip;
                root.SetActive(false);
            }

            return vips;
        }

        private GameObject BuildChef()
        {
            var root = Empty("Asci", world, ChefPosition);
            var pivot = Empty("Model", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            GameObject character = Character(pivot.transform, Townsfolk.Chef, out _);
            var hat = new MeshKit();
            hat.Cylinder(p.White, Vector3.zero, 0.27f, 0.34f, 12);
            hat.Ball(p.White, new Vector3(0f, 0.42f, 0f), new Vector3(0.36f, 0.2f, 0.36f));
            GameObject top = Part("AsciSapkasi", character.transform.parent, hat, default, true, "HatChef");
            top.transform.position = ChefPosition + Vector3.up * 1.76f;
            top.transform.SetParent(Bone(character.transform, "head"), true);
            root.SetActive(false);
            return root;
        }

        private GameObject BuildWaiter(Restaurant restaurant)
        {
            Transform home = Marker(world, "GarsonYeri", WaiterHome);
            var root = Empty("Garson", world, WaiterHome);
            var pivot = Empty("Model", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(0f, 170f, 0f);
            Character(pivot.transform, Townsfolk.Waiter, out Animator animator);
            CarryPose hands = BuildHands(root, pivot.transform, out GameObject[] carried);

            var waiter = root.AddComponent<Waiter>();
            Set(waiter, "harbor", harbor);
            Set(waiter, "restaurant", restaurant);
            Set(waiter, "model", pivot.transform);
            Set(waiter, "animator", animator);
            Set(waiter, "home", home);
            Set(waiter, "corridorX", WaiterCorridorX);
            Set(waiter, "aisleZ", AisleZ);
            Set(waiter, "dishes", carried);
            Set(waiter, "pose", hands);
            root.SetActive(false);
            return root;
        }

        private (GameObject, GameObject) BuildTourBoat(Transform systems)
        {
            var root = Empty("TuristTeknesi", world, TourDock);
            Transform hull = Empty("Govde", root.transform).transform;
            var shell = new MeshKit();
            shell.Hull(p.Blue, p.PlankA, CustomerHull);
            Rim(shell, p.Yellow, CustomerHull, 0.03f, 0.11f);
            Part("Kabuk", hull, shell, default, true, "TourShell");
            var details = new MeshKit();
            CustomerDetails(details, p, 4);
            Part("Ayrintilar", hull, details, default, true, "TourDetails");

            ParticleSystem wake = Wake(root.transform, new Vector3(0f, 0.08f, -1.9f), 1f);
            var motion = root.AddComponent<BoatMotion>();
            Set(motion, "hull", hull);
            Set(motion, "wake", wake);
            boatMotions.Add(motion);

            var manager = Empty("TuristTeknesiYonetimi", systems);
            var tour = manager.AddComponent<TourBoat>();
            Set(tour, "boat", motion);
            Set(tour, "sounds", sounds);
            Set(tour, "dockHeading", Vector3.forward);
            Set(tour, "arrivalPath", new[]
            {
                new Vector3(-38f, 0f, -2f), new Vector3(-24f, 0f, -4.5f), new Vector3(-15.7f, 0f, -6.9f), TourDock
            });
            return (root, manager);
        }

        /// <summary>Terrace Lights: terasın üstünde ampul dizileri, köşelerde çiçeklikler ve masalarda mumlar.</summary>
        private GameObject BuildTerraceDecor()
        {
            var root = Empty("TerasSusleri", world);
            NightMaterials();
            var lights = new Lights();
            var wire = new MeshKit();
            var southWest = new Vector3(-12.2f, 2.5f, -4.68f);
            var southEast = new Vector3(-5.2f, 2.5f, -4.68f);
            var middle = new Vector3(-8.7f, 2.7f, -4.72f);
            wire.Beam(p.WoodDark, new Vector3(middle.x, DeckY, middle.z), middle, 0.09f);
            Garland(wire, lights, southWest, middle, 8, 0.26f);
            Garland(wire, lights, middle, southEast, 8, 0.26f);
            Garland(wire, lights, southWest, new Vector3(-12.2f, 2.55f, -0.5f), 10, 0.3f);
            Garland(wire, lights, southEast, new Vector3(-5.2f, 2.55f, -0.5f), 10, 0.3f);
            wire.Beam(p.WoodDark, new Vector3(-12.2f, DeckY, -0.5f), new Vector3(-12.2f, 2.55f, -0.5f), 0.08f);
            wire.Beam(p.WoodDark, new Vector3(-5.2f, DeckY, -0.5f), new Vector3(-5.2f, 2.55f, -0.5f), 0.08f);
            foreach (Vector3 at in new[] { new Vector3(-9.9f, DeckY, -4.55f), new Vector3(-7.45f, DeckY, -4.55f) })
            {
                wire.Box(p.PlankB, at + Vector3.up * 0.14f, new Vector3(0.62f, 0.28f, 0.26f));
                for (int i = 0; i < 5; i++)
                {
                    wire.Ball(p.Green, at + new Vector3(-0.24f + i * 0.12f, 0.32f, 0f), Vector3.one * 0.09f);
                    wire.Ball(i % 2 == 0 ? p.Pink : p.Yellow, at + new Vector3(-0.24f + i * 0.12f, 0.43f, (i % 2) * 0.05f), Vector3.one * 0.055f);
                }
            }

            foreach (Vector3 table in TablePositions)
            {
                Vector3 candle = table + new Vector3(-0.28f, 0.66f, 0.16f);
                wire.Cylinder(p.White, candle, 0.035f, 0.13f, 6);
                wire.Ball(p.Glow, candle + Vector3.up * 0.17f, Vector3.one * 0.035f);
                lights.Halo.Halo(candle + Vector3.up * 0.18f, 0.28f, Warm * 0.8f, 0.2f);
            }

            Part("TerasAmpulleri", root.transform, wire, default, false, "TerraceGarland");
            PlaceLights("TerasSusIsik", root.transform, lights);
            root.SetActive(false);
            return root;
        }

        // ---------------------------------------------------------------- Teras inşaatı

        private PierExpansion BuildTerrace()
        {
            var root = Empty("RestoranTerasi", world);

            // Eski avlu eşyaları (ada kurulurken toplanır) teras yapılınca kalkar.

            var frame = new MeshKit();
            Vector2[] posts =
            {
                new Vector2(-12.42f, -0.5f), new Vector2(-12.42f, -2.55f), new Vector2(-12.42f, -4.9f), new Vector2(-9.9f, -4.9f),
                new Vector2(-7.45f, -4.9f), new Vector2(-4.98f, -4.9f), new Vector2(-4.98f, -3.2f)
            };
            foreach (Vector2 post in posts)
            {
                frame.Cylinder(p.WoodDark, new Vector3(post.x, -1.3f, post.y), 0.16f, 2.02f, 8, p.PlankC);
                frame.Cylinder(p.Rope, new Vector3(post.x, 0.48f, post.y), 0.19f, 0.09f, 8);
            }

            frame.Box(p.WoodDark, new Vector3(-8.7f, 0.39f, -4.86f), new Vector3(7.4f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-12.38f, 0.39f, -2.65f), new Vector3(0.2f, 0.2f, 4.5f));
            frame.Box(p.WoodDark, new Vector3(-5.02f, 0.39f, -3.3f), new Vector3(0.2f, 0.2f, 3.2f));
            Transform frameRoot = Empty("RestoranIskelet", root.transform).transform;
            Part("RestoranIskeletGovdesi", frameRoot, frame, default, true, "TerraceFrame");

            Mesh PlankMesh(string name, Material material, Vector3 size, out Material[] materials)
            {
                var kit = new MeshKit();
                kit.Box(material, Vector3.zero, size);
                materials = kit.Materials;
                return HarborAssets.Save(name, kit.ToMesh(name));
            }

            Mesh plankA = PlankMesh("TerracePlankA", p.PlankC, new Vector3(0.5f, 0.14f, 4.5f), out Material[] aMaterials);
            Mesh plankB = PlankMesh("TerracePlankB", p.PlankA, new Vector3(0.5f, 0.14f, 4.58f), out Material[] bMaterials);
            const int count = 14;
            var planks = new Transform[count];
            Transform deck = Empty("RestoranTahtalar", root.transform).transform;
            for (int i = 0; i < count; i++)
            {
                bool odd = i % 2 == 1;
                planks[i] = Instance("Tahta" + i, deck, odd ? plankB : plankA, odd ? bMaterials : aMaterials,
                    new Vector3(-5.05f - 0.26f - i * 0.521f, DeckY - 0.072f, -2.6f)).transform;
            }

            var extras = new MeshKit();
            var lamps = new[] { new Vector3(-12.2f, DeckY, -4.68f), new Vector3(-5.2f, DeckY, -4.68f) };
            foreach (Vector3 lamp in lamps)
            {
                Lantern(extras, p, lamp, 1.7f);
                Block(lamp.x, lamp.z, 0.12f);
            }

            // Güney kenarında alçak korkuluk.
            for (int i = 0; i <= 10; i++)
            {
                float x = -11.75f + i * 0.62f;
                extras.Beam(p.White, new Vector3(x, DeckY, -4.8f), new Vector3(x, DeckY + 0.42f, -4.8f), 0.06f);
            }

            extras.Beam(p.Teal, new Vector3(-11.8f, DeckY + 0.44f, -4.8f), new Vector3(-5.55f, DeckY + 0.44f, -4.8f), 0.08f);
            // Turist teknesine geçiş tahtası.
            extras.Box(p.PlankB, new Vector3(-12.65f, 0.56f, -2.5f), new Vector3(0.72f, 0.08f, 0.62f));
            RestaurantFront(extras);
            GameObject decorations = Part("RestoranSusleri", root.transform, extras, default, true, "RestaurantDecor");
            RestaurantLights(decorations.transform);

            // Editörde başlangıç görünümü; Play modunda PierExpansion yönetir.
            frameRoot.gameObject.SetActive(false);
            foreach (Transform plank in planks) plank.gameObject.SetActive(false);
            decorations.SetActive(false);

            var component = root.AddComponent<PierExpansion>();
            Set(component, "effects", effects);
            Set(component, "sounds", sounds);
            Set(component, "teaser", oldYard.gameObject);
            Set(component, "frame", frameRoot);
            Set(component, "planks", planks);
            Set(component, "decorations", decorations);
            return component;
        }

        /// <summary>Evin restorana dönüşen yüzü: çizgili tente, yemek tabelası ve çiçek saksıları.</summary>
        private void RestaurantFront(MeshKit kit)
        {
            var hut = new Vector3(-9.1f, 0.6f, 4.45f);
            Quaternion turn = Quaternion.Euler(0f, 14f, 0f);
            Vector3 H(float x, float y, float z) => hut + turn * new Vector3(x, y, z);

            // Ön cephe boyunca tente.
            for (int i = 0; i < 10; i++)
                kit.Box(i % 2 == 0 ? p.Teal : p.White, H(-1.44f + i * 0.32f, 1.74f, -1.52f), new Vector3(0.32f, 0.08f, 0.78f),
                    turn * Quaternion.Euler(-17f, 0f, 0f));
            for (int i = 0; i < 10; i++)
                kit.Box(i % 2 == 0 ? p.Teal : p.White, H(-1.44f + i * 0.32f, 1.55f, -1.9f), new Vector3(0.32f, 0.14f, 0.05f), turn);

            // Çatının üstünde büyük yemek tabelası.
            kit.Box(p.Cream, H(0f, 2.82f, -1.28f), new Vector3(1.9f, 0.72f, 0.1f), turn);
            kit.Box(p.Coral, H(0f, 3.22f, -1.28f), new Vector3(2.02f, 0.1f, 0.14f), turn);
            kit.Box(p.Coral, H(0f, 2.42f, -1.28f), new Vector3(2.02f, 0.1f, 0.14f), turn);
            Fish(kit, p, H(-0.2f, 2.82f, -1.4f), turn * Quaternion.Euler(0f, 90f, 0f), 1.35f, p.Levrek);
            CatchCrab(kit, p, H(0.55f, 2.82f, -1.42f), 0.95f);

            foreach (float x in new[] { -1.35f, 1.35f })
            {
                kit.Frustum(p.Coral, H(x, 0.02f, -1.5f), 0.13f, 0.18f, 0.26f, 8, Quaternion.identity);
                kit.Ball(p.Green, H(x, 0.4f, -1.5f), Vector3.one * 0.17f);
                kit.Ball(p.Pink, H(x + 0.07f, 0.52f, -1.56f), Vector3.one * 0.06f);
            }
        }
    }
}
