using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;
using Object = UnityEngine.Object;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Ufuk adasındaki akvaryum: ada, büyük açık yapı (meydan, iki kanat, teraslar, dev okyanus tankı), tanklar,
    /// türlerin modelleri, satın alma noktaları, ziyaretçiler ve yürüme alanı. Çizim <see cref="AquariumArt.Grand"/>
    /// içindedir; yerler yapının merkezine göredir.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        /// <summary>
        /// Ufuk adasının ana adadan ne kadar uzağa (kuzeye, +z) taşındığı. Ada, iskeleleri, vapurun rıhtımı ve dalış iskelesi
        /// buna göre durur; vapurun rotası da buna göre uzar.
        /// </summary>
        public const float HorizonShift = 8f;
        // Adanın kıyıdaki köpük elipsi (deniz gölgelendiricisi ve gece göğü bunu kullanır).
        private static readonly Vector2 HorizonCenter = new Vector2(14.5f, 74.7f);
        private static readonly Vector2 HorizonRadius = new Vector2(40f, 29.5f);
        private static readonly Vector2 HorizonLighthouse = new Vector2(51.5f, 68f);
        // Yapının merkezi: güney kıyısı eski yerinde kalır (z 39,5), iskeleler adaya aynı yerden bağlanır.
        private static readonly Vector2 HallOrigin = new Vector2(14.5f, 62f);

        private const float AquariumPadY = 1.17f;
        // Fener yanınca gelen sayısı artar: aynı anda daha çok kişi görünsün.
        private const int VisitorCount = 30;
        // Gömülü hazinenin yeri (yapının merkezine göre x, z): adanın batı kumsalı.
        private static readonly Vector2 TreasureAt = new Vector2(-33f, -6f);

        private AquariumArt grandArt;
        private AquariumVisitors aquariumVisitors;
        private Vector2[] aquariumViews;
        private Vector3[] aquariumLooks;

        private static Vector3 HallAt(float x, float y, float z) => new Vector3(HallOrigin.x + x, y, HallOrigin.y + z);

        /// <summary>Adanın üst yüzeyinin köşeleri.</summary>
        private static Vector2[] HorizonOutline() =>
            AquariumArt.CoastLine().Select(c => new Vector2(HallOrigin.x + c.x, HallOrigin.y + c.z)).ToArray();

        // ---------------------------------------------------------------- Renkleri tek dokuya toplamak

        /// <summary>
        /// Yapıdaki onlarca düz rengi tek bir palet dokusuna çevirir: her mesh bir opak, bir ışıklı ve birkaç saydam
        /// malzemeyle çizilir (çizim çağrısı az olsun). Köşe sırası değişmez; parça parça yapım animasyonu bozulmaz.
        /// </summary>
        private sealed class PaintBaker
        {
            private const int Cells = 16;
            private readonly List<Color32> colors = new List<Color32>();
            private readonly Dictionary<Material, Material> sheer = new Dictionary<Material, Material>();
            private readonly Texture2D texture = new Texture2D(Cells, Cells, TextureFormat.RGBA32, false);
            private readonly string path = HarborAssets.Root + "/Textures/aquarium_palette.png";
            private readonly Material lit;
            private readonly Material lamp;

            public PaintBaker()
            {
                texture.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), Cells * Cells).ToArray());
                Write();
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                lit = HarborAssets.Textured("AqGPaint", path);
                lit.SetFloat("_Smoothness", 0.1f);
                SaveMaterial(lit);
                lamp = HarborAssets.Unlit("AqGLamp", Color.white);
                lamp.SetTexture("_BaseMap", HarborAssets.Load<Texture2D>(path));
                SaveMaterial(lamp);
            }

            private void Write()
            {
                HarborAssets.EnsureFolder(HarborAssets.Root + "/Textures");
                HarborAssets.WriteIfChanged(path, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }

            public void Finish()
            {
                Write();
                Object.DestroyImmediate(texture);
            }

            private Vector2 Cell(Color32 color)
            {
                int index = colors.FindIndex(c => c.r == color.r && c.g == color.g && c.b == color.b);
                if (index < 0)
                {
                    index = colors.Count;
                    if (index >= Cells * Cells) throw new InvalidOperationException("Palet dokusu doldu.");
                    colors.Add(color);
                    texture.SetPixel(index % Cells, index / Cells, color);
                }

                return new Vector2((index % Cells + 0.5f) / Cells, (index / Cells + 0.5f) / Cells);
            }

            public Mesh Bake(MeshKit kit, string name, out Material[] materials)
            {
                Mesh mesh = kit.ToMesh(name);
                Material[] source = kit.Materials;
                var uv = new Vector2[mesh.vertexCount];
                var solid = new List<int>();
                var glow = new List<int>();
                var rest = new List<(Material material, int[] triangles)>();
                for (int i = 0; i < source.Length; i++)
                {
                    int[] triangles = mesh.GetTriangles(i);
                    Material material = source[i];
                    string shader = material.shader.name;
                    bool plain = material.renderQueue < 2500 && material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") == null
                        && !material.IsKeywordEnabled("_EMISSION");
                    List<int> bucket = !plain ? null
                        : shader == "Universal Render Pipeline/Lit" ? solid
                        : shader == "Universal Render Pipeline/Unlit" ? glow : null;
                    if (bucket == null)
                    {
                        rest.Add((Stored(material), triangles));
                        continue;
                    }

                    Vector2 cell = Cell(material.color);
                    foreach (int t in triangles) uv[t] = cell;
                    bucket.AddRange(triangles);
                }

                var parts = new List<(Material material, int[] triangles)>();
                if (solid.Count > 0) parts.Add((lit, solid.ToArray()));
                if (glow.Count > 0) parts.Add((lamp, glow.ToArray()));
                parts.AddRange(rest);
                mesh.uv = uv;
                mesh.subMeshCount = parts.Count;
                for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i].triangles, i);
                materials = parts.Select(x => x.material).ToArray();
                return HarborAssets.Save(name, mesh);
            }

            // Geçici (assete yazılmamış) saydam malzemenin kalıcı kopyası.
            private Material Stored(Material material)
            {
                if (AssetDatabase.Contains(material)) return material;
                if (!sheer.TryGetValue(material, out Material saved))
                    sheer[material] = saved = HarborAssets.Clear("AqG" + material.name, material.color, 0.9f);
                return saved;
            }
        }

        // ---------------------------------------------------------------- Işık ve su kaplamaları

        private static Dictionary<string, Material> PanelMaterials()
        {
            string folder = HarborAssets.Root + "/Textures";
            Texture2D Paint(string name, int w, int h, bool repeat, Func<float, float, Color> pixel)
            {
                var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
                texture.SetPixels(pixels);
                HarborAssets.EnsureFolder(folder);
                string path = $"{folder}/aquarium_{name}.png";
                HarborAssets.WriteIfChanged(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                return HarborAssets.Load<Texture2D>(path);
            }

            Color Blend(float t, params Color[] stops)
            {
                float at = Mathf.Clamp01(t) * (stops.Length - 1);
                int i = Mathf.Min((int)at, stops.Length - 2);
                return Color.Lerp(stops[i], stops[i + 1], at - i);
            }

            var seeds = new System.Random(5);
            var points = new Vector2[36];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2((i % 6 + (float)seeds.NextDouble()) / 6f, (i / 6 + (float)seeds.NextDouble()) / 6f);
            Texture2D caustic = Paint("caustic", 256, 256, true, (u, v) =>
            {
                float wu = u + Mathf.Sin(v * Mathf.PI * 4f) * 0.018f, wv = v + Mathf.Sin(u * Mathf.PI * 6f) * 0.018f;
                float first = 9f, second = 9f;
                foreach (Vector2 p in points)
                {
                    float dx = Mathf.Abs(wu - p.x), dy = Mathf.Abs(wv - p.y);
                    dx = Mathf.Min(dx, Mathf.Abs(1f - dx));
                    dy = Mathf.Min(dy, Mathf.Abs(1f - dy));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < first)
                    {
                        second = first;
                        first = d;
                    }
                    else if (d < second) second = d;
                }

                float line = 1f - Mathf.Clamp01((second - first) / 0.045f);
                return new Color(1f, 1f, 1f, line * line);
            });
            Texture2D shine = Paint("shine", 128, 128, true, (u, v) =>
            {
                float t = Mathf.Repeat(u + v * 0.55f, 1f);
                float a = Mathf.Max(0f, 1f - Mathf.Abs(t - 0.22f) / 0.07f) * 0.9f + Mathf.Max(0f, 1f - Mathf.Abs(t - 0.36f) / 0.025f) * 0.7f;
                return new Color(1f, 1f, 1f, a);
            });
            Texture2D beam = Paint("beam", 32, 64, false, (u, v) => new Color(1f, 1f, 1f, Mathf.Sin(u * Mathf.PI) * v * v));
            Texture2D ocean = Paint("ocean", 8, 128, false, (u, v) => Blend(v, new Color(0.80f, 0.88f, 0.86f), new Color(0.63f, 0.79f, 0.85f), new Color(0.50f, 0.68f, 0.81f), new Color(0.40f, 0.58f, 0.76f)));
            Texture2D tank = Paint("tank", 8, 64, false, (u, v) => Blend(v, new Color(0.60f, 0.92f, 0.90f), new Color(0.24f, 0.74f, 0.90f), new Color(0.12f, 0.52f, 0.86f)));
            Texture2D night = Paint("night", 8, 64, false, (u, v) => Blend(v, new Color(0.10f, 0.30f, 0.58f), new Color(0.05f, 0.13f, 0.36f), new Color(0.03f, 0.06f, 0.20f)));
            Texture2D pale = Paint("pale", 8, 64, false, (u, v) => Blend(v, new Color(0.83f, 0.87f, 0.80f), new Color(0.72f, 0.80f, 0.78f), new Color(0.64f, 0.74f, 0.76f)));
            Texture2D jelly = Paint("jelly", 64, 64, false, (u, v) =>
                Color.Lerp(new Color(0.05f, 0.10f, 0.45f), new Color(0.25f, 0.62f, 1f), Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.45f)) * 1.7f)));
            Texture2D plain = Paint("plain", 4, 4, false, (u, v) => Color.white);

            var kinds = new Dictionary<string, Material>();
            void Opaque(string kind, Texture2D texture)
            {
                Material m = HarborAssets.Unlit("AqGPanel_" + kind, Color.white);
                m.SetTexture("_BaseMap", texture);
                SaveMaterial(m);
                kinds[kind] = m;
            }

            void Over(string kind, Texture2D texture, Color tint, int order)
            {
                Material m = HarborAssets.Plain("AqGPanel_" + kind, "Sprites/Default");
                m.mainTexture = texture;
                m.color = tint;
                m.renderQueue = 3000 + order;
                SaveMaterial(m);
                kinds[kind] = m;
            }

            Opaque("ocean", ocean);
            Opaque("oceanSide", ocean);
            Opaque("tank", tank);
            Opaque("night", night);
            Opaque("pale", pale);
            Opaque("jelly", jelly);
            Over("lagoon", plain, new Color(0.36f, 0.80f, 0.80f, 0.62f), -20);
            Over("lagoonFar", plain, new Color(0.16f, 0.66f, 0.80f, 0.45f), -21);
            Over("foam", plain, new Color(1f, 1f, 1f, 0.75f), -19);
            Over("caustic", caustic, new Color(1f, 1f, 0.92f, 0.24f), 1);
            Over("surface", caustic, new Color(0.85f, 0.98f, 1f, 0.09f), 40);
            Over("glint", caustic, new Color(0.45f, 0.75f, 1f, 0.10f), 40);
            Over("shine", shine, new Color(1f, 1f, 1f, 0.10f), 60);
            Over("ripple", caustic, new Color(0.9f, 1f, 1f, 0.11f), 1);
            Over("haze", plain, new Color(0.62f, 0.76f, 0.84f, 0.09f), 5);
            Over("ray", beam, new Color(0.90f, 1f, 1f, 0.14f), 2);
            return kinds;
        }

        // Aynı türdeki kaplamalar tek mesh olur.
        private static void Panels(string name, Transform parent, List<AquariumArt.Panel> panels, Dictionary<string, Material> kinds)
        {
            foreach (IGrouping<string, AquariumArt.Panel> group in panels.GroupBy(x => x.kind))
            {
                var points = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                foreach (AquariumArt.Panel panel in group)
                {
                    int s = points.Count;
                    points.AddRange(new[] { panel.a, panel.b, panel.c, panel.d });
                    uvs.AddRange(new[] { Vector2.zero, new Vector2(panel.tile.x, 0f), panel.tile, new Vector2(0f, panel.tile.y) });
                    foreach (int i in new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }) triangles.Add(s + i);
                }

                var mesh = new Mesh();
                if (points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(points);
                mesh.SetUVs(0, uvs);
                mesh.SetColors(Enumerable.Repeat(Color.white, points.Count).ToList());
                mesh.SetNormals(Enumerable.Repeat(Vector3.up, points.Count).ToList());
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                string asset = $"AqGPanel_{name}_{group.Key}";
                mesh = HarborAssets.Save(asset, mesh);
                GameObject go = Instance(group.Key, parent, mesh, new[] { kinds[group.Key] }, Vector3.zero, false);
                go.GetComponent<MeshRenderer>().receiveShadows = false;
            }
        }

        // ---------------------------------------------------------------- Kurulum

        private Aquarium BuildAquarium(HarborPlayer player, Transform playerPocket)
        {
            var temporary = new List<Object>();
            var palette = new AquariumPalette(p);
            palette.Grand(material =>
            {
                temporary.Add(material);
                return material;
            });
            var art = new AquariumArt(palette);
            art.Begin();
            art.Grand(false);
            grandArt = art;

            var baker = new PaintBaker();
            Dictionary<string, Material> kinds = PanelMaterials();

            Vector3 origin = HallAt(0f, 0f, 0f);
            Transform hall = Empty("Akvaryum", world, origin).transform;
            var aquarium = hall.gameObject.AddComponent<Aquarium>();

            // ---- Ada: kumsal, çimen, sığ su, palmiyeler ve kayalar (salon alınmadan da vardır).
            Transform island = Empty("UfukKumsali", world, origin).transform;
            var ends = new Dictionary<string, int[]>();
            var bounds = new Dictionary<string, Bounds>();
            var filters = new Dictionary<string, MeshFilter>();
            var roots = new Dictionary<string, Transform>();

            Transform Piece(string group, string name, Transform parent)
            {
                Transform node = Empty(name, parent).transform;
                Mesh mesh = baker.Bake(art.Group(group), "AqG_" + group, out Material[] materials);
                filters[group] = Instance("Govde", node, mesh, materials, Vector3.zero, true).GetComponent<MeshFilter>();
                bounds[group] = mesh.bounds;
                roots[group] = node;
                Panels(group, node, art.Panels.Where(x => x.group == group).ToList(), kinds);
                return node;
            }

            // Yapım evreleri: bölüm, çizim grubu, parçaların düştüğü yükseklik, süre, kameranın baktığı yer ve geri çekilmesi.
            var plan = new (int room, string group, float drop, float seconds, Vector3 look, float zoom)[]
            {
                (0, "shell0", 6f, 3.4f, new Vector3(0f, 2f, -3f), 2.3f),
                (0, "props0", 4f, 3.2f, new Vector3(0f, 2f, -10f), 1.8f),
                (1, "shell1", 6f, 2.4f, new Vector3(-21f, 3f, -4f), 1.7f),
                (1, "props1", 4f, 0.5f, new Vector3(-21f, 3f, -4f), 1.6f),
                (2, "shell2", 5f, 2.0f, new Vector3(-22f, 1f, -10f), 1.6f),
                (2, "props2", 4f, 2.0f, new Vector3(-22f, 1f, -10f), 1.5f),
                (3, "shell3", 5f, 2.0f, new Vector3(22f, 1f, -10f), 1.6f),
                (3, "props3", 4f, 2.0f, new Vector3(22f, 1f, -10f), 1.5f),
                (4, "shell4", 6f, 2.6f, new Vector3(21f, 3f, -4f), 1.8f),
                (4, "props4", 4f, 1.2f, new Vector3(21f, 3f, -4f), 1.6f),
                (5, "shell5", 6f, 4.2f, new Vector3(0f, 6f, 10f), 2.2f),
                (5, "props5", 4f, 1.4f, new Vector3(0f, 8f, 12f), 1.9f),
                (5, "s5", 4f, 2.4f, new Vector3(0f, 7f, 12f), 1.5f)
            };
            foreach (var step in plan) ends[step.group] = art.EndsOf(step.group);
            Piece("island", "Susler", island);
            BuildIsland(island, art, kinds);

            var shells = new Transform[Aquarium.Rooms];
            var propses = new Transform[Aquarium.Rooms];
            var ropes = new GameObject[Aquarium.Rooms - Aquarium.FirstRopedRoom];
            for (int room = 0; room < Aquarium.Rooms; room++)
            {
                shells[room] = Piece("shell" + room, "Evre_Salon" + room, hall);
                propses[room] = Piece("props" + room, "Evre_Donanim" + room, hall);
                if (room >= Aquarium.FirstRopedRoom) ropes[room - Aquarium.FirstRopedRoom] = Piece("rope" + room, "Ip" + room, hall).gameObject;
            }

            var tanks = new Transform[Aquarium.Spots];
            for (int s = 0; s < Aquarium.Spots; s++)
                tanks[s] = Piece("s" + s, s == Aquarium.OceanSpot ? "Evre_Okyanus" : "Tank" + s, hall);

            // ---- Canlılar: her tür kendi kökünde; kaydırılmadan yerinde durur.
            Transform[] fishRoots = BuildAquariumFish(hall, propses[0], tanks[Aquarium.OceanSpot], art, baker, roots);

            baker.Finish();
            foreach (Object o in temporary) Object.DestroyImmediate(o);

            // ---- Tabelalar (tankıyla birlikte görünür).
            foreach (var (text, u, v, plane, spot) in art.Tags)
                Sign(tanks[spot], text, origin + AquariumArt.OnRay(u, v, plane));

            // ---- Bilet parası: kapının önünde birikir; oyuncu yürüyerek toplar.
            Vector3 ticketAt = HallAt(-7.5f, AquariumPadY, -19.6f);
            GoldHeap tickets = BuildGoldHeap("BiletParasi", FishKind.Tickets, ticketAt, player, playerPocket);

            // ---- Satın alma noktaları: tank başına bir, sonra salon, dalış, denizaltı.
            float stairFoot = -1f;
            foreach (var slope in art.Slopes)
                if (Mathf.Abs(slope.from.x) < 0.01f && Mathf.Abs(slope.to.x) < 0.01f) stairFoot = slope.from.y;
            if (stairFoot < 0f) throw new InvalidOperationException("Orta merdiven bulunamadı.");
            aquariumViews = new[]
            {
                new Vector2(-24.6f, 2.3f), new Vector2(-23f, 10.0f), new Vector2(-19.5f, -6.2f), new Vector2(15.9f, -1.8f),
                new Vector2(22.4f, 9.6f), new Vector2(-3.6f, stairFoot - 1.4f), new Vector2(-24.6f, -1.6f), new Vector2(-15.8f, 5.2f),
                new Vector2(-19.5f, 1.8f), new Vector2(18.6f, -6.2f), new Vector2(24.6f, -1.2f), new Vector2(19.7f, 8.6f),
                new Vector2(26.4f, 9.8f)
            };
            var padPositions = new Vector3[Aquarium.Pads];
            for (int s = 0; s < Aquarium.Spots; s++)
                padPositions[s] = HallAt(aquariumViews[s].x, art.HeightAt(aquariumViews[s].x, aquariumViews[s].y) + 0.01f, aquariumViews[s].y);
            padPositions[Aquarium.HallPad] = HallAt(0f, AquariumPadY, -19.4f);
            padPositions[Aquarium.SubPad] = new Vector3(SubPierRing.x, AquariumPadY, 34.5f + HorizonShift);
            padPositions[Aquarium.LighthousePad] = LighthousePadAt;

            Transform targets = Empty("Hedefler", world).transform;
            var padTargets = new Transform[Aquarium.Pads];
            var sample = new MeshKit();
            sample.Box(p.WoodDark, new Vector3(0f, 0.04f, 0f), new Vector3(0.84f, 0.08f, 0.54f));
            sample.Box(palette["Water"], new Vector3(0f, 0.34f, 0f), new Vector3(0.74f, 0.5f, 0.44f));
            Fish(sample, p, new Vector3(0f, 0.34f, 0f), Quaternion.Euler(0f, 90f, 0f), 0.9f);
            Mesh sampleMesh = HarborAssets.Save("AquariumPadSample", sample.ToMesh("AquariumPadSample"));
            // Salon noktasında tank yerine küçük bir akvaryum binası döner.
            var hallSample = new MeshKit();
            hallSample.Box(palette["WoodDark"], new Vector3(0f, 0.03f, 0f), new Vector3(0.98f, 0.06f, 0.72f));
            hallSample.Box(palette["Cream"], new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.4f, 0.64f));
            hallSample.Box(palette["Blue"], new Vector3(0f, 0.27f, -0.33f), new Vector3(0.62f, 0.2f, 0.03f));
            hallSample.Box(palette["Teak"], new Vector3(-0.23f, 0.56f, 0f), new Vector3(0.56f, 0.05f, 0.78f), Quaternion.Euler(0f, 0f, 28f));
            hallSample.Box(palette["Teak"], new Vector3(0.23f, 0.56f, 0f), new Vector3(0.56f, 0.05f, 0.78f), Quaternion.Euler(0f, 0f, -28f));
            Mesh hallSampleMesh = HarborAssets.Save("AquariumPadHall", hallSample.ToMesh("AquariumPadHall"));
            Mesh subSampleMesh = SubSample(out Material[] subSampleMaterials);
            // Fener noktasında küçük bir deniz feneri döner.
            var lightSample = new MeshKit();
            lightSample.Cylinder(palette["WoodDark"], new Vector3(0f, 0f, 0f), 0.3f, 0.08f, 12);
            lightSample.Frustum(p.White, new Vector3(0f, 0.08f, 0f), 0.22f, 0.15f, 0.6f, 12, Quaternion.identity);
            lightSample.Frustum(p.Red, new Vector3(0f, 0.28f, 0f), 0.2f, 0.18f, 0.16f, 12, Quaternion.identity);
            lightSample.Cylinder(p.Glow, new Vector3(0f, 0.68f, 0f), 0.12f, 0.18f, 10);
            lightSample.Frustum(p.Coral, new Vector3(0f, 0.86f, 0f), 0.19f, 0.01f, 0.16f, 12, Quaternion.identity);
            Mesh lightSampleMesh = HarborAssets.Save("AquariumPadLight", lightSample.ToMesh("AquariumPadLight"));
            for (int i = 0; i < Aquarium.Pads; i++)
            {
                string name = i == Aquarium.HallPad ? "Salon" : i == Aquarium.SubPad ? "Denizalti"
                    : i == Aquarium.LighthousePad ? "Fener" : "Tank" + i;
                Transform pad = BuildAquariumPad(aquarium, player, i, "AkvaryumNokta_" + name, padPositions[i],
                    i == Aquarium.HallPad ? hallSampleMesh : i == Aquarium.SubPad ? subSampleMesh
                    : i == Aquarium.LighthousePad ? lightSampleMesh : sampleMesh,
                    i == Aquarium.HallPad ? hallSample.Materials : i == Aquarium.SubPad ? subSampleMaterials
                    : i == Aquarium.LighthousePad ? lightSample.Materials : sample.Materials);
                padTargets[i] = Marker(targets, "Hedef_" + name, padPositions[i] + Vector3.up * 4.2f);
                pad.SetParent(hall, true);
            }

            Transform ticketTarget = Marker(targets, "Hedef_Bilet", ticketAt + Vector3.up * 2.2f);
            TreasureDig dig = BuildTreasure(hall, targets, palette, player);

            Set(aquarium, "harbor", harbor);
            Set(aquarium, "journal", journal);
            Set(aquarium, "effects", effects);
            Set(aquarium, "sounds", sounds);
            Set(aquarium, "player", player);
            Set(aquarium, "cameraRig", cameraRig);
            // Gece ışıkları: her biri aydınlattığı şeyin altında.
            GrandLights(shells, tanks, art, bounds);
            aquarium.ConfigureStages(plan.Select(step => new Aquarium.Stage
            {
                room = step.room, node = roots[step.group], model = filters[step.group], ends = ends[step.group],
                drop = step.drop, seconds = step.seconds, look = step.look, zoom = step.zoom
            }).ToArray(), ropes);
            // Sıradaki tank ev sularından tür isteyince ok adadaki vapur halkasını gösterir.
            Set(aquarium, "homeTarget", Marker(targets, "Hedef_Eve", IslandBoardingRing + Vector3.up * 3.4f));
            Set(aquarium, "dig", dig);

            // ---- Çeşmelerin akan suyu ve şırıltısı: yapım bitince açılır.
            Transform fountain = Empty("Cesmeler", hall).transform;
            var drop = HarborAssets.Lit("AqGFountainDrop", new Color(0.86f, 0.96f, 1f), 0.35f, new Color(0.14f, 0.24f, 0.3f));
            var stream = HarborAssets.Clear("AqGFountainStream", new Color(0.66f, 0.89f, 1f, 0.52f), 0.9f);
            void Flow(string name, string asset, FountainWater.Jet[] jets, float volume, float tone)
            {
                Transform node = Empty(name, fountain).transform;
                var water = node.gameObject.AddComponent<FountainWater>();
                water.Configure(jets, sounds, HarborAssets.Load<AudioClip>("Assets/ThirdParty/Pixabay/small-fountain-loop.wav"), player.transform, volume, tone);
                var view = node.GetComponent<MeshRenderer>();
                view.sharedMaterials = new[] { drop, stream };
                view.shadowCastingMode = ShadowCastingMode.Off;
                view.receiveShadows = false;
                // Sahnede duran hali (oyunda her karede yeniden hesaplanır).
                water.Draw(0f, 1f);
                var still = node.GetComponent<MeshFilter>();
                Mesh flow = Object.Instantiate(still.sharedMesh);
                flow.hideFlags = HideFlags.None;
                Object.DestroyImmediate(still.sharedMesh);
                still.sharedMesh = HarborAssets.Save(asset, flow);
            }

            Flow("CesmeSuyu", "AqGFountainWater", art.Jets.ToArray(), 1f, 1f);
            // Yunuslu küçük çeşme daha kısık ve ince şırıldar.
            Flow("YunusSuyu", "AqGStatueWater", art.StatueJets.ToArray(), 0.55f, 1.18f);
            Set(aquarium, "fountain", fountain.gameObject);
            Set(aquarium, "walkArea", walkArea);
            Set(aquarium, "ticketPile", tickets.gameObject);

            // ---- Ziyaretçiler: restoran konuklarıyla aynı insanlar; yapı açılınca kumsaldan gelip bilet alır.
            var visitorBodies = new Transform[VisitorCount];
            var visitorAnimators = new Animator[VisitorCount];
            Transform visitorRoot = Empty("Ziyaretciler", world).transform;
            for (int i = 0; i < visitorBodies.Length; i++)
            {
                // Her görünüm bir kez kurulur (renk dokusu yazılır); sonrakiler onun kopyasıdır.
                if (i < Townsfolk.Guests.Length)
                {
                    var pivot = Empty("Ziyaretci" + i, visitorRoot, origin);
                    Character(pivot.transform, Townsfolk.Guests[i], out visitorAnimators[i], 0.95f);
                    visitorBodies[i] = pivot.transform;
                    continue;
                }

                GameObject copy = Object.Instantiate(visitorBodies[i % Townsfolk.Guests.Length].gameObject, visitorRoot);
                copy.name = "Ziyaretci" + i;
                visitorBodies[i] = copy.transform;
                visitorAnimators[i] = copy.GetComponentInChildren<Animator>(true);
            }

            var visitors = hall.gameObject.AddComponent<AquariumVisitors>();
            Set(visitors, "effects", effects);
            Set(visitors, "pile", tickets.transform.Find("Tepe"));
            Set(visitors, "bodies", visitorBodies);
            Set(visitors, "animators", visitorAnimators);
            Set(visitors, "walkArea", walkArea);
            Set(visitors, "baseY", DeckY);
            aquariumVisitors = visitors;
            Set(aquarium, "visitors", visitors);
            lighthouseBeacon = BuildBeacon();
            Set(aquarium, "beacon", lighthouseBeacon);
            Set(aquarium, "ticketTarget", ticketTarget);
            Set(aquarium, "padTargets", padTargets);
            Set(aquarium, "tanks", tanks);
            Set(aquarium, "fish", fishRoots);
            Set(aquarium, "hallCenter", HallAt(0f, AquariumArt.F, 8.6f));
            Set(aquarium, "hallHalf", new Vector2(29.8f, 26.4f));

            // Tankların önünde dururken bakılan yerler.
            aquariumLooks = new Vector3[Aquarium.Spots];
            for (int s = 0; s < Aquarium.Spots; s++) aquariumLooks[s] = origin + bounds["s" + s].center;
            return aquarium;
        }

        // Ada: görseldeki kıyı çizgisi, çevresinde sığ su ve köpük; iki yanda ve önde çimen.
        private void BuildIsland(Transform island, AquariumArt art, Dictionary<string, Material> kinds)
        {
            var land = new MeshKit();
            Vector3[] coast = AquariumArt.CoastLine().Select(c => new Vector3(c.x, 0f, c.z)).ToArray();
            var heart = new Vector3(0f, 0f, 6f);
            const float sand = AquariumArt.F - 0.02f, sea = 0f, shore = 0.07f;
            Vector3 Ring(int i, float k, float y) => new Vector3(heart.x + (coast[i].x - heart.x) * k, y, heart.z + (coast[i].z - heart.z) * k);
            var water = new List<AquariumArt.Panel>();
            for (int i = 0; i < coast.Length; i++)
            {
                int j = (i + 1) % coast.Length;
                land.Sheet(p.Sand, heart + Vector3.up * sand, Ring(j, 1f, sand), Ring(i, 1f, sand));
                land.Sheet(p.Sand, Ring(i, 1f, sand), Ring(j, 1f, sand), Ring(j, 1.035f, sea - 0.6f));
                land.Sheet(p.Sand, Ring(i, 1f, sand), Ring(j, 1.035f, sea - 0.6f), Ring(i, 1.035f, sea - 0.6f));
                foreach (var (kind, from, to, lift) in new[] { ("lagoonFar", 1.08f, 1.17f, 0f), ("lagoon", 1.0f, 1.08f, 0.005f), ("foam", 1.026f, 1.034f, 0.015f), ("foam", 1.074f, 1.079f, 0.015f) })
                    water.Add(new AquariumArt.Panel
                    {
                        kind = kind, tile = Vector2.one,
                        a = Ring(i, from, shore + lift), b = Ring(j, from, shore + lift), c = Ring(j, to, shore + lift), d = Ring(i, to, shore + lift)
                    });
            }

            foreach (Vector3[] lawn in art.Lawns)
            {
                Vector3 middle = Vector3.zero;
                foreach (Vector3 c in lawn) middle += c / lawn.Length;
                Vector3 Up(Vector3 c) => new Vector3(c.x, AquariumArt.F + 0.012f, c.z);
                for (int i = 0; i < lawn.Length; i++) land.Sheet(p.Grass, Up(middle), Up(lawn[(i + 1) % lawn.Length]), Up(lawn[i]));
            }

            Part("Zemin", island, land, default, true, "AqGIsland");
            Panels("kiyi", island, water, kinds);
        }

        private void Sign(Transform parent, string text, Vector3 position)
        {
            RectTransform panel = ui.WorldPanel("Tabela", parent, position, new Vector2(100f, 66f), 1.15f, camera);
            Image back = ui.Image("Zemin", panel, new Vector2(0.5f, 0.5f), Vector2.zero, panel.sizeDelta, ui.Panel, HarborUi.Ink);
            var label = ui.Text("Ad", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 60f), text, 40f, Color.white);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.ForceMeshUpdate();
            var size = new Vector2(label.preferredWidth + 36f, 66f);
            panel.sizeDelta = size;
            back.rectTransform.sizeDelta = size;
            // Tabela kanatların yan duvarına girmez.
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            const float edge = 28.6f;
            float over = Mathf.Max(0f, corners[2].x - HallOrigin.x - edge) - Mathf.Max(0f, HallOrigin.x - edge - corners[0].x);
            panel.position += Vector3.left * over;
        }

        // ---------------------------------------------------------------- Canlılar

        private Transform[] BuildAquariumFish(Transform hall, Transform props, Transform ocean, AquariumArt art, PaintBaker baker,
            Dictionary<string, Transform> groupRoots)
        {
            var deep = new DeepModels();
            var paints = new AquariumPalette(p);
            var models = new AquariumArt(paints);
            var cache = new Dictionary<SpeciesId, (Mesh mesh, Material[] materials, float scale)>();

            (Mesh mesh, Material[] materials, float scale) Model(SpeciesId id)
            {
                if (cache.TryGetValue(id, out var ready)) return ready;
                if (AquariumArt.GuestLengths.TryGetValue(id, out float length))
                {
                    ready = deep.Get(id, length, paints["Glass"]);
                    // Yengeç ve ahtapot enine de geniştir.
                    Vector3 size = ready.mesh.bounds.size;
                    if (id == SpeciesId.SpiderCrab || id == SpeciesId.DumboOctopus) ready.scale = length / Mathf.Max(size.x, size.z);
                }
                else if (id == SpeciesId.Tuna || id == SpeciesId.Shark || id == SpeciesId.Ray)
                {
                    AquariumArt.BigMesh big = id == SpeciesId.Tuna ? AquariumArt.LoadBig("Fish1", 1.6f, "AqGBig_Tuna")
                        : id == SpeciesId.Shark ? AquariumArt.LoadBig("Shark", 4.4f, "AqGBig_Shark")
                        : AquariumArt.LoadBig("Manta ray", 3.8f, "AqGBig_Ray");
                    ready = (HarborAssets.Save("AqGBig_" + id, big.mesh), big.materials, 1f);
                }
                else
                {
                    models.Begin();
                    if (!models.Species((int)id, out _, out _, out _))
                        throw new InvalidOperationException("Akvaryumda modeli olmayan tür: " + id);
                    ready = (HarborAssets.Save("AqGFish_" + id, models.Kit.ToMesh("AqGFish_" + id)), models.Kit.Materials, 1f);
                }

                cache[id] = ready;
                return ready;
            }

            // Canlı: kök kendi yerinde döner ve yüzer, model ortasından bu köke bağlanır.
            Transform One(Transform parent, string name, SpeciesId id, Vector3 at, float yaw, float pitch, float scale)
            {
                var (mesh, materials, size) = Model(id);
                Transform node = Empty(name, parent, at).transform;
                node.localRotation = Quaternion.Euler(pitch, yaw, 0f);
                GameObject body = Instance("Govde", node, mesh, materials, -mesh.bounds.center * (size * scale), false);
                body.transform.localScale = Vector3.one * (size * scale);
                return node;
            }

            var roots = new Transform[FishSpecies.Count];
            var counts = new int[FishSpecies.Count];
            for (int slot = 0; slot < FishSpecies.Count; slot++) roots[slot] = Empty("Tur_" + (SpeciesId)slot, hall).transform;

            int seed = 0;
            foreach (AquariumArt.Guest guest in art.Guests)
            {
                int slot = (int)guest.id;
                // Dev tanktaki ama yeri başka tank olan canlı (vatoz) o tankla değil dev tankla görünür.
                Transform home = guest.group == "s" + Aquarium.OceanSpot && Aquarium.SpotOf(slot) != Aquarium.OceanSpot ? ocean : roots[slot];
                Transform node = home == ocean ? One(home, "Konuk_" + guest.id, guest.id, guest.at, guest.yaw, guest.pitch, guest.scale)
                    : One(home, "Canli" + counts[slot]++, guest.id, guest.at, guest.yaw, guest.pitch, guest.scale);
                Mesh mesh = Model(guest.id).mesh;
                Swimming(node, guest, mesh.bounds.size * (Model(guest.id).scale * guest.scale), art, seed++);
            }

            // Elle çizilen kaplumbağalar: havuzda elips çizerek dolaşır, yüzgeçleri çırpar.
            foreach (AquariumArt.Guest one in art.Customs)
            {
                int slot = (int)one.id;
                Transform node = Empty("Canli" + counts[slot]++, roots[slot], one.at).transform;
                node.localRotation = Quaternion.Euler(one.pitch, one.yaw, 0f);
                Mesh mesh = baker.Bake(art.Group(one.group), "AqG_" + one.group, out Material[] materials);
                Instance("Govde", node, mesh, materials, Vector3.zero, false);
                foreach (AquariumArt.Limb limb in art.Limbs)
                {
                    if (limb.owner != one.group) continue;
                    Mesh limbMesh = baker.Bake(art.Group(limb.group), "AqG_" + limb.group, out Material[] limbMaterials);
                    Transform joint = Empty("Yuzgec", node, limb.pivot).transform;
                    Instance("Govde", joint, limbMesh, limbMaterials, Vector3.zero, false);
                    var flipper = joint.gameObject.AddComponent<Flipper>();
                    Set(flipper, "flap", limb.flap);
                    Set(flipper, "sweep", limb.sweep);
                    Set(flipper, "rate", limb.rate);
                    Set(flipper, "side", limb.side);
                }

                var swim = node.gameObject.AddComponent<AquariumFish>();
                Set(swim, "range", new Vector3(0f, 0.025f, 0f));
                Set(swim, "bobSpeed", 0.8f);
                Set(swim, "orbitSpeed", one.orbitSpeed);
                Set(swim, "orbitCentre", one.orbitCentre);
                Set(swim, "orbitRadii", one.orbitRadii);
            }

            // Süs sürüleri: tanklarında gidip gelir ya da havuzlarında tur atar; sıçrayanlar sudan fırlar.
            foreach (AquariumArt.Roamer shoal in art.Roamers)
            {
                Transform parent = groupRoots.TryGetValue(shoal.parent, out Transform found) ? found : hall;
                Transform node = Empty("Suru", parent, shoal.at).transform;
                node.localRotation = Quaternion.Euler(0f, shoal.axis, 0f);
                Mesh mesh = baker.Bake(art.Group(shoal.group), "AqG_" + shoal.group, out Material[] materials);
                Instance("Govde", node, mesh, materials, Vector3.zero, false);
                var swim = node.gameObject.AddComponent<AquariumFish>();
                Set(swim, "range", shoal.range);
                Set(swim, "speed", shoal.speed);
                Set(swim, "axis", shoal.axis);
                Set(swim, "posed", true);
                Set(swim, "pose", new Vector2(0f, shoal.axis));
                if (shoal.orbitSpeed == 0f) continue;
                Set(swim, "orbitSpeed", shoal.orbitSpeed);
                Set(swim, "orbitCentre", shoal.orbitCentre);
                Set(swim, "orbitRadii", shoal.orbitRadii);
                Set(swim, "hop", shoal.hop);
            }

            foreach (AquariumArt.Guest statue in art.Statues)
                One(props, "Heykel", statue.id, statue.at, statue.yaw, statue.pitch, statue.scale);

            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (counts[slot] == 0) throw new InvalidOperationException("Akvaryumda yeri olmayan tür: " + (SpeciesId)slot);
            return roots;
        }

        // Ok doğrultusunda dikdörtgenin içinde kalan en uzun mesafe.
        private static float RoomAlong(Rect rect, Vector2 at, Vector2 direction)
        {
            float best = float.MaxValue;
            if (direction.x > 0.001f) best = Mathf.Min(best, (rect.xMax - at.x) / direction.x);
            else if (direction.x < -0.001f) best = Mathf.Min(best, (rect.xMin - at.x) / direction.x);
            if (direction.y > 0.001f) best = Mathf.Min(best, (rect.yMax - at.y) / direction.y);
            else if (direction.y < -0.001f) best = Mathf.Min(best, (rect.yMin - at.y) / direction.y);
            return best;
        }

        // Canlının hareketi: hiçbiri yerinde durmaz. Yüzenler başlarının baktığı doğrultuda tanklarının içinde gidip gelir
        // (yer varsa), yengeç yan yürür, ıstakoz ve dip canlıları ağır dolaşır, denizyıldızı döner, denizanası kabarıp büzülür.
        private static void Swimming(Transform node, AquariumArt.Guest guest, Vector3 size, AquariumArt art, int seed)
        {
            SpeciesId id = guest.id;
            bool scuttle = id == SpeciesId.Crab || id == SpeciesId.BlueCrab;
            bool crawl = scuttle || id == SpeciesId.Lobster || id == SpeciesId.SpiderCrab || id == SpeciesId.GiantIsopod || id == SpeciesId.TripodFish;
            bool star = id == SpeciesId.Starfish;
            bool jelly = id == SpeciesId.GlowJelly || id == SpeciesId.MoonJelly;
            bool seahorse = id == SpeciesId.Seahorse;
            bool octopus = id == SpeciesId.Octopus || id == SpeciesId.DumboOctopus;
            float axis = scuttle ? guest.yaw + 90f : guest.yaw;
            var direction = new Vector2(Mathf.Sin(axis * Mathf.Deg2Rad), Mathf.Cos(axis * Mathf.Deg2Rad));
            float turn = (axis - guest.yaw) * Mathf.Deg2Rad;
            float half = Mathf.Abs(Mathf.Cos(turn)) * size.z * 0.5f + Mathf.Abs(Mathf.Sin(turn)) * size.x * 0.5f;
            var here = new Vector2(guest.at.x, guest.at.z);

            float room = 0f;
            bool ocean = Mathf.Abs(guest.at.x) < 14.4f && guest.at.z > 19f;
            if (ocean)
            {
                // Okyanus tankı: sürüler ve büyük balıklar için geniş yol, ama kimse camdan taşmaz.
                var tank = new Rect(-14.2f, 19.3f, 28.4f, 14.5f);
                room = Mathf.Min(5.5f, Mathf.Min(RoomAlong(tank, here, direction), RoomAlong(tank, here, -direction)) - half - 0.15f);
            }
            else
            {
                bool inTank = false;
                foreach (var (_, rect, level, _) in art.Footprints)
                {
                    if (!rect.Contains(here) || guest.at.y < level || guest.at.y > level + 5f) continue;
                    room = Mathf.Min(RoomAlong(rect, here, direction), RoomAlong(rect, here, -direction)) - half - 0.15f;
                    inTank = true;
                    break;
                }

                // Havuzdaki kayalıkta yürüyenler: kendi kayalarının üstünde küçük bir yol.
                if (!inTank && crawl) room = 0.35f;
            }

            float speed = 0f;
            if (room >= 0.2f && !star && !seahorse)
            {
                if (jelly) speed = 0.07f;
                else if (crawl) speed = scuttle ? 0.22f : 0.1f + seed % 3 * 0.025f;
                else if (octopus) speed = 0.13f + seed % 3 * 0.02f;
                else speed = ocean ? 0.45f + seed % 4 * 0.12f : 0.25f + seed % 3 * 0.07f;
            }

            // Meydandaki havuzun balıkları havuzun içinde tur atar.
            var pool = new Vector3(0f, guest.at.y, AquariumArt.PlazaPoolZ);
            bool fountain = guest.at.y < AquariumArt.FL + 1f && Vector3.Distance(guest.at, pool) < AquariumArt.PlazaPoolRadius;
            bool floor = crawl;
            var swim = node.gameObject.AddComponent<AquariumFish>();
            float lift = jelly ? 0.22f : floor ? 0f : seahorse ? 0.2f : octopus ? 0.1f : ocean ? 0.25f : 0.07f;
            Set(swim, "range", new Vector3(speed > 0f ? room : 0f, lift, speed > 0f ? 0.06f : 0f));
            Set(swim, "speed", speed);
            Set(swim, "axis", axis);
            Set(swim, "bobSpeed", jelly ? 1.6f : 1.1f);
            Set(swim, "posed", true);
            Set(swim, "pose", new Vector2(guest.pitch, guest.yaw));
            Set(swim, "scuttle", scuttle);
            Set(swim, "crawl", crawl);
            Set(swim, "pulse", jelly ? 0.1f : octopus ? 0.05f : 0f);
            if (star) Set(swim, "spin", seed % 2 == 0 ? 7f : -7f);
            if (star) Set(swim, "drift", new Vector3(0.04f, 0f, 0.04f));
            else if (seahorse) Set(swim, "drift", new Vector3(0.14f, 0.05f, 0.1f));
            else if (jelly && speed == 0f) Set(swim, "drift", new Vector3(0.28f, 0.05f, 0.22f));
            else if (speed == 0f) Set(swim, "drift", new Vector3(0.16f, 0.05f, 0.12f));
            if (!fountain) return;
            Set(swim, "range", new Vector3(0f, 0.04f, 0f));
            Set(swim, "orbitSpeed", 15f);
            Set(swim, "orbitCentre", pool);
        }

        // ---------------------------------------------------------------- Gömülü hazine

        // Kırmızı X ve yanında bir kürek. Küreği alıp X'in üstünde E'ye basarak kazılır.
        private TreasureDig BuildTreasure(Transform hall, Transform targets, AquariumPalette palette, HarborPlayer player)
        {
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
            return dig;
        }

        // ---------------------------------------------------------------- Satın alma noktası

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

            RectTransform label = ui.WorldPanel("Etiket", visual, position + new Vector3(0f, 2.65f, 0.1f),
                new Vector2(330f, 196f), 0.82f, camera);
            ui.Image("Zemin", label, new Vector2(0.5f, 0.5f), Vector2.zero, label.sizeDelta, ui.Panel, HarborUi.Ink);
            var title = ui.Text("Ad", label, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(310f, 82f), "Aquarium", 34f,
                Color.white);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.lineSpacing = -12f;
            HarborUi.Fit(title, 22f);
            var hint = ui.Text("Etki", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(310f, 40f), "Aquarium", 34f,
                HarborHud.FishColor);
            HarborUi.Fit(hint, 18f);
            var price = ui.Text("Fiyat", label, new Vector2(0.5f, 0.5f), new Vector2(0f, -51f), new Vector2(310f, 44f), "0 Gold", 36f,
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

        // ---------------------------------------------------------------- Yürüme ve yollar

        /// <summary>Yürüme kuralları: korkuluklar, duvarlar, tanklar ve eşyalar girilemez; döşeme ve merdivenler yükselir.</summary>
        private void BuildAquariumWalking()
        {
            AquariumArt art = grandArt;
            Vector2 o = HallOrigin;
            // Palmiye ve kayalar salon alınmadan da oradadır.
            foreach (var (at, radius) in art.ShoreCircles) Block(o.x + at.x, o.y + at.y, radius);

            var walls = art.Walls.Select(w => new WalkArea.Wall(o + w.a, o + w.b, w.half, w.room)).ToList();
            foreach (var (_, rect, _, room) in art.Footprints)
            {
                Vector2 a = o + new Vector2(rect.xMin - 0.15f, rect.yMin - 0.15f), b = o + new Vector2(rect.xMax + 0.15f, rect.yMin - 0.15f);
                Vector2 c = o + new Vector2(rect.xMax + 0.15f, rect.yMax + 0.15f), d = o + new Vector2(rect.xMin - 0.15f, rect.yMax + 0.15f);
                walls.Add(new WalkArea.Wall(a, b, 0.08f, room));
                walls.Add(new WalkArea.Wall(b, c, 0.08f, room));
                walls.Add(new WalkArea.Wall(c, d, 0.08f, room));
                walls.Add(new WalkArea.Wall(d, a, 0.08f, room));
            }

            walkArea.ConfigureHall(walls.ToArray(),
                art.Circles.Select(c => new WalkArea.Blocker(o.x + c.at.x, o.y + c.at.y, c.radius, c.room)).ToArray(),
                art.Slopes.Select(s => new WalkArea.Slope(o + s.from, o + s.to, s.half, s.low - AquariumArt.F, s.high - AquariumArt.F, s.hump, s.room)).ToArray(),
                art.Closed.Select(w => new WalkArea.Wall(o + w.a, o + w.b, 0.12f, w.room)).ToArray());
        }

        /// <summary>Ziyaretçi yolları: düz yürünebilen nokta çiftleri, yürüme alanı kurulduktan sonra ölçülür.</summary>
        private void BuildAquariumPaths()
        {
            const float radius = 0.3f;
            Vector2 o = HallOrigin;
            float foot = aquariumViews[Aquarium.OceanSpot].y + 0.8f;
            var nodes = new List<Vector2>
            {
                new Vector2(-9f, -21f), new Vector2(-5f, -19.6f), new Vector2(0f, -19.4f), new Vector2(0f, -15.5f), new Vector2(0f, -11f),
                new Vector2(0f, 8.2f), new Vector2(0f, foot), new Vector2(0f, 17.8f), new Vector2(-4.4f, 17.8f), new Vector2(4.4f, 17.8f)
            };
            foreach (float sx in new[] { -1f, 1f })
                nodes.AddRange(new[]
                {
                    new Vector2(sx * 9.5f, -13f), new Vector2(sx * 9.5f, -6f), new Vector2(sx * 10f, 2.4f), new Vector2(sx * 8f, 8.2f),
                    new Vector2(sx * 10f, 12f), new Vector2(sx * 10.6f, -9.7f), new Vector2(sx * 14.8f, -9.7f), new Vector2(sx * 18.8f, -9.7f),
                    new Vector2(sx * 10.6f, 2.4f), new Vector2(sx * 15.6f, 2.4f), new Vector2(sx * 15.8f, 9f), new Vector2(sx * 10f, 17.05f),
                    new Vector2(sx * 15.4f, 16.4f), new Vector2(sx * 18f, 17.5f), new Vector2(sx * 3f, -6.5f), new Vector2(sx * 9f, -1f),
                    new Vector2(sx * 23.6f, 2.2f), new Vector2(sx * 23.6f, -1.4f), new Vector2(sx * 18.8f, -6.4f), new Vector2(sx * 16.6f, -7.8f),
                    new Vector2(sx * 16f, 0.6f), new Vector2(sx * 23.6f, 9.6f), new Vector2(sx * 18.5f, -9.7f), new Vector2(sx * 18.65f, -7.8f),
                    new Vector2(sx * 17.5f, -6.5f)
                });
            int hubs = nodes.Count;
            nodes.AddRange(aquariumViews);

            walkArea.HallRooms = Aquarium.Rooms;
            var links = new List<int>();
            var reached = new bool[nodes.Count];
            try
            {
                float Height(Vector2 at) => walkArea.Rise(new Vector3(at.x, 0f, at.y));
                bool Straight(Vector2 a, Vector2 b)
                {
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.15f));
                    float height = Height(a);
                    for (int i = 0; i <= steps; i++)
                    {
                        Vector2 at = Vector2.Lerp(a, b, i / (float)steps);
                        if (!walkArea.Clear(at, radius)) return false;
                        float next = Height(at);
                        if (Mathf.Abs(next - height) > 0.22f) return false;
                        height = next;
                    }

                    return true;
                }

                for (int i = 0; i < nodes.Count; i++)
                for (int j = i + 1; j < nodes.Count; j++)
                    if (Vector2.Distance(nodes[i], nodes[j]) <= 13f && Straight(o + nodes[i], o + nodes[j]))
                    {
                        links.Add(i);
                        links.Add(j);
                    }

                var queue = new Queue<int>();
                reached[0] = true;
                queue.Enqueue(0);
                while (queue.Count > 0)
                {
                    int at = queue.Dequeue();
                    for (int i = 0; i + 1 < links.Count; i += 2)
                    {
                        int other = links[i] == at ? links[i + 1] : links[i + 1] == at ? links[i] : -1;
                        if (other < 0 || reached[other]) continue;
                        reached[other] = true;
                        queue.Enqueue(other);
                    }
                }
            }
            finally
            {
                walkArea.HallRooms = 0;
            }

            var views = new int[Aquarium.Spots];
            for (int s = 0; s < Aquarium.Spots; s++)
            {
                views[s] = reached[hubs + s] ? hubs + s : -1;
                if (views[s] < 0) Debug.LogWarning($"Akvaryum: {s}. tankın önüne ziyaretçi yolu yok.");
            }

            Set(aquariumVisitors, "nodes", nodes.Select(n => new Vector3(o.x + n.x, 0f, o.y + n.y)).ToArray());
            Set(aquariumVisitors, "links", links.ToArray());
            Set(aquariumVisitors, "spawnNode", 0);
            Set(aquariumVisitors, "payNode", 1);
            Set(aquariumVisitors, "viewNodes", views);
            Set(aquariumVisitors, "viewLooks", aquariumLooks);
        }
    }
}
