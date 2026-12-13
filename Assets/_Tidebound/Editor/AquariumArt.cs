using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Akvaryumun low-poly parçaları: salon, havuz, tüneli, tanklar, süs mercanlar ve her türün modeli.
    /// Önizleme taslaklarından taşındı; yerel eksenleri salonun ortasıdır (+Z arka duvar, -Z giriş).
    /// Bir parça <see cref="Begin"/> ile başlar, çizim yapılır, sonra <see cref="Kit"/> alınır.
    /// </summary>
    internal sealed partial class AquariumArt
    {
        // Salon (salonun merkezine göre; y mutlak).
        public const float HX = 14.0f, HZ = 9.5f, EAVE = 4.8f, RIDGE = 8.0f;
        /// <summary>Salonun dışındaki şeylerin (kulübe, çiçeklik, kapı önü) eski yerlerine göre ön duvardan uzaklığı: duvar ne kadar öne gittiyse onlar da o kadar gider.</summary>
        public const float Out = HZ - 7.0f;
        /// <summary>Çatı direklerinin x'leri (9 direk, eşit aralık).</summary>
        public static readonly float[] PostX = { -13.6f, -10.2f, -6.8f, -3.4f, 0f, 3.4f, 6.8f, 10.2f, 13.6f };
        /// <summary>Ön şerit (resif yatağı ile ön duvar arası) ziyaretçi ve oyuncu yolu: z.</summary>
        public const float FrontLane = -7.9f;
        /// <summary>Yan koridorların x'i: yatağa yaslı bank ile duvardaki bank arası.</summary>
        public const float SideLane = 11.7f;
        /// <summary>Tankların önündeki geçidin ortası (z): pad'ler ve ziyaretçilerin durduğu yer.</summary>
        public const float AisleZ = -2.1f;
        /// <summary>Tankların arkasındaki yükseltilmiş ahşap güverte: yüksekliği ve ön kenarının z'si. Havuz, köşe tankları ve tünel bunun üstündedir.</summary>
        public const float DeckH = 0.56f, DeckZ = 1.5f;
        /// <summary>Tankların arasındaki üç basamaklı merdivenlerin uzunluğu (z) ve genişliği (x).</summary>
        public const float GapStairRun = 1.2f, GapStairWidth = 1.2f;
        /// <summary>Adanın üstü.</summary>
        public const float F = 1.1f;
        /// <summary>Salonun zemin üstü (oyuncunun ayağı bu yüksekliktedir).</summary>
        public const float FL = 1.16f;
        // Havuz.
        public const float PX = 6.9f, PZ = 3.0f, PH = 3.3f;
        /// <summary>Havuzun salon içindeki yeri (z): arka duvara yaslı, tanklar önünde.</summary>
        public const float PoolZ = 6.0f;
        /// <summary>Havuz tabanının üstü: su buradan başlar.</summary>
        public const float SY = FL + 0.5f;
        // Tanklar: yerleri, boyları.
        public static readonly float[] TankX = { -9.9f, -4.95f, 0f, 4.95f, 9.9f };
        // Salon susleri (salon merkezine gore x, z): cicekli saksilar, buyuk bitkiler. Yurume engelleri de bunlardan uretilir.
        public static readonly Vector2[] PlanterSpots =
        {
            new Vector2(-13.2f, -8.3f), new Vector2(13.2f, -8.3f), new Vector2(-13.2f, -1.7f), new Vector2(13.2f, -1.7f)
        };
        public static readonly Vector2[] PalmSpots =
        {
            new Vector2(-9.6f, -9.0f), new Vector2(9.6f, -9.0f), new Vector2(-5.4f, -9.0f), new Vector2(5.4f, -9.0f)
        };
        /// <summary>Güvertenin üstündeki küçük palmiyeler (tünel merdivenleri ile köşe tankları arası).</summary>
        public static readonly Vector2[] SmallPalmSpots = { new Vector2(-9.3f, 8.9f), new Vector2(9.3f, 8.9f) };
        /// <summary>
        /// Bank çiftleri (salon merkezine göre x, z, yön): her yanda duvara yaslı bir bank, karşısında resif yatağının ucuna yaslı ikincisi;
        /// arası geniş, aralarından yürünür. Bankların hepsi sahnede ayrı nesnedir, istenen yere taşınır.
        /// </summary>
        public static readonly Vector3[] BenchSpots =
        {
            new Vector3(-13.45f, -4.7f, -90f), new Vector3(-10.0f, -4.7f, 90f), new Vector3(13.45f, -4.7f, 90f), new Vector3(10.0f, -4.7f, -90f)
        };
        /// <summary>Fıçılar (salon merkezine göre x, z): sol ve sağ duvar dibinde, tank sırasının yanında.</summary>
        public static readonly Vector2[] BarrelSpots =
        {
            new Vector2(-13.0f, 0.1f), new Vector2(-12.35f, 0.9f), new Vector2(13.0f, 0.1f)
        };
        /// <summary>Tünel ağızlarındaki ahşap merdivenin dış ucu (x): kemer, korkuluk ve çiçekler burada durur.</summary>
        public const float StairFoot = 10.5f, StairFlat = 8.4f;

        // Alçak cam tanklar: salonun ortasında, havuzun önünde tek sıra. Kaideleri salonla gelir, tank kaidenin üstüne oturur.
        public const float TankW = 3.2f, TankH = 1.5f, TankD = 1.8f;
        public const float Plinth = 0.55f;
        public const float TankBaseY = FL + Plinth, TankZ = 0.5f;
        // Arka köşelerdeki iki geniş süs tankı (güvertenin üstünde, kaidelerinde).
        public static readonly Vector2[] CornerTanks = { new Vector2(-12.0f, 8.3f), new Vector2(12.0f, 8.3f) };
        public const float CornerW = 3.0f, CornerD = 1.7f, CornerH = 2.3f;
        // Girişteki kalın resif yatağı: ortada kum ve mercan, iki ucunda küçük havuz, çevresinde korkuluk.
        public const float BedZ = -4.7f, BedHalfX = 9.4f, BedDepth = 2.4f;

        private static readonly string[] Waters = { "Water", "WaterWarm", "Water", "WaterNight", "WaterDeep" };

        private readonly AquariumPalette a;
        private MeshKit kit;

        public AquariumArt(AquariumPalette palette)
        {
            a = palette;
        }

        public MeshKit Kit => kit;

        private List<int> marks = new List<int>();
        private readonly Dictionary<string, (MeshKit kit, List<int> marks)> groups = new Dictionary<string, (MeshKit, List<int>)>();
        private int pieceSize = int.MaxValue;

        /// <summary>Şu an çizilen grubun adı.</summary>
        public string Current { get; private set; } = "";
        /// <summary>Büyük akvaryumun grupları (her biri ayrı mesh).</summary>
        public IEnumerable<(string name, MeshKit kit)> Groups => groups.Select(g => (g.Key, g.Value.kit));
        public MeshKit Group(string name) => groups[name].kit;

        public MeshKit Begin()
        {
            kit = new MeshKit();
            marks = new List<int>();
            groups.Clear();
            Current = "";
            pieceSize = int.MaxValue;
            return kit;
        }

        /// <summary>Çizime bu grupta devam eder; yapım animasyonunda bir parça yaklaşık <paramref name="size"/> köşedir.</summary>
        public void Use(string name, int size)
        {
            if (kit != null) Seal();
            if (!groups.TryGetValue(name, out var found)) groups[name] = found = (new MeshKit(), new List<int>());
            kit = found.kit;
            marks = found.marks;
            Current = name;
            pieceSize = size;
        }

        /// <summary>Verilen grubun parça sınırları.</summary>
        public int[] EndsOf(string name)
        {
            Use(name, int.MaxValue);
            return Ends;
        }

        private void Piece()
        {
            if (kit.VertexCount - (marks.Count > 0 ? marks[marks.Count - 1] : 0) >= pieceSize) Seal();
        }

        /// <summary>Parçaların bittiği köşe numaraları (yapım sırasıyla); yapım animasyonu parçaları tek tek getirir.</summary>
        public int[] Ends
        {
            get
            {
                Seal();
                return marks.ToArray();
            }
        }

        // Buraya kadar çizilenler tek bir parça sayılır.
        private void Seal()
        {
            if (kit.VertexCount > (marks.Count > 0 ? marks[marks.Count - 1] : 0)) marks.Add(kit.VertexCount);
        }

        // ---------------------------------------------------------------- İlkel parçalar

        private static Vector3 P3(float x, float y, float z) => new Vector3(x, y, z);
        private static Quaternion Yaw(float d) => Quaternion.Euler(0f, d, 0f);

        private void Tri(string m, Vector3 inside, Vector3 p, Vector3 q, Vector3 r) => kit.Triangle(a[m], inside, p, q, r);
        private void Sheet(string m, Vector3 p, Vector3 q, Vector3 r) => kit.Sheet(a[m], p, q, r);
        private void Quad(string m, Vector3 p, Vector3 q, Vector3 r, Vector3 s) { Sheet(m, p, q, r); Sheet(m, p, r, s); }
        private void Box(string m, Vector3 c, Vector3 s) { Piece(); kit.Box(a[m], c, s); }
        private void BoxR(string m, Vector3 c, Vector3 s, Quaternion r) { Piece(); kit.Box(a[m], c, s, r); }
        private void BoxB(string m, Vector3 bottom, Vector3 s) => Box(m, bottom + P3(0f, s.y * 0.5f, 0f), s);
        private void Beam(string m, Vector3 p, Vector3 q, float t) { Piece(); kit.Beam(a[m], p, q, t); }

        private void Cone(string m, Vector3 at, float r0, float r1, float h, int sides = 8, string cap = null)
        {
            Piece();
            kit.Frustum(a[m], at, r0, r1, h, sides, Quaternion.identity, cap == null ? null : a[cap]);
        }

        private void Ball(string m, Vector3 c, float r, int seed = 0, float jitter = 0f) { Piece(); kit.Ball(a[m], c, Vector3.one * r, jitter, seed); }

        private void BallS(string m, Vector3 c, Vector3 r, int seed = 0, float jitter = 0f) { Piece(); kit.Ball(a[m], c, r, jitter, seed); }

        /// <summary>Dönmüş gövde: yirmi yüzlüyü yöne göre çevirir.</summary>
        private void BQ(Quaternion q, string m, Vector3 c, Vector3 r, int seed = 0, float jitter = 0f)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] v =
            {
                P3(-1, t, 0), P3(1, t, 0), P3(-1, -t, 0), P3(1, -t, 0), P3(0, -1, t), P3(0, 1, t), P3(0, -1, -t), P3(0, 1, -t),
                P3(t, 0, -1), P3(t, 0, 1), P3(-t, 0, -1), P3(-t, 0, 1)
            };
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            var random = new System.Random(seed);
            for (int i = 0; i < v.Length; i++)
            {
                float scale = 1f + ((float)random.NextDouble() - 0.5f) * 2f * jitter;
                v[i] = c + q * Vector3.Scale(v[i].normalized * scale, r);
            }

            for (int i = 0; i < f.Length; i += 3) Tri(m, c, v[f[i]], v[f[i + 1]], v[f[i + 2]]);
        }

        /// <summary>
        /// Halka halka gövde: her halka bir merkez ile iki yarıçaptır (Z boyunca uzanan gövdeler için). Yılan, yunus gibi
        /// yumuşak, uzun şekiller topları üst üste dizmekten çok daha düzgün durur.
        /// </summary>
        private void Tube(Func<int, string> mat, Vector3[] c, float[] rx, float[] ry, int sides = 7)
        {
            int n = c.Length;
            Vector3 Ring(int i, int j)
            {
                float t = j * Mathf.PI * 2f / sides;
                return c[i] + P3(Mathf.Cos(t) * rx[i], Mathf.Sin(t) * ry[i], 0f);
            }

            for (int i = 0; i < n - 1; i++)
            {
                string m = mat(i);
                Vector3 inside = (c[i] + c[i + 1]) * 0.5f;
                for (int j = 0; j < sides; j++)
                {
                    Vector3 p0 = Ring(i, j), p1 = Ring(i, j + 1), q0 = Ring(i + 1, j), q1 = Ring(i + 1, j + 1);
                    Tri(m, inside, p0, p1, q1);
                    Tri(m, inside, p0, q1, q0);
                }
            }

            for (int j = 0; j < sides; j++)
            {
                Tri(mat(0), c[1], Ring(0, j), Ring(0, j + 1), c[0]);
                Tri(mat(n - 2), c[n - 2], Ring(n - 1, j), Ring(n - 1, j + 1), c[n - 1]);
            }
        }

        /// <summary>Kubbe: tepeden kenara halkalar, dışa kıvrılan bir dudak ve altı kapatan içbükey taban.</summary>
        private void Dome(string m, string lip, Vector3 at, float radius, float height, int rings, int sides)
        {
            var r = new List<float>();
            var y = new List<float>();
            for (int k = 0; k <= rings; k++)
            {
                float th = k / (float)rings * Mathf.PI * 0.5f;
                r.Add(radius * Mathf.Sin(th));
                y.Add(height * Mathf.Cos(th));
            }

            r.Add(radius * 1.05f); y.Add(-height * 0.2f);
            r.Add(radius * 0.88f); y.Add(-height * 0.14f);
            Vector3 inside = at + P3(0f, height * 0.45f, 0f);
            Vector3 Pt(int k, int j)
            {
                float t = j * Mathf.PI * 2f / sides;
                return at + P3(Mathf.Cos(t) * r[k], y[k], Mathf.Sin(t) * r[k]);
            }

            for (int k = 0; k < r.Count - 1; k++)
            {
                string mat = k >= rings ? lip : m;
                for (int j = 0; j < sides; j++)
                {
                    Tri(mat, inside, Pt(k, j), Pt(k + 1, j), Pt(k + 1, j + 1));
                    Tri(mat, inside, Pt(k, j), Pt(k + 1, j + 1), Pt(k, j + 1));
                }
            }

            Vector3 under = at + P3(0f, height * 0.25f, 0f);
            for (int j = 0; j < sides; j++) Tri(m, inside, Pt(r.Count - 1, j), Pt(r.Count - 1, j + 1), under);
        }

        // ---------------------------------------------------------------- Mercan, bitki, süs

        public void SmallFish(string body, string fin, Vector3 at, float len, float yaw)
        {
            Quaternion q = Yaw(yaw);
            Vector3 W(float x, float y, float z) => at + q * P3(x, y, z) * len;
            BQ(q, body, at, P3(0.11f, 0.17f, 0.5f) * len, 3, 0.08f);
            Vector3 tail = W(0f, 0f, -0.45f);
            Tri(fin, W(0f, 0f, 0f), tail, W(0f, 0.28f, -0.78f), W(0f, -0.28f, -0.78f));
            Tri(fin, W(0f, -0.3f, 0f), W(0f, 0.15f, 0.05f), W(0f, 0.36f, -0.2f), W(0f, 0.15f, -0.2f));
            Ball("Navy", W(0.1f, 0.05f, 0.36f), 0.03f * len, 1);
        }

        public void CoralBranch(string m, Vector3 at, float h, int seed, float spread = 1f)
        {
            var r = new System.Random(seed);
            Cone(m, at, 0.09f * h, 0.06f * h, h * 0.45f, 6);
            Vector3 top = at + P3(0f, h * 0.45f, 0f);
            int n = 3 + r.Next(2);
            for (int i = 0; i < n; i++)
            {
                float angle = (i / (float)n + (float)r.NextDouble() * 0.12f) * Mathf.PI * 2f;
                Vector3 dir = P3(Mathf.Cos(angle) * 0.55f * spread, 1f, Mathf.Sin(angle) * 0.55f * spread).normalized;
                Vector3 tip = top + dir * h * 0.6f;
                Beam(m, top, tip, 0.07f * h);
                Ball(m, tip, 0.065f * h, seed + i, 0.1f);
                if (i % 2 != 0) continue;
                Vector3 tip2 = tip + P3(Mathf.Cos(angle + 1f) * 0.2f, 0.7f, Mathf.Sin(angle + 1f) * 0.2f).normalized * h * 0.3f;
                Beam(m, tip, tip2, 0.05f * h);
                Ball(m, tip2, 0.05f * h, seed + 9 + i, 0.1f);
            }
        }

        public void BrainCoral(string m, string line, Vector3 at, float r, int seed)
        {
            BallS(m, at + P3(0f, r * 0.45f, 0f), P3(r, r * 0.62f, r), seed, 0.12f);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 1.57f + seed;
                Beam(line, at + P3(Mathf.Cos(angle) * r * 0.6f, r * 0.9f, Mathf.Sin(angle) * r * 0.6f),
                    at + P3(Mathf.Cos(angle + 0.9f) * r * 0.55f, r * 0.95f, Mathf.Sin(angle + 0.9f) * r * 0.55f), r * 0.08f);
            }
        }

        public void TubeCoral(string m, Vector3 at, float h, int seed)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 1.26f;
                float d = i == 0 ? 0f : 0.16f * h;
                float height = h * (0.55f + (float)r.NextDouble() * 0.45f);
                Cone(m, at + P3(Mathf.Cos(angle) * d, 0f, Mathf.Sin(angle) * d), 0.07f * h, 0.085f * h, height, 7, "Navy");
            }
        }

        public void FanCoral(string m, Vector3 at, float s, float yaw)
        {
            Quaternion q = Yaw(yaw);
            Vector3 W(float x, float y) => at + q * P3(x * s, y * s, 0f);
            Beam("WoodDark", W(0f, 0f), W(0f, 0.25f), 0.05f * s);
            for (int i = 0; i < 6; i++)
            {
                float angle = Mathf.Lerp(-1.15f, 1.15f, i / 5f);
                Sheet(m, W(0f, 0.25f), W(Mathf.Sin(angle) * 0.95f, 0.25f + Mathf.Cos(angle) * 0.95f),
                    W(Mathf.Sin(angle + 0.4f) * 0.95f, 0.25f + Mathf.Cos(angle + 0.4f) * 0.95f));
            }
        }

        public void Kelp(string m, Vector3 at, float h, int seed)
        {
            var r = new System.Random(seed);
            Vector3 p = at;
            float phase = (float)r.NextDouble() * 6f;
            int segments = Mathf.Max(3, (int)(h / 0.45f));
            for (int i = 0; i < segments; i++)
            {
                Vector3 next = p + P3(Mathf.Sin(phase + i * 0.9f) * 0.14f, h / segments, Mathf.Cos(phase + i * 0.7f) * 0.1f);
                Beam(m, p, next, 0.13f * (1f - i / (float)segments * 0.6f));
                p = next;
            }

            Ball(m, p, 0.1f, seed, 0.1f);
        }

        public void Anemone(Vector3 at, float s)
        {
            Cone("Cream", at, 0.14f * s, 0.11f * s, 0.18f * s, 7);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 0.7f;
                Beam("Anemone", at + P3(0f, 0.17f * s, 0f),
                    at + P3(Mathf.Cos(angle) * 0.2f * s, 0.4f * s, Mathf.Sin(angle) * 0.2f * s), 0.035f * s);
            }
        }

        public void Rock(Vector3 at, Vector3 r, int seed, bool dark = false) =>
            BallS(dark ? "RockDark" : "RockLight", at + P3(0f, r.y * 0.55f, 0f), r, seed, 0.22f);

        public void Chest(Vector3 at, float yaw)
        {
            Quaternion q = Yaw(yaw);
            BoxR("Teak", at + q * P3(0f, 0.18f, 0f), P3(0.6f, 0.32f, 0.4f), q);
            BoxR("Brass", at + q * P3(0f, 0.2f, 0f), P3(0.63f, 0.06f, 0.43f), q);
            BoxR("Gold", at + q * P3(0f, 0.38f, 0f), P3(0.5f, 0.1f, 0.32f), q);
            BoxR("Teak", at + q * P3(0f, 0.43f, -0.1f), P3(0.6f, 0.12f, 0.2f), q * Quaternion.Euler(-25f, 0f, 0f));
        }

        public void Bubbles(Vector3 at, float h, int seed)
        {
            var r = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Ball("Bubble", at + P3((float)(r.NextDouble() - 0.5) * 0.25f, t * h, (float)(r.NextDouble() - 0.5) * 0.25f),
                    0.05f + t * 0.06f, i);
            }
        }

        public void Jelly(Vector3 at, float s)
        {
            BallS("Jelly", at, P3(0.2f, 0.14f, 0.2f) * s, 5, 0.05f);
            for (int i = 0; i < 4; i++)
                Beam("Jelly", at + P3(-0.1f + i * 0.07f, -0.05f * s, 0.02f), at + P3(-0.12f + i * 0.08f, -0.34f * s, 0.03f), 0.015f * s);
        }

        public void Reef(Vector3 c, float r, int seed, float scale = 1f)
        {
            var rnd = new System.Random(seed);
            string[] colors = { "Coral", "Pink", "Orange", "Purple", "Yellow", "Lilac" };
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                float angle = i / (float)n * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.5f;
                float d = r * (0.35f + (float)rnd.NextDouble() * 0.65f);
                Vector3 pos = c + P3(Mathf.Cos(angle) * d, 0f, Mathf.Sin(angle) * d);
                string m = colors[(i + seed) % colors.Length];
                switch ((i + seed) % 4)
                {
                    case 0: CoralBranch(m, pos, 0.9f * scale, seed + i); break;
                    case 1: BrainCoral(m, "CoralDark", pos, 0.38f * scale, seed + i); break;
                    case 2: TubeCoral(m, pos, 0.8f * scale, seed + i); break;
                    default: FanCoral(m, pos, 0.7f * scale, angle * 57f); break;
                }
            }

            Anemone(c + P3(r * 0.2f, 0f, -r * 0.15f), 1.5f * scale);
            Rock(c + P3(-r * 0.1f, 0f, r * 0.1f), P3(0.5f, 0.45f, 0.45f) * scale, seed, seed % 2 == 0);
        }

        // ---------------------------------------------------------------- Yaratıklar (baş +Z, merkez orijin)

        private Vector3 Wq(Vector3 at, Quaternion q, float x, float y, float z) => at + q * P3(x, y, z);

        public void Squid(string m, string fin, Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, m, Wq(at, q, 0f, 0f, -0.1f * len), P3(0.14f, 0.14f, 0.45f) * len, 3, 0.05f);
            Ball(m, Wq(at, q, 0f, 0f, 0.38f * len), 0.12f * len, 2, 0.05f);
            Tri(fin, at, Wq(at, q, 0f, 0f, -0.6f * len), Wq(at, q, 0.34f * len, 0f, -0.3f * len), Wq(at, q, 0f, 0f, -0.2f * len));
            Tri(fin, at, Wq(at, q, 0f, 0f, -0.6f * len), Wq(at, q, -0.34f * len, 0f, -0.3f * len), Wq(at, q, 0f, 0f, -0.2f * len));
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.047f;
                Beam(m, Wq(at, q, 0f, 0f, 0.46f * len),
                    Wq(at, q, Mathf.Cos(angle) * 0.1f * len, Mathf.Sin(angle) * 0.1f * len, 0.95f * len), 0.03f * len + 0.01f);
            }

            Ball("Navy", Wq(at, q, 0.1f * len, 0.04f * len, 0.4f * len), 0.03f * len + 0.01f, 1);
        }

        public void Octopus(Vector3 at, float s)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Purple", Wq(at, q, 0f, 0.3f * s, 0f), P3(0.2f, 0.22f, 0.2f) * s, 4, 0.06f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 0.785f;
                Vector3 p0 = Wq(at, q, Mathf.Cos(angle) * 0.12f * s, 0.15f * s, Mathf.Sin(angle) * 0.12f * s);
                Vector3 p1 = Wq(at, q, Mathf.Cos(angle) * 0.32f * s, 0.07f * s, Mathf.Sin(angle) * 0.32f * s);
                Vector3 p2 = Wq(at, q, Mathf.Cos(angle + 0.4f) * 0.5f * s, 0.02f * s, Mathf.Sin(angle + 0.4f) * 0.5f * s);
                Beam("Purple", p0, p1, 0.06f * s);
                Beam("Purple", p1, p2, 0.04f * s);
            }

            Ball("White", Wq(at, q, 0.1f * s, 0.34f * s, 0.14f * s), 0.04f * s, 1);
            Ball("White", Wq(at, q, -0.1f * s, 0.34f * s, 0.14f * s), 0.04f * s, 1);
        }

        public void Crab(string m, Vector3 at, float s)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, m, Wq(at, q, 0f, 0.1f * s, 0f), P3(0.2f, 0.09f, 0.15f) * s, 3, 0.05f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Beam(m, Wq(at, q, sx * 0.17f * s, 0.12f * s, 0.08f * s), Wq(at, q, sx * 0.3f * s, 0.18f * s, 0.26f * s), 0.05f * s);
                Ball(m, Wq(at, q, sx * 0.3f * s, 0.19f * s, 0.3f * s), 0.09f * s, 2, 0.1f);
                for (int k = 0; k < 3; k++)
                    Beam(m, Wq(at, q, sx * 0.18f * s, 0.08f * s, (-0.05f - k * 0.07f) * s),
                        Wq(at, q, sx * 0.34f * s, 0f, (-0.1f - k * 0.1f) * s), 0.025f * s);
                Ball("White", Wq(at, q, sx * 0.07f * s, 0.2f * s, 0.12f * s), 0.025f * s, 1);
            }
        }

        public void Lobster(Vector3 at, float s)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Orange", Wq(at, q, 0f, 0.1f * s, 0.05f * s), P3(0.11f, 0.1f, 0.26f) * s, 5, 0.04f);
            for (int i = 0; i < 3; i++)
                BQ(q, "Orange", Wq(at, q, 0f, 0.09f * s, (-0.22f - i * 0.14f) * s), P3(0.09f - i * 0.015f, 0.08f, 0.09f) * s, 6 + i, 0.03f);
            Tri("Coral", at, Wq(at, q, 0f, 0.09f * s, -0.62f * s), Wq(at, q, 0.14f * s, 0.07f * s, -0.82f * s),
                Wq(at, q, -0.14f * s, 0.07f * s, -0.82f * s));
            foreach (float sx in new[] { -1f, 1f })
            {
                Beam("Orange", Wq(at, q, sx * 0.1f * s, 0.12f * s, 0.2f * s), Wq(at, q, sx * 0.2f * s, 0.16f * s, 0.5f * s), 0.05f * s);
                Ball("Coral", Wq(at, q, sx * 0.2f * s, 0.16f * s, 0.55f * s), 0.09f * s, 2, 0.1f);
                Beam("Cream", Wq(at, q, sx * 0.05f * s, 0.2f * s, 0.28f * s), Wq(at, q, sx * 0.3f * s, 0.3f * s, 0.75f * s), 0.015f * s + 0.005f);
            }
        }

        public void Starfish(string m, Vector3 at, float s, float yaw)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = (yaw + i * 72f) * Mathf.Deg2Rad;
                Vector3 tip = at + P3(Mathf.Cos(angle) * 0.32f * s, 0.02f * s, Mathf.Sin(angle) * 0.32f * s);
                Tri(m, at - P3(0f, 1f, 0f), at + P3(0f, 0.08f * s, 0f),
                    at + P3(Mathf.Cos(angle - 0.3f) * 0.12f * s, 0.04f * s, Mathf.Sin(angle - 0.3f) * 0.12f * s), tip);
                Tri(m, at - P3(0f, 1f, 0f), at + P3(0f, 0.08f * s, 0f), tip,
                    at + P3(Mathf.Cos(angle + 0.3f) * 0.12f * s, 0.04f * s, Mathf.Sin(angle + 0.3f) * 0.12f * s));
            }
        }

        public void Seahorse(Vector3 at, float s)
        {
            Quaternion q = Quaternion.identity;
            Ball("Yellow", at + P3(0f, 0.28f * s, 0f), 0.1f * s, 2, 0.05f);
            Beam("Yellow", at + P3(0f, 0.28f * s, 0.05f * s), at + P3(0f, 0.28f * s, 0.2f * s), 0.05f * s);
            BQ(q, "Yellow", at + P3(0f, 0.1f * s, -0.02f * s), P3(0.09f, 0.18f, 0.08f) * s, 3, 0.05f);
            Beam("Yellow", at + P3(0f, -0.05f * s, -0.04f * s), at + P3(0f, -0.2f * s, -0.12f * s), 0.05f * s);
            Beam("Yellow", at + P3(0f, -0.2f * s, -0.12f * s), at + P3(0f, -0.25f * s, -0.02f * s), 0.035f * s);
            Tri("Orange", at, at + P3(0f, 0.2f * s, -0.06f * s), at + P3(0f, 0.04f * s, -0.12f * s), at + P3(0f, -0.02f * s, -0.08f * s));
        }

        public void Puffer(Vector3 at, float s)
        {
            Quaternion q = Quaternion.identity;
            Ball("Yellow", at, 0.2f * s, 4, 0.04f);
            BQ(q, "Cream", Wq(at, q, 0f, -0.07f * s, 0.02f * s), P3(0.17f, 0.12f, 0.18f) * s, 5, 0.04f);
            Tri("Orange", at, Wq(at, q, 0f, 0f, -0.18f * s), Wq(at, q, 0f, 0.12f * s, -0.38f * s), Wq(at, q, 0f, -0.12f * s, -0.38f * s));
            Ball("Navy", Wq(at, q, 0.1f * s, 0.07f * s, 0.14f * s), 0.03f * s, 1);
            Ball("Navy", Wq(at, q, -0.1f * s, 0.07f * s, 0.14f * s), 0.03f * s, 1);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 0.785f;
                Beam("Cream", Wq(at, q, Mathf.Cos(angle) * 0.19f * s, Mathf.Sin(angle) * 0.19f * s, 0f),
                    Wq(at, q, Mathf.Cos(angle) * 0.26f * s, Mathf.Sin(angle) * 0.26f * s, 0f), 0.02f * s + 0.005f);
            }
        }

        public void Swordfish(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Blue", at, P3(0.09f, 0.12f, 0.36f) * len, 3, 0.04f);
            Beam("Metal", Wq(at, q, 0f, 0f, 0.34f * len), Wq(at, q, 0f, -0.01f * len, 0.78f * len), 0.03f * len);
            Tri("Blue", at, Wq(at, q, 0f, 0f, -0.34f * len), Wq(at, q, 0f, 0.26f * len, -0.6f * len), Wq(at, q, 0f, -0.26f * len, -0.6f * len));
            Tri("Navy", at, Wq(at, q, 0f, 0.1f * len, 0.15f * len), Wq(at, q, 0f, 0.3f * len, -0.05f * len), Wq(at, q, 0f, 0.1f * len, -0.2f * len));
            Tri("White", at, Wq(at, q, 0.05f * len, -0.08f * len, 0.1f * len), Wq(at, q, 0.2f * len, -0.2f * len, -0.05f * len),
                Wq(at, q, 0.05f * len, -0.08f * len, -0.1f * len));
            Ball("Navy", Wq(at, q, 0.08f * len, 0.03f * len, 0.28f * len), 0.025f * len, 1);
        }

        public void Turtle(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Green", at, P3(0.32f, 0.17f, 0.4f) * len, 3, 0.08f);
            BQ(q, "Yellow", Wq(at, q, 0f, -0.08f * len, 0f), P3(0.27f, 0.08f, 0.35f) * len, 4, 0.05f);
            Ball("Yellow", Wq(at, q, 0f, 0.04f * len, 0.46f * len), 0.1f * len, 5, 0.05f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Tri("Teal", at, Wq(at, q, sx * 0.25f * len, -0.02f * len, 0.2f * len), Wq(at, q, sx * 0.62f * len, -0.1f * len, 0.38f * len),
                    Wq(at, q, sx * 0.3f * len, -0.02f * len, 0.02f * len));
                Tri("Teal", at, Wq(at, q, sx * 0.2f * len, -0.02f * len, -0.25f * len), Wq(at, q, sx * 0.36f * len, -0.06f * len, -0.46f * len),
                    Wq(at, q, sx * 0.1f * len, -0.02f * len, -0.3f * len));
            }

            for (int i = 0; i < 4; i++)
                Beam("Navy", Wq(at, q, 0f, 0.16f * len, (-0.2f + i * 0.14f) * len), Wq(at, q, 0.17f * len, 0.1f * len, (-0.2f + i * 0.14f) * len),
                    0.015f * len + 0.005f);
        }

        public void Sunfish(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Metal", at, P3(0.07f, 0.4f, 0.36f) * len, 3, 0.05f);
            Tri("Slate", at, Wq(at, q, 0f, 0.3f * len, -0.05f * len), Wq(at, q, 0f, 0.7f * len, -0.3f * len), Wq(at, q, 0f, 0.3f * len, -0.3f * len));
            Tri("Slate", at, Wq(at, q, 0f, -0.3f * len, -0.05f * len), Wq(at, q, 0f, -0.7f * len, -0.3f * len), Wq(at, q, 0f, -0.3f * len, -0.3f * len));
            Tri("Metal", at, Wq(at, q, 0f, 0.3f * len, -0.3f * len), Wq(at, q, 0f, -0.3f * len, -0.3f * len), Wq(at, q, 0f, 0f, -0.42f * len));
            Tri("White", at, Wq(at, q, 0.07f * len, 0.04f * len, 0.2f * len), Wq(at, q, 0.2f * len, 0f, 0.05f * len), Wq(at, q, 0.07f * len, -0.06f * len, 0.06f * len));
            Ball("Navy", Wq(at, q, 0.07f * len, 0.1f * len, 0.28f * len), 0.03f * len, 1);
        }

        public void Angler(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Slate", at, P3(0.2f, 0.2f, 0.28f) * len, 3, 0.1f);
            Tri("Slate", at, Wq(at, q, 0f, 0.05f * len, -0.25f * len), Wq(at, q, 0f, 0.2f * len, -0.5f * len), Wq(at, q, 0f, -0.1f * len, -0.5f * len));
            Beam("Navy", Wq(at, q, 0f, 0.18f * len, 0.15f * len), Wq(at, q, 0f, 0.42f * len, 0.35f * len), 0.02f * len + 0.01f);
            Ball("Light", Wq(at, q, 0f, 0.42f * len, 0.38f * len), 0.06f * len + 0.02f, 1);
            for (int i = 0; i < 5; i++)
                Tri("White", at, Wq(at, q, -0.12f * len + i * 0.06f, -0.06f * len, 0.27f * len), Wq(at, q, -0.1f * len + i * 0.06f, -0.06f * len, 0.27f * len),
                    Wq(at, q, -0.11f * len + i * 0.06f, 0.03f * len, 0.25f * len));
            Ball("Light", Wq(at, q, 0.1f * len, 0.08f * len, 0.2f * len), 0.03f * len, 1);
        }

        // ---------------------------------------------------------------- Açık deniz türleri

        /// <summary>Barakuda: ince, gümüş, öne uzayan çenesi dişli.</summary>
        public void Barracuda(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Metal", at, P3(0.06f, 0.075f, 0.5f) * len, 3, 0.04f);
            BQ(q, "Slate", Wq(at, q, 0f, 0.035f * len, -0.02f * len), P3(0.052f, 0.05f, 0.46f) * len, 4, 0.04f);
            Beam("Metal", Wq(at, q, 0f, 0.008f * len, 0.4f * len), Wq(at, q, 0f, 0f, 0.64f * len), 0.05f * len);
            Beam("White", Wq(at, q, 0f, -0.032f * len, 0.4f * len), Wq(at, q, 0f, -0.028f * len, 0.62f * len), 0.022f * len);
            Sheet("Navy", Wq(at, q, 0f, 0f, -0.46f * len), Wq(at, q, 0f, 0.13f * len, -0.64f * len), Wq(at, q, 0f, 0f, -0.57f * len));
            Sheet("Navy", Wq(at, q, 0f, 0f, -0.46f * len), Wq(at, q, 0f, 0f, -0.57f * len), Wq(at, q, 0f, -0.13f * len, -0.64f * len));
            Sheet("Navy", Wq(at, q, 0f, 0.07f * len, -0.2f * len), Wq(at, q, 0f, 0.15f * len, -0.3f * len), Wq(at, q, 0f, 0.06f * len, -0.32f * len));
            Sheet("Slate", Wq(at, q, 0.05f * len, -0.05f * len, 0.15f * len), Wq(at, q, 0.12f * len, -0.1f * len, 0.05f * len),
                Wq(at, q, 0.05f * len, -0.05f * len, 0.04f * len));
            Ball("Navy", Wq(at, q, 0.05f * len, 0.02f * len, 0.36f * len), 0.02f * len, 1);
        }

        /// <summary>Mahi-mahi: yeşil-altın gövde, küt alın, sırtı boydan boya yüzgeç.</summary>
        public void MahiMahi(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Green", at, P3(0.07f, 0.14f, 0.42f) * len, 3, 0.05f);
            BQ(q, "Gold", Wq(at, q, 0f, -0.06f * len, 0.03f * len), P3(0.068f, 0.08f, 0.38f) * len, 4, 0.05f);
            BQ(q, "Green", Wq(at, q, 0f, 0.07f * len, 0.34f * len), P3(0.06f, 0.16f, 0.13f) * len, 5, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.3f - i * 0.15f;
                Sheet("Blue", Wq(at, q, 0f, 0.13f * len, z * len), Wq(at, q, 0f, (0.26f - i * 0.02f) * len, (z - 0.06f) * len),
                    Wq(at, q, 0f, 0.12f * len, (z - 0.15f) * len));
            }

            Sheet("Gold", Wq(at, q, 0f, 0f, -0.4f * len), Wq(at, q, 0f, 0.16f * len, -0.6f * len), Wq(at, q, 0f, 0.01f * len, -0.52f * len));
            Sheet("Gold", Wq(at, q, 0f, 0f, -0.4f * len), Wq(at, q, 0f, 0.01f * len, -0.52f * len), Wq(at, q, 0f, -0.16f * len, -0.6f * len));
            Sheet("Teal", Wq(at, q, 0.06f * len, -0.08f * len, 0.12f * len), Wq(at, q, 0.2f * len, -0.16f * len, 0f), Wq(at, q, 0.06f * len, -0.08f * len, 0f));
            Ball("Navy", Wq(at, q, 0.06f * len, 0.1f * len, 0.38f * len), 0.022f * len, 1);
        }

        /// <summary>Müren: uzun, dalgalı gövde; sarı benekler ve dişli ağız.</summary>
        public void Moray(Vector3 at, float len)
        {
            // Yumuşak, kalın bir gövde: baş sağda, dalgalı kuyruk arkada, sırtta boydan boya yüzgeç.
            const int n = 16;
            float[] prof = { 0.032f, 0.062f, 0.082f, 0.088f, 0.084f, 0.08f, 0.076f, 0.071f, 0.066f, 0.06f, 0.053f, 0.045f, 0.036f, 0.027f, 0.016f, 0.006f };
            var c = new Vector3[n];
            var rx = new float[n];
            var ry = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                c[i] = at + P3(Mathf.Sin(t * 4.2f) * 0.15f * len, Mathf.Sin(t * 3.4f + 1f) * 0.04f * len, (0.45f - t * 0.95f) * len);
                rx[i] = prof[i] * len * 0.95f;
                ry[i] = prof[i] * len * (i < 4 ? 1.05f : 1.2f);
            }

            Tube(i => i % 3 == 1 ? "MorayDark" : "Moray", c, rx, ry, 7);

            // Sırt ve kuyruk yüzgeci: ince, koyu şerit.
            for (int i = 3; i < n - 1; i++)
            {
                float h0 = 0.034f * len * (1f - i / (float)n * 0.55f);
                float h1 = 0.034f * len * (1f - (i + 1) / (float)n * 0.55f);
                Vector3 a0 = c[i] + P3(0f, ry[i] * 0.95f, 0f), a1 = c[i + 1] + P3(0f, ry[i + 1] * 0.95f, 0f);
                Sheet("MorayDark", a0, a0 + P3(0f, h0, 0f), a1 + P3(0f, h1, 0f));
                Sheet("MorayDark", a0, a1 + P3(0f, h1, 0f), a1);
            }

            for (int i = 9; i < n - 1; i++)
            {
                Vector3 b0 = c[i] - P3(0f, ry[i] * 0.95f, 0f), b1 = c[i + 1] - P3(0f, ry[i + 1] * 0.95f, 0f);
                Sheet("MorayDark", b0, b0 - P3(0f, 0.022f * len, 0f), b1 - P3(0f, 0.016f * len, 0f));
                Sheet("MorayDark", b0, b1 - P3(0f, 0.016f * len, 0f), b1);
            }

            // Sarı benekler.
            for (int i = 3; i < 14; i += 2)
                Ball("Yellow", c[i] + P3((i % 4 < 2 ? 1f : -1f) * rx[i] * 0.5f, ry[i] * 0.85f, 0f), 0.026f * len * (1f - i / 20f), i);

            // Alt çene: biraz açık ağız, dişler.
            Vector3 j0 = c[2] + P3(0f, -0.085f * len, 0f), j1 = c[1] + P3(0f, -0.09f * len, 0f), j2 = c[0] + P3(0f, -0.095f * len, -0.03f * len);
            Tube(i => "Cream", new[] { j0, j1, j2 }, new[] { 0.048f * len, 0.037f * len, 0.02f * len }, new[] { 0.02f * len, 0.016f * len, 0.01f * len }, 6);
            for (int k = 0; k < 4; k++)
            {
                float z = Mathf.Lerp(c[1].z, c[0].z, k / 3f * 0.9f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float x = c[0].x + sx * Mathf.Lerp(rx[1], rx[0], k / 3f) * 0.6f;
                    float y = c[1].y - Mathf.Lerp(ry[1], ry[0], k / 3f) * 0.85f;
                    Tri("White", c[1], P3(x, y, z - 0.009f * len), P3(x, y, z + 0.009f * len), P3(x, y - 0.034f * len, z));
                }
            }

            // Gözler, burun delikleri, solungaç lekesi.
            foreach (float sx in new[] { -1f, 1f })
            {
                Ball("Yellow", c[1] + P3(sx * rx[1] * 0.82f, ry[1] * 0.45f, 0.01f * len), 0.02f * len, 1);
                Ball("Navy", c[1] + P3(sx * rx[1] * 0.95f, ry[1] * 0.45f, 0.012f * len), 0.011f * len, 2);
                Beam("Moray", c[0] + P3(sx * 0.012f * len, ry[0] * 0.8f, 0f), c[0] + P3(sx * 0.012f * len, ry[0] * 0.8f + 0.02f * len, 0f), 0.008f * len);
                BallS("Navy", c[4] + P3(sx * rx[4] * 0.92f, 0f, 0f), P3(0.006f, 0.018f, 0.012f) * len, 3);
            }
        }

        /// <summary>Kürek balığı (oarfish): gümüşi, şerit gibi çok uzun gövde; sırtta boydan boya kırmızı ibik, başta tüy, altta iki kırmızı kırbaç.</summary>
        public void Oarfish(Vector3 at, float len)
        {
            const int n = 20;
            var c = new Vector3[n];
            var rx = new float[n];
            var ry = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float prof = t < 0.12f ? Mathf.Lerp(0.55f, 1f, t / 0.12f) : Mathf.Lerp(1f, 0.1f, Mathf.Pow((t - 0.12f) / 0.88f, 1.15f));
                c[i] = at + P3(Mathf.Sin(t * 6f) * 0.05f * len * t, Mathf.Sin(t * 4f + 1f) * 0.012f * len, (0.5f - t) * len);
                rx[i] = 0.02f * len * prof;
                ry[i] = 0.068f * len * prof;
            }

            Tube(i => i % 5 == 3 ? "Slate" : "White", c, rx, ry, 6);

            // Sırtta kırmızı ibik: başta yüksek, kuyruğa doğru alçalır.
            for (int i = 1; i < n - 1; i++)
            {
                float h0 = 0.07f * len * (i < 5 ? 1.5f : 1f) * (1f - i / (float)n * 0.55f);
                float h1 = 0.07f * len * (i + 1 < 5 ? 1.5f : 1f) * (1f - (i + 1) / (float)n * 0.55f);
                Vector3 a0 = c[i] + P3(0f, ry[i] * 0.95f, 0f), a1 = c[i + 1] + P3(0f, ry[i + 1] * 0.95f, 0f);
                Sheet("Red", a0, a0 + P3(0f, h0, 0f), a1 + P3(0f, h1, 0f));
                Sheet("Red", a0, a1 + P3(0f, h1, 0f), a1);
            }

            // Baştaki uzun ibik uçları ve karın altındaki iki kırbaç.
            for (int k = 0; k < 3; k++)
                Beam("Red", c[1] + P3(0f, ry[1] * 0.9f, -0.01f * len * k), c[1] + P3(0f, ry[1] * 0.9f + 0.1f * len, 0.06f * len - 0.02f * len * k), 0.012f * len);
            foreach (float sx in new[] { -1f, 1f })
                Beam("Red", c[3] + P3(sx * rx[3] * 0.8f, -ry[3] * 0.85f, 0f), c[3] + P3(sx * 0.03f * len, -ry[3] - 0.2f * len, -0.05f * len), 0.014f * len);

            // Gözler, küçük ağız.
            foreach (float sx in new[] { -1f, 1f })
            {
                Ball("White", c[1] + P3(sx * rx[1] * 0.85f, ry[1] * 0.25f, 0.015f * len), 0.03f * len, 1);
                Ball("Navy", c[1] + P3(sx * rx[1] * 0.98f, ry[1] * 0.25f, 0.02f * len), 0.016f * len, 2);
            }

            Beam("Navy", c[0] + P3(0f, -ry[0] * 0.3f, 0f), c[1] + P3(0f, -ry[1] * 0.3f, 0f), 0.006f * len);
        }

        /// <summary>Aslan balığı: kırmızı-beyaz çizgili, yelpaze gibi açılan yüzgeçli.</summary>
        public void Lionfish(Vector3 at, float len)
        {
            Quaternion q = Quaternion.identity;
            BQ(q, "Red", at, P3(0.08f, 0.11f, 0.3f) * len, 3, 0.05f);
            for (int i = 0; i < 3; i++)
                BQ(q, "White", Wq(at, q, 0f, 0f, (0.14f - i * 0.13f) * len), P3(0.083f, 0.113f, 0.022f) * len, 4 + i, 0.01f);
            foreach (float sx in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++)
                {
                    float a = -0.3f + i * 0.28f;
                    Vector3 root = Wq(at, q, sx * 0.07f * len, -0.01f * len, 0.1f * len);
                    Vector3 tip = Wq(at, q, sx * (0.38f + 0.08f * Mathf.Cos(a)) * len, (-0.03f + a * 0.22f) * len, (0.06f - i * 0.1f) * len);
                    Beam(i % 2 == 0 ? "Cream" : "CoralDark", root, tip, 0.016f * len + 0.005f);
                    if (i > 0)
                    {
                        float aPrev = -0.3f + (i - 1) * 0.28f;
                        Vector3 tipPrev = Wq(at, q, sx * (0.38f + 0.08f * Mathf.Cos(aPrev)) * len, (-0.03f + aPrev * 0.22f) * len, (0.06f - (i - 1) * 0.1f) * len);
                        Sheet("Cream", root, tip, tipPrev);
                    }
                }

            for (int i = 0; i < 6; i++)
                Beam(i % 2 == 0 ? "Red" : "White", Wq(at, q, 0f, 0.1f * len, (0.18f - i * 0.07f) * len), Wq(at, q, 0f, (0.3f - i * 0.01f) * len, (0.1f - i * 0.1f) * len), 0.014f * len + 0.005f);
            Sheet("Red", Wq(at, q, 0f, 0f, -0.28f * len), Wq(at, q, 0f, 0.14f * len, -0.5f * len), Wq(at, q, 0f, 0f, -0.44f * len));
            Sheet("Red", Wq(at, q, 0f, 0f, -0.28f * len), Wq(at, q, 0f, 0f, -0.44f * len), Wq(at, q, 0f, -0.14f * len, -0.5f * len));
            Ball("Navy", Wq(at, q, 0.06f * len, 0.04f * len, 0.25f * len), 0.022f * len, 1);
        }

        /// <summary>Ay denizanası: yassı, sütlü kubbe; üstünde dört pembe halka, altında uzun kollar.</summary>
        public void MoonJelly(Vector3 at, float s)
        {
            // Yuvarlak, sütlü kubbe; dudağı hafif mor.
            float R = 0.28f * s, H = 0.15f * s;
            Dome("MoonJelly", "Lilac", at, R, H, 4, 12);

            // Üstte dört mor halka.
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                float r = 0.08f * s;
                float y = H * Mathf.Sqrt(1f - r * r / (R * R)) * 0.97f;
                BallS("Lilac", at + P3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), P3(0.05f * s, 0.016f * s, 0.05f * s), i + 1, 0.04f);
            }

            // Kenarda ince, dalgalı püskül sırası.
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                Vector3 p = at + P3(Mathf.Cos(a) * R * 1.02f, -H * 0.2f, Mathf.Sin(a) * R * 1.02f);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 q = p + P3(Mathf.Sin(a * 3f + k * 1.5f) * 0.014f * s, -0.07f * s, Mathf.Cos(a * 3f + k * 1.5f) * 0.014f * s);
                    Beam("White", p, q, 0.007f * s + 0.003f);
                    p = q;
                }
            }

            // Ortada dört kıvrımlı, kalın ağız kolu.
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.8f;
                Vector3 p = at + P3(Mathf.Cos(a) * 0.05f * s, -H * 0.1f, Mathf.Sin(a) * 0.05f * s);
                for (int k = 0; k < 4; k++)
                {
                    float sway = Mathf.Sin(k * 1.7f + i) * 0.035f * s;
                    Vector3 q = p + P3(Mathf.Cos(a + 1.57f) * sway, -0.075f * s, Mathf.Sin(a + 1.57f) * sway);
                    Beam("Lilac", p, q, (0.034f - k * 0.006f) * s);
                    p = q;
                }
            }
        }

        /// <summary>Yunus: gri sırt, açık karın, uzun gaga, yatay kuyruk yüzgeci.</summary>
        public void Dolphin(Vector3 at, float len)
        {
            // Gövde: kuyruktan gagaya halkalar (z, yarıçap x, yarıçap y; boy birimiyle). Yuvarlak alın, kısa ince gaga.
            float[,] pr =
            {
                { -0.52f, 0.012f, 0.03f }, { -0.46f, 0.022f, 0.048f }, { -0.36f, 0.04f, 0.07f }, { -0.22f, 0.07f, 0.098f },
                { -0.06f, 0.095f, 0.118f }, { 0.1f, 0.108f, 0.125f }, { 0.24f, 0.105f, 0.118f }, { 0.34f, 0.094f, 0.11f },
                { 0.41f, 0.074f, 0.092f }, { 0.46f, 0.046f, 0.058f }, { 0.52f, 0.032f, 0.034f }, { 0.6f, 0.022f, 0.022f }
            };
            // Kuyruk hafif yukarı, gaga hafif aşağı kıvrılır.
            float Bend(float z) => (z < -0.36f ? (-0.36f - z) * 0.35f : 0f) + (z > 0.4f ? -(z - 0.4f) * 0.25f : 0f);
            int n = pr.GetLength(0);
            var c = new Vector3[n];
            var rx = new float[n];
            var ry = new float[n];
            for (int i = 0; i < n; i++)
            {
                c[i] = at + P3(0f, Bend(pr[i, 0]), pr[i, 0]) * len;
                rx[i] = pr[i, 1] * len;
                ry[i] = pr[i, 2] * len;
            }

            Tube(i => "Dolphin", c, rx, ry, 8);

            // Açık renkli karın: gövdenin altına gömülü, ikinci ince gövde.
            int start = 3, count = n - start;
            var bc = new Vector3[count];
            var brx = new float[count];
            var bry = new float[count];
            for (int i = 0; i < count; i++)
            {
                bc[i] = c[start + i] - P3(0f, ry[start + i] * 0.42f, 0f);
                brx[i] = rx[start + i] * 0.84f;
                bry[i] = ry[start + i] * 0.64f;
            }

            Tube(i => "White", bc, brx, bry, 8);

            Vector3 V(float x, float y, float z) => at + P3(x, y + Bend(z), z) * len;

            // Sırt yüzgeci: geriye eğik, orak gibi.
            Vector3 front = V(0f, 0.11f, 0.08f), mid = V(0f, 0.21f, 0.015f), tip = V(0f, 0.285f, -0.115f), back = V(0f, 0.1f, -0.15f);
            Sheet("Dolphin", front, mid, back);
            Sheet("Dolphin", mid, tip, back);

            foreach (float sx in new[] { -1f, 1f })
            {
                // Göğüs yüzgeçleri.
                Sheet("Dolphin", V(sx * 0.085f, -0.075f, 0.2f), V(sx * 0.27f, -0.2f, 0.04f), V(sx * 0.08f, -0.06f, 0.1f));
                // Gözler ve gaga çizgisi.
                Ball("Navy", V(sx * 0.082f, 0.03f, 0.37f), 0.017f * len, 1);
                Beam("Navy", V(sx * 0.03f, -0.014f, 0.5f), V(sx * 0.02f, -0.02f, 0.6f), 0.006f * len);
                // Kuyruk yüzgeci: yatay, ortası çentikli.
                Sheet("Dolphin", V(0f, 0f, -0.5f), V(sx * 0.27f, 0.01f, -0.67f), V(0f, 0f, -0.59f));
            }

            Ball("Navy", V(0f, 0.122f, 0.31f), 0.012f * len, 2);
        }

        // ---------------------------------------------------------------- Türler

        /// <summary>
        /// Türün modeli: gövde orijinde, baş +Z. <paramref name="home"/> tankın (ya da havuzun) yerel ekseninde türün
        /// durduğu yer, <paramref name="range"/> yüzme aralığı, <paramref name="speed"/> hızı (0: yerinde durur).
        /// Quaternius modelli büyük balıklar için false döner; onları sahne kurucu ayrıca yükler.
        /// </summary>
        public bool Species(int slot, out Vector3 home, out Vector3 range, out float speed)
        {
            float w = TankW, h = TankH, d = TankD;
            float s = Mathf.Clamp(w / 3f, 0.7f, 1.15f);
            float hw = w * 0.5f - 0.25f, hd = d * 0.5f - 0.2f;
            home = Vector3.zero;
            range = new Vector3(0.7f, 0.12f, 0.12f);
            speed = 0.35f;

            // Birkaç balıktan oluşan sürü: ağırlık merkezi orijin olur.
            Vector3 School(string body, string fin, int count, Func<int, Vector3> place, float len)
            {
                var spots = new Vector3[count];
                Vector3 center = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    spots[i] = place(i);
                    center += spots[i] / count;
                }

                for (int i = 0; i < count; i++) SmallFish(body, fin, spots[i] - center, len, 0f);
                return center;
            }

            switch ((SpeciesId)slot)
            {
                case SpeciesId.Sardine:
                    home = School("FishBody", "FishFin", 5, i => P3(-hw + 0.1f + i * 0.14f * s, h * 0.5f + (i % 3) * 0.12f, -hd * 0.1f + i * 0.08f), 0.55f * s);
                    range = new Vector3(0.65f, 0.1f, 0.12f);
                    speed = 0.5f;
                    return true;
                case SpeciesId.SilverSardine:
                    home = School("White", "FishFin", 4, i => P3(hw * 0.1f + i * 0.13f * s, h * 0.72f - (i % 2) * 0.1f, hd * 0.2f - i * 0.07f), 0.55f * s);
                    range = new Vector3(0.65f, 0.1f, 0.12f);
                    speed = 0.55f;
                    return true;
                case SpeciesId.Pufferfish:
                    Puffer(Vector3.zero, s);
                    home = P3(-hw * 0.5f, 0.75f, -hd * 0.3f);
                    range = new Vector3(0.5f, 0.12f, 0.1f);
                    speed = 0.22f;
                    return true;
                case SpeciesId.Seahorse:
                    Seahorse(Vector3.zero, s);
                    home = P3(hw * 0.65f, 0.75f, -hd * 0.1f);
                    range = new Vector3(0.18f, 0.2f, 0.08f);
                    speed = 0.06f;
                    return true;

                case SpeciesId.SeaBass:
                    SmallFish("FishLevrek", "FishFin", Vector3.zero, 1.0f * s, 0f);
                    home = P3(-hw * 0.6f, h * 0.6f, -hd * 0.2f);
                    range = new Vector3(0.75f, 0.12f, 0.1f);
                    speed = 0.4f;
                    return true;
                case SpeciesId.GoldenBass:
                    SmallFish("Gold", "Orange", Vector3.zero, 1.0f * s, 0f);
                    home = P3(hw * 0.6f, h * 0.5f, hd * 0.1f);
                    range = new Vector3(0.7f, 0.12f, 0.1f);
                    speed = 0.38f;
                    return true;
                case SpeciesId.Mackerel:
                    home = School("Teal", "Navy", 3, i => P3(-hw * 0.1f + i * 0.2f * s, h * 0.78f - i * 0.1f, -hd * 0.3f), 0.8f * s);
                    range = new Vector3(0.7f, 0.1f, 0.1f);
                    speed = 0.6f;
                    return true;
                case SpeciesId.SeaBream:
                    SmallFish("Pink", "Coral", Vector3.zero, 0.9f * s, 0f);
                    home = P3(hw * 0.1f, h * 0.3f + 0.2f, -hd * 0.5f);
                    range = new Vector3(0.75f, 0.1f, 0.1f);
                    speed = 0.3f;
                    return true;

                case SpeciesId.Crab:
                    Crab("Red", Vector3.zero, s);
                    home = P3(-hw * 0.5f, 0.3f, -hd * 0.3f);
                    range = new Vector3(0.45f, 0f, 0.05f);
                    speed = 0.1f;
                    return true;
                case SpeciesId.BlueCrab:
                    Crab("Blue", Vector3.zero, s);
                    home = P3(hw * 0.05f, 0.3f, -hd * 0.55f);
                    range = new Vector3(0.45f, 0f, 0.05f);
                    speed = 0.12f;
                    return true;
                case SpeciesId.Lobster:
                    Lobster(Vector3.zero, s);
                    home = P3(hw * 0.5f, 0.3f, -hd * 0.1f);
                    range = new Vector3(0.35f, 0f, 0.05f);
                    speed = 0.08f;
                    return true;
                case SpeciesId.Starfish:
                    Starfish("Orange", Vector3.zero, s, 10f);
                    Starfish("Pink", P3(hw * 0.95f, 0f, -hd * 0.65f), s * 0.8f, 40f);
                    home = P3(-hw * 0.1f, 0.38f, hd * 0.05f);
                    range = Vector3.zero;
                    speed = 0f;
                    return true;

                case SpeciesId.Squid:
                    Squid("Cream", "White", Vector3.zero, 0.55f * s);
                    home = P3(hw * 0.3f, h * 0.58f, -hd * 0.4f);
                    range = new Vector3(0.7f, 0.15f, 0.1f);
                    speed = 0.3f;
                    return true;
                case SpeciesId.GiantSquid:
                    Squid("Red", "Coral", Vector3.zero, 1.1f * s);
                    home = P3(-hw * 0.2f, h * 0.35f + 0.25f, hd * 0.1f);
                    range = new Vector3(0.6f, 0.15f, 0.1f);
                    speed = 0.22f;
                    return true;
                case SpeciesId.GlowJelly:
                    Jelly(Vector3.zero, 1.1f * s);
                    home = P3(-hw * 0.6f, h * 0.62f, 0f);
                    range = new Vector3(0.15f, 0.25f, 0.1f);
                    speed = 0.04f;
                    return true;
                case SpeciesId.Octopus:
                    Octopus(Vector3.zero, s * 0.9f);
                    home = P3(hw * 0.6f, 0.3f, hd * 0.2f);
                    range = new Vector3(0.3f, 0f, 0.04f);
                    speed = 0.06f;
                    return true;

                case SpeciesId.Anglerfish:
                    Angler(Vector3.zero, 1.0f * s);
                    for (int i = 0; i < 4; i++)
                        SmallFish("Slate", "Metal", P3(-hw + i * 0.4f * s, h * 0.7f - (i % 2) * 0.35f - h * 0.45f, hd * 0.3f + hd * 0.1f), 0.75f * s, 0f);
                    home = P3(0f, h * 0.45f, -hd * 0.1f);
                    range = new Vector3(0.45f, 0.15f, 0.08f);
                    speed = 0.25f;
                    return true;

                case SpeciesId.Barracuda:
                    Barracuda(Vector3.zero, 1.9f);
                    home = P3(-1.5f, SY + 2.9f, 0.6f);
                    range = new Vector3(5.6f, 0.2f, 0.15f);
                    speed = 1.2f;
                    return true;
                case SpeciesId.MahiMahi:
                    MahiMahi(Vector3.zero, 1.6f);
                    MahiMahi(P3(1.2f, 0.4f, 0.4f), 1.35f);
                    home = P3(2f, SY + 1.7f, -0.5f);
                    range = new Vector3(5.2f, 0.2f, 0.15f);
                    speed = 0.9f;
                    return true;
                case SpeciesId.Moray:
                    Moray(Vector3.zero, 1.8f);
                    home = P3(3.9f, SY + 0.4f, -1.2f);
                    range = new Vector3(0.5f, 0.05f, 0.15f);
                    speed = 0.1f;
                    return true;
                case SpeciesId.Lionfish:
                    Lionfish(Vector3.zero, 1.1f);
                    home = P3(-3f, SY + 1.1f, 1.3f);
                    range = new Vector3(1.6f, 0.25f, 0.3f);
                    speed = 0.2f;
                    return true;
                case SpeciesId.MoonJelly:
                    MoonJelly(Vector3.zero, 1.7f);
                    MoonJelly(P3(0.9f, 0.5f, 0.4f), 1.3f);
                    MoonJelly(P3(-0.7f, -0.3f, -0.3f), 1.5f);
                    home = P3(4.5f, SY + 2.2f, 1.0f);
                    range = new Vector3(0.8f, 0.5f, 0.3f);
                    speed = 0.08f;
                    return true;
                case SpeciesId.Dolphin:
                    Dolphin(Vector3.zero, 2.4f);
                    home = P3(0f, SY + 2.2f, 0.8f);
                    range = new Vector3(5.8f, 0.5f, 0.2f);
                    speed = 1.5f;
                    return true;
                case SpeciesId.Swordfish:
                    Swordfish(Vector3.zero, 2.2f);
                    Swordfish(P3(1.2f, 0.5f, 0.3f), 1.9f);
                    home = P3(0f, SY + 2.7f, -2.3f);
                    range = new Vector3(4.6f, 0.2f, 0.15f);
                    speed = 1.35f;
                    return true;
                case SpeciesId.SeaTurtle:
                    Turtle(Vector3.zero, 1.5f);
                    home = P3(-1f, SY + 1.4f, 2.3f);
                    range = new Vector3(5.3f, 0.2f, 0.15f);
                    speed = 0.4f;
                    return true;
                case SpeciesId.Oarfish:
                    Oarfish(Vector3.zero, 3.4f);
                    home = P3(0f, SY + 2.5f, 0.2f);
                    range = new Vector3(3.4f, 0.4f, 0.05f);
                    speed = 0.35f;
                    return true;
                case SpeciesId.Sunfish:
                    Sunfish(Vector3.zero, 1.8f);
                    home = P3(1f, SY + 2.4f, 2.3f);
                    range = new Vector3(5f, 0.2f, 0.12f);
                    speed = 0.3f;
                    return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- Quaternius büyük balıkları

        public sealed class BigMesh
        {
            public Mesh mesh;
            public Material[] materials;
        }

        /// <summary>
        /// Quaternius FishPack (CC0) modelini yükler: .obj ve .mtl'den renk başına bir alt mesh. Uzunluğu verilen
        /// değere ölçeklenir, merkezi orijindedir, baş +Z'dedir.
        /// </summary>
        public static BigMesh LoadBig(string file, float length, string name)
        {
            var inv = CultureInfo.InvariantCulture;
            string basePath = Application.dataPath + "/ThirdParty/Quaternius/FishPack/";
            var colors = new Dictionary<string, Color>();
            string material = "";
            foreach (string line in File.ReadAllLines(basePath + file + ".mtl"))
            {
                string[] p = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 2 && p[0] == "newmtl") material = p[1];
                if (p.Length >= 4 && p[0] == "Kd")
                    colors[material] = new Color(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)).gamma;
            }

            var verts = new List<Vector3>();
            var tris = new List<(Vector3 a, Vector3 b, Vector3 c, Color col)>();
            Color current = Color.gray;
            foreach (string line in File.ReadAllLines(basePath + file + ".obj"))
            {
                string[] p = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0] == "v") verts.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "usemtl" && colors.TryGetValue(p[1], out Color c)) current = c;
                else if (p[0] == "f")
                {
                    var index = new List<int>();
                    for (int i = 1; i < p.Length; i++) index.Add(int.Parse(p[i].Split('/')[0]) - 1);
                    for (int i = 1; i < index.Count - 1; i++) tris.Add((verts[index[0]], verts[index[i]], verts[index[i + 1]], current));
                }
            }

            Vector3 low = P3(1e9f, 1e9f, 1e9f), high = -low;
            foreach (var t in tris)
                foreach (Vector3 v in new[] { t.a, t.b, t.c })
                {
                    low = Vector3.Min(low, v);
                    high = Vector3.Max(high, v);
                }

            Vector3 mid = (low + high) * 0.5f;
            float scale = length / (high.z - low.z);
            // Yüzlerin dışa mı içe mi baktığı dosyadan dosyaya değişir; ağırlık merkezinden uzaklığa göre düzeltilir.
            float sign = 0f;
            foreach (var t in tris)
                sign += Vector3.Dot(Vector3.Cross(t.b - t.a, t.c - t.a).normalized, (t.a + t.b + t.c) / 3f - mid);

            List<Color> colorList = tris.Select(t => t.col).Distinct().ToList();
            var vertices = new List<Vector3>();
            List<List<int>> submeshes = colorList.Select(_ => new List<int>()).ToList();
            foreach (var t in tris)
            {
                int sub = colorList.IndexOf(t.col);
                int start = vertices.Count;
                Vector3 T(Vector3 v)
                {
                    v = (v - mid) * scale;
                    return v;
                }

                vertices.Add(T(t.a));
                vertices.Add(T(sign >= 0f ? t.b : t.c));
                vertices.Add(T(sign >= 0f ? t.c : t.b));
                submeshes[sub].AddRange(new[] { start, start + 1, start + 2 });
            }

            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = submeshes.Count;
            for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var materials = new Material[colorList.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = HarborAssets.Lit($"{name}_{i}", colorList[i], 0.15f);
            return new BigMesh { mesh = mesh, materials = materials };
        }

        // ---------------------------------------------------------------- Tank

        /// <summary>
        /// Alçak cam tank: dört yüzü camlı, üstü açık; kaide (salonla gelir) hariç. Orijin tankın taban ortasıdır (kaidenin üstü).
        /// </summary>
        public void TankBody(int theme)
        {
            float w = TankW, h = TankH, d = TankD;
            string water = Waters[theme];
            Vector3 O(float x, float y, float z) => P3(x, y, z);
            const string frame = "WoodDark";
            Box("Slate", O(0f, 0.04f, 0f), P3(w + 0.12f, 0.08f, d + 0.12f));
            Box("Sand", O(0f, 0.2f, 0f), P3(w, 0.24f, d));
            Seal();
            Box(water, O(0f, 0.32f + (h - 0.2f - 0.32f) * 0.5f, 0f), P3(w - 0.04f, h - 0.2f - 0.32f, d - 0.04f));
            Seal();
            float x0 = w * 0.5f + 0.04f, z0 = d * 0.5f + 0.04f, top = h + 0.04f;
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                    Beam(frame, O(sx * x0, 0f, sz * z0), O(sx * x0, top, sz * z0), 0.11f);
                Seal();
            }

            foreach (float sz in new[] { -1f, 1f })
            {
                Beam(frame, O(-x0, top, sz * z0), O(x0, top, sz * z0), 0.11f);
                Beam(frame, O(-x0, 0.1f, sz * z0), O(x0, 0.1f, sz * z0), 0.09f);
                Seal();
            }

            foreach (float sx in new[] { -1f, 1f })
            {
                Beam(frame, O(sx * x0, top, -z0), O(sx * x0, top, z0), 0.11f);
                Beam(frame, O(sx * x0, 0.1f, -z0), O(sx * x0, 0.1f, z0), 0.09f);
                Seal();
            }

            // Dört yüz de cam: tank her yönden görülür.
            foreach (float sz in new[] { -1f, 1f })
            {
                Quad("Glass", O(-w * 0.5f, 0.1f, sz * (d * 0.5f + 0.02f)), O(w * 0.5f, 0.1f, sz * (d * 0.5f + 0.02f)),
                    O(w * 0.5f, h, sz * (d * 0.5f + 0.02f)), O(-w * 0.5f, h, sz * (d * 0.5f + 0.02f)));
                Seal();
            }

            foreach (float sx in new[] { -1f, 1f })
            {
                Quad("Glass", O(sx * (w * 0.5f + 0.02f), 0.1f, -d * 0.5f), O(sx * (w * 0.5f + 0.02f), 0.1f, d * 0.5f),
                    O(sx * (w * 0.5f + 0.02f), h, d * 0.5f), O(sx * (w * 0.5f + 0.02f), h, -d * 0.5f));
                Seal();
            }

            float s = Mathf.Clamp(w / 3f, 0.7f, 1.15f);
            float hw = w * 0.5f - 0.25f, hd = d * 0.5f - 0.2f;
            switch (theme)
            {
                case 0:
                    Kelp("KelpLight", O(-hw, 0.3f, hd * 0.6f), h * 0.7f, 1);
                    Kelp("Kelp", O(hw, 0.3f, hd * 0.5f), h * 0.6f, 2);
                    CoralBranch("Coral", O(-hw * 0.2f, 0.3f, hd * 0.6f), 0.4f * s, 3);
                    BrainCoral("Pink", "CoralDark", O(hw * 0.2f, 0.3f, hd * 0.55f), 0.2f, 4);
                    Ball("Shell", O(hw * 0.2f, 0.4f, -hd * 0.7f), 0.1f, 2, 0.1f);
                    break;
                case 1:
                    Rock(O(-hw * 0.8f, 0.3f, hd * 0.5f), P3(0.5f, 0.45f, 0.4f) * s, 3);
                    Rock(O(hw * 0.8f, 0.3f, hd * 0.4f), P3(0.4f, 0.55f, 0.4f) * s, 5, true);
                    Kelp("Kelp", O(0f, 0.3f, hd * 0.7f), h * 0.75f, 7);
                    TubeCoral("Orange", O(hw * 0.3f, 0.3f, -hd * 0.4f), 0.35f * s, 9);
                    FanCoral("Lilac", O(-hw * 0.3f, 0.3f, hd * 0.55f), 0.45f * s, 20f);
                    break;
                case 2:
                    Rock(O(-hw * 0.7f, 0.3f, hd * 0.3f), P3(0.55f, 0.4f, 0.5f) * s, 11);
                    Rock(O(hw * 0.7f, 0.3f, hd * 0.4f), P3(0.5f, 0.6f, 0.5f) * s, 13, true);
                    Anemone(O(0f, 0.3f, hd * 0.4f), 1.2f * s);
                    TubeCoral("Coral", O(hw * 0.2f, 0.3f, hd * 0.7f), 0.3f * s, 17);
                    break;
                case 3:
                    Kelp("Kelp", O(-hw, 0.3f, hd * 0.6f), h * 0.7f, 5);
                    Rock(O(hw * 0.05f, 0.3f, hd * 0.55f), P3(0.4f, 0.35f, 0.3f) * s, 15, true);
                    Ball("Light", O(hw * 0.05f, 0.62f, hd * 0.55f), 0.1f, 1);
                    BrainCoral("Purple", "Lilac", O(hw * 0.7f, 0.3f, hd * 0.6f), 0.22f, 6);
                    break;
                default:
                    Ball("Light", O(hw * 0.7f, 0.5f, hd * 0.2f), 0.07f, 1);
                    Ball("Light", O(-hw * 0.6f, 0.6f, hd * 0.5f), 0.07f, 1);
                    Rock(O(hw * 0.5f, 0.3f, hd * 0.4f), P3(0.4f, 0.5f, 0.4f) * s, 15, true);
                    Rock(O(-hw * 0.7f, 0.3f, hd * 0.3f), P3(0.35f, 0.4f, 0.4f) * s, 18, true);
                    break;
            }
        }

        // ---------------------------------------------------------------- Salon

        public void Shell()
        {
            // Zemin ve duvarlar; her biri ayrı parça olarak yerine gelir.
            // Ahşap güverte: uzun tahtalar, tek tek renk değiştirir, ek yerleri kaydırılmıştır.
            Box("WoodDark", P3(0f, FL - 0.14f, 0f), P3(HX * 2f + 0.6f, 0.06f, HZ * 2f + 0.6f));
            // Orta şerit boydan boya (x yönünde), iki yan şerit en (z yönünde) döşenir: referans görseldeki gibi yönler bölgeye göre değişir.
            const float side = 11.3f;
            Boards(-side, side, -HZ - 0.3f, DeckZ, FL, true, 3);
            Boards(-HX - 0.3f, -side, -HZ - 0.3f, DeckZ, FL, false, 5);
            Boards(side, HX + 0.3f, -HZ - 0.3f, DeckZ, FL, false, 7);
            Seal();

            // Güverte: tankların arkasında yükseltilmiş platform; üstü yine tahta, ön yüzü koyu.
            BoxB("Teak", P3(0f, FL - 0.04f, (DeckZ + HZ + 0.3f) * 0.5f), P3(HX * 2f + 0.6f, DeckH + 0.04f - 0.1f, HZ + 0.3f - DeckZ));
            Box("WoodDark", P3(0f, FL + DeckH - 0.1f, DeckZ + 0.04f), P3(HX * 2f + 0.6f, 0.2f, 0.12f));
            Boards(-HX - 0.3f, HX + 0.3f, DeckZ, HZ + 0.3f, FL + DeckH, true, 11);
            Seal();

            // Tankların arasındaki merdivenler: üç basamak ve güverteye çıkış.
            for (int i = 0; i + 1 < TankX.Length; i++)
            {
                float gx = (TankX[i] + TankX[i + 1]) * 0.5f;
                const int treads = 4;
                float dz = GapStairRun / treads;
                for (int k = 0; k < treads; k++)
                {
                    float zFront = DeckZ - GapStairRun + k * dz;
                    float height = DeckH * (k + 1) / treads;
                    float depth = DeckZ - zFront;
                    BoxB("Teak", P3(gx, FL, zFront + depth * 0.5f), P3(GapStairWidth - k * 0.01f, height, depth));
                }

                Seal();
            }
            Box("Cream", P3(0f, FL + 2.7f, HZ + 0.3f), P3(HX * 2f + 0.8f, 5.4f, 0.5f));
            Box("WoodDark", P3(0f, FL + 5.45f, HZ + 0.3f), P3(HX * 2f + 1f, 0.2f, 0.7f));
            Seal();
            foreach (float sx in new[] { -1f, 1f })
            {
                Box("Cream", P3(sx * (HX + 0.1f), FL + 0.55f, 0f), P3(0.4f, 1.1f, HZ * 2f + 0.8f));
                Seal();
            }

            foreach (float sx in new[] { -1f, 1f })
            {
                Box("Cream", P3(sx * ((HX + 1.7f) * 0.5f + 0.1f), FL + 0.5f, -HZ - 0.2f), P3(HX - 1.5f, 1.0f, 0.4f));
                Seal();
            }

            // Dikmeler: çatıyı taşır.
            float[] xs = PostX;
            foreach (float x in xs)
                foreach (float sz in new[] { -1f, 1f })
                {
                    // Kapının tam ortasında direk durmaz.
                    if (sz < 0f && Mathf.Abs(x) < 1.7f) continue;
                    Beam("WoodDark", P3(x, FL, sz * (HZ + 0.1f)), P3(x, EAVE, sz * (HZ + 0.1f)), 0.22f);
                    Seal();
                }

            // Kapı: iki direk ve üstünde kiriş, lambalar.
            foreach (float sx in new[] { -1f, 1f })
            {
                // Direk, yanındaki alçak duvardan 3 cm kalın ve derin: aynı düzlemde durup titremesin (z-fighting).
                Box("WoodDark", P3(sx * 1.7f, FL + 1.8f, -HZ - 0.2f), P3(0.46f, 3.6f, 0.46f));
                Ball("Light", P3(sx * 1.7f, FL + 3.8f, -HZ - 0.2f), 0.22f, 1);
                Seal();
            }

            Beam("WoodDark", P3(-1.7f, FL + 3.55f, -HZ - 0.2f), P3(1.7f, FL + 3.55f, -HZ - 0.2f), 0.22f);
            Seal();

            // Kaideler: alçak tanklar bunların üstüne oturur; her biri iki basamaklı, süpürgelikli bir podyum.
            for (int i = 0; i < TankX.Length; i++)
            {
                Box("Teak", P3(TankX[i], FL + Plinth * 0.5f, TankZ), P3(TankW + 0.3f, Plinth, TankD + 0.25f));
                Box("WoodDark", P3(TankX[i], FL + 0.06f, TankZ), P3(TankW + 0.5f, 0.12f, TankD + 0.45f));
                Seal();
            }

        }

        /// <summary>
        /// Güverte tahtaları: dikdörtgen bir alanı uzun tahtalarla döşer. Tahtalar renk değiştirir, uzunlukları ve ek yerleri rastgele,
        /// aralarındaki dar boşluktan koyu zemin görünür. alongX: tahtalar x yönünde uzanır.
        /// </summary>
        private void Boards(float x0, float x1, float z0, float z1, float top, bool alongX, int seed)
        {
            string[] tone = { "DeckA", "DeckB", "DeckC", "DeckD" };
            var rnd = new System.Random(seed);
            const float width = 0.44f, gap = 0.05f, thick = 0.1f;
            // Dolgu tahtaların hemen altında durur (adanın çimi tahtaların boşluğundan görünmesin).
            // (Ada çimi salonun zemininin birkaç santim üstüne kadar çıkar: dolgu onun üstünde, tahtaların 5 mm altında kalmalı.)
            Box("DeckGap", P3((x0 + x1) * 0.5f, top - 0.025f, (z0 + z1) * 0.5f), P3(x1 - x0, 0.04f, z1 - z0));
            float rowLo = alongX ? z0 : x0, rowHi = alongX ? z1 : x1;
            float runLo = alongX ? x0 : z0, runHi = alongX ? x1 : z1;
            for (float row = rowLo; row < rowHi - 0.05f; row += width + gap)
            {
                float rowEnd = Mathf.Min(row + width, rowHi);
                float pos = runLo;
                float first = 0.8f + (float)rnd.NextDouble() * 3f;
                float len = first;
                while (pos < runHi - 0.05f)
                {
                    float end = Mathf.Min(pos + len, runHi);
                    string m = tone[rnd.Next(tone.Length)];
                    float a = pos, b = end - (end < runHi ? gap : 0f);
                    float rc = (row + rowEnd) * 0.5f, rw = rowEnd - row;
                    if (alongX) Box(m, P3((a + b) * 0.5f, top - thick * 0.5f, rc), P3(b - a, thick, rw));
                    else Box(m, P3(rc, top - thick * 0.5f, (a + b) * 0.5f), P3(rw, thick, b - a));
                    pos = end;
                    len = 1.6f + (float)rnd.NextDouble() * 2.6f;
                }
            }
        }

        /// <summary>Çatı: makas, kiriş ve cam. Oyuncu içerideyken silinir; bu yüzden ahşabı da yarı saydam malzemedir.</summary>
        public void Roof()
        {
            float[] xs = PostX;
            foreach (float x in xs)
            {
                Beam("RoofWood", P3(x, EAVE, -HZ - 0.3f), P3(x, RIDGE, 0f), 0.16f);
                Beam("RoofWood", P3(x, EAVE, HZ + 0.3f), P3(x, RIDGE, 0f), 0.16f);
                Beam("RoofWood", P3(x, EAVE - 0.4f, -HZ), P3(x, EAVE - 0.4f, HZ), 0.1f);
                Beam("RoofWood", P3(x, EAVE - 0.4f, 0f), P3(x, RIDGE - 0.3f, 0f), 0.08f);
                Seal();
            }

            Beam("RoofWood", P3(-HX - 0.3f, RIDGE, 0f), P3(HX + 0.3f, RIDGE, 0f), 0.2f);
            Seal();
            foreach (float sz in new[] { -1f, 1f })
            {
                Beam("RoofWood", P3(-HX - 0.3f, EAVE, sz * (HZ + 0.3f)), P3(HX + 0.3f, EAVE, sz * (HZ + 0.3f)), 0.16f);
                Seal();
            }

            for (int i = 0; i + 1 < xs.Length; i++)
                foreach (float sz in new[] { -1f, 1f })
                {
                    Quad("RoofGlass", P3(xs[i], EAVE, sz * (HZ + 0.3f)), P3(xs[i + 1], EAVE, sz * (HZ + 0.3f)), P3(xs[i + 1], RIDGE, 0f), P3(xs[i], RIDGE, 0f));
                    Beam("RoofWood", P3((xs[i] + xs[i + 1]) * 0.5f, EAVE, sz * (HZ + 0.3f)), P3((xs[i] + xs[i + 1]) * 0.5f, RIDGE, 0f), 0.05f);
                    Seal();
                    // Ön cam: kapı duvarının üstü.
                    if (sz < 0f)
                    {
                        Quad("RoofGlass", P3(xs[i], FL + 1.1f, -HZ - 0.2f), P3(xs[i + 1], FL + 1.1f, -HZ - 0.2f), P3(xs[i + 1], EAVE, -HZ - 0.2f), P3(xs[i], EAVE, -HZ - 0.2f));
                        Seal();
                    }
                }

            foreach (float sx in new[] { -1f, 1f })
            {
                kit.Triangle(a["RoofGlass"], P3(sx * 5f, FL + 3f, 0f), P3(sx * (HX + 0.3f), EAVE, -HZ - 0.3f), P3(sx * (HX + 0.3f), EAVE, HZ + 0.3f),
                    P3(sx * (HX + 0.3f), RIDGE, 0f));
                Seal();
            }
        }

        /// <summary>Havuz: su, ön cam, camlı yürüyüş tüneli, resifler, batık, kabarcıklar.</summary>
        public void Pool()
        {
            const float archBottom = FL + 0.56f;
            Box("Slate", P3(0f, FL + 0.1f, 0f), P3(PX * 2f + 0.5f, 0.2f, PZ * 2f + 0.5f));
            Box("Sand", P3(0f, FL + 0.35f, 0f), P3(PX * 2f, 0.3f, PZ * 2f));
            BoxB("Water", P3(0f, SY, 0f), P3(PX * 2f - 0.05f, PH, PZ * 2f - 0.05f));
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Beam("WoodDark", P3(sx * PX, FL, sz * PZ), P3(sx * PX, FL + PH + 0.5f, sz * PZ), 0.22f);
            foreach (float sz in new[] { -1f, 1f })
                Beam("WoodDark", P3(-PX, FL + PH + 0.5f, sz * PZ), P3(PX, FL + PH + 0.5f, sz * PZ), 0.2f);
            foreach (float sx in new[] { -1f, 1f })
                Beam("WoodDark", P3(sx * PX, FL + PH + 0.5f, -PZ), P3(sx * PX, FL + PH + 0.5f, PZ), 0.2f);
            Quad("Glass", P3(-PX, FL + 0.5f, -PZ - 0.03f), P3(PX, FL + 0.5f, -PZ - 0.03f), P3(PX, FL + PH + 0.5f, -PZ - 0.03f),
                P3(-PX, FL + PH + 0.5f, -PZ - 0.03f));

            // Yürüme yolu: ortada düz, uçlarda yokuş (oyuncunun yüksekliği WalkArea'da aynı sayılarla verilir).
            const float flat = StairFlat, foot = StairFoot;
            Box("PlankA", P3(0f, archBottom - 0.05f, 0f), P3(flat * 2f, 0.1f, 2.5f));
            // Tünelin iki ucunda ahşap merdiven: altı basamak, iki yanda korkuluk, üstünde çiçekli kemer.
            const int steps = 6;
            float dx = (foot - flat) / steps;
            foreach (float sx in new[] { -1f, 1f })
            {
                for (int k = 0; k < steps; k++)
                {
                    float topH = 0.56f * (1f - (k + 0.5f) / steps);
                    BoxB(k % 2 == 0 ? "PlankA" : "PlankB", P3(sx * (flat + (k + 0.5f) * dx), FL, 0f), P3(dx, topH, 2.5f));
                }

                foreach (float sz in new[] { -1f, 1f })
                {
                    Beam("WoodDark", P3(sx * flat, FL + 0.56f, sz * 1.3f), P3(sx * flat, FL + 1.5f, sz * 1.3f), 0.09f);
                    Beam("WoodDark", P3(sx * foot, FL, sz * 1.3f), P3(sx * foot, FL + 0.95f, sz * 1.3f), 0.09f);
                    Beam("Teak", P3(sx * flat, FL + 1.5f, sz * 1.3f), P3(sx * foot, FL + 0.95f, sz * 1.3f), 0.06f);
                    Beam("Teak", P3(sx * flat, FL + 1.05f, sz * 1.3f), P3(sx * foot, FL + 0.5f, sz * 1.3f), 0.04f);
                }

                // Çiçekli ahşap kemer: merdivenin ortasında, iki direk ve üstte yarım daire.
                float ax = sx * (flat + foot) * 0.5f;
                const float ar = 1.55f, ay = FL + 1.1f;
                foreach (float sz in new[] { -1f, 1f })
                    Beam("WoodDark", P3(ax, FL, sz * ar), P3(ax, ay, sz * ar), 0.12f);
                for (int k = 0; k < 8; k++)
                {
                    float a0 = k * Mathf.PI / 8f, a1 = (k + 1) * Mathf.PI / 8f;
                    Beam("WoodDark", P3(ax, ay + Mathf.Sin(a0) * ar * 1.05f, Mathf.Cos(a0) * ar), P3(ax, ay + Mathf.Sin(a1) * ar * 1.05f, Mathf.Cos(a1) * ar), 0.11f);
                    if (k > 0) Ball(k % 3 == 0 ? "Pink" : k % 3 == 1 ? "Yellow" : "Coral", P3(ax, ay + Mathf.Sin(a0) * ar * 1.05f + 0.06f, Mathf.Cos(a0) * ar), 0.13f, k);
                    if (k % 2 == 0) Ball("Green", P3(ax + 0.08f, ay + Mathf.Sin(a0) * ar * 1.05f - 0.04f, Mathf.Cos(a0) * ar), 0.14f, k + 20, 0.1f);
                }
            }

            // Kemerler ve cam.
            const int arcs = 16;
            const float tr = 1.55f;
            Vector3 Tp(float x, float angle) => P3(x, archBottom + Mathf.Sin(angle) * tr * 1.05f, Mathf.Cos(angle) * tr);
            float x0 = -PX - 1.1f, span = (PX + 1.1f) * 2f;
            for (int i = 0; i <= arcs; i++)
            {
                float x = x0 + i * span / arcs;
                for (int k = 0; k < 8; k++) Beam("Metal", Tp(x, k * Mathf.PI / 8f), Tp(x, (k + 1) * Mathf.PI / 8f), 0.09f);
            }

            for (int k = 0; k <= 8; k += 2) Beam("Metal", Tp(x0, k * Mathf.PI / 8f), Tp(PX + 1.1f, k * Mathf.PI / 8f), 0.06f);
            for (int i = 0; i < arcs; i++)
            {
                float xa = x0 + i * span / arcs, xb = x0 + (i + 1) * span / arcs;
                for (int k = 0; k < 8; k++)
                    Quad("Glass", Tp(xa, k * Mathf.PI / 8f), Tp(xb, k * Mathf.PI / 8f), Tp(xb, (k + 1) * Mathf.PI / 8f), Tp(xa, (k + 1) * Mathf.PI / 8f));
            }

            // Tünel ağızlarında taş kemer.
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (PX + 1.45f);
                for (int k = 0; k < 8; k++) Beam("RockLight", Tp(x, k * Mathf.PI / 8f), Tp(x, (k + 1) * Mathf.PI / 8f), 0.32f);
                Box("RockLight", P3(x, FL + 0.9f, -tr - 0.05f), P3(0.5f, 1.8f, 0.4f));
                Box("RockLight", P3(x, FL + 0.9f, tr + 0.05f), P3(0.5f, 1.8f, 0.4f));
            }

            // Resifler, kelp, kayalar.
            float sy = SY;
            Reef(P3(-4.8f, sy, -2.2f), 1.4f, 3); Reef(P3(-1.0f, sy, -2.3f), 1.3f, 7); Reef(P3(3.2f, sy, -2.2f), 1.4f, 9); Reef(P3(5.6f, sy, -1.6f), 1.1f, 11);
            Reef(P3(-5.0f, sy, 2.2f), 1.4f, 13); Reef(P3(-1.6f, sy, 2.2f), 1.2f, 15); Reef(P3(1.4f, sy, 2.3f), 1.1f, 17);
            for (int i = 0; i < 9; i++)
                Kelp(i % 2 == 0 ? "Kelp" : "KelpLight", P3(-6.2f + i * 1.45f, sy, i % 2 == 0 ? 2.7f : -2.7f), 1.9f + (i % 3) * 0.5f, 50 + i);
            Rock(P3(-6.3f, sy, 2.5f), P3(0.7f, 1.2f, 0.7f), 71);
            Rock(P3(6.2f, sy, -2.5f), P3(0.8f, 1.5f, 0.7f), 72, true);

            // Batık gemi ve sandık.
            Quaternion tilt = Yaw(-18f) * Quaternion.Euler(0f, 0f, -12f);
            BoxR("Teak", P3(4.4f, sy + 0.55f, 2.0f), P3(2.9f, 0.8f, 1.1f), tilt);
            BoxR("WoodDark", P3(4.4f, sy + 0.95f, 2.0f), P3(3.0f, 0.1f, 1.2f), tilt);
            Beam("WoodDark", P3(4.6f, sy + 0.6f, 2.0f), P3(4.0f, sy + 2.5f, 2.35f), 0.13f);
            Beam("WoodDark", P3(4.2f, sy + 1.9f, 2.2f), P3(4.9f, sy + 2.0f, 1.9f), 0.08f);
            Quad("Cream", P3(4.0f, sy + 2.45f, 2.35f), P3(3.2f, sy + 1.9f, 2.4f), P3(3.3f, sy + 1.3f, 2.3f), P3(4.0f, sy + 1.5f, 2.3f));
            Chest(P3(2.6f, sy, 2.2f), -20f);
            Bubbles(P3(-2.8f, sy + 0.6f, 2.3f), 2.5f, 3);
            Bubbles(P3(5.3f, sy + 0.3f, -2.3f), 2.6f, 5);
            Bubbles(P3(0.2f, sy + 0.4f, 2.5f), 2.5f, 7);
        }

        /// <summary>Havuzda hep yüzen küçük balık sürüsü (satın alınmaz, havuzla birlikte gelir).</summary>
        public void AmbientSchool(int variant)
        {
            string[] bodies = { "Orange", "Yellow", "Teal", "Pink" };
            string[] fins = { "Coral", "FishFin", "Navy", "Coral" };
            for (int i = 0; i < 7; i++)
            {
                var offset = P3((i % 4) * 0.55f - 0.8f, ((i * 7) % 5) * 0.18f - 0.3f, ((i * 5) % 7) * 0.2f - 0.5f);
                SmallFish(bodies[(variant + i) % 4], fins[(variant + i) % 4], offset, 0.5f, 0f);
            }
        }

        /// <summary>Salon eşyaları: bilet kulübesi, banklar, saksılar, kapı dışı fenerleri ve resifleri.</summary>
        public void Furnishings()
        {
            // Bilet kulübesi: kapının dışında, solda. Ziyaretçi içeri girmeden parasını öder. Tezgâh, direkler ve tente ortalıdır.
            const float bx = -4.6f, bz = -9.0f - Out;
            BoxB("Teak", P3(bx, F, bz), P3(2.3f, 1.0f, 0.9f));
            BoxB("PlankA", P3(bx, F + 1.0f, bz), P3(2.5f, 0.1f, 1.1f));
            Seal();
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    Beam("WoodDark", P3(bx + sx * 1.1f, F + 1.1f, bz + sz * 0.45f), P3(bx + sx * 1.1f, F + 2.4f, bz + sz * 0.45f), 0.1f);
                    Seal();
                }

            for (int i = 0; i < 6; i++)
            {
                Box(i % 2 == 0 ? "White" : "Coral", P3(bx - 1.25f + i * 0.5f, F + 2.45f, bz), P3(0.5f, 0.1f, 1.5f));
                Seal();
            }

            FlowerBed(P3(4.6f, F, -9.0f - Out), 2.3f, 7);
            Seal();

            // Dış bahçe: yol tahtaları, fenerler.
            for (float z = -11.0f - Out; z < -7.2f - Out; z += 0.5f)
            {
                Box(((int)(z * 2f)) % 2 == 0 ? "PlankA" : "PlankB", P3(0f, F + 0.08f, z), P3(1.8f, 0.12f, 0.46f));
                Seal();
            }

            Lamp(P3(-1.5f, F, -8.6f - Out), 1.7f);
            Seal();
            Lamp(P3(1.5f, F, -8.6f - Out), 1.7f);
            Seal();

            // Saksılar, büyük bitkiler, bankların hepsi ve fıçılar sahne kurucuda AYRI nesne olarak eklenir (BenchModel vb.): taşınabilsin diye.
            foreach (Vector2 s in SmallPalmSpots)
            {
                Palm(P3(s.x, FL + DeckH, s.y), 0.7f, (int)(s.x * 5f));
                Seal();
            }

            // Havuzun önünde, güvertenin ortasında çiçekli ahşap kemer.
            FlowerArch(P3(0f, FL + DeckH, DeckZ + 0.65f), 0f, 1.0f, 2.3f);
            Seal();

            Reef(P3(-9.0f, F, -8.2f - Out), 1.1f, 31);
            Seal();
            Reef(P3(9.0f, F, -8.2f - Out), 1.1f, 32);
            Seal();
            Rock(P3(-HX - 3.3f, F - 0.2f, 0.5f), P3(1.0f, 0.8f, 0.9f), 61);
            Seal();
            Rock(P3(HX + 3.5f, F - 0.2f, 1.4f), P3(1.1f, 0.9f, 1.0f), 62, true);
            Seal();

            // Köşelerde iki uzun süs tankı, yan duvarlarda banklar, önde resif yatağı.
            for (int i = 0; i < CornerTanks.Length; i++)
            {
                CornerTank(CornerTanks[i], i);
                Seal();
            }

            ReefBed();
        }

        /// <summary>Köşedeki uzun, ince süs tankı: kendi küçük balık sürüsü sahne kurucuda eklenir.</summary>
        private void CornerTank(Vector2 c, int seed)
        {
            float w = CornerW, h = CornerH, d = CornerD;
            float bx = c.x, bz = c.y, floor = FL + DeckH, y0 = floor + Plinth;
            Box("Teak", P3(bx, floor + Plinth * 0.5f, bz), P3(w + 0.3f, Plinth, d + 0.25f));
            Box("WoodDark", P3(bx, floor + 0.06f, bz), P3(w + 0.5f, 0.12f, d + 0.45f));
            Seal();
            Box("Slate", P3(bx, y0 + 0.04f, bz), P3(w + 0.12f, 0.08f, d + 0.12f));
            Box("Sand", P3(bx, y0 + 0.2f, bz), P3(w, 0.24f, d));
            Seal();
            Box("Water", P3(bx, y0 + 0.32f + (h - 0.52f) * 0.5f, bz), P3(w - 0.04f, h - 0.52f, d - 0.04f));
            Seal();
            float x0 = w * 0.5f + 0.04f, z0 = d * 0.5f + 0.04f, top = y0 + h + 0.04f;
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                {
                    Beam("WoodDark", P3(bx + sx * x0, y0, bz + sz * z0), P3(bx + sx * x0, top, bz + sz * z0), 0.11f);
                    Beam("WoodDark", P3(bx + sx * x0, top, bz - z0), P3(bx + sx * x0, top, bz + z0), 0.1f);
                    Beam("WoodDark", P3(bx - x0, top, bz + sz * z0), P3(bx + x0, top, bz + sz * z0), 0.1f);
                }

            Seal();
            foreach (float sz in new[] { -1f, 1f })
                Quad("Glass", P3(bx - w * 0.5f, y0 + 0.1f, bz + sz * (d * 0.5f + 0.02f)), P3(bx + w * 0.5f, y0 + 0.1f, bz + sz * (d * 0.5f + 0.02f)),
                    P3(bx + w * 0.5f, y0 + h, bz + sz * (d * 0.5f + 0.02f)), P3(bx - w * 0.5f, y0 + h, bz + sz * (d * 0.5f + 0.02f)));
            foreach (float sx in new[] { -1f, 1f })
                Quad("Glass", P3(bx + sx * (w * 0.5f + 0.02f), y0 + 0.1f, bz - d * 0.5f), P3(bx + sx * (w * 0.5f + 0.02f), y0 + 0.1f, bz + d * 0.5f),
                    P3(bx + sx * (w * 0.5f + 0.02f), y0 + h, bz + d * 0.5f), P3(bx + sx * (w * 0.5f + 0.02f), y0 + h, bz - d * 0.5f));
            Seal();
            Kelp("Kelp", P3(bx - w * 0.3f, y0 + 0.3f, bz + 0.2f), h * 0.7f, 5 + seed);
            Kelp("KelpLight", P3(bx + w * 0.28f, y0 + 0.3f, bz - 0.1f), h * 0.55f, 8 + seed);
            TubeCoral("Orange", P3(bx, y0 + 0.3f, bz - 0.15f), 0.4f, 3 + seed);
            Rock(P3(bx + w * 0.25f, y0 + 0.3f, bz + 0.2f), P3(0.35f, 0.3f, 0.3f), 21 + seed, seed == 1);
            Seal();
        }

        /// <summary>Girişin hemen önünde, tankların önünde alçak resif yatağı: kum, mercan, taş ve iki ucunda küçük havuz; önü korkuluklu.</summary>
        private void ReefBed()
        {
            float y = FL, z = BedZ, halfX = BedHalfX, depth = BedDepth;
            BoxB("Slate", P3(0f, y, z), P3(halfX * 2f + 0.3f, 0.5f, depth + 0.1f));
            Seal();
            Box("Sand", P3(0f, y + 0.53f, z), P3(halfX * 2f, 0.06f, depth - 0.15f));
            Seal();

            // İki uçta alçak, sığ havuz: su ve içinde mercan.
            foreach (float sx in new[] { -1f, 1f })
            {
                float bx = sx * (halfX - 2.15f);
                Box("Slate", P3(bx, y + 0.7f, z - depth * 0.5f + 0.18f), P3(3.0f, 0.34f, 0.16f));
                Box("Slate", P3(bx, y + 0.7f, z + depth * 0.5f - 0.18f), P3(3.0f, 0.34f, 0.16f));
                Box("Slate", P3(bx - 1.42f, y + 0.7f, z), P3(0.16f, 0.34f, depth - 0.3f));
                Box("Slate", P3(bx + 1.42f, y + 0.7f, z), P3(0.16f, 0.34f, depth - 0.3f));
                Box("Water", P3(bx, y + 0.68f, z), P3(2.7f, 0.2f, depth - 0.5f));
                Seal();
                TubeCoral("Orange", P3(bx - 0.6f, y + 0.56f, z), 0.4f, 31 + (int)sx);
                CoralBranch("Pink", P3(bx + 0.5f, y + 0.56f, z), 0.4f, 33 + (int)sx);
                Starfish("Orange", P3(bx + 0.1f, y + 0.58f, z + 0.2f), 0.7f, 10f);
                Seal();
            }

            // Ortada mercan, taş, yelpaze ve deniz yıldızı.
            var xs = new float[9];
            for (int i = 0; i < xs.Length; i++) xs[i] = -5.6f + i * 1.4f;
            for (int i = 0; i < xs.Length; i++)
            {
                // Yatak kalın: iki sıra, öndekiler biraz öne, arkadakiler biraz arkaya dağılır.
                for (int row = 0; row < 2; row++)
                {
                    float zz = z + (row == 0 ? 0.45f : -0.5f) + ((i * 3 + row) % 5 - 2) * 0.12f;
                    float xx = xs[i] + (row == 0 ? 0f : 0.7f);
                    int k = i + row * 3;
                    if (xx > 5.4f) continue;
                    switch (k % 3)
                    {
                        case 0: Reef(P3(xx, y + 0.56f, zz), 0.5f, 40 + k, 0.5f); break;
                        case 1: Rock(P3(xx, y + 0.56f, zz), P3(0.55f, 0.4f, 0.45f), 50 + k, k % 2 == 0); break;
                        default: FanCoral(k % 2 == 0 ? "Purple" : "Pink", P3(xx, y + 0.56f, zz), 0.6f, 20f * k); break;
                    }
                }

                Seal();
            }

            Starfish("Pink", P3(-1.5f, y + 0.58f, z + 0.35f), 0.7f, 40f);
            Starfish("Orange", P3(1.4f, y + 0.58f, z - 0.3f), 0.7f, 70f);
            Anemone(P3(4.3f, y + 0.56f, z - 0.1f), 0.9f);
            Seal();

            // Korkuluk: önde ve iki uçta direkler, iki sıra tutamak.
            float fz = z - depth * 0.5f - 0.2f;
            const int posts = 15;
            for (int i = 0; i < posts; i++)
            {
                float px = Mathf.Lerp(-halfX - 0.15f, halfX + 0.15f, i / (float)(posts - 1));
                Beam("WoodDark", P3(px, y, fz), P3(px, y + 0.95f, fz), 0.1f);
                if (i + 1 < posts)
                {
                    float nx = Mathf.Lerp(-halfX - 0.15f, halfX + 0.15f, (i + 1) / (float)(posts - 1));
                    Beam("Teak", P3(px, y + 0.9f, fz), P3(nx, y + 0.9f, fz), 0.07f);
                    Beam("Teak", P3(px, y + 0.52f, fz), P3(nx, y + 0.52f, fz), 0.05f);
                }

                Seal();
            }

            foreach (float sx in new[] { -1f, 1f })
            {
                float ex = sx * (halfX + 0.15f);
                Beam("WoodDark", P3(ex, y, z + depth * 0.5f), P3(ex, y + 0.95f, z + depth * 0.5f), 0.1f);
                Beam("Teak", P3(ex, y + 0.9f, fz), P3(ex, y + 0.9f, z + depth * 0.5f), 0.07f);
                Beam("Teak", P3(ex, y + 0.52f, fz), P3(ex, y + 0.52f, z + depth * 0.5f), 0.05f);
                Seal();
            }
        }

        // Ayrı nesne olarak çizilen eşyalar: orijin zeminin üstünde, nesnenin ortasındadır.
        public void BenchModel() => Bench(Vector3.zero, 0f);
        public void BarrelModel() => Barrel(Vector3.zero);
        public void PlanterModel(int seed) => Planter(Vector3.zero, seed);
        public void BigPlantModel(int seed) => BigPlant(Vector3.zero, seed);

        private void Barrel(Vector3 at)
        {
            Cone("Teak", at, 0.36f, 0.3f, 0.5f, 10);
            Cone("Teak", at + P3(0f, 0.5f, 0f), 0.3f, 0.36f, 0.5f, 10);
            Cone("WoodDark", at + P3(0f, 0.18f, 0f), 0.39f, 0.39f, 0.07f, 10);
            Cone("WoodDark", at + P3(0f, 0.8f, 0f), 0.39f, 0.39f, 0.07f, 10);
            Cone("Sand", at + P3(0f, 1.0f, 0f), 0.3f, 0.3f, 0.02f, 10);
        }

        /// <summary>Çiçekli ahşap kemer: iki direk ve üstte yarım daire, üzerinde yaprak ve çiçek. yaw: kemerin açıklığı hangi yönde uzanır.</summary>
        private void FlowerArch(Vector3 at, float yaw, float half, float height)
        {
            Quaternion q = Yaw(yaw);
            float springY = height - half * 1.05f;
            Vector3 W(float x, float y) => at + q * P3(x, y, 0f);
            foreach (float sx in new[] { -1f, 1f })
                Beam("WoodDark", W(sx * half, 0f), W(sx * half, springY), 0.12f);
            for (int k = 0; k < 8; k++)
            {
                float a0 = k * Mathf.PI / 8f, a1 = (k + 1) * Mathf.PI / 8f;
                Beam("WoodDark", W(Mathf.Cos(a0) * half, springY + Mathf.Sin(a0) * half * 1.05f), W(Mathf.Cos(a1) * half, springY + Mathf.Sin(a1) * half * 1.05f), 0.11f);
                if (k > 0)
                {
                    Ball(k % 3 == 0 ? "Pink" : k % 3 == 1 ? "Yellow" : "Coral", W(Mathf.Cos(a0) * half, springY + Mathf.Sin(a0) * half * 1.05f + 0.06f), 0.13f, k);
                    if (k % 2 == 1) Ball("Green", W(Mathf.Cos(a0) * half, springY + Mathf.Sin(a0) * half * 1.05f - 0.04f), 0.16f, k + 20, 0.1f);
                }
            }
        }

        private void Lamp(Vector3 at, float h)
        {
            Cone("WoodDark", at, 0.07f, 0.06f, h, 6);
            Box("Light", at + P3(0f, h + 0.14f, 0f), P3(0.26f, 0.3f, 0.26f));
            Cone("WoodDark", at + P3(0f, h + 0.28f, 0f), 0.22f, 0.02f, 0.14f, 4);
        }

        private void Bench(Vector3 at, float yaw)
        {
            // Sırtsız, dört tahtalı park bankı: kahve oturak, altında iki uzun kiriş, uçlarda mavi-gri çelik ayak çerçevesi.
            Quaternion q = Yaw(yaw);
            const float length = 1.9f, width = 0.52f, seat = 0.44f;
            Vector3 L(float x, float y, float z) => at + q * P3(x, y, z);
            const int slats = 4;
            float slat = (width - (slats - 1) * 0.025f) / slats;
            for (int i = 0; i < slats; i++)
                BoxR("Teak", L(0f, seat, -width * 0.5f + slat * 0.5f + i * (slat + 0.025f)), P3(length, 0.05f, slat), q);
            foreach (float sz in new[] { -1f, 1f })
                BoxR("WoodDark", L(0f, seat - 0.06f, sz * (width * 0.5f - 0.09f)), P3(length - 0.1f, 0.06f, 0.05f), q);
            foreach (float sx in new[] { -1f, 1f })
            {
                float x = sx * (length * 0.5f - 0.22f);
                foreach (float sz in new[] { -1f, 1f })
                    kit.Beam(a["BenchMetal"], L(x, 0f, sz * 0.27f), L(x, seat - 0.03f, sz * 0.2f), 0.065f);
                BoxR("BenchMetal", L(x, 0.17f, 0f), P3(0.05f, 0.05f, 0.5f), q);
                BoxR("BenchMetal", L(x, seat - 0.05f, 0f), P3(0.07f, 0.05f, 0.46f), q);
            }
        }

        /// <summary>Duvar dibinde büyük, gür bitki: ahşap kaplı geniş saksı, kat kat yaprak ve birkaç çiçek.</summary>
        private void BigPlant(Vector3 at, int seed)
        {
            BoxB("WoodDark", at, P3(1.0f, 0.62f, 1.0f));
            BoxB("Teak", at + P3(0f, 0.04f, 0f), P3(0.92f, 0.56f, 0.92f));
            Box("Sand", at + P3(0f, 0.6f, 0f), P3(0.8f, 0.06f, 0.8f));
            Vector3 root = at + P3(0f, 0.62f, 0f);
            // Gür, yuvarlak çalı: üst üste binen yaprak kümeleri, iki ton yeşil.
            Ball("Kelp", root + P3(0f, 0.55f, 0f), 0.62f, seed, 0.16f);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i / 6f + seed * 0.07f) * Mathf.PI * 2f;
                Vector3 off = P3(Mathf.Cos(angle) * 0.38f, 0.5f + (i % 3) * 0.28f, Mathf.Sin(angle) * 0.38f);
                Ball(i % 2 == 0 ? "Green" : "KelpLight", root + off, 0.36f, seed + i, 0.14f);
            }

            Ball("KelpLight", root + P3(0.05f, 1.5f, -0.05f), 0.34f, seed + 3, 0.14f);
            Ball(seed % 2 == 0 ? "Pink" : "Yellow", root + P3(0.34f, 1.05f, 0.26f), 0.1f, seed + 1);
            Ball("Coral", root + P3(-0.3f, 0.85f, -0.28f), 0.1f, seed + 2);
            Ball("Yellow", root + P3(-0.1f, 1.45f, 0.3f), 0.09f, seed + 4);
        }

        private void Planter(Vector3 at, int seed)
        {
            BoxB("Teak", at, P3(0.8f, 0.45f, 0.8f));
            Ball("Green", at + P3(0f, 0.7f, 0f), 0.4f, seed, 0.15f);
            Ball("Yellow", at + P3(0.2f, 0.95f, 0.1f), 0.1f, seed);
            Ball("Pink", at + P3(-0.2f, 0.9f, -0.1f), 0.1f, seed + 1);
        }

        /// <summary>Kıvrık gövdeli, bol yapraklı küçük palmiye; saksısıyla birlikte.</summary>
        private void Palm(Vector3 at, float scale, int seed)
        {
            BoxB("Teak", at, P3(0.9f * scale, 0.5f * scale, 0.9f * scale));
            Vector3 baseTop = at + P3(0f, 0.5f * scale, 0f);
            Vector3 mid = baseTop + P3(0.12f * scale, 1.2f * scale, 0.05f * scale);
            Vector3 top = baseTop + P3(0.05f * scale, 2.4f * scale, 0.1f * scale);
            Beam("WoodDark", baseTop, mid, 0.13f * scale);
            Beam("WoodDark", mid, top, 0.1f * scale);
            for (int i = 0; i < 7; i++)
            {
                float angle = (i / 7f + seed * 0.05f) * Mathf.PI * 2f;
                Vector3 outward = P3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tip = top + outward * 1.15f * scale + P3(0f, -0.55f * scale, 0f);
                Beam(i % 2 == 0 ? "Green" : "KelpLight", top, tip, 0.12f * scale);
            }

            Ball("Green", top + P3(0f, 0.08f * scale, 0f), 0.22f * scale, seed, 0.1f);
        }

        /// <summary>Uzun, alçak çiçeklik: bilet kulübesinin karşısında durur.</summary>
        private void FlowerBed(Vector3 at, float length, int seed)
        {
            BoxB("Teak", at, P3(length, 0.5f, 0.9f));
            Box("Green", at + P3(0f, 0.55f, 0f), P3(length - 0.15f, 0.2f, 0.75f));
            for (int i = 0; i < 6; i++)
            {
                string flower = i % 3 == 0 ? "Pink" : i % 3 == 1 ? "Yellow" : "Coral";
                Ball(flower, at + P3(-length * 0.4f + i * length * 0.16f, 0.78f + (i % 2) * 0.08f, (i % 2 == 0 ? 0.12f : -0.12f)), 0.12f, seed + i);
            }
        }
    }
}
