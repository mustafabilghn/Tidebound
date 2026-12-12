using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Akvaryumun gece ışıkları (içten aydınlanan turkuaz tanklar, sıcak ampul dizileri ve fenerler, merdiven şeritleri,
    /// mercan ışıltısı) ve salondan görünen gece göğü: ay, yıldızlar ve suda yakamoz. Işıkların hepsi toplamalı lekelerdir;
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

        /// <summary>Büyük havuz (havuz evresinin yerel ekseninde): üç bölmeli ışık, tavan ledleri.</summary>
        private void PoolGlow(Transform pool)
        {
            AquariumNightMaterials();
            var set = new NightSet();
            const float px = AquariumArt.PX, pz = AquariumArt.PZ;
            float y0 = AquariumArt.SY, top = AquariumArt.SY + AquariumArt.PH;
            float front = -pz - 0.07f;
            Color wash = Color.Lerp(Aqua, Color.white, 0.35f);

            NightSet.Upright(set.Lift, -px, px, y0, top, front, wash * 1.45f);
            NightSet.Upright(set.Water, -px, px, y0, top, front - 0.01f, new Color(0.0f, 0.07f, 0.12f));
            NightSet.Upright(set.Water, -px, px, y0, top, pz + 0.02f, new Color(0.01f, 0.18f, 0.28f));
            NightSet.Flat(set.Water, -px, px, -pz, pz, top + 0.02f, Aqua * 0.2f);

            var lid = new Color(0.72f, 1f, 1f);
            set.Strip(-px, px, top + 0.02f, front, 0.08f, lid * 1.4f);
            set.Strip(-px, px, top + 0.02f, pz, 0.07f, lid);
            set.Strip(-px, px, y0 + 0.02f, front, 0.05f, Aqua);
            foreach (float x in new[] { -4.6f, 0f, 4.6f })
            {
                set.Halo.Halo(new Vector3(x, top - 0.8f, front), 3.1f, Aqua * 0.17f, 0.8f);
                var spill = new Vector3(x, AquariumArt.FL + 0.025f, front - 0.9f);
                set.Ground.Pool(spill, 3.4f, 1.6f, wash * 0.8f);
                set.Soft.Pool(spill + Vector3.up * 0.004f, 3f, 1.3f, Aqua * 0.2f);
            }

            PlaceNight("AkvaryumHavuzIsik", pool, set);
        }

        /// <summary>0. tank salonla gelir, diğerleri alınınca: her birinin ışığı kendi kökündedir.</summary>
        private void TankLights(Transform[] tankRoots)
        {
            AquariumNightMaterials();
            for (int i = 0; i < tankRoots.Length; i++)
            {
                var set = new NightSet();
                TankGlow(set, Vector3.zero, AquariumArt.TankW, AquariumArt.TankH, AquariumArt.TankD, -AquariumArt.Plinth + 0.02f);
                PlaceNight("AkvaryumTankIsik" + i, tankRoots[i], set);
            }
        }

        /// <summary>Salonla gelen ışıklar: köşe tankları, ampul dizileri, fenerler, merdivenler, mercanlar (salon ekseninde).</summary>
        private void HallLights(Transform furnishings)
        {
            AquariumNightMaterials();
            var set = new NightSet();
            var kit = new MeshKit();
            const float fl = AquariumArt.FL, hx = AquariumArt.HX, hz = AquariumArt.HZ;
            const float deck = AquariumArt.FL + AquariumArt.DeckH;
            Material bulb = bulbs[0];
            var core = new Color(1f, 0.9f, 0.62f);

            void Glint(Vector3 at, float radius)
            {
                set.Halo.Halo(at, radius, Warm * 0.7f, 0.25f);
                set.Halo.Halo(at, radius * 0.34f, core * 0.9f, 0.3f);
            }

            // Ampul dizisi: iki nokta arasında sarkar, hepsi sıcak sarı.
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
            void Lantern(Vector3 at, float floorY, float pool = 2.8f)
            {
                kit.Box(bulb, at, new Vector3(0.25f, 0.32f, 0.25f));
                kit.Box(p.WoodDark, at + Vector3.up * 0.2f, new Vector3(0.36f, 0.08f, 0.36f));
                kit.Box(p.WoodDark, at + Vector3.down * 0.19f, new Vector3(0.3f, 0.06f, 0.3f));
                foreach (float x in new[] { -0.125f, 0.125f })
                foreach (float z in new[] { -0.125f, 0.125f })
                    kit.Box(p.WoodDark, at + new Vector3(x, 0f, z), new Vector3(0.035f, 0.34f, 0.035f));
                set.Halo.Halo(at, 1.15f, Warm * 0.55f, 0.6f);
                set.Halo.Halo(at, 0.4f, core * 0.85f, 0.7f);
                var below = new Vector3(at.x, floorY, at.z);
                set.Ground.Pool(below, pool, pool, WarmPool);
                set.Ground.Pool(below + Vector3.up * 0.002f, pool * 0.65f, pool * 0.65f, new Color(1f, 0.72f, 0.4f));
                set.Soft.Pool(below + Vector3.up * 0.004f, pool * 0.6f, pool * 0.6f, Warm * 0.2f);
            }

            // Ön duvar boyunca diziler (kapı açıklığı boş) ve direklerde fenerler.
            float[] front = { 1.7f, 3.4f, 6.8f, 10.2f, 13.6f };
            foreach (float sx in new[] { -1f, 1f })
            {
                for (int i = 0; i + 1 < front.Length; i++)
                    Lights(new Vector3(sx * front[i], fl + 2.55f, -hz + 0.08f), new Vector3(sx * front[i + 1], fl + 2.55f, -hz + 0.08f), 0.32f);
                Lantern(new Vector3(sx * 6.8f, fl + 1.9f, -hz + 0.18f), fl + 0.02f);
                Lantern(new Vector3(sx * 13.45f, fl + 1.9f, -hz + 0.18f), fl + 0.02f);

                // Yan duvarlar: ortada bir direk, köşelerden ona diziler.
                float x = sx * (hx - 0.3f);
                var middle = new Vector3(x, fl + 3.1f, -0.6f);
                kit.Beam(p.WoodDark, new Vector3(x, fl, -0.6f), middle, 0.14f);
                Lantern(middle + Vector3.up * 0.2f, fl + 0.02f);
                Lights(new Vector3(x, fl + 3.35f, -hz), middle, 0.5f);
                Lights(middle, new Vector3(x, fl + 3.5f, hz - 0.1f), 0.55f);
                Lantern(new Vector3(sx * (hx - 0.55f), fl + 2.55f, hz - 0.2f), deck + 0.02f);

                // Köşe tankı: içten aydınlanır, önüne dizi asılır.
                Vector2 corner = AquariumArt.CornerTanks[sx < 0f ? 0 : 1];
                TankGlow(set, new Vector3(corner.x, deck + AquariumArt.Plinth, corner.y), AquariumArt.CornerW, AquariumArt.CornerH,
                    AquariumArt.CornerD, deck + 0.02f);
                float hang = deck + AquariumArt.Plinth + AquariumArt.CornerH + 0.2f, face = corner.y - AquariumArt.CornerD * 0.5f - 0.12f;
                Lights(new Vector3(corner.x - AquariumArt.CornerW * 0.55f, hang, face), new Vector3(corner.x + AquariumArt.CornerW * 0.55f, hang, face), 0.32f);

                // Yan duvar dibinde alçak turkuaz bahçe lambaları.
                for (int i = 0; i < 4; i++)
                {
                    var at = new Vector3(sx * 13.55f, fl, -8.2f + i * 2f);
                    kit.Cylinder(p.WoodDark, at, 0.07f, 0.34f, 8, p.WoodDark);
                    set.Halo.Halo(at + Vector3.up * 0.42f, 0.5f, Aqua * 0.75f, 0.2f);
                    set.Halo.Halo(at + Vector3.up * 0.42f, 0.16f, Color.white * 0.8f, 0.25f);
                    set.Ground.Pool(at + Vector3.up * 0.015f, 1.3f, 1.3f, Color.Lerp(Aqua, Color.white, 0.3f) * 0.8f);
                    set.Soft.Pool(at + Vector3.up * 0.02f, 0.9f, 0.9f, Aqua * 0.22f);
                }

                // Kapı fenerleri (salondaki küreler ve dışarıdaki iki direk).
                Glint(new Vector3(sx * 1.7f, fl + 3.8f, -hz - 0.2f), 1.15f);
                var outside = new Vector3(sx * 1.5f, AquariumArt.F + 1.84f, -8.6f - AquariumArt.Out);
                Glint(outside, 0.95f);
                set.Ground.Pool(new Vector3(outside.x, AquariumArt.F + 0.1f, outside.z), 2.4f, 2.4f, WarmPool);
            }

            // Gezinti yolunun sıcak ahşap ışığı (ampullerden dökülen).
            foreach (float x in new[] { -11.6f, -7.4f, -2.5f, 2.5f, 7.4f, 11.6f })
                set.Ground.Pool(new Vector3(x, fl + 0.018f, -2.3f), 3f, 2.1f, WarmPool * 0.75f);

            // Merdiven basamaklarının turkuaz şeritleri.
            for (int i = 0; i + 1 < AquariumArt.TankX.Length; i++)
            {
                float gx = (AquariumArt.TankX[i] + AquariumArt.TankX[i + 1]) * 0.5f;
                for (int k = 0; k < 4; k++)
                {
                    float z = AquariumArt.DeckZ - AquariumArt.GapStairRun + k * AquariumArt.GapStairRun / 4f - 0.015f;
                    float y = fl + AquariumArt.DeckH * (k + 1) / 4f - 0.035f;
                    set.Strip(gx - 0.58f, gx + 0.58f, y, z, 0.03f, new Color(0.14f, 0.9f, 1f) * 1.2f);
                    set.Soft.Pool(new Vector3(gx, y - 0.09f, z - 0.12f), 0.85f, 0.3f, Aqua * 0.36f);
                }
            }

            // Girişteki resif yatağı: mercanların kendi ışığı ve dibinde mor şerit.
            var rnd = new System.Random(5);
            Color[] tone = { Pink, Violet, Aqua, Pink, Violet, Aqua };
            float bed = AquariumArt.BedZ;
            for (int i = 0; i < 16; i++)
            {
                float x = -6.6f + i * 0.88f + (float)rnd.NextDouble() * 0.3f;
                float z = bed + (float)rnd.NextDouble() * 1.4f - 0.7f;
                Color c = tone[i % tone.Length];
                set.Halo.Halo(new Vector3(x, fl + 0.55f, z), 0.6f, c * 0.26f, 0.5f);
                set.Ground.Pool(new Vector3(x, fl + 0.62f, z), 0.95f, 0.95f, c * 0.8f);
                set.Soft.Pool(new Vector3(x, fl + 0.63f, z), 0.65f, 0.65f, c * 0.14f);
            }

            float edge = bed - AquariumArt.BedDepth * 0.5f - 0.03f;
            set.Strip(-9.3f, 9.3f, fl + 0.14f, edge, 0.03f, Color.Lerp(Violet, Color.white, 0.25f));
            foreach (float x in new[] { -7f, -3.5f, 0f, 3.5f, 7f })
                set.Soft.Pool(new Vector3(x, fl + 0.02f, edge - 0.45f), 2.4f, 0.8f, Violet * 0.15f);
            foreach (float sx in new[] { -1f, 1f })
                set.Soft.Pool(new Vector3(sx * (AquariumArt.BedHalfX - 2.15f), fl + 0.6f, bed), 1.9f, 1.1f, Aqua * 0.4f);

            Part("AkvaryumAmpulleri", furnishings, kit, default, false, "AquariumGarland");
            PlaceNight("AkvaryumSalonIsik", furnishings, set);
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
