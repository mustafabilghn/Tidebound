using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Ufuk adasının dalış iskelesi ve su altı bölgesi. İskele ve donanım adada, bölge ise çok aşağıda ayrı bir yerde kurulur;
    /// dalışta ekran kararır ve oyuncu oraya geçer. Bölgenin balıkları, bitkileri, ışığı ve sesleri burada bağlanır.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Dalış iskelesinin ucundaki halka (kıyıdan güneye uzanan küçük tahta iskele).
        private const float DivePierX = 28.5f;
        private static readonly Vector3 DivePierRing = new Vector3(DivePierX, DeckY, 29.6f + HorizonShift);
        // Satın alınınca iskelenin yanında beliren donanımın yeri.
        private static readonly Vector3 DiveGearAt = new Vector3(DivePierX + 2.5f, 1.1f, 35.3f + HorizonShift);
        private static readonly Vector3 DiveZoneAt = new Vector3(0f, -300f, 0f);
        private static readonly Vector3 DiveStart = new Vector3(0f, -5.4f, -31f);
        private static readonly Vector3 DiveExit = new Vector3(0f, -1.9f, -27f);

        // Denizaltı bölgesi de bunları kullanır.
        private CanvasGroup underwaterFade;
        private DiveSound underwaterSound;
        private Transform spearModel;

        private void BuildDivePier(Transform parent)
        {
            var kit = new MeshKit();
            float o = HorizonShift;
            for (int i = 0; i < 8; i++)
                kit.Box(i % 2 == 0 ? p.PlankA : p.PlankB, new Vector3(DivePierRing.x, 0.55f, 33.0f + o - i * 0.55f), new Vector3(1.9f, 0.14f, 0.5f));
            for (int s = -1; s <= 1; s += 2)
            for (int z = 0; z < 2; z++)
                kit.Cylinder(p.WoodDark, new Vector3(DivePierRing.x + s * 0.92f, -1f, (z == 0 ? 29.1f : 32.6f) + o), 0.14f, 1.95f, 8, p.PlankC);

            // Suya inen merdiven.
            for (int s = -1; s <= 1; s += 2)
                kit.Beam(p.Metal, new Vector3(DivePierRing.x + s * 0.45f, 0.75f, 28.95f + o), new Vector3(DivePierRing.x + s * 0.45f, -1.5f, 28.75f + o), 0.07f);
            for (int r = 0; r < 4; r++)
            {
                float y = 0.3f - r * 0.5f;
                kit.Beam(p.Metal, new Vector3(DivePierRing.x - 0.45f, y, 28.93f + o - r * 0.025f), new Vector3(DivePierRing.x + 0.45f, y, 28.93f + o - r * 0.025f), 0.055f);
            }

            Part("DalisIskelesi", parent, kit, default, true, "DivePier");
        }

        /// <summary>Dalış donanımı: iki tüp, palet, can simidi ve dalış bayrağı. Satın alınınca yükselir.</summary>
        private Transform BuildDiveGear(Transform parent, AquariumPalette pal)
        {
            Transform root = Empty("DalisDonanimi", parent, DiveGearAt).transform;
            var kit = new MeshKit();
            // Tüp sehpası.
            kit.Box(pal["WoodDark"], new Vector3(0f, 0.28f, 0.05f), new Vector3(1.0f, 0.06f, 0.06f));
            kit.Box(pal["WoodDark"], new Vector3(-0.45f, 0.14f, 0.05f), new Vector3(0.06f, 0.28f, 0.3f));
            kit.Box(pal["WoodDark"], new Vector3(0.45f, 0.14f, 0.05f), new Vector3(0.06f, 0.28f, 0.3f));
            kit.Cylinder(pal["Yellow"], new Vector3(-0.2f, 0.06f, 0.05f), 0.15f, 0.82f, 10, pal["Metal"]);
            kit.Cylinder(pal["Blue"], new Vector3(0.2f, 0.06f, 0.05f), 0.15f, 0.82f, 10, pal["Metal"]);
            kit.Box(pal["Metal"], new Vector3(-0.2f, 0.92f, 0.05f), new Vector3(0.1f, 0.1f, 0.1f));
            kit.Box(pal["Metal"], new Vector3(0.2f, 0.92f, 0.05f), new Vector3(0.1f, 0.1f, 0.1f));
            // Paletler yerde.
            for (int s = -1; s <= 1; s += 2)
                kit.Box(pal["Orange"], new Vector3(s * 0.28f - 0.2f, 0.03f, -0.75f), new Vector3(0.2f, 0.05f, 0.5f), Quaternion.Euler(0f, s * 12f, 0f));
            // Dalış bayrağı: kırmızı, beyaz çapraz şeritli.
            Vector3 pole = new Vector3(-1.5f, 0f, 0.1f);
            kit.Cylinder(pal["WoodDark"], pole, 0.045f, 2.3f, 6);
            kit.Box(pal["Red"], pole + new Vector3(0.38f, 2.0f, 0f), new Vector3(0.76f, 0.5f, 0.025f));
            kit.Box(pal["White"], pole + new Vector3(0.38f, 2.0f, 0f), new Vector3(0.92f, 0.09f, 0.03f), Quaternion.Euler(0f, 0f, 33f));
            Part("Donanim", root, kit, default, true, "DiveGear");
            return root;
        }

        private DiveZone BuildDive(HarborPlayer player, Aquarium aquarium)
        {
            var palette = new AquariumPalette(p);
            var art = new AquariumArt(palette);
            var dive = new DiveArt(art, palette);

            Transform root = Empty("Dalis", world).transform;
            Transform targets = Empty("DalisHedefleri", world).transform;

            // ---- İskele, donanım, halka.
            BuildDivePier(root);
            Transform gear = BuildDiveGear(root, palette);
            Transform entry = Empty("DalisHalka", root, DivePierRing).transform;
            Transform entryMarker = FloorRing(root, DivePierRing, 0.95f, p.Marker, "DiveRingPier");
            RectTransform entryPrompt = KeyPrompt("DalisGosterge", root, DivePierRing + new Vector3(0f, 2.2f, 0f), out RectTransform entryCap);

            // ---- Su altı bölgesi (suyun yüzeyi y = 0 olacak şekilde yerel eksende).
            Transform zone = Empty("DalisBolgesi", root, DiveZoneAt).transform;
            var rng = new System.Random(11);

            Mesh seabed = dive.Seabed();
            GameObject floor = Instance("Taban", zone, seabed, dive.SeabedMaterials, default, true);
            floor.AddComponent<MeshCollider>().sharedMesh = seabed;

            for (int i = 0; i < DiveArt.Mounds.Length; i++)
            {
                Mesh decor = dive.ReefDecor(i, DiveArt.Mounds[i]);
                Instance("Resif" + i, zone, decor, dive.LastMaterials, default, false);
            }

            Mesh boulders = dive.Boulders();
            Instance("Kayalar", zone, boulders, dive.LastMaterials, default, false);

            // Sallanan bitkiler: her biri ayrı nesne, tabanından hafifçe sallanır.
            Mesh[] kelp = { dive.KelpClump(0, 5.5f), dive.KelpClump(1, 7.5f), dive.KelpClump(2, 9.5f) };
            Material[] kelpMaterials = dive.LastMaterials;
            var fans = new Mesh[3];
            var fanMaterials = new Material[3][];
            for (int i = 0; i < 3; i++)
            {
                fans[i] = dive.Fan(i);
                fanMaterials[i] = dive.LastMaterials;
            }

            Mesh anemone = dive.Anemone();
            Material[] anemoneMaterials = dive.LastMaterials;
            var grass = new Mesh[2];
            var grassMaterials = new Material[2][];
            for (int i = 0; i < 2; i++)
            {
                grass[i] = dive.Seagrass(i);
                grassMaterials[i] = dive.LastMaterials;
            }

            Transform plants = Empty("Bitkiler", zone).transform;
            void Plant(string name, Mesh mesh, Material[] materials, Vector3 at, float scale, float degrees, float speed)
            {
                GameObject go = Instance(name, plants, mesh, materials, at, false);
                go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                go.transform.localScale = Vector3.one * scale;
                var sway = go.AddComponent<Sway>();
                Set(sway, "degrees", degrees);
                Set(sway, "speed", speed);
            }

            for (int i = 0; i < 38; i++)
            {
                Vector3 at = DiveArt.OnFloor(rng, new Vector2(DiveArt.KelpField.x, DiveArt.KelpField.y), DiveArt.KelpField.z);
                int v = rng.Next(3);
                Plant("Yosun" + i, kelp[v], kelpMaterials, at - Vector3.up * 0.2f, 0.85f + (float)rng.NextDouble() * 0.5f, 5f + (float)rng.NextDouble() * 4f,
                    0.5f + (float)rng.NextDouble() * 0.35f);
            }

            for (int m = 0; m < DiveArt.Mounds.Length; m++)
            {
                Vector4 mound = DiveArt.Mounds[m];
                for (int i = 0; i < 5; i++)
                {
                    Vector3 at = DiveArt.OnFloor(rng, new Vector2(mound.x, mound.y), mound.z * 0.9f);
                    int v = rng.Next(3);
                    Plant($"Yelpaze{m}_{i}", fans[v], fanMaterials[v], at, 1.0f + (float)rng.NextDouble() * 0.7f, 3.2f, 0.9f);
                }

                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = DiveArt.OnFloor(rng, new Vector2(mound.x, mound.y), mound.z * 0.8f);
                    Plant($"Anemon{m}_{i}", anemone, anemoneMaterials, at, 1.0f + (float)rng.NextDouble() * 0.5f, 6f, 1.35f);
                }

                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = DiveArt.OnFloor(rng, new Vector2(mound.x, mound.y), mound.z * 1.2f);
                    Plant($"Kelp{m}_{i}", kelp[rng.Next(2)], kelpMaterials, at, 0.9f, 6f, 0.6f);
                }
            }

            for (int i = 0; i < 44; i++)
            {
                Vector3 at = DiveArt.OnFloor(rng, Vector2.zero, 44f);
                int v = rng.Next(2);
                Plant("Cim" + i, grass[v], grassMaterials[v], at, 0.9f + (float)rng.NextDouble() * 0.6f, 8f, 1.2f);
            }

            // ---- Yüzey (aşağıdan bakınca parlak bir tavan), ışık huzmeleri ve çıkış halkası.
            Material ceiling = HarborAssets.Unlit("DiveCeiling", new Color(0.70f, 0.93f, 1f));
            Instance("Yuzey", zone, DiveArt.Ceiling(), new[] { ceiling }, default, false);

            Sprite shaftSprite = HarborAssets.Icon("dive_shaft", 64, q =>
            {
                float side = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(q.x)), 1.7f);
                float down = Mathf.Pow(Mathf.Clamp01((q.y + 1f) * 0.5f), 1.2f);
                return new Color(1f, 1f, 1f, side * down * 0.6f);
            });
            // Işık huzmesi: gölgesiz, toplamalı (parlayan) saydam malzeme; dokunun alfası şekli verir.
            Material shaftMaterial = HarborAssets.Unlit("DiveShaft", new Color(0.55f, 0.85f, 0.80f, 1f));
            shaftMaterial.SetTexture("_BaseMap", shaftSprite.texture);
            shaftMaterial.SetFloat("_Surface", 1f);
            shaftMaterial.SetFloat("_Blend", 2f);
            shaftMaterial.SetFloat("_SrcBlend", 5f);
            shaftMaterial.SetFloat("_DstBlend", 1f);
            shaftMaterial.SetFloat("_SrcBlendAlpha", 0f);
            shaftMaterial.SetFloat("_DstBlendAlpha", 1f);
            shaftMaterial.SetFloat("_ZWrite", 0f);
            shaftMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            shaftMaterial.renderQueue = 3000;
            shaftMaterial.SetOverrideTag("RenderType", "Transparent");
            shaftMaterial.SetShaderPassEnabled("ShadowCaster", false);
            UnityEditor.EditorUtility.SetDirty(shaftMaterial);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(shaftMaterial);
            Mesh shaft = DiveArt.Shaft();
            Transform shafts = Empty("Isiklar", zone).transform;
            for (int i = 0; i < 14; i++)
            {
                Vector3 at = new Vector3((float)(rng.NextDouble() * 2.0 - 1.0) * 34f, -0.15f, (float)(rng.NextDouble() * 2.0 - 1.0) * 34f);
                GameObject go = Instance("Huzme" + i, shafts, shaft, new[] { shaftMaterial }, at, false);
                float width = 4f + (float)rng.NextDouble() * 4f;
                go.transform.localScale = new Vector3(width, 15f + (float)rng.NextDouble() * 6f, width);
                go.transform.localRotation = Quaternion.Euler(14f, (float)rng.NextDouble() * 360f, 0f);
                var sway = go.AddComponent<Sway>();
                Set(sway, "degrees", 1.8f);
                Set(sway, "speed", 0.22f + (float)rng.NextDouble() * 0.15f);
            }

            // Çıkış: yüzeyin hemen altında parlayan halka ve altına inen soluk bir ışık sütunu.
            Transform exit = Empty("CikisHalka", zone, DiveExit).transform;
            var ring = new MeshKit();
            for (int i = 0; i < 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f;
                float b = (i + 1) / 28f * Mathf.PI * 2f;
                Vector3 ra = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 rb = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                ring.Face(p.Marker, Vector3.down * 3f, ra * 1.25f, ra * 1.6f, rb * 1.6f, rb * 1.25f);
                ring.Face(p.Marker, Vector3.up * 3f, ra * 1.25f, ra * 1.6f, rb * 1.6f, rb * 1.25f);
            }

            Part("Halka", exit, ring, default, false, "DiveExitRing");
            GameObject pillar = Instance("Sutun", exit, shaft, new[] { shaftMaterial }, default, false);
            pillar.transform.localScale = new Vector3(3.4f, 16f, 3.4f);
            RectTransform exitPrompt = KeyPrompt("CikisGosterge", zone, DiveZoneAt + DiveExit + new Vector3(0f, 1.2f, 0f), out RectTransform exitCap);

            // ---- Dalıcı: oyuncunun modeli dalarken buraya taşınır ve dalış kıyafetini giyer.
            Transform diver = Empty("Dalici", zone, DiveStart).transform;
            var outfit = root.gameObject.AddComponent<DiveOutfit>();
            Set(outfit, "parts", diverLook.Parts);
            Set(outfit, "meshes", diverLook.Meshes);
            Set(outfit, "suit", diverLook.Suit);
            Set(outfit, "glass", diverLook.Glass);

            // Zıpkın tabancası: dalıcının elinde tutulur (DiveZone çalışırken yerleştirir); orijin tutulan yerdir, namlu +Y'dedir.
            Transform gun = Empty("ZipkinTabancasi", zone).transform;
            var gunKit = new MeshKit();
            // Turuncu kasalı, koyu kabzalı ve dipçikli gerçek bir zıpkın tüfeği; önde yüklü zıpkın görünür.
            gunKit.Box(palette["Slate"], new Vector3(0f, -0.22f, 0.01f), new Vector3(0.1f, 0.16f, 0.13f));
            gunKit.Box(palette["Orange"], new Vector3(0f, 0.05f, 0f), new Vector3(0.13f, 0.36f, 0.16f));
            gunKit.Box(palette["Slate"], new Vector3(0f, 0.06f, 0.09f), new Vector3(0.05f, 0.28f, 0.05f));
            gunKit.Box(palette["Slate"], new Vector3(0f, -0.06f, -0.1f), new Vector3(0.08f, 0.17f, 0.08f));
            gunKit.Box(palette["Slate"], new Vector3(0f, 0.17f, -0.1f), new Vector3(0.07f, 0.12f, 0.06f));
            gunKit.Box(palette["Orange"], new Vector3(0f, 0.4f, 0f), new Vector3(0.12f, 0.26f, 0.13f));
            gunKit.Box(palette["Slate"], new Vector3(0f, 0.4f, -0.07f), new Vector3(0.08f, 0.2f, 0.03f));
            gunKit.Cylinder(palette["Metal"], new Vector3(0f, 0.5f, 0f), 0.04f, 0.3f, 8, palette["Metal"]);
            gunKit.Frustum(palette["Yellow"], new Vector3(0f, 0.74f, 0f), 0.068f, 0f, 0.22f, 6, Quaternion.identity);
            Part("Govde", gun, gunKit, default, false, "DiveGun");
            Transform muzzle = Empty("Agiz", gun, new Vector3(0f, 0.96f, 0f)).transform;
            Transform playerModel = player.Model;
            Transform start = Empty("Baslangic", zone, DiveStart).transform;

            // ---- Parçacıklar: deniz karı ve dalıcının baloncukları.
            var ballKit = new MeshKit();
            ballKit.Ball(palette["Bubble"], Vector3.zero, Vector3.one * 0.5f, 0.1f, 4);
            Mesh ballMesh = HarborAssets.Save("DiveBall", ballKit.ToMesh("DiveBall"));
            ParticleSystem plankton = MarineSnow(zone, ballMesh, HarborAssets.Unlit("DiveSnow", new Color(0.82f, 0.96f, 1f)));
            ParticleSystem bubbles = ZoneBubbles(zone, ballMesh, palette["Bubble"]);

            // ---- Balıklar.
            Transform fishRoot = Empty("Baliklar", zone).transform;
            var open = new Vector3(0f, -7.2f, 0f);
            var openHalf = new Vector3(33f, 3.4f, 33f);

            DiveFish SwimFish(string name, Mesh mesh, Material[] materials, float scale, int species, float speed, float turn, Vector3 center,
                Vector3 half, DiveFish leader, Vector3 follow, float flee, float boost, float wiggle, float hit, int health = 3, bool nightOnly = false)
            {
                Transform fishRootNode = Empty(name, fishRoot).transform;
                Transform body = Instance("Govde", fishRootNode, mesh, materials, default, false).transform;
                body.localScale = Vector3.one * scale;
                var fish = fishRootNode.gameObject.AddComponent<DiveFish>();
                Set(fish, "species", species);
                Set(fish, "speed", speed);
                Set(fish, "turnRate", turn);
                Set(fish, "areaCenter", DiveZoneAt + center);
                Set(fish, "areaHalf", half);
                if (leader != null) Set(fish, "leader", leader);
                Set(fish, "follow", follow);
                Set(fish, "fleeRadius", flee);
                Set(fish, "fleeBoost", boost);
                Set(fish, "body", body);
                Set(fish, "wiggle", wiggle);
                Set(fish, "hitRadius", hit);
                Set(fish, "health", health);
                Set(fish, "nightOnly", nightOnly);
                // Sakin türler: yakına düşen atış onları ürkütmez (gerçekte de dingin süzülen ya da iğneli canlılar).
                Set(fish, "calm", species == (int)SpeciesId.Ray || species == (int)SpeciesId.SeaTurtle || species == (int)SpeciesId.MoonJelly
                    || species == (int)SpeciesId.GlowJelly || species == (int)SpeciesId.Seahorse || species == (int)SpeciesId.Lionfish
                    || species == (int)SpeciesId.Pufferfish || species == (int)SpeciesId.Starfish);
                return fish;
            }

            Vector3 Spread(float width) => new Vector3((float)(rng.NextDouble() * 2.0 - 1.0) * width, (float)(rng.NextDouble() * 2.0 - 1.0) * width * 0.45f,
                (float)(rng.NextDouble() * 2.0 - 1.0) * width - width * 0.6f);

            // Orkinos sürüsü: bir lider, beş takipçi. Sürüden birini vurmak yeter.
            AquariumArt.BigMesh tuna = AquariumArt.LoadBig("Fish1", 2.1f, "DiveTuna");
            Mesh tunaMesh = HarborAssets.Save("DiveTuna", tuna.mesh);
            DiveFish tunaLead = SwimFish("Orkinos0", tunaMesh, tuna.materials, 1f, (int)SpeciesId.Tuna, 3.2f, 70f, open, openHalf, null, Vector3.zero, 11f, 2.2f,
                8f, 1.3f);
            for (int i = 1; i < 6; i++)
                SwimFish("Orkinos" + i, tunaMesh, tuna.materials, 1f, (int)SpeciesId.Tuna, 3.2f, 90f, open, openHalf, tunaLead, Spread(2.6f), 11f, 2.2f, 8f,
                    1.3f);

            // Kılıç balığı: seyrek, hızlı ve çok ürkek; ancak uzaktan, önünü keserek vurulur.
            Mesh sword = dive.Swordfish(3.4f);
            Material[] swordMaterials = dive.LastMaterials;
            for (int i = 0; i < 2; i++)
                SwimFish("Kilicbaligi" + i, sword, swordMaterials, 1f, (int)SpeciesId.Swordfish, 5.0f, 60f, open, openHalf, null, Vector3.zero, 14f, 2.4f, 6f,
                    1.5f, 4);

            // Deniz kaplumbağası: yavaş ve iri, gündüz görünür. Üst sularda dolaşır.
            Mesh turtleMesh = dive.TankSpecies((int)SpeciesId.SeaTurtle, out Material[] turtleMaterials);
            for (int i = 0; i < 2; i++)
                SwimFish("Kaplumbaga" + i, turtleMesh, turtleMaterials, 1.5f, (int)SpeciesId.SeaTurtle, 1.3f, 40f, open, openHalf, null, Vector3.zero, 7f, 1.6f, 4f,
                    1.2f, 4);

            // Manta vatozu: gündüz de gece de görünür; geniş kanatlı, sakin ve hızlıdır.
            AquariumArt.BigMesh manta = AquariumArt.LoadBig("Manta ray", 3.8f, "DiveRay");
            Mesh mantaMesh = HarborAssets.Save("DiveRay", manta.mesh);
            SwimFish("Manta0", mantaMesh, manta.materials, 1f, (int)SpeciesId.Ray, 2.6f, 45f, open, openHalf, null, Vector3.zero, 10f, 1.9f, 5f,
                1.9f, 5);

            // Açık denizin kalan altı türü. Hepsi tek tek aranır; zorluk hız, can ve ürkekliğe göre değişir.
            // Barakuda: ince ve hızlı, bir ikili halinde.
            Mesh barracuda = dive.Model("DiveBarracuda", a => a.Barracuda(Vector3.zero, 2.2f));
            Material[] barracudaMaterials = dive.LastMaterials;
            for (int i = 0; i < 2; i++)
                SwimFish("Barakuda" + i, barracuda, barracudaMaterials, 1f, (int)SpeciesId.Barracuda, 4.2f, 80f, open, openHalf, null, Vector3.zero, 12f, 2.2f,
                    7f, 1.2f, 3);

            // Mahi-mahi: orta hızlı, sürü halinde gezer.
            Mesh mahi = dive.Model("DiveMahi", a => a.MahiMahi(Vector3.zero, 1.9f));
            Material[] mahiMaterials = dive.LastMaterials;
            DiveFish mahiLead = SwimFish("Mahi0", mahi, mahiMaterials, 1f, (int)SpeciesId.MahiMahi, 3.0f, 75f, open, openHalf, null, Vector3.zero, 11f, 2.0f,
                6f, 1.2f, 3);
            for (int i = 1; i < 3; i++)
                SwimFish("Mahi" + i, mahi, mahiMaterials, 1f, (int)SpeciesId.MahiMahi, 3.0f, 85f, open, openHalf, mahiLead, Spread(2.2f), 11f, 2.0f, 6f, 1.2f, 3);

            // Müren: resif yamaçlarında oyuk oyuk gezer; yavaştır ama can alıcı yerde saklanır.
            Mesh moray = dive.Model("DiveMoray", a => a.Moray(Vector3.zero, 2.4f));
            Material[] morayMaterials = dive.LastMaterials;
            for (int g = 0; g < 2; g++)
            {
                Vector4 mound = DiveArt.Mounds[g * 2];
                SwimFish("Muren" + g, moray, morayMaterials, 1f, (int)SpeciesId.Moray, 0.9f, 50f,
                    new Vector3(mound.x, DiveArt.Floor(mound.x, mound.y) + 0.9f, mound.y), new Vector3(7f, 0.4f, 7f), null, Vector3.zero, 6f, 2.4f, 12f, 1.3f, 4);
            }

            // Aslan balığı: yavaş süzülür, kıpırdamaz gibidir ama dikenli çıkıntıları geniştir.
            Mesh lion = dive.Model("DiveLionfish", a => a.Lionfish(Vector3.zero, 1.5f));
            Material[] lionMaterials = dive.LastMaterials;
            for (int g = 0; g < 2; g++)
            {
                Vector4 mound = DiveArt.Mounds[1 + g * 2];
                SwimFish("Aslanbaligi" + g, lion, lionMaterials, 1f, (int)SpeciesId.Lionfish, 0.8f, 40f,
                    new Vector3(mound.x, DiveArt.Floor(mound.x, mound.y) + 2.2f, mound.y), new Vector3(7f, 0.9f, 7f), null, Vector3.zero, 5f, 1.5f, 5f, 1.2f, 3);
            }

            // Ay denizanası: akıntıyla sürüklenir; ürkmez, ama iki vuruşta dağılır.
            Mesh moon = dive.Model("DiveMoonJelly", a => a.MoonJelly(Vector3.zero, 2.2f));
            Material[] moonMaterials = dive.LastMaterials;
            for (int i = 0; i < 3; i++)
                SwimFish("AyDenizanasi" + i, moon, moonMaterials, 1f, (int)SpeciesId.MoonJelly, 0.5f, 30f, open + new Vector3(0f, 1.2f, 0f),
                    new Vector3(30f, 2.6f, 30f), null, Vector3.zero, 2f, 1.2f, 2f, 1.4f, 2);

            // Yunus: açık suda hızlı ve oyuncu; yakalaması en zor açık deniz türü.
            Mesh dolphin = dive.Model("DiveDolphin", a => a.Dolphin(Vector3.zero, 3.2f));
            Material[] dolphinMaterials = dive.LastMaterials;
            DiveFish dolphinLead = SwimFish("Yunus0", dolphin, dolphinMaterials, 1f, (int)SpeciesId.Dolphin, 5.0f, 60f, open + new Vector3(0f, 1.6f, 0f),
                openHalf, null, Vector3.zero, 15f, 2.4f, 5f, 1.6f, 5);
            SwimFish("Yunus1", dolphin, dolphinMaterials, 1f, (int)SpeciesId.Dolphin, 5.0f, 70f, open + new Vector3(0f, 1.6f, 0f), openHalf, dolphinLead,
                Spread(2.6f), 15f, 2.4f, 5f, 1.6f, 5);

            // Küçük süs sürüleri: resiflerin çevresinde dolaşır.
            for (int g = 0; g < 5; g++)
            {
                Vector4 mound = DiveArt.Mounds[g];
                Mesh small = dive.SmallFish(g);
                Material[] smallMaterials = dive.LastMaterials;
                var center = new Vector3(mound.x, -9f, mound.y);
                DiveFish lead = SwimFish($"Surusu{g}_0", small, smallMaterials, 1.5f, -1, 1.7f, 120f, center, new Vector3(14f, 2.6f, 14f), null, Vector3.zero, 0f,
                    1f, 14f, 0.5f);
                for (int i = 1; i < 9; i++)
                    SwimFish($"Surusu{g}_{i}", small, smallMaterials, 1.5f, -1, 1.7f, 140f, center, new Vector3(14f, 2.6f, 14f), lead, Spread(1.8f), 0f, 1f, 14f,
                        0.5f);
            }

            // Ev sularının türleri de burada yaşar: günlükte yoksa zıpkınlanır, varsa süs olarak yüzer (bkz. WantsSpearing).
            // Dev Kalamar burada değil, derin denizdedir.
            void Home(SpeciesId id, int count, float scale, Vector3 center, Vector3 half, float speed, float flee, float boost, float wiggle, int health)
            {
                Mesh mesh = dive.TankSpecies((int)id, out Material[] materials);
                if (mesh == null) return;
                float hit = Mathf.Clamp(Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z) * scale * 0.8f, 0.6f, 1.6f);
                for (int i = 0; i < count; i++)
                    SwimFish($"Yerli{id}_{i}", mesh, materials, scale, (int)id, speed, 90f, center, half, null, Vector3.zero, flee, boost, wiggle, hit, health);
            }

            // Dipte yürüyenler: verilen tepeciğin yamacında zemine oturur.
            void Bottom(SpeciesId id, int count, float scale, Vector2 at, float spread, float speed, float flee, float boost, int health)
            {
                Mesh mesh = dive.TankSpecies((int)id, out Material[] materials);
                if (mesh == null) return;
                float rest = Mathf.Max(0.05f, -mesh.bounds.min.y * scale);
                float hit = Mathf.Clamp(Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z) * scale * 0.8f, 0.6f, 1.3f);
                for (int i = 0; i < count; i++)
                {
                    DiveFish fish = SwimFish($"Yerli{id}_{i}", mesh, materials, scale, (int)id, speed, 40f,
                        new Vector3(at.x, DiveArt.Floor(at.x, at.y) + rest, at.y), new Vector3(spread, 0.2f, spread), null, Vector3.zero, flee, boost, 0f, hit, health);
                    Set(fish, "grounded", true);
                    Set(fish, "rest", rest);
                }
            }

            Vector2 Mound(int i) => new Vector2(DiveArt.Mounds[i].x, DiveArt.Mounds[i].y);
            var reefHalf = new Vector3(14f, 2.2f, 14f);
            Home(SpeciesId.Sardine, 2, 1.7f, open, openHalf, 1.6f, 6f, 1.8f, 7f, 1);
            Home(SpeciesId.SilverSardine, 2, 1.7f, open, openHalf, 2.2f, 8f, 2.0f, 7f, 1);
            Home(SpeciesId.Mackerel, 2, 1.7f, open + new Vector3(0f, 1f, 0f), openHalf, 2.6f, 9f, 2.0f, 8f, 2);
            Home(SpeciesId.SeaBass, 2, 1.9f, new Vector3(Mound(0).x, -9.5f, Mound(0).y), reefHalf, 1.8f, 9f, 2.0f, 7f, 2);
            Home(SpeciesId.SeaBream, 2, 1.9f, new Vector3(Mound(1).x, -8.5f, Mound(1).y), reefHalf, 1.5f, 8f, 1.9f, 7f, 2);
            Home(SpeciesId.GoldenBass, 1, 2.2f, open, openHalf, 3.0f, 12f, 2.4f, 8f, 4);
            Home(SpeciesId.Pufferfish, 2, 2.0f, new Vector3(Mound(2).x, -9.5f, Mound(2).y), reefHalf, 0.8f, 4f, 1.6f, 5f, 2);
            Home(SpeciesId.Seahorse, 2, 2.4f, new Vector3(DiveArt.KelpField.x, -12f, DiveArt.KelpField.y), new Vector3(7f, 1.2f, 7f), 0.3f, 2f, 1.4f, 2f, 1);
            Home(SpeciesId.Squid, 2, 1.8f, new Vector3(Mound(3).x, -8f, Mound(3).y), reefHalf, 1.4f, 8f, 2.6f, 4f, 3);
            Home(SpeciesId.GlowJelly, 2, 1.7f, open + new Vector3(0f, 0.8f, 0f), openHalf, 0.4f, 1.5f, 1.2f, 2f, 2);
            Bottom(SpeciesId.Crab, 2, 2.2f, Mound(0) + new Vector2(3f, -3f), 6f, 0.5f, 3f, 3f, 2);
            Bottom(SpeciesId.BlueCrab, 2, 2.2f, Mound(1) + new Vector2(-3f, -3f), 6f, 0.5f, 3.5f, 3f, 2);
            Bottom(SpeciesId.Lobster, 2, 1.3f, Mound(2) + new Vector2(3f, -2f), 5f, 0.4f, 3f, 3f, 3);
            Bottom(SpeciesId.Starfish, 2, 1.0f, Mound(4) + new Vector2(0f, -3f), 5f, 0.1f, 0f, 1f, 1);
            Bottom(SpeciesId.Octopus, 1, 2.2f, Mound(3) + new Vector2(-3f, 3f), 5f, 0.3f, 4f, 3f, 3);

            // ---- Zıpkın: atılınca uçan mızrak.
            Transform spearRoot = Empty("Zipkin", zone).transform;
            var spearKit = new MeshKit();
            spearKit.Beam(palette["Yellow"], new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, 0.55f), 0.06f);
            spearKit.Frustum(palette["Metal"], new Vector3(0f, 0f, 0.5f), 0.12f, 0f, 0.42f, 6, Quaternion.Euler(90f, 0f, 0f));
            spearKit.Box(palette["Navy"], new Vector3(0f, 0f, -0.88f), new Vector3(0.3f, 0.04f, 0.2f));
            spearKit.Box(palette["Navy"], new Vector3(0f, 0f, -0.88f), new Vector3(0.04f, 0.3f, 0.2f));
            Part("Mizrak", spearRoot, spearKit, default, false, "DiveSpear");
            var harpoon = root.gameObject.AddComponent<Harpoon>();
            Set(harpoon, "view", camera);
            Set(harpoon, "spear", spearRoot);

            // ---- Vurulan balığın üstündeki can çubuğu.
            RectTransform healthPanel = ui.WorldPanel("CanCubugu", zone, DiveZoneAt, new Vector2(170f, 40f), 0.9f, camera);
            ui.Image("Zemin", healthPanel, new Vector2(0.5f, 0.5f), Vector2.zero, healthPanel.sizeDelta, ui.Panel, HarborUi.Ink);
            Image healthFill = ui.Image("Dolum", healthPanel, new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(140f, 20f), ui.Panel,
                new Color(1f, 0.42f, 0.32f));
            healthPanel.gameObject.SetActive(false);

            // ---- Kontroller: dalış sürerken sağ üst köşede küçük bir liste.
            GameObject controlsObject = BuildDiveControls("DalisKontrol", root, false);

            // ---- Karartma: dalışa girerken ve çıkarken ekranı örter.
            var fadeObject = new GameObject("DalisKarartma", typeof(RectTransform));
            fadeObject.transform.SetParent(root, false);
            var fadeCanvas = fadeObject.AddComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 500;
            var fade = fadeObject.AddComponent<CanvasGroup>();
            var cover = new GameObject("Karartma", typeof(RectTransform)).AddComponent<Image>();
            cover.transform.SetParent(fadeObject.transform, false);
            cover.color = new Color(0.01f, 0.05f, 0.09f, 1f);
            cover.raycastTarget = false;
            cover.sprite = HarborAssets.Icon("ui_square", 8, _ => Color.white);
            var coverRect = cover.rectTransform;
            coverRect.anchorMin = Vector2.zero;
            coverRect.anchorMax = Vector2.one;
            coverRect.offsetMin = Vector2.zero;
            coverRect.offsetMax = Vector2.zero;

            // ---- Sesler ve ana denetleyici.
            var diveSound = root.gameObject.AddComponent<DiveSound>();
            Set(diveSound, "sounds", sounds);

            underwaterFade = fade;
            underwaterSound = diveSound;
            spearModel = spearRoot;

            var component = root.gameObject.AddComponent<DiveZone>();
            Set(component, "harbor", harbor);
            Set(component, "journal", journal);
            Set(component, "aquarium", aquarium);
            Set(component, "player", player);
            Set(component, "cameraRig", cameraRig);
            Set(component, "view", camera);
            Set(component, "sounds", sounds);
            Set(component, "effects", effects);
            Set(component, "hud", hud);
            Set(component, "cycle", cycle);
            Set(component, "sun", sunLight);
            Set(component, "diveSound", diveSound);
            Set(component, "entry", entry);
            Set(component, "entryMarker", entryMarker);
            Set(component, "entryPrompt", entryPrompt.gameObject);
            Set(component, "entryKeyCap", entryCap);
            Set(component, "zone", zone);
            Set(component, "diver", diver);
            Set(component, "start", start);
            Set(component, "exit", exit);
            Set(component, "exitPrompt", exitPrompt.gameObject);
            Set(component, "exitKeyCap", exitCap);
            Set(component, "plankton", plankton);
            Set(component, "bubbles", bubbles);
            Set(component, "harpoon", harpoon);
            Set(component, "gun", gun);
            Set(component, "muzzle", muzzle);
            Set(component, "healthBar", healthPanel.gameObject);
            Set(component, "healthFill", healthFill.rectTransform);
            Set(component, "upperArmRight", Bone(playerModel, "upperarm.r"));
            Set(component, "lowerArmRight", Bone(playerModel, "lowerarm.r"));
            Set(component, "handRight", Bone(playerModel, "handslot.r"));
            Set(component, "upperArmLeft", Bone(playerModel, "upperarm.l"));
            Set(component, "lowerArmLeft", Bone(playerModel, "lowerarm.l"));
            Set(component, "handLeft", Bone(playerModel, "handslot.l"));
            Set(component, "outfit", outfit);
            Set(component, "thighRight", Bone(playerModel, "upperleg.r"));
            Set(component, "thighLeft", Bone(playerModel, "upperleg.l"));
            Set(component, "shinRight", Bone(playerModel, "lowerleg.r"));
            Set(component, "footRight", Bone(playerModel, "foot.r"));
            Set(component, "toesRight", Bone(playerModel, "toes.r"));
            Set(component, "shinLeft", Bone(playerModel, "lowerleg.l"));
            Set(component, "footLeft", Bone(playerModel, "foot.l"));
            Set(component, "toesLeft", Bone(playerModel, "toes.l"));
            Set(component, "rockCenters", dive.RockCenters.ToArray());
            Set(component, "rockRadii", dive.RockRadii.ToArray());
            Set(component, "controls", controlsObject);
            Set(component, "crosshair", (RectTransform)controlsObject.transform.Find("Nisan"));
            Set(component, "surfaceFill", (RectTransform)controlsObject.transform.Find("Panel/YuzeyDolum"));
            Set(component, "fade", fade);

            Set(aquarium, "diveTarget", Marker(targets, "Hedef_Dalis", DivePierRing + Vector3.up * 3.4f));
            Set(aquarium, "diveGear", gear);
            return component;
        }

        /// <summary>Su altında süzülen deniz karı.</summary>
        private ParticleSystem MarineSnow(Transform zone, Mesh ball, Material material)
        {
            ParticleSystem plankton = Particles("Plankton", zone, ball, material);
            ParticleSystem.MainModule pm = plankton.main;
            pm.playOnAwake = true;
            pm.loop = true;
            pm.prewarm = true;
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(10f, 15f);
            pm.startSpeed = 0f;
            pm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            pm.maxParticles = 420;
            ParticleSystem.EmissionModule pe = plankton.emission;
            pe.rateOverTime = 34f;
            ParticleSystem.ShapeModule ps = plankton.shape;
            ps.shapeType = ParticleSystemShapeType.Box;
            ps.scale = new Vector3(38f, 18f, 38f);
            ParticleSystem.NoiseModule noise = plankton.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.15f;
            ParticleSystem.VelocityOverLifetimeModule drift = plankton.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(0.12f);
            drift.y = new ParticleSystem.MinMaxCurve(-0.06f);
            drift.z = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystem.SizeOverLifetimeModule snowSize = plankton.sizeOverLifetime;
            snowSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f),
                new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
            return plankton;
        }

        private ParticleSystem ZoneBubbles(Transform zone, Mesh ball, Material material)
        {
            ParticleSystem bubbles = Particles("Baloncuklar", zone, ball, material);
            ParticleSystem.MainModule bm = bubbles.main;
            bm.playOnAwake = true;
            bm.loop = true;
            bm.simulationSpace = ParticleSystemSimulationSpace.World;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.4f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
            bm.gravityModifier = -0.09f;
            bm.maxParticles = 80;
            ParticleSystem.EmissionModule be = bubbles.emission;
            be.rateOverTime = 0f;
            ParticleSystem.ShapeModule bs = bubbles.shape;
            bs.shapeType = ParticleSystemShapeType.Sphere;
            bs.radius = 0.12f;
            return bubbles;
        }

        /// <summary>Su altında sağ üst köşede duran tuş listesi.</summary>
        private GameObject BuildDiveControls(string name, Transform parent, bool submarine)
        {
            var controlsObject = new GameObject(name, typeof(RectTransform));
            controlsObject.transform.SetParent(parent, false);
            var controlsCanvas = controlsObject.AddComponent<Canvas>();
            controlsCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            controlsCanvas.sortingOrder = 11;
            var controlsScaler = controlsObject.AddComponent<CanvasScaler>();
            controlsScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            controlsScaler.referenceResolution = new Vector2(1920f, 1080f);
            controlsScaler.matchWidthOrHeight = 0.5f;
            Image controlsPanel = ui.Image("Panel", controlsObject.transform, new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(318f, submarine ? 416f : 362f), ui.Panel,
                HarborUi.Ink);
            Color capColor = new Color(0.96f, 0.97f, 1f);
            Color capInk = new Color(0.08f, 0.15f, 0.25f);

            // Tuş kapağı: açık renkli yuvarlak köşeli kutu ve üstünde koyu harf.
            void KeyCap(string text, float x, float y, float width, float font)
            {
                Image cap = ui.Image("Tus_" + text, controlsPanel.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, 44f), ui.Panel, capColor);
                var letter = ui.Text("Harf", cap.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width - 6f, 40f), text, font, capInk);
                HarborUi.Fit(letter, 16f);
            }

            void Label(string text, float x, float y)
            {
                var label = ui.Text("Yazi_" + text, controlsPanel.transform, new Vector2(0f, 1f), new Vector2(x, -y - 2f), new Vector2(318f - x - 10f, 40f), text,
                    30f, Color.white, TMPro.TextAlignmentOptions.Left);
                HarborUi.Fit(label, 18f);
            }

            const float rowGap = 54f;
            float top = 16f;
            for (int k = 0; k < 4; k++) KeyCap("WASD"[k].ToString(), 16f + k * 48f, top, 44f, 30f);
            Label(submarine ? "Drive" : "Swim", 214f, top);
            KeyCap("Space", 16f, top + rowGap, 100f, 26f);
            Label(submarine ? "Rise" : "Swim up", 128f, top + rowGap);
            KeyCap("Shift", 16f, top + rowGap * 2f, 100f, 26f);
            Label(submarine ? "Dive" : "Swim down", 128f, top + rowGap * 2f);

            // Fare: gövde, sol tuş vurgulu.
            float mouseY = top + rowGap * 3f;
            ui.Image("Fare", controlsPanel.transform, new Vector2(0f, 1f), new Vector2(26f, -mouseY), new Vector2(34f, 44f), ui.Panel, capColor);
            ui.Image("FareSol", controlsPanel.transform, new Vector2(0f, 1f), new Vector2(26f, -mouseY), new Vector2(17f, 21f), ui.Panel, HarborHud.GoldColor);
            ui.Image("FareCizgi", controlsPanel.transform, new Vector2(0f, 1f), new Vector2(42.5f, -mouseY), new Vector2(2f, 21f), ui.Panel, capInk);
            Label("Look & shoot", 74f, mouseY);
            KeyCap("J", 16f, top + rowGap * 4f, 44f, 30f);
            Label("Journal", 74f, top + rowGap * 4f);
            if (submarine)
            {
                KeyCap("F", 16f, top + rowGap * 5f, 44f, 30f);
                Label("Headlight", 74f, top + rowGap * 5f);
            }

            // Hem dalışta hem denizaltında: E basılı tutulunca yüzeye çıkılır; şerit tuttukça dolar (genişliğini DiveZone/SubZone ayarlar).
            float surfaceRow = top + rowGap * (submarine ? 6f : 5f);
            KeyCap("E", 16f, surfaceRow, 44f, 30f);
            Label("Hold to surface", 74f, surfaceRow);
            ui.Image("YuzeyZemin", controlsPanel.transform, new Vector2(0f, 1f), new Vector2(16f, -(surfaceRow + 54f)), new Vector2(286f, 8f),
                ui.Panel, new Color(1f, 1f, 1f, 0.18f));
            ui.Image("YuzeyDolum", controlsPanel.transform, new Vector2(0f, 1f), new Vector2(16f, -(surfaceRow + 54f)), new Vector2(0f, 8f),
                ui.Panel, HarborHud.GoldColor);

            if (submarine)
            {
                // Altta ortada derinlik ve yön (yazıyı SubZone günceller).
                Image depth = ui.Image("Derinlik", controlsObject.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(430f, 56f), ui.Panel,
                    HarborUi.Ink);
                var reading = ui.Text("Yazi", depth.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(410f, 48f), "Depth 0 m", 32f, Color.white);
                HarborUi.Fit(reading, 20f);
            }

            // Nişan: ekranın ortasında küçük bir nokta.
            Image aim = ui.Image("Nisan", controlsObject.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f), ui.Disc, HarborUi.Ink);
            ui.Image("Nokta", aim.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f), ui.Disc, Color.white);

            controlsObject.SetActive(false);
            return controlsObject;
        }

        /// <summary>Üstünde "E" tuşu olan küçük dünya göstergesi.</summary>
        private RectTransform KeyPrompt(string name, Transform parent, Vector3 position, out RectTransform cap)
        {
            RectTransform prompt = ui.WorldPanel(name, parent, position, new Vector2(120f, 120f), 0.95f, camera);
            ui.Image("Zemin", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, prompt.sizeDelta, ui.Disc, HarborUi.Ink);
            Image image = ui.Image("Tus", prompt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f), ui.Panel, new Color(0.96f, 0.97f, 1f));
            ui.Text("Harf", image.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f), "E", 50f, new Color(0.08f, 0.15f, 0.25f));
            prompt.gameObject.SetActive(false);
            cap = image.rectTransform;
            return prompt;
        }
    }
}
