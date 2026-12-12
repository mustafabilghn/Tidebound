using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Levrek Koyu: satın alınınca döşenen güverte, güneydeki av ucu, gezen sürü, levrek tezgâhı ve batıdan yanaşan
    /// alıcılar.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Tezgâh batı kenarında; alıcılar batıdan gelir, sardalya tekneleriyle karşılaşmaz.
        private static readonly Vector3 BassCounter = new Vector3(-7.4f, DeckY, -6.9f);
        private static readonly Vector3 BassDrop = new Vector3(-7.4f, DeckY, -8.4f);
        private static readonly Vector3 BassMoney = new Vector3(-5.25f, DeckY, -6.6f);
        // Levrek Teknesi jetinin doğusunda yanaşır ve güneydeki sularda avlanır.
        private static readonly Vector3 BassBoatDock = new Vector3(0.9f, 0f, -11.6f);
        private static readonly Vector3 BassGround = new Vector3(4.8f, 0f, -17.3f);
        private static readonly Vector3 BassDock = new Vector3(-10.35f, 0f, -8f);

        // Sürünün gezdiği üç yer: güney ucu, güney kenarı, doğu kenarı.
        private static readonly Vector3[] BassRings =
        {
            new Vector3(-2.4f, DeckY, -11.75f), new Vector3(-5.35f, DeckY, -9.1f), new Vector3(-2.15f, DeckY, -7.7f)
        };

        private static readonly Vector3[] BassWaters =
        {
            new Vector3(-2.4f, 0.06f, -14.8f), new Vector3(-5.35f, 0.06f, -12.2f), new Vector3(0.75f, 0.06f, -7.7f)
        };

        /// <summary>İlerleme bileşeninin bağlanacağı parçalar.</summary>
        private sealed class LevrekBay
        {
            public GameObject[] Reveal;
            public FishingSpot Spot;
            public CustomerBoatDirector Buyers;
            public Transform SpotTarget;
            public Transform CounterTarget;
            public Transform MoneyTarget;
            public GameObject[] BaitParts;
            public GameObject Cashier;
            public AutoFishingBoat Boat;
            public GameObject BoatNetParts;
            public GameObject BoatEngineParts;
            public GameObject Golden;
        }

        /// <summary>Zeminde duran balık halkası, ilerleme göstergesi ve su noktası.</summary>
        private FishingSpot Spot(string name, FishKind kind, Vector3 position, Vector3 waterAt, HarborPlayer player,
            FishingRig rig, FishStack basket)
        {
            var root = Empty(name, world, position);

            var ring = new MeshKit();
            ring.Ring(p.Marker, Vector3.zero, 0.8f, 0.95f, 28);
            Vector3 below = Vector3.down;
            ring.Triangle(p.Marker, below, new Vector3(-0.16f, 0f, 0f), new Vector3(0.12f, 0f, 0.22f), new Vector3(0.38f, 0f, 0f));
            ring.Triangle(p.Marker, below, new Vector3(-0.16f, 0f, 0f), new Vector3(0.38f, 0f, 0f), new Vector3(0.12f, 0f, -0.22f));
            ring.Triangle(p.Marker, below, new Vector3(-0.14f, 0f, 0f), new Vector3(-0.38f, 0f, 0.18f), new Vector3(-0.38f, 0f, -0.18f));
            GameObject marker = Part("Isaret", root.transform, ring, new Vector3(0f, 0.012f, 0f), false, "FishingMarker");

            // Halka oyuncunun sepet sayacıyla çakışmasın diye yana konur.
            RectTransform progress = ui.WorldPanel("Ilerleme", root.transform, position + new Vector3(-1.35f, 1.75f, 0.6f),
                new Vector2(100f, 100f), 0.85f, camera);
            ui.Image("Zemin", progress, new Vector2(0.5f, 0.5f), Vector2.zero, progress.sizeDelta, ui.Disc, HarborUi.Ink);
            Image fill = ui.Image("Dolum", progress, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f), ui.Ring, HarborHud.GoldColor);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;
            Image icon = ui.Image("Balik", progress, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f), ui.Fish, Color.white);
            if (kind == FishKind.Bass) icon.color = new Color(0.62f, 1f, 0.6f);
            progress.gameObject.SetActive(false);

            Transform water = Empty("SuNoktasi", root.transform, waterAt - position).transform;

            var spot = root.AddComponent<FishingSpot>();
            Set(spot, "harbor", harbor);
            Set(spot, "player", player);
            Set(spot, "rig", rig);
            Set(spot, "waterPoint", water);
            Set(spot, "basket", basket);
            Set(spot, "effects", effects);
            Set(spot, "hud", hud);
            Set(spot, "sounds", sounds);
            Set(spot, "kind", kind);
            Set(spot, "progressRoot", progress.gameObject);
            Set(spot, "progressFill", fill);
            Set(spot, "marker", marker.transform);
            return spot;
        }

        private LevrekBay BuildLevrekBay(Transform systems, HarborPlayer player, FishingRig rig, FishStack basket,
            Transform playerPocket)
        {
            FishStack counter = BuildCounter("LevrekTezgahi", FishKind.Bass, BassCounter, p.Green, p.Levrek, bassMaterials,
                "BassCounter");
            GameObject drop = BuildDropZone("LevrekTezgahaBirak", FishKind.Bass, BassDrop, player, basket, counter);
            // Levrek Kasiyeri: paranın güneyinde durur; Levrek Kasiyeri yükseltmesine kadar görünmez.
            GameObject bassCashier = BuildCashier("LevrekKasiyeri", BassCashierPosition, 12f, Townsfolk.BassCashier,
                out Transform bassPocket);
            MoneyPile money = BuildMoney("LevrekPara", FishKind.Bass, BassMoney, player, playerPocket, bassPocket);
            CustomerBoatDirector buyers = BuildCustomerBoat("LevrekAlicisi", FishKind.Bass, systems, counter, money, new[]
            {
                new Vector3(-31f, 0f, -17f), new Vector3(-19f, 0f, -12.5f), new Vector3(-12.2f, 0f, -10.4f), BassDock
            }, new[]
            {
                BassDock, new Vector3(-11.9f, 0f, -7.4f), new Vector3(-13.8f, 0f, -11f), new Vector3(-30f, 0f, -19f)
            });
            buyers.enabled = false;

            FishingSpot spot = Spot("LevrekNoktasi", FishKind.Bass, BassRings[0], BassWaters[0], player, rig, basket);

            // Sürü: suda zıplayan birkaç levrek.
            Transform school = Empty("LevrekSurusu", world, BassWaters[0]).transform;
            var bait = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                var jumper = Empty("Ziplayan" + i, school).AddComponent<FishJumper>();
                GameObject fish = Instance("Levrek", jumper.transform, fishMesh, bassMaterials, Vector3.zero);
                fish.transform.localScale = Vector3.one * 1.35f;
                Set(jumper, "fish", fish.transform);
                Set(jumper, "effects", effects);
                Set(jumper, "sounds", sounds);
                Set(jumper, "radius", 0.9f);
                Set(jumper, "pause", new Vector2(0.15f, 1.1f));
                Set(jumper, "jumpHeight", 0.85f);
                // Yem Sepeti ile sürü büyür: son üç balık başta yoktur.
                if (i < 3) continue;
                jumper.gameObject.SetActive(false);
                bait.Add(jumper.gameObject);
            }

            // Açılış parıltısı halkanın üstünde belirsin diye ilk noktaya konur.
            var manager = Empty("SuruYonetimi", world, BassRings[0]).AddComponent<FishSchool>();
            Set(manager, "harbor", harbor);
            Set(manager, "spot", spot);
            Set(manager, "waterPoint", spot.transform.Find("SuNoktasi"));
            Set(manager, "school", school);
            Set(manager, "effects", effects);
            Set(manager, "sounds", sounds);
            Set(manager, "ringSpots", BassRings);
            Set(manager, "waterSpots", BassWaters);

            // Yem Sepeti: güney kenarda yem kovası (sürüyle birlikte belirir).
            var bucket = new MeshKit();
            bucket.Frustum(p.Metal, Vector3.zero, 0.2f, 0.28f, 0.42f, 9, Quaternion.identity, p.RockDark);
            Fish(bucket, p, new Vector3(0.02f, 0.5f, 0f), Quaternion.Euler(-35f, 90f, 0f), 1f, p.Levrek);
            Fish(bucket, p, new Vector3(-0.08f, 0.46f, 0.1f), Quaternion.Euler(-20f, 20f, 0f), 0.8f, p.Levrek);
            bait.Add(Part("YemKovasi", world, bucket, new Vector3(-3.95f, DeckY, -9.65f), true, "BaitBucket"));

            GameObject golden = BuildGoldenBass(school, spot, playerPocket);

            // Levrek Teknesi: jetinin doğusunda yanaşır, güneydeki levrek sularında avlanır.
            AutoFishingBoat boat = BuildAutoBoat("LevrekOtoTekne", FishKind.Bass, BassBoatDock, Vector3.forward, systems, counter,
                new[]
                {
                    new Vector3(16f, 0f, -27f), new Vector3(9f, 0f, -20.5f), new Vector3(3f, 0f, -15.8f),
                    new Vector3(1.6f, 0f, -13.2f), BassBoatDock
                }, new[]
                {
                    BassBoatDock, new Vector3(2.2f, 0f, -11.8f), new Vector3(3.7f, 0f, -14.2f), BassGround
                }, new[]
                {
                    BassGround, new Vector3(3.4f, 0f, -15f), new Vector3(2f, 0f, -12.9f), BassBoatDock
                }, out GameObject boatNet, out GameObject boatEngine);
            FishingGround("LevrekAvAlani", BassGround, 2.8f, 3, 0.1f);

            Transform targets = Empty("LevrekHedefleri", world).transform;
            var bay = new LevrekBay
            {
                BaitParts = bait.ToArray(),
                Cashier = bassCashier,
                Boat = boat,
                BoatNetParts = boatNet,
                BoatEngineParts = boatEngine,
                Golden = golden,
                Reveal = new[]
                {
                    counter.gameObject, drop, money.gameObject, spot.gameObject, school.gameObject, manager.gameObject
                },
                Spot = spot,
                Buyers = buyers,
                // Halkayla birlikte taşınır.
                SpotTarget = Empty("Hedef", spot.transform, new Vector3(0f, 3.3f - DeckY, 0f)).transform,
                CounterTarget = Empty("Hedef_Tezgah", targets, BassDrop + Vector3.up * 2.7f).transform,
                MoneyTarget = Empty("Hedef_Para", targets, BassMoney + Vector3.up * 2.2f).transform
            };

            // Koy satın alınana kadar görünmez.
            foreach (GameObject item in bay.Reveal) item.SetActive(false);
            return bay;
        }

        /// <summary>
        /// Altın Levrek: sürüyle birlikte gezen büyük, parlak bir zıplayan balık ve onu ara sıra ortaya çıkaran
        /// yönetim nesnesi (yükseltme alınana kadar ikisi de kapalıdır).
        /// </summary>
        private GameObject BuildGoldenBass(Transform school, FishingSpot spot, Transform playerPocket)
        {
            var jumper = Empty("AltinZiplayan", school).AddComponent<FishJumper>();
            GameObject fish = Instance("AltinLevrek", jumper.transform, fishMesh, new[] { p.Gold, p.Orange }, Vector3.zero);
            fish.transform.localScale = Vector3.one * 2.1f;
            Set(jumper, "fish", fish.transform);
            Set(jumper, "effects", effects);
            Set(jumper, "sounds", sounds);
            Set(jumper, "radius", 0.5f);
            Set(jumper, "pause", new Vector2(0.1f, 0.35f));
            Set(jumper, "jumpHeight", 1.5f);
            jumper.gameObject.SetActive(false);

            var manager = Empty("AltinLevrekYonetimi", world, BassRings[0]).AddComponent<GoldenBass>();
            Set(manager, "harbor", harbor);
            Set(manager, "spot", spot);
            Set(manager, "jumper", jumper.gameObject);
            Set(manager, "playerPocket", playerPocket);
            Set(manager, "effects", effects);
            Set(manager, "sounds", sounds);
            manager.gameObject.SetActive(false);
            return manager.gameObject;
        }

        // ---------------------------------------------------------------- İskele inşaatı

        private PierExpansion BuildExpansion()
        {
            var root = Empty("LevrekIskelesi", world);

            var teaser = Empty("Hazirlik", root.transform);
            var old = new MeshKit();
            Vector2[] stubs =
            {
                new Vector2(-3.6f, -3.7f), new Vector2(-1.3f, -5.7f), new Vector2(-8.5f, -5.7f), new Vector2(-8.5f, -9.7f),
                new Vector2(-3.7f, -12.3f), new Vector2(-1.3f, -12.3f)
            };
            for (int i = 0; i < stubs.Length; i++)
                old.Cylinder(p.WoodOld, new Vector3(stubs[i].x, -1.3f, stubs[i].y), 0.17f, 1.6f + (i * 7 % 4) * 0.12f, 7, p.PlankB);
            Part("EskiKaziklar", teaser.transform, old, default, true, "ExpansionOld");

            var frame = new MeshKit();
            Vector2[] posts =
            {
                new Vector2(-3.82f, -3.6f), new Vector2(-0.98f, -3.6f), new Vector2(-0.98f, -5.6f), new Vector2(-6.2f, -5.32f),
                new Vector2(-8.87f, -5.5f), new Vector2(-8.87f, -7.7f), new Vector2(-8.87f, -9.9f), new Vector2(-6.4f, -10.07f),
                new Vector2(-3.9f, -10.07f), new Vector2(-0.98f, -9.9f), new Vector2(-3.85f, -12.55f), new Vector2(-0.98f, -12.55f)
            };
            foreach (Vector2 post in posts)
            {
                frame.Cylinder(p.WoodDark, new Vector3(post.x, -1.3f, post.y), 0.17f, 2.04f, 8, p.PlankC);
                frame.Cylinder(p.Rope, new Vector3(post.x, 0.5f, post.y), 0.2f, 0.09f, 8);
            }

            frame.Box(p.WoodDark, new Vector3(-3.6f, 0.4f, -3.55f), new Vector3(0.2f, 0.2f, 3.7f));
            frame.Box(p.WoodDark, new Vector3(-1.2f, 0.4f, -7.1f), new Vector3(0.2f, 0.2f, 10.8f));
            frame.Box(p.WoodDark, new Vector3(-6.25f, 0.4f, -5.5f), new Vector3(5f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-4.95f, 0.4f, -9.9f), new Vector3(7.6f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-8.7f, 0.4f, -7.7f), new Vector3(0.2f, 0.2f, 4.4f));
            frame.Box(p.WoodDark, new Vector3(-3.6f, 0.4f, -11.25f), new Vector3(0.2f, 0.2f, 2.5f));
            frame.Box(p.WoodDark, new Vector3(-2.4f, 0.4f, -12.45f), new Vector3(2.7f, 0.2f, 0.2f));
            Transform frameRoot = Empty("Iskelet", root.transform).transform;
            Part("IskeletGovdesi", frameRoot, frame, default, true, "ExpansionFrame");

            Mesh PlankMesh(string name, Material material, Vector3 size, out Material[] materials)
            {
                var kit = new MeshKit();
                kit.Box(material, Vector3.zero, size);
                materials = kit.Materials;
                return HarborAssets.Save(name, kit.ToMesh(name));
            }

            Mesh shortA = PlankMesh("PlankShortA", p.PlankC, new Vector3(2.65f, 0.14f, 0.475f), out Material[] shortAMaterials);
            Mesh shortB = PlankMesh("PlankShortB", p.PlankA, new Vector3(2.75f, 0.14f, 0.475f), out Material[] shortBMaterials);
            Mesh longA = PlankMesh("PlankLongA", p.PlankC, new Vector3(0.47f, 0.14f, 4.6f), out Material[] longAMaterials);
            Mesh longB = PlankMesh("PlankLongB", p.PlankA, new Vector3(0.47f, 0.14f, 4.7f), out Material[] longBMaterials);

            // Döşeme sırası: ana iskeleden güverteye, güverte doğudan batıya, en son av ucu.
            const int neck = 7, deckCount = 15, tip = 5;
            var planks = new Transform[neck + deckCount + tip];
            Transform deck = Empty("Tahtalar", root.transform).transform;
            Transform Short(int index, float z) => Instance("Tahta" + index, deck, index % 2 == 1 ? shortB : shortA,
                index % 2 == 1 ? shortBMaterials : shortAMaterials, new Vector3(-2.4f, DeckY - 0.072f, z)).transform;

            for (int i = 0; i < neck; i++) planks[i] = Short(i, -1.96f - i * 0.52f);
            for (int i = 0; i < deckCount; i++)
            {
                bool odd = i % 2 == 1;
                planks[neck + i] = Instance("Tahta" + (neck + i), deck, odd ? longB : longA, odd ? longBMaterials : longAMaterials,
                    new Vector3(-1.1f - 0.257f - i * 0.513f, DeckY - 0.07f, -7.7f)).transform;
            }

            for (int i = 0; i < tip; i++) planks[neck + deckCount + i] = Short(neck + deckCount + i, -10.26f - i * 0.52f);

            var extras = new MeshKit();
            Lantern(extras, p, new Vector3(-8.52f, DeckY, -9.68f), 1.7f);
            Lantern(extras, p, new Vector3(-8.52f, DeckY, -5.7f), 1.7f);
            Lantern(extras, p, new Vector3(-1.38f, DeckY, -12.25f), 1.7f);
            Crate(extras, p, new Vector3(-4.5f, DeckY, -5.85f), 0.62f, 12f);
            Crate(extras, p, new Vector3(-4.46f, DeckY + 0.62f, -5.87f), 0.42f, -20f);
            Barrel(extras, p, new Vector3(-6f, DeckY, -5.78f), 0.8f);
            // Bayrak arka kenarda: önde dursaydı oyuncuyu ve halkayı kapatırdı.
            extras.Beam(p.WoodDark, new Vector3(-5.25f, DeckY, -5.6f), new Vector3(-5.25f, 3f, -5.6f), 0.1f);
            extras.Sheet(p.Green, new Vector3(-5.25f, 3f, -5.6f), new Vector3(-5.25f, 2.35f, -5.6f), new Vector3(-4.2f, 2.68f, -5.6f));
            GameObject decorations = Part("Susler", root.transform, extras, default, true, "ExpansionDecor");
            BayLights(decorations.transform);
            Block(-8.52f, -9.68f, 0.12f);
            Block(-8.52f, -5.7f, 0.12f);
            Block(-1.38f, -12.25f, 0.12f);
            Block(-4.5f, -5.85f, 0.45f);
            Block(-6f, -5.78f, 0.3f);
            Block(-5.25f, -5.6f, 0.08f);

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
