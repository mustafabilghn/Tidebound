using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Shape = Tidebound.EditorTools.FishermanLook.Shape;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Balıkçının dalış kıyafeti (balıkçı renklerinde): sarı-lacivert dalış elbisesi, sarı başlık, kırmızı maske ve şnorkel,
    /// kırmızı tüp, kemer, sarı palet. <see cref="FishermanLook"/> uygulandıktan hemen sonra, karakter bağlanma pozundayken
    /// kurulur; sahnedeki karaktere dokunmaz, parça başına ayrı bir dalış mesh'i üretir. İskelet aynı kaldığı için
    /// animasyonlar ve zıpkın tutuşu olduğu gibi çalışır.
    ///
    /// Baş ölçüleri karakterin kendi uzayındadır; gövde, kol ve bacak ölçüleri sahnedeki ölçekli uzayda yazılıdır.
    /// </summary>
    internal sealed class DiverLook
    {
        public SkinnedMeshRenderer[] Parts { get; private set; }
        public Mesh[] Meshes { get; private set; }
        public Material Suit { get; private set; }
        public Material Glass { get; private set; }

        // Balıkçı mesh'lerinin renk sütunları (FishermanLook'taki sıra).
        private const int FisherSkin = 0, FisherTrim = 2, FisherBoots = 4, FisherGloves = 5, FisherHair = 7, FisherEye = 8, FisherButton = 9, FisherScarf = 10;

        private const int Skin = 0, Hair = 1, Eye = 2, Black = 3, Navy = 4, Yellow = 5, Red = 6, White = 7, Silver = 8;
        private const int Columns = 16;

        private static readonly Color[] Colors =
        {
            Color.clear,
            new Color(0.84f, 0.83f, 0.80f), // saç ve sakal
            new Color(0.09f, 0.09f, 0.11f), // göz
            new Color(0.09f, 0.10f, 0.13f),
            new Color(0.11f, 0.17f, 0.30f),
            new Color(0.98f, 0.74f, 0.11f),
            new Color(0.84f, 0.18f, 0.14f),
            new Color(0.94f, 0.95f, 0.96f),
            new Color(0.74f, 0.79f, 0.83f)
        };

        /// <summary>Bir ek parça: hangi mesh'e girer, hangi kemiğe bağlı (boşsa gövdeyle birlikte bükülür).</summary>
        private sealed class Piece
        {
            public readonly Shape Shape = new Shape();
            public string Part;
            public string Bone;
            public int Color;
            public bool Clear;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<Vector3> torso = new List<Vector3>();
        private float scale = 1f;

        public static DiverLook Build(GameObject character)
        {
            var look = new DiverLook();
            look.Make(character.transform);
            return look;
        }

        private void Make(Transform character)
        {
            scale = character.localScale.x;
            Parts = character.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.gameObject.activeSelf).ToArray();
            SkinnedMeshRenderer body = Parts.First(r => r.name == "Rogue_Body");
            Matrix4x4 map = character.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Vector3[] bodyVertices = body.sharedMesh.vertices;
            foreach (int i in body.sharedMesh.triangles) torso.Add(map.MultiplyPoint3x4(bodyVertices[i]) * scale);

            Hood(Yellow, Navy);
            Mask(Red, Navy);
            Snorkel(Red, White);
            Tank(Red, White, Silver);
            Straps(Navy);
            Belt(Red, White);
            Fins(Navy, Yellow, Red);
            Computer(Black, Yellow);

            Suit = FishermanLook.PaletteMaterial(HarborAssets.Root + "/Textures/diver_palette.png", "DiverSuit", Colors);
            Glass = HarborAssets.Clear("DiverGlass", new Color(0.62f, 0.90f, 1f, 0.13f), 0.85f);
            Meshes = Parts.Select(r => Dress(character, r)).ToArray();
        }

        // ---------------------------------------------------------------- Kıyafet

        /// <summary>Balıkçı yüzeyinin bir parçasına düşen dalış rengi; -1 ise o yüzey atılır.</summary>
        private static int ColorOf(string part, int slot, Vector3 at)
        {
            if (slot == FisherSkin) return Skin;
            if (slot == FisherHair) return Hair;
            if (slot == FisherEye) return Eye;
            if (part == "Head" || slot == FisherButton) return -1; // şapka ve düğmeler

            float side = Mathf.Abs(at.x);
            if (part == "Body")
            {
                if (slot == FisherScarf) return Red;
                if (slot == FisherTrim) return Navy;
                return at.y < 0.60f || side > 0.15f && at.y < 0.82f ? Navy : Yellow;
            }

            if (part.StartsWith("Arm"))
                return slot == FisherGloves || side > 0.56f ? Navy : side > 0.40f ? White : Yellow;

            return slot == FisherBoots ? Navy : side > 0.215f ? Yellow : Navy;
        }

        // Renk sınırları düz olsun diye üçgenler bu düzlemlerden kesilir (eksen, değer).
        private static (int axis, float at)[] Cuts(string part) =>
            part == "Body" ? new[] { (0, -0.15f), (0, 0.15f), (1, 0.82f), (1, 0.60f) }
            : part.StartsWith("Arm") ? new[] { (0, -0.56f), (0, -0.40f), (0, 0.40f), (0, 0.56f) }
            : part.StartsWith("Leg") ? new[] { (0, -0.215f), (0, 0.215f) }
            : new (int, float)[0];

        private struct Corner
        {
            public Vector3 Position, Normal;
            public float V;
            public BoneWeight Weight;
        }

        private static Vector2 PaletteUv(int color, float height) => new Vector2((color + 0.5f) / Columns, Mathf.Clamp(height, 0.02f, 0.98f));

        private Mesh Dress(Transform character, SkinnedMeshRenderer renderer)
        {
            Mesh source = renderer.sharedMesh;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            BoneWeight[] weights = source.boneWeights;
            int[] triangles = source.triangles;
            Matrix4x4 map = character.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            Matrix4x4 back = map.inverse;
            string part = renderer.name.Replace("Rogue_", "");

            var newVertices = new List<Vector3>();
            var newNormals = new List<Vector3>();
            var newUv = new List<Vector2>();
            var newWeights = new List<BoneWeight>();
            var solid = new List<int>();
            var clear = new List<int>();

            // Özgün yüzey: kes, boya, gerekmeyeni at.
            (int axis, float at)[] cuts = Cuts(part);
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int slot = Mathf.FloorToInt(uv[triangles[t]].x * Columns);
                var polygons = new List<List<Corner>> { new List<Corner>(3) };
                for (int k = 0; k < 3; k++)
                {
                    int i = triangles[t + k];
                    polygons[0].Add(new Corner { Position = vertices[i], Normal = normals[i], V = uv[i].y, Weight = weights[i] });
                }

                foreach (var (axis, at) in cuts) polygons = Split(polygons, map, axis, at / scale);

                foreach (List<Corner> polygon in polygons)
                {
                    Vector3 middle = Vector3.zero;
                    foreach (Corner corner in polygon) middle += map.MultiplyPoint3x4(corner.Position);
                    int color = ColorOf(part, slot, middle / polygon.Count * scale);
                    if (color < 0) continue;

                    int start = newVertices.Count;
                    foreach (Corner corner in polygon)
                    {
                        newVertices.Add(corner.Position);
                        newNormals.Add(corner.Normal);
                        newUv.Add(PaletteUv(color, corner.V));
                        newWeights.Add(corner.Weight);
                    }

                    for (int i = 2; i < polygon.Count; i++) solid.AddRange(new[] { start, start + i - 1, start + i });
                }
            }

            // Ekler: baş, tüp ve paletler tek kemiğe bağlıdır; askı ve kemer gövdeyle birlikte bükülür.
            Vector3[] posed = vertices.Select(v => map.MultiplyPoint3x4(v)).ToArray();
            foreach (Piece piece in pieces.Where(q => q.Part == part))
            {
                var temporary = new Mesh();
                temporary.SetVertices(piece.Shape.Vertices);
                temporary.SetTriangles(piece.Shape.Triangles, 0);
                temporary.RecalculateNormals();
                Vector3[] shapeNormals = temporary.normals;
                Object.DestroyImmediate(temporary);

                int bone = -1;
                if (piece.Bone != null)
                {
                    bone = System.Array.FindIndex(renderer.bones, b => b.name == piece.Bone);
                    if (bone < 0) throw new System.InvalidOperationException("Kemik bulunamadı: " + piece.Bone);
                }

                float unit = part == "Head" ? 1f : 1f / scale;
                int start = newVertices.Count;
                for (int i = 0; i < piece.Shape.Vertices.Count; i++)
                {
                    Vector3 point = piece.Shape.Vertices[i];
                    Vector3 local = point * unit;
                    newVertices.Add(back.MultiplyPoint3x4(local));
                    newNormals.Add(back.MultiplyVector(shapeNormals[i]).normalized);
                    newUv.Add(PaletteUv(piece.Color, 0.45f + point.y * 0.22f));
                    newWeights.Add(bone >= 0
                        ? new BoneWeight { boneIndex0 = bone, weight0 = 1f }
                        : weights[FishermanLook.Nearest(posed, local)]);
                }

                (piece.Clear ? clear : solid).AddRange(piece.Shape.Triangles.Select(t => start + t));
            }

            Matrix4x4[] bindposes = source.bindposes;
            return HarborAssets.Fill("Diver" + part, mesh =>
            {
                mesh.SetVertices(newVertices);
                mesh.SetNormals(newNormals);
                mesh.SetUVs(0, newUv);
                mesh.boneWeights = newWeights.ToArray();
                mesh.bindposes = bindposes;
                mesh.subMeshCount = clear.Count > 0 ? 2 : 1;
                mesh.SetTriangles(solid, 0);
                if (clear.Count > 0) mesh.SetTriangles(clear, 1);
                mesh.RecalculateBounds();
            });
        }

        private static List<List<Corner>> Split(List<List<Corner>> polygons, Matrix4x4 map, int axis, float at)
        {
            var result = new List<List<Corner>>();
            foreach (List<Corner> polygon in polygons)
            {
                var low = new List<Corner>();
                var high = new List<Corner>();
                for (int i = 0; i < polygon.Count; i++)
                {
                    Corner a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                    float da = map.MultiplyPoint3x4(a.Position)[axis] - at, db = map.MultiplyPoint3x4(b.Position)[axis] - at;
                    if (da <= 0f) low.Add(a);
                    if (da >= 0f) high.Add(a);
                    if (da * db >= 0f) continue;
                    float s = da / (da - db);
                    var cut = new Corner
                    {
                        Position = Vector3.Lerp(a.Position, b.Position, s),
                        Normal = Vector3.Lerp(a.Normal, b.Normal, s).normalized,
                        V = Mathf.Lerp(a.V, b.V, s),
                        Weight = s < 0.5f ? a.Weight : b.Weight
                    };
                    low.Add(cut);
                    high.Add(cut);
                }

                if (low.Count >= 3) result.Add(low);
                if (high.Count >= 3) result.Add(high);
            }

            return result;
        }

        // ---------------------------------------------------------------- Geometri

        private Shape Add(string part, string bone, int color, bool clear = false)
        {
            var piece = new Piece { Part = part, Bone = bone, Color = color, Clear = clear };
            pieces.Add(piece);
            return piece.Shape;
        }

        private static void Quad(Shape shape, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool twoSided = false)
        {
            void One(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
            {
                int s = shape.Vertices.Count;
                shape.Vertices.AddRange(new[] { p0, p1, p2, p3 });
                shape.Triangles.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }

            One(a, b, c, d);
            if (twoSided) One(a, d, c, b);
        }

        private static void Box(Shape shape, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(shape, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            Quad(shape, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
            Quad(shape, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
            Quad(shape, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            Quad(shape, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));
            Quad(shape, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
        }

        /// <summary>Yol boyunca sabit kalınlıkta boru; closed ise halka olur.</summary>
        private static void Pipe(Shape shape, Vector3[] path, float radius, int sides = 8, bool closed = false)
        {
            int n = path.Length, start = shape.Vertices.Count;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 previous = path[closed ? (i - 1 + n) % n : Mathf.Max(0, i - 1)];
                Vector3 next = path[closed ? (i + 1) % n : Mathf.Min(n - 1, i + 1)];
                Vector3 tangent = (next - previous).normalized;
                normal = i == 0
                    ? Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                    : Vector3.ProjectOnPlane(normal, tangent).normalized;
                Vector3 side = Vector3.Cross(tangent, normal);
                for (int j = 0; j < sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    shape.Vertices.Add(path[i] + (normal * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius);
                }
            }

            for (int i = 0; i < (closed ? n : n - 1); i++)
            for (int j = 0; j < sides; j++)
            {
                int a = start + i * sides + j, b = start + i * sides + (j + 1) % sides;
                int c = start + (i + 1) % n * sides + (j + 1) % sides, d = start + (i + 1) % n * sides + j;
                shape.Triangles.AddRange(new[] { a, b, c, a, c, d });
            }
        }

        /// <summary>Izgara yüzey: point(satır, sütun) 0..1. Üçgenler "inside" noktasından dışa bakar.</summary>
        private static void Sheet(Shape shape, int rows, int columns, System.Func<float, float, Vector3> point, Vector3 inside)
        {
            int start = shape.Vertices.Count;
            for (int i = 0; i <= rows; i++)
            for (int j = 0; j <= columns; j++)
                shape.Vertices.Add(point(i / (float)rows, j / (float)columns));

            for (int i = 0; i < rows; i++)
            for (int j = 0; j < columns; j++)
            {
                int a = start + i * (columns + 1) + j, b = a + 1, d = a + columns + 1, c = d + 1;
                foreach (int[] triangle in new[] { new[] { a, b, c }, new[] { a, c, d } })
                {
                    Vector3 p0 = shape.Vertices[triangle[0]], p1 = shape.Vertices[triangle[1]], p2 = shape.Vertices[triangle[2]];
                    bool outward = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f - inside) >= 0f;
                    shape.Triangles.AddRange(outward ? triangle : new[] { triangle[0], triangle[2], triangle[1] });
                }
            }
        }

        private static void Ball(Shape shape, Vector3 center, Vector3 radius) =>
            Sheet(shape, 8, 14, (u, v) =>
            {
                float elevation = Mathf.Lerp(90f, -90f, u) * Mathf.Deg2Rad, around = v * Mathf.PI * 2f;
                return center + Vector3.Scale(new Vector3(Mathf.Cos(elevation) * Mathf.Sin(around), Mathf.Sin(elevation),
                    Mathf.Cos(elevation) * Mathf.Cos(around)), radius);
            }, center);

        // Kubbeli silindir.
        private static void Capsule(Shape shape, Vector3 from, Vector3 to, float radius)
        {
            Pipe(shape, new[] { from, Vector3.Lerp(from, to, 0.5f), to }, radius, 14);
            Ball(shape, from, Vector3.one * radius);
            Ball(shape, to, Vector3.one * radius);
        }

        private Vector3 OnTorso(float degrees, float y, float lift)
        {
            float radius = 0.26f;
            for (int k = 0; k < 10; k++)
            {
                float hit = FishermanLook.Hit(torso, new Vector3(0f, y - k * 0.02f, 0f), FishermanLook.Radial(degrees), true);
                if (hit <= 0f) continue;
                radius = hit;
                break;
            }

            return new Vector3(0f, y, 0f) + FishermanLook.Radial(degrees) * (radius + lift);
        }

        // ---------------------------------------------------------------- Ekipman

        private void Hood(int color, int rim)
        {
            var center = new Vector3(0f, 1.62f, -0.008f);
            var radius = new Vector3(0.498f, 0.462f, 0.512f);
            Vector3 At(float elevation, float around)
            {
                float e = elevation * Mathf.Deg2Rad, a = around * Mathf.Deg2Rad;
                return center + Vector3.Scale(new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)), radius);
            }

            Shape hood = Add("Head", "head", color);
            Sheet(hood, 6, 40, (u, v) => At(Mathf.Lerp(90f, 30f, u), v * 360f), center);
            Sheet(hood, 9, 30, (u, v) => At(Mathf.Lerp(30f, -52f, u), Mathf.Lerp(64f, 296f, v)), center); // yüz açıklığı

            var edge = new List<Vector3>();
            for (int i = 0; i <= 8; i++) edge.Add(At(Mathf.Lerp(-52f, 30f, i / 8f), 296f));
            for (int i = 1; i <= 16; i++) edge.Add(At(30f, Mathf.Lerp(-64f, 64f, i / 16f)));
            for (int i = 1; i <= 8; i++) edge.Add(At(Mathf.Lerp(30f, -52f, i / 8f), 64f));
            Pipe(Add("Head", "head", rim), edge.ToArray(), 0.026f);
        }

        private void Mask(int frame, int strap)
        {
            const float rx = 0.30f, ry = 0.12f;
            var center = new Vector3(0f, 1.605f, 0.485f);
            Vector3 Edge(float angle, float depth)
            {
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                float x = Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.62f) * rx;
                float y = Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.62f) * ry;
                if (sin < 0f && Mathf.Abs(x) < 0.09f) y += (0.09f - Mathf.Abs(x)) * 0.55f; // burun girintisi
                return center + new Vector3(x, y, depth - x * x * 0.55f);
            }

            Shape rim = Add("Head", "head", frame);
            Pipe(rim, Enumerable.Range(0, 36).Select(i => Edge(i / 36f * Mathf.PI * 2f, 0f)).ToArray(), 0.030f, 8, true);
            Sheet(rim, 1, 36, (u, v) => Edge(v * Mathf.PI * 2f, -u * 0.09f), center - Vector3.forward * 0.05f);
            Sheet(Add("Head", "head", White, true), 1, 36,
                (u, v) => Vector3.Lerp(center + Vector3.forward * 0.012f, Edge(v * Mathf.PI * 2f, 0f), u), center - Vector3.forward);
            Sheet(Add("Head", "head", strap), 1, 40, (u, v) =>
            {
                float a = Mathf.Lerp(42f, 318f, v) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * 0.505f, 1.64f - u * 0.075f, Mathf.Cos(a) * 0.518f - 0.008f);
            }, new Vector3(0f, 1.6f, 0f));
        }

        private void Snorkel(int tube, int tip)
        {
            Pipe(Add("Head", "head", tube), new[]
            {
                new Vector3(0.10f, 1.40f, 0.49f), new Vector3(0.27f, 1.37f, 0.48f), new Vector3(0.43f, 1.43f, 0.35f),
                new Vector3(0.53f, 1.57f, 0.18f), new Vector3(0.55f, 1.80f, 0.08f), new Vector3(0.55f, 2.03f, 0.05f)
            }, 0.038f);
            Capsule(Add("Head", "head", tip), new Vector3(0.55f, 2.03f, 0.05f), new Vector3(0.55f, 2.14f, 0.05f), 0.046f);
            Ball(Add("Head", "head", Black), new Vector3(0.07f, 1.40f, 0.49f), new Vector3(0.06f, 0.04f, 0.04f));
        }

        private void Tank(int body, int band, int metal)
        {
            const float radius = 0.14f, low = 0.50f, high = 1.05f, z = -0.43f;
            Capsule(Add("Body", "chest", body), new Vector3(0f, low + radius, z), new Vector3(0f, high - radius, z), radius);
            foreach (float t in new[] { 0.28f, 0.72f })
            {
                float y = Mathf.Lerp(low, high, t);
                Pipe(Add("Body", "chest", band), new[] { new Vector3(0f, y - 0.028f, z), new Vector3(0f, y + 0.028f, z) }, radius + 0.008f, 14);
            }

            Shape valve = Add("Body", "chest", metal);
            Box(valve, new Vector3(0f, high + 0.03f, z), new Vector3(0.07f, 0.08f, 0.07f), Quaternion.identity);
            Box(valve, new Vector3(0f, high + 0.085f, z), new Vector3(0.15f, 0.035f, 0.035f), Quaternion.identity);
        }

        private void Straps(int color)
        {
            Shape straps = Add("Body", null, color);
            var inside = new Vector3(0f, 0.8f, 0f);
            foreach (float angle in new[] { -32f, 32f, 148f, 212f })
                Sheet(straps, 10, 1, (u, v) => OnTorso(angle + (v - 0.5f) * 11f, Mathf.Lerp(1.02f, 0.56f, u), 0.022f), inside);
            Sheet(straps, 1, 48, (u, v) => OnTorso(v * 360f, 0.62f + 0.06f * (0.5f - u), 0.026f), new Vector3(0f, 0.62f, 0f));
        }

        private void Belt(int belt, int weight)
        {
            Sheet(Add("Body", null, belt), 1, 48, (u, v) => OnTorso(v * 360f, 0.50f + 0.075f * (0.5f - u), 0.028f), new Vector3(0f, 0.5f, 0f));
            Shape blocks = Add("Body", null, weight);
            foreach (float angle in new[] { -70f, -28f, 28f, 70f })
                Box(blocks, OnTorso(angle, 0.50f, 0.05f), new Vector3(0.10f, 0.095f, 0.05f), Quaternion.Euler(0f, angle, 0f));
        }

        private void Fins(int pocket, int blade, int edge)
        {
            const float length = 0.42f, width = 0.20f;
            foreach (float side in new[] { -1f, 1f })
            {
                string part = side < 0f ? "LegLeft" : "LegRight";
                string bone = side < 0f ? "foot.l" : "foot.r";
                Quaternion turn = Quaternion.Euler(0f, side * 11f, 0f);
                var ankle = new Vector3(side * 0.17f, 0.055f, 0f);
                Vector3 P(float x, float y, float z) => ankle + turn * new Vector3(x, y, z);

                Box(Add(part, bone, pocket), P(0f, 0.03f, 0.08f), new Vector3(0.23f, 0.15f, 0.30f), turn);
                Shape web = Add(part, bone, blade);
                Shape ribs = Add(part, bone, edge);
                const int steps = 6;
                for (int i = 0; i < steps; i++)
                {
                    float a = i / (float)steps, b = (i + 1) / (float)steps;
                    float za = 0.2f + a * length, zb = 0.2f + b * length;
                    float wa = Mathf.Lerp(0.11f, width, Mathf.Pow(a, 0.8f)), wb = Mathf.Lerp(0.11f, width, Mathf.Pow(b, 0.8f));
                    float ya = Mathf.Lerp(0.01f, -0.035f, a), yb = Mathf.Lerp(0.01f, -0.035f, b);
                    float notch = i == steps - 1 ? 0.09f : 0f; // çatallı uç
                    Quad(web, P(-wa, ya, za), P(wa, ya, za), P(0f, yb, zb - notch), P(0f, yb, zb - notch), true);
                    Quad(web, P(-wa, ya, za), P(0f, yb, zb - notch), P(-wb, yb, zb), P(-wa, ya, za), true);
                    Quad(web, P(wa, ya, za), P(wb, yb, zb), P(0f, yb, zb - notch), P(wa, ya, za), true);
                    foreach (float e in new[] { -1f, 1f }) Pipe(ribs, new[] { P(e * wa, ya, za), P(e * wb, yb, zb) }, 0.022f, 6);
                }

                Pipe(ribs, new[] { P(0f, 0.04f, 0.2f), P(0f, -0.02f, 0.2f + length * 0.55f) }, 0.016f, 6);
            }
        }

        private void Computer(int body, int face)
        {
            Box(Add("ArmLeft", "lowerarm.l", body), new Vector3(-0.545f, 1.045f, 0f), new Vector3(0.09f, 0.05f, 0.12f), Quaternion.identity);
            Box(Add("ArmLeft", "lowerarm.l", face), new Vector3(-0.545f, 1.074f, 0f), new Vector3(0.062f, 0.012f, 0.085f), Quaternion.identity);
        }
    }
}
