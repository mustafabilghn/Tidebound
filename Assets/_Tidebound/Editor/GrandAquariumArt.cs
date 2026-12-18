using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Büyük akvaryumun taslağı (oyuna henüz bağlı değildir): ortada fıskiyeli meydan, iki yanda kanat salonları,
    /// arkada merdivenle çıkılan teras ve dev okyanus tankı, ön köşelerde açık havuzlar. Ölçüler yapının
    /// merkezine göredir (+Z arka), y mutlaktır.
    /// </summary>
    internal sealed partial class AquariumArt
    {
        internal struct Guest
        {
            public SpeciesId id;
            public Vector3 at;
            public float yaw, pitch, scale;
            /// <summary>Çizildiği grup: hangi tankla birlikte geldiği.</summary>
            public string group;
            /// <summary>Havuzda tur atanlar: dönüş hızı (derece/sn), elips yarıçapları ve merkezi.</summary>
            public float orbitSpeed;
            public Vector2 orbitRadii;
            public Vector3 orbitCentre;
        }

        /// <summary>Gövdeye omuzdan bağlı çırpan parça (kaplumbağa yüzgeci). Parça kendi omuz noktasının çevresinde çizilir.</summary>
        internal struct Limb
        {
            public string owner, group;
            public Vector3 pivot;
            public float side, flap, sweep, rate;
        }

        /// <summary>Türü olmayan süs sürüsü: tek parça olarak çizilir, tanklarının içinde gidip gelir ya da havuzda tur atar.</summary>
        internal struct Roamer
        {
            public string group, parent;
            public Vector3 at;
            public float axis, speed, hop;
            public Vector3 range;
            public float orbitSpeed;
            public Vector2 orbitRadii;
            public Vector3 orbitCentre;
        }

        /// <summary>Kaplamalı dörtgen (renk geçişi, su ışığı, cam parlaması): köşeler sol alttan saat yönünün tersine.</summary>
        internal struct Panel
        {
            public string kind;
            public Vector3 a, b, c, d;
            public Vector2 tile;
            public string group;
        }

        internal readonly List<Guest> Guests = new List<Guest>();
        internal readonly List<Panel> Panels = new List<Panel>();
        internal readonly List<(string text, Vector3 at)> Labels = new List<(string, Vector3)>();
        internal readonly List<(Vector3 at, float yaw)> People = new List<(Vector3, float)>();
        /// <summary>Gezilen katta yer kaplayan tanklar (aralarındaki yolu ölçmek için).</summary>
        internal readonly List<(string name, Rect area, float level, int room)> Footprints = new List<(string, Rect, float, int)>();
        /// <summary>Camlı tankların tabandan cam üstüne yüksekliği (gece ışığı bunu aşmaz).</summary>
        internal readonly Dictionary<string, float> TankHeights = new Dictionary<string, float>();
        /// <summary>Ortadaki çeşmenin su kolları (yapının merkezine göre).</summary>
        internal readonly List<FountainWater.Jet> Jets = new List<FountainWater.Jet>();
        internal readonly List<FountainWater.Jet> StatueJets = new List<FountainWater.Jet>();
        /// <summary>Meydandaki büyük havuzun merkezi (x = 0) ve yarıçapı.</summary>
        internal const float PlazaPoolZ = -0.5f, PlazaPoolRadius = 6.3f;

        /// <summary>Derin deniz modellerinin akvaryumdaki boyu (metre).</summary>
        internal static readonly Dictionary<SpeciesId, float> GuestLengths = new Dictionary<SpeciesId, float>
        {
            { SpeciesId.SpermWhale, 5.6f }, { SpeciesId.Hammerhead, 3f }, { SpeciesId.Sunfish, 2f }, { SpeciesId.Oarfish, 4.6f },
            { SpeciesId.Coelacanth, 1.8f }, { SpeciesId.Anglerfish, 1.6f }, { SpeciesId.Viperfish, 1.8f }, { SpeciesId.Nautilus, 1.1f },
            { SpeciesId.GulperEel, 2.2f }, { SpeciesId.VampireSquid, 1.3f }, { SpeciesId.Barreleye, 1.3f }, { SpeciesId.FrilledShark, 2.8f },
            { SpeciesId.GoblinShark, 2.7f }, { SpeciesId.GiantIsopod, 1.4f }, { SpeciesId.TripodFish, 1.6f }, { SpeciesId.DumboOctopus, 1.2f },
            { SpeciesId.Blobfish, 1.3f }, { SpeciesId.Chimaera, 2.1f }, { SpeciesId.SpiderCrab, 2.4f }
        };

        /// <summary>Canlı tür modeliyle yapılan heykel (kaidedeki yunus).</summary>
        internal readonly List<Guest> Statues = new List<Guest>();
        /// <summary>Elle çizilen canlılar (kaplumbağalar): kendi grubundaki mesh, verilen yere konur.</summary>
        internal readonly List<Guest> Customs = new List<Guest>();
        internal readonly List<Limb> Limbs = new List<Limb>();
        internal readonly List<Roamer> Roamers = new List<Roamer>();

        // Yürüme: yuvarlak engeller, duvar parçaları ve döşeme yükseklikleri. "Shore" olanlar salon kurulmadan da vardır.
        internal readonly List<(Vector2 at, float radius)> ShoreCircles = new List<(Vector2, float)>();
        internal readonly List<(Vector2 at, float radius, int room)> Circles = new List<(Vector2, float, int)>();
        internal readonly List<(Vector2 a, Vector2 b, float half, int room)> Walls = new List<(Vector2, Vector2, float, int)>();
        internal readonly List<(Vector2 from, Vector2 to, float half, float low, float high, float hump, int room)> Slopes =
            new List<(Vector2, Vector2, float, float, float, float, int)>();
        /// <summary>İnşaat ipi: o bölüm kurulana kadar kapalı tutan duvar parçaları.</summary>
        internal readonly List<(Vector2 a, Vector2 b, int room)> Closed = new List<(Vector2, Vector2, int)>();

        // ---------------------------------------------------------------- Bölümler
        // Yapı sırayla açılır: meydan, sol kanat, ön havuzlar, sağ kanat, arka bölüm. Her parça kurulduğu bölümü taşır.

        /// <summary>Çizilen parçanın bölümü (0 meydan, 1 sol kanat, 2 sol havuz, 3 sağ havuz, 4 sağ kanat, 5 arka bölüm).</summary>
        private int room;

        private void RoomShell() => Use("shell" + room, 2400);
        private void RoomProps() => Use("props" + room, 900);

        private void Fish(SpeciesId id, float x, float y, float z, float yaw = 90f, float scale = 1f, float pitch = 0f) =>
            Guests.Add(new Guest { id = id, at = P3(x, y, z), yaw = yaw, pitch = pitch, scale = scale, group = Current });

        private static Vector2 Plan(Vector3 v) => new Vector2(v.x, v.z);
        private void Wall(float x0, float z0, float x1, float z1, float half = 0.1f) => Walls.Add((new Vector2(x0, z0), new Vector2(x1, z1), half, room));

        private void Round(float x, float z, float radius)
        {
            if (Current == "island") ShoreCircles.Add((new Vector2(x, z), radius));
            else Circles.Add((new Vector2(x, z), radius, room));
        }

        private void Floor(float x0, float x1, float z0, float z1, float top) =>
            Slopes.Add((new Vector2(x0, (z0 + z1) * 0.5f), new Vector2(x1, (z0 + z1) * 0.5f), (z1 - z0) * 0.5f, top, top, 0f, room));

        /// <summary>Verilen noktadaki döşeme yüksekliği (döşeme yoksa ada zemini). Oyundaki WalkArea ile aynı kural.</summary>
        internal float HeightAt(float x, float z)
        {
            float best = F;
            var p = new Vector2(x, z);
            foreach (var (from, to, half, low, high, hump, _) in Slopes)
            {
                Vector2 along = to - from;
                float length = along.magnitude;
                if (length < 0.001f) continue;
                along /= length;
                float t = Vector2.Dot(p - from, along) / length;
                if (t < 0f || t > 1f || Mathf.Abs(Vector2.Dot(p - from, new Vector2(-along.y, along.x))) > half) continue;
                best = Mathf.Max(best, Mathf.Lerp(low, high, t) + Mathf.Sin(t * Mathf.PI) * hump);
            }

            return best;
        }

        private void Person(float x, float y, float z, float yaw) => People.Add((P3(x, y, z), yaw));

        // ---------------------------------------------------------------- Kaplamalar

        private void Overlay(string kind, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float tu = 1f, float tv = 1f) =>
            Panels.Add(new Panel { kind = kind, a = a, b = b, c = c, d = d, tile = new Vector2(tu, tv), group = Current });

        /// <summary>Öne bakan dik kaplama.</summary>
        private void Upright(string kind, float x0, float x1, float y0, float y1, float z, float tu = 1f) =>
            Overlay(kind, P3(x0, y0, z), P3(x1, y0, z), P3(x1, y1, z), P3(x0, y1, z), tu);

        /// <summary>Yatay kaplama; döşeme boyu <paramref name="cell"/> metredir.</summary>
        private void Flat(string kind, float x0, float x1, float y, float z0, float z1, float cell = 3f) =>
            Overlay(kind, P3(x0, y, z0), P3(x1, y, z0), P3(x1, y, z1), P3(x0, y, z1), (x1 - x0) / cell, (z1 - z0) / cell);

        // ---------------------------------------------------------------- Parçalar

        private void Deck(float x0, float x1, float z0, float z1, float top, bool alongX, int seed)
        {
            Box("WoodDark", P3((x0 + x1) * 0.5f, top - 0.16f, (z0 + z1) * 0.5f), P3(x1 - x0, 0.1f, z1 - z0));
            Boards(x0, x1, z0, z1, top, alongX, seed);
            Floor(x0, x1, z0, z1, top);
        }

        private void Rail(Vector3 from, Vector3 to, float height = 0.85f)
        {
            float length = Vector3.Distance(from, to);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 0.8f));
            for (int i = 0; i <= posts; i++)
            {
                Vector3 foot = Vector3.Lerp(from, to, i / (float)posts);
                Beam("WoodDark", foot, foot + Vector3.up * height, i % 4 == 0 ? 0.19f : 0.1f);
            }

            Beam("Teak", from + Vector3.up * (height + 0.03f), to + Vector3.up * (height + 0.03f), 0.18f);
            Beam("WoodDark", from + Vector3.up * height * 0.45f, to + Vector3.up * height * 0.45f, 0.08f);
            Walls.Add((Plan(from), Plan(to), 0.1f, room));
        }

        private void Palm(float x, float y, float z, float height, bool pot)
        {
            Round(x, z, pot ? 0.65f : 0.4f);
            if (pot)
            {
                Cone("Stone", P3(x, y, z), 0.45f, 0.65f, 0.7f, 10, "BenchWoodDark");
                y += 0.66f;
            }

            Vector3 last = P3(x, y, z);
            float lean = x < 0f ? -1f : 1f;
            for (int i = 1; i <= 6; i++)
            {
                Vector3 next = P3(x + lean * 0.028f * i * i * height / 3f, y + height * i / 6f, z);
                Beam(i % 2 == 0 ? "Teak" : "BenchWood", last, next, (pot ? 0.24f : 0.44f) - i * 0.022f);
                last = next;
            }

            float reach = height * 0.58f;
            for (int k = 0; k < 9; k++)
            {
                float a = k / 9f * Mathf.PI * 2f + 0.3f, lift = k % 3 == 0 ? 0.55f : 0.2f, len = reach * (k % 3 == 0 ? 0.8f : 1.05f);
                var dir = P3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = P3(-dir.z, 0f, dir.x) * len * 0.24f;
                Vector3 mid = last + dir * len * 0.58f + Vector3.up * len * (lift + 0.1f), tip = last + dir * len * 1.18f - Vector3.up * len * (0.32f - lift);
                string leaf = k % 3 == 0 ? "LeafLight" : k % 2 == 0 ? "KelpLight" : "Green";
                Sheet(leaf, last, mid + side, tip);
                Sheet(leaf, last, tip, mid - side);
            }

            for (int i = 0; i < 3; i++) Ball("Orange", last + P3(Mathf.Cos(i * 2.1f) * 0.16f, -0.14f, Mathf.Sin(i * 2.1f) * 0.16f), 0.13f, i);
        }

        /// <summary>Saksıda geniş yapraklı bitki.</summary>
        private void Plant(float x, float y, float z, float size = 1f)
        {
            Round(x, z, 0.36f * size);
            Cone("Teak", P3(x, y, z), 0.24f * size, 0.36f * size, 0.45f * size, 8, "BenchWoodDark");
            Vector3 root = P3(x, y + 0.45f * size, z);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, up = k % 2 == 0 ? 1f : 0.55f;
                var dir = P3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var side = P3(-dir.z, 0f, dir.x) * 0.17f * size;
                Vector3 mid = root + dir * 0.3f * size + Vector3.up * 0.55f * up * size, tip = root + dir * 0.7f * size + Vector3.up * 0.62f * up * size;
                string leaf = k % 3 == 0 ? "LeafLight" : "Green";
                Sheet(leaf, root, mid + side, tip);
                Sheet(leaf, root, tip, mid - side);
            }
        }

        private void Tuft(float x, float y, float z, int seed)
        {
            for (int i = 0; i < 5; i++)
                Beam(i % 2 == 0 ? "Green" : "LeafLight", P3(x, y, z), P3(x + Mathf.Cos(i * 1.4f + seed) * 0.28f, y + 0.42f + (i % 3) * 0.12f, z + Mathf.Sin(i * 1.4f + seed) * 0.28f), 0.07f);
        }

        private void Lifebuoy(Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI / 5f, b = (k + 1) * Mathf.PI / 5f;
                Beam(k % 2 == 0 ? "Red" : "White", at + turn * P3(Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.4f, 0f), at + turn * P3(Mathf.Cos(b) * 0.4f, Mathf.Sin(b) * 0.4f, 0f), 0.16f);
            }
        }

        // ---------------------------------------------------------------- Tanklar

        private void Decor(float cx, float floor, float cz, float w, float d, float tall, bool night, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int count = Mathf.Max(4, Mathf.RoundToInt(w / 0.85f));
            for (int i = 0; i < count; i++)
            {
                Vector3 at = P3(cx - w * 0.5f + 0.4f + (w - 0.8f) * i / (count - 1f), floor, cz + R(-0.05f, 0.36f) * d);
                if (!night)
                {
                    if (i % 3 == 0) Kelp(i % 2 == 0 ? "Kelp" : "KelpLight", at, tall * R(0.55f, 0.9f), seed + i);
                    else Reef(at, R(0.34f, Mathf.Min(0.75f, tall * 0.3f)), seed + i, tall > 1f ? 1f : 0.65f);
                    if (i % 4 == 1) Rock(at + P3(0.25f, 0f, 0.25f), P3(0.45f, R(0.3f, 0.7f), 0.4f), seed + i);
                }
                else
                {
                    Rock(at + P3(0f, 0f, 0.15f), P3(R(0.35f, 0.62f), R(0.3f, Mathf.Min(1.1f, tall * 0.42f)), 0.4f), seed + i, true);
                    if (i % 2 == 0)
                        for (int k = 0; k < 3; k++)
                            Cone(i % 4 == 0 ? "GlowCyan" : "GlowViolet", at + P3(0.22f + k * 0.14f, 0f, -0.3f + k * 0.08f), 0.06f, 0.015f, R(0.22f, 0.6f), 5);
                    else Ball(i % 4 == 1 ? "GlowViolet" : "GlowCyan", at + P3(0f, R(0.5f, tall * 0.8f), -0.2f), 0.045f, i);
                }
            }

            if (tall > 1f) Bubbles(P3(cx - w * 0.36f, floor, cz + d * 0.2f), tall * 0.9f, seed + 3);
            if (tall > 1.8f) Bubbles(P3(cx + w * 0.4f, floor, cz + d * 0.2f), tall * 0.9f, seed + 9);
            if (!night)
                for (int i = 0; i < 4; i++)
                    Starfish(i % 2 == 0 ? "Orange" : "Pink", P3(cx + R(-0.4f, 0.4f) * w, floor + 0.05f, cz + R(-0.4f, -0.1f) * d), 0.65f, R(0f, 90f));
        }

        // Referanstaki büfe: çizgili tente, üstünde yazılı tahta, arkada raflar, önde afişli tezgâh ve dışa dayalı levha.
        // outer: levhanın ve dışın olduğu yan (-1 sol tezgâh, +1 sağ tezgâh); yaw ile çapraz durur, önü meydana bakar.
        private void Stall(float x, float z, string stripe, float yaw, float outer)
        {
            const float k = 1.35f;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 Q(float px, float py, float pz) => new Vector3(x, FL, z) + turn * new Vector3(px, py, pz) * k;
            void Part(string m, float px, float py, float pz, float w, float h, float d, float tilt = 0f) =>
                BoxR(m, Q(px, py, pz), new Vector3(w, h, d) * k, turn * Quaternion.Euler(tilt, 0f, 0f));

            Walls.Add((Plan(Q(-1.1f, 0f, 0f)), Plan(Q(1.1f, 0f, 0f)), 0.85f, room));
            string[] goods = { "Yellow", "Pink", "Orange", "Teal", "Coral", "White" };

            // Tezgâh ve önündeki üç afiş.
            Part("Teak", 0f, 0.6f, 0f, 2.8f, 1.2f, 1.1f);
            Part("WoodDark", 0f, 0.09f, 0f, 2.9f, 0.18f, 1.2f);
            Part("BenchWood", 0f, 1.26f, -0.03f, 3.05f, 0.14f, 1.32f);
            for (int i = -1; i <= 1; i++)
            {
                Part("Cream", i * 0.86f, 0.66f, -0.57f, 0.72f, 0.7f, 0.05f);
                Part("Blue", i * 0.86f, 0.8f, -0.61f, 0.58f, 0.28f, 0.02f);
                Part("White", i * 0.86f - 0.1f, 0.82f, -0.63f, 0.22f, 0.14f, 0.02f);
                Part("Slate", i * 0.86f, 0.5f, -0.61f, 0.54f, 0.06f, 0.02f);
                Part(stripe, i * 0.86f, 0.38f, -0.61f, 0.4f, 0.06f, 0.02f);
            }

            // Arka pano, raflar ve raflardaki kutular.
            Part("Teak", 0f, 2.12f, 0.56f, 2.8f, 1.66f, 0.1f);
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float y = 1.78f + shelf * 0.56f;
                Part("BenchWood", 0f, y, 0.38f, 2.66f, 0.08f, 0.34f);
                for (int i = 0; i < 7; i++)
                {
                    float tall = 0.22f + (i * 3 + shelf) % 3 * 0.07f;
                    Part(goods[(i + shelf * 3) % 6], -1.08f + i * 0.36f, y + 0.04f + tall * 0.5f, 0.38f, 0.24f, tall, 0.22f);
                }
            }

            // Köşe dikmeleri, yan tahtalar ve tezgâhtaki dondurma kapları.
            foreach (float px in new[] { -1.38f, 1.38f })
            {
                foreach (float pz in new[] { -0.55f, 0.55f }) Beam("WoodDark", Q(px, 1.3f, pz), Q(px, 2.95f, pz), 0.13f * k);
                Part("Teak", px, 2.0f, 0.28f, 0.1f, 1.36f, 0.5f);
            }

            for (int i = 0; i < 6; i++)
            {
                float px = -1.05f + i * 0.42f;
                Part("Stone", px, 1.39f, -0.28f, 0.34f, 0.12f, 0.46f);
                Ball(goods[i], Q(px, 1.52f, -0.38f), 0.13f * k, i);
                Ball(goods[(i + 2) % 6], Q(px, 1.52f, -0.17f), 0.13f * k, i + 9);
            }

            // Öne eğik çizgili tente ve dalgalı eteği.
            for (int i = 0; i < 7; i++)
            {
                float px = -1.41f + i * 0.47f;
                string c = i % 2 == 0 ? stripe : "White";
                Part(c, px, 2.98f, -0.34f, 0.47f, 0.1f, 1.62f, -21f);
                Part(c, px, 2.6f, -1.11f, 0.47f, 0.2f, 0.06f);
                Ball(c, Q(px, 2.5f, -1.11f), 0.15f * k, i);
            }

            // Tentenin üstündeki tahta ve yazısı.
            foreach (float px in new[] { -0.9f, 0.9f }) Beam("WoodDark", Q(px, 2.95f, 0.1f), Q(px, 3.45f, 0.1f), 0.12f * k);
            Part("WoodDark", 0f, 3.68f, 0.1f, 2.62f, 0.72f, 0.14f);
            Part("Cream", 0f, 3.68f, 0.02f, 2.42f, 0.54f, 0.04f);
            Part("WoodDark", 0f, 4.09f, 0.1f, 1.6f, 0.16f, 0.14f);
            Lettering("ICE CREAM", stripe, turn, k, (px, py) => Q(px, 3.68f + py, -0.01f));

            // Dış yana dayalı levha.
            float side = outer * 1.78f;
            Part("WoodDark", side, 0.66f, -0.72f, 0.74f, 1.34f, 0.12f, 10f);
            Part("Cream", side, 0.7f, -0.8f, 0.6f, 1.12f, 0.03f, 10f);
            Part("Blue", side, 1.02f, -0.77f, 0.48f, 0.3f, 0.02f, 10f);
            Part("Teal", side, 0.62f, -0.84f, 0.48f, 0.3f, 0.02f, 10f);
            for (int i = 0; i < 2; i++) Part("Slate", side, 0.34f - i * 0.12f, -0.89f + i * -0.02f, 0.44f, 0.05f, 0.02f, 10f);
        }

        // 3x5 noktalı harflerle tabela yazısı (yalnız ICE CREAM için gereken harfler).
        private void Lettering(string text, string material, Quaternion turn, float k, Func<float, float, Vector3> at)
        {
            var glyphs = new Dictionary<char, string>
            {
                { 'I', "111010010010111" }, { 'C', "111100100100111" }, { 'E', "111100111100111" },
                { 'R', "110101110101101" }, { 'A', "010101111101101" }, { 'M', "101111111101101" }
            };
            const float cell = 0.062f, gap = 0.06f, space = 0.16f;
            float width = -gap;
            foreach (char c in text) width += c == ' ' ? space : cell * 3f + gap;
            float x = -width * 0.5f;
            foreach (char c in text)
            {
                if (c == ' ')
                {
                    x += space;
                    continue;
                }

                for (int i = 0; i < 15; i++)
                    if (glyphs[c][i] == '1')
                        BoxR(material, at(x + (i % 3 + 0.5f) * cell, (2 - i / 3) * (cell + 0.004f)), new Vector3(cell, cell + 0.006f, 0.02f) * k, turn);
                x += cell * 3f + gap;
            }
        }

        // Duvar lambası: duvarda plaka, öne uzanan kol, kapak ve ışıklı küre.
        private void WallLamp(Vector3 onWall, Vector3 face)
        {
            var turn = Quaternion.LookRotation(face, Vector3.up);
            BoxR("WoodDark", onWall + face * 0.06f, new Vector3(0.46f, 0.8f, 0.12f), turn);
            Beam("WoodDark", onWall + Vector3.down * 0.22f, onWall + face * 0.55f + Vector3.down * 0.22f, 0.12f);
            Beam("WoodDark", onWall + face * 0.55f + Vector3.down * 0.22f, onWall + face * 0.55f + Vector3.up * 0.02f, 0.12f);
            BoxR("WoodDark", onWall + face * 0.55f + Vector3.up * 0.04f, new Vector3(0.44f, 0.1f, 0.44f), turn);
            Ball("Light", onWall + face * 0.55f + Vector3.up * 0.38f, 0.34f, 1);
            BoxR("WoodDark", onWall + face * 0.55f + Vector3.up * 0.72f, new Vector3(0.36f, 0.1f, 0.36f), turn);
        }

        private void Board(float x, float y, float z, float w)
        {
            foreach (float sx in new[] { -0.5f, 0.5f }) Beam("WoodDark", P3(x + sx * w, y, z), P3(x + sx * w, y + 1.5f, z), 0.13f);
            Box("WoodDark", P3(x, y + 1.25f, z), P3(w + 0.22f, 0.98f, 0.12f));
            Box("Cream", P3(x, y + 1.25f, z - 0.08f), P3(w, 0.78f, 0.05f));
            Box("Teal", P3(x - w * 0.24f, y + 1.25f, z - 0.12f), P3(w * 0.34f, 0.52f, 0.02f));
            for (int i = 0; i < 4; i++) Box("Slate", P3(x + w * 0.2f - 0.05f * (i % 2), y + 1.48f - i * 0.16f, z - 0.12f), P3(w * (0.4f - 0.05f * (i % 3)), 0.055f, 0.02f));
        }

        // ---------------------------------------------------------------- Merdiven ve köprü

        /// <summary>İki nokta arasında merdiven (plan üzerinde eğik de olabilir), iki yanında korkuluk.</summary>
        private void Flight(Vector3 a, Vector3 b, float width, int steps, bool solid)
        {
            Vector3 plan = P3(b.x - a.x, 0f, b.z - a.z);
            float run = plan.magnitude / steps, rise = (b.y - a.y) / steps;
            Vector3 dir = plan.normalized;
            var turn = Quaternion.LookRotation(dir, Vector3.up);
            for (int k = 0; k < steps; k++)
            {
                Vector3 at = a + dir * run * (k + 0.5f);
                float top = a.y + rise * (k + 1);
                if (solid) BoxR("Teak", P3(at.x, (FL + top) * 0.5f, at.z), P3(width - 0.02f, top - FL, run + 0.02f), turn);
                else BoxR("Teak", P3(at.x, top - 0.17f, at.z), P3(width, 0.32f, run + 0.05f), turn);
                BoxR("PlankA", P3(at.x, top + 0.02f, at.z) - dir * run * 0.08f, P3(width + 0.06f, 0.08f, run * 0.86f), turn);
            }

            Slopes.Add((Plan(a), Plan(b), width * 0.5f, a.y + 0.04f, b.y + 0.04f, 0f, room));
            Vector3 side = turn * P3(width * 0.5f - 0.1f, 0f, 0f);
            foreach (Vector3 offset in new[] { side, -side })
            {
                Rail(a + offset, b + offset, 1.05f);
                if (!solid) Beam("WoodDark", a + offset + Vector3.down * 0.25f, b + offset + Vector3.down * 0.25f, 0.36f);
            }
        }

        /// <summary>Meydandan havuz kumsalına alçak duvarın üstünden geçen kambur ahşap köprü.</summary>
        private void Bridge(float xPlaza, float xSand, float z, float width)
        {
            const int parts = 12;
            Vector3 At(float t) => P3(Mathf.Lerp(xPlaza, xSand, t), Mathf.Lerp(FL + 0.02f, F + 0.08f, t) + Mathf.Sin(t * Mathf.PI) * 0.62f, z);
            for (int i = 0; i < parts; i++)
            {
                Vector3 p = At(i / (float)parts), q = At((i + 1f) / parts);
                var turn = Quaternion.LookRotation(q - p, Vector3.up);
                BoxR("WoodDark", (p + q) * 0.5f + Vector3.down * 0.14f, P3(width - 0.1f, 0.18f, Vector3.Distance(p, q) + 0.04f), turn);
                BoxR(i % 2 == 0 ? "PlankA" : "PlankB", (p + q) * 0.5f, P3(width, 0.12f, Vector3.Distance(p, q) - 0.04f), turn);
            }

            Slopes.Add((new Vector2(xPlaza, z), new Vector2(xSand, z), width * 0.5f, FL + 0.08f, F + 0.14f, 0.62f, room));
            foreach (float edge in new[] { -0.5f, 0.5f })
            {
                Vector3 side = P3(0f, 0f, edge * (width - 0.24f));
                Wall(xPlaza, z + side.z, xSand, z + side.z);
                for (int i = 0; i <= parts; i += 2)
                {
                    Vector3 foot = At(i / (float)parts) + side;
                    Beam("WoodDark", foot + Vector3.down * 0.2f, foot + Vector3.up * 0.95f, 0.22f);
                }

                for (int i = 0; i < parts; i++)
                {
                    Vector3 p = At(i / (float)parts) + side, q = At((i + 1f) / parts) + side;
                    Beam("Teak", p + Vector3.up * 0.92f, q + Vector3.up * 0.92f, 0.18f);
                    Beam("WoodDark", p + Vector3.up * 0.48f, q + Vector3.up * 0.48f, 0.1f);
                }
            }
        }

        /// <summary>Kare kare yönü değişen parke.</summary>
        private void Parquet(float x0, float x1, float z0, float z1, float top, int seed)
        {
            const float cell = 4.4f;
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / cell)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / cell));
            float w = (x1 - x0) / nx, d = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                Deck(x0 + i * w, x0 + (i + 1) * w, z0 + j * d, z0 + (j + 1) * d, top, (i + j) % 2 == 0, seed + i * 13 + j);
        }

        // ---------------------------------------------------------------- Yapı
        // Yerleşim referans görselden ölçülür: her parça görseldeki pikselinden (u, v) ve plazadan yüksekliğinden (h)
        // dünyaya taşınır. Aynı kamerayla basılan görüntü bu yüzden referansla üst üste oturur.

        internal const float RefHeight = 28f, RefBack = 37.3f, RefFocal = 811f, RefTilt = 31.5f, RefU = 671f, RefV = 378f;
        private const float PlazaX = 14.4f, WallX = 29.5f, FrontZ = -17.6f, WingFrontZ = -3.6f, TerraceZ = 15.2f, BackZ = 31.8f;
        private const float WingH = 1.7f, LandingH = 1.9f, UpperH = 7.5f, WallTopH = 14.4f;

        /// <summary>Ekranda (u, v)'de duran etiketler (1344 x 756 referans pikseli).</summary>
        internal readonly List<(string text, float u, float v, float plane, int spot)> Tags = new List<(string, float, float, float, int)>();
        /// <summary>Adanın kıyı çizgisi (yapının merkezine göre).</summary>
        internal readonly List<Vector3> Coast = new List<Vector3>();
        internal readonly List<Vector3[]> Lawns = new List<Vector3[]>();

        private static float Sin => Mathf.Sin(RefTilt * Mathf.Deg2Rad);
        private static float Cos => Mathf.Cos(RefTilt * Mathf.Deg2Rad);
        private static float Reach(float v, float h) => (RefHeight - h) / (Sin - (RefV - v) / RefFocal * Cos);

        private static Vector3 Px(float u, float v, float h = 0f)
        {
            float a = (u - RefU) / RefFocal, b = (RefV - v) / RefFocal, t = Reach(v, h);
            return new Vector3(a * t, FL + h, t * (Cos + b * Sin) - RefBack);
        }

        /// <summary>Görseldeki piksel boyunun o noktadaki metre karşılığı.</summary>
        private static float Size(float px, float v, float h = 0f) => px * Reach(v, h) / RefFocal;

        private void Stand(float u, float v, float h, float yaw) => People.Add((Px(u, v, h), yaw));

        public void Grand(bool crowd = true)
        {
            GrandShore();
            GrandWalls();
            GrandPlaza();
            GrandStairs();
            GrandTerrace();
            GrandOcean();
            GrandWings();
            GrandPools();
            if (crowd) GrandPeople();
            GrandTags();
            GrandRopes();
        }

        /// <summary>Alanı bir iç noktadan yelpaze gibi döşer.</summary>
        private void Area(string paint, Vector3 middle, Vector3[] edge)
        {
            for (int i = 0; i < edge.Length; i++) Sheet(paint, middle, edge[(i + 1) % edge.Length], edge[i]);
        }

        private void Palms(float u, float v, float height) { Vector3 p = Px(u, v); Palm(p.x, p.y - 0.06f, p.z, height, false); }

        private void Boulder(float u, float v, float wide, float tall, int seed, string paint = "Stone", float h = 0f)
        {
            Vector3 p = Px(u, v, h);
            Round(p.x, p.z, wide * 0.42f);
            BallS(paint, p + Vector3.up * tall * 0.42f, new Vector3(wide * 0.5f, tall * 0.5f, wide * 0.42f), seed, 0.2f);
        }

        /// <summary>Adanın kıyı çizgisi (yapının merkezine göre): görseldeki pikselleriyle.</summary>
        internal static Vector3[] CoastLine()
        {
            var points = new[]
            {
                (-190f, 860f), (-200f, 520f), (-90f, 340f), (0f, 300f), (110f, 262f), (233f, 230f), (330f, 196f), (671f, 186f), (1012f, 196f),
                (1117f, 230f), (1232f, 270f), (1344f, 325f), (1440f, 370f), (1545f, 520f), (1530f, 860f)
            };
            var line = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) line[i] = Px(points[i].Item1, points[i].Item2);
            return line;
        }

        /// <summary>Referans kamerasından (u, v) pikseline giden ışının z = plane düzlemini kestiği yer (tabelalar için).</summary>
        internal static Vector3 OnRay(float u, float v, float plane)
        {
            float a = (u - RefU) / RefFocal, b = (RefV - v) / RefFocal, t = (plane + RefBack) / (Cos + b * Sin);
            return new Vector3(a * t, FL + RefHeight + t * (b * Cos - Sin), plane);
        }

        private void GrandShore()
        {
            Use("island", 600);
            Coast.AddRange(CoastLine());

            Lawns.Add(new[] { Px(-190f, 420f), Px(-40f, 402f), Px(70f, 440f), Px(120f, 500f), Px(40f, 580f), Px(-190f, 640f) });
            Lawns.Add(new[] { Px(1540f, 420f), Px(1385f, 402f), Px(1272f, 440f), Px(1230f, 500f), Px(1310f, 590f), Px(1540f, 650f) });
            Lawns.Add(new[] { Px(-190f, 736f), Px(250f, 732f), Px(575f, 734f), Px(575f, 860f), Px(-190f, 860f) });
            Lawns.Add(new[] { Px(755f, 734f), Px(1100f, 732f), Px(1540f, 736f), Px(1540f, 860f), Px(755f, 860f) });

            Boulder(95f, 298f, 3.6f, 1.5f, 11, "RockLight");
            Boulder(42f, 340f, 5.2f, 1.9f, 13, "RockLight");
            Boulder(1252f, 312f, 4.6f, 1.8f, 17, "RockLight");
            Boulder(1302f, 326f, 2.4f, 1.0f, 19, "RockLight");
            Starfish("Coral", Px(1283f, 346f) + Vector3.up * 0.06f, 2.4f, 20f);

            Palms(66f, 514f, 4.4f);
            Palms(122f, 508f, 3.0f);
            Palms(1292f, 514f, 4.4f);
            Palms(1254f, 462f, 3.4f);
            Palms(1215f, 786f, 4.0f);
            Palms(1045f, 702f, 1.7f);

            // Kapının dışındaki çalılar, otlar.
            foreach (float u in new[] { 30f, 120f, 292f, 366f, 436f, 505f, 848f, 915f, 1000f, 1280f })
            {
                if (u > 280f && u < 1120f) continue; // kapı önünde iskeleler ve satın alma noktaları var
                Vector3 p = Px(u, 770f + (int)u % 3 * 6f);
                Ball((int)u % 2 == 0 ? "Green" : "KelpLight", p + Vector3.up * 0.7f, 1.15f, (int)u, 0.12f);
            }

            foreach (var (u, v) in new[] { (178f, 724f), (110f, 716f), (1240f, 724f), (26f, 440f), (1334f, 470f), (20f, 590f) })
            {
                Vector3 p = Px(u, v);
                Tuft(p.x, p.y, p.z, (int)u);
            }
        }

        /// <summary>Krem duvar: açık başlık, altta koyu etek.</summary>
        private void Parapet(Vector3 from, Vector3 to, float height)
        {
            Vector3 along = to - from;
            var turn = Quaternion.LookRotation(along.normalized, Vector3.up);
            Vector3 middle = (from + to) * 0.5f;
            BoxR("Face", middle + Vector3.up * height * 0.5f, new Vector3(0.62f, height, along.magnitude), turn);
            BoxR("StoneDark", middle + Vector3.up * 0.11f, new Vector3(0.72f, 0.22f, along.magnitude + 0.05f), turn);
            BoxR("Cap", middle + Vector3.up * (height + 0.1f), new Vector3(0.82f, 0.2f, along.magnitude + 0.14f), turn);
            Walls.Add((Plan(from), Plan(to), 0.36f, room));
        }

        private void GrandWalls()
        {
            room = 0;
            RoomShell();
            foreach (float sx in new[] { -1f, 1f })
            {
                // Ön duvar, havuz avlularının dış ve iç duvarları (köprüde açılır).
                Parapet(new Vector3(sx * 3.6f, F, FrontZ), new Vector3(sx * (WallX + 0.4f), F, FrontZ), 1.55f);
                Parapet(new Vector3(sx * WallX, F, FrontZ), new Vector3(sx * WallX, F, WingFrontZ), 1.4f);
                Parapet(new Vector3(sx * PlazaX, F, FrontZ), new Vector3(sx * PlazaX, F, -11.8f), 1.35f);
                Parapet(new Vector3(sx * PlazaX, F, -7.6f), new Vector3(sx * PlazaX, F, WingFrontZ), 1.35f);
            }

            // Kapı: iki kalın direk, kiriş, fenerler ve yanlarda ince dikmeler.
            foreach (float u in new[] { 591f, 743f })
            {
                Vector3 p = Px(u, 716f);
                Box("WoodDark", p + Vector3.up * 2.45f, new Vector3(0.72f, 4.9f, 0.72f));
                Round(p.x, p.z, 0.45f);
                Ball("Light", p + Vector3.up * 5.2f, 0.42f, 1);
            }

            Vector3 left = Px(591f, 716f), right = Px(743f, 716f);
            Beam("WoodDark", left + Vector3.up * 4.6f, right + Vector3.up * 4.6f, 0.42f);
            foreach (float u in new[] { 574f, 758f })
            {
                Vector3 p = Px(u, 697f);
                Round(p.x, p.z, 0.2f);
                Beam("WoodDark", p, p + Vector3.up * 4.2f, 0.34f);
            }

            Vector3 step = Px(671f, 716f);
            Deck(-3.0f, 3.0f, step.z - 0.6f, step.z + 1.0f, F + 0.09f, true, 61);
            Area("Path", Px(671f, 780f) + Vector3.up * 0.03f, new[]
            {
                Px(598f, 733f) + Vector3.up * 0.03f, Px(736f, 733f) + Vector3.up * 0.03f, Px(748f, 860f) + Vector3.up * 0.03f, Px(590f, 860f) + Vector3.up * 0.03f
            });

            Vector3 chalk = Px(575f, 752f);
            Box("WoodDark", chalk + Vector3.up * 0.8f, new Vector3(1.15f, 1.6f, 0.16f));
            Box("Slate", chalk + new Vector3(0f, 0.9f, -0.1f), new Vector3(0.9f, 1.15f, 0.04f));
            for (int i = 0; i < 4; i++) Box("White", chalk + new Vector3(0f, 1.3f - i * 0.25f, -0.13f), new Vector3(0.6f - i % 2 * 0.15f, 0.06f, 0.02f));
            Vector3 menu = Px(826f, 750f);
            foreach (float sx in new[] { -1f, 1f }) Beam("WoodDark", menu + new Vector3(sx * 1.05f, 0f, 0f), menu + new Vector3(sx * 1.05f, 1.45f, 0f), 0.2f);
            Box("Slate", menu + Vector3.up * 0.95f, new Vector3(2.0f, 0.95f, 0.14f));
            Box("WoodDark", menu + Vector3.up * 1.5f, new Vector3(2.2f, 0.16f, 0.18f));
            for (int i = 0; i < 3; i++) Box("White", menu + new Vector3(0f, 1.22f - i * 0.26f, -0.09f), new Vector3(1.4f - i % 2 * 0.3f, 0.07f, 0.02f));

            foreach (var (u, v) in new[] { (532f, 737f), (808f, 741f) })
                Plant(Px(u, v).x, F, Px(u, v).z, 0.8f);
        }

        private void BenchAt(float u, float v, float yaw)
        {
            Vector3 at = Px(u, v);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 end = turn * new Vector3(1.35f, 0f, 0f);
            Walls.Add((Plan(at - end), Plan(at + end), 0.5f, room));
            for (int i = 0; i < 3; i++) BoxR("BenchWood", at + turn * new Vector3(0f, 0.72f, -0.36f + i * 0.36f), new Vector3(3.5f, 0.14f, 0.32f), turn);
            foreach (float x in new[] { -1.45f, 1.45f }) BoxR("WoodDark", at + turn * new Vector3(x, 0.33f, 0f), new Vector3(0.24f, 0.66f, 0.96f), turn);
        }

        private void Planted(float u, float v)
        {
            Vector3 p = Px(u, v);
            Round(p.x, p.z, 0.68f);
            Box("Teak", p + Vector3.up * 0.34f, new Vector3(1.15f, 0.68f, 1.15f));
            Box("WoodDark", p + Vector3.up * 0.7f, new Vector3(1.28f, 0.14f, 1.28f));
            Ball("Green", p + Vector3.up * 1.25f, 0.62f, (int)u, 0.12f);
            Ball("KelpLight", p + new Vector3(0.28f, 1.1f, -0.2f), 0.34f, (int)v, 0.14f);
        }

        private void GrandPlaza()
        {
            room = 0;
            RoomShell();
            Parquet(-PlazaX, PlazaX, FrontZ, 19f, FL, 400);
            RoomProps();

            // Fıskiyeli büyük havuz.
            const float cz = PlazaPoolZ, r = PlazaPoolRadius;
            Round(0f, cz, r + 0.6f);
            const int sides = 14;
            Vector3 Corner(int i, float radius, float y)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Sin(a) * radius, y, cz + Mathf.Cos(a) * radius);
            }

            for (int i = 0; i < sides; i++)
            {
                Vector3 centre = new Vector3(0f, FL - 3f, cz);
                Tri("FountainBed", centre, new Vector3(0f, FL + 0.14f, cz), Corner(i, r, FL + 0.14f), Corner(i + 1, r, FL + 0.14f));
                Tri("FountainWater", centre, new Vector3(0f, FL + 0.66f, cz), Corner(i, r, FL + 0.66f), Corner(i + 1, r, FL + 0.66f));
                Vector3 p = Corner(i, r + 0.26f, FL), q = Corner(i + 1, r + 0.26f, FL);
                var turn = Quaternion.LookRotation(q - p, Vector3.up);
                float side = Vector3.Distance(p, q);
                BoxR("Rimstone", (p + q) * 0.5f + Vector3.up * 0.42f, new Vector3(0.55f, 0.84f, side + 0.2f), turn);
                BoxR("StoneLight", (p + q) * 0.5f + Vector3.up * 0.9f, new Vector3(0.82f, 0.16f, side + 0.34f), turn);
            }

            Flat("caustic", -4.3f, 4.3f, FL + 0.67f, cz - 4.3f, cz + 4.3f, 3f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 0.4f + (i % 2) * 0.2f, k = 3.7f + (i % 3) * 0.8f;
                var at = new Vector3(Mathf.Sin(a) * k, FL + 0.18f, cz + Mathf.Cos(a) * k);
                if (i % 5 == 0) Reef(at, 0.7f, 80 + i, 0.6f);
                else if (i % 5 == 2) CoralBranch("Orange", at, 0.7f, 80 + i);
                else Starfish(i % 4 == 1 ? "Pink" : "Orange", at, 1.4f, i * 37f);
            }

            Cone("Rimstone", new Vector3(0f, FL + 0.14f, cz), 2.6f, 2.4f, 0.8f, 10, "Stone");
            Cone("StoneLight", new Vector3(0f, FL + 0.94f, cz), 2.2f, 2.6f, 0.4f, 10, "Stone");
            Cone("PoolWater", new Vector3(0f, FL + 1.34f, cz), 2.4f, 2.4f, 0.06f, 10, "PoolWater");
            Cone("StoneLight", new Vector3(0f, FL + 1.34f, cz), 0.55f, 0.38f, 1.3f, 10);
            Cone("StoneLight", new Vector3(0f, FL + 2.64f, cz), 0.5f, 1.45f, 0.42f, 10, "Stone");
            Cone("PoolWater", new Vector3(0f, FL + 3.06f, cz), 1.3f, 1.3f, 0.05f, 10, "PoolWater");
            Cone("StoneLight", new Vector3(0f, FL + 3.06f, cz), 0.17f, 0.1f, 0.6f, 8);

            // Akan su (yalnız yeri; çizimi ve hareketi FountainWater'da).
            void Pour(int count, float turnBy, float r0, float y0, float r1, float y1, float lift, int drops, float size)
            {
                for (int k = 0; k < count; k++)
                {
                    float angle = (k + turnBy) * Mathf.PI * 2f / count;
                    var away = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    var middle = new Vector3(0f, 0f, cz);
                    Jets.Add(new FountainWater.Jet
                    {
                        from = middle + away * r0 + Vector3.up * (FL + y0), to = middle + away * r1 + Vector3.up * (FL + y1),
                        lift = lift, drops = drops, size = size
                    });
                }
            }

            // Tepedeki fışkırma: ortada yüksek sütun, çevresinde üst çanağa dökülen taç.
            Pour(4, 0f, 0.03f, 3.64f, 0.3f, 3.12f, 1.95f, 13, 0.075f);
            Pour(8, 0.5f, 0.08f, 3.62f, 1.05f, 3.12f, 1.15f, 11, 0.065f);
            // Üst çanaktan ortadakine, ortadakinden havuza taşan su (yatay çıkıp düşer: lift = yükseklik / 4).
            Pour(10, 0.5f, 1.43f, 3.1f, 1.98f, 1.4f, 0.425f, 9, 0.07f);
            Pour(14, 0.25f, 2.58f, 1.4f, 3.25f, 0.68f, 0.18f, 8, 0.075f);

            foreach (var (u, v, yaw) in new[] { (622f, 480f, 40f), (742f, 447f, 250f) })
            {
                Vector3 p = Px(u, v, 0.55f);
                Fish(SpeciesId.Ray, p.x, p.y, p.z, yaw, 0.75f);
            }

            // Havuzu saran dört bank ve beyaz saksılı dört palmiye.
            BenchAt(594f, 397f, -38f);
            BenchAt(748f, 397f, 38f);
            BenchAt(573f, 523f, -142f);
            BenchAt(769f, 523f, 142f);
            // Arkadaki ikisi kısa: dondurmacı tezgâhlarının önünü kapatmasın.
            foreach (var (u, v, tall) in new[] { (548f, 430f, 2.2f), (793f, 430f, 2.2f), (540f, 494f, 3.3f), (800f, 494f, 3.3f) })
            {
                Vector3 p = Px(u, v);
                Palm(p.x, p.y, p.z, tall, true);
            }

            foreach (float u in new[] { 645f, 703f })
            {
                Boulder(u, 556f, 1.5f, 0.9f, (int)u, "Lilac");
                CoralBranch("Pink", Px(u, 552f) + Vector3.up * 0.5f, 0.7f, (int)u);
            }

            BenchAt(415f, 520f, -90f);
            BenchAt(928f, 516f, 90f);
            Planted(462f, 388f);
            Planted(431f, 458f);
            Planted(880f, 388f);
            Planted(911f, 458f);
            Planted(347f, 684f);
            Planted(968f, 622f);
            Planted(566f, 340f);
            Planted(782f, 336f);

            // Yunus heykeli ve saksısı.
            Vector3 statue = Px(455f, 660f);
            float wide = Size(46f, 660f);
            Round(statue.x, statue.z, wide + 0.15f);
            Cone("Rimstone", statue, wide, wide * 0.86f, 0.55f, 12, "Stone");
            Cone("StoneLight", statue + Vector3.up * 0.55f, wide * 0.78f, wide * 0.72f, 0.16f, 12, "PoolWater");
            Beam("StoneLight", statue + Vector3.up * 0.6f, statue + Vector3.up * 1.6f, 0.34f);
            // Heykelin ayağından çanağa dökülen su.
            for (int k = 0; k < 10; k++)
            {
                float angle = (k + 0.5f) * Mathf.PI / 5f;
                var away = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                StatueJets.Add(new FountainWater.Jet
                {
                    from = statue + away * 0.18f + Vector3.up * 1.45f, to = statue + away * (wide * 0.62f) + Vector3.up * 0.73f,
                    lift = 0.65f, drops = 9, size = 0.06f
                });
            }

            Statues.Add(new Guest { id = SpeciesId.Dolphin, at = statue + Vector3.up * 2.3f, yaw = 112f, pitch = -38f, scale = 1.3f, group = "props" });
            Vector3 pot = Px(362f, 652f);
            Round(pot.x, pot.z, 0.75f);
            Cone("StoneLight", pot, 0.55f, 0.75f, 0.9f, 10, "BenchWoodDark");
            Plant(pot.x, pot.y + 0.5f, pot.z, 1.5f);

            // Dalış dükkânının tezgâhı, harita panosu.
            Vector3 desk = Px(930f, 668f);
            InfoDeskAt = desk;
            DiveStall(desk);

            Vector3 map = Px(990f, 672f);
            Wall(map.x, map.z - 1f, map.x, map.z + 1f, 0.15f);
            foreach (float z in new[] { -1.0f, 1.0f }) Beam("WoodDark", map + new Vector3(0f, 0f, z), map + new Vector3(0f, 2.2f, z), 0.18f);
            Box("WoodDark", map + Vector3.up * 1.45f, new Vector3(0.16f, 1.5f, 2.15f));
            Box("Cream", map + new Vector3(-0.1f, 1.45f, 0f), new Vector3(0.05f, 1.25f, 1.85f));
            for (int i = 0; i < 6; i++) Box(i % 2 == 0 ? "Teal" : "Blue", map + new Vector3(-0.14f, 1.85f - (i / 2) * 0.4f, -0.45f + (i % 2) * 0.9f), new Vector3(0.02f, 0.28f, 0.6f));

            // Tezgâhlar, dondurma külahı, sarı büfe, tahtalar.
            Vector3 red = Px(512f, 368f), blue = Px(838f, 372f);
            Stall(red.x, red.z, "Coral", -33f, -1f);
            Stall(blue.x, blue.z, "Blue", 33f, 1f);
            Lifebuoy(blue + Quaternion.Euler(0f, 33f, 0f) * new Vector3(-2.3f, 0.9f, -0.75f), 33f);
            Vector3 cone = Px(725f, 348f);
            Round(cone.x, cone.z, 0.55f);
            Cone("Orange", cone + Vector3.up * 0.5f, 0.12f, 0.62f, 1.4f, 8);
            Cone("Stone", cone, 0.55f, 0.45f, 0.5f, 8);
            Ball("Pink", cone + Vector3.up * 2.2f, 0.66f, 3, 0.08f);
            Ball("Cream", cone + Vector3.up * 2.85f, 0.5f, 5, 0.08f);
            Ball("Red", cone + Vector3.up * 3.35f, 0.18f, 1);
            Vector3 cart = Px(755f, 346f);
            Round(cart.x, cart.z, 0.8f);
            Box("Yellow", cart + Vector3.up * 0.9f, new Vector3(1.4f, 1.8f, 0.9f));
            Box("Slate", cart + new Vector3(0f, 1.15f, -0.47f), new Vector3(1.0f, 0.75f, 0.04f));
            Box("Orange", cart + Vector3.up * 1.95f, new Vector3(1.6f, 0.3f, 1.05f));
            Vector3 chalk2 = Px(605f, 348f);
            Wall(chalk2.x - 1.25f, chalk2.z, chalk2.x + 1.25f, chalk2.z, 0.12f);
            foreach (float sx in new[] { -1f, 1f }) Beam("WoodDark", chalk2 + new Vector3(sx * 1.25f, 0f, 0f), chalk2 + new Vector3(sx * 1.25f, 2.3f, 0f), 0.18f);
            Box("Slate", chalk2 + Vector3.up * 1.5f, new Vector3(2.45f, 1.5f, 0.14f));
            Box("WoodDark", chalk2 + Vector3.up * 2.34f, new Vector3(2.7f, 0.18f, 0.2f));

            // Sipariş panosu girişin dışında, sağdaki çimende: içeride arkasını kapatmasın. Direkleri biraz gömülü, alçak dursun.
            // Dalış iskelesinin tam önünde, onunla aynı hizada.
            OrderStand(new Vector3(14f, FL - OrderSink * OrderScale, -19.9f));
            for (int i = 0; i < 4; i++) Box("White", chalk2 + new Vector3(0f, 2.0f - i * 0.32f, -0.09f), new Vector3(1.9f - i % 2 * 0.4f, 0.08f, 0.02f));
            Vector3 black = Px(776f, 348f);
            Round(black.x, black.z, 0.45f);
            Box("Slate", black + Vector3.up * 0.8f, new Vector3(0.9f, 1.3f, 0.14f));
            for (int i = 0; i < 3; i++) Box("White", black + new Vector3(0f, 1.15f - i * 0.3f, -0.09f), new Vector3(0.6f, 0.07f, 0.02f));
        }

        /// <summary>Sipariş panosunun dibinin ortası (salonun yerel ekseninde); yazıları sahne kurucu üstüne yazar.</summary>
        internal Vector3 OrderBoardAt;
        /// <summary>Girişin sağındaki dalış dükkânı tezgâhının dibinin ortası.</summary>
        internal Vector3 InfoDeskAt;
        /// <summary>Panonun büyüklük çarpanı; yazılar da bununla büyür.</summary>
        internal const float OrderScale = 1.1f;
        /// <summary>Direklerin toprağa gömülen kısmı (ölçeklenmemiş).</summary>
        internal const float OrderSink = 0.45f;
        /// <summary>Panodaki üç kâğıdın yatıklığı (derece).</summary>
        internal static readonly float[] OrderNoteTilt = { 2.4f, -1.2f, -2.8f };

        // Dalış dükkânı: lacivert yüzlü tezgâh ve arkasında kameraya dönük ekipman rafı (kıyafet, palet, zıpkın, maske, tüp).
        private void DiveStall(Vector3 at)
        {
            Vector3 P(float x, float y, float z) => at + new Vector3(x, y, z);
            void Slab(string paint, float x, float y, float z, float width, float height, float depth) =>
                Box(paint, P(x, y, z), new Vector3(width, height, depth));

            Wall(at.x, at.z - 0.9f, at.x, at.z + 0.9f, 1.15f);
            Wall(at.x - 1.55f, at.z + 1.68f, at.x + 1.55f, at.z + 1.68f, 0.12f);

            // Tezgâh: girişe ve müşteriye bakan yüzleri lacivert, ortasından turkuaz şerit.
            Slab("Teak", 0f, 0.55f, 0f, 2.3f, 1.1f, 2.9f);
            Slab("Navy", 0f, 0.6f, -1.47f, 2.12f, 0.82f, 0.04f);
            Slab("Teal", 0f, 0.6f, -1.5f, 2.12f, 0.14f, 0.02f);
            Slab("Navy", -1.17f, 0.6f, 0f, 0.04f, 0.82f, 2.7f);
            Slab("Teal", -1.2f, 0.6f, 0f, 0.02f, 0.14f, 2.7f);
            Slab("Cork", 0f, 1.17f, 0f, 2.55f, 0.15f, 3.1f);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f, b = (k + 1) * Mathf.PI / 6f;
                Beam(k / 2 % 2 == 0 ? "Red" : "White", P(Mathf.Cos(a) * 0.32f, 0.62f + Mathf.Sin(a) * 0.32f, -1.55f),
                    P(Mathf.Cos(b) * 0.32f, 0.62f + Mathf.Sin(b) * 0.32f, -1.55f), 0.115f);
            }

            // Raf: tahta duvar, iki direk, üstte tabela (yazısını sahne kurucusu koyar).
            Slab("WoodDark", 0f, 1.68f, 1.68f, 3.1f, 3.36f, 0.14f);
            for (int i = 0; i < 9; i++) Slab(i % 2 == 0 ? "BenchWood" : "Teak", -1.35f + i * 0.3375f, 2.15f, 1.59f, 0.32f, 2.2f, 0.04f);
            foreach (float side in new[] { -1.55f, 1.55f }) Beam("WoodDark", P(side, 0f, 1.68f), P(side, 3.45f, 1.68f), 0.18f);
            Slab("WoodDark", 0f, 3.72f, 1.62f, 3.35f, 0.74f, 0.2f);
            Slab("Cream", 0f, 3.72f, 1.5f, 3.1f, 0.56f, 0.04f);

            // Dalış kıyafeti askıda.
            Slab("Silhouette", -0.95f, 2.3f, 1.52f, 0.5f, 0.72f, 0.1f);
            Slab("Yellow", -0.95f, 2.4f, 1.46f, 0.08f, 0.5f, 0.02f);
            foreach (float s in new[] { -1f, 1f })
            {
                BoxR("Silhouette", P(-0.95f + s * 0.34f, 2.4f, 1.52f), new Vector3(0.17f, 0.6f, 0.09f), Quaternion.Euler(0f, 0f, s * 14f));
                Slab("Silhouette", -0.95f + s * 0.14f, 1.7f, 1.52f, 0.2f, 0.56f, 0.09f);
            }

            Beam("Metal", P(-1.2f, 2.84f, 1.52f), P(-0.7f, 2.84f, 1.52f), 0.05f);

            // Bir çift palet.
            foreach (float s in new[] { -1f, 1f })
            {
                Quaternion lean = Quaternion.Euler(0f, 0f, -s * 12f);
                Vector3 foot = P(s * 0.11f + 0.01f, 2.45f, 1.52f);
                void Part(string paint, float x, float y, float width, float height) =>
                    BoxR(paint, foot + lean * new Vector3(x, y, 0f), new Vector3(width, height, 0.07f), lean);
                Part("Silhouette", 0f, 0.28f, 0.2f, 0.26f);
                Part("Orange", 0f, 0.02f, 0.24f, 0.3f);
                Part("Orange", 0f, -0.27f, 0.34f, 0.3f);
                Part("Silhouette", -0.09f, -0.2f, 0.035f, 0.44f);
                Part("Silhouette", 0.09f, -0.2f, 0.035f, 0.44f);
            }

            // İki zıpkın.
            for (int k = 0; k < 2; k++)
            {
                float y = 2.75f - k * 0.34f;
                Beam("Metal", P(0.42f, y, 1.52f), P(1.3f, y, 1.52f), 0.05f);
                Slab("Red", 0.52f, y - 0.03f, 1.52f, 0.28f, 0.11f, 0.09f);
                Slab("WoodDark", 0.5f, y - 0.15f, 1.52f, 0.08f, 0.18f, 0.08f);
                Beam("Metal", P(1.3f, y, 1.52f), P(1.16f, y + 0.11f, 1.52f), 0.04f);
                Beam("Metal", P(1.3f, y, 1.52f), P(1.16f, y - 0.11f, 1.52f), 0.04f);
            }

            // Maske rafı.
            Slab("Cork", 0.85f, 1.78f, 1.45f, 1.05f, 0.07f, 0.3f);
            foreach (float x in new[] { 0.6f, 1.08f })
            {
                Slab("Red", x, 1.95f, 1.45f, 0.42f, 0.27f, 0.09f);
                foreach (float s in new[] { -0.095f, 0.095f }) Slab("Rim", x + s, 1.95f, 1.4f, 0.16f, 0.16f, 0.02f);
                Beam("Yellow", P(x + 0.23f, 1.87f, 1.45f), P(x + 0.28f, 2.31f, 1.45f), 0.05f);
            }

            // Tezgâhın üstünde iki tüp, kâğıt ve pirinç bir ağırlık.
            foreach (var (x, paint) in new[] { (-0.75f, "Yellow"), (-0.28f, "Blue") })
            {
                Cone(paint, P(x, 1.25f, 0.9f), 0.19f, 0.19f, 0.78f, 10);
                Cone(paint, P(x, 2.03f, 0.9f), 0.19f, 0.08f, 0.11f, 10);
                Cone("Metal", P(x, 2.11f, 0.9f), 0.06f, 0.06f, 0.14f, 8);
                Slab("Silhouette", x, 2.27f, 0.9f, 0.18f, 0.07f, 0.07f);
                Cone("Silhouette", P(x, 1.59f, 0.9f), 0.2f, 0.2f, 0.07f, 10);
            }

            Slab("Cream", 0.3f, 1.27f, -0.6f, 0.7f, 0.04f, 0.5f);
            Slab("Brass", -0.5f, 1.3f, -0.75f, 0.3f, 0.1f, 0.3f);
        }

        // Ahşap ilan panosu: iki direk, çizgili küçük çatı, mantar yüzey, raptiyeli üç kâğıt ve ödül etiketi, altta raf, yanlarda fenerler.
        private void OrderStand(Vector3 at)
        {
            OrderBoardAt = at;
            const float k = OrderScale;
            Vector3 P(float x, float y, float z) => at + new Vector3(x, y, z) * k;
            Wall(at.x - 2.1f, at.z - 0.3f, at.x + 2.1f, at.z - 0.3f, 0.4f);

            foreach (float sx in new[] { -1.95f, 1.95f })
            {
                Beam("WoodDark", P(sx, 0f, 0f), P(sx, 4.45f, 0f), 0.24f * k);
                Box("WoodDark", P(sx, OrderSink + 0.09f, 0f), new Vector3(0.42f, 0.18f, 0.55f) * k);
                Ball("Brass", P(sx, OrderSink + 0.34f, -0.13f), 0.07f * k, 3);
            }

            // Arka tahta, mantar yüzey ve çerçeve.
            Box("Teak", P(0f, 2.22f, 0f), new Vector3(3.9f, 2.48f, 0.16f) * k);
            Box("Cork", P(0f, 2.22f, -0.085f), new Vector3(3.66f, 2.24f, 0.04f) * k);
            foreach (float y in new[] { 1.05f, 3.39f }) Box("BenchWood", P(0f, y, -0.11f), new Vector3(3.9f, 0.14f, 0.1f) * k);
            foreach (float x in new[] { -1.86f, 1.86f }) Box("BenchWood", P(x, 2.22f, -0.11f), new Vector3(0.14f, 2.3f, 0.1f) * k);
            foreach (float x in new[] { -1.86f, 1.86f })
                foreach (float y in new[] { 1.05f, 3.39f })
                    Ball("Brass", P(x, y, -0.19f), 0.065f * k, 1);

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.2f;
                var tilt = Quaternion.Euler(0f, 0f, OrderNoteTilt[i]);
                BoxR("Slate", P(x + 0.04f, 2.42f, -0.11f), new Vector3(1.08f, 1.34f, 0.012f) * k, tilt);
                BoxR("Paper", P(x, 2.46f, -0.125f), new Vector3(1.08f, 1.34f, 0.02f) * k, tilt);
                Ball(i == 1 ? "Teal" : "Red", P(x, 3.08f, -0.19f), 0.085f * k, i);
            }

            // Üç kâğıdın altındaki ortak ödül etiketi.
            Box("Slate", P(0.04f, 1.48f, -0.11f), new Vector3(2.3f, 0.38f, 0.012f) * k);
            Box("Paper", P(0f, 1.52f, -0.125f), new Vector3(2.3f, 0.38f, 0.02f) * k);

            // Başlık tahtası ve çizgili beşik çatı.
            Box("WoodDark", P(0f, 3.73f, -0.04f), new Vector3(2.9f, 0.52f, 0.14f) * k);
            Box("BenchWoodDark", P(0f, 3.73f, -0.1f), new Vector3(2.72f, 0.4f, 0.04f) * k);
            for (int n = 0; n < 9; n++)
            {
                float x = -2.2f + n * 0.55f;
                string paint = n % 2 == 0 ? "Coral" : "Cream";
                BoxR(paint, P(x, 4.5f, -0.25f), new Vector3(0.55f, 0.1f, 0.62f) * k, Quaternion.Euler(-24f, 0f, 0f));
                BoxR(paint, P(x, 4.5f, 0.25f), new Vector3(0.55f, 0.1f, 0.62f) * k, Quaternion.Euler(24f, 0f, 0f));
                Ball(paint, P(x, 4.36f, -0.53f), 0.11f * k, n);
            }

            Box("WoodDark", P(0f, 4.65f, 0f), new Vector3(5.02f, 0.1f, 0.14f) * k);

            // Raf: rulo harita, küçük sandık, mürekkep hokkası ve direğe asılı can simidi.
            Box("BenchWood", P(0f, 0.9f, -0.3f), new Vector3(3.9f, 0.1f, 0.5f) * k);
            foreach (float x in new[] { -1.5f, 1.5f }) Beam("WoodDark", P(x, 0.55f, -0.08f), P(x, 0.86f, -0.45f), 0.09f * k);
            Beam("Cream", P(-1.55f, 1.04f, -0.26f), P(-0.85f, 1.04f, -0.4f), 0.17f * k);
            Box("Teak", P(1.3f, 1.12f, -0.3f), new Vector3(0.5f, 0.34f, 0.36f) * k);
            Box("Brass", P(1.3f, 1.12f, -0.49f), new Vector3(0.12f, 0.12f, 0.02f) * k);
            Cone("Navy", P(0.55f, 0.95f, -0.32f), 0.11f * k, 0.08f * k, 0.18f * k, 8, "Slate");
            Beam("White", P(0.55f, 1.1f, -0.32f), P(0.72f, 1.3f, -0.3f), 0.05f * k);
            Lifebuoy(P(-1.95f, 1.05f, -0.24f), 0f);

            foreach (float sx in new[] { -1.95f, 1.95f })
            {
                Beam("WoodDark", P(sx, 3.62f, -0.1f), P(sx, 3.62f, -0.36f), 0.08f * k);
                Box("WoodDark", P(sx, 3.51f, -0.36f), new Vector3(0.3f, 0.08f, 0.3f) * k);
                Box("Light", P(sx, 3.32f, -0.36f), new Vector3(0.2f, 0.3f, 0.2f) * k);
                Box("WoodDark", P(sx, 3.14f, -0.36f), new Vector3(0.26f, 0.06f, 0.26f) * k);
            }
        }

        private void GrandStairs()
        {
            room = 5;
            RoomShell();
            float zFoot = Px(671f, 346f).z, zHead = Px(671f, 301f, LandingH).z;
            Flight(new Vector3(0f, FL, zFoot), new Vector3(0f, FL + LandingH, zHead), 4.8f, 7, true);
            Box("Teak", new Vector3(0f, FL + LandingH * 0.5f, (zHead + 19.1f) * 0.5f), new Vector3(11f, LandingH, 19.1f - zHead));
            Deck(-5.5f, 5.5f, zHead, 19.1f, FL + LandingH + 0.02f, true, 65);
            foreach (float sx in new[] { -1f, 1f })
            {
                Rail(new Vector3(sx * 2.5f, FL + LandingH, zHead + 0.1f), new Vector3(sx * 5.4f, FL + LandingH, zHead + 0.1f), 1.05f);
                Flight(new Vector3(sx * 5.2f, FL + LandingH, 17.7f), new Vector3(sx * 14.45f, FL + UpperH, 16.4f), 2.5f, 20, false);
                Wall(sx * 5.5f, zHead, sx * 5.5f, 16.45f);
                foreach (float t in new[] { 0.45f, 0.75f })
                {
                    float x = sx * Mathf.Lerp(5.2f, 14.3f, t), z = Mathf.Lerp(17.7f, 16.4f, t);
                    Beam("WoodDark", new Vector3(x, FL, z), new Vector3(x, FL + Mathf.Lerp(LandingH, UpperH, t) - 0.35f, z), 0.32f);
                }
            }
        }

        /// <summary>Ahşap çerçeveli tank: koyu kaide, soluk su, üstte açık kapak.</summary>
        private void FrameTank(float x0, float x1, float z0, float z1, float y, float h, bool lid, int seed)
        {
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0, d = z1 - z0, low = y + 0.5f, top = y + h;
            Footprints.Add((seed.ToString(), new Rect(x0, z0, w, d), y, room));
            TankHeights[seed.ToString()] = h;
            string mine = Current;
            RoomShell();
            Box("WoodDark", new Vector3(cx, y + 0.25f, cz), new Vector3(w + 0.3f, 0.5f, d + 0.3f));
            Use(mine, 500);
            Box("TankBed", new Vector3(cx, low + 0.11f, cz), new Vector3(w - 0.08f, 0.22f, d - 0.08f));
            Flat("caustic", x0 + 0.05f, x1 - 0.05f, low + 0.232f, z0 + 0.05f, z1 - 0.05f, 2.2f);
            Upright(lid ? "pale" : "tank", x0 + 0.05f, x1 - 0.05f, low + 0.2f, top - 0.06f, z1 - 0.06f);
            Box(lid ? "PaleWater" : "TankWater", new Vector3(cx, low + (top - low) * 0.47f, cz), new Vector3(w - 0.1f, (top - low) * 0.94f - 0.2f, d - 0.16f));
            Decor(cx, low + 0.2f, cz, w, d, h, false, seed);
            foreach (float x in new[] { x0, x1 })
            foreach (float z in new[] { z0, z1 }) Beam("WoodDark", new Vector3(x, low, z), new Vector3(x, top, z), 0.19f);
            foreach (float z in new[] { z0, z1 }) Beam("WoodDark", new Vector3(x0 - 0.09f, top, z), new Vector3(x1 + 0.09f, top, z), 0.22f);
            foreach (float x in new[] { x0, x1 }) Beam("WoodDark", new Vector3(x, top, z0), new Vector3(x, top, z1), 0.22f);
            if (lid) Box("Lid", new Vector3(cx, top + 0.06f, cz), new Vector3(w - 0.3f, 0.05f, d - 0.3f));
            Upright("shine", x0 + 0.1f, x1 - 0.1f, low + 0.05f, top - 0.14f, z0 - 0.02f, w / 3.4f);
            Quad("Glass", new Vector3(x0, low, z0), new Vector3(x1, low, z0), new Vector3(x1, top, z0), new Vector3(x0, top, z0));
        }

        private void GrandTerrace()
        {
            room = 5;
            RoomShell();
            Box("CreamLight", new Vector3(0f, FL + WallTopH * 0.5f, 34.55f), new Vector3(41.2f, WallTopH, 0.5f));
            Box("WoodDark", new Vector3(0f, FL + WallTopH + 0.16f, 34.55f), new Vector3(41.6f, 0.36f, 0.7f));
            foreach (float sx in new[] { -1f, 1f })
            {
                bool night = sx > 0f;
                float inner = sx * PlazaX, outer = sx * WallX, mid = (inner + outer) * 0.5f, wide = WallX - PlazaX;
                Box(night ? "Night" : "CreamLight", new Vector3(mid, FL + UpperH * 0.5f - 0.15f, (TerraceZ + BackZ) * 0.5f), new Vector3(wide, UpperH - 0.3f, BackZ - TerraceZ));
                Deck(Mathf.Min(inner, outer), Mathf.Max(inner, outer), TerraceZ, BackZ, FL + UpperH, false, night ? 69 : 67);

                // Öne taşan köprü ağzı (merdivenin vardığı yer).
                Deck(Mathf.Min(inner, sx * 24f), Mathf.Max(inner, sx * 24f), 13.9f, TerraceZ, FL + UpperH, false, night ? 603 : 601);
                Box("WoodDark", new Vector3(sx * (PlazaX + 24f) * 0.5f, FL + UpperH - 0.28f, 13.92f), new Vector3(24f - PlazaX, 0.45f, 0.14f));
                Box("WoodDark", new Vector3(sx * (24f + WallX) * 0.5f, FL + UpperH - 0.28f, TerraceZ + 0.02f), new Vector3(WallX - 24f, 0.45f, 0.14f));
                Rail(new Vector3(sx * 16f, FL + UpperH, 14.0f), new Vector3(sx * 24f, FL + UpperH, 14.0f), 1.15f);
                Rail(new Vector3(sx * 24f, FL + UpperH, 14.0f), new Vector3(sx * 24f, FL + UpperH, TerraceZ + 0.1f), 1.15f);
                Rail(new Vector3(sx * 24f, FL + UpperH, TerraceZ + 0.1f), new Vector3(sx * (WallX - 0.3f), FL + UpperH, TerraceZ + 0.1f), 1.15f);

                // Arka ve yan duvar.
                float wall = WallTopH - UpperH;
                Box("CreamLight", new Vector3(sx * (20.6f + WallX) * 0.5f, FL + UpperH + wall * 0.5f, BackZ + 0.2f), new Vector3(WallX - 20.6f, wall, 0.5f));
                Box("CreamLight", new Vector3(sx * 20.6f, FL + UpperH + wall * 0.5f, (BackZ + 34.55f) * 0.5f), new Vector3(0.5f, wall, 34.55f - BackZ));
                Box("WoodDark", new Vector3(sx * (20.6f + WallX) * 0.5f, FL + WallTopH + 0.16f, BackZ + 0.2f), new Vector3(WallX - 20.4f, 0.36f, 0.7f));
                Box("CreamLight", new Vector3(sx * WallX, FL + UpperH + wall * 0.5f, (TerraceZ + BackZ) * 0.5f), new Vector3(0.5f, wall, BackZ - TerraceZ));
                Box("WoodDark", new Vector3(sx * WallX, FL + WallTopH + 0.16f, (TerraceZ + BackZ) * 0.5f), new Vector3(0.72f, 0.36f, BackZ - TerraceZ + 0.3f));

                Wall(sx * PlazaX, 17.65f, sx * PlazaX, 21.7f);
                Wall(sx * PlazaX, 13.9f, sx * PlazaX, 15.15f);
                Wall(sx * PlazaX, 13.9f, sx * 24f, 13.9f);
                Wall(sx * 24f, 13.9f, sx * 24f, 15.2f);
                Wall(sx * 24f, 15.2f, sx * WallX, 15.2f);
                Wall(sx * PlazaX, 21.7f, sx * 20.6f, 21.7f);
                Wall(sx * 20.6f, 21.7f, sx * 20.6f, 34.6f, 0.3f);
                Wall(sx * 20.6f, BackZ + 0.2f, sx * WallX, BackZ + 0.2f, 0.3f);
                Wall(sx * WallX, TerraceZ, sx * WallX, BackZ + 0.2f, 0.45f);
                RoomProps();
                float near = sx * 29.0f, far = sx * 25.0f;
                FrameTank(Mathf.Min(near, far), Mathf.Max(near, far), 19.2f, 22.2f, FL + UpperH, 3.9f, true, night ? 331 : 311);
                FrameTank(Mathf.Min(sx * 27.6f, sx * 21.6f), Mathf.Max(sx * 27.6f, sx * 21.6f), 26.6f, 29.8f, FL + UpperH, 4.6f, true, night ? 337 : 317);
                SchoolBegin(new Vector3(sx * 27f - 1.4f + 2.5f * 0.55f, FL + UpperH + 2.5f, 20.15f), 90f);
                for (int i = 0; i < 6; i++)
                    SchoolFish(i % 2 == 0 ? "Teal" : "FishBody", "FishFin", new Vector3(sx * 27f - 1.4f + i * 0.55f, FL + UpperH + 2.0f + (i % 3) * 0.5f, 19.9f + (i % 2) * 0.5f), 0.72f, 90f);
                SchoolEnd(0.22f, 0.15f, 0.12f, 0.12f);
                SchoolBegin(new Vector3(sx * 24.6f - 1.8f + 2.5f * 0.7f, FL + UpperH + 3.0f, 27.85f), -90f);
                for (int i = 0; i < 6; i++)
                    SchoolFish(i % 2 == 0 ? "Orange" : "Yellow", "Coral", new Vector3(sx * 24.6f - 1.8f + i * 0.7f, FL + UpperH + 2.4f + (i % 3) * 0.6f, 27.6f + (i % 2) * 0.5f), 0.66f, -90f);
                SchoolEnd(0.75f, 0.17f, 0.12f, 0.14f);

                // Yan duvarın ve arka duvarın iç yüzüne.
                WallLamp(new Vector3(sx * (WallX - 0.25f), FL + UpperH + 5.2f, 23.6f), new Vector3(-sx, 0f, 0f));
                WallLamp(new Vector3(sx * 24.6f, FL + UpperH + 5.6f, BackZ - 0.05f), new Vector3(0f, 0f, -1f));

                RoomShell();
            }
        }

        /// <summary>
        /// Referanstaki cam tünel: saydam kubbe yüzeyi, aralıklı ince halkalar ve sırtta parlama. Kesit
        /// <paramref name="at"/>(boy, t) ile verilir (t = 0..1 bir etekten öbürüne).
        /// </summary>
        private void GlassVault(Func<float, float> along, float from, float to, float gap, Func<float, float, Vector3> at)
        {
            const int parts = 14;
            int rings = Mathf.Max(1, Mathf.RoundToInt((to - from) / gap));
            for (int i = 0; i <= rings; i++)
            {
                float a = along(Mathf.Lerp(from, to, i / (float)rings));
                for (int k = 0; k < parts; k++) Beam("VaultRing", at(a, k / (float)parts), at(a, (k + 1f) / parts), 0.15f);
            }

            float start = along(from), end = along(to);
            for (int k = 0; k < parts; k++)
                Quad("VaultGlass", at(start, k / (float)parts), at(end, k / (float)parts), at(end, (k + 1f) / parts), at(start, (k + 1f) / parts));
            foreach (float t in new[] { 0f, 1f }) Beam("VaultRing", at(start, t), at(end, t), 0.13f);
            Beam("VaultShine", at(start, 0.36f), at(end, 0.36f), 0.07f);
        }

        private void GrandOcean()
        {
            const float half = 14.4f, bay = 20.6f, z0 = 19.1f, zb = 21.7f, z1 = 34f;
            const float low = FL + LandingH, floor = low + 0.3f, top = FL + 12.25f, deck = FL + UpperH;

            // Orta tank.
            room = 5;
            RoomShell();
            Wall(-half, z0, half, z0, 0.3f);
            Wall(-20.6f, 34.6f, 20.6f, 34.6f, 0.3f);
            Box("Face", new Vector3(0f, FL + LandingH * 0.5f, (z0 + z1) * 0.5f), new Vector3(half * 2f + 0.1f, LandingH, z1 - z0));
            Box("OceanBed", new Vector3(0f, low + 0.15f, (z0 + z1) * 0.5f), new Vector3(half * 2f, 0.3f, z1 - z0));
            Use("s5", 600);
            Flat("caustic", -half, half, floor + 0.012f, z0 + 0.1f, z1 - 0.1f, 4f);
            Box("OceanWater", new Vector3(0f, (floor + top - 0.4f) * 0.5f, (z0 + z1) * 0.5f), new Vector3(half * 2f - 0.08f, top - floor - 0.4f, z1 - z0 - 0.3f));
            Upright("ocean", -half, half, floor, top - 0.1f, z1 - 0.05f);
            Quad("Glass", new Vector3(-half, low, z0), new Vector3(half, low, z0), new Vector3(half, top, z0), new Vector3(-half, top, z0));
            Upright("shine", -half + 0.4f, half - 0.4f, low + 0.2f, top - 0.5f, z0 - 0.03f, 2.4f);
            foreach (float z in new[] { z0, z1 }) Beam("WoodDark", new Vector3(-half - 0.2f, top, z), new Vector3(half + 0.2f, top, z), 0.5f);
            Beam("Rim", new Vector3(-half, top - 0.36f, z0 - 0.02f), new Vector3(half, top - 0.36f, z0 - 0.02f), 0.08f);
            Beam("WoodDark", new Vector3(-half, low + 0.05f, z0), new Vector3(half, low + 0.05f, z0), 0.3f);

            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float z in new[] { z0, z1 }) Beam("WoodDark", new Vector3(sx * half, low, z), new Vector3(sx * half, top, z), 0.46f);
                Beam("WoodDark", new Vector3(sx * half, top, z0), new Vector3(sx * half, top, z1), 0.34f);
                Overlay("oceanSide", new Vector3(sx * half, floor, zb), new Vector3(sx * half, floor, z1), new Vector3(sx * half, deck, z1), new Vector3(sx * half, deck, zb));

                // Yan bölme: içinden camlı tünel geçer.
                float cx = sx * (half + bay) * 0.5f;
                Box("BayWater", new Vector3(cx, (deck + top) * 0.5f, (zb + z1) * 0.5f), new Vector3(bay - half - 0.1f, top - deck - 0.3f, z1 - zb - 0.2f));
                Overlay("oceanSide", new Vector3(sx * half, deck, z1 - 0.05f), new Vector3(sx * bay, deck, z1 - 0.05f), new Vector3(sx * bay, top - 0.1f, z1 - 0.05f), new Vector3(sx * half, top - 0.1f, z1 - 0.05f));
                Quad("BayGlass", new Vector3(sx * half, deck, zb), new Vector3(sx * bay, deck, zb), new Vector3(sx * bay, top, zb), new Vector3(sx * half, top, zb));
                Quad("Glass", new Vector3(sx * bay, deck, zb), new Vector3(sx * bay, deck, z1), new Vector3(sx * bay, top, z1), new Vector3(sx * bay, top, zb));
                foreach (float z in new[] { zb, z1 }) Beam("WoodDark", new Vector3(sx * bay, deck, z), new Vector3(sx * bay, top, z), 0.42f);
                Beam("WoodDark", new Vector3(sx * half, top, zb), new Vector3(sx * bay, top, zb), 0.4f);
                Beam("WoodDark", new Vector3(sx * half, top, z1), new Vector3(sx * bay, top, z1), 0.4f);
                Beam("WoodDark", new Vector3(sx * bay, top, zb), new Vector3(sx * bay, top, z1), 0.4f);
                Upright("shine", Mathf.Min(sx * half, sx * bay) + 0.2f, Mathf.Max(sx * half, sx * bay) - 0.2f, deck + 0.2f, top - 0.4f, zb - 0.03f, 1.3f);

                // Bölmenin kendi mavi tabanı (ahşap güverte suyun altında kalmaz) ve tünelin açık renk yolu.
                Box("BayBed", new Vector3(cx, deck + 0.06f, (zb + z1) * 0.5f), new Vector3(bay - half - 0.2f, 0.12f, z1 - zb - 0.2f));
                Box("BayWalk", new Vector3(sx * 17.5f, deck + 0.13f, (zb + z1) * 0.5f), new Vector3(2.6f, 0.04f, z1 - zb - 0.2f));
                const float radius = 2.35f;
                float centre = sx * 17.5f, z2 = z1 - 0.4f;
                GlassVault(z => z, zb + 0.15f, z2, 2.45f, (z, t) => new Vector3(centre - Mathf.Cos(t * Mathf.PI) * radius, deck + Mathf.Sin(t * Mathf.PI) * 3.0f, z));
                SchoolBegin(new Vector3(centre, deck + 4.0f, zb + 1.5f + 3f * 1.3f), 0f);
                for (int i = 0; i < 7; i++)
                    SchoolFish(i % 2 == 0 ? "Teal" : "FishBody", "FishFin", new Vector3(centre + (i % 3 - 1) * 1.8f, deck + 3.9f + (i % 2) * 0.3f, zb + 1.5f + i * 1.3f), 0.5f, 0f);
                SchoolEnd(1.1f, 0.3f, 0.12f, 0.2f);
            }

            for (int i = 0; i < 7; i++)
            {
                float x = -13.6f + i * 4.3f;
                Overlay("ray", new Vector3(x + 2.0f, floor + 2f, z1 - 0.2f), new Vector3(x + 3.8f, floor + 2f, z1 - 0.2f), new Vector3(x + 0.9f, top - 0.2f, z1 - 0.2f), new Vector3(x, top - 0.2f, z1 - 0.2f));
            }

            // Uzaktaki soluk kayalıklar ve yosunlar.
            for (int i = 0; i < 9; i++)
            {
                float x = -12.6f + i * 3.15f;
                BallS("FarRock", new Vector3(x, floor + 0.3f, z1 - 0.6f), new Vector3(1.8f, 1.4f + (i % 3) * 1.1f, 0.5f), 140 + i, 0.3f);
                if (i % 2 == 0) Kelp("FarWeed", new Vector3(x + 1.4f, floor, z1 - 0.7f), 3.6f + (i % 4) * 1.0f, 150 + i);
            }

            Upright("haze", -half + 0.1f, half - 0.1f, floor + 0.1f, top - 0.3f, 24.2f);

            // İki batık, direkleri yukarıda.
            foreach (float sx in new[] { -1f, 1f })
            {
                Vector3 hull = new Vector3(sx * 8.6f, floor + 1.7f, 26f);
                var lean = Quaternion.Euler(0f, sx * 28f, sx * 17f);
                const float s = 1.5f;
                Vector3 H(float x, float y, float z) => hull + lean * (new Vector3(x, y, z) * s);
                BoxR("WreckHull", H(0f, 0f, 0f), new Vector3(4.2f, 1.3f, 1.4f) * s, lean);
                BoxR("WreckDark", H(0f, 0.74f, 0f), new Vector3(4.5f, 0.18f, 1.6f) * s, lean);
                BoxR("WreckDark", H(sx * 1.4f, 1.3f, 0f), new Vector3(1.3f, 0.9f, 1.3f) * s, lean);
                for (int k = 0; k < 6; k++) BoxR("WreckDark", H(-1.7f + k * 0.68f, -0.1f, -0.73f), new Vector3(0.12f, 1.2f, 0.06f) * s, lean);
                for (int k = 0; k < 3; k++) BoxR("WreckPort", H(-0.9f + k * 0.9f, 0.15f, -0.76f), new Vector3(0.24f, 0.24f, 0.05f) * s, lean);
                Tri("WreckHull", H(-sx * 1.5f, 0f, 0f), H(-sx * 2.1f, 0.65f, 0.7f), H(-sx * 3.4f, 0.85f, 0f), H(-sx * 2.1f, -0.65f, 0.7f));
                Tri("WreckHull", H(-sx * 1.5f, 0f, 0f), H(-sx * 2.1f, 0.65f, -0.7f), H(-sx * 3.4f, 0.85f, 0f), H(-sx * 2.1f, -0.65f, -0.7f));
                Beam("WreckDark", H(-sx * 3f, 0.7f, 0f), H(-sx * 5f, 1.8f, 0f), 0.2f);
                foreach (var (mx, tall) in new[] { (-0.7f, 4.6f), (1.0f, 3.6f) })
                {
                    Beam("WreckDark", H(sx * mx, 0.6f, 0f), H(sx * mx, tall, 0f), 0.24f);
                    Beam("WreckDark", H(sx * mx - 1f, tall - 0.5f, 0f), H(sx * mx + 1f, tall - 0.55f, 0f), 0.15f);
                    Sheet("Sail", H(sx * mx - 0.95f, tall - 0.6f, 0f), H(sx * mx + 0.55f, tall - 0.6f, 0f), H(sx * mx - 0.6f, tall - 2.0f, 0.1f));
                }
            }

            // Resifler, uzun yosunlar.
            foreach (var (cx, cz, seed) in new[] { (-12f, 21f, 100), (-7f, 20.6f, 110), (7f, 20.8f, 120), (12f, 21.2f, 130), (-2.5f, 29f, 140), (3.5f, 30f, 150) })
            {
                Reef(new Vector3(cx, floor, cz), 1.25f, seed, 1.25f);
                Reef(new Vector3(cx + 1.4f, floor, cz + 0.7f), 0.8f, seed + 1, 1f);
                Kelp(seed % 20 == 0 ? "Kelp" : "KelpLight", new Vector3(cx - 1.2f, floor, cz + 1.2f), 5.2f, seed + 2);
                Kelp("KelpLight", new Vector3(cx - 0.5f, floor, cz + 1.7f), 3.2f, seed + 3);
            }

            Rock(new Vector3(0.6f, floor, 25f), new Vector3(1.8f, 1.2f, 1.3f), 201);
            Rock(new Vector3(-1.2f, floor, 24.4f), new Vector3(1.0f, 0.8f, 0.9f), 203, true);
            for (int i = 0; i < 18; i++)
                Starfish(i % 2 == 0 ? "Orange" : "Pink", new Vector3(-12f + i * 1.4f, floor + 0.08f, 20f + (i * 5 % 9) * 0.8f), 1.2f, i * 47f);
            Bubbles(new Vector3(-5f, floor, 24f), 8.6f, 3);
            Bubbles(new Vector3(11f, floor, 30f), 7f, 5);

            Fish(SpeciesId.Shark, -8.6f, FL + 11.0f, 30f, 92f, 1.3f);
            Fish(SpeciesId.Shark, 4.6f, FL + 11.1f, 29.5f, -95f, 1.5f);
            Fish(SpeciesId.Shark, -1.2f, FL + 11.0f, 31.5f, 85f, 0.8f);
            Fish(SpeciesId.Shark, -6.8f, FL + 8.6f, 27f, 80f, 0.65f);
            Fish(SpeciesId.SpermWhale, 6f, FL + 8.4f, 31f, -90f, 1.0f);
            Fish(SpeciesId.Ray, -0.6f, FL + 8.4f, 21f, 180f, 1.6f, -40f);
            Fish(SpeciesId.Swordfish, 10.6f, FL + 10.8f, 31f, -95f, 1.5f);
            Fish(SpeciesId.Hammerhead, -10.6f, FL + 6.0f, 22f, 100f, 1.1f);
            Fish(SpeciesId.Sunfish, 12f, FL + 6.2f, 23f, -60f, 1.1f);
            Fish(SpeciesId.Oarfish, 3.4f, FL + 4.6f, 22f, -80f, 0.9f);
            Fish(SpeciesId.Coelacanth, -3.6f, FL + 3.6f, 21.6f, 100f, 1.3f);
            Fish(SpeciesId.Tuna, 7.6f, FL + 7.6f, 22f, -90f, 1.2f);
            Fish(SpeciesId.Tuna, 9.4f, FL + 8.4f, 23f, -90f, 1.0f);
            Fish(SpeciesId.Dolphin, -5.5f, FL + 9.4f, 24f, 90f, 1.2f);
            string[] shade = { "Teal", "FishBody", "Teal", "Yellow" };
            for (int school = 0; school < 4; school++)
            {
                SchoolBegin(new Vector3(new[] { -5f, 0.5f, -2f, 8f }[school] + 1.8f, FL + new[] { 6.6f, 6.0f, 4.8f, 4.0f }[school] + 0.6f, 22.7f), school % 2 == 0 ? 90f : -90f);
                for (int n = 0; n < 18; n++)
                {
                    float x = new[] { -5f, 0.5f, -2f, 8f }[school] + (n % 7) * 0.6f, y = FL + new[] { 6.6f, 6.0f, 4.8f, 4.0f }[school] + (n * 5 % 7) * 0.2f;
                    SchoolFish(shade[school], "FishFin", new Vector3(x, y, 22f + (n % 3) * 0.7f), 0.4f, school % 2 == 0 ? 90f : -90f);
                }

                SchoolEnd(2.4f, 0.42f + school * 0.06f, 0.2f, 0.25f);
            }
        }

        /// <summary>Çerçevesiz cam tank: gri taş kaide, ince parlak kenarlar.</summary>
        private void ClearTank(float x0, float x1, float z0, float z1, float h, bool night, int seed)
        {
            float y = FL + WingH, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0, d = z1 - z0, low = y + 0.55f, top = y + h;
            Footprints.Add((seed.ToString(), new Rect(x0, z0, w, d), y, room));
            TankHeights[seed.ToString()] = h;
            string mine = Current;
            RoomShell();
            Box(night ? "Slate" : "TankBase", new Vector3(cx, y + 0.28f, cz), new Vector3(w + 0.3f, 0.56f, d + 0.3f));
            Use(mine, 500);
            Box(night ? "NightBed" : "Gravel", new Vector3(cx, low + 0.06f, cz), new Vector3(w - 0.06f, 0.12f, d - 0.06f));
            if (!night) Flat("caustic", x0 + 0.05f, x1 - 0.05f, low + 0.132f, z0 + 0.05f, z1 - 0.05f, 2.2f);
            Box(night ? "NightWater" : seed == 161 ? "LagoonWater" : "ClearWater", new Vector3(cx, (low + top) * 0.5f, cz), new Vector3(w - 0.08f, top - low - 0.16f, d - 0.08f));
            Decor(cx, low + 0.1f, cz - d * 0.08f, w, d * 0.8f, h - 0.5f, night, seed);
            var corner = new[] { new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), new Vector3(x0, 0f, z1) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = corner[i], q = corner[(i + 1) % 4];
                Beam("Rim", p + Vector3.up * top, q + Vector3.up * top, 0.09f);
                Beam("Rim", p + Vector3.up * low, p + Vector3.up * top, 0.07f);
            }

            Upright("shine", x0 + 0.08f, x1 - 0.08f, low + 0.05f, top - 0.1f, z0 - 0.02f, w / 3.4f);
            Quad("Glass", new Vector3(x0, low, z0), new Vector3(x1, low, z0), new Vector3(x1, top, z0), new Vector3(x0, top, z0));
        }

        private void Swim(SpeciesId id, float x, float h, float z, float yaw, float scale) => Fish(id, x, FL + WingH + h, z, yaw, scale);

        /// <summary>Referanstaki Deep Sea Abyss: ön yüzü yukarı çıkıp arkaya yuvarlanan cam, ince halkalı.</summary>
        private void Abyss(float x0, float x1, float z0, float z1, int seed)
        {
            float y = FL + WingH, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, w = x1 - x0, d = z1 - z0, low = y + 0.55f;
            const float wall = 2.0f, crown = 1.7f;
            Footprints.Add((seed.ToString(), new Rect(x0, z0, w, d), y, room));
            TankHeights[seed.ToString()] = 0.55f + wall + crown * 0.5f;
            string mine = Current;
            RoomShell();
            Box("Slate", new Vector3(cx, y + 0.28f, cz), new Vector3(w + 0.3f, 0.56f, d + 0.3f));
            Use(mine, 500);
            Box("NightBed", new Vector3(cx, low + 0.06f, cz), new Vector3(w - 0.06f, 0.12f, d - 0.06f));
            Box("NightWater", new Vector3(cx, low + 0.12f + (wall + crown * 0.55f) * 0.5f, cz), new Vector3(w - 0.12f, wall + crown * 0.55f, d - 0.5f));
            Decor(cx, low + 0.1f, cz - d * 0.08f, w, d * 0.8f, 2.7f, true, seed);

            // Kesit: önde dik, üstte yarım elips, arkada dik.
            Vector3 Skin(float x, float t)
            {
                if (t < 0.25f) return new Vector3(x, low + wall * t / 0.25f, z0);
                if (t > 0.75f) return new Vector3(x, low + wall * (1f - t) / 0.25f, z1);
                float a = (t - 0.25f) / 0.5f * Mathf.PI;
                return new Vector3(x, low + wall + Mathf.Sin(a) * crown, cz - Mathf.Cos(a) * d * 0.5f);
            }

            GlassVault(x => x, x0, x1, 1.9f, Skin);
            foreach (float x in new[] { x0, x1 })
                for (int k = 0; k < 14; k++) Sheet("VaultGlass", new Vector3(x, low, cz), Skin(x, k / 14f), Skin(x, (k + 1f) / 14f));
            Upright("shine", x0 + 0.1f, x1 - 0.1f, low + 0.05f, low + wall, z0 - 0.03f, w / 3.4f);

            // Sağ uçtaki iri gri kaya.
            BallS("RockBlue", new Vector3(x1 - 1.3f, low + 1.6f, cz + 0.2f), new Vector3(1.5f, 2.3f, 1.3f), seed + 7, 0.24f);
        }

        private void GrandWings()
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                bool night = sx > 0f;
                room = night ? 4 : 1;
                RoomShell();
                Wall(sx * WallX, WingFrontZ, sx * WallX, TerraceZ, 0.45f);
                // Girişteki krem dikmeler.
                foreach (float z in new[] { -0.3f, 5.2f })
                {
                    Round(sx * (PlazaX - 0.1f), z, 0.36f);
                    Cone("Face", new Vector3(sx * (PlazaX - 0.1f), FL, z), 0.34f, 0.3f, 2.9f, 10, "Cap");
                    Cone("Slate", new Vector3(sx * (PlazaX - 0.1f), FL + 2.9f, z), 0.38f, 0.38f, 0.28f, 10);
                }

                float inner = sx * PlazaX, outer = sx * WallX, mid = (inner + outer) * 0.5f, wide = WallX - PlazaX;
                Box("Face", new Vector3(mid, F + (WingH - 0.2f) * 0.5f, (WingFrontZ + TerraceZ) * 0.5f), new Vector3(wide, WingH - 0.2f, TerraceZ - WingFrontZ));
                Deck(Mathf.Min(inner, outer), Mathf.Max(inner, outer), WingFrontZ, TerraceZ, FL + WingH, false, night ? 500 : 450);
                Box("WoodDark", new Vector3(mid, FL + WingH - 0.16f, WingFrontZ - 0.03f), new Vector3(wide, 0.34f, 0.18f));
                Box("Cap", new Vector3(mid, F + 0.14f, WingFrontZ - 0.08f), new Vector3(wide + 0.3f, 0.28f, 0.3f));

                // Yan duvar: içi boyalı, dışı krem, üstü koyu ahşap.
                float length = TerraceZ - WingFrontZ, middle = (WingFrontZ + TerraceZ) * 0.5f;
                Box(night ? "Night" : "Olive", new Vector3(outer, FL + UpperH * 0.5f, middle), new Vector3(0.5f, UpperH, length));
                Box("CreamLight", new Vector3(outer + sx * 0.36f, FL + UpperH * 0.5f, middle), new Vector3(0.3f, UpperH, length + 0.1f));
                Box("WoodDark", new Vector3(outer + sx * 0.12f, FL + UpperH + 0.16f, middle), new Vector3(1.0f, 0.36f, length + 0.2f));
                Box("WoodDark", new Vector3(outer - sx * 0.05f, FL + UpperH * 0.5f, WingFrontZ), new Vector3(0.66f, UpperH, 0.4f));

                Rail(new Vector3(outer - sx * 0.3f, FL + WingH, WingFrontZ + 0.15f), new Vector3(inner + sx * 0.15f, FL + WingH, WingFrontZ + 0.15f), 1.1f);
                Rail(new Vector3(inner + sx * 0.15f, FL + WingH, WingFrontZ + 0.2f), new Vector3(inner + sx * 0.15f, FL + WingH, 0.1f), 1.1f);
                Rail(new Vector3(inner + sx * 0.15f, FL + WingH, 4.8f), new Vector3(inner + sx * 0.15f, FL + WingH, TerraceZ - 0.3f), 1.1f);

                // Plazadan kanada çıkan ahşap merdiven.
                Flight(new Vector3(sx * 11.3f, FL, 2.4f), new Vector3(sx * (PlazaX + 0.2f), FL + WingH, 2.4f), 4.2f, 5, true);
            }

            room = 1;
            RoomProps();
            Box("WoodDark", new Vector3(-WallX + 0.3f, FL + 5.7f, -0.8f), new Vector3(0.16f, 0.5f, 0.3f));
            Ball("Light", new Vector3(-WallX + 0.5f, FL + 5.7f, -0.8f), 0.46f, 1);

            // Sol kanat.
            Use("s1", 500);
            FrameTank(-28.8f, -16.6f, 11.2f, 14.9f, FL + WingH, 4.4f, false, 141);
            Swim(SpeciesId.SeaBass, -26.4f, 3.1f, 12.4f, 90f, 2.3f);
            Swim(SpeciesId.GoldenBass, -23.2f, 2.2f, 12.2f, -90f, 2.3f);
            Swim(SpeciesId.Mackerel, -20.4f, 3.2f, 12.6f, 90f, 2.1f);
            Swim(SpeciesId.SeaBream, -18.6f, 2.0f, 12.2f, -90f, 2.1f);

            Use("s0", 500);
            ClearTank(-29.0f, -23.6f, 3.9f, 9.3f, 3.3f, false, 151);
            Swim(SpeciesId.Sardine, -27.4f, 2.3f, 5.2f, 120f, 2.0f);
            Swim(SpeciesId.SilverSardine, -25.4f, 2.6f, 6.6f, 110f, 2.0f);
            Swim(SpeciesId.Pufferfish, -25.0f, 1.5f, 4.8f, 140f, 2.0f);
            Swim(SpeciesId.Seahorse, -28.0f, 1.6f, 4.8f, 90f, 2.0f);

            Use("s6", 500);
            ClearTank(-29.2f, -26.4f, -2.7f, 2.5f, 3.3f, false, 155);
            Swim(SpeciesId.Barracuda, -28.0f, 2.3f, -0.2f, 165f, 0.95f);
            Swim(SpeciesId.MahiMahi, -27.4f, 1.3f, 0.6f, 20f, 0.95f);

            Use("s7", 500);
            ClearTank(-22.1f, -17.0f, 3.3f, 7.2f, 1.9f, false, 161);
            Swim(SpeciesId.Lionfish, -20.8f, 1.35f, 4.4f, 100f, 1.6f);
            Swim(SpeciesId.Moray, -18.6f, 1.0f, 4.2f, -90f, 1.3f);

            Use("s8", 500);
            ClearTank(-22.2f, -16.9f, -2.9f, 0.3f, 1.25f, false, 171);
            for (int i = 0; i < 4; i++) Swim(SpeciesId.Ray, -21.3f + i * 1.2f, 0.95f, -1.4f + (i % 2) * 0.9f - 0.3f, 40f + i * 110f, 0.34f);

            // Sağ kanat: derinler.
            room = 4;
            Use("s4", 500);
            Abyss(15.8f, 29.0f, 11.3f, 14.8f, 181);
            Swim(SpeciesId.Chimaera, 18.2f, 2.5f, 12.4f, 90f, 1.3f);
            Swim(SpeciesId.DumboOctopus, 20.8f, 2.4f, 12.4f, 160f, 1.45f);
            Swim(SpeciesId.Blobfish, 23.0f, 1.8f, 12.2f, 140f, 1.45f);
            Swim(SpeciesId.TripodFish, 25.2f, 1.6f, 12.4f, -90f, 1.45f);
            Swim(SpeciesId.GiantIsopod, 19.4f, 1.1f, 12.1f, 120f, 1.3f);
            Swim(SpeciesId.SpiderCrab, 25.9f, 1.5f, 13.4f, 180f, 1.0f);

            Use("s11", 500);
            ClearTank(16.9f, 22.5f, 3.1f, 7.2f, 3.0f, true, 191);
            Swim(SpeciesId.Anglerfish, 18.4f, 1.6f, 4.4f, 120f, 1.15f);
            Swim(SpeciesId.Viperfish, 20.8f, 2.4f, 5.0f, -90f, 1.0f);
            Swim(SpeciesId.VampireSquid, 21.0f, 1.3f, 4.4f, -50f, 1.2f);
            Swim(SpeciesId.Barreleye, 18.6f, 2.4f, 5.8f, 70f, 1.1f);

            Use("s12", 500);
            ClearTank(24.0f, 29.0f, 3.7f, 8.6f, 2.9f, true, 201);
            Swim(SpeciesId.GoblinShark, 26.2f, 2.3f, 5.4f, 120f, 1.0f);
            Swim(SpeciesId.FrilledShark, 27.0f, 1.4f, 6.4f, -120f, 0.95f);
            Swim(SpeciesId.GulperEel, 26.0f, 2.2f, 7.4f, -100f, 1.0f);
            Swim(SpeciesId.Nautilus, 25.4f, 1.2f, 4.6f, 90f, 1.2f);
            Bubbles(new Vector3(25.6f, FL + WingH + 3f, 6.5f), 2.2f, 41);

            Use("s3", 500);
            ClearTank(17.2f, 22.9f, -2.1f, 1.3f, 2.7f, true, 211);
            // Referanstaki pembe-mor mercanlar ve iri gri kayalar.
            RoomProps();
            foreach (var (x, z, paint) in new[] { (18.2f, -0.6f, "Lilac"), (21.6f, -1.2f, "Pink"), (20.0f, 4.0f, "Pink"), (25.2f, 5.4f, "Pink"), (27.4f, 7.0f, "Lilac"), (26.0f, 4.4f, "Coral") })
            {
                BallS("Boulder", new Vector3(x + 0.5f, FL + WingH + 0.95f, z + 0.5f), new Vector3(0.8f, 0.65f, 0.6f), (int)(x * 7f), 0.22f);
                CoralBranch(paint, new Vector3(x, FL + WingH + 0.65f, z), 1.0f, (int)(x * 3f));
                Round(x + 0.4f, z + 0.4f, 0.7f);
            }

            Use("s3", 500);
            Swim(SpeciesId.Squid, 18.8f, 1.9f, -0.8f, 90f, 1.7f);
            Swim(SpeciesId.GiantSquid, 21.0f, 1.6f, -0.2f, -90f, 1.0f);
            Swim(SpeciesId.Octopus, 19.6f, 1.1f, -1.1f, 180f, 1.5f);

            Use("s10", 500);
            // Işıklı denizanası küpü.
            const float jx = 27.7f, jz = -0.2f, half = 1.45f;
            float y = FL + WingH;
            RoomShell();
            Box("Slate", new Vector3(jx, y + 0.34f, jz), new Vector3(half * 2f + 0.4f, 0.68f, half * 2f + 0.4f));
            Use("s10", 400);
            Box("GlowTank", new Vector3(jx, y + 0.72f, jz), new Vector3(half * 2f, 0.08f, half * 2f));
            Upright("jelly", jx - half, jx + half, y + 0.74f, y + 3.4f, jz + half - 0.02f);
            Box("JellyWater", new Vector3(jx, y + 2.07f, jz), new Vector3(half * 2f, 2.65f, half * 2f));
            Box("Slate", new Vector3(jx, y + 3.62f, jz), new Vector3(half * 2f + 0.3f, 0.45f, half * 2f + 0.3f));
            foreach (float x in new[] { -half, half })
            foreach (float z in new[] { -half, half })
                Beam("Rim", new Vector3(jx + x, y + 0.7f, jz + z), new Vector3(jx + x, y + 3.4f, jz + z), 0.09f);
            Upright("shine", jx - half + 0.1f, jx + half - 0.1f, y + 0.8f, y + 3.3f, jz - half - 0.02f);
            Fish(SpeciesId.GlowJelly, jx - 0.6f, y + 2.4f, jz - 0.5f, 0f, 1.6f);
            Fish(SpeciesId.MoonJelly, jx + 0.6f, y + 1.7f, jz - 0.4f, 0f, 1.05f);
            Fish(SpeciesId.MoonJelly, jx - 0.5f, y + 1.3f, jz - 0.7f, 0f, 0.75f);
            Fish(SpeciesId.GlowJelly, jx + 0.7f, y + 2.7f, jz + 0.1f, 0f, 1.1f);
            Fish(SpeciesId.MoonJelly, jx + 0.1f, y + 2.0f, jz + 0.5f, 0f, 0.8f);
            for (int i = 0; i < 24; i++) Ball("GlowViolet", new Vector3(jx - 1.2f + (i * 7 % 11) * 0.23f, y + 0.95f + (i * 5 % 9) * 0.26f, jz - 1.1f + (i % 4) * 0.7f), 0.05f, i);
            Footprints.Add(("jelly", new Rect(jx - half, jz - half, half * 2f, half * 2f), y, room));
            TankHeights["jelly"] = 3.4f;
        }

        /// <summary>Kumdaki serbest biçimli havuz: derin dip, saydam su.</summary>
        private Vector3[] Pond(float cu, float cv, (float u, float v)[] outline, string rim, string water)
        {
            RoomShell();
            var edge = outline.Select(p => Px(p.u, p.v)).ToArray();
            Vector3 middle = Px(cu, cv);
            Vector3[] Ring(float k, float lift) => edge.Select(p => new Vector3(middle.x + (p.x - middle.x) * k, F + lift, middle.z + (p.z - middle.z) * k)).ToArray();
            Area("PoolBed", middle + Vector3.up * 0.05f, Ring(1f, 0.05f));
            Area("PoolDeep", middle + Vector3.up * 0.07f, Ring(0.68f, 0.07f));
            Use(water, 500);
            Area("PoolWater", middle + Vector3.up * 0.34f, Ring(1f, 0.34f));
            RoomShell();
            Vector3[] inner = Ring(1f, 0.36f), outer = Ring(rim == null ? 1.09f : 1.11f, rim == null ? 0.14f : 0.42f);
            for (int i = 0; i < edge.Length; i++)
            {
                int j = (i + 1) % edge.Length;
                Quad(rim ?? "Foamy", inner[i], outer[i], outer[j], inner[j]);
                Walls.Add((Plan(edge[i]), Plan(edge[j]), 0.3f, room));
                if (rim == null) continue;
                Quad(rim, outer[i], new Vector3(outer[i].x, F, outer[i].z), new Vector3(outer[j].x, F, outer[j].z), outer[j]);
            }

            Use(water, 500);
            Flat("ripple", middle.x - 3.4f, middle.x + 3.4f, F + 0.35f, middle.z - 3.4f, middle.z + 3.4f, 4.2f);
            return edge;
        }

        /// <summary>Özel çizilen ama tür sayımına giren canlılar.</summary>
        internal readonly HashSet<SpeciesId> Drawn = new HashSet<SpeciesId>();

        // ---------------------------------------------------------------- Süs sürüleri

        private string schoolGroup, schoolBack;
        private int schoolBackSize;
        private Vector3 schoolAnchor;
        private float schoolYaw;

        /// <summary>Küçük balıklar sürü olarak tek parça çizilir; sürü tanklarında birlikte yüzer.</summary>
        private void SchoolBegin(Vector3 anchor, float yaw)
        {
            schoolBack = Current;
            schoolBackSize = pieceSize;
            schoolAnchor = anchor;
            schoolYaw = yaw;
            schoolGroup = "roam" + Roamers.Count;
            Use(schoolGroup, 600);
        }

        private void SchoolFish(string body, string fin, Vector3 at, float len, float yaw) =>
            SmallFish(body, fin, Quaternion.Euler(0f, -schoolYaw, 0f) * (at - schoolAnchor), len, yaw - schoolYaw);

        private void SchoolEnd(float travel, float speed, float bob, float wobble)
        {
            Roamers.Add(new Roamer
            {
                group = schoolGroup, parent = schoolBack, at = schoolAnchor, axis = schoolYaw, speed = speed,
                range = new Vector3(travel, bob, wobble)
            });
            Use(schoolBack, schoolBackSize);
        }

        /// <summary>Havuzda tur atan sürü ya da balık: merkez, elips yarıçapları, dönüş hızı, sıçrama.</summary>
        private void SchoolEnd(Vector3 centre, Vector2 radii, float degrees, float hop)
        {
            Roamers.Add(new Roamer
            {
                group = schoolGroup, parent = schoolBack, at = schoolAnchor, axis = schoolYaw, hop = hop,
                range = new Vector3(0f, 0.04f, 0f), orbitSpeed = degrees, orbitRadii = radii, orbitCentre = centre
            });
            Use(schoolBack, schoolBackSize);
        }

        /// <summary>Havuzun ortasından dört yöne ışın atıp çokgenin içine sığan elipsin yarıçapları.</summary>
        private static Vector2 PondRadii(Vector3[] edge, Vector3 middle)
        {
            float Cast(Vector2 dir)
            {
                float best = float.MaxValue;
                for (int i = 0; i < edge.Length; i++)
                {
                    Vector2 a = new Vector2(edge[i].x, edge[i].z) - new Vector2(middle.x, middle.z);
                    Vector2 b = new Vector2(edge[(i + 1) % edge.Length].x, edge[(i + 1) % edge.Length].z) - new Vector2(middle.x, middle.z);
                    Vector2 e = b - a;
                    float denominator = dir.x * e.y - dir.y * e.x;
                    if (Mathf.Abs(denominator) < 1e-6f) continue;
                    float t = (a.x * e.y - a.y * e.x) / denominator;
                    float u = (a.x * dir.y - a.y * dir.x) / denominator;
                    if (t > 0f && u >= 0f && u <= 1f) best = Mathf.Min(best, t);
                }

                return best;
            }

            return new Vector2(Mathf.Min(Cast(Vector2.right), Cast(Vector2.left)), Mathf.Min(Cast(Vector2.up), Cast(Vector2.down)));
        }

        // ---------------------------------------------------------------- Kaplumbağa

        /// <summary>Kubbe: yarım elipsoit, halkalar yukarı doğru küçülür. Her hücrenin rengini <paramref name="paint"/> seçer.</summary>
        private void Dome(Vector3 centre, Vector3 radii, int sectors, int rings, Func<int, int, string> paint)
        {
            Vector3 P(int ring, int sector)
            {
                float lat = ring / (float)rings * Mathf.PI * 0.5f, lon = sector / (float)sectors * Mathf.PI * 2f;
                return centre + new Vector3(Mathf.Sin(lon) * Mathf.Cos(lat) * radii.x, Mathf.Sin(lat) * radii.y, Mathf.Cos(lon) * Mathf.Cos(lat) * radii.z);
            }

            Vector3 inside = centre - new Vector3(0f, Mathf.Abs(radii.y), 0f);
            if (radii.y < 0f) inside = centre + new Vector3(0f, -radii.y, 0f);
            for (int ring = 0; ring < rings; ring++)
            for (int sector = 0; sector < sectors; sector++)
            {
                string m = paint(ring, sector);
                kit.Triangle(a[m], inside, P(ring, sector), P(ring, sector + 1), P(ring + 1, sector + 1));
                kit.Triangle(a[m], inside, P(ring, sector), P(ring + 1, sector + 1), P(ring + 1, sector));
            }
        }

        /// <summary>Gövde, kafa ve kuyruk (yüzgeçler ayrı çizilir). Baş +Z'de, merkez gövdenin ortasında.</summary>
        private void TurtleBody(float k)
        {
            Drawn.Add(SpeciesId.SeaTurtle);
            // Kabuk: kenar şeridi, yan pullar ve tepede açık renk büyük pul.
            Dome(new Vector3(0f, 0.0f, 0f) * k, new Vector3(0.76f, 0.44f, 0.98f) * k, 10, 3, (ring, sector) =>
                ring == 0 ? "TurtleRim" : ring == 2 ? "TurtlePlate" : (sector + ring) % 2 == 0 ? "TurtleShell" : "TurtleShellDark");
            // Karın: kabuğun altında sarımsı yarım elipsoit.
            Dome(new Vector3(0f, 0.0f, 0f) * k, new Vector3(0.7f, -0.24f, 0.92f) * k, 10, 2, (ring, sector) => ring == 0 ? "TurtleRim" : "TurtleSkin");
            BallS("TurtleSkin", new Vector3(0f, 0.1f, 0.96f) * k, new Vector3(0.18f, 0.16f, 0.22f) * k, 3);
            BallS("TurtleSkin", new Vector3(0f, 0.13f, 1.2f) * k, new Vector3(0.2f, 0.17f, 0.26f) * k, 5);
            BallS("TurtleRim", new Vector3(0f, 0.07f, 1.42f) * k, new Vector3(0.11f, 0.07f, 0.1f) * k, 7);
            BallS("TurtleSkin", new Vector3(0f, 0.04f, -1.0f) * k, new Vector3(0.07f, 0.06f, 0.16f) * k, 9);
            foreach (float x in new[] { -1f, 1f })
            {
                Ball("Slate", new Vector3(x * 0.135f, 0.205f, 1.33f) * k, 0.045f * k, 1);
                Ball("White", new Vector3(x * 0.15f, 0.228f, 1.362f) * k, 0.016f * k, 2);
            }
        }

        /// <summary>Yüzgeç: omuz noktası orijinde, dışarı ve arkaya doğru uzanan kürek. <paramref name="side"/> -1 sol, +1 sağ.</summary>
        private void TurtleFlipper(float k, float side, bool front)
        {
            Vector3 F(float x, float z) => new Vector3(side * x, 0f, z * 1.25f) * k * (front ? 1f : 0.68f);
            Vector3[] outline = front
                ? new[] { F(0f, 0.16f), F(0.5f, 0.2f), F(1.0f, 0.02f), F(1.5f, -0.34f), F(1.05f, -0.22f), F(0.55f, -0.12f), F(0f, -0.16f) }
                : new[] { F(0f, 0.2f), F(0.6f, 0.12f), F(1.15f, -0.28f), F(0.7f, -0.3f), F(0f, -0.26f) };
            Vector3 top = F(front ? 0.6f : 0.55f, 0.0f) + Vector3.up * 0.065f * k, bottom = F(front ? 0.6f : 0.55f, 0.0f) - Vector3.up * 0.05f * k;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector3 p = outline[i], q = outline[(i + 1) % outline.Length];
                kit.Triangle(a["TurtleSkin"], bottom + Vector3.down, p, q, top);
                kit.Triangle(a[front ? "TurtlePlate" : "TurtleSkin"], top + Vector3.up, p, q, bottom);
            }
        }

        /// <summary>Kaplumbağanın dört yüzgecini kendi gruplarına çizer; sahne bunları gövdeye bağlar.</summary>
        private void TurtleLimbs(string owner, float k)
        {
            foreach (bool front in new[] { true, false })
            foreach (float side in new[] { -1f, 1f })
            {
                string name = owner + (front ? "F" : "R") + (side < 0f ? "L" : "R");
                Use(name, 100000);
                TurtleFlipper(k, side, front);
                Limbs.Add(new Limb
                {
                    owner = owner, group = name, side = -side, flap = front ? 24f : 12f, sweep = front ? 12f : 7f, rate = front ? 2.0f : 2.0f,
                    pivot = front ? new Vector3(side * 0.5f, 0.0f, 0.52f) * k : new Vector3(side * 0.42f, 0.0f, -0.74f) * k
                });
            }
        }

        private void GrandPools()
        {
            room = 2;
            // Sol: kayalık koy. Penguenlerin yerinde yengeçler, ıstakoz, deniz yıldızı ve sıçrayan balık.
            Vector3[] leftEdge = Pond(125f, 602f, new[]
            {
                (170f, 505f), (212f, 502f), (252f, 514f), (246f, 532f), (222f, 546f), (200f, 562f), (188f, 580f), (196f, 602f), (214f, 628f), (206f, 652f),
                (178f, 680f), (138f, 696f), (60f, 698f), (30f, 668f), (32f, 624f), (60f, 594f), (68f, 572f), (90f, 548f), (128f, 520f)
            }, null, "s2");
            Vector3 leftMiddle = Px(125f, 602f);
            Vector2 leftRadii = PondRadii(leftEdge, leftMiddle);
            RoomProps();
            foreach (var (u, v, w, t) in new[]
                     {
                         (25f, 638f, 3.8f, 2.6f), (8f, 668f, 3.0f, 2.0f), (62f, 694f, 3.2f, 1.7f), (105f, 697f, 3.4f, 1.5f), (158f, 690f, 2.8f, 1.3f),
                         (50f, 604f, 2.0f, 1.4f), (163f, 512f, 2.4f, 1.6f), (148f, 524f, 1.8f, 1.1f), (192f, 500f, 1.6f, 0.9f), (218f, 497f, 1.2f, 0.7f),
                         (122f, 552f, 2.2f, 1.1f), (104f, 566f, 1.6f, 0.8f), (326f, 512f, 3.0f, 2.1f)
                     })
                Boulder(u, v, w * 0.82f, t * 0.82f, (int)(u + v), (int)u % 3 == 0 ? "BoulderDark" : "Boulder");
            Boulder(213f, 556f, 3.4f, 0.8f, 71, "Boulder");
            Boulder(197f, 640f, 2.8f, 0.8f, 73, "Boulder");

            Vector3 rockTop = Px(213f, 540f, 0.75f), lobster = Px(236f, 552f, 0.75f), crab = Px(241f, 578f), jump = Px(96f, 590f, 0.9f), star = Px(150f, 640f, 0.38f);
            Use("s2", 500);
            Fish(SpeciesId.Crab, rockTop.x - 0.5f, rockTop.y, rockTop.z, 190f, 2.0f);
            Fish(SpeciesId.Lobster, lobster.x, lobster.y, lobster.z, 140f, 2.0f);
            Fish(SpeciesId.BlueCrab, crab.x, crab.y + 0.4f, crab.z, 200f, 2.0f);
            Fish(SpeciesId.Starfish, star.x, star.y, star.z, 0f, 1.8f);
            // Sıçrayan balık havuzda tur atar ve zaman zaman sudan fırlar; küçük balıklar sürü olarak dolaşır.
            SchoolBegin(jump, 0f);
            SchoolFish("Orange", "Coral", jump, 1.2f, 0f);
            SchoolEnd(leftMiddle, leftRadii * 0.55f, 15f, 1.1f);
            Vector3 shoal = Px(145f, 605f, 0.36f);
            SchoolBegin(shoal, 0f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = shoal + new Vector3((i % 3 - 1) * 0.55f + i / 3 * 0.25f, 0f, i / 3 * -0.75f + (i % 3 == 1 ? 0.3f : 0f));
                SchoolFish(i % 2 == 0 ? "Teal" : "Yellow", "FishFin", p, 0.6f, 0f);
            }

            SchoolEnd(leftMiddle, leftRadii * 0.4f, -9f, 0f);

            Starfish("Orange", Px(197f, 640f, 0.82f), 1.3f, 40f);

            // Kıyıdaki otlar, saksılar ve ahşap köprü havuzuyla birlikte gelir (sürülerden sonra çizim tank grubunda kalır).
            RoomProps();
            foreach (var (u, v) in new[] { (278f, 494f), (355f, 512f), (274f, 690f) }) Shrub(u, v);
            Bridge(-11.6f, -18f, -9.7f, 3.8f);

            // Sağ: taş kenarlı havuz, kaplumbağalar. Ayrı bölümdür: sol havuzdan sonra kurulur.
            room = 3;
            Vector3[] rightEdge = Pond(1190f, 578f, new[]
            {
                (1124f, 512f), (1174f, 507f), (1204f, 520f), (1234f, 533f), (1277f, 547f), (1314f, 594f), (1318f, 624f), (1294f, 652f), (1252f, 668f),
                (1202f, 656f), (1152f, 636f), (1116f, 612f), (1081f, 581f), (1074f, 560f), (1086f, 532f), (1101f, 518f)
            }, "Rimstone", "s9");
            Vector3 rightMiddle = Px(1190f, 578f);
            Vector2 rightRadii = PondRadii(rightEdge, rightMiddle);
            RoomProps();
            foreach (var (u, v, w, t) in new[] { (1204f, 520f, 3.0f, 2.0f), (1237f, 537f, 3.6f, 2.4f), (1258f, 558f, 2.4f, 1.3f), (1312f, 652f, 4.0f, 2.6f), (1330f, 684f, 2.8f, 1.5f) })
                Boulder(u, v, w, t, (int)(u + v), "Boulder");
            Vector3 swim = Px(1208f, 590f, 0.5f);
            // İki kaplumbağa aynı elipste, aynı hızla ve yarım tur arayla dolaşır: birbirine hiç çarpmazlar.
            Use("turtleA", 100000);
            TurtleBody(1.25f);
            TurtleLimbs("turtleA", 1.25f);
            Customs.Add(new Guest
            {
                id = SpeciesId.SeaTurtle, at = swim, yaw = -62f, scale = 1f, group = "turtleA",
                orbitSpeed = 4.5f, orbitRadii = rightRadii * 0.5f, orbitCentre = rightMiddle
            });
            Use("turtleB", 100000);
            TurtleBody(0.75f);
            TurtleLimbs("turtleB", 0.75f);
            Customs.Add(new Guest
            {
                id = SpeciesId.SeaTurtle, at = new Vector3(2f * rightMiddle.x - swim.x, swim.y - 0.08f, 2f * rightMiddle.z - swim.z), yaw = 105f,
                scale = 1f, group = "turtleB", orbitSpeed = 4.5f, orbitRadii = rightRadii * 0.5f, orbitCentre = rightMiddle
            });
            RoomProps();
            foreach (var (u, v) in new[] { (1190f, 638f), (1228f, 644f), (1264f, 632f), (1140f, 612f) })
            {
                CoralBranch("Lilac", Px(u, v, 0.1f), 0.8f, (int)u);
                Reef(Px(u + 14f, v + 2f, 0.1f), 0.45f, (int)v, 0.5f);
            }

            Shrub(1076f, 668f);

            Vector3 info = Px(1006f, 516f);
            Board(info.x, F, info.z, 2.6f);

            Bridge(11.6f, 18f, -9.7f, 3.8f);
        }

        private void Shrub(float u, float v)
        {
            Vector3 p = Px(u, v);
            Tuft(p.x, p.y, p.z, (int)u);
            Plant(p.x, F - 0.35f, p.z, 0.8f);
        }

        private void GrandPeople()
        {
            foreach (var (u, v, h, yaw) in new[]
                     {
                         (352f, 196f, UpperH, 20f), (372f, 197f, UpperH, -10f), (1000f, 188f, UpperH, 0f),
                         (622f, 286f, LandingH, 0f), (722f, 280f, LandingH, 10f),
                         (278f, 372f, WingH, 90f), (236f, 388f, WingH, -60f), (232f, 462f, WingH, 0f), (388f, 400f, WingH, -90f), (420f, 345f, WingH, 0f),
                         (924f, 350f, WingH, 0f), (1086f, 366f, WingH, 40f), (1122f, 398f, WingH, -40f),
                         (437f, 462f, 0f, 90f), (462f, 482f, 0f, 30f), (483f, 432f, 0f, 160f), (505f, 462f, 0f, 120f), (522f, 385f, 0f, 90f), (652f, 368f, 0f, 180f),
                         (692f, 384f, 0f, 180f), (722f, 362f, 0f, 190f), (848f, 392f, 0f, 200f), (820f, 428f, 0f, -120f), (838f, 470f, 0f, -90f),
                         (718f, 590f, 0f, 0f), (422f, 612f, 0f, 60f), (612f, 356f, 0f, 170f), (640f, 392f, 0f, 180f), (414f, 372f, 0f, 40f), (840f, 605f, 0f, -20f), (492f, 672f, 0f, 30f), (952f, 645f, 0f, -90f), (1094f, 606f, 0f, 70f), (920f, 508f, 0f, -90f)
                     })
                Stand(u, v, h, yaw);
        }

        /// <summary>
        /// Kurulmamış bölümler boş zemin olarak durur ve inşaat ipiyle çevrilir: direkler ve aralarında sarkan kırmızı
        /// beyaz ip. İpin kapattığı yerler yürünemez; bölüm kurulunca ip kalkar.
        /// </summary>
        private void GrandRopes()
        {
            // Havuz avlularının köprü ağızları: her biri kendi havuzuyla açılır.
            Rope(2, -PlazaX, -11.8f, -PlazaX, -7.6f);
            Rope(3, PlazaX, -11.8f, PlazaX, -7.6f);
            // Sağ kanadın ön, iç ve dış kenarı (arka kenarını arka bölümün ipi kapatır).
            Rope(4, PlazaX, WingFrontZ, WallX, WingFrontZ);
            Rope(4, PlazaX, WingFrontZ, PlazaX, TerraceZ);
            Rope(4, WallX, WingFrontZ, WallX, TerraceZ);
            // Arka bölüm: meydanın arka kenarı ve iki kanadın arkası.
            Rope(5, -PlazaX, 18.8f, PlazaX, 18.8f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Rope(5, sx * PlazaX, TerraceZ, sx * WallX, TerraceZ);
                Rope(5, sx * PlazaX, TerraceZ, sx * PlazaX, 18.8f);
                Rope(5, sx * WallX, TerraceZ, sx * WallX, BackZ);
            }

            Rope(5, -WallX, BackZ, WallX, BackZ);
        }

        private void Rope(int part, float x0, float z0, float x1, float z1)
        {
            Use("rope" + part, 100000);
            Vector3 from = new Vector3(x0, 0f, z0), to = new Vector3(x1, 0f, z1);
            float length = Vector3.Distance(from, to);
            int spans = Mathf.Max(1, Mathf.RoundToInt(length / 2.4f));
            // Zemin yüksekliği: meydanda döşeme, dışarıda ada zemini.
            float Ground(Vector3 at) => Mathf.Abs(at.x) <= PlazaX && at.z <= 19f ? FL : F;
            Vector3 Post(int i)
            {
                Vector3 at = Vector3.Lerp(from, to, i / (float)spans);
                at.y = Ground(at);
                return at;
            }

            for (int i = 0; i <= spans; i++)
            {
                Vector3 foot = Post(i);
                Box("Slate", foot + Vector3.up * 0.08f, new Vector3(0.44f, 0.16f, 0.44f));
                Beam("Yellow", foot, foot + Vector3.up * 1.05f, 0.22f);
                Ball("Red", foot + Vector3.up * 1.16f, 0.17f, i);
            }

            for (int i = 0; i < spans; i++)
            {
                Vector3 p = Post(i) + Vector3.up * 0.95f, q = Post(i + 1) + Vector3.up * 0.95f;
                const int parts = 8;
                Vector3 At(float t) => Vector3.Lerp(p, q, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.24f);
                for (int k = 0; k < parts; k++) Beam(k % 2 == 0 ? "Red" : "White", At(k / (float)parts), At((k + 1f) / parts), 0.12f);
            }

            Closed.Add((Plan(from), Plan(to), part));
        }

        private void GrandTags()
        {
            Tags.AddRange(new[]
            {
                ("Grand Oceanarium", 672f, 76f, 19.1f, 5), ("Swordfish Deep Ocean", 672f, 95f, 19.1f, 5), ("Sea Bass Cove", 310f, 259f, 11.2f, 1),
                ("Coral Reef Tank", 208f, 321f, 3.9f, 0), ("Tropical Lagoon", 342f, 322f, 3.3f, 7), ("Ray Touch Tank", 292f, 405f, -2.9f, 8),
                ("Deep Sea Abyss", 1027f, 257f, 11.3f, 4), ("Midnight Waters", 1011f, 330f, 3.1f, 11), ("The Trench", 1133f, 317f, 3.7f, 12),
                ("Night Waters", 1053f, 394f, -2.1f, 3), ("Jellyfish Sanctum", 1204f, 375f, -1.65f, 10), ("Coastal Pool", 1180f, 532f, Px(1180f, 640f).z, 9)
            });
        }
    }

    /// <summary>Büyük akvaryum taslağını sahnenin üstünde geçici nesnelerle kurup görüntüye basar; sahne kaydedilmez.</summary>
    public static class GrandAquariumPreview
    {
        private static readonly Vector3 Centre = new Vector3(14.5f, 0f, 62f);

        public static string Render(string folder)
        {
            var made = new List<Object>();
            var hidden = new List<Renderer>();
            var restore = new List<Action>();
            bool fog = RenderSettings.fog, async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            var log = "";
            try
            {
                UnityEditor.ShaderUtil.allowAsyncCompilation = false;
                RenderSettings.fog = false;
                BetterLight(restore);
                var harbor = new HarborPalette();
                var palette = new AquariumPalette(harbor);
                Shader lit = Shader.Find("Universal Render Pipeline/Lit"), unlit = Shader.Find("Universal Render Pipeline/Unlit");
                Shader sprite = Shader.Find("Sprites/Default");
                T Keep<T>(T o) where T : Object
                {
                    o.hideFlags = HideFlags.HideAndDontSave;
                    made.Add(o);
                    return o;
                }

                palette.Grand(Keep);

                Mesh Temp(Mesh mesh)
                {
                    mesh.hideFlags = HideFlags.HideAndDontSave;
                    made.Add(mesh);
                    return mesh;
                }

                GameObject Show(string name, Mesh mesh, Material[] materials, Vector3 at, Quaternion turn, float scale)
                {
                    var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
                    made.Add(go);
                    go.transform.SetPositionAndRotation(at, turn);
                    go.transform.localScale = Vector3.one * scale;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                    return go;
                }

                var art = new AquariumArt(palette);
                art.Begin();
                art.Grand();

                // Ziyaretçiler: sahnedeki misafirlerin kopyaları, duruş pozunda (gizlemeden önce kopyalanır).
                var mine = new HashSet<Renderer>();
                Transform crowd = null;
                foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
                    if (t.name == "Ziyaretciler" && t.gameObject.scene.IsValid()) crowd = t;
                for (int i = 0; crowd != null && i < art.People.Count; i++)
                {
                    var (at, yaw) = art.People[i];
                    GameObject person = Object.Instantiate(crowd.GetChild((i * 3 + i / 5) % crowd.childCount).gameObject);
                    Keep(person);
                    person.SetActive(true);
                    person.transform.SetPositionAndRotation(Centre + at, Quaternion.Euler(0f, yaw, 0f));
                    person.transform.localScale *= 1.32f;
                    mine.UnionWith(person.GetComponentsInChildren<Renderer>(true));
                    Animator animator = person.GetComponentInChildren<Animator>(true);
                    if (animator == null || animator.runtimeAnimatorController == null) continue;
                    AnimationClip idle = animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.Contains("Idle"));
                    if (idle != null) idle.SampleAnimation(animator.gameObject, 0.2f + i * 0.13f);
                }

                // Sahnedeki küçük her şey gizlenir; yalnız deniz kalır.
                float sea = 0f;
                var ocean3 = new List<Renderer>();
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || mine.Contains(r)) continue;
                    if (r.bounds.size.x >= 120f)
                    {
                        if (r.bounds.size.y < 3f) { sea = Mathf.Max(sea, r.bounds.max.y); ocean3.Add(r); }
                        continue;
                    }

                    r.enabled = false;
                    hidden.Add(r);
                }

                foreach (Renderer r in ocean3)
                    for (int i = -1; i <= 1; i++)
                    for (int j = 0; j <= 2; j++)
                    {
                        if (i == 0 && j == 0) continue;
                        var offset = new Vector3(r.bounds.size.x * 0.96f * i, -0.004f * (Mathf.Abs(i) + 3 * j), r.bounds.size.z * 0.96f * j);
                        GameObject more = Object.Instantiate(r.gameObject, r.transform.position + offset, r.transform.rotation);
                        more.transform.localScale = r.transform.lossyScale;
                        Keep(more);
                    }

                foreach (var (name, piece) in art.Groups.ToArray())
                {
                    if (piece.VertexCount == 0 || name.StartsWith("turtle") || name.StartsWith("roam")) continue;
                    Show(name, Temp(piece.ToMesh(name)), piece.Materials, Centre, Quaternion.identity, 1f);
                    log += name + ":" + piece.VertexCount + " ";
                }

                foreach (AquariumArt.Guest one in art.Customs)
                {
                    MeshKit piece = art.Group(one.group);
                    Show(one.group, Temp(piece.ToMesh(one.group)), piece.Materials, Centre + one.at, Quaternion.Euler(one.pitch, one.yaw, 0f), one.scale);
                }

                foreach (AquariumArt.Roamer shoal in art.Roamers)
                {
                    MeshKit piece = art.Group(shoal.group);
                    Show(shoal.group, Temp(piece.ToMesh(shoal.group)), piece.Materials, Centre + shoal.at, Quaternion.Euler(0f, shoal.axis, 0f), 1f);
                }

                // Kaplamalar.
                Texture2D Paint(int w, int h, bool repeat, Func<float, float, Color> pixel)
                {
                    var tex = Keep(new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, anisoLevel = 4 });
                    var pixels = new Color[w * h];
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        pixels[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
                    tex.SetPixels(pixels);
                    tex.Apply();
                    return tex;
                }

                Color Blend(float t, params Color[] stops)
                {
                    float at = Mathf.Clamp01(t) * (stops.Length - 1);
                    int i = Mathf.Min((int)at, stops.Length - 2);
                    return Color.Lerp(stops[i], stops[i + 1], at - i);
                }

                var seeds = new System.Random(5);
                var points = new Vector2[36];
                for (int i = 0; i < points.Length; i++)
                    points[i] = new Vector2((i % 6 + (float)seeds.NextDouble()) / 6f, (i / 6 + (float)seeds.NextDouble()) / 6f);
                Texture2D caustic = Paint(256, 256, true, (u, v) =>
                {
                    float wu = u + Mathf.Sin(v * Mathf.PI * 4f) * 0.018f, wv = v + Mathf.Sin(u * Mathf.PI * 6f) * 0.018f;
                    float first = 9f, second = 9f;
                    foreach (Vector2 p in points)
                    {
                        float dx = Mathf.Abs(wu - p.x), dy = Mathf.Abs(wv - p.y);
                        dx = Mathf.Min(dx, Mathf.Abs(1f - dx));
                        dy = Mathf.Min(dy, Mathf.Abs(1f - dy));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < first) { second = first; first = d; }
                        else if (d < second) second = d;
                    }

                    float line = 1f - Mathf.Clamp01((second - first) / 0.045f);
                    return new Color(1f, 1f, 1f, line * line);
                });
                Texture2D shine = Paint(128, 128, true, (u, v) =>
                {
                    float t = Mathf.Repeat(u + v * 0.55f, 1f);
                    float a = Mathf.Max(0f, 1f - Mathf.Abs(t - 0.22f) / 0.07f) * 0.9f + Mathf.Max(0f, 1f - Mathf.Abs(t - 0.36f) / 0.025f) * 0.7f;
                    return new Color(1f, 1f, 1f, a);
                });
                Texture2D beam = Paint(32, 64, false, (u, v) => new Color(1f, 1f, 1f, Mathf.Sin(u * Mathf.PI) * v * v));
                Texture2D ocean = Paint(8, 128, false, (u, v) => Blend(v, new Color(0.80f, 0.88f, 0.86f), new Color(0.63f, 0.79f, 0.85f), new Color(0.50f, 0.68f, 0.81f), new Color(0.40f, 0.58f, 0.76f)));
                Texture2D tank = Paint(8, 64, false, (u, v) => Blend(v, new Color(0.60f, 0.92f, 0.90f), new Color(0.24f, 0.74f, 0.90f), new Color(0.12f, 0.52f, 0.86f)));
                Texture2D night = Paint(8, 64, false, (u, v) => Blend(v, new Color(0.10f, 0.30f, 0.58f), new Color(0.05f, 0.13f, 0.36f), new Color(0.03f, 0.06f, 0.20f)));
                Texture2D jelly = Paint(64, 64, false, (u, v) =>
                    Color.Lerp(new Color(0.05f, 0.10f, 0.45f), new Color(0.25f, 0.62f, 1f), Mathf.Max(0f, 1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.45f)) * 1.7f)));
                Texture2D shallow = Paint(512, 512, false, (u, v) =>
                {
                    float du = u * 2f - 1f, dv = v * 2f - 1f;
                    float r = Mathf.Sqrt(du * du + dv * dv) + (Mathf.PerlinNoise(u * 14f, v * 14f) - 0.5f) * 0.07f;
                    float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, r));
                    var c = Color.Lerp(new Color(0.46f, 0.93f, 0.86f), new Color(0.10f, 0.66f, 0.84f), Mathf.InverseLerp(0.74f, 0.96f, r));
                    c.a = fade * 0.88f;
                    float foam = Mathf.Max(Mathf.Max(0f, 1f - Mathf.Abs(r - 0.755f) / 0.018f), Mathf.Max(0f, 1f - Mathf.Abs(r - 0.815f) / 0.007f) * 0.6f);
                    return Color.Lerp(c, new Color(1f, 1f, 1f, 1f), foam);
                });

                var kinds = new Dictionary<string, Material>();
                void Opaque(string kind, Texture2D tex) => kinds[kind] = Keep(new Material(unlit) { mainTexture = tex });
                void Over(string kind, Texture2D tex, Color tint, int order) =>
                    kinds[kind] = Keep(new Material(sprite) { mainTexture = tex, color = tint, renderQueue = 3000 + order });
                Opaque("ocean", ocean);
                Opaque("oceanSide", ocean);
                Opaque("tank", tank);
                Opaque("night", night);
                Texture2D pale = Paint(8, 64, false, (u, v) => Blend(v, new Color(0.83f, 0.87f, 0.80f), new Color(0.72f, 0.80f, 0.78f), new Color(0.64f, 0.74f, 0.76f)));
                Opaque("pale", pale);
                Texture2D plain = Paint(4, 4, false, (u, v) => Color.white);
                Over("lagoon", plain, new Color(0.36f, 0.80f, 0.80f, 0.62f), -20);
                Over("lagoonFar", plain, new Color(0.16f, 0.66f, 0.80f, 0.45f), -21);
                Over("foam", plain, new Color(1f, 1f, 1f, 0.75f), -19);
                Opaque("jelly", jelly);
                Over("caustic", caustic, new Color(1f, 1f, 0.92f, 0.24f), 1);
                Over("surface", caustic, new Color(0.85f, 0.98f, 1f, 0.09f), 40);
                Over("glint", caustic, new Color(0.45f, 0.75f, 1f, 0.10f), 40);
                Over("shine", shine, new Color(1f, 1f, 1f, 0.10f), 60);
                Over("ripple", caustic, new Color(0.9f, 1f, 1f, 0.11f), 1);
                Over("haze", Paint(4, 4, false, (u, v) => Color.white), new Color(0.62f, 0.76f, 0.84f, 0.09f), 5);
                Over("ray", beam, new Color(0.90f, 1f, 1f, 0.14f), 2);
                Over("shallow", shallow, Color.white, -20);

                void Card(AquariumArt.Panel panel, Vector3 origin)
                {
                    var mesh = Temp(new Mesh { name = panel.kind });
                    mesh.vertices = new[] { panel.a, panel.b, panel.c, panel.d };
                    mesh.uv = new[] { Vector2.zero, new Vector2(panel.tile.x, 0f), panel.tile, new Vector2(0f, panel.tile.y) };
                    mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                    mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
                    mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                    mesh.RecalculateBounds();
                    GameObject go = Show(panel.kind, mesh, new[] { kinds[panel.kind] }, origin, Quaternion.identity, 1f);
                    go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                foreach (AquariumArt.Panel panel in art.Panels) Card(panel, Centre);
                // Ada: görseldeki kıyı çizgisi, çevresinde sığ su ve köpük; iki yanda ve önde çimen.
                var land = new MeshKit();
                var heart = new Vector3(Centre.x, 0f, Centre.z + 6f);
                Vector3[] coast = art.Coast.Select(p => new Vector3(Centre.x + p.x, 0f, Centre.z + p.z)).ToArray();
                float shore = sea + 0.03f, sand = AquariumArt.F - 0.02f;
                Vector3 Ring(int i, float k, float y) => new Vector3(heart.x + (coast[i].x - heart.x) * k, y, heart.z + (coast[i].z - heart.z) * k);
                for (int i = 0; i < coast.Length; i++)
                {
                    int j = (i + 1) % coast.Length;
                    land.Sheet(harbor.Sand, heart + Vector3.up * sand, Ring(j, 1f, sand), Ring(i, 1f, sand));
                    land.Sheet(harbor.Sand, Ring(i, 1f, sand), Ring(j, 1f, sand), Ring(j, 1.025f, sea - 0.4f));
                    land.Sheet(harbor.Sand, Ring(i, 1f, sand), Ring(j, 1.025f, sea - 0.4f), Ring(i, 1.025f, sea - 0.4f));
                    foreach (var (kind, from, to, lift) in new[] { ("lagoonFar", 1.08f, 1.17f, 0f), ("lagoon", 1.0f, 1.08f, 0.005f), ("foam", 1.018f, 1.026f, 0.015f), ("foam", 1.074f, 1.079f, 0.015f) })
                        Card(new AquariumArt.Panel
                        {
                            kind = kind, tile = Vector2.one,
                            a = Ring(i, from, shore + lift), b = Ring(j, from, shore + lift), c = Ring(j, to, shore + lift), d = Ring(i, to, shore + lift)
                        }, Vector3.zero);
                }

                foreach (Vector3[] lawn in art.Lawns)
                {
                    Vector3 mid = Vector3.zero;
                    foreach (Vector3 p in lawn) mid += p / lawn.Length;
                    Vector3 Up(Vector3 p) => new Vector3(Centre.x + p.x, AquariumArt.F + 0.012f, Centre.z + p.z);
                    for (int i = 0; i < lawn.Length; i++) land.Sheet(harbor.Grass, Up(mid), Up(lawn[(i + 1) % lawn.Length]), Up(lawn[i]));
                }

                Show("Ada", Temp(land.ToMesh("Ada")), land.Materials, Vector3.zero, Quaternion.identity, 1f);

                // Balıklar: oyundaki gerçek modeller.
                var fishPaint = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(HarborAssets.Root + "/Materials/DeepFishPaint.mat");
                var fishGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(HarborAssets.Root + "/Materials/DeepFishGlow.mat");
                var models = new Dictionary<SpeciesId, (Mesh mesh, Material[] materials, float scale)>();
                (Mesh, Material[], float) Model(SpeciesId id)
                {
                    if (models.TryGetValue(id, out var ready)) return ready;
                    var lengths = AquariumArt.GuestLengths;
                    if (lengths.TryGetValue(id, out float length))
                    {
                        Mesh deep = Temp(DeepFishArt.Build(id.ToString()));
                        Vector3 size = deep.bounds.size;
                        float span = id == SpeciesId.SpiderCrab || id == SpeciesId.DumboOctopus ? Mathf.Max(size.x, size.z) : size.z;
                        ready = (deep, new[] { fishPaint, fishGlow, palette["Glass"] }.Take(deep.subMeshCount).ToArray(), length / span);
                    }
                    else if (id == SpeciesId.Tuna || id == SpeciesId.Shark || id == SpeciesId.Ray)
                    {
                        AquariumArt.BigMesh big = id == SpeciesId.Tuna ? AquariumArt.LoadBig("Fish1", 1.6f, "AquariumBig_Tuna")
                            : id == SpeciesId.Shark ? AquariumArt.LoadBig("Shark", 4.4f, "AquariumBig_Shark")
                            : AquariumArt.LoadBig("Manta ray", 3.8f, "AquariumBig_Ray");
                        ready = (Temp(big.mesh), big.materials, 1f);
                    }
                    else
                    {
                        var one = new AquariumArt(palette);
                        one.Begin();
                        one.Species((int)id, out _, out _, out _);
                        ready = (Temp(one.Kit.ToMesh(id.ToString())), one.Kit.Materials, 1f);
                    }

                    models[id] = ready;
                    return ready;
                }

                var seen = new HashSet<SpeciesId>();
                foreach (AquariumArt.Guest guest in art.Guests.Concat(art.Statues))
                {
                    var (mesh, materials, baseScale) = Model(guest.id);
                    float scale = baseScale * guest.scale;
                    Quaternion turn = Quaternion.Euler(guest.pitch, guest.yaw, 0f);
                    Show(guest.id.ToString(), mesh, materials, Centre + guest.at - turn * (mesh.bounds.center * scale), turn, scale);
                    seen.Add(guest.id);
                }

                seen.UnionWith(art.Drawn);
                log += "tur=" + seen.Count + "/" + FishSpecies.Count + " kisi=" + art.People.Count + " deniz=" + sea.ToString("0.00") + " ";

                string narrow = "";
                float least = 999f;
                for (int i = 0; i < art.Footprints.Count; i++)
                for (int j = i + 1; j < art.Footprints.Count; j++)
                {
                    var (first, a1, y1, _) = art.Footprints[i];
                    var (second, b1, y2, _) = art.Footprints[j];
                    if (Mathf.Abs(y1 - y2) > 1f) continue;
                    float gx = Mathf.Max(0f, Mathf.Max(a1.xMin - b1.xMax, b1.xMin - a1.xMax)), gz = Mathf.Max(0f, Mathf.Max(a1.yMin - b1.yMax, b1.yMin - a1.yMax));
                    float gap = Mathf.Sqrt(gx * gx + gz * gz);
                    if (gap >= least) continue;
                    least = gap;
                    narrow = first + "-" + second;
                }

                log += "en_dar_aralik=" + least.ToString("0.0") + " (" + narrow + ") ";

                // Kamera: oyundaki kamera gibi, ek görüntü efekti yok.
                var camGo = Keep(new GameObject("TmpCam"));
                var cam = camGo.AddComponent<Camera>();
                cam.CopyFrom(Camera.main);
                cam.enabled = false;
                cam.nearClipPlane = 0.3f;
                // Referansta ufuk kadrajın üstündedir: adanın denizi bitince de deniz rengi görünsün.
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.04f, 0.40f, 0.58f);
                cam.farClipPlane = 500f;
                var extra = cam.GetUniversalAdditionalCameraData();
                extra.renderPostProcessing = false;
                extra.renderShadows = true;
                extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

                // Tabelalar: koyu kutu üstünde beyaz yazı, kameraya dönük.
                var tags = new List<Transform>();
                Material slab = Keep(new Material(unlit) { color = new Color(0.09f, 0.17f, 0.26f) });
                var plate = new MeshKit();
                plate.Box(slab, Vector3.zero, Vector3.one);
                Mesh box = Temp(plate.ToMesh("Levha"));
                var tilt = Quaternion.Euler(AquariumArt.RefTilt, 0f, 0f);
                Vector3 eye = Centre + new Vector3(0f, AquariumArt.FL + AquariumArt.RefHeight, -AquariumArt.RefBack);
                const float near = 14f, small = near * 16f / AquariumArt.RefFocal / 1.14f;
                foreach (var (text, u, v, _, _) in art.Tags)
                {
                    var go = Keep(new GameObject("Tabela"));
                    go.transform.position = eye + tilt * new Vector3((u - AquariumArt.RefU) / AquariumArt.RefFocal, (AquariumArt.RefV - v) / AquariumArt.RefFocal, 1f) * near;
                    var label = go.AddComponent<TextMeshPro>();
                    label.font = HarborAssets.Font();
                    label.text = text;
                    label.color = Color.white;
                    label.alignment = TextAlignmentOptions.Center;
                    label.fontSize = 8.6f;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.rectTransform.sizeDelta = new Vector2(20f, 1.4f);
                    label.ForceMeshUpdate();
                    float wide = label.preferredWidth + 0.6f;
                    go.transform.localScale = Vector3.one * small;
                    GameObject back = Show("TabelaZemin", box, plate.Materials, go.transform.position, Quaternion.identity, 1f);
                    back.transform.localScale = new Vector3(wide * small, 1.14f * small, 0.001f);
                    back.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    tags.Add(go.transform);
                    tags.Add(back.transform);
                }

                void Shot(string name, Vector3 focus, float pitch, float yaw, float distance, float fov, int w, int h)
                {
                    var turn = Quaternion.Euler(pitch, yaw, 0f);
                    cam.fieldOfView = fov;
                    cam.transform.SetPositionAndRotation(focus - turn * Vector3.forward * distance, turn);
                    for (int i = 0; i < tags.Count; i += 2)
                    {
                        tags[i].rotation = tags[i + 1].rotation = turn;
                        tags[i + 1].position = tags[i].position + turn * Vector3.forward * 0.02f;
                    }

                    var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                    cam.targetTexture = rt;
                    cam.aspect = w / (float)h;
                    cam.Render();
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    rt.Release();
                    Object.DestroyImmediate(rt);
                    File.WriteAllBytes(Path.Combine(folder, name), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }

                // Referans görselin kamerası.
                float fov = 2f * Mathf.Atan(AquariumArt.RefV / AquariumArt.RefFocal) * Mathf.Rad2Deg;
                Shot("ref_cekim.png", eye + tilt * Vector3.forward * 40f, AquariumArt.RefTilt, 0f, 40f, fov, 2688, 1512);
            }
            finally
            {
                foreach (Object o in made)
                    if (o != null) Object.DestroyImmediate(o);
                foreach (Renderer r in hidden)
                    if (r != null) r.enabled = true;
                for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
                RenderSettings.fog = fog;
                UnityEditor.ShaderUtil.allowAsyncCompilation = async;
            }

            return log;
        }

        /// <summary>Yalnız görüntü süresince: yumuşak ve uzağa düşen güneş gölgesi. Sonunda geri alınır.</summary>
        private static void BetterLight(List<Action> restore)
        {
            void Set(Object target, string path, Action<UnityEditor.SerializedProperty> write, Func<UnityEditor.SerializedProperty, Action<UnityEditor.SerializedProperty>> remember)
            {
                var so = new UnityEditor.SerializedObject(target);
                UnityEditor.SerializedProperty p = so.FindProperty(path);
                if (p == null) return;
                Action<UnityEditor.SerializedProperty> back = remember(p);
                write(p);
                so.ApplyModifiedPropertiesWithoutUndo();
                restore.Add(() =>
                {
                    var again = new UnityEditor.SerializedObject(target);
                    back(again.FindProperty(path));
                    again.ApplyModifiedPropertiesWithoutUndo();
                    UnityEditor.EditorUtility.ClearDirty(target);
                });
            }

            void Number(Object target, string path, float value) => Set(target, path, p =>
            {
                if (p.propertyType == UnityEditor.SerializedPropertyType.Float) p.floatValue = value;
                else if (p.propertyType == UnityEditor.SerializedPropertyType.Boolean) p.boolValue = value > 0f;
                else p.intValue = (int)value;
            }, p =>
            {
                if (p.propertyType == UnityEditor.SerializedPropertyType.Float) { float old = p.floatValue; return q => q.floatValue = old; }
                if (p.propertyType == UnityEditor.SerializedPropertyType.Boolean) { bool old = p.boolValue; return q => q.boolValue = old; }
                int was = p.intValue;
                return q => q.intValue = was;
            });

            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                Number(pipeline, "m_ShadowDistance", 210f);
                Number(pipeline, "m_SoftShadowsSupported", 1f);
                Number(pipeline, "m_MainLightShadowmapResolution", 4096f);
                Number(pipeline, "m_ShadowCascadeCount", 4f);
            }

        }
    }
}
