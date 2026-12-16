using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Akvaryumun gece ışıkları (içten aydınlanan turkuaz tanklar, sıcak ampul dizileri ve fenerler, merdiven şeritleri,
    /// mercan ışıltısı) ve akvaryumdan görünen gece göğü: ay, yıldızlar ve suda yakamoz. Işıkların hepsi toplamalı lekelerdir;
    /// gerçek ışık yoktur, gündüz görünmezler. Her tankın ışığı tankın, havuzunki havuzun altındadır: alınmadan yanmaz.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Color Aqua = new Color(0.22f, 0.86f, 1f);
        private static readonly Color WarmPool = new Color(1f, 0.76f, 0.46f);
        private static readonly Color Violet = new Color(0.62f, 0.45f, 1f);
        private static readonly Color Pink = new Color(1f, 0.42f, 0.72f);

        private Material glowWater;
        private Material glowLift;

        /// <summary>Bir nesnenin altındaki gece ışıkları: beş lekenin her biri ayrı mesh.</summary>
        private sealed class NightSet
        {
            public readonly GlowKit Halo = new GlowKit();
            public readonly GlowKit Ground = new GlowKit();
            public readonly GlowKit Soft = new GlowKit();
            /// <summary>Altındaki rengi parlatan dikdörtgenler (tank camı).</summary>
            public readonly GlowKit Lift = new GlowKit();
            /// <summary>Eklemeli dikdörtgenler (ışıklı su, led şeritleri).</summary>
            public readonly GlowKit Water = new GlowKit();

            public static void Upright(GlowKit kit, float x0, float x1, float y0, float y1, float z, Color color) =>
                kit.Rect(new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), color);

            public static void Flat(GlowKit kit, float x0, float x1, float z0, float z1, float y, Color color) =>
                kit.Rect(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), color);

            /// <summary>Kameraya bakan ince ışık çubuğu ve üstten görünen yüzü.</summary>
            public void Strip(float x0, float x1, float y, float z, float thick, Color color)
            {
                Upright(Water, x0, x1, y - thick, y + thick, z, color);
                Flat(Water, x0, x1, z - thick, z + thick, y + thick * 0.5f, color);
            }
        }

        private void PlaceNight(string name, Transform parent, NightSet set)
        {
            Place(name + "Parilti", set.Halo, glowHalo);
            Place(name + "Zemin", set.Ground, glowGround);
            Place(name + "Yumusak", set.Soft, glowSoft);
            Place(name + "Cam", set.Lift, glowLift);
            Place(name + "Su", set.Water, glowWater);

            void Place(string part, GlowKit kit, Material material)
            {
                if (kit.Empty) return;
                GameObject go = Instance(part, parent, kit.Save(part), new[] { material }, Vector3.zero, false);
                go.GetComponent<MeshRenderer>().receiveShadows = false;
            }
        }

        private void AquariumNightMaterials()
        {
            NightMaterials();
            if (glowWater != null) return;
            glowWater = Box(HarborAssets.Glow("GlowWater", false, BlendMode.One));
            glowLift = Box(HarborAssets.Glow("GlowLift", false, BlendMode.DstColor));

            static Material Box(Material material)
            {
                material.SetFloat("_Box", 1f);
                UnityEditor.EditorUtility.SetDirty(material);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(material);
                return material;
            }
        }

        /// <summary>İçten aydınlanan tank: baseAt tankın taban ortası, floorY önündeki zemin (ikisi de ebeveyne göre).</summary>
        private static void TankGlow(NightSet set, Vector3 baseAt, float w, float h, float d, float floorY)
        {
            float x0 = baseAt.x - w * 0.5f, x1 = baseAt.x + w * 0.5f;
            float y0 = baseAt.y + 0.02f, top = baseAt.y + h;
            float front = baseAt.z - d * 0.5f - 0.04f, back = baseAt.z + d * 0.5f + 0.02f;
            Color wash = Color.Lerp(Aqua, Color.white, 0.45f);
            var lid = new Color(0.72f, 1f, 1f);

            // Camdan görünen her şey parlar (balıklar, kum, mercan), üstüne hafif ışıklı su. Fazlası balıkları yutar.
            NightSet.Upright(set.Lift, x0, x1, y0, top, front, wash * 1.75f);
            NightSet.Upright(set.Water, x0, x1, y0, top, front - 0.01f, new Color(0.0f, 0.10f, 0.15f));
            NightSet.Upright(set.Water, x0, x1, y0, top, back, new Color(0.01f, 0.22f, 0.32f));
            NightSet.Flat(set.Water, x0, x1, baseAt.z - d * 0.5f, baseAt.z + d * 0.5f, top + 0.015f, Aqua * 0.22f);

            // Kapaktaki led çerçevesi ve tabandaki şerit.
            set.Strip(x0, x1, top - 0.05f, front - 0.02f, 0.06f, lid * 1.35f);
            set.Strip(x0, x1, top - 0.05f, back, 0.05f, lid * 0.9f);
            foreach (float x in new[] { x0, x1 })
                NightSet.Flat(set.Water, x - 0.06f, x + 0.06f, baseAt.z - d * 0.5f, baseAt.z + d * 0.5f, top + 0.02f, lid * 0.9f);
            set.Strip(x0, x1, baseAt.y + 0.04f, front - 0.02f, 0.035f, Aqua * 0.9f);

            // Tankın çevresine taşan ışık.
            foreach (float k in new[] { -0.28f, 0.28f })
                set.Halo.Halo(new Vector3(baseAt.x + w * k, baseAt.y + h * 0.65f, front), w * 0.55f, Aqua * 0.2f, 0.5f);

            // Öndeki zemine vuran turkuaz.
            var spill = new Vector3(baseAt.x, floorY, baseAt.z - d * 0.5f - 0.85f);
            set.Ground.Pool(spill, w * 0.9f, 1.8f, Color.Lerp(Aqua, Color.white, 0.2f) * 0.95f);
            set.Soft.Pool(spill + Vector3.up * 0.004f, w * 0.8f, 1.5f, Aqua * 0.24f);
        }

        /// <summary>
        /// Akvaryumun gece ışıkları: her tank içten parlar (ışığı kendi kökündedir); fenerler, ampul dizileri ve fıskiye
        /// ışığı kendi bölümünün kabuğundadır, o bölümle birlikte gelir.
        /// </summary>
        private void GrandLights(Transform[] shells, Transform[] tanks, AquariumArt art, Dictionary<string, Bounds> bounds)
        {
            AquariumNightMaterials();
            var sets = new NightSet[shells.Length];
            var kits = new MeshKit[shells.Length];
            for (int i = 0; i < shells.Length; i++)
            {
                sets[i] = new NightSet();
                kits[i] = new MeshKit();
            }

            // Çizilen ışığın bölümü.
            NightSet set = sets[0];
            MeshKit kit = kits[0];
            void Into(int room)
            {
                set = sets[room];
                kit = kits[room];
            }
            const float fl = AquariumArt.FL, f = AquariumArt.F;
            Material bulb = bulbs[0];
            var core = new Color(1f, 0.9f, 0.62f);

            void Glint(Vector3 at, float radius)
            {
                set.Halo.Halo(at, radius, Warm * 0.7f, 0.25f);
                set.Halo.Halo(at, radius * 0.34f, core * 0.9f, 0.3f);
            }

            void Lights(Vector3 from, Vector3 to, float sag)
            {
                int count = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / 0.62f));
                Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);
                for (int i = 0; i < count; i++) kit.Beam(p.WoodDark, At(i / (float)count), At((i + 1) / (float)count), 0.025f);
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = At((i + 0.5f) / count) + Vector3.down * 0.09f;
                    kit.Ball(bulb, at, new Vector3(0.085f, 0.1f, 0.085f));
                    Glint(at, 0.36f);
                }
            }

            // Fener: ahşap kapak, ışıklı cam, sıcak hale ve altına vuran ışık.
            void Lantern(Vector3 at, float floorY, float pool = 3f)
            {
                kit.Box(bulb, at, new Vector3(0.25f, 0.32f, 0.25f));
                kit.Box(p.WoodDark, at + Vector3.up * 0.2f, new Vector3(0.36f, 0.08f, 0.36f));
                kit.Box(p.WoodDark, at + Vector3.down * 0.19f, new Vector3(0.3f, 0.06f, 0.3f));
                set.Halo.Halo(at, 1.15f, Warm * 0.55f, 0.6f);
                set.Halo.Halo(at, 0.4f, core * 0.85f, 0.7f);
                var below = new Vector3(at.x, floorY, at.z);
                set.Ground.Pool(below, pool, pool, WarmPool);
                set.Soft.Pool(below + Vector3.up * 0.004f, pool * 0.6f, pool * 0.6f, Warm * 0.2f);
            }

            foreach (float sx in new[] { -1f, 1f })
            {
                int wing = sx < 0f ? 1 : 3;
                // Ön duvarın üstünde fenerler ve kapıya uzanan ampul dizisi.
                Into(0);
                foreach (float x in new[] { 6.5f, 14.4f, 22f, 29.5f }) Lantern(new Vector3(sx * x, f + 2.0f, -17.6f), f + 0.03f);
                Lights(new Vector3(sx * 4f, fl + 4.4f, -17f), new Vector3(sx * 14.4f, f + 1.9f, -17.6f), 0.7f);
                // Meydanın iki yanı.
                foreach (float z in new[] { -13f, -4f, 7f })
                    set.Ground.Pool(new Vector3(sx * 9.5f, fl + 0.02f, z), 4.6f, 4.6f, WarmPool * 0.7f);
                // Kanat korkuluklarında ve duvar diplerinde fenerler.
                Into(wing);
                foreach (float x in new[] { 16f, 22f, 28.6f }) Lantern(new Vector3(sx * x, fl + 3.05f, -3.45f), fl + 1.72f, 2.6f);
                Lantern(new Vector3(sx * 14.55f, fl + 3.08f, 7f), fl + 1.72f, 2.6f);
                Lantern(new Vector3(sx * 14.55f, fl + 3.08f, 13f), fl + 1.72f, 2.6f);
                Lights(new Vector3(sx * 29f, fl + 6.6f, -3.4f), new Vector3(sx * 29f, fl + 6.6f, 14.8f), 0.9f);
                // Teras korkuluğu.
                Into(4);
                Lantern(new Vector3(sx * 24f, fl + 8.9f, 14.0f), fl + 7.52f, 2.6f);
            }

            // Fıskiyeli havuz: turkuaz ışık.
            Into(0);
            set.Halo.Halo(new Vector3(0f, fl + 2.6f, -0.5f), 4f, Aqua * 0.22f, 0.8f);
            NightSet.Flat(set.Water, -4.4f, 4.4f, -4.9f, 3.9f, fl + 0.69f, Aqua * 0.2f);
            set.Ground.Pool(new Vector3(0f, fl + 0.02f, -8.4f), 8f, 3f, Color.Lerp(Aqua, Color.white, 0.3f) * 0.7f);

            for (int i = 0; i < shells.Length; i++)
            {
                if (kits[i].VertexCount > 0) Part("AkvaryumAmpulleri" + i, shells[i], kits[i], default, false, "AqGGarland" + i);
                PlaceNight("AkvaryumSalonIsik" + i, shells[i], sets[i]);
            }

            // Dev tankın camı içten parlar.
            var ocean = new NightSet();
            TankGlow(ocean, new Vector3(0f, fl + 1.9f, 26.55f), 28.8f, 10.2f, 14.9f, fl + 1.94f);
            PlaceNight("AkvaryumOkyanusIsik", tanks[Aquarium.OceanSpot], ocean);

            // Camlı tanklar: taban ve ölçüler çizimden.
            var spots = new Dictionary<string, int>
            {
                { "151", 0 }, { "141", 1 }, { "211", 3 }, { "181", 4 }, { "155", 6 }, { "161", 7 }, { "171", 8 }, { "jelly", 10 },
                { "191", 11 }, { "201", 12 }
            };
            foreach (var (name, rect, level, _) in art.Footprints)
            {
                if (!spots.TryGetValue(name, out int spot)) continue;
                float tall = art.TankHeights[name];
                var glow = new NightSet();
                TankGlow(glow, new Vector3(rect.center.x, level + 0.5f, rect.center.y), rect.width, Mathf.Max(0.8f, tall - 0.5f), rect.height, level + 0.02f);
                PlaceNight("AkvaryumTankIsik" + spot, tanks[spot], glow);
            }

            // Havuzlar: suyun üstünde hafif ışık.
            foreach (int spot in new[] { 2, 9 })
            {
                Bounds water = bounds["s" + spot];
                var glow = new NightSet();
                glow.Ground.Pool(new Vector3(water.center.x, AquariumArt.F + 0.4f, water.center.z), 7f, 7f, Aqua * 0.55f);
                glow.Halo.Halo(water.center + Vector3.up * 0.8f, 2.6f, Aqua * 0.18f, 0.6f);
                PlaceNight("AkvaryumHavuzIsik" + spot, tanks[spot], glow);
            }
        }

        /// <summary>
        /// Salondan bakınca ufukta görünen gece göğü: koyu gök perdesi, yıldızlar, ay ve suda ayın yakamozu.
        /// Parçalar birim ölçüdedir; NightSky kameraya göre yerleştirip ölçekler.
        /// </summary>
        private void BuildNightSky(Transform parent)
        {
            NightMaterials();
            Transform root = Empty("GeceGogu", parent).transform;

            Material skyMaterial = HarborAssets.Plain("NightSky", "Tidebound/NightSky");
            Material gladeMaterial = HarborAssets.Plain("Moonglade", "Tidebound/Moonglade");
            Material moonMaterial = HarborAssets.Unlit("MoonDisc", new Color(1f, 0.96f, 0.86f));
            Material seaMoonMaterial = HarborAssets.Unlit("MoonCrater", new Color(0.90f, 0.86f, 0.79f));

            // Gök perdesi: x -1..1, y -0.12..1.
            Mesh curtain = HarborAssets.Fill("NightSkyCurtain", m =>
            {
                m.SetVertices(new List<Vector3> { new Vector3(-1f, -0.12f, 0f), new Vector3(-1f, 1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(1f, -0.12f, 0f) });
                m.SetUVs(0, new List<Vector2> { new Vector2(0f, -0.12f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -0.12f) });
                m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                m.RecalculateBounds();
            });
            Transform sky = Instance("Gok", root, curtain, new[] { skyMaterial }, Vector3.zero, false).transform;

            var stars = new GlowKit();
            var rnd = new System.Random(27);
            for (int i = 0; i < 130; i++)
            {
                var at = new Vector3((float)rnd.NextDouble() * 2f - 1f, 0.12f + (float)rnd.NextDouble() * 0.86f, -0.05f);
                float size = i % 11 == 0 ? 0.2f : 0.08f + (float)rnd.NextDouble() * 0.05f;
                stars.Halo(at, size, new Color(0.85f, 0.92f, 1f) * (0.55f + (float)rnd.NextDouble() * 0.45f), 0.1f);
            }

            Transform starField = Instance("Yildizlar", root, stars.Save("NightStars"), new[] { glowHalo }, Vector3.zero, false).transform;

            // Ay: kameraya (-z) bakan, çapı 1 olan yuvarlak bir disk ve üstünde kraterleri.
            Transform moon = Empty("Ay", root).transform;

            void Disc(string name, Material material, Vector2 at, float radius, float z)
            {
                const int sides = 40;
                Mesh mesh = HarborAssets.Fill("Night" + name, m =>
                {
                    var points = new List<Vector3> { new Vector3(at.x, at.y, z) };
                    var triangles = new List<int>();
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i / (float)sides * Mathf.PI * 2f;
                        points.Add(new Vector3(at.x + Mathf.Cos(a) * radius, at.y + Mathf.Sin(a) * radius, z));
                        triangles.AddRange(new[] { 0, 1 + (i + 1) % sides, 1 + i });
                    }

                    m.SetVertices(points);
                    m.SetTriangles(triangles, 0);
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                });
                Instance(name, moon, mesh, new[] { material }, Vector3.zero, false);
            }

            Disc("AyDiski", moonMaterial, Vector2.zero, 0.5f, 0f);
            Disc("AyKrater1", seaMoonMaterial, new Vector2(-0.16f, 0.13f), 0.13f, -0.002f);
            Disc("AyKrater2", seaMoonMaterial, new Vector2(0.18f, -0.09f), 0.085f, -0.003f);
            Disc("AyKrater3", seaMoonMaterial, new Vector2(-0.04f, -0.25f), 0.06f, -0.004f);
            Disc("AyKrater4", seaMoonMaterial, new Vector2(0.11f, 0.24f), 0.045f, -0.005f);

            var halo = new GlowKit();
            halo.Halo(Vector3.zero, 3.2f, new Color(0.55f, 0.68f, 1f) * 0.45f, -0.3f);
            halo.Halo(Vector3.zero, 1.7f, new Color(0.9f, 0.93f, 1f) * 0.5f, -0.2f);
            Transform ring = Instance("AyHalesi", root, halo.Save("NightMoonHalo"), new[] { glowHalo }, Vector3.zero, false).transform;

            // Yakamoz: ayın altından kıyıya uzanan su şeridi (x -0.5..0.5, z -1..0).
            Mesh path = HarborAssets.Fill("Moonglade", m =>
            {
                m.SetVertices(new List<Vector3> { new Vector3(-0.5f, 0f, -1f), new Vector3(-0.2f, 0f, 0f), new Vector3(0.2f, 0f, 0f), new Vector3(0.5f, 0f, -1f) });
                m.SetUVs(0, new List<Vector2> { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f) });
                m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                m.RecalculateBounds();
            });
            Transform glade = Instance("Yakamoz", root, path, new[] { gladeMaterial }, Vector3.zero, false).transform;

            var night = root.gameObject.AddComponent<NightSky>();
            Set(night, "rig", cameraRig);
            Set(night, "cycle", cycle);
            Set(night, "sky", sky);
            Set(night, "stars", starField);
            Set(night, "moon", moon);
            Set(night, "halo", ring);
            Set(night, "glade", glade);
            // Perde adanın kuzey kıyısından daha yakına gelmez.
            Set(night, "nearestZ", HorizonCenter.y + HorizonRadius.y * 1.19f + 3f);

            foreach (Transform part in new[] { sky, starField, moon, ring, glade }) part.gameObject.SetActive(false);
        }
    }
}
