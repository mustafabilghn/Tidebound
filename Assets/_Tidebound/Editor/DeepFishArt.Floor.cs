using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Üçüncü grup: şeffaf kafalı balık ve dibe yakın yaşayanlar.</summary>
    public static partial class DeepFishArt
    {
        // ---------------------------------------------------------------- Şeffaf kafalı balık

        private static void Barreleye(Shape s)
        {
            const int n = 14;
            var body = new[]
            {
                (-0.40f, 0.022f, 0.036f, -0.032f), (-0.30f, 0.048f, 0.068f, -0.062f), (-0.16f, 0.084f, 0.096f, -0.096f), (0.00f, 0.108f, 0.094f, -0.118f),
                (0.10f, 0.114f, 0.058f, -0.124f)
            };
            Vector3[][] rings = body.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, 0f, n)).ToArray();
            s.Loft(rings, (i, j) => (i * 2 + j) % 3 == 0 ? BarrelScale : BarrelSkin);
            s.Cap(rings[0], V(0f, 0f, -0.43f), BarrelSkin);
            Vector3[] wall = rings[rings.Length - 1];
            for (int j = 0; j < n; j++) s.Tri(BarrelSkin, wall[j], wall[(j + 1) % n], V(0f, -0.01f, 0.105f), V(0f, -0.01f, -0.1f));

            // Başın alt yarısı.
            var chin = new[]
            {
                (0.10f, 0.114f, 0.000f, -0.124f), (0.22f, 0.118f, -0.006f, -0.122f), (0.32f, 0.100f, -0.012f, -0.098f), (0.40f, 0.064f, -0.014f, -0.064f)
            };
            var snout = V(0f, -0.022f, 0.462f);
            Jaw(s, chin, snout, -1f, (i, j) => j > 1 && j < 6 ? BarrelScale : BarrelSkin, BarrelSkin, BarrelSkin);
            Vector3[] rim = Rim(chin, snout);
            s.Tube(rim, i => BarrelScale, 6, Enumerable.Repeat(0.009f, rim.Length).ToArray());
            s.Tube(new[] { V(-0.040f, -0.050f, 0.418f), V(0f, -0.042f, 0.458f), V(0.040f, -0.050f, 0.418f) }, i => Black, 5,
                new[] { 0.004f, 0.007f, 0.004f });

            // Kafanın içinden görünen yeşil, yukarı bakan boru gözler.
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 foot = V(x * 0.046f, -0.030f, 0.215f), head = V(x * 0.058f, 0.098f, 0.262f);
                s.Tube(new[] { foot, Vector3.Lerp(foot, head, 0.5f), head }, i => TubeGreen, 9, new[] { 0.020f, 0.029f, 0.043f });
                s.Ball(LensGreen, head + (head - foot).normalized * 0.012f, V(0.040f, 0.026f, 0.040f), Glowing, 10, 6);
                // Yüzdeki iki koyu nokta göz sanılır; aslında burun delikleridir.
                s.Ball(Black, V(x * 0.028f, -0.028f, 0.440f), Vector3.one * 0.012f);
            }

            // Cam gibi şeffaf kafa.
            var dome = new[]
            {
                (0.08f, 0.114f, 0.004f, 0.140f), (0.18f, 0.130f, -0.002f, 0.186f), (0.28f, 0.120f, -0.008f, 0.176f), (0.37f, 0.086f, -0.012f, 0.122f),
                (0.43f, 0.044f, -0.015f, 0.052f)
            };
            const int half = 10;
            Vector3[][] arcs = dome.Select(k => Enumerable.Range(0, half + 1).Select(j =>
            {
                float a = Mathf.Lerp(-90f, 90f, j / (float)half) * Mathf.Deg2Rad;
                return V(Mathf.Sin(a) * k.Item2, k.Item3 + Mathf.Cos(a) * (k.Item4 - k.Item3), k.Item1);
            }).ToArray()).ToArray();
            for (int i = 0; i + 1 < arcs.Length; i++)
            for (int j = 0; j < half; j++)
                s.Quad(White, arcs[i][j], arcs[i][j + 1], arcs[i + 1][j + 1], arcs[i + 1][j], V(0f, -0.02f, (dome[i].Item1 + dome[i + 1].Item1) * 0.5f),
                    ClearGlass);
            for (int j = 0; j < half; j++)
            {
                s.Tri(White, arcs[0][j], arcs[0][j + 1], V(0f, 0.03f, 0.065f), V(0f, 0.03f, 0.2f), ClearGlass);
                s.Tri(White, arcs[arcs.Length - 1][j], arcs[arcs.Length - 1][j + 1], V(0f, -0.008f, 0.458f), V(0f, -0.008f, 0.35f), ClearGlass);
            }

            // Camın parlaması ve kenarı.
            s.Tube(new[] { V(-0.092f, 0.136f, 0.170f), V(-0.090f, 0.134f, 0.245f), V(-0.072f, 0.112f, 0.325f) }, i => White, 5,
                new[] { 0.002f, 0.0055f, 0.002f });
            s.Tube(new[] { V(-0.050f, 0.172f, 0.180f), V(-0.050f, 0.168f, 0.225f) }, i => White, 5, new[] { 0.003f, 0.003f });
            s.Tube(Enumerable.Range(0, 11).Select(j =>
            {
                float a = Mathf.Lerp(-90f, 90f, j / 10f) * Mathf.Deg2Rad;
                return V(Mathf.Sin(a) * 0.115f, 0.004f + Mathf.Cos(a) * 0.137f, 0.080f);
            }).ToArray(), i => BarrelScale, 6, Enumerable.Repeat(0.010f, 11).ToArray());

            // Geniş yelpaze yüzgeçler.
            foreach (float x in new[] { -1f, 1f })
            {
                Ribbed(s, V(x * 0.095f, -0.072f, 0.035f), BarrelFin, BarrelScale, 0.012f, V(x * 0.255f, -0.045f, 0.055f), V(x * 0.305f, -0.090f, -0.055f),
                    V(x * 0.260f, -0.140f, -0.140f), V(x * 0.150f, -0.140f, -0.165f));
                Ribbed(s, V(x * 0.062f, -0.108f, -0.035f), BarrelFin, BarrelScale, 0.010f, V(x * 0.135f, -0.225f, -0.040f), V(x * 0.150f, -0.245f, -0.125f),
                    V(x * 0.090f, -0.190f, -0.180f));
            }

            Ribbed(s, V(0f, 0.070f, -0.190f), BarrelFin, BarrelScale, 0.010f, V(0f, 0.165f, -0.220f), V(0f, 0.150f, -0.300f), V(0f, 0.065f, -0.305f));
            Ribbed(s, V(0f, 0.000f, -0.385f), BarrelFin, BarrelScale, 0.012f, V(0f, 0.125f, -0.505f), V(0f, 0.052f, -0.545f), V(0f, -0.052f, -0.545f),
                V(0f, -0.125f, -0.505f));
        }

        // ---------------------------------------------------------------- Dumbo ahtapotu

        private static void DumboOctopus(Shape s)
        {
            const int n = 18;
            var dome = new[]
            {
                (-0.075f, 0.185f, 0.168f), (-0.02f, 0.222f, 0.202f), (0.07f, 0.232f, 0.212f), (0.17f, 0.215f, 0.198f), (0.26f, 0.166f, 0.155f),
                (0.32f, 0.098f, 0.092f)
            };
            Vector3[][] rings = dome.Select(k => Enumerable.Range(0, n).Select(j =>
            {
                float a = j / (float)n * Mathf.PI * 2f;
                return V(Mathf.Sin(a) * k.Item2, k.Item1, Mathf.Cos(a) * k.Item3);
            }).ToArray()).ToArray();
            s.Loft(rings, (i, j) => i == 0 ? DumboPale : (i * 5 + j * 7) % 13 == 0 ? DumboPale : DumboSkin);
            s.Cap(rings[rings.Length - 1], V(0f, 0.345f, 0f), DumboSkin);
            for (int j = 0; j < n; j++) s.Tri(DumboWeb, rings[0][j], rings[0][(j + 1) % n], V(0f, -0.06f, 0f), V(0f, 0.1f, 0f));

            // Etek gibi açılan kısa kollar.
            const int arms = 8;
            float[] reach = { 0.135f, 0.215f, 0.285f, 0.352f, 0.395f };
            float[] drop = { -0.055f, -0.150f, -0.212f, -0.234f, -0.196f };
            Vector3 Out(float angle) => V(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            var path = new Vector3[arms][];
            for (int k = 0; k < arms; k++)
            {
                float angle = (k + 0.5f) / arms * Mathf.PI * 2f;
                path[k] = reach.Select((r, i) => Out(angle) * r + Vector3.up * drop[i]).ToArray();
                s.Tube(path[k], i => DumboSkin, 7, new[] { 0.052f, 0.040f, 0.029f, 0.019f, 0.010f });
                for (int i = 1; i <= 3; i++) s.Ball(DumboPale, path[k][i] - Vector3.up * (0.036f - i * 0.008f), Vector3.one * (0.020f - i * 0.003f));
            }

            for (int k = 0; k < arms; k++)
            {
                Vector3[] a = path[k], b = path[(k + 1) % arms];
                float middle = (k + 1f) / arms * Mathf.PI * 2f;

                void Web(Vector3 p0, Vector3 p1, Vector3 p2)
                {
                    float height = (p0.y + p1.y + p2.y) / 3f;
                    s.Tri(DumboSkin, p0, p1, p2, V(0f, height - 0.3f, 0f));
                    s.Tri(DumboWeb, p0, p1, p2, V(0f, height + 0.3f, 0f) + Out(middle) * 0.8f);
                }

                for (int i = 0; i < 2; i++)
                {
                    Web(a[i], b[i], b[i + 1]);
                    Web(a[i], b[i + 1], a[i + 1]);
                }

                Vector3 hollow = Vector3.Lerp((a[3] + b[3]) * 0.5f, (a[2] + b[2]) * 0.5f, 0.6f);
                Web(a[2], a[3], hollow);
                Web(a[2], hollow, b[2]);
                Web(b[2], hollow, b[3]);
            }

            foreach (float x in new[] { -1f, 1f })
            {
                // Fil kulağı gibi yuvarlak yüzgeçler.
                Vector3 Flap(float along, float across, float z) => V(x * (0.318f + along * 0.93f - across * 0.37f), 0.216f + along * 0.37f + across * 0.93f, z);
                Vector3[] Oval(float cx, float long_, float wide, float z, int count) => Enumerable.Range(0, count).Select(j =>
                {
                    float a = j / (float)count * Mathf.PI * 2f;
                    return Flap(cx + Mathf.Cos(a) * long_, Mathf.Sin(a) * wide * (1f + 0.22f * Mathf.Cos(a)), z);
                }).ToArray();
                s.Fin(DumboSkin, 0.056f, Oval(0f, 0.162f, 0.070f, -0.025f, 12));
                s.Fin(DumboPale, 0.016f, Oval(0.040f, 0.096f, 0.037f, 0.012f, 10));
                // İri, sevimli gözler ve yanaklar.
                Eye(s, V(x * 0.108f, 0.075f, 0.178f), V(x * 0.22f, 0.04f, 1f), 0.066f, White);
                s.Ball(DumboWeb, V(x * 0.168f, -0.002f, 0.142f), V(0.030f, 0.018f, 0.020f));
            }

            s.Tube(new[] { V(-0.036f, 0.006f, 0.214f), V(0f, -0.016f, 0.222f), V(0.036f, 0.006f, 0.214f) }, i => DumboWeb, 6,
                new[] { 0.006f, 0.009f, 0.006f });
        }

        // ---------------------------------------------------------------- Dev izopod

        private static void GiantIsopod(Shape s)
        {
            const int around = 12;
            float Oval(float z) => Mathf.Sqrt(Mathf.Max(0.04f, 1f - z * z / (0.52f * 0.52f)));

            Vector3[] Arc(float z, float wide, float high) => Enumerable.Range(0, around + 1).Select(j =>
            {
                float a = Mathf.Lerp(-100f, 100f, j / (float)around) * Mathf.Deg2Rad;
                return V(Mathf.Sin(a) * wide, Mathf.Cos(a) * high, z);
            }).ToArray();

            // Kiremit gibi üst üste binen zırh halkaları.
            float[] cuts = { 0.275f, 0.205f, 0.135f, 0.065f, -0.005f, -0.075f, -0.140f, -0.195f, -0.240f, -0.285f };
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                float front = cuts[i], back = cuts[i + 1] - 0.014f, middle = (front + back) * 0.5f;
                Vector3[][] arcs =
                {
                    Arc(front, 0.200f * Oval(front) * 0.93f, 0.135f * Oval(front) * 0.90f),
                    Arc(middle, 0.200f * Oval(middle) * 1.02f, 0.135f * Oval(middle) * 1.05f),
                    Arc(back, 0.200f * Oval(back) * 1.07f, 0.135f * Oval(back) * 1.10f)
                };
                for (int k = 0; k < 2; k++)
                for (int j = 0; j < around; j++)
                    s.Quad(k == 1 && j % 4 == 0 ? IsoSeam : IsoShell, arcs[k][j], arcs[k][j + 1], arcs[k + 1][j + 1], arcs[k + 1][j],
                        V(0f, -0.02f, (front + back) * 0.5f));
                s.Tube(arcs[2], j => IsoSeam, 5, Enumerable.Repeat(0.0085f, around + 1).ToArray());

                // Karın.
                s.Quad(IsoBelly, arcs[0][0], arcs[0][around], arcs[2][around], arcs[2][0], V(0f, 0.1f, middle));
            }

            // Baş kalkanı.
            float[] head = { 0.262f, 0.330f, 0.390f, 0.430f };
            float[] wideHead = { 0.168f, 0.150f, 0.112f, 0.070f };
            float[] highHead = { 0.108f, 0.098f, 0.074f, 0.046f };
            Vector3[][] shield = head.Select((z, i) => Arc(z, wideHead[i], highHead[i])).ToArray();
            for (int i = 0; i + 1 < shield.Length; i++)
            for (int j = 0; j < around; j++)
                s.Quad(IsoShell, shield[i][j], shield[i][j + 1], shield[i + 1][j + 1], shield[i + 1][j], V(0f, -0.02f, (head[i] + head[i + 1]) * 0.5f));
            for (int i = 0; i + 1 < shield.Length; i++)
                s.Quad(IsoBelly, shield[i][0], shield[i][around], shield[i + 1][around], shield[i + 1][0], V(0f, 0.1f, head[i]));
            for (int j = 0; j < around; j++) s.Tri(IsoShell, shield[3][j], shield[3][j + 1], V(0f, -0.004f, 0.458f), V(0f, 0f, 0.38f));

            foreach (float x in new[] { -1f, 1f })
            {
                // İri, ışığı yansıtan gözler.
                s.Ball(Black, V(x * 0.088f, 0.052f, 0.396f), V(0.048f, 0.032f, 0.040f), Paint, 10, 6);
                s.Ball(BlueGlow, V(x * 0.098f, 0.070f, 0.420f), V(0.014f, 0.010f, 0.012f), Glowing);
                s.Ball(White, V(x * 0.078f, 0.084f, 0.400f), Vector3.one * 0.007f);

                // Uzun ve kısa duyargalar.
                s.Tube(new[] { V(x * 0.045f, 0.020f, 0.440f), V(x * 0.150f, 0.085f, 0.545f), V(x * 0.275f, 0.075f, 0.565f), V(x * 0.375f, 0.020f, 0.515f),
                    V(x * 0.425f, -0.040f, 0.440f) }, i => IsoSeam, 6, new[] { 0.014f, 0.011f, 0.008f, 0.006f, 0.003f });
                s.Tube(new[] { V(x * 0.018f, 0.004f, 0.445f), V(x * 0.040f, 0.030f, 0.505f), V(x * 0.075f, 0.015f, 0.535f) }, i => IsoSeam, 5,
                    new[] { 0.009f, 0.007f, 0.003f });

                for (int k = 0; k < 7; k++)
                {
                    float z = 0.238f - k * 0.066f, w = 0.200f * Oval(z);
                    var hip = V(x * w * 0.72f, -0.012f, z);
                    var knee = V(x * (w + 0.062f), -0.014f, z - 0.010f - k * 0.004f);
                    var foot = V(x * (w + 0.082f), -0.108f, z - 0.026f - k * 0.010f);
                    s.Tube(new[] { hip, knee }, i => IsoBelly, 6, new[] { 0.020f, 0.015f });
                    s.Tube(new[] { knee, foot }, i => IsoSeam, 6, new[] { 0.015f, 0.004f });
                    s.Ball(IsoBelly, knee, Vector3.one * 0.017f);
                }

                // Kuyruk yanı kürekleri.
                s.Fin(IsoSeam, 0.020f, V(x * 0.130f, 0.020f, -0.285f), V(x * 0.200f, 0.004f, -0.350f), V(x * 0.215f, -0.010f, -0.435f),
                    V(x * 0.165f, -0.008f, -0.425f), V(x * 0.135f, 0.008f, -0.340f));
            }

            // Dikenli geniş kuyruk kalkanı.
            s.Fin(IsoShell, 0.085f, V(-0.158f, 0.030f, -0.270f), V(-0.150f, 0.018f, -0.385f), V(-0.112f, 0.008f, -0.490f), V(-0.072f, 0.014f, -0.445f),
                V(-0.036f, 0.010f, -0.505f), V(0f, 0.014f, -0.452f), V(0.036f, 0.010f, -0.505f), V(0.072f, 0.014f, -0.445f), V(0.112f, 0.008f, -0.490f),
                V(0.150f, 0.018f, -0.385f), V(0.158f, 0.030f, -0.270f), V(0f, 0.050f, -0.245f));
            s.Tube(new[] { V(0f, 0.090f, -0.280f), V(0f, 0.058f, -0.370f), V(0f, 0.022f, -0.445f) }, i => IsoSeam, 5, new[] { 0.010f, 0.008f, 0.003f });
        }

        // ---------------------------------------------------------------- Dev örümcek yengeç

        private static void SpiderCrab(Shape s)
        {
            const int n = 14;
            var shell = new[]
            {
                (-0.165f, 0.072f, 0.062f, -0.048f), (-0.100f, 0.135f, 0.112f, -0.068f), (0.000f, 0.152f, 0.125f, -0.076f), (0.090f, 0.112f, 0.096f, -0.062f),
                (0.165f, 0.062f, 0.066f, -0.040f)
            };
            Vector3[][] rings = shell.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, 0f, n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up < -0.4f) return CrabPale;
                return (i * 3 + j * 5) % 8 == 0 ? CrabDark : CrabShell;
            });
            s.Cap(rings[0], V(0f, 0.010f, -0.195f), CrabShell);
            s.Cap(rings[rings.Length - 1], V(0f, 0.020f, 0.205f), CrabShell);

            foreach (var (at, size) in new[]
                     {
                         (V(0f, 0.122f, -0.015f), 0.060f), (V(0.075f, 0.098f, -0.060f), 0.045f), (V(-0.075f, 0.098f, -0.060f), 0.045f),
                         (V(0.070f, 0.095f, 0.050f), 0.036f), (V(-0.070f, 0.095f, 0.050f), 0.036f), (V(0f, 0.095f, -0.110f), 0.040f)
                     })
                s.Cone(CrabDark, at - V(0f, 0.008f, 0f), at + V(at.x * 0.45f, size, -0.010f), size * 0.42f, 5);

            foreach (float x in new[] { -1f, 1f })
            {
                // Burun dikenleri, saplı gözler, ağız.
                s.Cone(CrabShell, V(x * 0.025f, 0.042f, 0.178f), V(x * 0.068f, 0.072f, 0.292f), 0.020f, 6);
                s.Tube(new[] { V(x * 0.048f, 0.050f, 0.150f), V(x * 0.092f, 0.112f, 0.186f) }, i => CrabPale, 6, new[] { 0.016f, 0.012f });
                Eye(s, V(x * 0.096f, 0.124f, 0.192f), V(x * 0.45f, 0.20f, 1f), 0.030f, White);
                s.Ball(CrabPale, V(x * 0.028f, -0.022f, 0.180f), V(0.022f, 0.028f, 0.018f));

                // Dört çift uzun, boğumlu bacak.
                for (int k = 0; k < 4; k++)
                {
                    float z = 0.055f - k * 0.056f;
                    float swing = 0.115f - k * 0.095f;
                    var hip = V(x * 0.115f, -0.018f, z);
                    var knee = V(x * (0.330f + k * 0.012f), 0.190f - k * 0.008f, z + swing);
                    var ankle = V(x * (0.505f + k * 0.010f), -0.005f, z + swing * 1.85f);
                    var toe = V(x * (0.545f + k * 0.008f), -0.300f, z + swing * 2.35f);
                    s.Tube(new[] { hip, Vector3.Lerp(hip, knee, 0.5f), knee }, i => CrabShell, 6, new[] { 0.030f, 0.026f, 0.022f });
                    s.Ball(CrabPale, knee, Vector3.one * 0.028f);
                    s.Tube(new[] { knee, Vector3.Lerp(knee, ankle, 0.28f), ankle }, i => i == 0 ? CrabPale : CrabShell, 6, new[] { 0.022f, 0.020f, 0.015f });
                    s.Ball(CrabPale, ankle, Vector3.one * 0.020f);
                    s.Tube(new[] { ankle, Vector3.Lerp(ankle, toe, 0.6f), toe }, i => i == 0 ? CrabShell : CrabDark, 6, new[] { 0.015f, 0.010f, 0.002f });
                }

                // Uzun kıskaç kolları.
                var shoulder = V(x * 0.085f, -0.020f, 0.115f);
                var elbow = V(x * 0.275f, 0.085f, 0.255f);
                var wrist = V(x * 0.235f, 0.000f, 0.430f);
                var palm = V(x * 0.165f, -0.020f, 0.525f);
                s.Tube(new[] { shoulder, elbow }, i => CrabShell, 7, new[] { 0.030f, 0.025f });
                s.Ball(CrabPale, elbow, Vector3.one * 0.032f);
                s.Tube(new[] { elbow, wrist }, i => CrabShell, 7, new[] { 0.026f, 0.022f });
                s.Ball(CrabPale, wrist, Vector3.one * 0.027f);
                s.Tube(new[] { wrist, Vector3.Lerp(wrist, palm, 0.55f), palm }, i => CrabShell, 7, new[] { 0.028f, 0.048f, 0.030f });
                s.Tube(new[] { palm + V(x * -0.004f, 0.022f, 0f), V(x * 0.120f, 0.012f, 0.585f), V(x * 0.082f, -0.012f, 0.615f) }, i => i == 0 ? CrabPale : Bone, 6,
                    new[] { 0.020f, 0.014f, 0.002f });
                s.Tube(new[] { palm + V(x * 0.004f, -0.020f, -0.004f), V(x * 0.108f, -0.060f, 0.575f), V(x * 0.080f, -0.036f, 0.610f) },
                    i => i == 0 ? CrabPale : Bone, 6, new[] { 0.017f, 0.012f, 0.002f });
            }
        }

        // ---------------------------------------------------------------- Blobfish

        private static void Blobfish(Shape s)
        {
            const int n = 18;
            var body = new[]
            {
                (-0.38f, 0.026f, 0.040f, -0.040f, 0f), (-0.28f, 0.062f, 0.078f, -0.082f, 0f), (-0.15f, 0.122f, 0.132f, -0.132f, 0f),
                (0.00f, 0.184f, 0.180f, -0.172f, 0f), (0.14f, 0.222f, 0.210f, -0.200f, 0f), (0.25f, 0.212f, 0.192f, -0.212f, 0f),
                (0.325f, 0.162f, 0.138f, -0.192f, -0.020f)
            };
            Vector3[][] rings = body.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, k.Item5, n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up < -0.35f) return BlobPale;
                return (i * 7 + j * 3) % 17 == 0 ? BlobShade : BlobSkin;
            });
            s.Cap(rings[0], V(0f, 0f, -0.40f), BlobSkin);
            s.Cap(rings[rings.Length - 1], V(0f, -0.030f, 0.372f), BlobSkin);

            // Meşhur sarkık burun.
            s.Tube(new[] { V(0f, 0.095f, 0.305f), V(0f, 0.050f, 0.372f), V(0f, -0.018f, 0.408f), V(0f, -0.070f, 0.408f) }, i => BlobSkin, 10,
                new[] { 0.032f, 0.050f, 0.068f, 0.050f });

            // Aşağı bükük kalın dudaklar.
            Vector3[] Lips(float corner, float rise, float middle, float depth) => new[]
            {
                V(-0.168f, corner, depth - 0.115f), V(-0.108f, rise, depth - 0.022f), V(-0.050f, middle, depth), V(0f, middle - 0.004f, depth + 0.008f),
                V(0.050f, middle, depth), V(0.108f, rise, depth - 0.022f), V(0.168f, corner, depth - 0.115f)
            };
            s.Tube(Lips(-0.162f, -0.100f, -0.078f, 0.368f), i => BlobShade, 8, new[] { 0.010f, 0.020f, 0.024f, 0.024f, 0.024f, 0.020f, 0.010f });
            s.Tube(Lips(-0.186f, -0.140f, -0.124f, 0.362f), i => BlobPale, 8, new[] { 0.010f, 0.022f, 0.028f, 0.030f, 0.028f, 0.022f, 0.010f });

            foreach (float x in new[] { -1f, 1f })
            {
                // Küçük, mahzun gözler ve düşük göz kapakları.
                Eye(s, V(x * 0.108f, 0.072f, 0.330f), V(x * 0.35f, 0.02f, 1f), 0.036f, White);
                s.Tube(new[] { V(x * 0.064f, 0.126f, 0.338f), V(x * 0.114f, 0.116f, 0.366f), V(x * 0.160f, 0.082f, 0.338f) }, i => BlobSkin, 8,
                    new[] { 0.009f, 0.015f, 0.010f });
                // Minik yüzgeçler.
                s.Fin(BlobSkin, 0.060f, V(x * 0.180f, -0.060f, 0.090f), V(x * 0.262f, -0.085f, 0.060f), V(x * 0.310f, -0.135f, 0.005f),
                    V(x * 0.310f, -0.188f, -0.050f), V(x * 0.270f, -0.205f, -0.085f), V(x * 0.212f, -0.190f, -0.080f), V(x * 0.165f, -0.130f, -0.015f));
            }

            Ribbed(s, V(0f, 0f, -0.360f), BlobShade, BlobSkin, 0.018f, V(0f, 0.095f, -0.455f), V(0f, 0.040f, -0.500f), V(0f, -0.040f, -0.500f),
                V(0f, -0.095f, -0.455f));
        }
    }
}
