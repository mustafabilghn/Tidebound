using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Gömülü hazinenin çizimleri: sandık (gövde + ayrı kapak), kırmızı X, çukur, toprak yığını ve kürek.
    /// Her şey zemine (y = 0) ve sandığın önü -z olacak şekilde çizilir; sandığın arkası +z'dir.
    /// Dört tasarım vardır (<see cref="Variant"/>); seçilen biri sahneye girer.
    /// </summary>
    internal sealed class TreasureArt
    {
        /// <summary>Sahneye giren tasarım.</summary>
        public const int Variant = 0;
        public const int VariantCount = 4;

        private readonly AquariumPalette a;
        private readonly int variant;
        private MeshKit kit;

        public TreasureArt(AquariumPalette palette, int variant)
        {
            a = palette;
            this.variant = variant;
        }

        public MeshKit Kit => kit;

        public MeshKit Begin()
        {
            kit = new MeshKit();
            return kit;
        }

        private static Vector3 P3(float x, float y, float z) => new Vector3(x, y, z);
        private void Box(string m, Vector3 c, Vector3 s) => kit.Box(a[m], c, s);
        private void BoxR(string m, Vector3 c, Vector3 s, Quaternion r) => kit.Box(a[m], c, s, r);
        private void Beam(string m, Vector3 p, Vector3 q, float t) => kit.Beam(a[m], p, q, t);
        private void Ball(string m, Vector3 c, float r, int seed = 0, float jitter = 0f) => kit.Ball(a[m], c, Vector3.one * r, jitter, seed);
        private void BallS(string m, Vector3 c, Vector3 r, int seed = 0, float jitter = 0f) => kit.Ball(a[m], c, r, jitter, seed);
        private void Cone(string m, Vector3 at, float r0, float r1, float h, int sides = 8) =>
            kit.Frustum(a[m], at, r0, r1, h, sides, Quaternion.identity);

        /// <summary>Kapağın menteşesi: gövdenin arka üst kenarı.</summary>
        public Vector3 Pivot()
        {
            switch (variant)
            {
                case 1: return P3(0f, 0.72f, 0.41f);
                case 2: return P3(0f, 0.66f, 0.37f);
                case 3: return P3(0f, 0.95f, 0.45f);
                default: return P3(0f, 0.62f, 0.35f);
            }
        }

        // ---------------------------------------------------------------- Sandık

        public void Body()
        {
            switch (variant)
            {
                case 1: PirateBody(); break;
                case 2: StoneBody(); break;
                case 3: PotBody(); break;
                default: ClassicBody(); break;
            }
        }

        public void Lid()
        {
            switch (variant)
            {
                case 1:
                    Box("Teak", P3(0f, 0.09f, -0.43f), P3(1.3f, 0.18f, 0.9f));
                    Box("Teak", P3(0f, 0.2f, -0.43f), P3(1.14f, 0.07f, 0.74f));
                    foreach (float x in new[] { -0.45f, 0f, 0.45f })
                        Box("Metal", P3(x, 0.1f, -0.43f), P3(0.1f, 0.22f, 0.94f));
                    break;
                case 2:
                    Dome("RockLight", 1.15f, 0.74f, 0.3f);
                    DomeStrip("Gold", 0f, 0.14f, 0.74f, 0.3f);
                    Cone("Blue", P3(0f, 0.28f, -0.37f), 0.12f, 0.0f, 0.34f, 6);
                    Cone("Blue", P3(0f, 0.18f, -0.37f), 0.0f, 0.12f, 0.1f, 6);
                    break;
                case 3:
                    Cone("CoralDark", P3(0f, 0f, -0.45f), 0.46f, 0.46f, 0.08f, 10);
                    Cone("CoralDark", P3(0f, 0.08f, -0.45f), 0.12f, 0.06f, 0.1f, 6);
                    break;
                default:
                    Dome("Teak", 1.1f, 0.7f, 0.3f);
                    foreach (float x in new[] { -0.36f, 0.36f }) DomeStrip("Brass", x, 0.1f, 0.7f, 0.3f);
                    break;
            }
        }

        private void ClassicBody()
        {
            Box("Teak", P3(0f, 0.31f, 0f), P3(1.1f, 0.62f, 0.7f));
            Box("WoodDark", P3(0f, 0.04f, 0f), P3(1.16f, 0.08f, 0.76f));
            foreach (float x in new[] { -0.36f, 0.36f }) Box("Brass", P3(x, 0.33f, 0f), P3(0.1f, 0.64f, 0.74f));
            Box("Brass", P3(0f, 0.5f, -0.36f), P3(0.18f, 0.2f, 0.05f));
            Box("WoodDark", P3(0f, 0.49f, -0.39f), P3(0.04f, 0.08f, 0.02f));
            Box("Gold", P3(0f, 0.6f, 0f), P3(1.0f, 0.06f, 0.6f));
            BallS("Gold", P3(0f, 0.7f, 0f), P3(0.42f, 0.2f, 0.26f), 3, 0.06f);
            Ball("Gold", P3(-0.3f, 0.74f, 0.05f), 0.14f, 5, 0.05f);
            Ball("Gold", P3(0.28f, 0.76f, -0.05f), 0.16f, 7, 0.05f);
            Ball("Red", P3(0.1f, 0.88f, -0.1f), 0.07f, 1);
            Ball("Teal", P3(-0.15f, 0.84f, 0.05f), 0.07f, 2);
            Ball("Pink", P3(0.4f, 0.7f, 0.1f), 0.06f, 3);
            Coin(-0.8f, -0.7f); Coin(0.75f, -0.8f); Coin(0.3f, -1.0f);
        }

        private void PirateBody()
        {
            Box("WoodDark", P3(0f, 0.36f, 0f), P3(1.3f, 0.72f, 0.82f));
            Box("Teak", P3(0f, 0.04f, 0f), P3(1.38f, 0.08f, 0.9f));
            foreach (float x in new[] { -0.45f, 0f, 0.45f }) Box("Metal", P3(x, 0.38f, 0f), P3(0.1f, 0.74f, 0.86f));
            BallS("Gold", P3(0f, 0.8f, 0f), P3(0.62f, 0.34f, 0.38f), 3, 0.06f);
            Ball("Gold", P3(-0.38f, 0.92f, 0f), 0.2f, 5, 0.05f);
            Ball("Gold", P3(0.35f, 0.95f, -0.05f), 0.22f, 7, 0.05f);
            Ball("Gold", P3(0f, 1.05f, 0.05f), 0.22f, 9, 0.05f);
            BallS("Gold", P3(0.1f, 0.55f, -0.5f), P3(0.4f, 0.2f, 0.18f), 11, 0.05f);
            BallS("Gold", P3(0.15f, 0.1f, -0.85f), P3(0.38f, 0.12f, 0.24f), 13, 0.05f);
            BallS("Gold", P3(-0.35f, 0.05f, -1.0f), P3(0.16f, 0.05f, 0.12f), 15, 0.05f);
            Ball("Red", P3(-0.1f, 1.18f, 0f), 0.08f, 1);
            Ball("Teal", P3(0.3f, 1.14f, -0.1f), 0.08f, 2);
            Ball("Pink", P3(0.35f, 0.18f, -0.85f), 0.07f, 3);
            Ball("White", P3(-0.28f, 1.05f, 0.1f), 0.07f, 4);
            Ball("Blue", P3(-0.05f, 0.18f, -1.0f), 0.07f, 5);
        }

        private void StoneBody()
        {
            Box("RockLight", P3(0f, 0.33f, 0f), P3(1.15f, 0.66f, 0.74f));
            Box("RockDark", P3(0f, 0.05f, 0f), P3(1.27f, 0.1f, 0.86f));
            Box("Gold", P3(0f, 0.64f, -0.37f), P3(1.17f, 0.05f, 0.05f));
            Box("Gold", P3(0f, 0.64f, 0.37f), P3(1.17f, 0.05f, 0.05f));
            foreach (float x in new[] { -0.575f, 0.575f }) Box("Gold", P3(x, 0.33f, -0.37f), P3(0.05f, 0.66f, 0.05f));
            BoxR("Gold", P3(0f, 0.35f, -0.38f), P3(0.24f, 0.24f, 0.04f), Quaternion.Euler(0f, 0f, 45f));
            Ball("Blue", P3(0f, 0.35f, -0.42f), 0.07f, 1);
            Box("Gold", P3(0f, 0.6f, 0f), P3(1.0f, 0.06f, 0.6f));
            BallS("Gold", P3(0f, 0.68f, 0f), P3(0.4f, 0.16f, 0.24f), 3, 0.06f);
            Ball("Blue", P3(-0.28f, 0.76f, 0f), 0.13f, 4, 0.06f);
            Ball("Teal", P3(0.25f, 0.78f, 0.05f), 0.12f, 5, 0.06f);
            Ball("Blue", P3(0.02f, 0.84f, -0.08f), 0.1f, 6, 0.05f);
            Coin(-0.8f, -0.7f); Coin(0.7f, -0.85f);
        }

        private void PotBody()
        {
            Cone("CoralDark", P3(0f, 0f, 0f), 0.36f, 0.54f, 0.5f, 10);
            Cone("CoralDark", P3(0f, 0.5f, 0f), 0.54f, 0.34f, 0.36f, 10);
            Cone("CoralDark", P3(0f, 0.86f, 0f), 0.34f, 0.4f, 0.09f, 10);
            Cone("Brass", P3(0f, 0.4f, 0f), 0.545f, 0.545f, 0.05f, 10);
            BallS("Gold", P3(0f, 0.97f, 0f), P3(0.38f, 0.2f, 0.38f), 3, 0.06f);
            Ball("Gold", P3(-0.15f, 1.1f, 0.05f), 0.18f, 5, 0.05f);
            Ball("Gold", P3(0.17f, 1.12f, -0.05f), 0.17f, 7, 0.05f);
            Ball("Red", P3(0.05f, 1.22f, 0f), 0.08f, 1);
            Ball("Teal", P3(-0.1f, 1.2f, -0.12f), 0.07f, 2);
            BallS("Gold", P3(0.32f, 0.8f, -0.4f), P3(0.2f, 0.1f, 0.14f), 11, 0.05f);
            BallS("Gold", P3(0.4f, 0.05f, -0.8f), P3(0.3f, 0.08f, 0.2f), 13, 0.05f);
            // Altın dolu kese.
            Cone("Straw", P3(0.95f, 0f, -0.35f), 0.3f, 0.18f, 0.46f, 8);
            Ball("Straw", P3(0.95f, 0.5f, -0.35f), 0.2f, 4, 0.06f);
            Cone("Rope", P3(0.95f, 0.4f, -0.35f), 0.19f, 0.19f, 0.05f, 8);
            Coin(0.6f, -0.9f); Coin(-0.7f, -0.75f);
        }

        private void Coin(float x, float z) => BallS("Gold", P3(x, 0.02f, z), P3(0.09f, 0.02f, 0.09f), 7, 0.02f);

        // Yarım silindir kapak: menteşe orijin, önüne (-z) doğru uzanır.
        private Vector3 Arc(float x, float t, float depth, float height, float pad)
        {
            float angle = t * Mathf.PI;
            return P3(x, Mathf.Sin(angle) * (height + pad), -depth * 0.5f - Mathf.Cos(angle) * (depth * 0.5f + pad));
        }

        private void Dome(string m, float width, float depth, float height)
        {
            const int steps = 6;
            Vector3 inside = P3(0f, height * 0.3f, -depth * 0.5f);
            float hw = width * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                kit.Face(a[m], inside, Arc(-hw, t0, depth, height, 0f), Arc(hw, t0, depth, height, 0f), Arc(hw, t1, depth, height, 0f),
                    Arc(-hw, t1, depth, height, 0f));
                foreach (float x in new[] { -hw, hw })
                    kit.Triangle(a[m], inside, P3(x, 0f, -depth * 0.5f), Arc(x, t0, depth, height, 0f), Arc(x, t1, depth, height, 0f));
            }

            kit.Face(a[m], inside, P3(-hw, 0f, 0f), P3(hw, 0f, 0f), P3(hw, 0f, -depth), P3(-hw, 0f, -depth));
        }

        private void DomeStrip(string m, float x, float stripWidth, float depth, float height)
        {
            const int steps = 6;
            Vector3 inside = P3(x, height * 0.3f, -depth * 0.5f);
            float x0 = x - stripWidth * 0.5f, x1 = x + stripWidth * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                kit.Face(a[m], inside, Arc(x0, t0, depth, height, 0.025f), Arc(x1, t0, depth, height, 0.025f),
                    Arc(x1, t1, depth, height, 0.025f), Arc(x0, t1, depth, height, 0.025f));
            }
        }

        // ---------------------------------------------------------------- Isaret, cukur, kurek

        /// <summary>Gömülü hazinenin işareti: yere çakılmış iki kırmızı tahta, X.</summary>
        public void Mark()
        {
            BoxR("Red", P3(0f, 0.04f, 0f), P3(1.7f, 0.07f, 0.24f), Quaternion.Euler(0f, 40f, 0f));
            BoxR("Red", P3(0f, 0.04f, 0f), P3(1.7f, 0.07f, 0.24f), Quaternion.Euler(0f, -40f, 0f));
        }

        /// <summary>Kazılan çukur: koyu toprak.</summary>
        public void Pit()
        {
            Box("WoodDark", P3(0f, 0.02f, 0f), P3(1.5f, 0.04f, 1.1f));
            Box("PlankC", P3(0f, 0.025f, 0f), P3(1.2f, 0.04f, 0.85f));
        }

        /// <summary>Çıkan toprak: çukurun iki yanında yığınlar.</summary>
        public void Mounds()
        {
            BallS("Teak", P3(-1.0f, 0.1f, 0.2f), P3(0.55f, 0.28f, 0.42f), 3, 0.08f);
            BallS("Teak", P3(0.95f, 0.08f, 0.45f), P3(0.45f, 0.22f, 0.36f), 5, 0.08f);
            BallS("Teak", P3(0.1f, 0.08f, 0.8f), P3(0.5f, 0.2f, 0.3f), 7, 0.08f);
        }

        /// <summary>Küreğin tabanı y = 0'da, sapı yukarı doğru.</summary>
        public void Shovel()
        {
            Beam("WoodDark", P3(0f, 0.25f, 0f), P3(0f, 1.4f, 0f), 0.07f);
            Beam("WoodDark", P3(-0.13f, 1.4f, 0f), P3(0.13f, 1.4f, 0f), 0.07f);
            Box("Metal", P3(0f, 0.2f, 0f), P3(0.3f, 0.3f, 0.04f));
            BoxR("Metal", P3(0f, 0.02f, 0f), P3(0.21f, 0.21f, 0.04f), Quaternion.Euler(0f, 0f, 45f));
            Box("Brass", P3(0f, 0.37f, 0f), P3(0.1f, 0.1f, 0.08f));
        }
    }
}
