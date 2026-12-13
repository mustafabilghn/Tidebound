using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Derin deniz türlerinin low-poly modelleri. Her balık tek mesh'tir (başı +Z, uzunluğu yaklaşık 1); renkler ortak bir
    /// palet dokusundan gelir. Alt mesh sırası: boyalı yüzeyler, varsa kendiliğinden ışıyan yerler, varsa cam.
    /// </summary>
    public static partial class DeepFishArt
    {
        private const int Columns = 128;
        private const int Paint = 0, Glowing = 1, ClearGlass = 2;

        private static readonly Color[] Colors =
        {
            C(0.05f, 0.05f, 0.08f), C(0.96f, 0.97f, 0.98f), C(0.94f, 0.90f, 0.76f),
            // Fener balığı
            C(0.33f, 0.19f, 0.32f), C(0.50f, 0.31f, 0.40f), C(0.43f, 0.25f, 0.38f), C(0.52f, 0.22f, 0.36f), C(0.82f, 0.50f, 0.52f),
            C(0.70f, 0.26f, 0.28f), C(0.14f, 0.02f, 0.05f), C(0.52f, 0.13f, 0.18f), C(0.99f, 0.84f, 0.30f), C(0.66f, 1.00f, 0.84f),
            // Ay balığı
            C(0.34f, 0.44f, 0.58f), C(0.63f, 0.70f, 0.78f), C(0.89f, 0.91f, 0.93f), C(0.82f, 0.87f, 0.92f), C(0.43f, 0.52f, 0.65f),
            // Kürek balığı
            C(0.80f, 0.86f, 0.93f), C(0.50f, 0.66f, 0.84f), C(0.25f, 0.36f, 0.58f), C(0.92f, 0.17f, 0.18f),
            // Çekiç başlı
            C(0.37f, 0.38f, 0.42f), C(0.57f, 0.58f, 0.61f), C(0.94f, 0.94f, 0.93f), C(0.99f, 0.80f, 0.24f),
            // Nautilus
            C(0.98f, 0.92f, 0.80f), C(0.80f, 0.34f, 0.12f), C(0.64f, 0.24f, 0.17f), C(0.91f, 0.62f, 0.48f), C(0.96f, 0.80f, 0.66f),
            C(0.82f, 0.44f, 0.34f),
            // Vampir kalamar
            C(0.62f, 0.09f, 0.13f), C(0.27f, 0.03f, 0.09f), C(0.40f, 0.80f, 0.99f), C(0.97f, 0.72f, 0.64f), C(0.58f, 0.84f, 1.00f),
            // Goblin köpekbalığı
            C(0.76f, 0.52f, 0.57f), C(0.90f, 0.67f, 0.67f), C(0.96f, 0.84f, 0.81f), C(0.58f, 0.46f, 0.62f), C(0.66f, 0.22f, 0.28f),
            // Fırfırlı köpekbalığı
            C(0.42f, 0.29f, 0.25f), C(0.60f, 0.45f, 0.39f), C(0.90f, 0.30f, 0.27f), C(0.56f, 0.96f, 0.70f),
            // Engerek balığı
            C(0.15f, 0.23f, 0.40f), C(0.35f, 0.54f, 0.74f), C(0.21f, 0.27f, 0.42f), C(0.41f, 0.61f, 0.79f),
            // Pelikan yılan balığı
            C(0.20f, 0.17f, 0.33f), C(0.31f, 0.25f, 0.47f), C(0.66f, 0.27f, 0.46f), C(0.55f, 0.44f, 0.72f), C(1.00f, 0.50f, 0.64f),
            // Şeffaf kafalı balık
            C(0.25f, 0.22f, 0.34f), C(0.37f, 0.34f, 0.50f), C(0.32f, 0.45f, 0.64f), C(0.50f, 1.00f, 0.56f), C(0.20f, 0.58f, 0.40f),
            // Dumbo ahtapotu
            C(0.97f, 0.58f, 0.42f), C(1.00f, 0.79f, 0.64f), C(0.82f, 0.36f, 0.34f),
            // Dev izopod
            C(0.76f, 0.70f, 0.78f), C(0.50f, 0.43f, 0.57f), C(0.88f, 0.72f, 0.66f),
            // Dev örümcek yengeç
            C(0.95f, 0.45f, 0.17f), C(0.70f, 0.22f, 0.11f), C(0.99f, 0.87f, 0.71f),
            // Blobfish
            C(0.94f, 0.66f, 0.68f), C(0.99f, 0.81f, 0.80f), C(0.76f, 0.42f, 0.49f),
            // Kaşalot
            C(0.33f, 0.36f, 0.46f), C(0.45f, 0.48f, 0.58f), C(0.64f, 0.65f, 0.72f), C(0.93f, 0.90f, 0.87f), C(0.28f, 0.30f, 0.40f), C(0.76f, 0.77f, 0.83f),
            // Coelacanth
            C(0.17f, 0.30f, 0.54f), C(0.20f, 0.35f, 0.59f), C(0.40f, 0.55f, 0.72f), C(0.78f, 0.86f, 0.95f), C(0.20f, 0.33f, 0.56f), C(0.50f, 0.70f, 0.90f),
            C(0.82f, 0.92f, 0.42f), C(0.55f, 0.66f, 0.82f),
            // Üç ayaklı balık
            C(0.46f, 0.30f, 0.24f), C(0.73f, 0.55f, 0.38f), C(0.93f, 0.83f, 0.64f), C(1.00f, 0.95f, 0.80f), C(0.83f, 0.67f, 0.48f), C(0.55f, 0.40f, 0.34f),
            // Chimaera
            C(0.48f, 0.46f, 0.66f), C(0.72f, 0.73f, 0.86f), C(0.93f, 0.92f, 0.96f), C(0.42f, 0.52f, 0.78f), C(0.47f, 0.42f, 0.62f), C(0.40f, 0.95f, 0.68f)
        };

        private const int Black = 0, White = 1, Bone = 2, Skin = 3, Belly = 4, Spot = 5, Web = 6, WebRay = 7, Lip = 8, Mouth = 9, Tongue = 10,
            AnglerEye = 11, Glow = 12, SunBack = 13, SunSide = 14, SunBelly = 15, SunSpot = 16, SunFin = 17, Silver = 18, Blue = 19, Bar = 20,
            Red = 21, HammerBack = 22, HammerSide = 23, HammerBelly = 24, HammerEye = 25, Shell = 26, Stripe = 27, Hood = 28, Flesh = 29,
            Tentacle = 30, TentacleTip = 31, VampBody = 32, VampDark = 33, VampEye = 34, Cirri = 35, BlueGlow = 36, GoblinBack = 37,
            GoblinSide = 38, GoblinBelly = 39, GoblinFin = 40, GoblinGum = 41, FrillSkin = 42, FrillBelly = 43, FrillRed = 44, FrillEye = 45,
            ViperBack = 46, ViperSide = 47, ViperBelly = 48, ViperScale = 49, GulperSkin = 50, GulperBelly = 51, GulperPouch = 52, GulperLip = 53,
            PinkGlow = 54, BarrelSkin = 55, BarrelScale = 56, BarrelFin = 57, LensGreen = 58, TubeGreen = 59, DumboSkin = 60, DumboPale = 61,
            DumboWeb = 62, IsoShell = 63, IsoSeam = 64, IsoBelly = 65, CrabShell = 66, CrabDark = 67, CrabPale = 68, BlobSkin = 69, BlobPale = 70,
            BlobShade = 71, WhaleBack = 72, WhaleSide = 73, WhaleBelly = 74, WhaleLip = 75, WhaleFin = 76, WhaleScar = 77, CoelaBack = 78,
            CoelaSide = 79, CoelaBelly = 80, CoelaSpot = 81, CoelaFin = 82, CoelaRay = 83, CoelaEye = 84, CoelaLip = 85, TripodBack = 86,
            TripodSide = 87, TripodBelly = 88, TripodRay = 89, TripodWeb = 90, TripodStilt = 91, GhostBack = 92, GhostSide = 93, GhostBelly = 94,
            GhostFin = 95, GhostLine = 96, GhostEye = 97;

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static readonly string[] Species =
        {
            "Anglerfish", "Sunfish", "Oarfish", "Hammerhead", "Nautilus", "VampireSquid", "GoblinShark", "FrilledShark", "Viperfish", "GulperEel",
            "Barreleye", "DumboOctopus", "GiantIsopod", "SpiderCrab", "Blobfish",
            "SpermWhale", "Coelacanth", "TripodFish", "Chimaera"
        };

        /// <summary>Her renk için alttan üste hafif açılan bir sütun.</summary>
        public static Texture2D Palette()
        {
            var palette = new Texture2D(Columns * 4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            int width = palette.width / Columns;
            for (int column = 0; column < Columns; column++)
            for (int y = 0; y < palette.height; y++)
            {
                Color color = column < Colors.Length ? Colors[column] * Mathf.Lerp(0.84f, 1.10f, (y + 0.5f) / palette.height) : Color.black;
                color.a = 1f;
                for (int x = 0; x < width; x++) palette.SetPixel(column * width + x, y, color);
            }

            palette.Apply();
            return palette;
        }

        public static Mesh Build(string species)
        {
            var s = new Shape();
            switch (species)
            {
                case "Anglerfish": Anglerfish(s); break;
                case "Sunfish": Sunfish(s); break;
                case "Oarfish": Oarfish(s); break;
                case "Hammerhead": Hammerhead(s); break;
                case "Nautilus": Nautilus(s); break;
                case "VampireSquid": VampireSquid(s); break;
                case "GoblinShark": GoblinShark(s); break;
                case "FrilledShark": FrilledShark(s); break;
                case "Viperfish": Viperfish(s); break;
                case "GulperEel": GulperEel(s); break;
                case "Barreleye": Barreleye(s); break;
                case "DumboOctopus": DumboOctopus(s); break;
                case "GiantIsopod": GiantIsopod(s); break;
                case "SpiderCrab": SpiderCrab(s); break;
                case "Blobfish": Blobfish(s); break;
                case "SpermWhale": SpermWhale(s); break;
                case "Coelacanth": Coelacanth(s); break;
                case "TripodFish": TripodFish(s); break;
                case "Chimaera": Chimaera(s); break;
                default: throw new ArgumentException(species);
            }

            return s.ToMesh("Deep" + species);
        }

        // ---------------------------------------------------------------- Fener balığı

        private static void Anglerfish(Shape s)
        {
            const int n = 16;
            int Hide(int i, int j, float up) => up < -0.45f ? Belly : (i * 5 + j * 3) % 7 == 0 ? Spot : Skin;

            // Gövde: kocaman yuvarlak baştan küçücük kuyruğa.
            var back = new[]
            {
                (-0.40f, 0.030f, 0.055f, -0.055f), (-0.32f, 0.065f, 0.095f, -0.095f), (-0.21f, 0.145f, 0.205f, -0.175f),
                (-0.08f, 0.222f, 0.300f, -0.245f), (0.02f, 0.250f, 0.335f, -0.270f), (0.10f, 0.255f, 0.345f, -0.275f)
            };
            Vector3[][] rings = back.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, -0.01f, n)).ToArray();
            s.Loft(rings, (i, j) => Hide(i, j, Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f)));
            s.Cap(rings[0], V(0f, -0.01f, -0.43f), Skin);

            // Açık ağız: üst kafa ile öne çıkan alt çene ayrı ayrı kurulur.
            var upper = new[] { (0.10f, 0.255f, -0.010f, 0.345f), (0.20f, 0.242f, 0.070f, 0.318f), (0.29f, 0.198f, 0.118f, 0.258f), (0.36f, 0.120f, 0.138f, 0.185f) };
            var lower = new[]
            {
                (0.10f, 0.255f, -0.010f, -0.275f), (0.21f, 0.250f, -0.118f, -0.300f), (0.32f, 0.218f, -0.140f, -0.275f),
                (0.41f, 0.155f, -0.100f, -0.205f), (0.46f, 0.090f, -0.050f, -0.125f)
            };
            var upperTip = V(0f, 0.142f, 0.400f);
            var lowerTip = V(0f, -0.028f, 0.492f);
            Vector3[] hinge = rings[rings.Length - 1];
            for (int j = 0; j < n; j++) s.Tri(Mouth, hinge[j], hinge[(j + 1) % n], V(0f, -0.01f, 0.01f), V(0f, -0.01f, -0.25f));

            Jaw(s, upper, upperTip, 1f, (i, j) => Hide(i + 2, j, 1f), Skin, Mouth);
            Jaw(s, lower, lowerTip, -1f, (i, j) => Hide(i + 2, j, -1f), Skin, Mouth);
            s.Ball(Tongue, V(0f, -0.155f, 0.24f), V(0.075f, 0.030f, 0.11f));

            // Dudaklar ve iğne gibi dişler.
            Vector3[] top = Rim(upper, upperTip), bottom = Rim(lower, lowerTip);
            s.Tube(top, i => Lip, 6, Enumerable.Repeat(0.020f, top.Length).ToArray());
            s.Tube(bottom, i => Lip, 6, Enumerable.Repeat(0.026f, bottom.Length).ToArray());
            Teeth(s, top, -1f, 17, new[] { 0.075f, 0.050f, 0.110f, 0.055f });
            Teeth(s, bottom, 1f, 15, new[] { 0.120f, 0.065f, 0.150f, 0.075f });

            // Alnından çıkan olta ve ucundaki ışık.
            s.Tube(new[] { V(0f, 0.33f, 0.09f), V(0f, 0.48f, 0.13f), V(0f, 0.59f, 0.26f), V(0f, 0.60f, 0.42f), V(0f, 0.53f, 0.53f) }, i => Web, 7,
                new[] { 0.028f, 0.020f, 0.015f, 0.012f, 0.010f });
            s.Cone(Web, V(0f, 0.545f, 0.522f), V(0f, 0.485f, 0.560f), 0.045f, 7);
            var lure = V(0f, 0.465f, 0.572f);
            s.Ball(Glow, lure, V(0.062f, 0.070f, 0.062f), Glowing);
            foreach (float x in new[] { -1f, 0f, 1f })
            {
                s.Tube(new[] { lure + V(x * 0.03f, -0.05f, 0f), lure + V(x * 0.06f, -0.11f, 0.02f), lure + V(x * 0.05f, -0.16f, 0.01f) }, i => Glow, 5,
                    new[] { 0.010f, 0.007f, 0.004f }, Glowing);
            }

            // Gözler ve çatık kaşlar.
            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, V(x * 0.188f, 0.208f, 0.220f), V(x * 0.85f, 0.20f, 0.48f), 0.052f, AnglerEye);
                s.Tube(new[] { V(x * 0.175f, 0.262f, 0.155f), V(x * 0.208f, 0.268f, 0.225f), V(x * 0.172f, 0.232f, 0.305f) }, i => Spot, 6,
                    new[] { 0.020f, 0.026f, 0.012f });
            }

            // Yüzgeçler: ışınlı, tırtıklı.
            foreach (float x in new[] { -1f, 1f })
            {
                Ribbed(s, V(x * 0.225f, -0.115f, 0.01f), Web, WebRay, 0.012f, V(x * 0.34f, -0.02f, -0.06f), V(x * 0.39f, -0.10f, -0.11f),
                    V(x * 0.38f, -0.19f, -0.11f), V(x * 0.32f, -0.245f, -0.07f));
            }

            Ribbed(s, V(0f, -0.005f, -0.37f), Web, WebRay, 0.016f, V(0f, 0.18f, -0.52f), V(0f, 0.11f, -0.62f), V(0f, 0.01f, -0.65f), V(0f, -0.10f, -0.63f),
                V(0f, -0.19f, -0.54f));
            Ribbed(s, V(0f, 0.18f, -0.19f), Web, WebRay, 0.012f, V(0f, 0.40f, -0.20f), V(0f, 0.39f, -0.29f), V(0f, 0.30f, -0.35f), V(0f, 0.13f, -0.31f));
            Ribbed(s, V(0f, -0.16f, -0.19f), Web, WebRay, 0.012f, V(0f, -0.35f, -0.22f), V(0f, -0.33f, -0.31f), V(0f, -0.11f, -0.31f));

            // Sırt dikenleri.
            foreach (var (at, size) in new[] { (V(0f, 0.335f, -0.01f), 0.07f), (V(0.10f, 0.29f, -0.07f), 0.05f), (V(-0.11f, 0.28f, -0.06f), 0.05f) })
                s.Cone(Spot, at, at + V(at.x * 0.3f, size, -size * 0.6f), size * 0.4f, 5);
        }

        // ---------------------------------------------------------------- Açık ağız

        /// <summary>
        /// Çenenin bir yarısı: dışta deri, içte çukurlaşan ağız boşluğu. Kesitler (z, yarı en, ağız çizgisi, dış uç) sırasıyladır;
        /// <paramref name="dir"/> üst çene için 1, alt çene için -1'dir.
        /// </summary>
        private static void Jaw(Shape s, (float, float, float, float)[] stations, Vector3 tip, float dir, Func<int, int, int> color, int tipColor,
            int inner)
        {
            const int half = 8;
            Vector3[][] arcs = stations.Select(k => Enumerable.Range(0, half + 1).Select(j =>
            {
                float a = Mathf.Lerp(-90f, 90f, j / (float)half) * Mathf.Deg2Rad;
                return V(Mathf.Sin(a) * k.Item2, k.Item3 + dir * Mathf.Cos(a) * Mathf.Abs(k.Item4 - k.Item3), k.Item1);
            }).ToArray()).ToArray();

            for (int i = 0; i + 1 < arcs.Length; i++)
            for (int j = 0; j < half; j++)
            {
                Vector3 inside = V(0f, (stations[i].Item3 + stations[i + 1].Item3) * 0.5f, (stations[i].Item1 + stations[i + 1].Item1) * 0.5f);
                s.Quad(color(i, j), arcs[i][j], arcs[i][j + 1], arcs[i + 1][j + 1], arcs[i + 1][j], inside);
            }

            Vector3[] last = arcs[arcs.Length - 1];
            var end = stations[stations.Length - 1];
            var core = V(0f, end.Item3, end.Item1 - 0.05f);
            for (int j = 0; j < half; j++) s.Tri(tipColor, last[j], last[j + 1], tip, core);

            Vector3 Deep((float, float, float, float) k) => V(0f, k.Item3 + dir * Mathf.Abs(k.Item4 - k.Item3) * 0.42f, k.Item1);
            for (int i = 0; i + 1 < stations.Length; i++)
            {
                var a = stations[i];
                var b = stations[i + 1];
                var outside = V(0f, a.Item3 + dir * 1f, a.Item1);
                s.Quad(inner, V(-a.Item2, a.Item3, a.Item1), Deep(a), Deep(b), V(-b.Item2, b.Item3, b.Item1), outside);
                s.Quad(inner, Deep(a), V(a.Item2, a.Item3, a.Item1), V(b.Item2, b.Item3, b.Item1), Deep(b), outside);
            }

            var far = V(0f, end.Item3 + dir * 1f, end.Item1);
            s.Tri(inner, V(-end.Item2, end.Item3, end.Item1), Deep(end), tip, far);
            s.Tri(inner, Deep(end), V(end.Item2, end.Item3, end.Item1), tip, far);
        }

        /// <summary>Çenenin ağız çizgisi: soldan uca, uçtan sağa.</summary>
        private static Vector3[] Rim((float, float, float, float)[] stations, Vector3 tip) =>
            stations.Select(k => V(-k.Item2, k.Item3, k.Item1)).Concat(new[] { tip })
                .Concat(stations.Reverse().Select(k => V(k.Item2, k.Item3, k.Item1))).ToArray();

        private static void Teeth(Shape s, Vector3[] rim, float dir, int count, float[] lengths, float thick = 0.012f)
        {
            var along = new float[rim.Length];
            for (int i = 1; i < rim.Length; i++) along[i] = along[i - 1] + Vector3.Distance(rim[i - 1], rim[i]);
            for (int k = 0; k < count; k++)
            {
                float at = Mathf.Lerp(0.09f, 0.91f, k / (count - 1f)) * along[along.Length - 1];
                int i = 1;
                while (i < rim.Length - 1 && along[i] < at) i++;
                Vector3 p = Vector3.Lerp(rim[i - 1], rim[i], Mathf.InverseLerp(along[i - 1], along[i], at));
                p.x *= 0.9f;
                p.z -= 0.008f;
                Vector3 point = V(-p.x * 0.35f, dir, 0.16f).normalized;
                float length = lengths[k % lengths.Length];
                s.Cone(Bone, p, p + point * length, thick + length * 0.07f, 5);
            }
        }

        // ---------------------------------------------------------------- Ay balığı

        private static void Sunfish(Shape s)
        {
            const int n = 18;
            var body = new[]
            {
                (-0.40f, 0.042f, 0.295f), (-0.30f, 0.082f, 0.362f), (-0.15f, 0.114f, 0.404f), (0.03f, 0.127f, 0.400f), (0.19f, 0.116f, 0.345f),
                (0.32f, 0.096f, 0.262f), (0.42f, 0.068f, 0.160f), (0.485f, 0.040f, 0.062f)
            };
            Vector3[][] rings = body.Select(k => Ring(k.Item1, k.Item2, k.Item3, -k.Item3, 0f, n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                if (up > 0.62f) return SunBack;
                if (up < -0.55f) return SunBelly;
                return (i * 7 + j * 5) % 11 == 0 ? SunSpot : SunSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.43f), SunSide);
            s.Cap(rings[rings.Length - 1], V(0f, 0f, 0.475f), Black);

            // Kuyruk yerine dalgalı kenarlı dümen.
            s.Fin(SunFin, 0.095f, V(0f, 0.295f, -0.375f), V(0f, 0.275f, -0.505f), V(0f, 0.185f, -0.488f), V(0f, 0.115f, -0.555f), V(0f, 0f, -0.508f),
                V(0f, -0.115f, -0.555f), V(0f, -0.185f, -0.488f), V(0f, -0.275f, -0.505f), V(0f, -0.295f, -0.375f));
            foreach (float y in new[] { 0.19f, 0.07f, -0.07f, -0.19f })
            foreach (float x in new[] { -1f, 1f })
                s.Tube(new[] { V(x * 0.047f, y * 0.9f, -0.40f), V(x * 0.022f, y, -0.50f) }, i => SunSide, 5, new[] { 0.010f, 0.004f });

            // Uzun sırt ve karın yüzgeci: ay balığını tanıtan siluet.
            foreach (float up in new[] { 1f, -1f })
            {
                s.Fin(SunBack, 0.075f, V(0f, up * 0.365f, -0.02f), V(0f, up * 0.66f, -0.17f), V(0f, up * 0.93f, -0.37f), V(0f, up * 0.925f, -0.475f),
                    V(0f, up * 0.66f, -0.405f), V(0f, up * 0.33f, -0.37f));
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Tube(new[] { V(x * 0.040f, up * 0.40f, -0.14f), V(x * 0.030f, up * 0.68f, -0.30f), V(x * 0.008f, up * 0.90f, -0.43f) }, i => SunSide, 5,
                        new[] { 0.011f, 0.008f, 0.003f });
                    s.Tube(new[] { V(x * 0.040f, up * 0.38f, -0.26f), V(x * 0.028f, up * 0.62f, -0.37f) }, i => SunSide, 5, new[] { 0.009f, 0.003f });
                }
            }

            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, V(x * 0.084f, 0.082f, 0.285f), V(x, 0.02f, 0.22f), 0.062f, White);
                s.Tube(new[] { V(x * 0.098f, 0.146f, 0.215f), V(x * 0.118f, 0.165f, 0.285f), V(x * 0.088f, 0.138f, 0.355f) }, i => SunBack, 6,
                    new[] { 0.010f, 0.015f, 0.008f });
                // Solungaç deliği ve küçük yuvarlak yan yüzgeç.
                s.Tube(new[] { V(x * 0.108f, 0.045f, 0.190f), V(x * 0.124f, -0.015f, 0.165f), V(x * 0.110f, -0.078f, 0.190f) }, i => SunBack, 5,
                    new[] { 0.004f, 0.007f, 0.004f });
                Ribbed(s, V(x * 0.122f, -0.045f, 0.095f), SunFin, SunSpot, 0.014f, V(x * 0.175f, 0.075f, 0.050f), V(x * 0.195f, 0.075f, -0.025f),
                    V(x * 0.190f, 0.020f, -0.070f), V(x * 0.155f, -0.070f, -0.035f));
            }

            // Küçük, hep açık duran gaga ağız.
            s.Torus(SunBelly, V(0f, -0.004f, 0.488f), Vector3.forward, 0.038f, 0.020f, 12);
        }

        // ---------------------------------------------------------------- Kürek balığı

        private static void Oarfish(Shape s)
        {
            const int n = 26, around = 10;
            var centre = new Vector3[n];
            var high = new float[n];
            var rings = new Vector3[n][];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                centre[i] = V(Mathf.Sin(t * 7.5f) * 0.055f * t, Mathf.Sin(t * 5f + 1f) * 0.014f, 0.48f - t * 1.04f);
                high[i] = t < 0.05f ? Mathf.Lerp(0.058f, 0.084f, t / 0.05f)
                    : t < 0.15f ? 0.084f
                    : Mathf.Lerp(0.084f, 0.010f, Mathf.Pow((t - 0.15f) / 0.85f, 1.1f));
                float wide = high[i] * 0.40f;
                Vector3 c = centre[i];
                float h = high[i];
                rings[i] = Enumerable.Range(0, around).Select(j =>
                {
                    float a = j / (float)around * Mathf.PI * 2f;
                    return c + V(Mathf.Sin(a) * wide, Mathf.Cos(a) * h, 0f);
                }).ToArray();
            }

            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / around * Mathf.PI * 2f);
                if (up > 0.7f) return Blue;
                if (i > 3 && i % 3 == 1 && up > -0.5f) return (j % 2 == 0) ? Bar : Blue;
                return up < -0.7f ? White : Silver;
            });
            s.Cap(rings[0], centre[0] + V(0f, -0.012f, 0.022f), Silver);
            s.Cap(rings[n - 1], centre[n - 1] + V(0f, 0f, -0.02f), Silver);

            // Baştan kuyruğa kırmızı yele.
            for (int i = 4; i < n - 1; i++)
            {
                float hf = 0.058f * (1f - i / (float)n * 0.5f);
                Vector3 a = centre[i] + V(0f, high[i] * 0.92f, 0f), b = centre[i + 1] + V(0f, high[i + 1] * 0.92f, 0f);
                s.Fin(Red, 0.010f, a, a + V(0f, hf * 0.75f, -0.006f), (a + b) * 0.5f + V(0f, hf * 1.25f, -0.012f), b + V(0f, hf * 0.75f, 0f), b);
            }

            // Başındaki taç.
            float[] heights = { 0.275f, 0.250f, 0.215f, 0.175f, 0.135f, 0.100f };
            var feet = new Vector3[heights.Length];
            var tips = new Vector3[heights.Length];
            for (int k = 0; k < heights.Length; k++)
            {
                feet[k] = V(0f, 0.076f, 0.455f - k * 0.026f);
                tips[k] = feet[k] + V(0f, heights[k], -0.02f - k * 0.020f);
                s.Tube(new[] { feet[k], Vector3.Lerp(feet[k], tips[k], 0.6f) + V(0f, 0f, 0.012f), tips[k] }, i => Red, 6, new[] { 0.009f, 0.007f, 0.004f });
                s.Ball(Red, tips[k], V(0.011f, 0.028f, 0.018f));
            }

            for (int k = 0; k + 1 < heights.Length; k++)
                s.Fin(Red, 0.006f, feet[k], Vector3.Lerp(feet[k], tips[k], 0.52f), Vector3.Lerp(feet[k + 1], tips[k + 1], 0.55f), feet[k + 1]);

            foreach (float x in new[] { -1f, 1f })
            {
                // Uzun kürek yüzgeçler.
                var oar = new[] { V(x * 0.014f, -0.072f, 0.375f), V(x * 0.048f, -0.175f, 0.335f), V(x * 0.078f, -0.275f, 0.225f), V(x * 0.095f, -0.330f, 0.095f) };
                s.Tube(oar, i => Red, 6, new[] { 0.010f, 0.008f, 0.007f, 0.006f });
                s.Ball(Red, oar[3] + V(x * 0.004f, -0.012f, -0.030f), V(0.012f, 0.032f, 0.052f));
                Eye(s, V(x * 0.022f, 0.016f, 0.443f), V(x, 0.05f, 0.28f), 0.034f, White);
                // Solungaç çizgisi ve yan yüzgeç.
                s.Tube(new[] { V(x * 0.030f, 0.055f, 0.405f), V(x * 0.036f, 0f, 0.385f), V(x * 0.028f, -0.058f, 0.405f) }, i => Blue, 5,
                    new[] { 0.004f, 0.006f, 0.004f });
                Ribbed(s, V(x * 0.033f, -0.030f, 0.375f), Red, Silver, 0.008f, V(x * 0.072f, -0.020f, 0.325f), V(x * 0.076f, -0.058f, 0.315f),
                    V(x * 0.050f, -0.072f, 0.345f));
            }

            // Aşağı bakan küçük ağız.
            s.Tube(new[] { V(0f, -0.028f, 0.488f), V(0f, -0.048f, 0.512f) }, i => Blue, 7, new[] { 0.022f, 0.015f });
            s.Ball(Black, V(0f, -0.051f, 0.516f), V(0.011f, 0.009f, 0.006f));
        }

        // ---------------------------------------------------------------- Çekiç başlı köpekbalığı

        private static void Hammerhead(Shape s)
        {
            const int n = 14;
            var body = new[]
            {
                (-0.38f, 0.019f, 0.029f, -0.023f), (-0.28f, 0.042f, 0.054f, -0.044f), (-0.13f, 0.076f, 0.100f, -0.080f), (0.04f, 0.104f, 0.140f, -0.100f),
                (0.19f, 0.100f, 0.128f, -0.090f), (0.30f, 0.080f, 0.088f, -0.062f), (0.39f, 0.064f, 0.046f, -0.038f)
            };
            Vector3[][] rings = body.Select(k => Ring(k.Item1, k.Item2, k.Item3, k.Item4, 0f, n)).ToArray();
            s.Loft(rings, (i, j) =>
            {
                float up = Mathf.Cos((j + 0.5f) / n * Mathf.PI * 2f);
                return up > 0.35f ? HammerBack : up < -0.3f ? HammerBelly : HammerSide;
            });
            s.Cap(rings[0], V(0f, 0f, -0.40f), HammerSide);
            s.Cap(rings[rings.Length - 1], V(0f, 0f, 0.43f), HammerBack);

            // Geniş, yassı çekiç baş.
            var half = new[] { (0f, 0.500f, 0.300f, 0.048f), (0.15f, 0.502f, 0.352f, 0.031f), (0.30f, 0.494f, 0.366f, 0.027f), (0.42f, 0.455f, 0.368f, 0.020f) };
            var span = half.Reverse().Take(half.Length - 1).Select(k => (-k.Item1, k.Item2, k.Item3, k.Item4)).Concat(half).ToArray();
            Vector3[][] head = span.Select(k =>
            {
                var (x, lead, trail, th) = k;
                return new[]
                {
                    V(x, 0f, lead), V(x, th, Mathf.Lerp(lead, trail, 0.28f)), V(x, th * 0.75f, Mathf.Lerp(lead, trail, 0.72f)), V(x, 0f, trail),
                    V(x, -th * 0.55f, Mathf.Lerp(lead, trail, 0.72f)), V(x, -th * 0.65f, Mathf.Lerp(lead, trail, 0.28f))
                };
            }).ToArray();
            s.Loft(head, (i, j) => j < 3 ? HammerBack : HammerBelly);
            s.Cap(head[0], head[0][0] + V(-0.008f, 0f, -0.02f), HammerSide);
            s.Cap(head[head.Length - 1], head[head.Length - 1][0] + V(0.008f, 0f, -0.02f), HammerSide);

            // Yüzgeçler: yüksek sırt, uzun göğüs, üstü uzun kuyruk.
            s.Fin(HammerBack, 0.035f, V(0f, 0.120f, 0.140f), V(0f, 0.245f, 0.072f), V(0f, 0.335f, -0.020f), V(0f, 0.325f, -0.062f), V(0f, 0.225f, -0.040f),
                V(0f, 0.100f, -0.075f));
            s.Fin(HammerBack, 0.020f, V(0f, 0.062f, -0.185f), V(0f, 0.130f, -0.270f), V(0f, 0.070f, -0.295f), V(0f, 0.040f, -0.265f));
            s.Fin(HammerBack, 0.016f, V(0f, -0.050f, -0.200f), V(0f, -0.110f, -0.280f), V(0f, -0.045f, -0.280f));
            foreach (float x in new[] { -1f, 1f })
            {
                s.Fin(HammerBack, 0.022f, V(x * 0.075f, -0.050f, 0.205f), V(x * 0.215f, -0.108f, 0.108f), V(x * 0.335f, -0.168f, -0.012f),
                    V(x * 0.310f, -0.172f, -0.050f), V(x * 0.180f, -0.128f, 0.000f), V(x * 0.070f, -0.082f, 0.060f));
                s.Fin(HammerSide, 0.012f, V(x * 0.048f, -0.068f, -0.105f), V(x * 0.108f, -0.125f, -0.190f), V(x * 0.042f, -0.090f, -0.200f));
            }

            s.Fin(HammerBack, 0.030f, V(0f, 0.022f, -0.345f), V(0f, 0.115f, -0.455f), V(0f, 0.262f, -0.605f), V(0f, 0.240f, -0.640f), V(0f, 0.130f, -0.565f),
                V(0f, 0.018f, -0.470f), V(0f, -0.010f, -0.395f));
            s.Fin(HammerBack, 0.022f, V(0f, -0.008f, -0.345f), V(0f, -0.105f, -0.470f), V(0f, -0.120f, -0.505f), V(0f, -0.028f, -0.455f), V(0f, 0.002f, -0.395f));

            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, V(x * 0.416f, 0.002f, 0.416f), V(x, 0.12f, 0.25f), 0.030f, HammerEye);
                for (int k = 0; k < 4; k++)
                {
                    float z = 0.255f - k * 0.030f;
                    s.Tube(new[] { V(x * 0.089f, 0.036f, z + 0.005f), V(x * 0.1005f, 0.004f, z - 0.003f), V(x * 0.092f, -0.032f, z) }, i => Bar, 4,
                        new[] { 0.0015f, 0.0035f, 0.0015f });
                }
            }

            // Alttaki hilal ağız.
            s.Tube(new[] { V(-0.062f, -0.040f, 0.290f), V(-0.036f, -0.060f, 0.322f), V(0f, -0.066f, 0.334f), V(0.036f, -0.060f, 0.322f), V(0.062f, -0.040f, 0.290f) },
                i => Black, 5, new[] { 0.003f, 0.006f, 0.007f, 0.006f, 0.003f });
        }

        // ---------------------------------------------------------------- Nautilus

        private static void Nautilus(Shape s)
        {
            var middle = V(0f, 0.10f, -0.07f);
            const int along = 132, around = 16;
            const float from = -4f * Mathf.PI;

            // Logaritmik sarmal: ağız altta öne bakar, kıvrım yukarıdan arkaya döner.
            Vector3 Out(float a) => V(0f, -Mathf.Cos(a), Mathf.Sin(a));
            float Radius(float a) => 0.30f * Mathf.Exp(0.175f * a);
            var angles = new float[along + 1];
            var rings = new Vector3[along + 1][];
            for (int i = 0; i <= along; i++)
            {
                float a = Mathf.Lerp(from, 0f, i / (float)along);
                angles[i] = a;
                float r = Radius(a), tube = r * 0.63f;
                Vector3 c = middle + Out(a) * r;
                rings[i] = Enumerable.Range(0, around).Select(j =>
                {
                    float b = j / (float)around * Mathf.PI * 2f;
                    return c + Out(a) * (Mathf.Cos(b) * tube) + Vector3.right * (Mathf.Sin(b) * tube * 0.74f);
                }).ToArray();
            }

            s.Loft(rings, (i, j) =>
            {
                float a = angles[i], b = (j + 0.5f) / around * Mathf.PI * 2f;
                if (a > -0.5f) return Shell;
                bool outer = Mathf.Cos(b) > -0.15f;
                return outer && Mathf.Repeat(a * 1.9f + Mathf.Abs(Mathf.Sin(b)) * 0.55f, 1f) < 0.42f ? Stripe : Shell;
            });
            s.Cap(rings[0], middle, Shell);
            foreach (float x in new[] { -1f, 1f }) s.Ball(Stripe, middle + V(x * 0.045f, 0f, 0f), V(0.022f, 0.040f, 0.040f));

            Vector3[] lipRing = rings[along];
            s.Tube(lipRing.Concat(new[] { lipRing[0] }).ToArray(), i => Stripe, 6, Enumerable.Repeat(0.012f, around + 1).ToArray());

            // Yumuşak gövde ve benekli kapüşon.
            s.Ball(Flesh, V(0f, -0.212f, -0.055f), V(0.128f, 0.165f, 0.090f));
            var hood = V(0f, -0.085f, -0.005f);
            var size = V(0.122f, 0.072f, 0.155f);
            s.Ball(Hood, hood, size);
            foreach (var (px, py, pz) in new[] { (0f, 1f, 0.1f), (0.55f, 0.75f, 0.35f), (-0.55f, 0.75f, 0.35f), (0.25f, 0.8f, 0.6f), (-0.3f, 0.85f, -0.35f), (0.35f, 0.85f, -0.3f), (0f, 0.6f, 0.8f) })
                s.Ball(Shell, hood + Vector3.Scale(V(px, py, pz).normalized, size) * 0.97f, Vector3.one * 0.014f);

            foreach (float x in new[] { -1f, 1f })
            {
                Eye(s, V(x * 0.118f, -0.196f, 0.010f), V(x, -0.05f, 0.35f), 0.070f, AnglerEye);
                s.Tube(new[] { V(x * 0.11f, -0.125f, -0.045f), V(x * 0.165f, -0.108f, 0.020f), V(x * 0.125f, -0.135f, 0.085f) }, i => Hood, 6,
                    new[] { 0.014f, 0.022f, 0.010f });
            }

            // Öne doğru dalgalanan dokunaçlar.
            var mouth = V(0f, -0.262f, 0.005f);
            const int count = 20;
            for (int k = 0; k < count; k++)
            {
                bool inner = k % 3 == 0;
                float a = k / (float)count * Mathf.PI * 2f + (inner ? 0.2f : 0f);
                float ring = inner ? 0.028f : 0.068f;
                Vector3 foot = mouth + V(Mathf.Cos(a) * ring, Mathf.Sin(a) * ring * 0.9f, 0f);
                Vector3 heading = V(Mathf.Cos(a) * (inner ? 0.18f : 0.46f), Mathf.Sin(a) * (inner ? 0.14f : 0.34f) - 0.14f, 1f).normalized;
                float length = 0.25f + Mathf.Repeat(k * 0.618f, 1f) * 0.17f;
                var path = new Vector3[6];
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / (path.Length - 1f);
                    path[i] = foot + heading * (length * t) + V(Mathf.Sin(k * 1.7f + t * 5f) * 0.020f * t, -0.075f * t * t + Mathf.Sin(k + t * 6f) * 0.016f * t, 0f);
                }

                s.Tube(path, i => i >= 4 ? TentacleTip : Tentacle, 6, new[] { 0.021f, 0.017f, 0.013f, 0.010f, 0.008f, 0.005f });
            }
        }

        // ---------------------------------------------------------------- Ortak parçalar

        private static Vector3[] Ring(float z, float wide, float top, float bottom, float centre, int n) => Enumerable.Range(0, n).Select(j =>
        {
            float a = j / (float)n * Mathf.PI * 2f, c = Mathf.Cos(a);
            return V(Mathf.Sin(a) * wide, centre + c * (c >= 0f ? top - centre : centre - bottom), z);
        }).ToArray();

        /// <summary>İri, parlayan bakışlı göz: ak, göz bebeği ve küçük ışık noktası.</summary>
        private static void Eye(Shape s, Vector3 at, Vector3 look, float r, int iris)
        {
            look.Normalize();
            s.Ball(iris, at, Vector3.one * r, Paint, 10, 7);
            s.Ball(Black, at + look * (r * 0.62f), Vector3.one * (r * 0.58f), Paint, 10, 7);
            Vector3 side = Vector3.Cross(Vector3.up, look).normalized;
            s.Ball(White, at + look * (r * 1.15f) + Vector3.up * (r * 0.24f) + side * (r * 0.14f), Vector3.one * (r * 0.17f));
        }

        /// <summary>Kökten yelpaze gibi açılan, ışınları belli yüzgeç.</summary>
        private static void Ribbed(Shape s, Vector3 root, int web, int rib, float thick, params Vector3[] tips)
        {
            for (int i = 0; i + 1 < tips.Length; i++)
            {
                Vector3 dip = Vector3.Lerp((tips[i] + tips[i + 1]) * 0.5f, root, 0.14f);
                s.Fin(web, thick, root, tips[i], dip, tips[i + 1]);
            }

            foreach (Vector3 tip in tips)
                s.Tube(new[] { root, tip }, i => rib, 5, new[] { thick * 0.75f, thick * 0.25f });
        }

        private sealed class Shape
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>() };

            /// <summary>Düz gölgeli üçgen; "inside" noktasından dışa bakar.</summary>
            public void Tri(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int kind = Paint)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f) (b, c) = (c, b);
                foreach (Vector3 point in new[] { a, b, c })
                {
                    triangles[kind].Add(vertices.Count);
                    vertices.Add(point);
                    uv.Add(new Vector2((color + 0.5f) / Columns, Mathf.Clamp(0.5f + point.y * 0.8f, 0.03f, 0.97f)));
                }
            }

            public void Quad(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int kind = Paint)
            {
                Tri(color, a, b, c, inside, kind);
                Tri(color, a, c, d, inside, kind);
            }

            private static Vector3 Middle(Vector3[] points) => points.Aggregate(Vector3.zero, (sum, p) => sum + p) / points.Length;

            /// <summary>Kapalı halkaları birbirine bağlar.</summary>
            public void Loft(Vector3[][] rings, Func<int, int, int> color, int kind = Paint)
            {
                for (int i = 0; i + 1 < rings.Length; i++)
                {
                    Vector3 inside = (Middle(rings[i]) + Middle(rings[i + 1])) * 0.5f;
                    int n = rings[i].Length;
                    for (int j = 0; j < n; j++)
                        Quad(color(i, j), rings[i][j], rings[i][(j + 1) % n], rings[i + 1][(j + 1) % n], rings[i + 1][j], inside, kind);
                }
            }

            public void Cap(Vector3[] ring, Vector3 tip, int color, int kind = Paint)
            {
                Vector3 middle = Middle(ring);
                Vector3 inside = middle - (tip - middle).normalized * 0.05f;
                for (int j = 0; j < ring.Length; j++) Tri(color, ring[j], ring[(j + 1) % ring.Length], tip, inside, kind);
            }

            public void Tube(Vector3[] path, Func<int, int> color, int sides, float[] radius, int kind = Paint)
            {
                var rings = new Vector3[path.Length][];
                Vector3 normal = Vector3.zero;
                for (int i = 0; i < path.Length; i++)
                {
                    Vector3 tangent = (path[Mathf.Min(path.Length - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                    if (tangent.sqrMagnitude < 0.5f) tangent = (path[i] - path[Mathf.Max(0, i - 2)]).normalized;
                    normal = i == 0
                        ? Vector3.Cross(tangent, Mathf.Abs(tangent.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                        : Vector3.ProjectOnPlane(normal, tangent).normalized;
                    Vector3 side = Vector3.Cross(tangent, normal), at = path[i];
                    float r = radius[i];
                    Vector3 across = normal;
                    rings[i] = Enumerable.Range(0, sides).Select(j =>
                    {
                        float a = j / (float)sides * Mathf.PI * 2f;
                        return at + (across * Mathf.Cos(a) + side * Mathf.Sin(a)) * r;
                    }).ToArray();
                }

                Loft(rings, (i, j) => color(i), kind);
                Cap(rings[0], path[0] + (path[0] - path[1]).normalized * radius[0] * 0.5f, color(0), kind);
                int last = path.Length - 1;
                Cap(rings[last], path[last] + (path[last] - path[last - 1]).normalized * radius[last] * 0.8f, color(last - 1), kind);
            }

            public void Cone(int color, Vector3 foot, Vector3 tip, float radius, int sides)
            {
                Quaternion q = Quaternion.FromToRotation(Vector3.forward, (tip - foot).normalized);
                Vector3[] ring = Enumerable.Range(0, sides).Select(j =>
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    return foot + q * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                }).ToArray();
                Cap(ring, tip, color);
                Cap(ring, foot - (tip - foot).normalized * 0.004f, color);
            }

            public void Ball(int color, Vector3 at, Vector3 size, int kind = Paint, int around = 8, int down = 6)
            {
                Vector3 P(int i, int j)
                {
                    float polar = i / (float)down * Mathf.PI, turn = j / (float)around * Mathf.PI * 2f;
                    return at + Vector3.Scale(new Vector3(Mathf.Sin(polar) * Mathf.Cos(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(turn)), size);
                }

                for (int i = 0; i < down; i++)
                for (int j = 0; j < around; j++)
                    Quad(color, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), at, kind);
            }

            public void Torus(int color, Vector3 at, Vector3 axis, float radius, float thick, int n)
            {
                Quaternion q = Quaternion.LookRotation(axis);
                Vector3[] path = Enumerable.Range(0, n + 1).Select(i =>
                {
                    float a = i / (float)n * Mathf.PI * 2f;
                    return at + q * new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                }).ToArray();
                Tube(path, i => color, 7, Enumerable.Repeat(thick, path.Length).ToArray());
            }

            /// <summary>Kenarı keskin, ortası kalın yüzgeç; köşeler ortadan görülebilir sırayla verilir.</summary>
            public void Fin(int color, float thick, params Vector3[] outline)
            {
                Vector3 middle = Middle(outline), normal = Vector3.zero;
                for (int i = 0; i < outline.Length; i++) normal += Vector3.Cross(outline[i] - middle, outline[(i + 1) % outline.Length] - middle);
                normal.Normalize();
                for (int i = 0; i < outline.Length; i++)
                {
                    Vector3 a = outline[i], b = outline[(i + 1) % outline.Length];
                    Tri(color, middle + normal * (thick * 0.5f), a, b, middle);
                    Tri(color, middle - normal * (thick * 0.5f), a, b, middle);
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                // Alt mesh sırası sabittir: boya, ışıyan, cam; sondaki boş olanlar atılır.
                int used = 1;
                for (int i = 1; i < triangles.Length; i++)
                    if (triangles[i].Count > 0) used = i + 1;
                mesh.subMeshCount = used;
                for (int i = 0; i < used; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
