using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Yengeç Koyu: adanın batısında, satın alınınca döşenen tahta yol ve güverte; dört tuzak, yengeç tezgâhı,
    /// kuzeyden yanaşan alıcılar, kasiyer ve yardımcı.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Yükseltme noktası adanın batı kıyısında, tahta yolun başında; koy açılınca noktalar güverteye geçer.
        private static readonly Vector3 CrabCovePadPosition = new Vector3(-9.4f, 0.64f, 0.9f);
        private static readonly Vector3 CrabPadPosition = new Vector3(-19.2f, DeckY, 2.4f);
        private static readonly Vector3 CrabCounter = new Vector3(-19f, DeckY, 6.4f);
        private static readonly Vector3 CrabDrop = new Vector3(-19f, DeckY, 4.8f);
        private static readonly Vector3 CrabMoney = new Vector3(-17.5f, DeckY, 4.6f);
        private static readonly Vector3 CrabCashierPosition = new Vector3(-17.4f, DeckY, 6.1f);
        private static readonly Vector3 HelperRest = new Vector3(-17.6f, DeckY, 3.1f);
        private static readonly Vector3 CrabDock = new Vector3(-19.4f, 0f, 8.95f);

        // Tuzaklar: halka güvertede, kafes sudaki noktaya atılır. İlk ikisi koyla gelir, son ikisi More Traps ile.
        private static readonly Vector3[] TrapRings =
        {
            new Vector3(-21.85f, DeckY, 1.5f), new Vector3(-21.85f, DeckY, 4f),
            new Vector3(-18f, DeckY, 0.55f), new Vector3(-21.85f, DeckY, 6.5f)
        };

        private static readonly Vector3[] TrapWaters =
        {
            new Vector3(-24.5f, 0.06f, 1.4f), new Vector3(-24.5f, 0.06f, 4.1f),
            new Vector3(-17.8f, 0.06f, -2.4f), new Vector3(-24.5f, 0.06f, 6.8f)
        };

        /// <summary>İlerleme bileşeninin bağlanacağı parçalar.</summary>
        private sealed class CrabBay
        {
            public GameObject[] Reveal;
            public CustomerBoatDirector Buyers;
            public CrabTrap[] Traps;
            public Transform[] TrapTargets;
            public GameObject[] ExtraTraps;
            public GameObject[] Bait;
            public GameObject Cashier;
            public GameObject Helper;
            public GameObject[] HelperCrate;
            public Transform CounterTarget;
            public Transform MoneyTarget;
        }

        private CrabBay BuildCrabCove(Transform systems, HarborPlayer player, FishStack basket, Transform playerPocket)
        {
            FishStack counter = BuildCounter("YengecTezgahi", FishKind.Crab, CrabCounter, p.Orange, p.Orange, crabMaterials,
                "CrabCounter");
            GameObject drop = BuildDropZone("YengecTezgahaBirak", FishKind.Crab, CrabDrop, player, basket, counter);

            GameObject cashier = BuildCashier("YengecKasiyeri", CrabCashierPosition, 205f, Townsfolk.CrabCashier,
                out Transform cashierPocket);
            MoneyPile money = BuildMoney("YengecPara", FishKind.Crab, CrabMoney, player, playerPocket, cashierPocket);
            CustomerBoatDirector buyers = BuildCustomerBoat("YengecAlicisi", FishKind.Crab, systems, counter, money, new[]
            {
                new Vector3(-44f, 0f, 22f), new Vector3(-31f, 0f, 14f), new Vector3(-25f, 0f, 9.4f), CrabDock
            }, new[]
            {
                CrabDock, new Vector3(-15.8f, 0f, 10.2f), new Vector3(-18.6f, 0f, 12.2f), new Vector3(-27f, 0f, 13.4f),
                new Vector3(-44f, 0f, 23f)
            });
            // Yanaşma yeri güvertenin kuzey kenarı boyunca uzanır.
            Set(buyers, "dockHeading", Vector3.right);
            buyers.enabled = false;

            var traps = new CrabTrap[TrapRings.Length];
            for (int i = 0; i < traps.Length; i++) traps[i] = BuildTrap(i, player, basket);

            var bait = new List<GameObject>();
            foreach (Vector3 at in new[] { new Vector3(-20.9f, DeckY, 2.75f), new Vector3(-20.9f, DeckY, 5.3f) })
            {
                var bucket = new MeshKit();
                bucket.Frustum(p.Metal, Vector3.zero, 0.15f, 0.21f, 0.3f, 9, Quaternion.identity, p.RockDark);
                Fish(bucket, p, new Vector3(0.02f, 0.36f, 0f), Quaternion.Euler(-35f, 90f, 0f), 0.75f);
                bait.Add(Part("TuzakYemi" + bait.Count, world, bucket, at, true, "TrapBait"));
            }

            GameObject helper = BuildHelper(traps, counter, out GameObject bigCrate);

            Transform targets = Empty("YengecHedefleri", world).transform;
            var trapTargets = new Transform[traps.Length];
            for (int i = 0; i < traps.Length; i++)
                trapTargets[i] = Marker(targets, "Hedef_Tuzak" + i, TrapRings[i] + Vector3.up * 2.7f);

            var bay = new CrabBay
            {
                Reveal = new[]
                {
                    counter.gameObject, drop, money.gameObject, traps[0].gameObject, traps[1].gameObject
                },
                Buyers = buyers,
                Traps = traps,
                TrapTargets = trapTargets,
                ExtraTraps = new[] { traps[2].gameObject, traps[3].gameObject },
                Bait = bait.ToArray(),
                Cashier = cashier,
                Helper = helper,
                HelperCrate = new[] { bigCrate },
                CounterTarget = Marker(targets, "Hedef_Tezgah", CrabDrop + Vector3.up * 2.7f),
                MoneyTarget = Marker(targets, "Hedef_Para", CrabMoney + Vector3.up * 2.2f)
            };

            // Koy satın alınana kadar görünmez.
            foreach (GameObject item in bay.Reveal) item.SetActive(false);
            foreach (GameObject item in bay.ExtraTraps) item.SetActive(false);
            foreach (GameObject item in bay.Bait) item.SetActive(false);
            return bay;
        }

        /// <summary>Dünya üzerinde dolan yuvarlak gösterge.</summary>
        private GameObject Dial(Transform parent, string name, Vector3 position, float size, Color color, out Image fill)
        {
            RectTransform panel = ui.WorldPanel(name, parent, position, new Vector2(size, size), 0.85f, camera);
            ui.Image("Zemin", panel, new Vector2(0.5f, 0.5f), Vector2.zero, panel.sizeDelta, ui.Disc, HarborUi.Ink);
            fill = ui.Image("Dolum", panel, new Vector2(0.5f, 0.5f), Vector2.zero, panel.sizeDelta * 0.96f, ui.Ring, color);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        private CrabTrap BuildTrap(int index, HarborPlayer player, FishStack basket)
        {
            Vector3 position = TrapRings[index];
            Vector3 waterAt = TrapWaters[index];
            var root = Empty("Tuzak" + index, world, position);

            var ring = new MeshKit();
            ring.Ring(p.Orange, Vector3.zero, 0.78f, 0.92f, 26);
            GameObject marker = Part("Isaret", root.transform, ring, new Vector3(0f, 0.014f, 0f), false, "TrapRing");

            Vector3 toWater = waterAt - position;
            toWater.y = 0f;
            toWater.Normalize();

            // Kafes halkanın su tarafında bekler; oyuncu ortada durur.
            Transform cage = Empty("Kafes", root.transform, toWater * 0.68f).transform;
            var wire = new MeshKit();
            CrabCage(wire, p, Vector3.zero, 0.85f);
            Part("KafesGovdesi", cage, wire, new Vector3(0f, 0.04f, 0f), true, "CrabCage");

            Transform water = Empty("SuNoktasi", root.transform, waterAt - position).transform;

            Transform buoy = Empty("Samandira", root.transform, waterAt - position).transform;
            Transform floating = Empty("Yuzen", buoy).transform;
            var body = new MeshKit();
            body.Frustum(p.Orange, new Vector3(0f, -0.14f, 0f), 0.3f, 0.34f, 0.3f, 9, Quaternion.identity);
            body.Frustum(p.White, new Vector3(0f, 0.16f, 0f), 0.34f, 0.2f, 0.18f, 9, Quaternion.identity);
            body.Beam(p.WoodDark, new Vector3(0f, 0.32f, 0f), new Vector3(0f, 0.78f, 0f), 0.05f);
            body.Sheet(p.Red, new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0.56f, 0f), new Vector3(0.28f, 0.67f, 0f));
            Part("Govde", floating, body, default, true, "TrapBuoy");
            var bob = floating.gameObject.AddComponent<Bobber>();
            Set(bob, "height", 0.07f);
            Set(bob, "tilt", 6f);

            GameObject ready = Instance("HazirYengec", buoy, crabMesh, crabMaterials, new Vector3(0f, 1.1f, 0f));
            ready.transform.localRotation = Quaternion.Euler(-18f, 180f, 0f);
            ready.transform.localScale = Vector3.one * 1.9f;
            ready.SetActive(false);
            buoy.gameObject.SetActive(false);

            GameObject hand = Dial(root.transform, "Ilerleme", position + new Vector3(1.15f, 1.75f, 0.4f), 90f,
                HarborHud.GoldColor, out Image handFill);
            GameObject soak = Dial(root.transform, "Dolma", waterAt + new Vector3(0f, 1.35f, 0f), 62f,
                new Color(1f, 0.6f, 0.2f), out Image soakFill);

            var trap = root.AddComponent<CrabTrap>();
            Set(trap, "harbor", harbor);
            Set(trap, "player", player);
            Set(trap, "basket", basket);
            Set(trap, "effects", effects);
            Set(trap, "hud", hud);
            Set(trap, "sounds", sounds);
            Set(trap, "water", water);
            Set(trap, "marker", marker.transform);
            Set(trap, "cage", cage);
            Set(trap, "buoy", buoy);
            Set(trap, "readyCrab", ready.transform);
            Set(trap, "handRoot", hand);
            Set(trap, "handFill", handFill);
            Set(trap, "soakRoot", soak);
            Set(trap, "soakFill", soakFill);
            return trap;
        }

        private GameObject BuildHelper(CrabTrap[] traps, FishStack counter, out GameObject bigCrate)
        {
            var root = Empty("YengecYardimcisi", world, HelperRest);
            var pivot = Empty("Model", root.transform);
            pivot.transform.localRotation = Quaternion.Euler(0f, 220f, 0f);
            Character(pivot.transform, Townsfolk.CrabHelper, out Animator animator);

            Transform hands = Empty("Kucak", pivot.transform, new Vector3(0f, 0.78f, 0.5f)).transform;
            var tray = new MeshKit();
            tray.Box(p.PlankB, new Vector3(0f, -0.1f, 0f), new Vector3(0.62f, 0.06f, 0.4f));
            tray.Box(p.WoodDark, new Vector3(0f, -0.04f, 0.2f), new Vector3(0.62f, 0.12f, 0.04f));
            tray.Box(p.WoodDark, new Vector3(0f, -0.04f, -0.2f), new Vector3(0.62f, 0.12f, 0.04f));
            Part("Tepsi", hands, tray, default, true, "HelperTray");

            // Bigger Crate: tepsinin çevresine yüksek kasa duvarları ve kırmızı köşe direkleri.
            var walls = new MeshKit();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 2; row++)
                {
                    float y = 0.02f + row * 0.17f;
                    walls.Box(p.PlankA, new Vector3(0f, y, side * 0.22f), new Vector3(0.7f, 0.11f, 0.04f));
                    walls.Box(p.PlankA, new Vector3(side * 0.34f, y, 0f), new Vector3(0.04f, 0.11f, 0.44f));
                }

                for (int end = -1; end <= 1; end += 2)
                    walls.Box(p.Red, new Vector3(side * 0.35f, 0.11f, end * 0.23f), new Vector3(0.08f, 0.4f, 0.08f));
            }

            bigCrate = Part("BuyukKasa", hands, walls, default, true, "HelperCrate");
            bigCrate.SetActive(false);

            int most = Mathf.RoundToInt(Mathf.Max(harbor.Config.trapCatch, harbor.Config.bigTrapCatch) *
                harbor.Config.helperCrateYield) * 2;
            var carried = new GameObject[most];
            for (int i = 0; i < carried.Length; i++)
            {
                var at = new Vector3((i % 2 == 0 ? -0.14f : 0.14f), 0.02f + i / 4 * 0.13f + i % 4 / 2 * 0.05f,
                    (i % 4 < 2 ? 0.07f : -0.08f));
                carried[i] = Instance("TasinanYengec" + i, hands, crabMesh, crabMaterials, at);
                carried[i].transform.localRotation = Quaternion.Euler(0f, 160f + i * 41f, 0f);
                carried[i].transform.localScale = Vector3.one * 0.8f;
                carried[i].SetActive(false);
            }


            var helper = root.AddComponent<CrabHelper>();
            Set(helper, "harbor", harbor);
            Set(helper, "traps", traps);
            Set(helper, "counter", counter);
            Set(helper, "dropPoint", Marker(world, "YardimciTezgahNoktasi", CrabDrop));
            Set(helper, "restPoint", Marker(world, "YardimciDinlenme", HelperRest));
            Set(helper, "model", pivot.transform);
            Set(helper, "animator", animator);
            Set(helper, "hands", hands);
            Set(helper, "carried", carried);
            Set(helper, "sounds", sounds);
            root.SetActive(false);
            return root;
        }

        // ---------------------------------------------------------------- İskele inşaatı

        private PierExpansion BuildCrabPier()
        {
            var root = Empty("YengecIskelesi", world);

            var teaser = Empty("YengecHazirlik", root.transform);
            var old = new MeshKit();
            Vector2[] stubs =
            {
                new Vector2(-15.4f, 0.1f), new Vector2(-17f, -0.4f), new Vector2(-22.8f, -0.35f), new Vector2(-22.8f, 3.6f),
                new Vector2(-22.8f, 7.3f), new Vector2(-17f, 7.3f)
            };
            for (int i = 0; i < stubs.Length; i++)
                old.Cylinder(p.WoodOld, new Vector3(stubs[i].x, -1.3f, stubs[i].y), 0.17f, 1.6f + (i * 7 % 4) * 0.12f, 7, p.PlankB);
            Part("YengecEskiKaziklar", teaser.transform, old, default, true, "CrabOld");

            var frame = new MeshKit();
            Vector2[] posts =
            {
                new Vector2(-15.1f, 0.02f), new Vector2(-15.1f, 1.78f), new Vector2(-16.85f, -0.42f), new Vector2(-19.8f, -0.42f),
                new Vector2(-22.92f, -0.42f), new Vector2(-22.92f, 2.75f), new Vector2(-22.92f, 5.25f), new Vector2(-22.92f, 7.42f),
                new Vector2(-19.8f, 7.42f), new Vector2(-16.85f, 7.42f), new Vector2(-16.85f, 3.5f)
            };
            foreach (Vector2 post in posts)
            {
                frame.Cylinder(p.WoodDark, new Vector3(post.x, -1.3f, post.y), 0.17f, 2.04f, 8, p.PlankC);
                frame.Cylinder(p.Rope, new Vector3(post.x, 0.5f, post.y), 0.2f, 0.09f, 8);
            }

            frame.Box(p.WoodDark, new Vector3(-19.85f, 0.4f, -0.4f), new Vector3(6.2f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-19.85f, 0.4f, 7.4f), new Vector3(6.2f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(-22.85f, 0.4f, 3.5f), new Vector3(0.2f, 0.2f, 7.8f));
            frame.Box(p.WoodDark, new Vector3(-16.85f, 0.4f, 3.5f), new Vector3(0.2f, 0.2f, 7.8f));
            frame.Box(p.WoodDark, new Vector3(-15.4f, 0.42f, 0.12f), new Vector3(2.8f, 0.16f, 0.18f));
            frame.Box(p.WoodDark, new Vector3(-15.4f, 0.42f, 1.68f), new Vector3(2.8f, 0.16f, 0.18f));
            Transform frameRoot = Empty("YengecIskelet", root.transform).transform;
            Part("YengecIskeletGovdesi", frameRoot, frame, default, true, "CrabFrame");

            Mesh PlankMesh(string name, Material material, Vector3 size, out Material[] materials)
            {
                var kit = new MeshKit();
                kit.Box(material, Vector3.zero, size);
                materials = kit.Materials;
                return HarborAssets.Save(name, kit.ToMesh(name));
            }

            Mesh pathA = PlankMesh("CrabPathA", p.PlankC, new Vector3(0.47f, 0.1f, 1.8f), out Material[] pathAMaterials);
            Mesh pathB = PlankMesh("CrabPathB", p.PlankA, new Vector3(0.47f, 0.1f, 1.9f), out Material[] pathBMaterials);
            Mesh deckA = PlankMesh("CrabDeckA", p.PlankC, new Vector3(0.48f, 0.14f, 7.95f), out Material[] deckAMaterials);
            Mesh deckB = PlankMesh("CrabDeckB", p.PlankA, new Vector3(0.48f, 0.14f, 8.05f), out Material[] deckBMaterials);

            // Döşeme sırası: adadan batıya doğru tahta yol, sonra güverte.
            const int path = 12, floor = 12;
            var planks = new Transform[path + floor];
            Transform deck = Empty("YengecTahtalar", root.transform).transform;
            for (int i = 0; i < path; i++)
            {
                bool odd = i % 2 == 1;
                // Adanın üstündeki tahtalar çimenin hemen üzerinde durur.
                planks[i] = Instance("Tahta" + i, deck, odd ? pathB : pathA, odd ? pathBMaterials : pathAMaterials,
                    new Vector3(-10.6f - 0.255f - i * 0.51f, 0.598f, 0.9f)).transform;
            }

            for (int i = 0; i < floor; i++)
            {
                bool odd = i % 2 == 1;
                planks[path + i] = Instance("Tahta" + (path + i), deck, odd ? deckB : deckA, odd ? deckBMaterials : deckAMaterials,
                    new Vector3(-16.72f - 0.256f - i * 0.512f, DeckY - 0.072f, 3.5f)).transform;
            }

            var extras = new MeshKit();
            var lamps = new[]
            {
                new Vector3(-22.75f, DeckY, 7.25f), new Vector3(-16.95f, DeckY, 7.25f), new Vector3(-22.75f, DeckY, -0.25f)
            };
            foreach (Vector3 lamp in lamps)
            {
                Lantern(extras, p, lamp, 1.7f);
                Block(lamp.x, lamp.z, 0.12f);
            }

            Barrel(extras, p, new Vector3(-21f, DeckY, 7.12f), 0.75f);
            Block(-21f, 7.12f, 0.28f);
            Crate(extras, p, new Vector3(-16.98f, DeckY, 2.75f), 0.5f, 14f);
            Block(-16.98f, 2.75f, 0.3f);
            // Yedek kafesler güney kenarda üst üste.
            CrabCage(extras, p, new Vector3(-20.35f, DeckY + 0.02f, -0.08f), 0.9f);
            CrabCage(extras, p, new Vector3(-20.28f, DeckY + 0.35f, -0.1f), 0.72f);
            Block(-20.35f, -0.08f, 0.35f);
            // Tahta yolun başındaki tabela direği ve üstündeki yengeç.
            extras.Beam(p.WoodDark, new Vector3(-16.9f, DeckY, -0.2f), new Vector3(-16.9f, 2.2f, -0.2f), 0.1f);
            extras.Box(p.Cream, new Vector3(-16.9f, 2.25f, -0.2f), new Vector3(0.85f, 0.42f, 0.08f));
            CatchCrab(extras, p, new Vector3(-16.9f, 2.62f, -0.2f), 1.5f);
            GameObject decorations = Part("YengecSusler", root.transform, extras, default, true, "CrabDecor");
            CrabLights(decorations.transform);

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
