using System;
using System.Collections.Generic;
using UnityEngine;
using static Tidebound.EditorTools.HarborModels;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Derin denizin dünyası (yaklaşık 210 x 420 m). Güneyden (-Z) girilir, kuzeye gidildikçe basamak basamak derinleşir:
    /// Alacakaranlık (-45 m), Gece yarısı (-95 m), Dip (-155 m, içinde -185 m'lik bir çukur). Her katmanın kendi yer işaretleri
    /// vardır; kenarlar kanyon duvarıdır. Konumlar bölgenin yerel eksenindedir; katı şeyler elipsoit listesine eklenir
    /// (zemin ayrıca MeshCollider taşır).
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private const float TwilightFloor = -45f;
        private const float MidnightFloor = -95f;
        private const float AbyssFloor = -155f;
        private const float TrenchDepth = 30f;

        // Yer işaretleri (x, z). Alacakaranlık.
        private static readonly Vector2 CaveAt = new Vector2(-62f, -150f);
        private static readonly Vector2 NeedlesAt = new Vector2(62f, -148f);
        private static readonly Vector2 GardenAt = new Vector2(16f, -122f);
        private static readonly Vector2 KelpAt = new Vector2(-34f, -102f);
        // Gece yarısı.
        private static readonly Vector2 WreckAt = new Vector2(58f, 2f);
        private static readonly Vector2 ArchAt = new Vector2(-60f, 40f);
        private static readonly Vector2 ForestAt = new Vector2(-70f, -18f);
        private static readonly Vector2 GroveAt = new Vector2(74f, 52f);
        private static readonly Vector2 RuinsAt = new Vector2(-6f, 2f);
        private static readonly Vector2 PlaneAt = new Vector2(20f, -34f);
        private static readonly Vector2 AnchorAt = new Vector2(24f, 42f);
        // Dip.
        private static readonly Vector2 WhaleAt = new Vector2(-58f, 142f);
        private static readonly Vector2 VentsAt = new Vector2(48f, 146f);
        private static readonly Vector2 CrystalAt = new Vector2(-34f, 188f);
        private static readonly Vector2 PlainAt = new Vector2(78f, 190f);

        /// <summary>Dip'teki çukurun verilen kuzeydeki orta çizgisi.</summary>
        private static float TrenchX(float z) => 8f + 6f * Mathf.Sin(z * 0.045f);

        private static float DeepFloor(float x, float z)
        {
            // Uçurum kenarları cetvelle çizilmiş gibi durmasın.
            float edge = z + 6f * Mathf.Sin(x * 0.045f) + 3f * Mathf.Sin(x * 0.13f + 1f);
            float h = Mathf.Lerp(TwilightFloor, MidnightFloor, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-76f, -48f, edge)));
            h = Mathf.Lerp(h, AbyssFloor, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(70f, 102f, edge)));
            // Geniş tepeler ve küçük dalgalar.
            h += (Mathf.PerlinNoise(x * 0.028f + 3f, z * 0.028f + 7f) - 0.5f) * 11f;
            h += 1.1f * Mathf.Sin(x * 0.17f + z * 0.11f) + 0.5f * Mathf.Sin(x * 0.31f - z * 0.23f);

            // Yer işaretlerinin altı düz olsun.
            void Flat(Vector2 at, float inner, float outer, float level)
            {
                float d = Vector2.Distance(new Vector2(x, z), at);
                h = Mathf.Lerp(h, level, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(inner, outer, d)));
            }

            Flat(new Vector2(0f, -185f), 12f, 22f, TwilightFloor);
            Flat(CaveAt + new Vector2(0f, 13f), 17f, 24f, TwilightFloor);
            Flat(NeedlesAt, 28f, 38f, TwilightFloor);
            Flat(GardenAt, 20f, 28f, TwilightFloor);
            Flat(KelpAt, 17f, 25f, TwilightFloor);
            Flat(WreckAt, 13f, 21f, MidnightFloor);
            Flat(ArchAt, 12f, 18f, MidnightFloor);
            Flat(ForestAt, 16f, 24f, MidnightFloor);
            Flat(GroveAt, 10f, 16f, MidnightFloor);
            Flat(RuinsAt, 21f, 30f, MidnightFloor);
            Flat(PlaneAt, 10f, 15f, MidnightFloor);
            Flat(AnchorAt, 9f, 15f, MidnightFloor);
            Flat(WhaleAt, 15f, 23f, AbyssFloor);
            Flat(VentsAt + new Vector2(6f, 7f), 20f, 28f, AbyssFloor);
            Flat(CrystalAt, 19f, 27f, AbyssFloor);
            Flat(PlainAt, 14f, 24f, AbyssFloor);

            // Dip'teki çukur.
            float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 5f, Mathf.Abs(x - TrenchX(z))));
            float along = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(118f, 134f, z)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(214f, 200f, z));
            h -= TrenchDepth * across * along;

            // Kanyon duvarları: yanlarda ve iki uçta yüzeye yakın yükselir.
            float side = Mathf.Abs(x) - (112f + 4f * Mathf.Sin(z * 0.05f) + 2f * Mathf.Sin(z * 0.17f));
            float ends = Mathf.Max(-214f - z, z - 224f) + 3f * Mathf.Sin(x * 0.08f);
            float outside = Mathf.Max(side, ends);
            if (outside > 0f)
            {
                float top = -6f + 3f * Mathf.Sin(x * 0.21f) * Mathf.Cos(z * 0.13f);
                float rise = Mathf.SmoothStep(0f, 1f, outside / 36f);
                // Basamaklı kaya yüzü.
                rise = Mathf.Lerp(rise, Mathf.Floor(rise * 7f + 0.5f) / 7f, 0.6f);
                h = Mathf.Lerp(h, top, rise);
            }

            return h;
        }

        private void BuildDeepWorld(Transform zone, List<Vector3> rockCenters, List<Vector3> rockRadii)
        {
            var rng = new System.Random(23);
            float R() => (float)rng.NextDouble();
            float Range(float a, float b) => a + (b - a) * R();

            Material Glowing(string name, Color color, float glow)
            {
                Material material = HarborAssets.Lit(name, color, 0.35f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * glow);
                SaveMaterial(material);
                return material;
            }

            Material sand = HarborAssets.Lit("DeepSand", new Color(0.38f, 0.44f, 0.52f));
            Material sandDark = HarborAssets.Lit("DeepSandDark", new Color(0.31f, 0.37f, 0.46f));
            Material mud = HarborAssets.Lit("DeepMud", new Color(0.27f, 0.31f, 0.40f));
            Material mudDark = HarborAssets.Lit("DeepMudDark", new Color(0.21f, 0.24f, 0.33f));
            Material ooze = HarborAssets.Lit("DeepOoze", new Color(0.27f, 0.24f, 0.32f));
            Material oozeDark = HarborAssets.Lit("DeepOozeDark", new Color(0.21f, 0.18f, 0.26f));
            Material stone = HarborAssets.Lit("DeepRock", new Color(0.34f, 0.37f, 0.47f));
            Material stoneDark = HarborAssets.Lit("DeepRockDark", new Color(0.22f, 0.25f, 0.34f));
            Material wood = HarborAssets.Lit("DeepWreckWood", new Color(0.36f, 0.27f, 0.22f));
            Material woodDark = HarborAssets.Lit("DeepWreckWoodDark", new Color(0.24f, 0.18f, 0.17f));
            Material moss = HarborAssets.Lit("DeepWreckMoss", new Color(0.24f, 0.38f, 0.32f));
            Material iron = HarborAssets.Lit("DeepWreckIron", new Color(0.30f, 0.28f, 0.30f), 0.2f);
            Material rust = HarborAssets.Lit("DeepRust", new Color(0.46f, 0.27f, 0.20f), 0.15f);
            Material sail = HarborAssets.Lit("DeepWreckSail", new Color(0.62f, 0.60f, 0.54f));
            Material ivory = HarborAssets.Lit("DeepBone", new Color(0.82f, 0.79f, 0.70f));
            Material ivoryDark = HarborAssets.Lit("DeepBoneDark", new Color(0.62f, 0.58f, 0.52f));
            Material vent = HarborAssets.Lit("DeepVent", new Color(0.24f, 0.20f, 0.22f));
            Material sulfur = HarborAssets.Lit("DeepSulfur", new Color(0.72f, 0.58f, 0.24f));
            Material coralRed = HarborAssets.Lit("DeepCoralRed", new Color(0.66f, 0.28f, 0.34f));
            Material coralOrange = HarborAssets.Lit("DeepCoralOrange", new Color(0.78f, 0.46f, 0.28f));
            Material coralViolet = HarborAssets.Lit("DeepCoralViolet", new Color(0.48f, 0.34f, 0.62f));
            Material coralPink = HarborAssets.Lit("DeepCoralPink", new Color(0.80f, 0.50f, 0.58f));
            Material kelp = HarborAssets.Lit("DeepKelp", new Color(0.20f, 0.36f, 0.24f));
            Material kelpLeaf = HarborAssets.Lit("DeepKelpLeaf", new Color(0.36f, 0.50f, 0.24f));
            Material ruin = HarborAssets.Lit("DeepRuin", new Color(0.52f, 0.56f, 0.58f));
            Material ruinDark = HarborAssets.Lit("DeepRuinDark", new Color(0.36f, 0.40f, 0.45f));
            Material planePaint = HarborAssets.Lit("DeepPlane", new Color(0.50f, 0.56f, 0.50f), 0.2f);
            Material planeRed = HarborAssets.Lit("DeepPlaneRed", new Color(0.62f, 0.24f, 0.20f), 0.2f);
            Material glass = HarborAssets.Lit("DeepPlaneGlass", new Color(0.10f, 0.16f, 0.24f), 0.7f);
            Material crystalBlue = Glowing("DeepCrystalBlue", new Color(0.24f, 0.68f, 0.86f), 0.55f);
            Material crystalViolet = Glowing("DeepCrystalViolet", new Color(0.56f, 0.34f, 0.84f), 0.55f);
            Material crystalPink = Glowing("DeepCrystalPink", new Color(0.86f, 0.42f, 0.70f), 0.5f);
            Material cyan = HarborAssets.Unlit("DeepGlowCyan", new Color(0.30f, 0.92f, 0.95f));
            Material pink = HarborAssets.Unlit("DeepGlowPink", new Color(0.88f, 0.42f, 0.92f));
            Material lime = HarborAssets.Unlit("DeepGlowLime", new Color(0.62f, 0.95f, 0.50f));
            Material ember = HarborAssets.Unlit("DeepEmber", new Color(1f, 0.46f, 0.16f));
            Material gold = HarborAssets.Unlit("DeepGold", new Color(0.95f, 0.76f, 0.28f));
            Material[] glows = { cyan, pink, lime };
            Material[] coralColors = { coralRed, coralOrange, coralViolet, coralPink };

            Vector3 Ground(float x, float z) => new Vector3(x, DeepFloor(x, z), z);
            Vector3 Around(Vector2 centre, float radius)
            {
                float angle = R() * Mathf.PI * 2f, d = Mathf.Sqrt(R()) * radius;
                return Ground(centre.x + Mathf.Cos(angle) * d, centre.y + Mathf.Sin(angle) * d);
            }

            void Solid(Vector3 center, Vector3 half)
            {
                rockCenters.Add(center);
                rockRadii.Add(half);
            }

            void Put(string name, MeshKit kit)
            {
                Mesh mesh = HarborAssets.Save(name, kit.ToMesh(name));
                Instance(name, zone, mesh, kit.Materials, default, false);
            }

            // Serpiştirilen şeyler görünmeyeni çizilmesin diye bölge bölge ayrı mesh'lere toplanır.
            var chunks = new Dictionary<string, MeshKit>();
            MeshKit Chunk(string group, Vector3 at)
            {
                string key = $"{group}_{Mathf.FloorToInt(at.x / 70f) + 2}_{Mathf.FloorToInt(at.z / 70f) + 4}";
                if (!chunks.TryGetValue(key, out MeshKit kit)) chunks[key] = kit = new MeshKit();
                return kit;
            }

            void Boulder(MeshKit kit, Vector3 at, Vector3 size, bool dark)
            {
                kit.Ball(dark ? stoneDark : stone, at + Vector3.up * size.y * 0.45f, size, 0.22f, rng.Next(100000));
                Solid(at + Vector3.up * size.y * 0.45f, size * 0.88f);
            }

            // ---- Taban.
            const float cell = 4f, west = -160f, south = -264f;
            const int across = 80, along = 132, tileX = 10, tileZ = 12;
            var grid = new Vector3[across + 1, along + 1];
            for (int i = 0; i <= across; i++)
            for (int j = 0; j <= along; j++)
            {
                float x = west + i * cell + Range(-0.28f, 0.28f) * cell, z = south + j * cell + Range(-0.28f, 0.28f) * cell;
                grid[i, j] = Ground(x, z);
            }

            int tile = 0;
            for (int partX = 0; partX < across / tileX; partX++)
            for (int partZ = 0; partZ < along / tileZ; partZ++)
            {
                var bed = new MeshKit();

                void Face(Vector3 a, Vector3 b, Vector3 c)
                {
                    float slope = Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y);
                    Vector3 middle = (a + b + c) / 3f;
                    bool shade = Mathf.PerlinNoise(middle.x * 0.09f + 11f, middle.z * 0.09f + 5f) > 0.52f;
                    Material material = slope < 0.72f ? (shade ? stoneDark : stone)
                        : middle.y > -68f ? (shade ? sandDark : sand)
                        : middle.y > -122f ? (shade ? mudDark : mud)
                        : shade ? oozeDark : ooze;
                    bed.Triangle(material, middle + Vector3.down * 20f, a, b, c);
                }

                for (int i = partX * tileX; i < (partX + 1) * tileX; i++)
                for (int j = partZ * tileZ; j < (partZ + 1) * tileZ; j++)
                {
                    Face(grid[i, j], grid[i, j + 1], grid[i + 1, j + 1]);
                    Face(grid[i, j], grid[i + 1, j + 1], grid[i + 1, j]);
                }

                Mesh mesh = HarborAssets.Save("DeepSeabed" + tile, bed.ToMesh("DeepSeabed" + tile));
                Instance("Taban" + tile, zone, mesh, bed.Materials, default, false).AddComponent<MeshCollider>().sharedMesh = mesh;
                tile++;
            }

            // ---- Serpiştirilmiş kayalar ve sivri sütunlar; yer işaretlerine ve girişe yer bırakılır.
            var keep = new (Vector2 at, float radius)[]
            {
                (new Vector2(0f, -185f), 18f), (CaveAt + new Vector2(0f, 12f), 24f), (NeedlesAt, 32f), (GardenAt, 23f), (KelpAt, 20f),
                (WreckAt, 18f), (ArchAt, 16f), (ForestAt, 19f), (GroveAt, 12f), (RuinsAt, 25f), (PlaneAt, 14f), (AnchorAt, 12f),
                (WhaleAt, 20f), (VentsAt, 17f), (VentsAt + new Vector2(17f, 15f), 10f), (CrystalAt, 22f), (PlainAt, 9f)
            };

            Vector3 Open(float fromZ, float toZ, float reach = 104f)
            {
                for (int attempt = 0; attempt < 300; attempt++)
                {
                    var at = new Vector2(Range(-reach, reach), Range(fromZ, toZ));
                    bool free = !(at.y > 122f && at.y < 210f && Mathf.Abs(at.x - TrenchX(at.y)) < 17f);
                    foreach (var (centre, radius) in keep) free &= Vector2.Distance(at, centre) > radius;
                    if (free) return Ground(at.x, at.y);
                }

                return Ground(reach, fromZ);
            }

            var bands = new[] { (-208f, -80f), (-44f, 66f), (106f, 218f) };
            foreach (var (from, to) in bands)
            {
                for (int i = 0; i < 120; i++)
                {
                    float size = Range(0.7f, 3.0f);
                    Vector3 at = Open(from, to);
                    Boulder(Chunk("DeepRocks", at), at, new Vector3(1.2f, 0.85f, 1.0f) * size, i % 3 == 0);
                }

                for (int i = 0; i < 16; i++)
                {
                    Vector3 at = Open(from, to, 100f);
                    float height = Range(6f, 17f), width = Range(1.2f, 2.6f);
                    for (int k = 0; k < 4; k++)
                        Boulder(Chunk("DeepRocks", at), at + Vector3.up * (k * height / 4f - 0.3f),
                            new Vector3(width * (1f - k * 0.2f), height / 6f, width * (1f - k * 0.2f)), k % 2 == 1);
                }
            }

            // Duvar diplerindeki yığınlar kanyonu kayalık gösterir.
            void Rubble(float x, float z)
            {
                float size = Range(2.6f, 6f);
                Vector3 at = Ground(x, z) - Vector3.up;
                Boulder(Chunk("DeepRocks", at), at, new Vector3(1.0f, 1.2f, 1.1f) * size, R() < 0.5f);
            }

            for (float z = -206f; z <= 216f; z += 9f)
                foreach (float x in new[] { -1f, 1f }) Rubble(x * Range(110f, 115f), z + Range(-2.5f, 2.5f));
            for (float x = -104f; x <= 104f; x += 10f)
                foreach (float z in new[] { -213f, 223f }) Rubble(x + Range(-2.5f, 2.5f), z + Range(-2f, 2f));

            // ---- Uçurum yüzlerinde sarkan kayalar.
            foreach (float edge in new[] { -62f, 86f })
                for (float x = -102f; x <= 104f; x += 11f)
                {
                    float z = edge - 6f * Mathf.Sin(x * 0.045f) - 3f * Mathf.Sin(x * 0.13f + 1f) + Range(-5f, 5f);
                    Vector3 at = Ground(x + Range(-4f, 4f), z) - Vector3.up * 1.6f;
                    Boulder(Chunk("DeepRocks", at), at, new Vector3(2.8f, 2.2f, 1.9f) * Range(0.8f, 1.6f), R() < 0.6f);
                }

            // ---- Mağara (Alacakaranlık): ağzı güneye bakan uzun bir tünel.
            var cave = new MeshKit();
            float floor = TwilightFloor;
            for (int i = 0; i < 8; i++)
            {
                float z = CaveAt.y + i * 3.6f;
                foreach (float x in new[] { -1f, 1f })
                {
                    Boulder(cave, new Vector3(CaveAt.x + x * 9.6f, floor - 1f, z), new Vector3(3.6f, 5.2f + Range(-0.4f, 0.8f), 2.9f), i % 2 == 0);
                    Boulder(cave, new Vector3(CaveAt.x + x * 8.6f, floor + 5.5f, z), new Vector3(3.2f, 3.8f, 2.8f), i % 2 == 1);
                }

                foreach (float x in new[] { -4.8f, 0f, 4.8f })
                    Boulder(cave, new Vector3(CaveAt.x + x, floor + 10.4f + Range(-0.3f, 0.6f), z), new Vector3(3.9f, 2.2f, 2.9f), (i + (int)x) % 2 == 0);
            }

            for (int k = -2; k <= 2; k++)
            {
                Boulder(cave, new Vector3(CaveAt.x + k * 3.8f, floor - 1f, CaveAt.y + 28.5f), new Vector3(3.0f, 5.0f, 2.6f), k % 2 == 0);
                Boulder(cave, new Vector3(CaveAt.x + k * 3.6f, floor + 6f, CaveAt.y + 28f), new Vector3(2.8f, 4.2f, 2.4f), k % 2 != 0);
            }

            // Tepesinde bir kaya yığını: uzaktan bakınca mağara bir tepe gibi durur.
            for (int i = 0; i < 26; i++)
                Boulder(cave, new Vector3(CaveAt.x + Range(-9f, 9f), floor + Range(10.5f, 14f), CaveAt.y + Range(0f, 26f)),
                    new Vector3(1.2f, 0.9f, 1.2f) * Range(1.4f, 3.2f), i % 2 == 0);

            // İçeride ışıyan kristaller.
            for (int i = 0; i < 52; i++)
            {
                float x = R() < 0.5f ? -1f : 1f;
                var foot = new Vector3(CaveAt.x + x * Range(4.6f, 6.0f), floor + Range(0.2f, 1.2f), CaveAt.y + Range(2f, 25f));
                Vector3 tip = foot + new Vector3(-x * Range(0.2f, 0.8f), Range(0.5f, 1.6f), Range(-0.4f, 0.4f));
                cave.Beam(glows[i % 2], foot, tip, Range(0.10f, 0.22f));
            }

            Put("DeepCave", cave);

            // ---- Taş iğneler ormanı (Alacakaranlık): aralarından dolaşılabilen yüksek sütunlar.
            var feet = new List<Vector3>();
            for (int attempt = 0; attempt < 600 && feet.Count < 34; attempt++)
            {
                Vector3 at = Around(NeedlesAt, 29f);
                if (feet.TrueForAll(other => Vector2.Distance(new Vector2(other.x, other.z), new Vector2(at.x, at.z)) > 8.5f)) feet.Add(at);
            }

            foreach (Vector3 at in feet)
            {
                float height = Range(11f, 30f), width = Range(1.3f, 2.6f);
                int pieces = Mathf.CeilToInt(height / 3.4f);
                float piece = height / pieces;
                for (int k = 0; k < pieces; k++)
                {
                    float thin = width * (1f - 0.65f * k / pieces);
                    Boulder(Chunk("DeepNeedles", at), at + new Vector3(Range(-0.3f, 0.3f), k * piece - 0.4f, Range(-0.3f, 0.3f)),
                        new Vector3(thin, piece * 0.85f, thin), k % 3 == 1);
                }
            }

            // ---- Mercan bahçesi (Alacakaranlık).
            void Fan(MeshKit kit, Vector3 foot, float size, Material color)
            {
                var turn = Quaternion.Euler(0f, Range(-60f, 60f), 0f);
                for (int k = -3; k <= 3; k++)
                {
                    float a = k * 0.3f;
                    Vector3 mid = foot + turn * new Vector3(Mathf.Sin(a) * 0.7f, Mathf.Cos(a) * 0.8f, 0f) * size;
                    Vector3 end = foot + turn * new Vector3(Mathf.Sin(a) * 1.5f, Mathf.Cos(a) * (1.5f + (k % 2 == 0 ? 0.25f : 0f)), 0f) * size;
                    kit.Beam(color, foot, mid, 0.12f * size);
                    kit.Beam(color, mid, end, 0.07f * size);
                    kit.Ball(color, end, Vector3.one * 0.09f * size);
                }
            }

            var garden = new MeshKit();
            for (int i = 0; i < 70; i++) Fan(garden, Around(GardenAt, 21f), Range(0.9f, 2.8f), coralColors[rng.Next(4)]);
            for (int i = 0; i < 24; i++)
            {
                float size = Range(0.6f, 2.0f);
                Vector3 at = Around(GardenAt, 20f) + Vector3.up * size * 0.3f;
                garden.Ball(coralColors[rng.Next(4)], at, new Vector3(size, size * 0.68f, size), 0.16f, rng.Next(100000));
                if (size > 1.2f) Solid(at, new Vector3(size, size * 0.68f, size) * 0.85f);
            }

            for (int i = 0; i < 26; i++)
            {
                Vector3 at = Around(GardenAt, 21f);
                Material color = coralColors[rng.Next(4)];
                int tubes = 4 + rng.Next(4);
                for (int k = 0; k < tubes; k++)
                {
                    Vector3 foot = at + new Vector3(Range(-0.7f, 0.7f), -0.1f, Range(-0.7f, 0.7f));
                    var tilt = Quaternion.Euler(Range(-18f, 18f), Range(0f, 360f), Range(-18f, 18f));
                    float height = Range(0.8f, 3f), radius = Range(0.16f, 0.34f);
                    garden.Frustum(color, foot, radius, radius * 1.35f, height, 7, tilt, stoneDark);
                }
            }

            Put("DeepGarden", garden);

            // ---- Yosun ormanı (Alacakaranlık): uzun şeritler; içinden geçilir.
            var forestKelp = new MeshKit();
            for (int i = 0; i < 84; i++)
            {
                Vector3 foot = Around(KelpAt, 18f) + Vector3.down * 0.3f;
                float height = Range(8f, 22f), phase = R() * 6f;
                const int joints = 8;
                Vector3 last = foot;
                for (int k = 1; k <= joints; k++)
                {
                    float t = k / (float)joints;
                    Vector3 next = foot + new Vector3(Mathf.Sin(k * 0.9f + phase) * 0.9f * t, height * t, Mathf.Cos(k * 0.7f + phase) * 0.7f * t);
                    forestKelp.Beam(kelp, last, next, 0.2f - 0.1f * t);
                    Vector3 side = Quaternion.Euler(0f, phase * 57f + k * 137f, 0f) * Vector3.right;
                    forestKelp.Sheet(k % 2 == 0 ? kelpLeaf : kelp, next, next + side * 1.5f + Vector3.up * 0.3f, next + side * 0.3f + Vector3.up * 1.2f);
                    last = next;
                }
            }

            Put("DeepKelp", forestKelp);

            // ---- Batık gemi (Gece yarısı).
            var wreck = new MeshKit();
            Vector3 hullAt = Ground(WreckAt.x, WreckAt.y) + Vector3.down * 0.7f;
            Quaternion lean = Quaternion.Euler(0f, 52f, 14f);
            Vector3 W(float x, float y, float z) => hullAt + lean * new Vector3(x, y, z);
            float[] stationZ = { -11f, -8.5f, -6f, -3.5f, -1f, 1.5f, 4f, 6.5f, 9f, 11.5f };
            float[] beamWidth = { 2.6f, 3.3f, 3.8f, 4.0f, 4.0f, 3.9f, 3.5f, 2.8f, 1.7f, 0.25f };
            float[] deckHeight = { 4.4f, 3.7f, 3.3f, 3.1f, 3.1f, 3.1f, 3.3f, 3.7f, 4.3f, 5.0f };
            Vector3 Strake(int i, int level, float side)
            {
                float w = beamWidth[i], d = deckHeight[i];
                float x = level == 0 ? 0f : level == 1 ? w * 0.68f : level == 2 ? w : w * 1.02f;
                float y = level == 0 ? 0f : level == 1 ? 0.55f : level == 2 ? 1.8f : d;
                return W(side * x, y, stationZ[i]);
            }

            for (int i = 0; i < stationZ.Length; i++)
                foreach (float side in new[] { -1f, 1f })
                for (int level = 0; level < 3; level++)
                    wreck.Beam(woodDark, Strake(i, level, side), Strake(i, level + 1, side), 0.34f);

            for (int i = 0; i + 1 < stationZ.Length; i++)
            {
                wreck.Beam(woodDark, Strake(i, 0, 1f), Strake(i + 1, 0, 1f), 0.5f);
                foreach (float side in new[] { -1f, 1f })
                {
                    wreck.Beam(wood, Strake(i, 3, side), Strake(i + 1, 3, side), 0.42f);
                    for (int level = 0; level < 3; level++)
                    {
                        // Gövdede delikler: kaburgalar görünür.
                        if (side > 0f && (i == 4 || i == 5) && level > 0 || side < 0f && i == 6 && level == 2 || side > 0f && i == 1 && level == 2) continue;
                        Material plank = (i + level * 2) % 5 == 0 ? moss : level == 1 ? woodDark : wood;
                        wreck.Panel(plank, woodDark, W(0f, 2.4f, (stationZ[i] + stationZ[i + 1]) * 0.5f),
                            Strake(i, level, side), Strake(i, level + 1, side), Strake(i + 1, level + 1, side), Strake(i + 1, level, side));
                    }
                }
            }

            // Güverte parçaları, kıç kamarası, direkler, yelken.
            foreach (int i in new[] { 0, 1, 2, 6, 7 })
                wreck.Box(i % 2 == 0 ? wood : moss, W(0f, deckHeight[i] - 0.25f, (stationZ[i] + stationZ[i + 1]) * 0.5f),
                    new Vector3(beamWidth[i] * 1.75f, 0.2f, 2.45f), lean);
            wreck.Box(wood, W(0f, 5.0f, -9.0f), new Vector3(4.4f, 1.8f, 3.4f), lean);
            wreck.Box(woodDark, W(0f, 6.05f, -9.0f), new Vector3(5.0f, 0.3f, 4.0f), lean);
            foreach (float x in new[] { -1.2f, 0f, 1.2f }) wreck.Box(gold, W(x, 5.1f, -7.26f), new Vector3(0.5f, 0.6f, 0.08f), lean);
            wreck.Beam(wood, W(0f, 1f, 2f), W(0.8f, 13f, 1.2f), 0.55f);
            wreck.Beam(woodDark, W(-3.6f, 10.2f, 1.6f), W(4.6f, 9.6f, 1.5f), 0.3f);
            wreck.Sheet(sail, W(-3.4f, 10.0f, 1.7f), W(0.5f, 9.8f, 1.7f), W(-1.9f, 6.2f, 2.3f));
            wreck.Sheet(sail, W(0.9f, 9.7f, 1.7f), W(4.2f, 9.4f, 1.6f), W(2.6f, 7.4f, 2.2f));
            wreck.Sheet(sail, W(-1.9f, 9.9f, 1.7f), W(1.6f, 9.7f, 1.7f), W(0.2f, 8.1f, 2.1f));
            wreck.Beam(wood, W(0f, 4.6f, 10.6f), W(0f, 6.4f, 15.5f), 0.3f);
            wreck.Beam(woodDark, W(3.8f, 0.4f, -2f), W(8.5f, 0.6f, 4f), 0.45f);

            // Etrafa saçılan yük: sandıklar, variller ve açık hazine sandığı.
            for (int i = 0; i < 16; i++)
            {
                Vector3 at = Ground(WreckAt.x + Range(-12f, 12f), WreckAt.y + Range(-13f, -5f));
                var turn = Quaternion.Euler(Range(-18f, 18f), Range(0f, 90f), Range(-18f, 18f));
                if (i % 2 == 0) wreck.Box(i % 4 == 0 ? wood : woodDark, at + Vector3.up * 0.5f, Vector3.one * Range(0.8f, 1.3f), turn);
                else
                {
                    wreck.Frustum(wood, at, 0.55f, 0.55f, 1.3f, 8, turn);
                    wreck.Frustum(iron, at + turn * Vector3.up * 0.25f, 0.60f, 0.60f, 0.14f, 8, turn);
                    wreck.Frustum(iron, at + turn * Vector3.up * 0.9f, 0.60f, 0.60f, 0.14f, 8, turn);
                }
            }

            Vector3 chest = Ground(WreckAt.x + 3f, WreckAt.y - 8f);
            wreck.Box(woodDark, chest + new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.9f, 1.1f));
            wreck.Box(iron, chest + new Vector3(0f, 0.45f, 0f), new Vector3(0.18f, 0.96f, 1.16f));
            wreck.Box(wood, chest + new Vector3(0f, 1.35f, 0.72f), new Vector3(1.8f, 0.9f, 0.22f), Quaternion.Euler(-18f, 0f, 0f));
            for (int i = 0; i < 34; i++)
                wreck.Ball(gold, chest + new Vector3(Range(-0.75f, 0.75f), 0.92f + Range(0f, 0.16f), Range(-0.42f, 0.42f)), Vector3.one * Range(0.09f, 0.16f));
            Put("DeepWreck", wreck);
            foreach (float z in new[] { -8.5f, -4f, 0.5f, 5f, 9f })
                Solid(W(0f, 1.6f, z), new Vector3(3.0f, 2.2f, 3.0f));
            Solid(W(0f, 5.0f, -9f), new Vector3(2.8f, 1.6f, 2.8f));

            // ---- Batık kent (Gece yarısı): basamaklı taban, sütun dizileri, devrik heykel başı.
            var city = new MeshKit();
            Vector3 cityAt = Ground(RuinsAt.x, RuinsAt.y);
            Vector3 C(float x, float y, float z) => cityAt + new Vector3(x, y, z);
            // Taban basamakları alçaktır: denizaltı zeminin hep üstünde durduğundan içine girmez.
            city.Box(ruinDark, C(0f, 0.15f, 0f), new Vector3(34f, 0.5f, 22f));
            city.Box(ruin, C(0f, 0.5f, 0f), new Vector3(28f, 0.4f, 17f));
            for (int i = 0; i < 7; i++)
                foreach (float z in new[] { -6.5f, 6.5f })
                {
                    float x = -12f + i * 4f;
                    bool broken = (i == 2 && z > 0f) || (i == 5 && z < 0f) || (i == 6 && z > 0f);
                    float height = broken ? Range(2f, 5f) : 10f;
                    city.Box(ruinDark, C(x, 0.95f, z), new Vector3(2.3f, 0.5f, 2.3f));
                    city.Frustum(ruin, C(x, 1.2f, z), 0.85f, 0.7f, height, 9, Quaternion.identity);
                    Solid(C(x, 1.2f + height * 0.5f, z), new Vector3(0.95f, height * 0.56f, 0.95f));
                    if (!broken) city.Box(ruinDark, C(x, 11.45f, z), new Vector3(2.2f, 0.55f, 2.2f));
                }

            foreach (var (from, to, z) in new[] { (-12f, -4f, -6.5f), (4f, 12f, -6.5f), (-12f, -8f, 6.5f), (4f, 12f, 6.5f) })
            {
                city.Box(ruin, C((from + to) * 0.5f, 12.2f, z), new Vector3(to - from + 2.2f, 1.0f, 1.8f));
                for (float x = from; x <= to; x += 2.5f) Solid(C(x, 12.2f, z), new Vector3(1.6f, 0.8f, 1.2f));
            }

            // Devrilmiş sütunlar.
            foreach (var (x, z, turn) in new[] { (-3f, 12.5f, 74f), (9f, -12f, 102f), (16f, 3f, 16f) })
            {
                var lie = Quaternion.Euler(0f, turn, 90f);
                city.Frustum(ruin, C(x, 0.9f, z), 0.85f, 0.72f, 7f, 9, lie, ruinDark);
                Solid(C(x, 0.9f, z) + lie * Vector3.up * 3.5f, new Vector3(2.4f, 1.0f, 2.4f));
            }

            // Kentin ortasında yan yatmış dev heykel başı.
            var nod = Quaternion.Euler(8f, 205f, -17f);
            Vector3 head = C(0f, 3.1f, 0f);
            Vector3 H(float x, float y, float z) => head + nod * new Vector3(x, y, z);
            city.Ball(ruin, head, new Vector3(2.6f, 3.2f, 2.5f), 0.06f, 901);
            city.Box(ruin, H(0f, 0.1f, 2.45f), new Vector3(0.7f, 1.7f, 0.8f), nod);
            city.Box(ruinDark, H(0f, -1.5f, 2.25f), new Vector3(1.7f, 0.4f, 0.5f), nod);
            foreach (float x in new[] { -1f, 1f })
            {
                city.Box(ruinDark, H(x * 1.0f, 1.25f, 2.2f), new Vector3(1.3f, 0.4f, 0.5f), nod);
                city.Ball(cyan, H(x * 0.95f, 0.65f, 2.28f), new Vector3(0.34f, 0.2f, 0.2f));
            }

            for (int k = -3; k <= 3; k++)
                city.Box(ruinDark, H(k * 0.7f, 3.0f - Mathf.Abs(k) * 0.18f, 0.6f), new Vector3(0.4f, 1.1f, 1.8f), nod);
            Solid(head, new Vector3(2.6f, 3.1f, 2.6f));

            // Köşelerde hâlâ yanan ışık taşları ve döküntü.
            foreach (float x in new[] { -15f, 15f })
            foreach (float z in new[] { -9.5f, 9.5f })
            {
                city.Frustum(ruinDark, C(x, 0.2f, z), 0.9f, 0.55f, 2.2f, 6, Quaternion.identity);
                city.Ball(cyan, C(x, 2.95f, z), Vector3.one * 0.42f);
                Solid(C(x, 1.6f, z), new Vector3(0.9f, 1.6f, 0.9f));
            }

            for (int i = 0; i < 46; i++)
            {
                Vector3 at = Around(RuinsAt, 21f);
                city.Box(i % 2 == 0 ? ruin : ruinDark, at + Vector3.up * 0.7f, new Vector3(Range(0.5f, 1.8f), Range(0.4f, 0.9f), Range(0.5f, 1.4f)),
                    Quaternion.Euler(Range(-25f, 25f), Range(0f, 180f), Range(-25f, 25f)));
            }

            Put("DeepRuins", city);

            // ---- Kayıp uçak (Gece yarısı).
            var plane = new MeshKit();
            Vector3 planeAt = Ground(PlaneAt.x, PlaneAt.y) + Vector3.down * 0.3f;
            var list = Quaternion.Euler(6f, -38f, 11f);
            Vector3 P(float x, float y, float z) => planeAt + list * new Vector3(x, y, z);
            var nose = list * Quaternion.Euler(90f, 0f, 0f);
            plane.Frustum(planePaint, P(0f, 1.8f, -7f), 0.45f, 1.5f, 5f, 10, nose, iron);
            plane.Frustum(planePaint, P(0f, 1.8f, -2f), 1.5f, 1.55f, 5f, 10, nose);
            plane.Frustum(planeRed, P(0f, 1.8f, 3f), 1.55f, 1.2f, 2.4f, 10, nose, iron);
            plane.Ball(iron, P(0f, 1.8f, 5.6f), new Vector3(0.45f, 0.45f, 0.6f));
            for (int k = 0; k < 3; k++)
            {
                Vector3 blade = list * Quaternion.Euler(0f, 0f, k * 120f + 20f) * Vector3.up;
                plane.Beam(woodDark, P(0f, 1.8f, 5.7f), P(0f, 1.8f, 5.7f) + blade * 2.8f, 0.3f);
            }

            plane.Box(planePaint, P(-5.4f, 1.5f, 1f), new Vector3(8.4f, 0.28f, 2.8f), list);
            plane.Box(planeRed, P(-9.9f, 1.5f, 1f), new Vector3(0.9f, 0.3f, 2.8f), list);
            plane.Box(planePaint, P(3.4f, 1.5f, 1f), new Vector3(4.2f, 0.28f, 2.8f), list);
            Vector3 wing = Ground(PlaneAt.x + 9f, PlaneAt.y - 5f);
            plane.Box(planePaint, wing + Vector3.up * 0.5f, new Vector3(5f, 0.28f, 2.6f), Quaternion.Euler(-12f, 24f, 9f));
            plane.Box(planeRed, P(0f, 2.3f, -6f), new Vector3(5.8f, 0.22f, 1.5f), list);
            plane.Box(planePaint, P(0f, 3.6f, -6.2f), new Vector3(0.22f, 2.6f, 1.6f), list);
            plane.Box(glass, P(0f, 3.25f, 1.1f), new Vector3(1.5f, 0.8f, 2.2f), list);
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                plane.Beam(iron, P(x * 0.5f, 1.2f, 1.6f), P(x, -0.2f, 2.2f), 0.2f);
                plane.Ball(woodDark, P(x, -0.2f, 2.2f), new Vector3(0.3f, 0.7f, 0.7f));
            }

            for (int i = 0; i < 9; i++)
                plane.Ball(i % 2 == 0 ? rust : moss, P(Range(-1.1f, 1.1f), 1.8f + Range(0.9f, 1.4f), Range(-5f, 3f)), new Vector3(0.6f, 0.14f, 0.8f), 0.3f, 930 + i);
            Put("DeepPlane", plane);
            foreach (float z in new[] { -5f, -2f, 1f, 4f }) Solid(P(0f, 1.8f, z), new Vector3(1.8f, 1.8f, 1.8f));

            // ---- Dev çapa ve karanlığa yükselen zinciri (Gece yarısı).
            var anchor = new MeshKit();
            Vector3 anchorAt = Ground(AnchorAt.x, AnchorAt.y);
            var slant = Quaternion.Euler(0f, 24f, -11f);
            Vector3 A(float x, float y, float z) => anchorAt + slant * new Vector3(x, y, z);
            anchor.Beam(rust, A(0f, 0.4f, 0f), A(0f, 13f, 0f), 1.2f);
            anchor.Beam(woodDark, A(-4f, 11.2f, 0f), A(4f, 11.2f, 0f), 0.75f);
            foreach (float x in new[] { -4f, 4f }) anchor.Ball(iron, A(x, 11.2f, 0f), Vector3.one * 0.55f);
            Vector3 Arm(float degrees) => A(Mathf.Sin(degrees * Mathf.Deg2Rad) * 5.6f, 0.4f + (1f - Mathf.Cos(degrees * Mathf.Deg2Rad)) * 5f, 0f);
            for (int k = -5; k < 5; k++) anchor.Beam(rust, Arm(k * 16f), Arm((k + 1) * 16f), 1.0f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 tip = Arm(side * 80f);
                anchor.Sheet(iron, tip + slant * new Vector3(side * 0.4f, 1.9f, 0f), tip + slant * new Vector3(-side * 1.3f, -0.3f, 0.2f),
                    tip + slant * new Vector3(side * 1.3f, -0.5f, -0.2f));
            }

            for (int k = 0; k < 12; k++)
            {
                float a = k / 12f * Mathf.PI * 2f, b = (k + 1) / 12f * Mathf.PI * 2f;
                anchor.Beam(iron, A(Mathf.Cos(a) * 1.3f, 14.3f + Mathf.Sin(a) * 1.3f, 0f), A(Mathf.Cos(b) * 1.3f, 14.3f + Mathf.Sin(b) * 1.3f, 0f), 0.4f);
            }

            void Link(Vector3 from, Vector3 to, bool turned)
            {
                Vector3 run = (to - from).normalized;
                Vector3 side = Vector3.Cross(run, turned ? Vector3.forward : Vector3.right).normalized * 0.45f;
                Vector3 start = from - run * 0.2f, stop = to + run * 0.2f;
                anchor.Beam(rust, start + side, stop + side, 0.22f);
                anchor.Beam(rust, start - side, stop - side, 0.22f);
                anchor.Beam(rust, start + side, start - side, 0.22f);
                anchor.Beam(rust, stop + side, stop - side, 0.22f);
            }

            Vector3 last3 = A(0f, 15.6f, 0f);
            Vector3 top = last3 + new Vector3(16f, 34f, 6f);
            for (int k = 1; k <= 30; k++)
            {
                float t = k / 30f;
                Vector3 next = Vector3.Lerp(A(0f, 15.6f, 0f), top, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 5f;
                Link(last3, next, k % 2 == 0);
                last3 = next;
            }

            Vector3 lying = Ground(AnchorAt.x - 1f, AnchorAt.y + 1f) + Vector3.up * 0.3f;
            for (int k = 1; k <= 18; k++)
            {
                Vector3 next = Ground(AnchorAt.x - 1f - k * 0.55f + Mathf.Sin(k * 0.5f) * 1.4f, AnchorAt.y + 1f + k * 0.5f) + Vector3.up * 0.3f;
                Link(lying, next, k % 2 == 0);
                lying = next;
            }

            Put("DeepAnchor", anchor);
            Solid(A(0f, 7f, 0f), new Vector3(1.2f, 7f, 1.2f));
            Solid(A(0f, 1.6f, 0f), new Vector3(4.6f, 1.8f, 1.6f));

            // ---- Kaya kemeri (Gece yarısı).
            var arch = new MeshKit();
            float sill = MidnightFloor;
            foreach (float x in new[] { -1f, 1f })
                for (int k = 0; k < 5; k++)
                    Boulder(arch, new Vector3(ArchAt.x + x * (10.2f - k * 0.25f), sill - 1.2f + k * 2.7f, ArchAt.y + Range(-0.4f, 0.4f)),
                        new Vector3(3.2f - k * 0.2f, 2.6f, 3.0f - k * 0.15f), (k + (x > 0f ? 1 : 0)) % 2 == 0);
            for (int k = 0; k <= 8; k++)
            {
                float a = k / 8f * Mathf.PI;
                Boulder(arch, new Vector3(ArchAt.x - Mathf.Cos(a) * 9.2f, sill + 11.2f + Mathf.Sin(a) * 4.4f, ArchAt.y), new Vector3(2.5f, 2.0f, 2.3f), k % 2 == 0);
            }

            for (int k = 1; k < 8; k++)
            {
                float a = k / 8f * Mathf.PI;
                var hang = new Vector3(ArchAt.x - Mathf.Cos(a) * 9.2f, sill + 11.0f + Mathf.Sin(a) * 4.4f, ArchAt.y + Range(-1f, 1f));
                Vector3 end = hang + Vector3.down * Range(1.0f, 3.2f);
                arch.Beam(moss, hang, end, 0.12f);
                arch.Ball(glows[k % 3], end, Vector3.one * Range(0.16f, 0.28f));
            }

            Put("DeepArch", arch);

            // ---- Işıyan ormanlar (Gece yarısı): ince saplar, yassı ışıklı şapkalar.
            void Glade(string name, Vector2 centre, float radius, int count, float tallest)
            {
                var glade = new MeshKit();
                for (int i = 0; i < count; i++)
                {
                    float angle = R() * Mathf.PI * 2f, d = Mathf.Sqrt(R()) * radius;
                    Vector3 foot = Ground(centre.x + Mathf.Cos(angle) * d, centre.y + Mathf.Sin(angle) * d) + Vector3.down * 0.2f;
                    float height = Range(1.4f, tallest) * (1f - d / (radius * 2f));
                    Vector3 middle = foot + new Vector3(Range(-0.6f, 0.6f), height * 0.55f, Range(-0.6f, 0.6f));
                    Vector3 crown = middle + new Vector3(Range(-0.7f, 0.7f), height * 0.45f, Range(-0.7f, 0.7f));
                    glade.Beam(coralViolet, foot, middle, 0.14f + height * 0.018f);
                    glade.Beam(coralViolet, middle, crown, 0.10f + height * 0.012f);
                    Material tip = glows[rng.Next(3)];
                    float cap = 0.25f + height * 0.11f;
                    glade.Ball(tip, crown, new Vector3(cap, cap * 0.36f, cap), 0.12f, rng.Next(100000));
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 drop = crown + new Vector3(Range(-cap, cap) * 0.8f, -cap * 0.2f, Range(-cap, cap) * 0.8f);
                        glade.Beam(tip, drop, drop + Vector3.down * Range(0.3f, 0.9f), 0.035f);
                    }
                }

                Put(name, glade);
            }

            Glade("DeepForest", ForestAt, 16f, 100, 11f);
            Glade("DeepGrove", GroveAt, 10f, 42, 7f);

            // ---- Balina iskeleti (Dip).
            var whale = new MeshKit();
            Vector3 bodyAt = Ground(WhaleAt.x, WhaleAt.y);
            Quaternion spin = Quaternion.Euler(0f, 62f, 0f);
            Vector3 B(float x, float y, float z) => bodyAt + spin * new Vector3(x, y, z);
            float SpineHeight(float z) => Mathf.Lerp(0.5f, 3.4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-12f, 2f, z)));
            for (int i = 0; i < 20; i++)
            {
                float z = 6.6f - i * 1.02f, size = Mathf.Lerp(0.75f, 0.22f, i / 19f);
                whale.Ball(i % 2 == 0 ? ivory : ivoryDark, B(0f, SpineHeight(z), z), new Vector3(size, size, size * 0.62f), 0.1f, 700 + i);
                if (i < 14) whale.Beam(ivory, B(0f, SpineHeight(z) + size * 0.7f, z), B(0f, SpineHeight(z) + size * 2.3f, z - 0.35f), size * 0.32f);
            }

            for (int i = 0; i < 9; i++)
            {
                float z = 5.6f - i * 1.25f, reach = 3.9f - Mathf.Abs(i - 3) * 0.30f, y = SpineHeight(z);
                foreach (float x in new[] { -1f, 1f })
                {
                    // Bir iki kaburga kırık.
                    bool broken = x < 0f && i == 4 || x > 0f && i == 6;
                    var path = new[] { B(x * 0.3f, y, z), B(x * reach * 0.68f, y + 0.55f, z - 0.15f), B(x * reach, y - 0.9f, z - 0.45f), B(x * reach * 0.82f, 0.1f, z - 0.8f) };
                    for (int k = 0; k < (broken ? 1 : 3); k++) whale.Beam(ivory, path[k], path[k + 1], 0.40f - k * 0.08f);
                    if (broken) whale.Beam(ivoryDark, B(x * reach, 0.15f, z + 0.6f), B(x * (reach + 2.2f), 0.2f, z - 0.4f), 0.28f);
                }
            }

            whale.Ball(ivory, B(0f, 2.6f, 9.0f), new Vector3(2.3f, 1.7f, 2.3f), 0.14f, 41);
            whale.Ball(ivoryDark, B(0f, 1.9f, 11.6f), new Vector3(1.6f, 0.9f, 2.4f), 0.12f, 42);
            whale.Beam(ivory, B(0f, 2.3f, 11.0f), B(0f, 1.1f, 17.0f), 0.85f);
            foreach (float x in new[] { -1f, 1f })
            {
                whale.Beam(ivory, B(x * 1.9f, 1.1f, 8.6f), B(x * 1.5f, 0.35f, 13.0f), 0.42f);
                whale.Beam(ivory, B(x * 1.5f, 0.35f, 13.0f), B(x * 0.25f, 0.3f, 17.2f), 0.34f);
                whale.Ball(oozeDark, B(x * 2.0f, 2.8f, 9.4f), Vector3.one * 0.55f);
                // Yüzgeç kemikleri.
                for (int f = 0; f < 4; f++)
                    whale.Beam(ivoryDark, B(x * 2.6f, 0.6f, 4.8f - f * 0.3f), B(x * (5.2f - f * 0.2f), 0.12f, 4.2f - f * 0.85f), 0.2f);
            }

            Put("DeepWhaleFall", whale);
            Solid(B(0f, 2.3f, 9.4f), new Vector3(2.4f, 2.0f, 2.4f));
            Solid(B(0f, 1.6f, 13f), new Vector3(1.6f, 1.2f, 1.6f));
            for (float z = 5f; z >= -10f; z -= 2.5f) Solid(B(0f, SpineHeight(z), z), new Vector3(1.1f, 1.0f, 1.1f));

            // ---- Sıcak su bacaları (Dip): büyük bir küme ve yanında küçüğü.
            var vents = new MeshKit();
            var chimneys = new (float x, float z, float height, float radius)[]
            {
                (0f, 0f, 19f, 2.8f), (-6f, 3f, 12f, 2.0f), (5.5f, 4.5f, 15f, 2.2f), (4f, -5.5f, 9f, 1.7f), (-4.5f, -5f, 7f, 1.5f),
                (10f, -1.5f, 5f, 1.2f), (-10f, -0.5f, 4f, 1.1f), (16f, 15f, 11f, 1.8f), (19f, 12f, 7f, 1.3f), (14f, 19f, 5f, 1.1f)
            };
            var smokes = new List<Vector3>();
            foreach (var (cx, cz, height, radius) in chimneys)
            {
                Vector3 foot = Ground(VentsAt.x + cx, VentsAt.y + cz) + Vector3.down * 0.4f;
                Vector3 at = foot;
                const int stages = 5;
                for (int k = 0; k < stages; k++)
                {
                    float lower = radius * (1f - k * 0.14f), upper = radius * (1f - (k + 1) * 0.14f) * 0.92f, piece = height / stages;
                    vents.Frustum(k % 2 == 0 ? vent : stoneDark, at, lower, upper, piece + 0.15f, 7, Quaternion.Euler(0f, k * 23f, 0f));
                    vents.Ball(vent, at + new Vector3(Range(-1f, 1f) * lower * 0.8f, piece * Range(0.3f, 0.8f), Range(-1f, 1f) * lower * 0.8f),
                        Vector3.one * radius * 0.34f, 0.35f, rng.Next(100000));
                    at += new Vector3(Range(-0.2f, 0.2f), piece, Range(-0.2f, 0.2f));
                }

                // Ağzındaki kor ve sarı mineral halkası.
                float mouth = radius * 0.3f * 0.92f;
                vents.Ball(sulfur, at + Vector3.up * 0.1f, new Vector3(mouth * 1.7f, 0.22f, mouth * 1.7f), 0.2f, rng.Next(100000));
                vents.Ball(ember, at + Vector3.up * 0.28f, new Vector3(mouth * 1.15f, 0.2f, mouth * 1.15f));
                for (int k = 0; k < 9; k++)
                {
                    float angle = R() * Mathf.PI * 2f;
                    Vector3 crack = foot + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (radius * Range(1.05f, 2.2f));
                    crack.y = DeepFloor(crack.x, crack.z) + 0.08f;
                    if (k < 6) vents.Box(ember, crack, new Vector3(Range(0.5f, 1.7f), 0.08f, 0.14f), Quaternion.Euler(0f, Range(0f, 180f), 0f));
                    else vents.Ball(sulfur, crack, new Vector3(0.55f, 0.18f, 0.55f), 0.3f, rng.Next(100000));
                }

                Solid(foot + Vector3.up * height * 0.5f, new Vector3(radius * 0.95f, height * 0.56f, radius * 0.95f));
                if (height > 6f) smokes.Add(at + Vector3.up * 0.4f);
            }

            Put("DeepVents", vents);

            Mesh ball = HarborAssets.Load<Mesh>(HarborAssets.Root + "/Meshes/DiveBall.asset");
            Material smoke = SubTransparent("DeepSmoke", new Color(0.20f, 0.15f, 0.18f, 0.42f), null, false);
            for (int i = 0; i < smokes.Count; i++)
            {
                ParticleSystem system = Particles("Duman" + i, zone, ball, smoke);
                system.transform.localPosition = smokes[i];
                ParticleSystem.MainModule main = system.main;
                main.playOnAwake = true;
                main.loop = true;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                main.maxParticles = 40;
                ParticleSystem.EmissionModule emission = system.emission;
                emission.rateOverTime = 6f;
                ParticleSystem.ShapeModule shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
                ParticleSystem.VelocityOverLifetimeModule rise = system.velocityOverLifetime;
                rise.enabled = true;
                rise.space = ParticleSystemSimulationSpace.World;
                rise.x = new ParticleSystem.MinMaxCurve(0.25f);
                rise.y = new ParticleSystem.MinMaxCurve(1.5f);
                rise.z = new ParticleSystem.MinMaxCurve(0f);
                ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
                grow.size = new ParticleSystem.MinMaxCurve(2.4f, AnimationCurve.Linear(0f, 0.3f, 1f, 1f));
            }

            // ---- Kristal ovası (Dip).
            var crystals = new MeshKit();
            Material[] gems = { crystalBlue, crystalViolet, crystalPink };
            for (int i = 0; i < 46; i++)
            {
                Vector3 at = Around(CrystalAt, 20f);
                Material gem = gems[rng.Next(3)];
                bool great = i % 7 == 0;
                int shards = 3 + rng.Next(5);
                for (int k = 0; k < shards; k++)
                {
                    float height = k == 0 && great ? Range(6f, 12f) : Range(0.8f, 3.6f), radius = height * Range(0.09f, 0.15f);
                    var tilt = Quaternion.Euler(k == 0 ? Range(-8f, 8f) : Range(-42f, 42f), Range(0f, 360f), k == 0 ? Range(-8f, 8f) : Range(-42f, 42f));
                    Vector3 foot = at + new Vector3(Range(-0.8f, 0.8f), -0.2f, Range(-0.8f, 0.8f));
                    Vector3 neck = foot + tilt * Vector3.up * height * 0.72f;
                    crystals.Frustum(gem, foot, radius, radius * 0.8f, height * 0.72f, 6, tilt);
                    crystals.Frustum(gem, neck, radius * 0.8f, 0.02f, height * 0.28f, 6, tilt);
                    if (height > 5f) Solid(foot + tilt * Vector3.up * height * 0.45f, new Vector3(radius * 1.3f, height * 0.45f, radius * 1.3f));
                }
            }

            Put("DeepCrystals", crystals);

            // ---- Çukur (Dip): kenarında sivri kayalar, içinde ışıklar.
            for (float z = 130f; z <= 204f; z += 5f)
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 at = Ground(TrenchX(z) + side * Range(14f, 16f), z + Range(-1.5f, 1.5f)) - Vector3.up * 0.8f;
                    Boulder(Chunk("DeepRocks", at), at, new Vector3(1.1f, 1.4f, 1.1f) * Range(0.8f, 2.2f), R() < 0.6f);
                }

            // ---- Süs: mercan yelpazeleri, her yerde ışıyan filizler, dipte deniz kalemleri.
            for (int i = 0; i < 190; i++)
            {
                Vector3 foot = i < 140 ? Open(-210f, -80f, 108f) : Open(-44f, 62f, 108f);
                Fan(Chunk("DeepCorals", foot), foot, Range(0.7f, 1.9f), coralColors[rng.Next(4)]);
            }

            var counts = new[] { 70, 170, 170 };
            for (int band = 0; band < 3; band++)
                for (int i = 0; i < counts[band]; i++)
                {
                    var (from, to) = bands[band];
                    Vector3 at = Open(from, to, 108f);
                    MeshKit sprouts = Chunk("DeepPlants", at);
                    Material tip = glows[rng.Next(3)];
                    if (band == 2 && i % 3 == 0)
                    {
                        // Deniz kalemi: tüy gibi iki yana dallanan tek sap.
                        float height = Range(1.6f, 3.2f);
                        sprouts.Beam(coralViolet, at + Vector3.down * 0.2f, at + Vector3.up * height, 0.1f);
                        for (int k = 2; k < 9; k++)
                        {
                            Vector3 node = at + Vector3.up * (height * k / 9f);
                            float reach = 0.55f * (1f - (k - 2) / 9f);
                            foreach (float x in new[] { -1f, 1f }) sprouts.Beam(tip, node, node + new Vector3(x * reach, reach * 0.55f, 0f), 0.045f);
                        }

                        continue;
                    }

                    int stalks = 3 + rng.Next(3);
                    for (int k = 0; k < stalks; k++)
                    {
                        Vector3 foot = at + new Vector3(Range(-0.45f, 0.45f), -0.1f, Range(-0.45f, 0.45f));
                        Vector3 crown = foot + new Vector3(Range(-0.25f, 0.25f), Range(0.4f, 1.3f), Range(-0.25f, 0.25f));
                        sprouts.Beam(stoneDark, foot, crown, 0.05f);
                        sprouts.Ball(tip, crown, Vector3.one * Range(0.06f, 0.12f));
                    }
                }

            // Çukurun içindeki ışıklar.
            for (int i = 0; i < 90; i++)
            {
                float z = Range(134f, 200f);
                Vector3 at = Ground(TrenchX(z) + Range(-11f, 11f), z);
                Vector3 crown = at + new Vector3(Range(-0.3f, 0.3f), Range(0.3f, 1.4f), Range(-0.3f, 0.3f));
                MeshKit sprouts = Chunk("DeepPlants", at);
                sprouts.Beam(stoneDark, at, crown, 0.05f);
                sprouts.Ball(glows[rng.Next(3)], crown, Vector3.one * Range(0.08f, 0.18f));
            }

            foreach (var pair in chunks) Put(pair.Key, pair.Value);
        }
    }
}
