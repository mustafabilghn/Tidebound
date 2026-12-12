using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Ufuk adasındaki akvaryum: salon, havuz, camlı tünel, beş duvar tankı, türlerin modelleri ve gölgeleri,
    /// satın alma noktaları, bilet masası ve yürüme alanı. Yerler salonun merkezine göredir.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Ada büyüdü: akvaryum salonu ve bahçesi için yer açıldı. İskele eskisi gibi HorizonIsland'a göredir.
        // Ada yalnız kuzeye (salonun arkasına) büyüdü: güney kıyısı eski yerinde (43,8 - 12,2 = 44,8 - 13,2 = 31,6) kalır,
        // yoksa kıyıdaki iskeleler (dalış iskelesi, tekne halkası) adanın altında kalır.
        /// <summary>
        /// Ufuk adasının ana adadan ne kadar uzağa (kuzeye, +z) taşındığı. Ada, iskeleleri, vapurun rıhtımı, dalış iskelesi ve fener
        /// buna göre durur; vapurun rotası da buna göre uzar. Daha uzak ya da yakın istenirse yalnız bu değer değişir.
        /// </summary>
        public const float HorizonShift = 8f;
        private static readonly Vector2 HorizonCenter = new Vector2(14.5f, 44.8f + HorizonShift);
        private static readonly Vector2 HorizonRadius = new Vector2(21.0f, 13.2f);
        private static readonly Vector2 HorizonLighthouse = new Vector2(32.4f, 40.8f + HorizonShift);
        // Salonun merkezi: eski ada merkezinden (z 43,8) biraz kuzeyde. Ön duvar eskisi gibi kalır, salon arkaya doğru büyür.
        private static readonly Vector2 HallOrigin = new Vector2(14.5f, 43.8f + HorizonShift) + new Vector2(0f, AquariumArt.Out);

        private const float AquariumPadY = 1.17f;
        // Havuz salonun ortasından biraz öne alındı: arkasındaki tank koridoru genişledi.
        private const float PoolShift = AquariumArt.PoolZ;
        // Gomulu hazinenin yeri (salon merkezine gore x, z): adanin bati kiyisi.
        private static readonly Vector2 TreasureAt = new Vector2(-17.0f, -3.0f);

        private static Vector3 HallAt(float x, float y, float z) => new Vector3(HallOrigin.x + x, y, HallOrigin.y + z);

        /// <summary>Adanın üst yüzeyinin köşeleri: MeshKit.Island ile aynı formül (16 köşe, sapma 0,12, tohum 21).</summary>
        private static Vector2[] HorizonOutline()
        {
            var random = new System.Random(21);
            var outline = new Vector2[16];
            var wobble = new float[16];
            for (int i = 0; i < 16; i++) wobble[i] = 1f + (float)random.NextDouble() * 0.12f;
            for (int i = 0; i < 16; i++)
            {
                float angle = i / 16f * Mathf.PI * 2f;
                outline[i] = HorizonCenter + new Vector2(Mathf.Cos(angle) * HorizonRadius.x * wobble[i],
                    Mathf.Sin(angle) * HorizonRadius.y * wobble[i]);
            }

            return outline;
        }

        // Büyük balıklar (Quaternius): dosya, uzunluk, kaç tane, yer, yüzme aralığı, hız.
        private static bool BigSpecies(SpeciesId id, out string file, out float length, out Vector3[] offsets, out Vector3 home,
            out Vector3 range, out float speed)
        {
            const float sy = AquariumArt.SY;
            file = null;
            length = 0f;
            offsets = new[] { Vector3.zero };
            home = Vector3.zero;
            range = Vector3.zero;
            speed = 0f;
            switch (id)
            {
                case SpeciesId.Tuna:
                    file = "Fish1";
                    length = 1.3f;
                    offsets = new[] { Vector3.zero, new Vector3(0.9f, 0.22f, 0.45f), new Vector3(-0.8f, -0.18f, 0.7f) };
                    home = new Vector3(0f, sy + 2.0f, -2.3f);
                    range = new Vector3(5.0f, 0.15f, 0.1f);
                    speed = 0.9f;
                    return true;
                case SpeciesId.Shark:
                    file = "Shark";
                    length = 3.6f;
                    home = new Vector3(-1f, sy + 1.2f, -2.3f);
                    range = new Vector3(3.9f, 0.15f, 0.1f);
                    speed = 0.55f;
                    return true;
                case SpeciesId.Ray:
                    file = "Manta ray";
                    length = 3.6f;
                    home = new Vector3(1.5f, sy + 0.6f, 2.3f);
                    range = new Vector3(4.0f, 0.3f, 0.1f);
                    speed = 0.45f;
                    return true;
            }

            return false;
        }

        private static Transform Stage(Transform hall, string name, AquariumArt art, Action draw, bool shadows,
            out MeshRenderer renderer, out int[] ends)
        {
            Transform stage = Empty("Evre_" + name, hall).transform;
            art.Begin();
            draw();
            ends = art.Ends;
            renderer = Part(name, stage, art.Kit, default, shadows, "Aquarium" + name).GetComponent<MeshRenderer>();
            return stage;
        }

        private Aquarium BuildAquarium(HarborPlayer player, Transform playerPocket)
        {
            var palette = new AquariumPalette(p);
            var art = new AquariumArt(palette);
            Vector3 center = HallAt(0f, 0f, 0f);
            Transform hall = Empty("Akvaryum", world, center).transform;
            var aquarium = hall.gameObject.AddComponent<Aquarium>();

            // ---- Salonun evreleri: sırayla yükselir.
            Transform shell = Stage(hall, "Salon", art, art.Shell, true, out MeshRenderer shellRenderer, out int[] shellEnds);
            Transform pool = Stage(hall, "Havuz", art, art.Pool, true, out _, out _);
            pool.localPosition = new Vector3(0f, AquariumArt.DeckH, PoolShift);
            Transform furnishings = Stage(hall, "Donanim", art, art.Furnishings, true, out MeshRenderer furnishRenderer, out int[] furnishEnds);
            Transform roof = Stage(hall, "Cati", art, art.Roof, false, out MeshRenderer roofRenderer, out int[] roofEnds);

            // ---- Taşınabilir eşyalar: bankların hepsi, saksılar, büyük bitkiler ve fıçılar ayrı nesnedir (Akvaryum/Evre_Donanim/Dekor).
            // Sahnede istenen yere taşınır, döndürülür; engel noktaları (alt nesne "Engel") onunla beraber gider.
            Transform decor = Empty("Dekor", furnishings).transform;
            var blockerPoints = new List<Transform>();
            var blockerRadii = new List<float>();
            void Decor(string name, string meshName, Action draw, Vector2 spot, float yaw, float radius, params float[] blockAt)
            {
                art.Begin();
                draw();
                Mesh mesh = HarborAssets.Save("Aquarium_" + meshName, art.Kit.ToMesh("Aquarium_" + meshName));
                GameObject go = Instance(name, decor, mesh, art.Kit.Materials, new Vector3(spot.x, AquariumArt.FL, spot.y));
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                foreach (float dx in blockAt)
                {
                    Transform point = Empty("Engel", go.transform, new Vector3(dx, 0f, 0f)).transform;
                    blockerPoints.Add(point);
                    blockerRadii.Add(radius);
                }
            }

            for (int i = 0; i < AquariumArt.BenchSpots.Length; i++)
            {
                Vector3 b = AquariumArt.BenchSpots[i];
                // Bank modeli x yönünde uzanır; engel noktaları uzun eksende iki yanda durur (aralarından yürünmesin diye değil, bankın içinden geçilmesin diye).
                Decor("Bank" + i, "Bench", art.BenchModel, new Vector2(b.x, b.y), b.z, 0.5f, -0.55f, 0.55f);
            }

            for (int i = 0; i < AquariumArt.PlanterSpots.Length; i++)
                Decor("Saksi" + i, "Planter" + i, () => art.PlanterModel(i + 1), AquariumArt.PlanterSpots[i], 0f, 0.5f, 0f);
            for (int i = 0; i < AquariumArt.PalmSpots.Length; i++)
                Decor("Bitki" + i, "BigPlant" + i, () => art.BigPlantModel((int)(Mathf.Abs(AquariumArt.PalmSpots[i].x) * 3f)), AquariumArt.PalmSpots[i], 0f, 0.6f, 0f);
            for (int i = 0; i < AquariumArt.BarrelSpots.Length; i++)
                Decor("Fici" + i, "Barrel", art.BarrelModel, AquariumArt.BarrelSpots[i], 0f, 0.45f, 0f);

            // Havuzda hep yüzen küçük sürüler (satın alınmazlar).
            for (int i = 0; i < 2; i++)
            {
                art.Begin();
                art.AmbientSchool(i);
                Vector3 at = i == 0 ? new Vector3(-2.2f, AquariumArt.SY + 1.1f, 0.2f) : new Vector3(2.4f, AquariumArt.SY + 3.4f, -0.4f);
                GameObject school = Part("Surusu" + i, pool, art.Kit, at, false, "AquariumSchool" + i);
                var swim = school.AddComponent<AquariumFish>();
                Set(swim, "range", new Vector3(i == 0 ? 3.6f : 4.0f, 0.2f, 0.25f));
                Set(swim, "speed", i == 0 ? 0.7f : 0.55f);
            }

            // Köşelerdeki süs tanklarının küçük balıkları (donanımla birlikte gelir).
            for (int i = 0; i < AquariumArt.CornerTanks.Length; i++)
            {
                art.Begin();
                art.AmbientSchool(i + 2);
                Vector2 corner = AquariumArt.CornerTanks[i];
                var at = new Vector3(corner.x, AquariumArt.FL + AquariumArt.DeckH + AquariumArt.Plinth + 1.1f, corner.y);
                GameObject school = Part("KoseSurusu" + i, furnishings, art.Kit, at, false, "AquariumCornerSchool" + i);
                var swim = school.AddComponent<AquariumFish>();
                Set(swim, "range", new Vector3(0.12f, 0.3f, 0.1f));
                Set(swim, "speed", 0.45f);
            }

            // ---- Tanklar: 0. tank salonla gelir, diğerleri alınınca yükselir.
            var tankRoots = new Transform[5];
            MeshFilter tankModel = null;
            int[] tankEnds = null;
            for (int t = 0; t < tankRoots.Length; t++)
            {
                var at = new Vector3(AquariumArt.TankX[t], AquariumArt.TankBaseY, AquariumArt.TankZ);
                tankRoots[t] = Empty(t == 0 ? "Evre_Tank0" : "Tank" + t, hall, at).transform;
                art.Begin();
                art.TankBody(t);
                GameObject body = Part("Govde", tankRoots[t], art.Kit, default, true, "AquariumTank" + t);
                if (t == 0)
                {
                    tankModel = body.GetComponent<MeshFilter>();
                    tankEnds = art.Ends;
                }
            }

            // ---- Türler: model ve yüzüş (sergilenmeyenler hiç görünmez).
            var fishRoots = new Transform[FishSpecies.Count];
            for (int slot = 0; slot < FishSpecies.Count; slot++)
            {
                int spot = Aquarium.SpotOf(slot);
                Transform parent = spot == Aquarium.PoolSpot ? hall : tankRoots[spot];
                var id = (SpeciesId)slot;
                string key = id.ToString();
                Vector3 home;
                Vector3 range;
                float speed;
                var bodies = new List<(Mesh mesh, Material[] materials, Vector3 offset)>();

                art.Begin();
                if (art.Species(slot, out home, out range, out speed))
                {
                    Mesh mesh = HarborAssets.Save("AquariumFish_" + key, art.Kit.ToMesh("AquariumFish_" + key));
                    bodies.Add((mesh, art.Kit.Materials, Vector3.zero));
                }
                else if (BigSpecies(id, out string file, out float length, out Vector3[] offsets, out home, out range, out speed))
                {
                    AquariumArt.BigMesh big = AquariumArt.LoadBig(file, length, "AquariumBig_" + key);
                    Mesh mesh = HarborAssets.Save("AquariumBig_" + key, big.mesh);
                    foreach (Vector3 offset in offsets) bodies.Add((mesh, big.materials, offset));
                }
                else
                {
                    throw new InvalidOperationException("Akvaryumda modeli olmayan tür: " + key);
                }

                if (spot == Aquarium.PoolSpot)
                {
                    home.z += PoolShift;
                    home.y += AquariumArt.DeckH;
                }
                Transform root = Empty("Tur_" + key, parent, home).transform;
                int n = 0;
                foreach (var body in bodies)
                    Instance("Govde" + n++, root, body.mesh, body.materials, body.offset, true);
                var swim = root.gameObject.AddComponent<AquariumFish>();
                Set(swim, "range", range);
                Set(swim, "speed", speed);
                fishRoots[slot] = root;
            }

            // ---- Bilet masasının para yığını; oyuncu yürüyerek toplar.
            Transform ticketPocket = Empty("BiletCebi", hall).transform;
            MoneyPile tickets = BuildMoney("BiletParasi", FishKind.Tickets, HallAt(-2.4f, AquariumPadY, -9.0f - AquariumArt.Out), player, playerPocket,
                ticketPocket);

            // ---- Satın alma noktaları: 0-4 tank, 5 havuz, 6 salon.
            var padPositions = new Vector3[Aquarium.Pads];
            for (int t = 0; t < 5; t++) padPositions[t] = HallAt(AquariumArt.TankX[t], AquariumPadY, AquariumArt.AisleZ);
            padPositions[Aquarium.PoolSpot] = HallAt(0f, AquariumPadY, AquariumArt.FrontLane);
            padPositions[Aquarium.HallPad] = HallAt(0f, 1.22f, -9.2f - AquariumArt.Out);
            // Dalış istasyonu: dalış iskelesinin kıyıdaki başında.
            padPositions[Aquarium.DivePad] = new Vector3(DivePierRing.x, AquariumPadY, 34.5f + HorizonShift);

            Transform targets = Empty("Hedefler", world).transform;
            var padTargets = new Transform[Aquarium.Pads];
            var sample = new MeshKit();
            sample.Box(p.WoodDark, new Vector3(0f, 0.04f, 0f), new Vector3(0.84f, 0.08f, 0.54f));
            sample.Box(palette["Water"], new Vector3(0f, 0.34f, 0f), new Vector3(0.74f, 0.5f, 0.44f));
            Fish(sample, p, new Vector3(0f, 0.34f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.9f);
            Mesh sampleMesh = HarborAssets.Save("AquariumPadSample", sample.ToMesh("AquariumPadSample"));
            // Salon noktasinda tank yerine kucuk bir akvaryum binasi doner (opak, koyu degil).
            var hallSample = new MeshKit();
            hallSample.Box(palette["WoodDark"], new Vector3(0f, 0.03f, 0f), new Vector3(0.98f, 0.06f, 0.72f));
            hallSample.Box(palette["Cream"], new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.4f, 0.64f));
            hallSample.Box(palette["Blue"], new Vector3(0f, 0.27f, -0.33f), new Vector3(0.62f, 0.2f, 0.03f));
            hallSample.Box(palette["Teak"], new Vector3(-0.23f, 0.56f, 0f), new Vector3(0.56f, 0.05f, 0.78f), Quaternion.Euler(0f, 0f, 28f));
            hallSample.Box(palette["Teak"], new Vector3(0.23f, 0.56f, 0f), new Vector3(0.56f, 0.05f, 0.78f), Quaternion.Euler(0f, 0f, -28f));
            Mesh hallSampleMesh = HarborAssets.Save("AquariumPadHall", hallSample.ToMesh("AquariumPadHall"));
            // Dalış noktasında maske ve hava tüpü döner.
            var diveSample = new MeshKit();
            diveSample.Box(palette["WoodDark"], new Vector3(0f, 0.03f, 0f), new Vector3(0.98f, 0.06f, 0.72f));
            diveSample.Cylinder(palette["Yellow"], new Vector3(-0.22f, 0.06f, 0f), 0.15f, 0.62f, 10, palette["Metal"]);
            diveSample.Box(palette["Navy"], new Vector3(0.2f, 0.34f, 0f), new Vector3(0.4f, 0.22f, 0.12f));
            diveSample.Box(palette["Teal"], new Vector3(0.2f, 0.34f, -0.065f), new Vector3(0.3f, 0.14f, 0.02f));
            Mesh diveSampleMesh = HarborAssets.Save("AquariumPadDive", diveSample.ToMesh("AquariumPadDive"));
            string[] padNames = { "Tank0", "Tank1", "Tank2", "Tank3", "Tank4", "Havuz", "Salon", "Dalis" };
            for (int i = 0; i < Aquarium.Pads; i++)
            {
                Transform pad = BuildAquariumPad(aquarium, player, i, "AkvaryumNokta_" + padNames[i], padPositions[i],
                    i == Aquarium.HallPad ? hallSampleMesh : i == Aquarium.DivePad ? diveSampleMesh : sampleMesh,
                    i == Aquarium.HallPad ? hallSample.Materials : i == Aquarium.DivePad ? diveSample.Materials : sample.Materials);
                padTargets[i] = Marker(targets, "Hedef_" + padNames[i], padPositions[i] + Vector3.up * 4.2f);
                pad.SetParent(hall, true);
            }

            Transform ticketTarget = Marker(targets, "Hedef_Bilet", HallAt(-2.4f, AquariumPadY, -9.0f - AquariumArt.Out) + Vector3.up * 2.2f);
            // ---- Gömülü hazine: kırmızı X, yanında bir kürek. Küreği alıp X'in üstünde E'ye basarak kazılır.
            var treasureArt = new TreasureArt(palette, TreasureArt.Variant);
            Vector3 treasureWorld = HallAt(TreasureAt.x, AquariumArt.F, TreasureAt.y);
            Transform treasure = Empty("Hazine", hall, new Vector3(TreasureAt.x, AquariumArt.F, TreasureAt.y)).transform;
            treasure.localScale = Vector3.one * TreasurePreview.WorldScale;
            treasureArt.Begin();
            treasureArt.Mark();
            GameObject treasureMark = Part("Isaret", treasure, treasureArt.Kit, default, true, "TreasureMark");
            treasureArt.Begin();
            treasureArt.Pit();
            Transform pit = Part("Cukur", treasure, treasureArt.Kit, default, false, "TreasurePit").transform;
            treasureArt.Begin();
            treasureArt.Mounds();
            Transform mounds = Part("Hoyuk", treasure, treasureArt.Kit, default, true, "TreasureMounds").transform;
            Transform chest = Empty("Sandik", treasure).transform;
            treasureArt.Begin();
            treasureArt.Body();
            Part("Govde", chest, treasureArt.Kit, default, true, "TreasureChest");
            Transform chestLid = Empty("Kapak", chest, treasureArt.Pivot()).transform;
            treasureArt.Begin();
            treasureArt.Lid();
            Part("KapakGovde", chestLid, treasureArt.Kit, default, true, "TreasureLid");
            treasureArt.Begin();
            treasureArt.Shovel();
            Mesh shovelMesh = HarborAssets.Save("TreasureShovel", treasureArt.Kit.ToMesh("TreasureShovel"));
            Material[] shovelMaterials = treasureArt.Kit.Materials;
            GameObject shovelGround = Instance("KurekYerde", treasure, shovelMesh, shovelMaterials, new Vector3(1.3f, -0.05f, -1.3f));
            shovelGround.transform.localRotation = Quaternion.Euler(0f, 20f, 10f);
            GameObject shovelHeld = Instance("KurekEl", treasure, shovelMesh, shovelMaterials, Vector3.zero);
            Transform shovelDone = Empty("KurekSon", treasure, new Vector3(-1.4f, -0.05f, 0.6f)).transform;
            shovelDone.localRotation = Quaternion.Euler(0f, -25f, -12f);
            Transform shovelTarget = Marker(targets, "Hedef_Kurek", shovelGround.transform.position + Vector3.up * 3.2f);
            Transform digTarget = Marker(targets, "Hedef_Hazine", treasureWorld + Vector3.up * 3.2f);

            RectTransform digPrompt = ui.WorldPanel("KazmaGosterge", hall, treasureWorld + Vector3.up * 2.9f, new Vector2(120f, 120f), 0.95f,
                camera);
            ui.Image("Zemin", digPrompt, new Vector2(0.5f, 0.5f), Vector2.zero, digPrompt.sizeDelta, ui.Disc, HarborUi.Ink);
            Image digFill = ui.Image("Dolum", digPrompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f), ui.Ring,
                HarborHud.GoldColor);
            digFill.type = Image.Type.Filled;
            digFill.fillMethod = Image.FillMethod.Radial360;
            digFill.fillOrigin = (int)Image.Origin360.Top;
            digFill.fillClockwise = true;
            digFill.fillAmount = 0f;
            Image digCap = ui.Image("Tus", digPrompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f), ui.Panel,
                new Color(0.96f, 0.97f, 1f));
            ui.Text("Harf", digCap.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f), "E", 50f,
                new Color(0.08f, 0.15f, 0.25f));
            digPrompt.gameObject.SetActive(false);

            var dig = hall.gameObject.AddComponent<TreasureDig>();
            Set(dig, "harbor", harbor);
            Set(dig, "player", player);
            Set(dig, "effects", effects);
            Set(dig, "sounds", sounds);
            Set(dig, "cameraRig", cameraRig);
            Set(dig, "mark", treasureMark);
            Set(dig, "pit", pit);
            Set(dig, "mounds", mounds);
            Set(dig, "chest", chest);
            Set(dig, "lid", chestLid);
            Set(dig, "shovelOnGround", shovelGround.transform);
            Set(dig, "shovelHeld", shovelHeld.transform);
            Set(dig, "shovelDone", shovelDone);
            Transform playerModel = player.Model;
            Set(dig, "upperArmRight", Bone(playerModel, "upperarm.r"));
            Set(dig, "lowerArmRight", Bone(playerModel, "lowerarm.r"));
            Set(dig, "handRight", Bone(playerModel, "handslot.r"));
            Set(dig, "upperArmLeft", Bone(playerModel, "upperarm.l"));
            Set(dig, "lowerArmLeft", Bone(playerModel, "lowerarm.l"));
            Set(dig, "handLeft", Bone(playerModel, "handslot.l"));
            Set(dig, "shovelTarget", shovelTarget);
            Set(dig, "digTarget", digTarget);
            Set(dig, "prompt", digPrompt.gameObject);
            Set(dig, "fill", digFill);
            Set(dig, "keyCap", digCap.rectTransform);
            var clodKit = new MeshKit();
            clodKit.Ball(palette["Teak"], Vector3.zero, Vector3.one, 0.25f, 3);
            Set(dig, "clodMesh", HarborAssets.Save("TreasureClod", clodKit.ToMesh("TreasureClod")));
            Set(dig, "clodMaterials", new[] { palette["Teak"], palette["PlankC"] });

            Set(aquarium, "harbor", harbor);
            Set(aquarium, "journal", journal);
            Set(aquarium, "effects", effects);
            Set(aquarium, "sounds", sounds);
            Set(aquarium, "player", player);
            Set(aquarium, "cameraRig", cameraRig);
            // Gece ışıkları: her biri aydınlattığı şeyin altında.
            HallLights(furnishings);
            PoolGlow(pool);
            TankLights(tankRoots);
            Set(aquarium, "stages", new[] { shell, furnishings, tankRoots[0], roof });
            Set(aquarium, "stageModels", new[] { shellRenderer.GetComponent<MeshFilter>(), furnishRenderer.GetComponent<MeshFilter>(), tankModel,
                roofRenderer.GetComponent<MeshFilter>() });
            Set(aquarium, "shellEnds", shellEnds);
            Set(aquarium, "furnishEnds", furnishEnds);
            Set(aquarium, "tankEnds", tankEnds);
            Set(aquarium, "roofEnds", roofEnds);
            // Parçalar ne kadar yükseklikten düşer ve her evre kaç saniyede biter.
            Set(aquarium, "stageDrops", new[] { 6f, 4f, 3f, 7f });
            Set(aquarium, "stageSeconds", new[] { 2.8f, 3.4f, 1.2f, 2.0f });
            Set(aquarium, "dig", dig);
            Set(aquarium, "pool", pool);
            Set(aquarium, "walkArea", walkArea);
            var hallBlockers = new List<Vector4>();
            foreach (Vector2 s in AquariumArt.SmallPalmSpots) hallBlockers.Add(new Vector4(HallOrigin.x + s.x, 0f, HallOrigin.y + s.y, 0.5f));
            Set(aquarium, "hallBlockers", hallBlockers.ToArray());
            Set(aquarium, "blockerPoints", blockerPoints.ToArray());
            Set(aquarium, "blockerRadii", blockerRadii.ToArray());
            Set(aquarium, "ticketPile", tickets.gameObject);
            // Ziyaretçiler: restoran konuklarıyla aynı insanlar; salon açılınca kumsaldan gelip bilet alır.
            const int VisitorCount = 10;
            var visitorBodies = new Transform[VisitorCount];
            var visitorAnimators = new Animator[VisitorCount];
            Transform visitorRoot = Empty("Ziyaretciler", world).transform;
            for (int i = 0; i < visitorBodies.Length; i++)
            {
                var pivot = Empty("Ziyaretci" + i, visitorRoot, center);
                Character(pivot.transform, Townsfolk.Guests[i % Townsfolk.Guests.Length], out visitorAnimators[i], 0.8f);
                visitorBodies[i] = pivot.transform;
            }

            var visitors = hall.gameObject.AddComponent<AquariumVisitors>();
            Set(visitors, "effects", effects);
            Set(visitors, "pile", tickets.transform);
            Set(visitors, "bodies", visitorBodies);
            Set(visitors, "animators", visitorAnimators);
            Set(visitors, "hallCenter", center);
            Set(visitors, "tankX", AquariumArt.TankX);
            Set(visitors, "wallZ", AquariumArt.HZ);
            Set(visitors, "laneX", AquariumArt.SideLane);
            Set(visitors, "laneZ", AquariumArt.FrontLane);
            Set(visitors, "standZ", AquariumArt.AisleZ);
            Set(aquarium, "visitors", visitors);
            Set(aquarium, "ticketTarget", ticketTarget);
            Set(aquarium, "padTargets", padTargets);
            Set(aquarium, "tanks", tankRoots);
            Set(aquarium, "fish", fishRoots);
            Set(aquarium, "roof", new Renderer[] { roofRenderer });
            Set(aquarium, "hallCenter", center);
            Set(aquarium, "hallHalf", new Vector2(AquariumArt.HX + 0.3f, AquariumArt.HZ + 0.3f));
            return aquarium;
        }

        private Transform BuildAquariumPad(Aquarium aquarium, HarborPlayer player, int index, string name, Vector3 position,
            Mesh sampleMesh, Material[] sampleMaterials)
        {
            var root = Empty(name, world, position);
            Transform visual = Empty("Gorunum", root.transform).transform;

            var trim = new MeshKit();
            trim.Ring(p.Cream, Vector3.zero, 0.82f, 0.94f, 24);
            Part("Cerceve", visual, trim, new Vector3(0f, 0.012f, 0f), false, "PadTrim");

            var disc = new MeshKit();
            disc.Cylinder(p.PadIdle, Vector3.zero, 0.8f, 0.03f, 24);
            var discRenderer = Part("Disk", visual, disc, default, false, "PadDisc").GetComponent<MeshRenderer>();

            Transform preview = Empty("Ornek", visual, new Vector3(0f, 0.55f, 0f)).transform;
            GameObject model = Instance("Model", preview, sampleMesh, sampleMaterials, default, true);
            model.transform.localScale = Vector3.one * 0.9f;

            // Tank noktalarında yazı tankın önünü kapatmasın diye oyuncunun önüne, yere yakın iner (salon kamerası alçaktan bakar).
            Vector3 labelAt = index < 5 ? new Vector3(0f, 2.55f, 1.2f) : new Vector3(0f, 2.65f, 0.1f);
            RectTransform label = ui.WorldPanel("Etiket", visual, position + labelAt,
                new Vector2(330f, 196f), 0.82f, camera);
            ui.Image("Zemin", label, new Vector2(0.5f, 0.5f), Vector2.zero, label.sizeDelta, ui.Panel, HarborUi.Ink);
            var title = ui.Text("Ad", label, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(310f, 82f), "Aquarium", 34f,
                Color.white);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.lineSpacing = -12f;
            HarborUi.Fit(title, 22f);
            var hint = ui.Text("Etki", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -9f), new Vector2(310f, 34f), "Aquarium", 28f,
                HarborHud.FishColor);
            HarborUi.Fit(hint, 18f);
            var price = ui.Text("Fiyat", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(310f, 44f), "0 Gold", 36f,
                HarborHud.GoldColor);
            HarborUi.Fit(price, 22f);
            Sprite square = HarborAssets.Icon("ui_square", 8, _ => Color.white);
            ui.Image("Cubuk", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -83f), new Vector2(290f, 12f), square,
                new Color(1f, 1f, 1f, 0.16f));
            Image fill = ui.Image("Dolum", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -83f), new Vector2(290f, 12f), square,
                HarborHud.GoldColor);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;

            var component = root.AddComponent<AquariumPad>();
            Set(component, "aquarium", aquarium);
            Set(component, "harbor", harbor);
            Set(component, "player", player);
            Set(component, "effects", effects);
            Set(component, "pad", index);
            Set(component, "visual", visual);
            Set(component, "disc", discRenderer);
            Set(component, "idleMaterial", p.PadIdle);
            Set(component, "readyMaterial", p.PadReady);
            Set(component, "titleText", title);
            Set(component, "hintText", hint);
            Set(component, "priceText", price);
            Set(component, "holdFill", fill);
            Set(component, "preview", preview);
            visual.gameObject.SetActive(false);
            return root.transform;
        }

        /// <summary>Salonun yürüme kuralları: havuz, duvarlar ve tank sırası girilemez; zemin ve tünel yükselir.</summary>
        private void BuildAquariumWalking()
        {
            WalkArea.Zone Rect(float x0, float z0, float x1, float z1) =>
                new WalkArea.Zone(HallOrigin.x + x0, HallOrigin.y + z0, HallOrigin.x + x1, HallOrigin.y + z1);

            const float hx = AquariumArt.HX, hz = AquariumArt.HZ, ot = AquariumArt.Out;
            var blockedList = new List<WalkArea.Zone>
            {
                Rect(-hx - 0.8f, hz - 0.1f, hx + 0.8f, hz + 0.8f), // arka duvar
                Rect(AquariumArt.CornerTanks[0].x - 1.75f, AquariumArt.CornerTanks[0].y - 1.05f, AquariumArt.CornerTanks[0].x + 1.75f, hz + 0.8f), // sol koseTank
                Rect(AquariumArt.CornerTanks[1].x - 1.75f, AquariumArt.CornerTanks[1].y - 1.05f, AquariumArt.CornerTanks[1].x + 1.75f, hz + 0.8f), // sag koseTank
                Rect(-AquariumArt.BedHalfX - 0.4f, AquariumArt.BedZ - AquariumArt.BedDepth * 0.5f - 0.4f, AquariumArt.BedHalfX + 0.4f,
                    AquariumArt.BedZ + AquariumArt.BedDepth * 0.5f + 0.1f), // resif yatagi ve korkulugu
                Rect(hx - 0.1f, -hz - 0.6f, hx + 0.8f, hz + 0.8f), // dogu duvari
                Rect(-hx - 0.8f, -hz - 0.6f, -hx + 0.1f, hz + 0.8f), // bati duvari
                Rect(-hx - 0.8f, -hz - 0.6f, -1.5f, -hz + 0.2f), // on duvar, kapinin solu
                Rect(1.5f, -hz - 0.6f, hx + 0.8f, -hz + 0.2f), // on duvar, kapinin sagi
                Rect(-5.8f, -9.5f - ot, -3.4f, -8.5f - ot), // bilet kulubesi (kapinin disinda)
                Rect(3.4f, -9.5f - ot, 5.8f, -8.5f - ot) // ciceklik (kulubenin karsisinda)
            };

            // Alçak tankların kaideleri (satın alınmamış tankın kaidesi de boştur ama girilemez).
            foreach (float tx in AquariumArt.TankX)
                blockedList.Add(Rect(tx - 1.85f, AquariumArt.TankZ - AquariumArt.TankD * 0.5f - 0.2f, tx + 1.85f,
                    AquariumArt.TankZ + AquariumArt.TankD * 0.5f + 0.3f));
            // Güvertenin ön kenarı: merdiven boşlukları dışında girilemez (yan taraflar ve tankların arası zaten tanklarla kapalı).
            var stairGaps = new List<float>();
            for (int i = 0; i + 1 < AquariumArt.TankX.Length; i++) stairGaps.Add((AquariumArt.TankX[i] + AquariumArt.TankX[i + 1]) * 0.5f);
            float edgeFrom = -hx - 0.8f;
            foreach (float gx in stairGaps)
            {
                float half = AquariumArt.GapStairWidth * 0.5f;
                blockedList.Add(Rect(edgeFrom, AquariumArt.DeckZ - 0.15f, gx - half, AquariumArt.DeckZ + 0.1f));
                edgeFrom = gx + half;
            }

            blockedList.Add(Rect(edgeFrom, AquariumArt.DeckZ - 0.15f, hx + 0.8f, AquariumArt.DeckZ + 0.1f));
            WalkArea.Zone[] blocked = blockedList.ToArray();

            // Havuz gelince havuzun kendisi girilemez olur ve tunel yolu yukselir.
            var poolBlocked = new[]
            {
                Rect(-7.15f, 1.3f + PoolShift, 7.15f, 3.3f + PoolShift), // havuzun arka yarisi (tunelin yani)
                Rect(-7.15f, -3.3f + PoolShift, 7.15f, -1.3f + PoolShift) // havuzun on yarisi
            };

            // Salonun zemini adanın üstünden biraz yüksektir; arkada güverte (0,6) yükselir, tankların arasındaki merdivenler oraya çıkar.
            const float deckRise = AquariumArt.DeckH + 0.04f;
            var riseList = new List<WalkArea.RiseZone>
            {
                new WalkArea.RiseZone(HallOrigin.x - hx + 0.1f, HallOrigin.y - hz, HallOrigin.x + hx - 0.1f, HallOrigin.y + hz, 0.04f, 0f),
                new WalkArea.RiseZone(HallOrigin.x - hx + 0.1f, HallOrigin.y + AquariumArt.DeckZ, HallOrigin.x + hx - 0.1f, HallOrigin.y + hz,
                    deckRise, 0f)
            };
            foreach (float gx in stairGaps)
                riseList.Add(new WalkArea.RiseZone(HallOrigin.x + gx - AquariumArt.GapStairWidth * 0.5f, HallOrigin.y + AquariumArt.DeckZ - AquariumArt.GapStairRun,
                    HallOrigin.x + gx + AquariumArt.GapStairWidth * 0.5f, HallOrigin.y + AquariumArt.DeckZ, deckRise, AquariumArt.GapStairRun * 0.75f, true));
            WalkArea.RiseZone[] rises = riseList.ToArray();

            // Tünelin yolu havuzla birlikte gelir: güvertenin üstünde ortada düz, uçlarda ahşap merdivenle iner.
            var poolRises = new[]
            {
                new WalkArea.RiseZone(HallOrigin.x - AquariumArt.StairFoot, HallOrigin.y - 1.25f + PoolShift, HallOrigin.x + AquariumArt.StairFoot,
                    HallOrigin.y + 1.25f + PoolShift, deckRise + 0.56f, AquariumArt.StairFoot - AquariumArt.StairFlat)
            };

            walkArea.ConfigureHall(blocked, rises, poolBlocked, poolRises);
        }
    }
}
