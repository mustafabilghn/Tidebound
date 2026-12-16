using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Dalış bölgesinin low-poly parçaları: deniz tabanı, resifler, yosun ormanı, kayalar ve ışık huzmeleri.
    /// Yerel eksen bölgenin ortasıdır; y = 0 su yüzeyidir.
    /// </summary>
    internal sealed class DiveArt
    {
        public const float Extent = 50f;
        private const float Cell = 3f;

        /// <summary>Resif tepeleri: x, z, yarıçap, yükseklik.</summary>
        public static readonly Vector4[] Mounds =
        {
            new Vector4(-17f, -8f, 10f, 5.5f), new Vector4(18f, 7f, 11f, 6.5f), new Vector4(-25f, 25f, 8f, 4.5f),
            new Vector4(26f, -22f, 7f, 5f), new Vector4(4f, 30f, 9f, 3.5f)
        };

        /// <summary>Yosun ormanının merkezi ve yarıçapı.</summary>
        public static readonly Vector3 KelpField = new Vector3(-4f, 17f, 9f);

        private readonly AquariumArt art;
        private readonly AquariumPalette pal;
        private readonly Material sand;
        private readonly Material sandDark;
        private readonly Material rock;

        /// <summary>Çizilen kayaların katı gövdeleri (bölgenin yerel ekseninde merkez ve yarıçaplar); çalışma anında geçilmez olur.</summary>
        public readonly List<Vector3> RockCenters = new List<Vector3>();
        public readonly List<Vector3> RockRadii = new List<Vector3>();

        // Kayayı çizer ve gövdesini kaydeder; çarpışma elipsoiti çizimin biraz içindedir (dalıcı kayanın kenarına sürtmesin).
        private void Rock(Vector3 at, Vector3 r, int seed, bool dark)
        {
            art.Rock(at, r, seed, dark);
            RockCenters.Add(at + Vector3.up * (r.y * 0.55f));
            RockRadii.Add(r * 0.88f);
        }

        public DiveArt(AquariumArt art, AquariumPalette pal)
        {
            this.art = art;
            this.pal = pal;
            sand = HarborAssets.Lit("DiveSand", new Color(0.84f, 0.77f, 0.58f));
            sandDark = HarborAssets.Lit("DiveSandDark", new Color(0.62f, 0.58f, 0.46f));
            rock = HarborAssets.Lit("DiveRock", new Color(0.36f, 0.42f, 0.47f));
        }

        // ---------------------------------------------------------------- Taban

        public static float Floor(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float h = -16f + 1.6f * Mathf.Sin(x * 0.11f + 0.7f) * Mathf.Cos(z * 0.09f) + 0.9f * Mathf.Sin(x * 0.23f + z * 0.17f);
            foreach (Vector4 m in Mounds)
            {
                float dx = x - m.x, dz = z - m.y;
                float sigma = m.z * 0.5f;
                h += m.w * Mathf.Exp(-(dx * dx + dz * dz) / (2f * sigma * sigma));
            }

            // Başlangıç alanı düz ve sığdır.
            float start = Mathf.Sqrt(x * x + (z + 31f) * (z + 31f));
            float flat = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(5f, 13f, start));
            h = Mathf.Lerp(h, -12.5f, flat);
            // Kıyı: bölgenin kenarında taban kabarır, görüş orada biter.
            h += Mathf.Pow(Mathf.Max(0f, r - 37f) / 9f, 2f) * 9f;
            return h;
        }

        public Mesh Seabed()
        {
            int cells = Mathf.RoundToInt(Extent * 2f / Cell);
            var random = new System.Random(5);
            var grid = new Vector3[cells + 1, cells + 1];
            for (int i = 0; i <= cells; i++)
            for (int j = 0; j <= cells; j++)
            {
                float x = -Extent + i * Cell + (i == 0 || i == cells ? 0f : ((float)random.NextDouble() - 0.5f) * Cell * 0.55f);
                float z = -Extent + j * Cell + (j == 0 || j == cells ? 0f : ((float)random.NextDouble() - 0.5f) * Cell * 0.55f);
                grid[i, j] = new Vector3(x, Floor(x, z), z);
            }

            var vertices = new List<Vector3>();
            var parts = new[] { new List<int>(), new List<int>(), new List<int>() };
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                // Görünen yüz yukarı bakar.
                if (normal.y < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                    normal = -normal;
                }

                float height = (a.y + b.y + c.y) / 3f;
                int sub = normal.y < 0.72f ? 2 : height > -13.4f ? 0 : 1;
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                parts[sub].Add(start);
                parts[sub].Add(start + 1);
                parts[sub].Add(start + 2);
            }

            for (int i = 0; i < cells; i++)
            for (int j = 0; j < cells; j++)
            {
                Vector3 a = grid[i, j], b = grid[i + 1, j], c = grid[i + 1, j + 1], d = grid[i, j + 1];
                if ((i + j) % 2 == 0)
                {
                    Tri(a, d, c);
                    Tri(a, c, b);
                }
                else
                {
                    Tri(a, d, b);
                    Tri(b, d, c);
                }
            }

            var mesh = new Mesh { name = "DiveSeabed" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return HarborAssets.Save("DiveSeabed", mesh);
        }

        public Material[] SeabedMaterials => new[] { sand, sandDark, rock };

        // ---------------------------------------------------------------- Yerleşim

        /// <summary>Tabanın üstünde, merkezden bir uzaklıkta rastgele bir yer.</summary>
        public static Vector3 OnFloor(System.Random random, Vector2 center, float radius, float minRadius = 0f)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float d = Mathf.Lerp(minRadius, radius, Mathf.Sqrt((float)random.NextDouble()));
            float x = center.x + Mathf.Cos(angle) * d;
            float z = center.y + Mathf.Sin(angle) * d;
            return new Vector3(x, Floor(x, z), z);
        }

        // ---------------------------------------------------------------- Sabit süsler (tek mesh)

        /// <summary>Bir resifin sabit mercanları ve kayaları.</summary>
        public Mesh ReefDecor(int index, Vector4 mound)
        {
            var random = new System.Random(100 + index);
            art.Begin();
            string[] colors = { "Coral", "Pink", "Orange", "Purple", "Yellow", "Lilac" };
            int count = 26;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = OnFloor(random, new Vector2(mound.x, mound.y), mound.z * 0.95f);
                string m = colors[random.Next(colors.Length)];
                float scale = 1.3f + (float)random.NextDouble() * 1.3f;
                switch (i % 5)
                {
                    case 0:
                    case 1:
                        art.CoralBranch(m, at, 1.1f * scale, 400 + i + index * 30);
                        break;
                    case 2:
                        art.BrainCoral(m, "CoralDark", at, 0.5f * scale, 500 + i);
                        break;
                    case 3:
                        art.TubeCoral(m, at, 1.0f * scale, 600 + i);
                        break;
                    default:
                        Rock(at, new Vector3(0.9f, 0.7f, 0.8f) * scale, 700 + i, i % 2 == 0);
                        break;
                }
            }

            return HarborAssets.Save("DiveReef" + index, art.Kit.ToMesh("DiveReef" + index));
        }

        public Material[] LastMaterials => art.Kit.Materials;

        /// <summary>Tabanda dağılmış iri kayalar ve bir kaya kemeri.</summary>
        public Mesh Boulders()
        {
            var random = new System.Random(900);
            art.Begin();
            for (int i = 0; i < 26; i++)
            {
                Vector3 at = OnFloor(random, Vector2.zero, 44f, 6f);
                float s = 1.2f + (float)random.NextDouble() * 2.4f;
                Rock(at - Vector3.up * 0.3f, new Vector3(1.2f, 0.9f, 1.0f) * s, 900 + i, i % 3 == 0);
            }

            // Kaya kemeri: iki sütun ve üstünde köprü, içinden yüzülür.
            float ax = 14f, az = -30f;
            float y0 = Floor(ax, az);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = new Vector3(ax + side * 3.2f, Floor(ax + side * 3.2f, az), az);
                for (int k = 0; k < 4; k++)
                    Rock(foot + Vector3.up * (k * 1.5f - 0.4f), new Vector3(1.6f - k * 0.18f, 1.3f, 1.5f - k * 0.15f), 950 + k + side, k % 2 == 0);
            }

            for (int k = -2; k <= 2; k++)
                Rock(new Vector3(ax + k * 1.45f, y0 + 4.4f - Mathf.Abs(k) * 0.35f, az), new Vector3(1.8f, 1.1f, 1.7f), 970 + k, k % 2 == 0);

            return HarborAssets.Save("DiveBoulders", art.Kit.ToMesh("DiveBoulders"));
        }

        // ---------------------------------------------------------------- Sallanan bitkiler (her biri ayrı nesne)

        /// <summary>Bir yosun demeti: üç şerit.</summary>
        public Mesh KelpClump(int variant, float height)
        {
            art.Begin();
            string[] colors = { "Kelp", "KelpLight", "Kelp" };
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + variant;
                art.Kelp(colors[i], new Vector3(Mathf.Cos(a) * 0.45f, 0f, Mathf.Sin(a) * 0.45f), height * (0.8f + i * 0.14f), 30 + variant * 7 + i);
            }

            return HarborAssets.Save("DiveKelp" + variant, art.Kit.ToMesh("DiveKelp" + variant));
        }

        public Mesh Fan(int variant)
        {
            art.Begin();
            string[] colors = { "Pink", "Orange", "Purple" };
            art.FanCoral(colors[variant % colors.Length], Vector3.zero, 1.5f, 0f);
            return HarborAssets.Save("DiveFan" + variant, art.Kit.ToMesh("DiveFan" + variant));
        }

        public Mesh Anemone()
        {
            art.Begin();
            art.Anemone(Vector3.zero, 2.6f);
            return HarborAssets.Save("DiveAnemone", art.Kit.ToMesh("DiveAnemone"));
        }

        /// <summary>Kum üstünde deniz çimi: yedi kıvrık yaprak.</summary>
        public Mesh Seagrass(int variant)
        {
            var random = new System.Random(variant * 17 + 3);
            art.Begin();
            MeshKit kit = art.Kit;
            Material grass = variant % 2 == 0 ? pal["KelpLight"] : pal["Kelp"];
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f + (float)random.NextDouble();
                float lean = 0.25f + (float)random.NextDouble() * 0.4f;
                float h = 0.9f + (float)random.NextDouble() * 0.9f;
                Vector3 b = new Vector3(Mathf.Cos(angle) * 0.18f, 0f, Mathf.Sin(angle) * 0.18f);
                Vector3 m = b + new Vector3(Mathf.Cos(angle) * lean * 0.5f, h * 0.55f, Mathf.Sin(angle) * lean * 0.5f);
                Vector3 t = b + new Vector3(Mathf.Cos(angle) * lean, h, Mathf.Sin(angle) * lean);
                kit.Beam(grass, b, m, 0.09f);
                kit.Beam(grass, m, t, 0.05f);
            }

            return HarborAssets.Save("DiveGrass" + variant, kit.ToMesh("DiveGrass" + variant));
        }

        // ---------------------------------------------------------------- Balıklar

        /// <summary>Küçük süs balıkları: üç renk.</summary>
        public Mesh SmallFish(int variant)
        {
            string[][] colors = { new[] { "Orange", "Yellow" }, new[] { "Blue", "Cream" }, new[] { "Pink", "Coral" }, new[] { "Yellow", "Orange" } };
            art.Begin();
            string[] pair = colors[variant % colors.Length];
            art.SmallFish(pair[0], pair[1], Vector3.zero, 0.75f, 0f);
            return HarborAssets.Save("DiveSmallFish" + variant, art.Kit.ToMesh("DiveSmallFish" + variant));
        }

        public Mesh Swordfish(float length)
        {
            art.Begin();
            art.Swordfish(Vector3.zero, length);
            return HarborAssets.Save("DiveSwordfish", art.Kit.ToMesh("DiveSwordfish"));
        }

        /// <summary>Verilen çizimle tek bir model; malzemeleri <see cref="LastMaterials"/> verir.</summary>
        public Mesh Model(string name, Action<AquariumArt> draw)
        {
            art.Begin();
            draw(art);
            return HarborAssets.Save(name, art.Kit.ToMesh(name));
        }

        /// <summary>Akvaryumdaki türün modeli (bir sürü olabilir); süs olarak kullanılır.</summary>
        public Mesh TankSpecies(int slot, out Material[] materials)
        {
            art.Begin();
            if (!art.Species(slot, out _, out _, out _))
            {
                materials = null;
                return null;
            }

            materials = art.Kit.Materials;
            return HarborAssets.Save("DiveAmbient_" + (SpeciesId)slot, TwoSided(art.Kit.ToMesh("DiveAmbient_" + (SpeciesId)slot)));
        }

        // Tank modellerinde kuyruk ve yüzgeç tek yüzlüdür; suda her yandan bakıldığı için arka yüz de eklenir.
        private static Mesh TwoSided(Mesh mesh)
        {
            if (mesh.normals.Length != mesh.vertexCount) mesh.RecalculateNormals();
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] uv = mesh.uv;
            int n = vertices.Length;
            var allVertices = new Vector3[n * 2];
            var allNormals = new Vector3[n * 2];
            var allUv = new Vector2[n * 2];
            for (int i = 0; i < n; i++)
            {
                allVertices[i] = allVertices[n + i] = vertices[i];
                allNormals[i] = normals[i];
                allNormals[n + i] = -normals[i];
                if (uv.Length == n) allUv[i] = allUv[n + i] = uv[i];
            }

            var submeshes = new int[mesh.subMeshCount][];
            for (int s = 0; s < submeshes.Length; s++)
            {
                int[] front = mesh.GetTriangles(s);
                var both = new int[front.Length * 2];
                front.CopyTo(both, 0);
                for (int i = 0; i < front.Length; i += 3)
                {
                    both[front.Length + i] = n + front[i];
                    both[front.Length + i + 1] = n + front[i + 2];
                    both[front.Length + i + 2] = n + front[i + 1];
                }

                submeshes[s] = both;
            }

            mesh.Clear();
            mesh.vertices = allVertices;
            mesh.normals = allNormals;
            if (uv.Length == n) mesh.uv = allUv;
            mesh.subMeshCount = submeshes.Length;
            for (int s = 0; s < submeshes.Length; s++) mesh.SetTriangles(submeshes[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- Işık

        /// <summary>Yüzeyden inen ışık huzmesi: iki çapraz düzlem; üstü sivri, altı soluk.</summary>
        public static Mesh Shaft()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Quad(Vector3 right)
            {
                int s = vertices.Count;
                vertices.Add(-right * 0.5f);
                vertices.Add(right * 0.5f);
                vertices.Add(right * 0.5f + Vector3.down);
                vertices.Add(-right * 0.5f + Vector3.down);
                uv.Add(new Vector2(0f, 1f));
                uv.Add(new Vector2(1f, 1f));
                uv.Add(new Vector2(1f, 0f));
                uv.Add(new Vector2(0f, 0f));
                triangles.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3, s, s + 2, s + 1, s, s + 3, s + 2 });
            }

            Quad(Vector3.right);
            Quad(Vector3.forward);
            var mesh = new Mesh { name = "DiveShaft" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return HarborAssets.Save("DiveShaft", mesh);
        }

        /// <summary>Su yüzeyi: aşağı bakan geniş bir düzlem.</summary>
        public static Mesh Ceiling()
        {
            const float s = 120f;
            var mesh = new Mesh { name = "DiveCeiling" };
            mesh.SetVertices(new[] { new Vector3(-s, 0f, -s), new Vector3(s, 0f, -s), new Vector3(s, 0f, s), new Vector3(-s, 0f, s) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return HarborAssets.Save("DiveCeiling", mesh);
        }
    }
}
