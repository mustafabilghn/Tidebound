using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Sarı denizaltının low-poly modeli (burnu +Z, gövde ortası orijin). Aşamalar ayrı mesh'lerdir: gövde, cam kubbe,
    /// motor ve farlar; pervane ve far camları ayrıca üretilir. <see cref="Mark"/> ile ayrılan parçalar tersanedeki gibi
    /// teker teker yerine oturur (<see cref="PieceAssembly"/>). Renkler tek bir palet dokusundan gelir.
    /// </summary>
    internal static class SubmarineArt
    {
        /// <summary>Palet sütunları; 0. sütun (ten) bu modelde kullanılmaz.</summary>
        public static readonly Color[] Colors =
        {
            Color.clear,
            new Color(0.09f, 0.10f, 0.13f), // siyah
            new Color(0.11f, 0.19f, 0.34f), // lacivert
            new Color(0.98f, 0.74f, 0.11f), // sarı
            new Color(0.84f, 0.18f, 0.14f), // kırmızı
            new Color(0.94f, 0.95f, 0.96f), // beyaz
            new Color(0.70f, 0.76f, 0.81f), // gümüş
            new Color(0.38f, 0.43f, 0.50f), // gri
            new Color(0.90f, 0.68f, 0.26f), // pirinç
            new Color(0.07f, 0.20f, 0.25f), // kabin içi
            new Color(0.22f, 0.55f, 0.66f), // lumboz camı
            new Color(1.00f, 0.95f, 0.72f) // lamba
        };

        private const int Black = 1, Navy = 2, Yellow = 3, Red = 4, White = 5, Silver = 6, Grey = 7, Brass = 8, Cabin = 9, Window = 10,
            Lamp = 11;

        private const int Columns = 16;
        private const float Front = 1.0f;

        /// <summary>Boya, cam ve ışıyan yüzeyler ayrı alt mesh'lerdir.</summary>
        public const int Paint = 0, Glass = 1, Glow = 2;

        public sealed class Shape
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>() };
            private readonly List<int> marks = new List<int>();

            public List<Vector3> Vertices => vertices;
            public List<int> Triangles(int kind) => triangles[kind];

            public int Add(Vector3 point, int color)
            {
                vertices.Add(point);
                uv.Add(new Vector2((color + 0.5f) / Columns, Mathf.Clamp(0.45f + point.y * 0.18f, 0.02f, 0.98f)));
                return vertices.Count - 1;
            }

            /// <summary>Buraya kadar çizilenler tek bir parça sayılır.</summary>
            public void Mark()
            {
                if (vertices.Count > (marks.Count > 0 ? marks[marks.Count - 1] : 0)) marks.Add(vertices.Count);
            }

            public int[] Ends
            {
                get
                {
                    Mark();
                    return marks.ToArray();
                }
            }

            /// <summary>Mesh'in dolu alt parçaları; malzemeler bu sırayla verilir.</summary>
            public Material[] Materials(Material paint, Material glass, Material glow) =>
                new[] { paint, glass, glow }.Where((_, i) => triangles[i].Count > 0).ToArray();

            public Mesh ToMesh(string name, float scale = 1f, Vector3 offset = default)
            {
                var mesh = new Mesh { name = name };
                if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices.Select(v => (v + offset) * scale).ToList());
                mesh.SetUVs(0, uv);
                List<int>[] used = triangles.Where(t => t.Count > 0).ToArray();
                mesh.subMeshCount = used.Length;
                for (int i = 0; i < used.Length; i++) mesh.SetTriangles(used[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ---------------------------------------------------------------- Aşamalar

        private static float Radius(float z) => 1.25f * Super(z, -0.4f, 2.1f, 2.4f);

        /// <summary>Gövde: sarı kabuk, lacivert karın, kule, periskop, lumbozlar, kuyruk ve yüzgeçler.</summary>
        public static void Hull(Shape s)
        {
            // Kabuk arkadan öne dört dilimde, her dilim iki yarım.
            float[] cuts = { -2.2f, -1.4f, -0.6f, 0.2f, Front };
            for (int i = 0; i + 1 < cuts.Length; i++)
            foreach (float side in new[] { 0f, 180f })
            {
                Loft(s, Yellow, cuts[i], cuts[i + 1], 6, side, side + 180f, 24, z => Radius(z));
                s.Mark();
            }

            Loft(s, Navy, -2.15f, -0.55f, 9, 148f, 212f, 12, z => Radius(z) + 0.012f);
            s.Mark();
            Loft(s, Navy, -0.55f, Front - 0.02f, 9, 148f, 212f, 12, z => Radius(z) + 0.012f);
            s.Mark();

            // Kubbenin arkasındaki kabin duvarı ve gösterge paneli.
            float rf = Radius(Front);
            Sheet(s, Cabin, 2, 36, (u, v) => new Vector3(Mathf.Cos(v * Mathf.PI * 2f) * rf * u, Mathf.Sin(v * Mathf.PI * 2f) * rf * u, Front + 0.005f),
                new Vector3(0f, 0f, Front - 1f));
            s.Mark();
            Chin(s, new Vector3(0f, 0f, Front), rf + 0.01f, -38f, Yellow, Navy);
            s.Mark();
            Box(s, Grey, new Vector3(0f, -0.74f, Front + 0.22f), new Vector3(1.05f, 0.2f, 0.42f), Quaternion.identity);
            for (int i = -2; i <= 2; i++) Ball(s, i % 2 == 0 ? Red : Lamp, new Vector3(i * 0.17f, -0.63f, Front + 0.34f), Vector3.one * 0.04f);
            s.Mark();

            // Kuyruk konisi ve yüzgeçler.
            Sheet(s, Yellow, 4, 36, (u, v) =>
            {
                float r = Mathf.Lerp(Radius(-2.2f), 0.24f, u);
                float a = v * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, -2.2f - u * 0.7f);
            }, new Vector3(0f, 0f, -2.4f));
            s.Mark();
            foreach (float x in new[] { -1f, 1f })
            {
                Fin(s, Red, Navy, new Vector3(x * 0.55f, -0.1f, -1.7f), new Vector3(x * 1.55f, -0.1f, -2.35f), new Vector3(x * 1.5f, -0.1f, -2.75f),
                    new Vector3(x * 0.35f, -0.1f, -2.6f));
                s.Mark();
            }

            Fin(s, Red, Navy, new Vector3(0f, 0.55f, -1.9f), new Vector3(0f, 1.45f, -2.55f), new Vector3(0f, 1.4f, -2.95f), new Vector3(0f, 0.3f, -2.75f));
            s.Mark();

            // Kule, kapak, periskop.
            Can(s, Yellow, new Vector3(0f, 0.9f, -0.45f), new Vector3(0f, 1.72f, -0.45f), 0.5f, 24);
            s.Mark();
            Torus(s, Navy, new Vector3(0f, 1.72f, -0.45f), Vector3.up, 0.5f, 0.07f);
            s.Mark();
            Cap(s, Red, new Vector3(0f, 1.73f, -0.45f), new Vector3(0.36f, 0.36f, 0.18f), Vector3.up, 0f, 90f);
            Torus(s, Silver, new Vector3(0f, 1.95f, -0.45f), Vector3.up, 0.14f, 0.028f, 20);
            s.Mark();
            Tube(s, Silver, new[]
            {
                new Vector3(-0.28f, 1.7f, -0.6f), new Vector3(-0.28f, 2.35f, -0.6f), new Vector3(-0.28f, 2.47f, -0.52f), new Vector3(-0.28f, 2.47f, -0.34f)
            }, 0.065f);
            Porthole(s, new Vector3(-0.28f, 2.47f, -0.3f), Vector3.forward, 0.08f, Navy);
            s.Mark();

            foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1.3f, -0.55f, 0.25f })
            {
                Porthole(s, new Vector3(x * (Radius(z) + 0.01f), 0.1f, z), new Vector3(x, 0f, 0f), z < -1f ? 0.2f : 0.25f, Brass);
                s.Mark();
            }
        }

        /// <summary>Cam kubbe: lacivert çerçeve, pirinç perçinler, dümen ve cam.</summary>
        public static void Dome(Shape s)
        {
            float rf = Radius(Front);
            var center = new Vector3(0f, 0f, Front);
            Wheel(s, Head + new Vector3(0f, -0.62f, 0.55f));
            s.Mark();
            Torus(s, Navy, center, Vector3.forward, rf, 0.11f, 48);
            s.Mark();
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Ball(s, Brass, new Vector3(Mathf.Cos(a) * rf, Mathf.Sin(a) * rf, Front + 0.1f), Vector3.one * 0.04f);
                if (i % 7 == 6) s.Mark();
            }

            Cap(s, White, center, Vector3.one * (rf - 0.04f), Vector3.forward, 0f, 90f, Glass);
            s.Mark();
            foreach (float k in new[] { 0f, 1f })
                Tube(s, White, Enumerable.Range(0, 8).Select(i => center + OnSphere(Mathf.Lerp(38f, 62f, k), Mathf.Lerp(105f, 160f - k * 30f, i / 7f)) * (rf - 0.03f))
                    .ToArray(), 0.016f, 6);
            s.Mark();
        }

        /// <summary>Motor ve farlar: far yuvaları, zıpkın fırlatıcısı ve pervane koruması.</summary>
        public static void Engine(Shape s)
        {
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 at = LampAt(x), dir = LampDirection(x);
                Can(s, Navy, at - dir * LampRadius * 1.5f, at, LampRadius);
                Torus(s, Brass, at, dir, LampRadius, LampRadius * 0.22f, 20);
                s.Mark();
            }

            Vector3 spear = SpearAt, forward = Vector3.forward;
            Can(s, Black, spear - forward * 0.45f, spear + forward * 0.40f, 0.10f);
            Box(s, Navy, spear - forward * 0.1f + Vector3.up * 0.13f, new Vector3(0.09f, 0.14f, 0.34f), Quaternion.identity);
            s.Mark();
            Torus(s, Navy, spear + forward * 0.40f, forward, 0.10f, 0.03f, 16);
            Tube(s, Yellow, new[] { spear + forward * 0.3f, spear + forward * 0.75f }, 0.035f, 8);
            Cone(s, Silver, spear + forward * 0.72f, spear + forward * 1.05f, 0.09f);
            s.Mark();

            for (int quarter = 0; quarter < 4; quarter++)
            {
                Tube(s, Red, Enumerable.Range(0, 10).Select(i =>
                {
                    float a = (quarter + i / 9f) * Mathf.PI * 0.5f;
                    return PropellerAt + new Vector3(Mathf.Cos(a) * 0.76f, Mathf.Sin(a) * 0.76f, 0f);
                }).ToArray(), 0.065f, 8);
                s.Mark();
            }
        }

        /// <summary>Pervane; orijini göbeğidir, Z ekseninde döner.</summary>
        public static void Propeller(Shape s)
        {
            const float r = 0.68f;
            Can(s, Navy, Vector3.forward * 0.16f, -Vector3.forward * 0.12f, r * 0.2f);
            Cone(s, Navy, -Vector3.forward * 0.12f, -Vector3.forward * 0.34f, r * 0.2f);
            for (int k = 0; k < 4; k++)
            {
                Quaternion q = Quaternion.AngleAxis(k * 90f + 20f, Vector3.forward);
                Vector3 P(float x, float y) => q * new Vector3(x, y, x * 0.55f);
                Quad(s, Brass, P(-0.06f, r * 0.15f), P(0.06f, r * 0.15f), P(r * 0.34f, r * 0.72f), P(-r * 0.26f, r * 0.62f), true);
                Quad(s, Brass, P(-r * 0.26f, r * 0.62f), P(r * 0.34f, r * 0.72f), P(r * 0.14f, r * 0.98f), P(-r * 0.10f, r * 0.96f), true);
            }
        }

        /// <summary>İki farın camı (ışıyan yüzey).</summary>
        public static void Lenses(Shape s)
        {
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 dir = LampDirection(x);
                Cap(s, Lamp, LampAt(x) - dir * LampRadius * 0.15f, new Vector3(LampRadius * 0.9f, LampRadius * 0.9f, LampRadius * 0.55f), dir, 0f, 90f, Glow,
                    5, 18);
            }
        }

        // ---------------------------------------------------------------- Ölçüler

        public const float LampRadius = 0.19f;
        /// <summary>Pilotun baş ortası.</summary>
        public static readonly Vector3 Head = new Vector3(0f, 0.12f, Front + 0.3f);
        /// <summary>Oyuncu modelinin (ayak) yeri: baş ortası ayaktan bu kadar yukarıdadır.</summary>
        public static readonly Vector3 Seat = Head - new Vector3(0f, 1.377f, 0f);
        public static readonly Vector3 PropellerAt = new Vector3(0f, 0f, -3.08f);
        public static readonly Vector3 SpearAt = new Vector3(0f, -1.3f, 0.7f);

        public static Vector3 LampAt(float side) => new Vector3(side * 0.98f, -0.62f, Front + 0.3f);
        public static Vector3 LampDirection(float side) => new Vector3(side * 0.08f, -0.05f, 1f).normalized;

        /// <summary>Farlardan çıkan soluk ışık huzmeleri (iç içe üç koni); UV.y huzme boyunca 0'dan 1'e gider.</summary>
        public static Mesh Beams()
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            const int around = 28, along = 8;
            foreach (float side in new[] { -1f, 1f })
            foreach ((float reach, float wide) in new[] { (6.5f, 1.55f), (5.4f, 1.05f), (4.4f, 0.6f) })
            {
                Quaternion q = Quaternion.LookRotation(LampDirection(side));
                Vector3 from = LampAt(side) + LampDirection(side) * LampRadius * 0.5f;
                int start = vertices.Count;
                for (int i = 0; i <= along; i++)
                for (int j = 0; j <= around; j++)
                {
                    float t = i / (float)along, a = j / (float)around * Mathf.PI * 2f, r = Mathf.Lerp(LampRadius * 0.8f, wide, t);
                    vertices.Add(from + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, t * reach));
                    uv.Add(new Vector2(0.5f, t));
                }

                for (int i = 0; i < along; i++)
                for (int j = 0; j < around; j++)
                {
                    int a = start + i * (around + 1) + j, b = a + 1, c = a + around + 2, d = a + around + 1;
                    triangles.AddRange(new[] { a, b, c, a, c, d });
                }
            }

            var mesh = new Mesh { name = "SubBeams" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------------- Geometri

        private static float Super(float z, float center, float half, float n) =>
            Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(z - center) / half, n)), 1f / n);

        private static void Quad(Shape s, int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool twoSided = false, int kind = Paint)
        {
            void One(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
            {
                int start = s.Add(p0, color);
                s.Add(p1, color);
                s.Add(p2, color);
                s.Add(p3, color);
                s.Triangles(kind).AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            One(a, b, c, d);
            if (twoSided) One(a, d, c, b);
        }

        private static void Box(Shape s, int color, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(s, color, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
            Quad(s, color, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
            Quad(s, color, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
            Quad(s, color, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
            Quad(s, color, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));
            Quad(s, color, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
        }

        private static void Tube(Shape s, int color, Vector3[] path, float radius, int sides = 10, bool closed = false)
        {
            int n = path.Length, start = s.Vertices.Count;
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
                    s.Add(path[i] + (normal * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius, color);
                }
            }

            for (int i = 0; i < (closed ? n : n - 1); i++)
            for (int j = 0; j < sides; j++)
            {
                int a = start + i * sides + j, b = start + i * sides + (j + 1) % sides;
                int c = start + (i + 1) % n * sides + (j + 1) % sides, d = start + (i + 1) % n * sides + j;
                s.Triangles(Paint).AddRange(new[] { a, b, c, a, c, d });
            }
        }

        private static void Torus(Shape s, int color, Vector3 center, Vector3 axis, float radius, float thick, int n = 36)
        {
            Quaternion r = Quaternion.LookRotation(axis, Mathf.Abs(axis.normalized.y) > 0.95f ? Vector3.forward : Vector3.up);
            Tube(s, color, Enumerable.Range(0, n).Select(i =>
            {
                float a = i / (float)n * Mathf.PI * 2f;
                return center + r * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            }).ToArray(), thick, 8, true);
        }

        /// <summary>Izgara yüzey: point(satır, sütun) 0..1. Üçgenler "inside" noktasından dışa bakar.</summary>
        private static void Sheet(Shape s, int color, int rows, int columns, System.Func<float, float, Vector3> point, Vector3 inside, int kind = Paint)
        {
            int start = s.Vertices.Count;
            for (int i = 0; i <= rows; i++)
            for (int j = 0; j <= columns; j++)
                s.Add(point(i / (float)rows, j / (float)columns), color);

            for (int i = 0; i < rows; i++)
            for (int j = 0; j < columns; j++)
            {
                int a = start + i * (columns + 1) + j, b = a + 1, d = a + columns + 1, c = d + 1;
                foreach (int[] triangle in new[] { new[] { a, b, c }, new[] { a, c, d } })
                {
                    Vector3 p0 = s.Vertices[triangle[0]], p1 = s.Vertices[triangle[1]], p2 = s.Vertices[triangle[2]];
                    bool outward = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f - inside) >= 0f;
                    s.Triangles(kind).AddRange(outward ? triangle : new[] { triangle[0], triangle[2], triangle[1] });
                }
            }
        }

        private static Vector3 OnSphere(float polar, float round) => new Vector3(Mathf.Sin(polar * Mathf.Deg2Rad) * Mathf.Cos(round * Mathf.Deg2Rad),
            Mathf.Sin(polar * Mathf.Deg2Rad) * Mathf.Sin(round * Mathf.Deg2Rad), Mathf.Cos(polar * Mathf.Deg2Rad));

        // Küre parçası: eksen etrafında polar0..polar1.
        private static void Cap(Shape s, int color, Vector3 center, Vector3 radius, Vector3 axis, float polar0, float polar1, int kind = Paint,
            int rows = 12, int columns = 36)
        {
            Quaternion r = Quaternion.FromToRotation(Vector3.forward, axis);
            Sheet(s, color, rows, columns, (u, v) => center + r * Vector3.Scale(OnSphere(Mathf.Lerp(polar0, polar1, u), v * 360f), radius), center, kind);
        }

        private static void Ball(Shape s, int color, Vector3 center, Vector3 radius) =>
            Cap(s, color, center, radius, Vector3.forward, 0f, 180f, Paint, 6, 10);

        private static void Can(Shape s, int color, Vector3 a, Vector3 b, float radius, int sides = 16)
        {
            Tube(s, color, new[] { a, Vector3.Lerp(a, b, 0.5f), b }, radius, sides);
            Vector3 axis = (b - a).normalized;
            foreach ((Vector3 at, Vector3 n) in new[] { (a, -axis), (b, axis) })
            {
                Quaternion q = Quaternion.FromToRotation(Vector3.forward, n);
                Sheet(s, color, 1, sides,
                    (u, v) => at + q * new Vector3(Mathf.Cos(v * Mathf.PI * 2f) * radius * u, Mathf.Sin(v * Mathf.PI * 2f) * radius * u, 0f), at - n);
            }
        }

        private static void Cone(Shape s, int color, Vector3 a, Vector3 b, float radius)
        {
            Quaternion q = Quaternion.FromToRotation(Vector3.forward, (b - a).normalized);
            Sheet(s, color, 1, 12,
                (u, v) => Vector3.Lerp(a, b, u) + q * new Vector3(Mathf.Cos(v * Mathf.PI * 2f), Mathf.Sin(v * Mathf.PI * 2f), 0f) * radius * (1f - u),
                a - (b - a) * 0.01f);
        }

        private static void Porthole(Shape s, Vector3 at, Vector3 n, float r, int rim)
        {
            n.Normalize();
            Quaternion q = Quaternion.LookRotation(n, Vector3.up);
            Sheet(s, Window, 1, 24, (u, v) => at + n * 0.02f + q * new Vector3(Mathf.Cos(v * Mathf.PI * 2f) * r * u, Mathf.Sin(v * Mathf.PI * 2f) * r * u, 0f),
                at - n);
            Torus(s, rim, at + n * 0.02f, n, r, r * 0.22f, 24);
            Tube(s, White, Enumerable.Range(0, 6).Select(i =>
            {
                float a = Mathf.Lerp(100f, 165f, i / 5f) * Mathf.Deg2Rad;
                return at + n * 0.035f + q * new Vector3(-Mathf.Cos(a) * r * 0.62f, Mathf.Sin(a) * r * 0.62f, 0f);
            }).ToArray(), r * 0.06f, 6);
        }

        private static void Fin(Shape s, int color, int edge, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Quad(s, color, a, b, c, d, true);
            Tube(s, edge, new[] { a, b, c, d }, 0.035f, 8, true);
        }

        private static void Wheel(Shape s, Vector3 c)
        {
            Vector3 n = new Vector3(0f, 0.35f, -1f).normalized;
            Torus(s, Brass, c, n, 0.20f, 0.026f, 24);
            Quaternion q = Quaternion.LookRotation(n);
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = Quaternion.AngleAxis(k * 60f, n) * (q * Vector3.right) * 0.24f;
                Tube(s, Brass, new[] { c - a, c + a }, 0.016f, 6);
            }

            Tube(s, Black, new[] { c, c - n * 0.28f }, 0.035f, 8);
        }

        private static void Loft(Shape s, int color, float z0, float z1, int rows, float a0, float a1, int columns, System.Func<float, float> radius) =>
            Sheet(s, color, rows, columns, (u, v) =>
            {
                float z = Mathf.Lerp(z0, z1, u), a = Mathf.Lerp(a0, a1, v) * Mathf.Deg2Rad, r = radius(z);
                return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, z);
            }, new Vector3(0f, 0f, (z0 + z1) * 0.5f));

        // Kubbenin altındaki sarı çene: pilotun gövdesini örter.
        private static void Chin(Shape s, Vector3 c, float r, float elevation, int color, int rim)
        {
            Vector3 At(float el, float az)
            {
                float e = el * Mathf.Deg2Rad, a = az * Mathf.Deg2Rad;
                return c + new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)) * r;
            }

            Sheet(s, color, 8, 32, (u, v) => At(Mathf.Lerp(-90f, elevation, u), Mathf.Lerp(-90f, 90f, v)), c);
            Tube(s, rim, Enumerable.Range(0, 25).Select(i => At(elevation, Mathf.Lerp(-90f, 90f, i / 24f))).ToArray(), 0.055f, 8);
        }
    }
}
