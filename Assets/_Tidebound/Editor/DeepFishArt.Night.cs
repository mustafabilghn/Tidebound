using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Gece bölgesinin tuhaf sakinleri.</summary>
    public static partial class DeepFishArt
    {
        // ---------------------------------------------------------------- Vampir kalamar

        private static void VampireSquid(Shape s)
        {
            const int n = 16;

            // Manto: arkaya uzanan yuvarlak çan.
            var mantle = new[]
            {
                (-0.44f, 0.040f), (-0.40f, 0.100f), (-0.31f, 0.156f), (-0.18f, 0.178f), (-0.06f, 0.162f), (0.02f, 0.138f), (0.09f, 0.098f)
            };
            float Lift(float z) => z < 0f ? -z * 0.16f : -z * 0.12f;
            Vector3[][] rings = mantle.Select(k => Ring(k.Item1, k.Item2, Lift(k.Item1) + k.Item2, Lift(k.Item1) - k.Item2, Lift(k.Item1), n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up < -0.5f ? VampDark : VampBody;
            });
            s.Cap(rings[0], V(0f, 0.075f, -0.475f), VampBody);
            Vector3[] throat = rings[rings.Length - 1];
            for (int j = 0; j < n; j++) s.Tri(Mouth, throat[j], throat[(j + 1) % n], V(0f, -0.012f, 0.055f), V(0f, -0.012f, -0.1f));
            s.Cone(Black, V(0f, 0.002f, 0.055f), V(0f, -0.014f, 0.108f), 0.026f, 5);
            s.Cone(Black, V(0f, -0.034f, 0.055f), V(0f, -0.020f, 0.100f), 0.019f, 5);

            foreach (float x in new[] { -1f, 1f })
            {
                // Kulak gibi iki yüzgeç.
                Ribbed(s, V(x * 0.095f, 0.150f, -0.300f), VampBody, Lip, 0.018f, V(x * 0.200f, 0.275f, -0.210f), V(x * 0.295f, 0.285f, -0.305f),
                    V(x * 0.280f, 0.215f, -0.400f), V(x * 0.170f, 0.140f, -0.425f));
                // Kocaman mavi gözler.
                Eye(s, V(x * 0.128f, 0.020f, -0.030f), V(x, 0.04f, 0.38f), 0.068f, VampEye);
                s.Ball(BlueGlow, V(x * 0.078f, 0.190f, -0.300f), V(0.022f, 0.012f, 0.028f), Glowing);
            }

            // Kollar ve aralarındaki pelerin.
            const int arms = 8;
            Vector3 axis = V(0f, -0.30f, 1f).normalized, right = Vector3.right, up2 = V(0f, 1f, 0.30f).normalized;
            var foot = V(0f, -0.012f, 0.060f);
            float[] along = { 0f, 0.085f, 0.170f, 0.255f, 0.325f, 0.365f };
            float[] spread = { 0.092f, 0.165f, 0.222f, 0.248f, 0.262f, 0.305f };
            Vector3 Out(float angle) => right * Mathf.Cos(angle) + up2 * Mathf.Sin(angle);
            var path = new Vector3[arms][];
            for (int k = 0; k < arms; k++)
            {
                float angle = (k + 0.5f) / arms * Mathf.PI * 2f;
                path[k] = along.Select((d, i) => foot + axis * d + Out(angle) * spread[i]).ToArray();
                s.Tube(path[k], i => VampBody, 6, new[] { 0.026f, 0.022f, 0.018f, 0.014f, 0.010f, 0.006f });
                s.Ball(BlueGlow, path[k][5], Vector3.one * 0.013f, Glowing);
                for (int i = 2; i <= 4; i++)
                {
                    Vector3 at = path[k][i] - Out(angle) * 0.010f;
                    s.Cone(Cirri, at, at - Out(angle) * 0.040f + axis * 0.014f, 0.008f, 4);
                }
            }

            for (int k = 0; k < arms; k++)
            {
                Vector3[] a = path[k], b = path[(k + 1) % arms];
                float middle = (k + 1f) / arms * Mathf.PI * 2f;

                void Web(Vector3 p0, Vector3 p1, Vector3 p2)
                {
                    float depth = Vector3.Dot((p0 + p1 + p2) / 3f - foot, axis);
                    Vector3 core = foot + axis * depth;
                    s.Tri(VampBody, p0, p1, p2, core);
                    s.Tri(VampDark, p0, p1, p2, core + Out(middle) * 2f);
                }

                for (int i = 0; i < 3; i++)
                {
                    Web(a[i], b[i], b[i + 1]);
                    Web(a[i], b[i + 1], a[i + 1]);
                }

                // Pelerinin oyuk kenarı.
                Vector3 hollow = Vector3.Lerp((a[4] + b[4]) * 0.5f, (a[3] + b[3]) * 0.5f, 0.55f);
                Web(a[3], a[4], hollow);
                Web(a[3], hollow, b[3]);
                Web(b[3], hollow, b[4]);
            }
        }

        // ---------------------------------------------------------------- Goblin köpekbalığı

        private static void GoblinShark(Shape s)
        {
            const int n = 14;
            var body = new[]
            {
                (-0.38f, 0.017f, 0.024f, -0.022f, 0f), (-0.28f, 0.031f, 0.042f, -0.038f, 0f), (-0.15f, 0.056f, 0.076f, -0.070f, 0f),
                (0.00f, 0.076f, 0.104f, -0.094f, 0f), (0.13f, 0.078f, 0.106f, -0.096f, -0.005f), (0.22f, 0.074f, 0.092f, -0.092f, -0.018f),
                (0.28f, 0.072f, 0.078f, -0.088f, -0.030f)
            };
            Vector3[][] rings = body.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, k.Item5, n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up > 0.4f ? GoblinBack : up < -0.35f ? GoblinBelly : GoblinSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.40f), GoblinSide);
            Vector3[] hinge = rings[rings.Length - 1];
            for (int j = 0; j < n; j++) s.Tri(Mouth, hinge[j], hinge[(j + 1) % n], V(0f, -0.030f, 0.22f), V(0f, -0.030f, 0f));

            // Dışarı fırlayan çeneler.
            var upper = new[] { (0.28f, 0.072f, -0.030f, 0.078f), (0.36f, 0.062f, -0.022f, 0.068f), (0.44f, 0.038f, -0.010f, 0.048f) };
            var lower = new[] { (0.28f, 0.072f, -0.030f, -0.088f), (0.34f, 0.062f, -0.092f, -0.140f), (0.40f, 0.042f, -0.108f, -0.142f) };
            var upperTip = V(0f, -0.004f, 0.475f);
            var lowerTip = V(0f, -0.106f, 0.445f);
            Jaw(s, upper, upperTip, 1f, (i, j) => j > 1 && j < 6 ? GoblinBack : GoblinSide, GoblinSide, GoblinGum);
            Jaw(s, lower, lowerTip, -1f, (i, j) => GoblinBelly, GoblinBelly, GoblinGum);

            var gum = new[]
            {
                V(-0.068f, -0.032f, 0.285f), V(-0.056f, -0.052f, 0.360f), V(-0.030f, -0.058f, 0.425f), V(0f, -0.058f, 0.448f), V(0.030f, -0.058f, 0.425f),
                V(0.056f, -0.052f, 0.360f), V(0.068f, -0.032f, 0.285f)
            };
            s.Tube(gum, i => GoblinGum, 6, Enumerable.Repeat(0.013f, gum.Length).ToArray());
            Vector3[] jaw = Rim(lower, lowerTip);
            s.Tube(jaw, i => GoblinSide, 6, Enumerable.Repeat(0.013f, jaw.Length).ToArray());
            Teeth(s, gum, -1f, 15, new[] { 0.052f, 0.032f, 0.066f, 0.036f }, 0.006f);
            Teeth(s, jaw, 1f, 13, new[] { 0.048f, 0.030f, 0.058f }, 0.006f);

            // Uzun, yassı bıçak burun.
            var nose = new[]
            {
                (0.33f, 0.058f, 0.050f, 0.031f), (0.45f, 0.046f, 0.040f, 0.020f), (0.56f, 0.036f, 0.038f, 0.012f), (0.66f, 0.022f, 0.040f, 0.008f)
            };
            Vector3[][] blade = nose.Select(k => Ring(k.Item1, k.Item2, k.Item3 + k.Item4, k.Item3 - k.Item4, k.Item3, 8)).ToArray();
            s.Loft(blade, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / 8f * Mathf.PI * 2f);
                return up > 0f ? GoblinBack : GoblinSide;
            });
            s.Cap(blade[blade.Length - 1], V(0f, 0.042f, 0.705f), GoblinBack);
            s.Cap(blade[0], V(0f, 0.052f, 0.29f), GoblinBack);

            // Yuvarlak yüzgeçler ve altı olmayan uzun kuyruk.
            s.Fin(GoblinFin, 0.020f, V(0f, 0.095f, -0.035f), V(0f, 0.160f, -0.090f), V(0f, 0.162f, -0.135f), V(0f, 0.128f, -0.158f), V(0f, 0.070f, -0.145f));
            s.Fin(GoblinFin, 0.013f, V(0f, 0.055f, -0.200f), V(0f, 0.104f, -0.248f), V(0f, 0.085f, -0.285f), V(0f, 0.038f, -0.268f));
            s.Fin(GoblinFin, 0.013f, V(0f, -0.045f, -0.185f), V(0f, -0.118f, -0.235f), V(0f, -0.105f, -0.292f), V(0f, -0.030f, -0.292f));
            s.Fin(GoblinFin, 0.028f, V(0f, 0.018f, -0.350f), V(0f, 0.076f, -0.475f), V(0f, 0.138f, -0.660f), V(0f, 0.112f, -0.720f), V(0f, 0.042f, -0.610f),
                V(0f, -0.012f, -0.490f), V(0f, -0.022f, -0.370f));
            foreach (float x in new[] { -1f, 1f })
            {
                s.Fin(GoblinFin, 0.018f, V(x * 0.058f, -0.062f, 0.140f), V(x * 0.145f, -0.122f, 0.095f), V(x * 0.162f, -0.148f, 0.030f),
                    V(x * 0.118f, -0.142f, -0.008f), V(x * 0.052f, -0.088f, 0.030f));
                s.Fin(GoblinFin, 0.012f, V(x * 0.042f, -0.075f, -0.050f), V(x * 0.095f, -0.135f, -0.110f), V(x * 0.038f, -0.098f, -0.145f));
                Eye(s, V(x * 0.064f, 0.024f, 0.318f), V(x, 0.10f, 0.25f), 0.024f, Silver);
                for (int k = 0; k < 5; k++)
                {
                    float z = 0.222f - k * 0.028f;
                    s.Tube(new[] { V(x * 0.070f, 0.022f, z + 0.005f), V(x * 0.080f, -0.015f, z - 0.004f), V(x * 0.069f, -0.056f, z) }, i => GoblinGum, 4,
                        new[] { 0.0015f, 0.0045f, 0.0015f });
                }
            }
        }

        // ---------------------------------------------------------------- Fırfırlı köpekbalığı

        private static void FrilledShark(Shape s)
        {
            const int count = 26, n = 14;
            const float head = 0.32f, length = 0.90f;

            // Yılan gibi kıvrılan gövdenin ekseni ve kalınlığı.
            Vector3 Spine(float t) => V(Mathf.Sin(t * 8.5f) * 0.070f * t, Mathf.Sin(t * 7.5f) * 0.055f * t, head - t * length);
            float Thick(float t) => t < 0.28f ? Mathf.Lerp(0.072f, 0.068f, t / 0.28f) : Mathf.Lerp(0.068f, 0.008f, Mathf.Pow((t - 0.28f) / 0.72f, 1.05f));

            var rings = new Vector3[count][];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                Vector3 c = Spine(t);
                float r = Thick(t);
                rings[i] = Ring(c.z, r, c.y + r * 0.95f, c.y - r * 0.95f, c.y, n).Select(p => p + V(c.x, 0f, 0f)).ToArray();
            }

            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up < -0.45f ? FrillBelly : FrillSkin;
            });
            s.Cap(rings[count - 1], Spine(1.03f), FrillSkin);
            Vector3[] hinge = rings[0];
            for (int j = 0; j < n; j++) s.Tri(Mouth, hinge[j], hinge[(j + 1) % n], V(0f, 0f, 0.26f), V(0f, 0f, 0f));

            // Geniş, küt ağız ve sıra sıra beyaz diş.
            var upper = new[] { (0.32f, 0.072f, 0.000f, 0.068f), (0.40f, 0.074f, 0.016f, 0.060f), (0.47f, 0.058f, 0.028f, 0.052f) };
            var lower = new[] { (0.32f, 0.072f, 0.000f, -0.068f), (0.40f, 0.072f, -0.058f, -0.094f), (0.465f, 0.055f, -0.066f, -0.092f) };
            var upperTip = V(0f, 0.034f, 0.505f);
            var lowerTip = V(0f, -0.068f, 0.500f);
            Jaw(s, upper, upperTip, 1f, (i, j) => FrillSkin, FrillSkin, GoblinGum);
            Jaw(s, lower, lowerTip, -1f, (i, j) => FrillBelly, FrillBelly, GoblinGum);
            Vector3[] top = Rim(upper, upperTip), bottom = Rim(lower, lowerTip);
            s.Tube(top, i => FrillBelly, 6, Enumerable.Repeat(0.010f, top.Length).ToArray());
            s.Tube(bottom, i => FrillBelly, 6, Enumerable.Repeat(0.010f, bottom.Length).ToArray());
            Teeth(s, top, -1f, 23, new[] { 0.030f, 0.022f }, 0.005f);
            Teeth(s, bottom, 1f, 21, new[] { 0.032f, 0.022f }, 0.005f);

            // Boğazı saran kırmızı fırfırlar: kenarı dalgalı, kesintisiz yakalar.
            for (int k = 0; k < 4; k++)
            {
                float z = 0.285f - k * 0.046f, t = (head - z) / length;
                Vector3 c = Spine(t);
                float r = Thick(t) * 0.97f;
                const int pleats = 20;
                Vector3 At(float j, float radius, float back)
                {
                    float a = j / pleats * Mathf.PI * 2f;
                    return c + V(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius * 0.95f, -back);
                }

                float Flare(int j) => (j % 2 == 0 ? 1.55f : 1.22f) - k * 0.05f;
                for (int j = 0; j < pleats; j++)
                {
                    if (Mathf.Cos((j + 0.5f) / pleats * Mathf.PI * 2f) > 0.8f) continue;
                    Vector3 a = At(j, r, 0f), b = At(j + 1, r, 0f), d = At(j, r * Flare(j), 0.024f), e = At(j + 1, r * Flare(j + 1), 0.024f);
                    s.Quad(FrillRed, a, b, e, d, c + V(0f, 0f, -0.1f));
                    s.Quad(Lip, a, b, e, d, At(j + 0.5f, 1f, -0.5f));
                }
            }

            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, V(x * 0.066f, 0.038f, 0.392f), V(x, 0.18f, 0.34f), 0.027f, FrillEye);
                s.Fin(FrillSkin, 0.018f, V(x * 0.055f, -0.038f, 0.140f), V(x * 0.135f, -0.085f, 0.110f), V(x * 0.150f, -0.105f, 0.040f),
                    V(x * 0.105f, -0.098f, 0.005f), V(x * 0.050f, -0.055f, 0.040f));
            }

            // Arkaya toplanmış yüzgeçler.
            Vector3 Edge(float t, float height) => Spine(t) + V(0f, Mathf.Sign(height) * Thick(t) * 0.8f + height, 0f);
            s.Fin(FrillSkin, 0.012f, Edge(0.66f, 0.002f), Edge(0.73f, 0.062f), Edge(0.80f, 0.052f), Edge(0.79f, 0.002f));
            s.Fin(FrillSkin, 0.012f, Edge(0.60f, -0.002f), Edge(0.66f, -0.070f), Edge(0.75f, -0.074f), Edge(0.76f, -0.002f));
            s.Fin(FrillSkin, 0.012f, Edge(0.83f, 0.002f), Edge(0.91f, 0.040f), Edge(1.06f, 0.048f), Edge(1.00f, 0.002f));
            s.Fin(FrillSkin, 0.012f, Edge(0.80f, -0.002f), Edge(0.87f, -0.070f), Edge(0.98f, -0.050f), Edge(1.02f, -0.002f));
        }

        // ---------------------------------------------------------------- Engerek balığı

        private static void Viperfish(Shape s)
        {
            const int n = 14, count = 17;
            var profile = new[]
            {
                (0.20f, 0.055f, 0.090f, -0.085f, -0.020f), (0.10f, 0.052f, 0.086f, -0.076f, -0.012f), (-0.02f, 0.045f, 0.070f, -0.062f, -0.004f),
                (-0.16f, 0.033f, 0.050f, -0.046f, 0f), (-0.30f, 0.021f, 0.031f, -0.029f, 0f), (-0.42f, 0.010f, 0.015f, -0.013f, 0f)
            };
            (float wide, float top, float bottom, float centre) At(float z)
            {
                int i = 0;
                while (i < profile.Length - 2 && z < profile[i + 1].Item1) i++;
                float t = Mathf.InverseLerp(profile[i].Item1, profile[i + 1].Item1, z);
                var a = profile[i];
                var b = profile[i + 1];
                return (Mathf.Lerp(a.Item2, b.Item2, t), Mathf.Lerp(a.Item3, b.Item3, t), Mathf.Lerp(a.Item4, b.Item4, t), Mathf.Lerp(a.Item5, b.Item5, t));
            }

            var rings = new Vector3[count][];
            for (int i = 0; i < count; i++)
            {
                float z = Mathf.Lerp(0.20f, -0.42f, i / (count - 1f));
                var k = At(z);
                rings[i] = Ring(z, k.wide, k.top, k.bottom, k.centre, n);
            }

            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up > 0.5f) return ViperBack;
                if (up < -0.55f) return ViperBelly;
                return (i + j) % 2 == 0 ? ViperScale : ViperSide;
            });
            s.Cap(rings[count - 1], V(0f, 0f, -0.44f), ViperSide);
            Vector3[] hinge = rings[0];
            for (int j = 0; j < n; j++) s.Tri(Mouth, hinge[j], hinge[(j + 1) % n], V(0f, -0.020f, 0.13f), V(0f, -0.020f, -0.1f));

            var upper = new[] { (0.20f, 0.055f, -0.020f, 0.090f), (0.28f, 0.054f, 0.002f, 0.088f), (0.36f, 0.042f, 0.014f, 0.068f) };
            var lower = new[]
            {
                (0.20f, 0.055f, -0.020f, -0.085f), (0.28f, 0.053f, -0.084f, -0.132f), (0.36f, 0.045f, -0.108f, -0.146f), (0.43f, 0.030f, -0.090f, -0.118f)
            };
            var upperTip = V(0f, 0.020f, 0.440f);
            var lowerTip = V(0f, -0.070f, 0.485f);
            Jaw(s, upper, upperTip, 1f, (i, j) => j > 1 && j < 6 ? ViperBack : ViperSide, ViperSide, Mouth);
            Jaw(s, lower, lowerTip, -1f, (i, j) => j > 1 && j < 6 ? ViperBelly : ViperSide, ViperSide, Mouth);
            Vector3[] top = Rim(upper, upperTip), bottom = Rim(lower, lowerTip);
            s.Tube(top, i => ViperScale, 6, Enumerable.Repeat(0.008f, top.Length).ToArray());
            s.Tube(bottom, i => ViperScale, 6, Enumerable.Repeat(0.009f, bottom.Length).ToArray());
            Teeth(s, top, -1f, 11, new[] { 0.038f, 0.022f }, 0.005f);
            Teeth(s, bottom, 1f, 11, new[] { 0.042f, 0.024f }, 0.005f);

            foreach (float x in new[] { -1f, 1f })
            {
                // Ağza sığmayıp kafanın dışına taşan dev dişler.
                s.Tube(new[]
                {
                    V(x * 0.020f, -0.072f, 0.462f), V(x * 0.038f, -0.020f, 0.488f), V(x * 0.052f, 0.052f, 0.458f), V(x * 0.058f, 0.112f, 0.392f)
                }, i => Bone, 6, new[] { 0.012f, 0.009f, 0.006f, 0.0015f });
                s.Tube(new[] { V(x * 0.036f, -0.098f, 0.405f), V(x * 0.058f, -0.030f, 0.420f), V(x * 0.064f, 0.040f, 0.384f) }, i => Bone, 6,
                    new[] { 0.009f, 0.006f, 0.0012f });

                Eye(s, V(x * 0.048f, 0.048f, 0.292f), V(x, 0.14f, 0.34f), 0.036f, Silver);
                s.Ball(BlueGlow, V(x * 0.055f, 0.000f, 0.300f), V(0.008f, 0.010f, 0.022f), Glowing);
                for (int k = 0; k < 13; k++)
                {
                    float z = 0.175f - k * 0.043f;
                    var body = At(z);
                    s.Ball(Glow, V(x * body.wide * 0.62f, body.centre - (body.centre - body.bottom) * 0.80f, z), Vector3.one * (0.010f - k * 0.0004f),
                        Glowing, 6, 4);
                }

                s.Tube(new[] { V(x * 0.022f, -0.066f, 0.030f), V(x * 0.048f, -0.135f, -0.030f), V(x * 0.058f, -0.170f, -0.095f) }, i => ViperScale, 5,
                    new[] { 0.006f, 0.004f, 0.002f });
                s.Fin(ViperSide, 0.008f, V(x * 0.050f, -0.040f, 0.150f), V(x * 0.110f, -0.070f, 0.110f), V(x * 0.100f, -0.095f, 0.080f),
                    V(x * 0.048f, -0.060f, 0.110f));
            }

            // Sırttan öne sarkan ışıklı olta ve küçük yelken.
            s.Tube(new[] { V(0f, 0.080f, 0.130f), V(0f, 0.195f, 0.145f), V(0f, 0.272f, 0.245f), V(0f, 0.270f, 0.360f), V(0f, 0.225f, 0.425f) },
                i => ViperScale, 6, new[] { 0.008f, 0.006f, 0.005f, 0.004f, 0.003f });
            s.Ball(Glow, V(0f, 0.208f, 0.436f), V(0.024f, 0.030f, 0.024f), Glowing);
            s.Fin(ViperSide, 0.008f, V(0f, 0.078f, 0.135f), V(0f, 0.178f, 0.140f), V(0f, 0.118f, 0.072f), V(0f, 0.068f, 0.040f));
            s.Fin(ViperSide, 0.008f, V(0f, 0.030f, -0.280f), V(0f, 0.078f, -0.335f), V(0f, 0.022f, -0.350f));
            s.Fin(ViperSide, 0.008f, V(0f, -0.028f, -0.260f), V(0f, -0.082f, -0.330f), V(0f, -0.020f, -0.350f));
            s.Fin(ViperSide, 0.012f, V(0f, 0.010f, -0.405f), V(0f, 0.082f, -0.525f), V(0f, 0.004f, -0.478f), V(0f, -0.076f, -0.525f), V(0f, -0.010f, -0.405f));
        }

        // ---------------------------------------------------------------- Pelikan yılan balığı

        private static void GulperEel(Shape s)
        {
            const int n = 14, count = 24;

            Vector3 Spine(float t) => V(Mathf.Sin(t * 8f) * 0.050f * t, Mathf.Sin(t * 7f) * 0.075f * t - 0.008f, 0.02f - t * 0.66f);
            float Thick(float t) => Mathf.Lerp(0.050f, 0.006f, Mathf.Pow(t, 0.65f));

            var rings = new Vector3[count][];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                Vector3 c = Spine(t);
                float r = Thick(t);
                rings[i] = i == 0
                    ? Ring(c.z, 0.050f, 0.065f, -0.070f, -0.010f, n)
                    : Ring(c.z, r, c.y + r * 1.3f, c.y - r * 1.2f, c.y, n).Select(p => p + V(c.x, 0f, 0f)).ToArray();
            }

            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up < -0.4f ? GulperBelly : GulperSkin;
            });
            Vector3[] hinge = rings[0];
            for (int j = 0; j < n; j++) s.Tri(GulperPouch, hinge[j], hinge[(j + 1) % n], V(0f, -0.010f, -0.05f), V(0f, -0.010f, -0.3f));

            // Dev kese ağız: üstte ince kapak, altta sarkan torba.
            var upper = new[] { (0.02f, 0.050f, -0.010f, 0.065f), (0.14f, 0.132f, 0.058f, 0.110f), (0.28f, 0.158f, 0.106f, 0.146f), (0.40f, 0.112f, 0.126f, 0.156f) };
            var lower = new[] { (0.02f, 0.050f, -0.010f, -0.070f), (0.14f, 0.142f, -0.048f, -0.225f), (0.28f, 0.172f, -0.064f, -0.298f), (0.40f, 0.126f, -0.038f, -0.208f) };
            var upperTip = V(0f, 0.140f, 0.505f);
            var lowerTip = V(0f, -0.006f, 0.495f);
            Jaw(s, upper, upperTip, 1f, (i, j) => GulperSkin, GulperSkin, GulperPouch);
            Jaw(s, lower, lowerTip, -1f, (i, j) => (i * 3 + j) % 5 == 0 ? GulperSkin : GulperBelly, GulperBelly, GulperPouch);
            Vector3[] top = Rim(upper, upperTip), bottom = Rim(lower, lowerTip);
            s.Tube(top, i => GulperLip, 6, Enumerable.Repeat(0.013f, top.Length).ToArray());
            s.Tube(bottom, i => GulperLip, 6, Enumerable.Repeat(0.015f, bottom.Length).ToArray());
            Teeth(s, top, -1f, 15, new[] { 0.022f, 0.014f }, 0.004f);
            Teeth(s, bottom, 1f, 15, new[] { 0.022f, 0.014f }, 0.004f);

            foreach (float x in new[] { -1f, 1f })
            {
                // Minik gözler burnun ta ucunda.
                Eye(s, V(x * 0.050f, 0.150f, 0.438f), V(x * 0.7f, 0.45f, 0.55f), 0.019f, Silver);
                s.Fin(GulperLip, 0.010f, V(x * 0.040f, 0.000f, -0.030f), V(x * 0.120f, 0.030f, -0.075f), V(x * 0.125f, -0.012f, -0.098f),
                    V(x * 0.038f, -0.025f, -0.075f));
            }

            // İnce sırt perdesi ve kuyruk ucundaki pembe ışık.
            for (int i = 2; i + 2 < count; i++)
            {
                float t0 = i / (count - 1f), t1 = (i + 1) / (count - 1f);
                Vector3 a = Spine(t0) + V(0f, Thick(t0) * 1.2f, 0f), b = Spine(t1) + V(0f, Thick(t1) * 1.2f, 0f);
                s.Fin(GulperLip, 0.005f, a, a + V(0f, 0.022f, -0.006f), b + V(0f, 0.022f, -0.006f), b);
            }

            Vector3 end = Spine(1f);
            s.Ball(PinkGlow, end + V(0f, 0f, -0.012f), V(0.022f, 0.026f, 0.034f), Glowing);
            foreach (float x in new[] { -1f, 1f })
                s.Tube(new[] { end + V(x * 0.008f, 0f, -0.035f), end + V(x * 0.028f, -0.020f, -0.085f), end + V(x * 0.030f, -0.055f, -0.120f) }, i => PinkGlow, 5,
                    new[] { 0.006f, 0.004f, 0.002f }, Glowing);
        }
    }
}
