using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Denizaltı: dalış iskelesinin batısındaki iskele ve suda parça parça kurulan denizaltı, ayrıca çok aşağıdaki karanlık
    /// derin bölge (taban, kayalar, ışıyan bitkiler, derin deniz balıkları, far ve zıpkın).
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        // Denizaltı iskelesinin ucundaki binme halkası ve denizaltının suda durduğu yer (burnu açık denize, güneye bakar).
        // Kıyıda batıdan doğuya: denizaltı, vapur (kapının önünde), dalış. Aralarındaki boşluklar eşittir (yaklaşık 9 m).
        private const float SubPierX = -1.8f;
        private static readonly Vector3 SubPierRing = new Vector3(SubPierX, DeckY, 29.6f + HorizonShift);
        private static readonly Vector3 SubMooring = new Vector3(SubPierX + 2.5f, 0.12f, 27.9f + HorizonShift);
        private const float SubScale = 0.8f;
        private static readonly Vector3 DeepZoneAt = new Vector3(0f, -600f, 0f);
        private static readonly Vector3 DeepStart = new Vector3(0f, -14f, -188f);
        private static readonly Vector3 DeepExit = new Vector3(0f, -2.6f, -182f);

        private Material subPaint;
        private Material subGlass;
        private Material subGlow;

        private static string SubPalettePath => HarborAssets.Root + "/Textures/sub_palette.png";

        private void SubMaterials()
        {
            if (subPaint != null) return;
            subPaint = FishermanLook.PaletteMaterial(SubPalettePath, "SubPaint", SubmarineArt.Colors);
            subPaint.SetFloat("_Smoothness", 0.35f);
            SaveMaterial(subPaint);
            subGlow = HarborAssets.Unlit("SubGlow", Color.white);
            subGlow.SetTexture("_BaseMap", HarborAssets.Load<Texture2D>(SubPalettePath));
            SaveMaterial(subGlow);
            subGlass = SubTransparent("SubGlass", new Color(0.60f, 0.90f, 1f, 0.15f), null, false);
        }

        private static void SaveMaterial(Material material)
        {
            UnityEditor.EditorUtility.SetDirty(material);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(material);
        }

        /// <summary>Işıksız saydam malzeme; <paramref name="additive"/> ise altındakini parlatır.</summary>
        private static Material SubTransparent(string name, Color color, Texture texture, bool additive)
        {
            Material material = HarborAssets.Unlit(name, color);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", 5f);
            material.SetFloat("_DstBlend", additive ? 1f : 10f);
            material.SetFloat("_SrcBlendAlpha", additive ? 0f : 1f);
            material.SetFloat("_DstBlendAlpha", additive ? 1f : 10f);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = additive ? 3100 : 3000;
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("ShadowCaster", false);
            SaveMaterial(material);
            return material;
        }

        private Mesh SubShape(string name, Action<SubmarineArt.Shape> draw, out Material[] materials, out int[] ends, float scale = 1f,
            Vector3 offset = default)
        {
            SubMaterials();
            var shape = new SubmarineArt.Shape();
            draw(shape);
            ends = shape.Ends;
            materials = shape.Materials(subPaint, subGlass, subGlow);
            return HarborAssets.Save(name, shape.ToMesh(name, scale, offset));
        }

        /// <summary>Satın alma noktasının üstünde dönen küçük denizaltı.</summary>
        private Mesh SubSample(out Material[] materials) =>
            SubShape("AquariumPadSub", s =>
            {
                SubmarineArt.Hull(s);
                SubmarineArt.Dome(s);
                SubmarineArt.Engine(s);
            }, out materials, out _, 0.23f, new Vector3(0f, -0.2f, 0.4f));

        /// <summary>Denizaltının bütün parçaları verilen kökün altına kurulur.</summary>
        private (MeshFilter hull, MeshFilter dome, MeshFilter engine, Transform propeller, MeshRenderer lenses, int[] hullEnds, int[] domeEnds, int[] engineEnds)
            BuildCraft(Transform root)
        {
            Mesh hull = SubShape("SubHull", SubmarineArt.Hull, out Material[] hullMaterials, out int[] hullEnds);
            Mesh dome = SubShape("SubDome", SubmarineArt.Dome, out Material[] domeMaterials, out int[] domeEnds);
            Mesh engine = SubShape("SubEngine", SubmarineArt.Engine, out Material[] engineMaterials, out int[] engineEnds);
            Mesh propeller = SubShape("SubPropeller", SubmarineArt.Propeller, out Material[] propellerMaterials, out _);
            Mesh lenses = SubShape("SubLenses", SubmarineArt.Lenses, out Material[] lensMaterials, out _);
            return (Instance("Govde", root, hull, hullMaterials, default).GetComponent<MeshFilter>(),
                Instance("Kubbe", root, dome, domeMaterials, default).GetComponent<MeshFilter>(),
                Instance("Motor", root, engine, engineMaterials, default).GetComponent<MeshFilter>(),
                Instance("Pervane", root, propeller, propellerMaterials, SubmarineArt.PropellerAt).transform,
                Instance("FarCamlari", root, lenses, lensMaterials, default, false).GetComponent<MeshRenderer>(),
                hullEnds, domeEnds, engineEnds);
        }

        private SubZone BuildSubmarine(HarborPlayer player, Aquarium aquarium)
        {
            SubMaterials();
            float o = HorizonShift;
            Transform root = Empty("Denizalti", world).transform;
            Transform targets = Empty("DenizaltiHedefleri", world).transform;

            // ---- İskele: her direk ve tahta ayrı bir parça olarak yerine oturur.
            var kit = new MeshKit();
            var dockEnds = new List<int>();
            void Piece() => dockEnds.Add(kit.VertexCount);
            float x = SubPierRing.x;
            for (int s = -1; s <= 1; s += 2)
            for (int z = 0; z < 2; z++)
            {
                kit.Cylinder(p.WoodDark, new Vector3(x + s * 0.92f, -1f, (z == 0 ? 29.1f : 32.6f) + o), 0.14f, 1.95f, 8, p.PlankC);
                Piece();
            }

            for (int i = 0; i < 8; i++)
            {
                kit.Box(i % 2 == 0 ? p.PlankA : p.PlankB, new Vector3(x, 0.55f, 33.0f + o - i * 0.55f), new Vector3(1.9f, 0.14f, 0.5f));
                Piece();
            }

            foreach (float z in new[] { 29.45f, 31.7f })
            {
                kit.Cylinder(p.Metal, new Vector3(x + 0.78f, 0.62f, z + o), 0.09f, 0.28f, 8);
                kit.Box(p.Metal, new Vector3(x + 0.78f, 0.93f, z + o), new Vector3(0.22f, 0.07f, 0.22f));
                Piece();
            }

            GameObject dock = Part("Iskele", root, kit, default, true, "SubPier");

            // ---- Suda duran denizaltı (aşamalar alındıkça parça parça kurulur).
            Transform moored = Empty("Tekne", root, SubMooring).transform;
            moored.localRotation = Quaternion.Euler(0f, 180f, 0f);
            moored.localScale = Vector3.one * SubScale;
            var craftParts = BuildCraft(moored);

            var yard = root.gameObject.AddComponent<SubmarineYard>();
            Set(yard, "effects", effects);
            Set(yard, "sounds", sounds);
            Set(yard, "cameraRig", cameraRig);
            Set(yard, "walkArea", walkArea);
            Set(yard, "models", new[] { dock.GetComponent<MeshFilter>(), craftParts.hull, craftParts.dome, craftParts.engine });
            Set(yard, "dockEnds", dockEnds.ToArray());
            Set(yard, "hullEnds", craftParts.hullEnds);
            Set(yard, "domeEnds", craftParts.domeEnds);
            Set(yard, "engineEnds", craftParts.engineEnds);
            Set(yard, "finishing", new[] { craftParts.propeller.gameObject, craftParts.lenses.gameObject });
            Set(yard, "craft", moored);
            Set(yard, "dockView", Empty("IskeleBakis", root, new Vector3(SubPierX + 1.2f, 1f, 30.6f + o)).transform);
            walkArea.ConfigureSub(new[] { new WalkArea.Zone(SubPierX - 0.85f, 28.9f + o, SubPierX + 0.85f, 35.0f + o) });

            // ---- Binme halkası.
            Transform entry = Empty("DenizaltiHalka", root, SubPierRing).transform;
            Transform entryMarker = FloorRing(root, SubPierRing, 0.95f, p.Marker, "SubRingPier");
            RectTransform entryPrompt = KeyPrompt("DenizaltiGosterge", root, SubPierRing + new Vector3(0f, 2.2f, 0f), out RectTransform entryCap);

            SubZone component = BuildDeep(root, player, aquarium);
            Set(component, "entry", entry);
            Set(component, "entryMarker", entryMarker);
            Set(component, "entryPrompt", entryPrompt.gameObject);
            Set(component, "entryKeyCap", entryCap);

            Set(aquarium, "yard", yard);
            Set(aquarium, "subTarget", Marker(targets, "Hedef_Denizalti", SubPierRing + Vector3.up * 3.4f));
            return component;
        }

        /// <summary>Kameraya bakan yumuşak ışık lekesi için dört köşeli düzlem.</summary>
        private static Mesh GlowQuad(string name, float half)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(-half, -half), new Vector3(-half, half), new Vector3(half, half), new Vector3(half, -half) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Derin deniz modellerini (DeepFishArt) bir kez kurup varlık olarak saklar; boyanan ve ışıyan yerler ortak paletten gelir.</summary>
        private sealed class DeepModels
        {
            private readonly Material paint;
            private readonly Material glow;

            public DeepModels()
            {
                string path = HarborAssets.Root + "/Textures/deep_fish_palette.png";
                Texture2D palette = DeepFishArt.Palette();
                HarborAssets.EnsureFolder(HarborAssets.Root + "/Textures");
                HarborAssets.WriteIfChanged(path, palette.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(palette);
                UnityEditor.AssetDatabase.ImportAsset(path);
                var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();

                paint = HarborAssets.Textured("DeepFishPaint", path);
                paint.SetFloat("_Smoothness", 0.18f);
                SaveMaterial(paint);
                glow = HarborAssets.Unlit("DeepFishGlow", Color.white);
                glow.SetTexture("_BaseMap", HarborAssets.Load<Texture2D>(path));
                SaveMaterial(glow);
            }

            /// <summary>Türün mesh'i, malzemeleri ve boyunu <paramref name="length"/> metre yapan ölçek.</summary>
            public (Mesh mesh, Material[] materials, float scale) Get(SpeciesId id, float length, Material glass)
            {
                Mesh mesh = HarborAssets.Save("DeepFish_" + id, DeepFishArt.Build(id.ToString()));
                var all = new[] { paint, glow, glass };
                var materials = new Material[mesh.subMeshCount];
                Array.Copy(all, materials, materials.Length);
                return (mesh, materials, length / mesh.bounds.size.z);
            }
        }

        // ---------------------------------------------------------------- Derin bölge

        private SubZone BuildDeep(Transform parent, HarborPlayer player, Aquarium aquarium)
        {
            var palette = new AquariumPalette(p);
            var dive = new DiveArt(new AquariumArt(palette), palette);
            Transform zone = Empty("DerinDeniz", parent, DeepZoneAt).transform;
            var rng = new System.Random(23);
            float R() => (float)rng.NextDouble();

            var rockCenters = new List<Vector3>();
            var rockRadii = new List<Vector3>();
            BuildDeepWorld(zone, rockCenters, rockRadii);

            // ---- Çıkış halkası ve altındaki soluk ışık sütunu.
            Transform exit = Empty("CikisHalka", zone, DeepExit).transform;
            var ring = new MeshKit();
            ring.Ring(p.Marker, Vector3.zero, 1.6f, 2.0f, 28);
            for (int i = 0; i < 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f, b = (i + 1) / 28f * Mathf.PI * 2f;
                Vector3 ra = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), rb = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                ring.Face(p.Marker, Vector3.up * 3f, ra * 1.6f, ra * 2.0f, rb * 2.0f, rb * 1.6f);
            }

            Part("Halka", exit, ring, default, false, "SubExitRing");
            Material exitGlow = SubTransparent("SubExitGlow", new Color(0.35f, 0.80f, 0.85f, 0.16f),
                HarborAssets.Load<Texture2D>(HarborAssets.Root + "/Textures/dive_shaft.png"), true);
            GameObject pillar = Instance("Sutun", exit, HarborAssets.Load<Mesh>(HarborAssets.Root + "/Meshes/DiveShaft.asset"),
                new[] { exitGlow }, default, false);
            pillar.transform.localScale = new Vector3(2.4f, 7f, 2.4f);
            RectTransform exitPrompt = KeyPrompt("CikisGosterge", zone, DeepZoneAt + DeepExit + new Vector3(0f, 1.6f, 0f), out RectTransform exitCap);

            // ---- Denizaltı, pilot yeri, farlar.
            Transform craft = Empty("Tekne", zone, DeepStart).transform;
            craft.localScale = Vector3.one * SubScale;
            var craftParts = BuildCraft(craft);
            Transform seat = Empty("Koltuk", craft, SubmarineArt.Seat).transform;
            Transform muzzle = Empty("Agiz", craft, SubmarineArt.SpearAt + Vector3.forward * 1.15f).transform;

            Light Lamp(string name, Vector3 at, LightType type, Color color, float intensity, float range)
            {
                Transform node = Empty(name, craft, at).transform;
                var light = node.gameObject.AddComponent<Light>();
                light.type = type;
                light.color = color;
                light.intensity = intensity;
                light.range = range;
                light.shadows = LightShadows.None;
                return light;
            }

            Light headlight = Lamp("Far", new Vector3(0f, -0.55f, 1.75f), LightType.Spot, new Color(1f, 0.93f, 0.72f), 520f, 38f);
            headlight.spotAngle = 68f;
            headlight.innerSpotAngle = 34f;
            headlight.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Lamp("KabinIsigi", SubmarineArt.Head + new Vector3(0f, 0.25f, 0.45f), LightType.Point, new Color(1f, 0.82f, 0.55f), 1.6f, 2.1f);
            // Denizaltının kendisi karanlıkta kaybolmasın.
            Lamp("YanDolgu", new Vector3(2.4f, 1.8f, 0.4f), LightType.Point, new Color(0.62f, 0.75f, 1f), 6f, 8f);
            Lamp("ArkaDolgu", new Vector3(-1.4f, 2.6f, -3.2f), LightType.Point, new Color(0.55f, 0.68f, 1f), 5f, 7f);

            Texture2D fadeTexture = HarborAssets.Icon("sub_beam", 64, q => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - (q.y + 1f) * 0.5f), 1.4f))).texture;
            Material beam = SubTransparent("SubBeam", new Color(1f, 0.93f, 0.70f, 0.05f), fadeTexture, true);
            Material halo = SubTransparent("SubHalo", new Color(1f, 0.90f, 0.62f, 0.16f), null, true);
            Transform glare = Empty("Huzme", craft).transform;
            Mesh beams = HarborAssets.Save("SubBeams", SubmarineArt.Beams());
            Instance("Koniler", glare, beams, new[] { beam }, default, false);
            var halos = new MeshKit();
            foreach (float side in new[] { -1f, 1f })
                halos.Ball(halo, SubmarineArt.LampAt(side) + Vector3.forward * 0.05f, Vector3.one * SubmarineArt.LampRadius * 1.7f);
            Part("Hale", glare, halos, default, false, "SubHalos");

            Material lampOff = HarborAssets.Unlit("SubGlowOff", new Color(0.28f, 0.32f, 0.40f));
            lampOff.SetTexture("_BaseMap", HarborAssets.Load<Texture2D>(SubPalettePath));
            SaveMaterial(lampOff);

            // ---- Parçacıklar.
            Mesh ball = HarborAssets.Load<Mesh>(HarborAssets.Root + "/Meshes/DiveBall.asset");
            ParticleSystem snow = MarineSnow(zone, ball, HarborAssets.Unlit("DeepSnow", new Color(0.42f, 0.55f, 0.72f)));
            ParticleSystem bubbles = ZoneBubbles(zone, ball, palette["Bubble"]);

            // ---- Balıklar.
            Transform fishRoot = Empty("Baliklar", zone).transform;
            DiveFish SwimFish(string name, Mesh mesh, Material[] materials, float scale, int species, float speed, float turn, Vector3 center,
                Vector3 half, float flee, float boost, float wiggle, float hit, int health, DiveFish leader = null, Vector3 follow = default)
            {
                Transform node = Empty(name, fishRoot).transform;
                Transform body = Instance("Govde", node, mesh, materials, default, false).transform;
                body.localScale = Vector3.one * scale;
                var fish = node.gameObject.AddComponent<DiveFish>();
                Set(fish, "species", species);
                Set(fish, "speed", speed);
                Set(fish, "turnRate", turn);
                Set(fish, "areaCenter", DeepZoneAt + center);
                Set(fish, "areaHalf", half);
                if (leader != null) Set(fish, "leader", leader);
                Set(fish, "follow", follow);
                Set(fish, "fleeRadius", flee);
                // Dingin, iri ya da yavaş derin su canlıları yakına düşen atıştan ürkmez.
                Set(fish, "calm", species == (int)SpeciesId.Sunfish || species == (int)SpeciesId.Oarfish || species == (int)SpeciesId.SpermWhale
                    || species == (int)SpeciesId.Coelacanth || species == (int)SpeciesId.Nautilus || species == (int)SpeciesId.DumboOctopus);
                Set(fish, "fleeBoost", boost);
                Set(fish, "body", body);
                Set(fish, "wiggle", wiggle);
                Set(fish, "hitRadius", hit);
                Set(fish, "health", health);
                return fish;
            }


            // Her tür bir yer işaretinin yakınında yaşar (günlükte yer ipucu verilmez).
            var models = new DeepModels();

            // Model boyu (z) verilen metreye ölçeklenir; balığın alanı bölgenin yerel ekseninde merkez ve yarı boyuttur.
            void Live(SpeciesId id, int count, float length, Vector3 center, Vector3 half, float speed, float turn, float flee, float boost, float wiggle,
                float hit, int health)
            {
                (Mesh mesh, Material[] materials, float scale) = models.Get(id, length, subGlass);
                for (int i = 0; i < count; i++)
                    SwimFish(id.ToString() + i, mesh, materials, scale, (int)id, speed, turn, center, half, flee, boost, wiggle, hit, health);
            }

            // Dipte oturanlar: verilen (x, z) çevresinde zemine yaslanır.
            void Sit(SpeciesId id, int count, float length, float x, float z, float spread, float speed, float flee, float boost, float wiggle, float hit,
                int health)
            {
                (Mesh mesh, Material[] materials, float scale) = models.Get(id, length, subGlass);
                float rest = Mathf.Max(0.05f, -mesh.bounds.min.y * scale - 0.05f);
                for (int i = 0; i < count; i++)
                {
                    DiveFish fish = SwimFish(id.ToString() + i, mesh, materials, scale, (int)id, speed, 40f, new Vector3(x, DeepFloor(x, z) + rest, z),
                        new Vector3(spread, 0.2f, spread), flee, boost, wiggle, hit, health);
                    Set(fish, "grounded", true);
                    Set(fish, "rest", rest);
                }
            }

            // ---- Alacakaranlık.
            AquariumArt.BigMesh shark = AquariumArt.LoadBig("Shark", 5.2f, "DeepShark");
            Mesh sharkMesh = HarborAssets.Save("DeepShark", shark.mesh);
            // Yerden yükseklikle verilen merkez.
            Vector3 Over(Vector2 at, float height) => new Vector3(at.x, DeepFloor(at.x, at.y) + height, at.y);
            SwimFish("Shark0", sharkMesh, shark.materials, 1f, (int)SpeciesId.Shark, 3.4f, 45f, new Vector3(20f, -24f, -160f), new Vector3(80f, 8f, 36f),
                9f, 2.0f, 8f, 1.9f, 6);
            Live(SpeciesId.Sunfish, 1, 1.9f, Over(GardenAt, 20f), new Vector3(18f, 5f, 18f), 1.0f, 30f, 7f, 1.9f, 3f, 1.7f, 4);
            Live(SpeciesId.Oarfish, 1, 7.5f, Over(KelpAt, 11f), new Vector3(15f, 4f, 13f), 1.9f, 34f, 10f, 2.6f, 6f, 1.9f, 5);
            Live(SpeciesId.Hammerhead, 1, 5.0f, Over(NeedlesAt, 15f), new Vector3(24f, 6f, 24f), 3.2f, 45f, 9f, 2.0f, 7f, 1.8f, 6);
            Live(SpeciesId.Coelacanth, 1, 3.1f, new Vector3(CaveAt.x, TwilightFloor + 4.5f, CaveAt.y + 18f), new Vector3(2.6f, 1.6f, 7f), 0.8f, 50f, 6f, 2.4f, 6f, 1.1f, 4);
            Live(SpeciesId.SpermWhale, 1, 11f, new Vector3(5f, -30f, -86f), new Vector3(70f, 8f, 18f), 1.8f, 14f, 10f, 1.8f, 2.5f, 3.2f, 10);

            // ---- Gece yarısı. Fener balığı: karanlıkta yalnız feneri görünür; far tutulunca bir an donakalır, sonra hızla
            // kaçar. Tek vuruş yeter.
            (Mesh angler, Material[] anglerMaterials, float anglerScale) = models.Get(SpeciesId.Anglerfish, 2.8f, subGlass);
            Material lureGlow = HarborAssets.Unlit("DeepLure", new Color(0.78f, 1f, 0.90f));
            Texture2D softGlow = HarborAssets.Icon("sub_glow", 64, q => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - q.magnitude), 1.8f))).texture;
            Material lureHalo = SubTransparent("DeepLureHalo", new Color(0.45f, 1f, 0.80f, 0.60f), softGlow, true);
            Mesh haloQuad = HarborAssets.Save("DeepLureHaloQuad", GlowQuad("DeepLureHaloQuad", 0.75f));
            var lureKit = new MeshKit();
            // Modeldeki fenerin yeri.
            Vector3 lureAt = new Vector3(0f, 0.465f, 0.572f) * anglerScale;
            lureKit.Ball(lureGlow, lureAt, Vector3.one * 0.13f);
            Mesh lureMesh = HarborAssets.Save("DeepLure", lureKit.ToMesh("DeepLure"));
            for (int i = 0; i < 2; i++)
            {
                // Biri batık kentin batısında, biri kuzeydoğuda karanlıkta.
                float side = i == 0 ? -34f : 44f, depth = i == 0 ? 20f : 34f;
                DiveFish fish = SwimFish("Anglerfish" + i, angler, anglerMaterials, anglerScale, (int)SpeciesId.Anglerfish, 0.7f, 40f,
                    new Vector3(side, DeepFloor(side, depth) + 9f, depth), new Vector3(14f, 2.5f, 14f), 10f, 5f, 5f, 1.3f, 1);
                Transform lure = Instance("Fener", fish.transform, lureMesh, lureKit.Materials, default, false).transform;
                // Yumuşak ışık halesi hep kameraya bakar.
                Transform halo2 = Instance("Hale", lure, haloQuad, new[] { lureHalo }, lureAt, false).transform;
                Set(halo2.gameObject.AddComponent<Billboard>(), "viewer", camera.transform);
                Set(fish, "lurker", true);
                Set(fish, "lure", lure);
            }

            Live(SpeciesId.Viperfish, 1, 2.9f, Over(AnchorAt, 14f), new Vector3(12f, 5f, 12f), 2.4f, 70f, 8f, 2.6f, 8f, 1.0f, 3);
            Live(SpeciesId.Nautilus, 1, 2.0f, Over(RuinsAt, 7f), new Vector3(13f, 2.5f, 9f), 0.6f, 30f, 4f, 2.0f, 2f, 1.1f, 5);
            Live(SpeciesId.GulperEel, 1, 3.8f, Over(PlaneAt, 9f), new Vector3(12f, 4f, 9f), 1.4f, 40f, 8f, 2.4f, 10f, 1.3f, 3);
            Live(SpeciesId.VampireSquid, 1, 2.3f, Over(ForestAt, 10f), new Vector3(12f, 3f, 12f), 0.8f, 40f, 7f, 3.0f, 2f, 1.2f, 3);
            Live(SpeciesId.Barreleye, 1, 2.3f, Over(ArchAt, 27f), new Vector3(12f, 3f, 12f), 1.2f, 60f, 7f, 2.6f, 5f, 1.15f, 2);
            Live(SpeciesId.FrilledShark, 1, 4.2f, Over(ArchAt, 6f), new Vector3(12f, 2.5f, 10f), 1.8f, 40f, 8f, 2.2f, 14f, 1.5f, 5);
            Live(SpeciesId.GoblinShark, 1, 4.2f, Over(WreckAt, 11f), new Vector3(17f, 4f, 15f), 2.0f, 40f, 9f, 2.2f, 7f, 1.6f, 5);

            // ---- Dip.
            Sit(SpeciesId.GiantIsopod, 2, 2.4f, WhaleAt.x, WhaleAt.y, 12f, 0.35f, 4f, 3f, 0f, 1.2f, 4);
            // Gerçek derinliklere göre: Tripod Fish en derinde (hendekte), Blobfish yamacın üstünde, Spider Crab sığ mercan bahçesinde yaşar.
            Sit(SpeciesId.TripodFish, 1, 2.6f, TrenchX(176f), 176f, 4f, 0.2f, 5f, 6f, 0f, 1.0f, 2);
            Live(SpeciesId.DumboOctopus, 1, 2.1f, Over(WhaleAt, 12f), new Vector3(11f, 3.5f, 11f), 0.9f, 45f, 6f, 2.4f, 2f, 1.15f, 2);
            Sit(SpeciesId.Blobfish, 1, 2.2f, 0f, 88f, 4f, 0.25f, 4f, 4f, 2f, 1.1f, 2);
            Live(SpeciesId.Chimaera, 1, 3.4f, Over(CrystalAt, 12f), new Vector3(18f, 4f, 16f), 1.6f, 45f, 8f, 2.4f, 6f, 1.2f, 4);
            Sit(SpeciesId.SpiderCrab, 2, 3.0f, GardenAt.x + 6f, GardenAt.y + 6f, 7f, 0.5f, 5f, 3f, 0f, 1.6f, 4);

            // Ev sularının tek derin deniz canlısı: Dev Kalamar, batık kentin üstündeki karanlıkta. Günlükte varsa süstür.
            Mesh giant = dive.TankSpecies((int)SpeciesId.GiantSquid, out Material[] giantMaterials);
            SwimFish("GiantSquid0", giant, giantMaterials, 9f / Mathf.Max(0.1f, giant.bounds.size.z), (int)SpeciesId.GiantSquid, 1.6f, 28f,
                Over(RuinsAt, 30f), new Vector3(24f, 5f, 20f), 10f, 2.0f, 4f, 2.6f, 8);

            // Süs: kendi ışığıyla parlayan küçük sürüler.
            Material lantern = HarborAssets.Unlit("DeepLantern", new Color(0.32f, 0.80f, 0.92f));
            var schools = new (float x, float z, float height)[]
            {
                (-70f, -185f, 16f), (40f, -175f, 20f), (-5f, -92f, 22f), (85f, -108f, 18f),
                (-40f, -30f, 20f), (40f, -8f, 26f), (-85f, 30f, 18f), (0f, 58f, 22f), (88f, 20f, 24f),
                (-85f, 120f, 22f), (30f, 112f, 26f), (-10f, 170f, 24f), (70f, 205f, 18f), (-70f, 200f, 20f)
            };
            for (int g = 0; g < schools.Length; g++)
            {
                Mesh small = dive.SmallFish(g % 4);
                var materials = new Material[dive.LastMaterials.Length];
                for (int m = 0; m < materials.Length; m++) materials[m] = lantern;
                (float x, float z, float height) = schools[g];
                var center = new Vector3(x, DeepFloor(x, z) + height, z);
                var half = new Vector3(14f, 5f, 14f);
                DiveFish lead = SwimFish($"FenerSurusu{g}_0", small, materials, 0.55f, -1, 1.5f, 110f, center, half, 0f, 1f, 14f, 0.3f, 1);
                for (int k = 1; k < 7; k++)
                    SwimFish($"FenerSurusu{g}_{k}", small, materials, 0.55f, -1, 1.5f, 130f, center, half, 0f, 1f, 14f, 0.3f, 1, lead,
                        new Vector3((R() - 0.5f) * 2.6f, (R() - 0.5f) * 1.2f, -R() * 2.6f));
            }

            // Denizanaları: kubbesi önde ağır ağır süzülür, kendi ışığıyla seçilir.
            Material jellySkin = SubTransparent("DeepJelly", new Color(0.55f, 0.70f, 1f, 0.34f), null, false);
            Material jellyCore = HarborAssets.Unlit("DeepJellyCore", new Color(0.92f, 0.56f, 0.95f));
            var jellyKit = new MeshKit();
            jellyKit.Ball(jellyCore, new Vector3(0f, 0f, 0.12f), new Vector3(0.16f, 0.16f, 0.12f));
            jellyKit.Ball(jellySkin, new Vector3(0f, 0f, 0.14f), new Vector3(0.5f, 0.5f, 0.36f));
            for (int k = 0; k < 8; k++)
            {
                float angle = k / 8f * Mathf.PI * 2f;
                var rim = new Vector3(Mathf.Cos(angle) * 0.36f, Mathf.Sin(angle) * 0.36f, -0.05f);
                var middle = rim * 0.75f + new Vector3(0f, 0f, -0.55f);
                jellyKit.Beam(jellyCore, rim, middle, 0.025f);
                jellyKit.Beam(jellyCore, middle, rim * 0.95f + new Vector3(0f, 0f, -1.1f - (k % 3) * 0.2f), 0.018f);
            }

            Mesh jelly = HarborAssets.Save("DeepJellyfish", jellyKit.ToMesh("DeepJellyfish"));
            for (int i = 0; i < 34; i++)
            {
                float x = -92f + R() * 184f, z = -185f + R() * 385f;
                var center = new Vector3(x, DeepFloor(x, z) + 14f + R() * 14f, z);
                SwimFish("Denizanasi" + i, jelly, jellyKit.Materials, 0.8f + R() * 1.4f, -1, 0.35f + R() * 0.3f, 18f, center, new Vector3(9f, 6f, 9f),
                    0f, 1f, 4f, 0.3f, 1);
            }

            // ---- Zıpkın, can çubuğu, kontroller, denetleyici.
            Transform control = Empty("DerinDenizKontrol", parent).transform;
            GameObject spear = UnityEngine.Object.Instantiate(spearModel.gameObject, zone);
            spear.name = "Zipkin";
            var harpoon = control.gameObject.AddComponent<Harpoon>();
            Set(harpoon, "view", camera);
            Set(harpoon, "spear", spear.transform);

            RectTransform healthPanel = ui.WorldPanel("CanCubugu", zone, DeepZoneAt, new Vector2(170f, 40f), 0.9f, camera);
            ui.Image("Zemin", healthPanel, new Vector2(0.5f, 0.5f), Vector2.zero, healthPanel.sizeDelta, ui.Panel, HarborUi.Ink);
            Image healthFill = ui.Image("Dolum", healthPanel, new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(140f, 20f), ui.Panel,
                new Color(1f, 0.42f, 0.32f));
            healthPanel.gameObject.SetActive(false);

            GameObject controls = BuildDiveControls("DenizaltiKontrol", control, true);
            // Sonar (dükkândan alınır): derinlik yazısının üstünde aranan balığa dönen ok, uzaklığı ve yüksekliği.
            Sprite pointer = HarborAssets.Icon("ui_sonar", 64, q =>
            {
                bool body = q.y > -0.75f && Mathf.Abs(q.x) < (0.9f - q.y) * 0.45f;
                bool notch = Mathf.Abs(q.x) < (-0.3f - q.y) * 0.8f;
                return new Color(1f, 1f, 1f, body && !notch ? 1f : 0f);
            });
            Image sonar = ui.Image("Sonar", controls.transform, new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(430f, 60f), ui.Panel,
                HarborUi.Ink);
            Image sonarArrow = ui.Image("Ok", sonar.transform, Middle, new Vector2(-176f, 0f), new Vector2(46f, 46f), pointer,
                HarborHud.GoldColor);
            var sonarText = ui.Text("Yazi", sonar.transform, Middle, new Vector2(30f, 0f), new Vector2(340f, 48f), "SONAR", 30f, Color.white);
            HarborUi.Fit(sonarText, 18f);
            sonar.gameObject.SetActive(false);

            var component = control.gameObject.AddComponent<SubZone>();
            Set(component, "harbor", harbor);
            Set(component, "journal", journal);
            Set(component, "aquarium", aquarium);
            Set(component, "player", player);
            Set(component, "cameraRig", cameraRig);
            Set(component, "view", camera);
            Set(component, "sounds", sounds);
            Set(component, "effects", effects);
            Set(component, "hud", hud);
            Set(component, "sun", sunLight);
            Set(component, "diveSound", underwaterSound);
            Set(component, "zone", zone);
            Set(component, "craft", craft);
            Set(component, "seat", seat);
            Set(component, "start", Empty("Baslangic", zone, DeepStart).transform);
            Set(component, "exit", exit);
            Set(component, "exitPrompt", exitPrompt.gameObject);
            Set(component, "exitKeyCap", exitCap);
            Set(component, "snow", snow);
            Set(component, "bubbles", bubbles);
            Set(component, "propeller", craftParts.propeller);
            Set(component, "headlight", headlight);
            Set(component, "glare", glare.gameObject);
            Set(component, "lamps", craftParts.lenses);
            Set(component, "lampOn", subGlow);
            Set(component, "lampOff", lampOff);
            Set(component, "harpoon", harpoon);
            Set(component, "muzzle", muzzle);
            Set(component, "controls", controls);
            Set(component, "crosshair", (RectTransform)controls.transform.Find("Nisan"));
            Set(component, "surfaceFill", (RectTransform)controls.transform.Find("Panel/YuzeyDolum"));
            Set(component, "readout", controls.transform.Find("Derinlik/Yazi").GetComponent<TMPro.TMP_Text>());
            Set(component, "sonar", sonar.gameObject);
            Set(component, "sonarArrow", sonarArrow.rectTransform);
            Set(component, "sonarText", sonarText);
            Transform model = player.Model;
            Set(component, "upperArmRight", Bone(model, "upperarm.r"));
            Set(component, "lowerArmRight", Bone(model, "lowerarm.r"));
            Set(component, "wristRight", Bone(model, "wrist.r"));
            Set(component, "upperArmLeft", Bone(model, "upperarm.l"));
            Set(component, "lowerArmLeft", Bone(model, "lowerarm.l"));
            Set(component, "wristLeft", Bone(model, "wrist.l"));
            Set(component, "healthBar", healthPanel.gameObject);
            Set(component, "healthFill", healthFill.rectTransform);
            Set(component, "fade", underwaterFade);
            Set(component, "rockCenters", rockCenters.ToArray());
            Set(component, "rockRadii", rockRadii.ToArray());
            return component;
        }
    }
}
