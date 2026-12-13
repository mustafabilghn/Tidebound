using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// KayKit Rogue karakterini oyuncunun balıkçısına çevirir: sarı yağmurluk, denizci şapkası, kır sakal.
    /// Özgün FBX değişmez; yeni mesh'ler ve renk paleti Tidebound klasörüne üretilir. İskelet aynı kaldığı için
    /// animasyonlar ve olta pozu olduğu gibi çalışır. Ölçüler karakterin bağlanma pozundaki yerel uzayındadır.
    /// </summary>
    internal sealed class FishermanLook
    {
        private enum Slot { Skin, Coat, Trim, Pants, Boots, Gloves, Hat, Hair, Eye, Button, Scarf }

        private const string SourceTexture = "Assets/ThirdParty/KayKit/Adventurers/Textures/rogue_texture.png";
        private const string PalettePath = HarborAssets.Root + "/Textures/fisher_palette.png";
        private const int Columns = 16;

        // Slot sırasıyla; ten rengi özgün dokudan alınır.
        private static readonly Color[] Colors =
        {
            Color.clear,
            new Color(0.96f, 0.70f, 0.12f), // yağmurluk
            new Color(0.83f, 0.51f, 0.08f), // yağmurluk kenarı
            new Color(0.17f, 0.23f, 0.36f), // pantolon
            new Color(0.13f, 0.31f, 0.30f), // çizme
            new Color(0.36f, 0.22f, 0.14f), // eldiven
            new Color(0.99f, 0.76f, 0.14f), // şapka
            new Color(0.84f, 0.83f, 0.80f), // saç ve sakal
            new Color(0.09f, 0.09f, 0.11f), // göz
            new Color(0.15f, 0.19f, 0.30f), // düğme
            new Color(0.80f, 0.20f, 0.15f)  // fular
        };

        private static readonly Vector3 HeadCenter = new Vector3(0f, 1.62f, 0f);

        internal sealed class Shape
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
        }

        // Işın testleri için özgün yüzeyler (üçgen köşeleri art arda).
        private readonly List<Vector3> face = new List<Vector3>();
        private readonly List<Vector3> head = new List<Vector3>();
        private readonly List<Vector3> torso = new List<Vector3>();
        private readonly List<(Shape shape, Slot slot)> headParts = new List<(Shape, Slot)>();
        private readonly List<(Shape shape, Slot slot)> bodyParts = new List<(Shape, Slot)>();

        /// <summary>Yeni oluşturulmuş (henüz poz verilmemiş) karakter örneğine uygulanır.</summary>
        public static void Apply(GameObject character) => new FishermanLook().Build(character.transform);

        /// <summary>Hızlı Çizmeler giyilince kullanılan malzeme: aynı palet, yalnızca çizmeler kırmızı.</summary>
        public static Material FastBootsMaterial() => PaletteMaterial(
            HarborAssets.Root + "/Textures/fisher_palette_boots.png", "FisherFastBoots", new Color(0.88f, 0.17f, 0.12f));

        private void Build(Transform character)
        {
            Material material = PaletteMaterial(PalettePath, "Fisher", Colors[(int)Slot.Boots]);
            var kept = new List<(SkinnedMeshRenderer renderer, List<(int index, Slot slot)> corners)>();
            foreach (SkinnedMeshRenderer renderer in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.name == "Rogue_Cape")
                {
                    renderer.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.gameObject);
                    continue;
                }

                kept.Add((renderer, Classify(character, renderer)));
            }

            MakeFace();
            MakeBeard();
            MakeHair();
            MakeHat();
            MakeCoat();

            foreach (var (renderer, corners) in kept)
            {
                List<(Shape, Slot)> parts = renderer.name == "Rogue_Head" ? headParts
                    : renderer.name == "Rogue_Body" ? bodyParts : null;
                Rebuild(character, renderer, corners, parts, renderer.name == "Rogue_Head");
                renderer.sharedMaterials = new[] { material };
                Bounds bounds = renderer.localBounds;
                bounds.Expand(0.4f); // şapka özgün sınırların dışına taşar
                renderer.localBounds = bounds;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        // ---------------------------------------------------------------- Özgün parçalar

        /// <summary>
        /// Mesh'i dokudaki renk hücresi ve bağlı adalara ayırır; her adayı yeni bir renge taşır ya da atar
        /// (uzun saç, küpe, göğüsteki süs).
        /// </summary>
        private List<(int, Slot)> Classify(Transform character, SkinnedMeshRenderer renderer)
        {
            Mesh mesh = renderer.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            Matrix4x4 map = character.worldToLocalMatrix * renderer.transform.localToWorldMatrix;

            int count = triangles.Length / 3;
            var cell = new int[count];
            var parent = new int[count];
            var first = new Dictionary<(int, Vector3Int), int>();

            int Find(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }

            for (int t = 0; t < count; t++)
            {
                parent[t] = t;
                Vector2 middle = (uv[triangles[t * 3]] + uv[triangles[t * 3 + 1]] + uv[triangles[t * 3 + 2]]) / 3f;
                cell[t] = Mathf.Clamp((int)((1f - middle.y) * 4f), 0, 3) * 8 + Mathf.Clamp((int)(middle.x * 8f), 0, 7);
                for (int k = 0; k < 3; k++)
                {
                    var key = (cell[t], Vector3Int.RoundToInt(vertices[triangles[t * 3 + k]] * 1000f));
                    if (first.TryGetValue(key, out int other)) parent[Find(t)] = Find(other);
                    else first[key] = t;
                }
            }

            var islands = new Dictionary<int, (Bounds bounds, int size)>();
            for (int t = 0; t < count; t++)
            {
                int island = Find(t);
                Vector3 start = map.MultiplyPoint3x4(vertices[triangles[t * 3]]);
                if (!islands.TryGetValue(island, out var data)) data = (new Bounds(start, Vector3.zero), 0);
                for (int k = 0; k < 3; k++) data.bounds.Encapsulate(map.MultiplyPoint3x4(vertices[triangles[t * 3 + k]]));
                data.size++;
                islands[island] = data;
            }

            var corners = new List<(int, Slot)>();
            for (int t = 0; t < count; t++)
            {
                var (bounds, size) = islands[Find(t)];
                int c = cell[t];
                Vector3 a = map.MultiplyPoint3x4(vertices[triangles[t * 3]]);
                Vector3 b = map.MultiplyPoint3x4(vertices[triangles[t * 3 + 1]]);
                Vector3 d = map.MultiplyPoint3x4(vertices[triangles[t * 3 + 2]]);
                Slot? slot = null;

                if (renderer.name.StartsWith("Rogue_Arm"))
                    slot = c == 0 ? Slot.Skin : c == 23 || c == 3 ? Slot.Gloves : c == 9 ? Slot.Trim : Slot.Coat;
                else if (renderer.name.StartsWith("Rogue_Leg"))
                    slot = c == 19 ? Slot.Boots : Slot.Pants;
                else if (renderer.name == "Rogue_Head")
                {
                    if (c == 0)
                    {
                        head.AddRange(new[] { a, b, d });
                        if (Mathf.Abs(bounds.center.x) < 0.35f) face.AddRange(new[] { a, b, d }); // kulaklar hariç
                        Vector3 middle = (a + b + d) / 3f;
                        bool napeEdge = middle.z < -0.26f && middle.y < 1.42f && Mathf.Abs(middle.x) < 0.32f;
                        if (!napeEdge) slot = Slot.Skin; // ense kenarı saçın altından sarkıyordu
                    }
                }
                else
                {
                    bool belt = c == 5 && size > 100; // aynı hücredeki küçük adalar göğüsteki çarpı süsü
                    if (c == 8) slot = Slot.Coat;
                    else if (c == 9) slot = Slot.Scarf;
                    else if (c == 15) slot = Slot.Pants;
                    else if (belt || c == 6 || c == 3) slot = Slot.Trim; // kemer, cepler, toka
                    if (c == 8 || c == 9 || belt) torso.AddRange(new[] { a, b, d });
                }

                if (slot.HasValue)
                    for (int k = 0; k < 3; k++) corners.Add((triangles[t * 3 + k], slot.Value));
            }

            return corners;
        }

        private static void Rebuild(Transform character, SkinnedMeshRenderer renderer, List<(int index, Slot slot)> corners,
            List<(Shape shape, Slot slot)> parts, bool rigidToHead)
        {
            Mesh source = renderer.sharedMesh;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            BoneWeight[] weights = source.boneWeights;
            Matrix4x4 map = character.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            Matrix4x4 back = map.inverse;

            var newVertices = new List<Vector3>();
            var newNormals = new List<Vector3>();
            var newUv = new List<Vector2>();
            var newWeights = new List<BoneWeight>();
            var newTriangles = new List<int>();
            var lookup = new Dictionary<(int, Slot), int>();

            foreach (var (index, slot) in corners)
            {
                if (!lookup.TryGetValue((index, slot), out int at))
                {
                    at = newVertices.Count;
                    lookup[(index, slot)] = at;
                    // Özgün hücredeki dikey konum korunur; böylece gölgeli geçiş aynı kalır.
                    float cellBottom = 1f - (Mathf.Clamp((int)((1f - uv[index].y) * 4f), 0, 3) + 1) / 4f;
                    newVertices.Add(vertices[index]);
                    newNormals.Add(normals[index]);
                    newUv.Add(PaletteUv(slot, (uv[index].y - cellBottom) * 4f));
                    newWeights.Add(weights[index]);
                }

                newTriangles.Add(at);
            }

            if (parts != null)
            {
                int headBone = System.Array.FindIndex(renderer.bones, bone => bone.name == "head");
                if (rigidToHead && headBone < 0) throw new System.InvalidOperationException("Baş kemiği bulunamadı.");
                Vector3[] posed = vertices.Select(v => map.MultiplyPoint3x4(v)).ToArray();

                foreach (var (shape, slot) in parts)
                {
                    var temporary = new Mesh();
                    temporary.SetVertices(shape.Vertices);
                    temporary.SetTriangles(shape.Triangles, 0);
                    temporary.RecalculateNormals();
                    temporary.RecalculateBounds();
                    Vector3[] shapeNormals = temporary.normals;
                    Bounds bounds = temporary.bounds;
                    Object.DestroyImmediate(temporary);

                    int start = newVertices.Count;
                    for (int i = 0; i < shape.Vertices.Count; i++)
                    {
                        Vector3 point = shape.Vertices[i];
                        newVertices.Add(back.MultiplyPoint3x4(point));
                        newNormals.Add(back.MultiplyVector(shapeNormals[i]).normalized);
                        float height = Mathf.InverseLerp(bounds.min.y, bounds.max.y, point.y);
                        newUv.Add(PaletteUv(slot, Mathf.Lerp(0.2f, 0.85f, height)));
                        // Baş ekleri baş kemiğine bağlıdır; gövde ekleri en yakın gövde noktası gibi hareket eder.
                        newWeights.Add(rigidToHead
                            ? new BoneWeight { boneIndex0 = headBone, weight0 = 1f }
                            : weights[Nearest(posed, point)]);
                    }

                    newTriangles.AddRange(shape.Triangles.Select(t => start + t));
                }
            }

            Matrix4x4[] bindposes = source.bindposes;
            renderer.sharedMesh = HarborAssets.Fill("Fisher" + renderer.name.Replace("Rogue_", ""), mesh =>
            {
                mesh.SetVertices(newVertices);
                mesh.SetNormals(newNormals);
                mesh.SetUVs(0, newUv);
                mesh.boneWeights = newWeights.ToArray();
                mesh.bindposes = bindposes;
                mesh.SetTriangles(newTriangles, 0);
                mesh.RecalculateBounds();
            });
        }

        internal static int Nearest(Vector3[] points, Vector3 target)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < points.Length; i++)
            {
                float distance = (points[i] - target).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }

        // ---------------------------------------------------------------- Renk paleti

        private static Vector2 PaletteUv(Slot slot, float height) =>
            new Vector2(((int)slot + 0.5f) / Columns, Mathf.Clamp(height, 0.02f, 0.98f));

        private static Material PaletteMaterial(string path, string materialName, Color boots)
        {
            var colors = (Color[])Colors.Clone();
            colors[(int)Slot.Boots] = boots;
            return PaletteMaterial(path, materialName, colors);
        }

        /// <summary>
        /// Her renk için alttan üste hafif açılan bir sütun. İlk sütun tendir (özgün dokudan), diziye yazılan rengi kullanılmaz.
        /// </summary>
        internal static Material PaletteMaterial(string path, string materialName, Color[] colors)
        {
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(SourceTexture));
            var palette = new Texture2D(256, 128, TextureFormat.RGBA32, false);
            int width = palette.width / Columns;
            for (int column = 0; column < Columns; column++)
            for (int y = 0; y < palette.height; y++)
            {
                float height = (y + 0.5f) / palette.height;
                Color color = column == (int)Slot.Skin ? source.GetPixelBilinear(0.5f / 8f, 0.75f + height / 4f)
                    : column < colors.Length ? colors[column] * Mathf.Lerp(0.80f, 1.12f, height)
                    : Color.black;
                color.a = 1f;
                for (int x = 0; x < width; x++) palette.SetPixel(column * width + x, y, color);
            }

            HarborAssets.EnsureFolder(HarborAssets.Root + "/Textures");
            HarborAssets.WriteIfChanged(path, palette.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(palette);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false; // uzaktan bakınca sütunlar birbirine karışmasın
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return HarborAssets.Textured(materialName, path);
        }

        // ---------------------------------------------------------------- Yüz, saç, sakal

        private float FaceDepth(float x, float y)
        {
            float distance = Hit(face, new Vector3(x, y, 2f), Vector3.back, false);
            return distance < 0f ? 0.40f : 2f - distance;
        }

        private Vector3 OnFace(float x, float y, float lift) => new Vector3(x, y, FaceDepth(x, y) + lift);

        private void MakeFace()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                headParts.Add((Ellipsoid(new Vector3(side * 0.19f, 1.60f, 0.405f), new Vector3(0.052f, 0.064f, 0.034f),
                    Quaternion.Euler(0f, side * 17f, 0f)), Slot.Eye));
                headParts.Add((Tube(new[]
                {
                    OnFace(side * 0.080f, 1.708f, 0.008f), OnFace(side * 0.180f, 1.742f, 0.014f),
                    OnFace(side * 0.295f, 1.693f, 0.004f)
                }, new[] { 0.012f, 0.036f, 0.006f }, 0.7f, p => p - HeadCenter, 8), Slot.Hair)); // kaş
                headParts.Add((Tube(new[]
                {
                    OnFace(0f, 1.455f, 0.012f), OnFace(side * 0.072f, 1.450f, 0.026f),
                    OnFace(side * 0.140f, 1.415f, 0.022f), OnFace(side * 0.225f, 1.400f, 0.012f)
                }, new[] { 0.034f, 0.052f, 0.034f, 0.003f }, 0.72f, p => p - HeadCenter, 10), Slot.Hair)); // bıyık
            }
        }

        private float JawRadius(float degrees, float y)
        {
            float radius = Hit(face, new Vector3(0f, y, 0.02f), Radial(degrees), true);
            return radius >= 0f ? radius : Hit(face, new Vector3(0f, 1.45f, 0.02f), Radial(degrees), true);
        }

        private void MakeBeard()
        {
            const int rowCount = 10, columnCount = 29;
            var rows = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++) rows[i] = new Vector3[columnCount];

            for (int j = 0; j < columnCount; j++)
            {
                float degrees = Mathf.Lerp(-83f, 83f, j / (columnCount - 1f));
                float side = Mathf.Abs(degrees);
                float top = Curve(side, 0f, 1.372f, 16f, 1.378f, 29f, 1.435f, 47f, 1.465f, 62f, 1.462f, 74f, 1.55f, 83f, 1.67f);
                float bottom = Curve(side, 0f, 1.15f, 25f, 1.175f, 45f, 1.235f, 65f, 1.345f, 83f, 1.50f);
                if (j % 4 == 2) bottom -= 0.035f * Mathf.InverseLerp(75f, 20f, side); // tutam uçları

                for (int i = 0; i < rowCount; i++)
                {
                    float s = i / (rowCount - 1f);
                    float y = Mathf.Lerp(top, bottom, s);
                    float radius = y >= 1.33f
                        ? JawRadius(degrees, y)
                        : JawRadius(degrees, 1.33f) * (1f - 0.45f * Mathf.Pow((1.33f - y) / 0.2f, 2f));
                    float bulge = 0.095f * Mathf.Sqrt(Mathf.Sin(Mathf.PI * (0.08f + 0.84f * s))) *
                                  Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(83f, 40f, side));
                    bool edge = i == 0 || j == 0 || j == columnCount - 1;
                    radius = i == rowCount - 1 ? radius * 0.72f : edge ? radius - 0.012f : radius + bulge;
                    rows[i][j] = new Vector3(0f, y, 0.02f) + Radial(degrees) * radius;
                }
            }

            var beard = new Shape();
            Grid(beard, rows, false);
            headParts.Add((beard, Slot.Hair));
        }

        /// <summary>Uzun saç kalkınca açık kalan kafatasını kısa saçla örter.</summary>
        private void MakeHair()
        {
            const int rowCount = 18, columnCount = 40;

            // Saç çizgisi, kafatasının açık kaldığı en alçak yönün altına iner; böylece içi görünmez.
            var raw = new float[columnCount];
            for (int j = 0; j < columnCount; j++)
            {
                float azimuth = j * 360f / columnCount;
                float side = Mathf.Abs(Mathf.DeltaAngle(0f, azimuth));
                raw[j] = Curve(side, 0f, 44f, 45f, 36f, 74f, 22f, 90f, 12f, 108f, -22f, 130f, -48f, 180f, -56f);
                for (float elevation = -36f; elevation < raw[j]; elevation += 3f)
                {
                    if (Hit(head, HeadCenter, Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward, true) >= 0f) continue;
                    raw[j] = elevation - 7f;
                    break;
                }
            }

            var rows = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++)
            {
                rows[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    float low = Mathf.Min(raw[j], (raw[(j + columnCount - 1) % columnCount] + raw[(j + 1) % columnCount]) * 0.5f);
                    float elevation = Mathf.Lerp(90f, low, i / (rowCount - 1f));
                    Vector3 d = Quaternion.Euler(-elevation, j * 360f / columnCount, 0f) * Vector3.forward;
                    float depth = d.z > 0f ? 0.40f : 0.44f;
                    float radius = 1f / Mathf.Sqrt(d.x * d.x / (0.462f * 0.462f) + d.y * d.y / (0.40f * 0.40f) +
                                                   d.z * d.z / (depth * depth));
                    float skull = Hit(face, HeadCenter, d, true);
                    if (skull > 0f)
                    {
                        float lift = d.z < -0.3f && d.y < -0.35f ? 0.05f : 0.022f;
                        radius = Mathf.Max(radius * 0.96f, skull + lift);
                    }

                    if (i == rowCount - 1) radius = skull > 0f ? skull - 0.012f : radius * 0.84f;
                    else if (i > 1 && i < rowCount - 2) radius += j % 2 == 0 ? 0.006f : -0.004f;
                    rows[i][j] = HeadCenter + d * radius;
                }
            }

            var hair = new Shape();
            Grid(hair, rows, true);
            headParts.Add((hair, Slot.Hair));
            // Aralardan içi görünmesin diye kafanın içini dolduran küre.
            headParts.Add((Ellipsoid(new Vector3(0f, 1.62f, -0.01f), new Vector3(0.365f, 0.325f, 0.34f), Quaternion.identity),
                Slot.Skin));
        }

        // ---------------------------------------------------------------- Şapka

        /// <summary>(yarıçap, yükseklik) kesitini döndürür; her bant kendi içinde yumuşak, aralar keskindir.</summary>
        private void Band(Slot slot, System.Func<float, Vector2[]> section)
        {
            const int steps = 32;
            const float tilt = 0.055f; // geriye yatık: ön kalkık, arka alçak
            var rows = new Vector3[section(0f).Length][];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = new Vector3[steps];
                for (int j = 0; j < steps; j++)
                {
                    float azimuth = j * 360f / steps;
                    Vector2 point = section(azimuth)[i];
                    Vector3 ring = Radial(azimuth) * point.x;
                    float y = point.y + tilt * Mathf.Cos(azimuth * Mathf.Deg2Rad) * Mathf.Clamp01(point.x / 0.47f);
                    rows[i][j] = new Vector3(ring.x, y, ring.z * 0.99f);
                }
            }

            var shape = new Shape();
            Grid(shape, rows, true);
            headParts.Add((shape, slot));
        }

        /// <summary>Muşamba denizci şapkası: arkaya doğru sarkan siper.</summary>
        private void MakeHat()
        {
            float Back(float azimuth) => Mathf.InverseLerp(60f, 180f, Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)));
            // Arkada fazla uzarsa sırt sepetindeki balıkların içine girer.
            Vector2 Rim(float azimuth, float radius, float y) =>
                new Vector2(radius + 0.02f * Back(azimuth), y - 0.12f * Back(azimuth));

            Band(Slot.Hat, _ => new[]
            {
                new Vector2(0.001f, 2.215f), new Vector2(0.20f, 2.195f), new Vector2(0.345f, 2.12f),
                new Vector2(0.44f, 2.005f), new Vector2(0.482f, 1.875f)
            });
            Band(Slot.Trim, _ => new[]
            {
                new Vector2(0.482f, 1.915f), new Vector2(0.502f, 1.905f), new Vector2(0.505f, 1.862f),
                new Vector2(0.485f, 1.858f)
            });
            Band(Slot.Hat, a => new[] { new Vector2(0.485f, 1.866f), Rim(a, 0.61f, 1.842f) });
            Band(Slot.Trim, a => new[] { Rim(a, 0.61f, 1.842f), Rim(a, 0.595f, 1.812f) });
            Band(Slot.Hat, a => new[] { Rim(a, 0.595f, 1.812f), new Vector2(0.44f, 1.835f) });
            headParts.Add((Ellipsoid(new Vector3(0f, 2.22f, 0f), new Vector3(0.05f, 0.025f, 0.05f), Quaternion.identity),
                Slot.Trim));
        }

        // ---------------------------------------------------------------- Yağmurluk

        private Vector3 OnTorso(float degrees, float y, float lift)
        {
            float radius = 0.25f;
            for (int k = 0; k < 8; k++)
            {
                float hit = Hit(torso, new Vector3(0f, y - k * 0.02f, 0f), Radial(degrees), true);
                if (hit <= 0f) continue;
                radius = hit;
                break;
            }

            return new Vector3(0f, y, 0f) + Radial(degrees) * (radius + lift);
        }

        /// <summary>Ön kapama şeridi ve düğmeler.</summary>
        private void MakeCoat()
        {
            const int rowCount = 14, columnCount = 5;
            var outer = new Vector3[rowCount][];
            var inner = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++)
            {
                outer[i] = new Vector3[columnCount];
                inner[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    float degrees = Mathf.Lerp(-8f, 8f, j / (columnCount - 1f));
                    float y = Mathf.Lerp(1.00f, 0.41f, i / (rowCount - 1f));
                    outer[i][j] = OnTorso(degrees, y, 0.020f);
                    inner[i][j] = OnTorso(degrees, y, -0.012f);
                }
            }

            var strip = new Shape();
            Grid(strip, outer, false);

            // Şeridin kenar kalınlığı (iki yüzlü).
            var edge = new List<(int i, int j)>();
            for (int j = 0; j < columnCount; j++) edge.Add((0, j));
            for (int i = 1; i < rowCount; i++) edge.Add((i, columnCount - 1));
            for (int j = columnCount - 2; j >= 0; j--) edge.Add((rowCount - 1, j));
            for (int i = rowCount - 2; i >= 0; i--) edge.Add((i, 0));
            for (int k = 0; k < edge.Count - 1; k++)
            {
                var (i0, j0) = edge[k];
                var (i1, j1) = edge[k + 1];
                Vector3[] quad = { outer[i0][j0], outer[i1][j1], inner[i1][j1], inner[i0][j0] };
                int s = strip.Vertices.Count;
                strip.Vertices.AddRange(quad);
                strip.Vertices.AddRange(quad);
                strip.Triangles.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3, s + 4, s + 6, s + 5, s + 4, s + 7, s + 6 });
            }

            bodyParts.Add((strip, Slot.Trim));
            foreach (float y in new[] { 0.52f, 0.68f, 0.84f })
                bodyParts.Add((Ellipsoid(OnTorso(0f, y, 0.036f), new Vector3(0.036f, 0.036f, 0.022f), Quaternion.identity),
                    Slot.Button));
        }

        // ---------------------------------------------------------------- Geometri

        /// <summary>Satırlar yukarıdan aşağıya, sütunlar açı artacak yönde verilirse yüzey dışa bakar.</summary>
        internal static void Grid(Shape shape, Vector3[][] rows, bool wrap)
        {
            int start = shape.Vertices.Count;
            int columns = rows[0].Length;
            foreach (Vector3[] row in rows) shape.Vertices.AddRange(row);
            for (int i = 0; i < rows.Length - 1; i++)
            for (int j = 0; j < (wrap ? columns : columns - 1); j++)
            {
                int a = start + i * columns + j;
                int b = start + i * columns + (j + 1) % columns;
                int d = a + columns;
                int c = b + columns;
                shape.Triangles.AddRange(new[] { a, d, c, a, c, b });
            }
        }

        internal static Shape Ellipsoid(Vector3 center, Vector3 radius, Quaternion rotation)
        {
            var rows = new Vector3[9][];
            for (int i = 0; i < rows.Length; i++)
            {
                float elevation = Mathf.Lerp(90f, -90f, i / 8f);
                rows[i] = new Vector3[12];
                for (int j = 0; j < 12; j++)
                {
                    Vector3 unit = Quaternion.Euler(-elevation, j * 30f, 0f) * Vector3.forward;
                    rows[i][j] = center + rotation * Vector3.Scale(unit, radius);
                }
            }

            var shape = new Shape();
            Grid(shape, rows, true);
            return shape;
        }

        /// <summary>Yol boyunca incelip kalınlaşan boru; depth 1'den küçükse yassılaşır.</summary>
        internal static Shape Tube(Vector3[] keys, float[] radii, float depth, System.Func<Vector3, Vector3> outward, int steps)
        {
            var rows = new Vector3[steps + 1][];
            var centers = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float s = i / (float)steps;
                Vector3 center = Spline(keys, s);
                centers[i] = center;
                Vector3 tangent = (Spline(keys, Mathf.Min(1f, s + 0.02f)) - Spline(keys, Mathf.Max(0f, s - 0.02f))).normalized;
                Vector3 normal = Vector3.ProjectOnPlane(outward(center), tangent).normalized;
                Vector3 side = Vector3.Cross(tangent, normal);
                float x = s * (radii.Length - 1);
                int k = Mathf.Min((int)x, radii.Length - 2);
                float radius = Mathf.Lerp(radii[k], radii[k + 1], x - k);
                rows[i] = new Vector3[8];
                for (int j = 0; j < 8; j++)
                {
                    float angle = j * 45f * Mathf.Deg2Rad;
                    rows[i][j] = center + side * (Mathf.Cos(angle) * radius) + normal * (Mathf.Sin(angle) * radius * depth);
                }
            }

            var shape = new Shape();
            Grid(shape, rows, true);

            // Yolun yönüne göre ters kalan üçgenler dışa çevrilir.
            List<int> t = shape.Triangles;
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = shape.Vertices[t[i]], b = shape.Vertices[t[i + 1]], c = shape.Vertices[t[i + 2]];
                Vector3 middle = (a + b + c) / 3f;
                Vector3 near = centers.OrderBy(q => (q - middle).sqrMagnitude).First();
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), middle - near) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }

            return shape;
        }

        private static Vector3 Spline(Vector3[] keys, float s)
        {
            float x = s * (keys.Length - 1);
            int i = Mathf.Min((int)x, keys.Length - 2);
            float u = x - i;
            Vector3 p0 = keys[Mathf.Max(i - 1, 0)], p1 = keys[i], p2 = keys[i + 1], p3 = keys[Mathf.Min(i + 2, keys.Length - 1)];
            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u +
                           (3f * p1 - p0 - 3f * p2 + p3) * u * u * u);
        }

        /// <summary>(x, değer) çiftleri arasında doğrusal ara değer.</summary>
        internal static float Curve(float x, params float[] pairs)
        {
            if (x <= pairs[0]) return pairs[1];
            for (int i = 2; i < pairs.Length; i += 2)
                if (x <= pairs[i])
                    return Mathf.Lerp(pairs[i - 1], pairs[i + 1], Mathf.InverseLerp(pairs[i - 2], pairs[i], x));
            return pairs[pairs.Length - 1];
        }

        /// <summary>Y ekseni çevresinde, 0 derece ileri (+Z) olan yatay yön.</summary>
        internal static Vector3 Radial(float degrees) =>
            new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));

        /// <summary>Işının üçgen listesine uzaklığı (en uzak veya en yakın isabet); isabet yoksa -1.</summary>
        internal static float Hit(List<Vector3> soup, Vector3 origin, Vector3 direction, bool farthest)
        {
            float best = -1f;
            for (int i = 0; i < soup.Count; i += 3)
            {
                Vector3 e1 = soup[i + 1] - soup[i], e2 = soup[i + 2] - soup[i], h = Vector3.Cross(direction, e2);
                float det = Vector3.Dot(e1, h);
                if (Mathf.Abs(det) < 1e-9f) continue;
                Vector3 s = origin - soup[i];
                float u = Vector3.Dot(s, h) / det;
                if (u < -0.001f || u > 1.001f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(direction, q) / det;
                if (v < -0.001f || u + v > 1.001f) continue;
                float distance = Vector3.Dot(e2, q) / det;
                if (distance < 0f) continue;
                if (best < 0f || (farthest ? distance > best : distance < best)) best = distance;
            }

            return best;
        }
    }
}
