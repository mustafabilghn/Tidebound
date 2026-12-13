using System;
using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Son grup: kaşalot, coelacanth, üç ayaklı balık ve chimaera.</summary>
    public static partial class DeepFishArt
    {
        /// <summary>Kuyruktan başa sıralı kesitlerin (z, yarı en, üst, alt) verilen z'deki ara değeri.</summary>
        private static (float wide, float top, float bottom) Section((float z, float wide, float top, float bottom)[] hull, float z)
        {
            int i = 1;
            while (i < hull.Length - 1 && hull[i].z < z) i++;
            var (a, b) = (hull[i - 1], hull[i]);
            float t = Mathf.InverseLerp(a.z, b.z, z);
            return (Mathf.Lerp(a.wide, b.wide, t), Mathf.Lerp(a.top, b.top, t), Mathf.Lerp(a.bottom, b.bottom, t));
        }

        /// <summary>Gövde yüzeyinde bir nokta; açı tepeden (0) yana doğru ölçülür, "grow" yüzeyin hafif dışına taşır.</summary>
        private static Vector3 OnHull((float z, float wide, float top, float bottom)[] hull, float z, float degrees, float grow = 1.03f, float power = 2f)
        {
            var (wide, top, bottom) = Section(hull, z);
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            s = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power);
            c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power);
            return V(s * wide * grow, c * (c >= 0f ? top : -bottom) * grow, z);
        }

        // ---------------------------------------------------------------- Kaşalot

        private static void SpermWhale(Shape s)
        {
            const int n = 18;
            var hull = new[]
            {
                (-0.405f, 0.026f, 0.030f, -0.026f), (-0.340f, 0.040f, 0.050f, -0.044f), (-0.260f, 0.068f, 0.082f, -0.076f), (-0.150f, 0.106f, 0.120f, -0.114f),
                (-0.030f, 0.132f, 0.142f, -0.132f), (0.080f, 0.138f, 0.148f, -0.114f), (0.150f, 0.136f, 0.152f, -0.082f), (0.250f, 0.130f, 0.158f, -0.064f),
                (0.360f, 0.126f, 0.162f, -0.060f), (0.440f, 0.120f, 0.160f, -0.060f), (0.486f, 0.096f, 0.138f, -0.046f)
            };

            // Kesitler kuyrukta yuvarlak, başta köşeli: kaşalotu tanıtan kutu kafa.
            float Power(float z) => Mathf.Lerp(2f, 3.6f, Mathf.InverseLerp(0.02f, 0.30f, z));
            Vector3[][] rings = hull.Select(k => Enumerable.Range(0, n).Select(j =>
                OnHull(hull, k.Item1, j / (float)n * 360f, 1f, Power(k.Item1))).ToArray()).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up < -0.75f) return i >= 5 ? WhaleLip : WhaleBelly;
                if (up > 0.45f) return WhaleBack;
                return up < -0.45f ? WhaleBelly : WhaleSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.43f), WhaleSide);
            s.Cap(rings[rings.Length - 1], V(0f, 0.046f, 0.506f), WhaleSide);

            // İnce, uzun alt çene ve dişleri.
            var jaw = new[] { (0.060f, 0.072f, -0.070f, -0.128f), (0.170f, 0.048f, -0.082f, -0.134f), (0.290f, 0.031f, -0.092f, -0.130f), (0.400f, 0.022f, -0.092f, -0.118f) };
            Vector3[][] chin = jaw.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, (k.Item3 + k.Item4) * 0.5f, 12)).ToArray();
            s.Loft(chin, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / 12f * Mathf.PI * 2f);
                return up > 0.4f ? WhaleLip : up > -0.3f ? WhaleSide : WhaleBelly;
            });
            s.Cap(chin[0], V(0f, -0.099f, 0.04f), WhaleSide);
            s.Cap(chin[chin.Length - 1], V(0f, -0.103f, 0.445f), WhaleLip);
            foreach (float x in new[] { -1f, 1f })
            for (int k = 0; k < 9; k++)
            {
                float t = k / 8f, z = Mathf.Lerp(0.165f, 0.405f, t);
                var foot = V(x * Mathf.Lerp(0.036f, 0.015f, t), -0.091f, z);
                s.Cone(Bone, foot, foot + V(x * 0.006f, 0.030f - t * 0.006f, 0f), 0.0075f, 5);
            }

            // Ağız boşluğunun koyu dibi.
            s.Ball(Mouth, V(0f, -0.070f, 0.150f), V(0.066f, 0.018f, 0.085f));

            foreach (float x in new[] { -1f, 1f })
            {
                // Ağzın arkasında küçük, sevimli göz.
                var at = OnHull(hull, 0.125f, x * 112f, 0.99f, Power(0.125f));
                Eye(s, at, V(x, 0.02f, 0.25f), 0.030f, White);
                s.Tube(new[] { at + V(x * 0.006f, 0.030f, -0.036f), at + V(x * 0.016f, 0.042f, 0.002f), at + V(x * 0.006f, 0.030f, 0.040f) }, i => WhaleBack, 6,
                    new[] { 0.005f, 0.009f, 0.005f });

                // Beyaz üst dudak: ağzı belli eder.
                s.Tube(new[] { 0.135f, 0.230f, 0.330f, 0.420f, 0.484f }.Select(z => OnHull(hull, z, x * 138f, 1.012f, Power(z))).ToArray(),
                    i => WhaleLip, 5, new[] { 0.002f, 0.007f, 0.009f, 0.009f, 0.007f });

                // Buruşuk deri çizgileri.
                foreach (float degrees in new[] { 78f, 96f, 114f })
                {
                    float shift = (degrees - 96f) * 0.0012f;
                    var line = Enumerable.Range(0, 6).Select(i => OnHull(hull, -0.235f + i * 0.042f + shift, x * degrees, 1.012f)).ToArray();
                    s.Tube(line, i => WhaleBack, 4, new[] { 0.0012f, 0.0035f, 0.0040f, 0.0040f, 0.0035f, 0.0012f });
                }

                // Kürek gibi kısa yan yüzgeç.
                s.Fin(WhaleFin, 0.030f, V(x * 0.108f, -0.062f, 0.065f), V(x * 0.185f, -0.118f, 0.038f), V(x * 0.232f, -0.166f, -0.015f),
                    V(x * 0.214f, -0.182f, -0.052f), V(x * 0.158f, -0.150f, -0.048f), V(x * 0.100f, -0.094f, -0.008f));

                // Yatay kuyruk paleti: balıklardan farklı, iki yana açılır.
                s.Fin(WhaleFin, 0.030f, V(0f, 0.004f, -0.385f), V(x * 0.075f, 0.004f, -0.415f), V(x * 0.170f, 0.008f, -0.458f), V(x * 0.245f, 0.012f, -0.530f),
                    V(x * 0.165f, 0.008f, -0.522f), V(x * 0.075f, 0.004f, -0.508f), V(0f, 0.004f, -0.485f));

                // Dev kalamarlarla boğuşmaktan kalan vantuz izleri.
                var scar = OnHull(hull, 0.345f, x * (x < 0f ? 72f : 88f), 1.012f, Power(0.345f));
                s.Torus(WhaleScar, scar, Vector3.right, 0.022f, 0.0028f, 10);
                s.Torus(WhaleScar, OnHull(hull, 0.295f, x * (x < 0f ? 96f : 66f), 1.012f, Power(0.295f)), Vector3.right, 0.014f, 0.0024f, 9);
                s.Tube(new[] { OnHull(hull, 0.385f, x * 66f, 1.012f, Power(0.385f)), OnHull(hull, 0.425f, x * 84f, 1.012f, Power(0.425f)),
                    OnHull(hull, 0.458f, x * 92f, 1.012f, Power(0.458f)) }, i => WhaleScar, 4, new[] { 0.001f, 0.003f, 0.001f });
            }

            // Ağız çizgisi, hava deliği ve sırttaki tümsekler.
            s.Tube(new[] { V(-0.028f, 0.159f, 0.430f), V(-0.052f, 0.162f, 0.405f), V(-0.062f, 0.160f, 0.372f) }, i => Black, 5, new[] { 0.003f, 0.008f, 0.003f });
            s.Fin(WhaleFin, 0.040f, V(0f, 0.105f, -0.100f), V(0f, 0.160f, -0.172f), V(0f, 0.152f, -0.200f), V(0f, 0.092f, -0.222f));
            foreach (var (z, size) in new[] { (-0.250f, 0.026f), (-0.300f, 0.019f), (-0.342f, 0.013f) })
            {
                var top = OnHull(hull, z, 0f, 0.96f);
                s.Cone(WhaleFin, top, top + V(0f, size, -size * 0.6f), size * 0.8f, 6);
            }
        }

        // ---------------------------------------------------------------- Coelacanth

        private static void Coelacanth(Shape s)
        {
            const int n = 18;
            var hull = new[]
            {
                (-0.370f, 0.024f, 0.038f, -0.036f), (-0.300f, 0.038f, 0.056f, -0.052f), (-0.220f, 0.056f, 0.082f, -0.074f), (-0.100f, 0.086f, 0.126f, -0.106f),
                (0.040f, 0.101f, 0.146f, -0.126f), (0.170f, 0.099f, 0.136f, -0.123f), (0.270f, 0.089f, 0.113f, -0.106f), (0.360f, 0.069f, 0.081f, -0.076f),
                (0.430f, 0.041f, 0.041f, -0.039f)
            };

            // İri pullar için ara kesitler.
            Vector3[][] rings = Enumerable.Range(0, 23).Select(i =>
            {
                float z = Mathf.Lerp(-0.370f, 0.430f, i / 22f);
                return Enumerable.Range(0, n).Select(j => OnHull(hull, z, j / (float)n * 360f, 1f)).ToArray();
            }).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up < -0.62f) return CoelaBelly;
                if (i > 17) return CoelaBack;
                return (i + j) % 2 == 0 ? CoelaBack : CoelaSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.395f), CoelaBack);
            s.Cap(rings[rings.Length - 1], V(0f, -0.004f, 0.465f), CoelaBack);

            // Beyaz benekler: her coelacanth'ta farklı olan imzası.
            var spots = new[]
            {
                (0.300f, 40f, 0.011f), (0.205f, 70f, 0.017f), (0.140f, 30f, 0.012f), (0.095f, 104f, 0.015f), (0.045f, 58f, 0.021f), (-0.005f, 22f, 0.013f),
                (-0.045f, 90f, 0.014f), (-0.095f, 44f, 0.017f), (-0.145f, 108f, 0.011f), (-0.180f, 66f, 0.015f), (-0.250f, 36f, 0.012f), (-0.290f, 90f, 0.011f),
                (0.150f, 122f, 0.011f), (0.335f, 96f, 0.010f), (-0.010f, 130f, 0.010f)
            };
            foreach (float x in new[] { -1f, 1f })
            for (int k = 0; k < spots.Length; k++)
            {
                var (z, degrees, size) = spots[x < 0f ? k : (k + 4) % spots.Length];
                float at = spots[k].Item1, angle = spots[k].Item2;
                float turn = x * (x < 0f ? angle : angle + 9f);
                s.Ball(CoelaSpot, OnHull(hull, at, turn, 0.972f), V(0.005f, size * 0.72f, size * 0.85f));
                if (k % 2 == 0) s.Ball(CoelaSpot, OnHull(hull, at - size * 0.8f, turn + x * 8f, 0.972f), V(0.004f, size * 0.45f, size * 0.5f));
            }

            foreach (float x in new[] { -1f, 1f })
            {
                // Yeşil parlayan iri göz.
                Eye(s, OnHull(hull, 0.338f, x * 66f, 0.95f), V(x * 0.85f, 0.12f, 0.45f), 0.037f, CoelaEye);
                // Solungaç kapağı.
                s.Tube(new[] { OnHull(hull, 0.250f, x * 38f), OnHull(hull, 0.222f, x * 80f), OnHull(hull, 0.232f, x * 125f), OnHull(hull, 0.262f, x * 158f) },
                    i => CoelaRay, 5, new[] { 0.004f, 0.008f, 0.008f, 0.004f });
                // Aşağı kıvrık geniş ağız.
                s.Tube(new[] { OnHull(hull, 0.428f, x * 100f, 1.02f), OnHull(hull, 0.375f, x * 112f, 1.03f), OnHull(hull, 0.312f, x * 122f, 1.03f) }, i => CoelaLip, 6,
                    new[] { 0.009f, 0.008f, 0.004f });

                // Etli saplı yüzgeçler: kollar ve bacaklar gibi.
                Lobe(s, V(x * 0.082f, -0.052f, 0.195f), V(x * 0.150f, -0.108f, 0.140f), 0.030f, V(x * 0.232f, -0.095f, 0.085f), V(x * 0.248f, -0.145f, 0.050f),
                    V(x * 0.228f, -0.200f, 0.050f), V(x * 0.178f, -0.215f, 0.085f));
                Lobe(s, V(x * 0.058f, -0.108f, -0.005f), V(x * 0.098f, -0.162f, -0.040f), 0.024f, V(x * 0.150f, -0.175f, -0.095f), V(x * 0.135f, -0.225f, -0.108f),
                    V(x * 0.095f, -0.240f, -0.075f));
            }

            s.Tube(new[] { V(-0.030f, -0.026f, 0.447f), V(0f, -0.022f, 0.464f), V(0.030f, -0.026f, 0.447f) }, i => CoelaLip, 6, new[] { 0.008f, 0.009f, 0.008f });

            // Dikenli ön sırt yüzgeci, saplı arka sırt ve karın yüzgeçleri.
            Ribbed(s, V(0f, 0.125f, 0.050f), CoelaFin, CoelaRay, 0.012f, V(0f, 0.268f, 0.075f), V(0f, 0.272f, 0.015f), V(0f, 0.235f, -0.040f),
                V(0f, 0.168f, -0.065f));
            Lobe(s, V(0f, 0.095f, -0.140f), V(0f, 0.158f, -0.178f), 0.024f, V(0f, 0.232f, -0.180f), V(0f, 0.228f, -0.238f), V(0f, 0.182f, -0.262f));
            Lobe(s, V(0f, -0.085f, -0.160f), V(0f, -0.148f, -0.196f), 0.024f, V(0f, -0.222f, -0.198f), V(0f, -0.218f, -0.256f), V(0f, -0.172f, -0.280f));

            // Üç loblu kuyruk.
            foreach (float up in new[] { 1f, -1f })
                Ribbed(s, V(0f, up * 0.028f, -0.300f), CoelaFin, CoelaRay, 0.014f, V(0f, up * 0.150f, -0.335f), V(0f, up * 0.165f, -0.410f),
                    V(0f, up * 0.115f, -0.462f), V(0f, up * 0.040f, -0.450f));
            s.Tube(new[] { V(0f, 0f, -0.360f), V(0f, 0f, -0.460f) }, i => CoelaSide, 8, new[] { 0.026f, 0.017f });
            Ribbed(s, V(0f, 0f, -0.445f), CoelaFin, CoelaRay, 0.012f, V(0f, 0.058f, -0.520f), V(0f, 0.022f, -0.550f), V(0f, -0.022f, -0.550f),
                V(0f, -0.058f, -0.520f));
        }

        /// <summary>Etli bir sap ve ucunda yelpaze.</summary>
        private static void Lobe(Shape s, Vector3 root, Vector3 wrist, float thick, params Vector3[] tips)
        {
            s.Tube(new[] { root, Vector3.Lerp(root, wrist, 0.6f), wrist }, i => CoelaSide, 8, new[] { thick, thick * 0.95f, thick * 0.6f });
            Ribbed(s, Vector3.Lerp(root, wrist, 0.8f), CoelaFin, CoelaRay, 0.011f, tips);
        }

        // ---------------------------------------------------------------- Üç ayaklı balık

        private static void TripodFish(Shape s)
        {
            const int n = 14;
            var hull = new[]
            {
                (-0.300f, 0.016f, 0.022f, -0.020f), (-0.200f, 0.028f, 0.038f, -0.034f), (-0.060f, 0.048f, 0.062f, -0.056f), (0.090f, 0.062f, 0.078f, -0.070f),
                (0.220f, 0.064f, 0.072f, -0.068f), (0.320f, 0.054f, 0.054f, -0.052f), (0.400f, 0.036f, 0.030f, -0.036f)
            };
            Vector3[][] rings = hull.Select(k => Enumerable.Range(0, n).Select(j => OnHull(hull, k.Item1, j / (float)n * 360f, 1f)).ToArray()).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up > 0.55f) return TripodBack;
                if (up < -0.45f) return TripodBelly;
                return (i + j) % 5 == 0 ? TripodBack : TripodSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.325f), TripodSide);
            s.Cap(rings[rings.Length - 1], V(0f, 0.004f, 0.445f), TripodBack);

            // Yukarı dönük ağız.
            s.Tube(new[] { V(-0.034f, -0.022f, 0.395f), V(0f, -0.004f, 0.450f), V(0.034f, -0.022f, 0.395f) }, i => TripodStilt, 6,
                new[] { 0.006f, 0.010f, 0.006f });
            s.Tube(new[] { V(-0.030f, -0.042f, 0.392f), V(0f, -0.028f, 0.444f), V(0.030f, -0.042f, 0.392f) }, i => TripodBelly, 6,
                new[] { 0.007f, 0.011f, 0.007f });

            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, OnHull(hull, 0.338f, x * 62f, 0.98f), V(x * 0.8f, 0.15f, 0.55f), 0.028f, White);
                s.Tube(new[] { OnHull(hull, 0.255f, x * 40f), OnHull(hull, 0.232f, x * 88f), OnHull(hull, 0.258f, x * 140f) }, i => TripodBack, 5,
                    new[] { 0.003f, 0.006f, 0.003f });

                // Avı hisseden, anten gibi yukarı ve öne uzanan göğüs ışınları.
                var shoulder = V(x * 0.058f, 0.000f, 0.200f);
                var rays = new[]
                {
                    (V(x * 0.095f, 0.150f, 0.270f), V(x * 0.120f, 0.280f, 0.400f)), (V(x * 0.165f, 0.135f, 0.245f), V(x * 0.245f, 0.245f, 0.370f)),
                    (V(x * 0.205f, 0.095f, 0.220f), V(x * 0.335f, 0.165f, 0.315f)), (V(x * 0.200f, 0.045f, 0.200f), V(x * 0.350f, 0.065f, 0.240f))
                };
                foreach (var (bend, tip) in rays)
                {
                    s.Tube(new[] { shoulder, bend, tip }, i => TripodRay, 5, new[] { 0.008f, 0.0055f, 0.0025f });
                    s.Ball(TripodRay, tip, Vector3.one * 0.007f);
                }

                for (int i = 0; i + 1 < rays.Length; i++) s.Fin(TripodWeb, 0.004f, shoulder, Vector3.Lerp(shoulder, rays[i].Item1, 0.5f), Vector3.Lerp(shoulder, rays[i + 1].Item1, 0.5f));

                // İki ön ayak: karın yüzgeçlerinin upuzun ışınları.
                var foot = V(x * 0.200f, -0.420f, 0.215f);
                s.Tube(new[] { V(x * 0.038f, -0.060f, 0.110f), V(x * 0.125f, -0.200f, 0.150f), foot }, i => i == 0 ? TripodSide : TripodStilt, 7,
                    new[] { 0.020f, 0.011f, 0.0065f });
                s.Ball(TripodRay, foot, V(0.022f, 0.009f, 0.022f));
                s.Fin(TripodWeb, 0.006f, V(x * 0.040f, -0.064f, 0.100f), V(x * 0.098f, -0.156f, 0.134f), V(x * 0.048f, -0.096f, 0.035f));
            }

            // Üçüncü ayak: kuyruğun alt ışını.
            var rear = V(0f, -0.420f, -0.385f);
            s.Tube(new[] { V(0f, -0.012f, -0.300f), V(0f, -0.170f, -0.365f), rear }, i => i == 0 ? TripodSide : TripodStilt, 7, new[] { 0.018f, 0.011f, 0.0065f });
            s.Ball(TripodRay, rear, V(0.022f, 0.009f, 0.022f));

            // Kuyruk, sırt yüzgeçleri.
            Ribbed(s, V(0f, 0.004f, -0.305f), TripodWeb, TripodRay, 0.010f, V(0f, 0.110f, -0.430f), V(0f, 0.045f, -0.415f), V(0f, -0.010f, -0.410f));
            Ribbed(s, V(0f, 0.062f, 0.030f), TripodWeb, TripodRay, 0.010f, V(0f, 0.185f, 0.010f), V(0f, 0.165f, -0.055f), V(0f, 0.085f, -0.085f));
            Ribbed(s, V(0f, -0.034f, -0.150f), TripodWeb, TripodRay, 0.008f, V(0f, -0.100f, -0.190f), V(0f, -0.080f, -0.240f), V(0f, -0.032f, -0.245f));
        }

        // ---------------------------------------------------------------- Chimaera

        private static void Chimaera(Shape s)
        {
            const int n = 16;
            var hull = new[]
            {
                (-0.400f, 0.010f, 0.015f, -0.012f), (-0.260f, 0.023f, 0.035f, -0.028f), (-0.120f, 0.044f, 0.068f, -0.050f), (0.030f, 0.072f, 0.112f, -0.080f),
                (0.160f, 0.091f, 0.132f, -0.094f), (0.270f, 0.094f, 0.114f, -0.088f), (0.360f, 0.076f, 0.076f, -0.078f), (0.430f, 0.047f, 0.030f, -0.052f)
            };
            Vector3[][] rings = hull.Select(k => Enumerable.Range(0, n).Select(j => OnHull(hull, k.Item1, j / (float)n * 360f, 1f)).ToArray()).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up > 0.6f ? GhostBack : up < -0.4f ? GhostBelly : GhostSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.415f), GhostSide);
            s.Cap(rings[rings.Length - 1], V(0f, -0.014f, 0.482f), GhostSide);

            foreach (float x in new[] { -1f, 1f })
            {
                // Kocaman zümrüt gözler.
                Eye(s, OnHull(hull, 0.300f, x * 64f, 0.84f), V(x * 0.85f, 0.12f, 0.42f), 0.049f, GhostEye);

                // Dikiş izi gibi duyu çizgileri.
                Stitch(s, hull, x, new[] { (0.452f, 52f), (0.400f, 30f), (0.320f, 18f), (0.230f, 40f), (0.140f, 66f), (0.040f, 72f), (-0.090f, 78f), (-0.230f, 86f) });
                Stitch(s, hull, x, new[] { (0.245f, 38f), (0.232f, 82f), (0.258f, 118f), (0.320f, 112f), (0.388f, 98f), (0.446f, 86f) });

                // Kanat gibi açılan göğüs yüzgeçleri.
                Ribbed(s, V(x * 0.074f, -0.050f, 0.175f), GhostFin, GhostSide, 0.014f, V(x * 0.225f, 0.040f, 0.140f), V(x * 0.355f, 0.045f, 0.000f),
                    V(x * 0.335f, -0.045f, -0.095f), V(x * 0.200f, -0.092f, -0.070f));
                Ribbed(s, V(x * 0.042f, -0.058f, -0.075f), GhostFin, GhostSide, 0.010f, V(x * 0.135f, -0.100f, -0.110f), V(x * 0.125f, -0.140f, -0.170f),
                    V(x * 0.062f, -0.108f, -0.175f));

                // Tavşan dişleri.
                s.Fin(Bone, 0.012f, V(x * 0.002f, -0.048f, 0.450f), V(x * 0.022f, -0.046f, 0.444f), V(x * 0.020f, -0.076f, 0.446f), V(x * 0.004f, -0.078f, 0.452f));
            }

            s.Tube(new[] { V(-0.040f, -0.050f, 0.405f), V(0f, -0.043f, 0.458f), V(0.040f, -0.050f, 0.405f) }, i => GhostLine, 6, new[] { 0.004f, 0.007f, 0.004f });

            // Yüksek sırt yüzgeci ve önündeki zehirli diken.
            Ribbed(s, V(0f, 0.115f, 0.080f), GhostFin, GhostSide, 0.014f, V(0f, 0.345f, 0.095f), V(0f, 0.270f, 0.030f), V(0f, 0.180f, 0.000f),
                V(0f, 0.105f, 0.005f));
            s.Tube(new[] { V(0f, 0.110f, 0.180f), V(0f, 0.250f, 0.162f), V(0f, 0.380f, 0.108f) }, i => Bone, 6, new[] { 0.016f, 0.010f, 0.002f });
            s.Fin(GhostFin, 0.008f, V(0f, 0.080f, -0.045f), V(0f, 0.122f, -0.100f), V(0f, 0.092f, -0.190f), V(0f, 0.070f, -0.270f), V(0f, 0.040f, -0.300f),
                V(0f, 0.045f, -0.160f));

            // Kırbaç kuyruk ve ince tülü.
            s.Tube(new[] { V(0f, 0f, -0.390f), V(0f, -0.008f, -0.450f), V(0f, -0.030f, -0.515f), V(0f, -0.020f, -0.575f), V(0f, 0.010f, -0.615f) },
                i => GhostSide, 7, new[] { 0.013f, 0.009f, 0.006f, 0.004f, 0.0018f });
            s.Fin(GhostFin, 0.006f, V(0f, 0.022f, -0.305f), V(0f, 0.068f, -0.375f), V(0f, 0.038f, -0.480f), V(0f, -0.012f, -0.470f), V(0f, 0.006f, -0.390f));
            s.Fin(GhostFin, 0.006f, V(0f, -0.026f, -0.240f), V(0f, -0.068f, -0.340f), V(0f, -0.052f, -0.430f), V(0f, -0.014f, -0.450f), V(0f, -0.014f, -0.360f));
        }

        /// <summary>Gövde üstünde ince çizgi ve üzerinde kısa dikişler.</summary>
        private static void Stitch(Shape s, (float, float, float, float)[] hull, float x, (float z, float degrees)[] path)
        {
            Vector3[] line = path.Select(p => OnHull(hull, p.z, x * p.degrees, 1.028f)).ToArray();
            s.Tube(line, i => GhostLine, 4, Enumerable.Repeat(0.0024f, line.Length).ToArray());
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float z = (path[i].z + path[i + 1].z) * 0.5f, degrees = (path[i].degrees + path[i + 1].degrees) * 0.5f;
                Vector3 along = (line[i + 1] - line[i]).normalized;
                Vector3 centre = (line[i] + line[i + 1]) * 0.5f, out_ = OnHull(hull, z, x * degrees, 1.3f) - OnHull(hull, z, x * degrees, 1f);
                Vector3 across = Vector3.Cross(out_.normalized, along).normalized * 0.009f;
                s.Tube(new[] { centre - across, centre + across }, k => GhostLine, 4, new[] { 0.0018f, 0.0018f });
            }
        }
    }
}
