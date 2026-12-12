using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Gece görünümü: fener ve pencere ışıkları, ampul dizileri, tekne lambaları, deniz feneri hüzmesi, ateş
    /// böcekleri ve gündüz-gece döngüsü. Işık lekeleri toplamalı gölgelendiriciyle çizilir; gerçek ışık yalnızca
    /// oyuncudadır.
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Color Warm = new Color(1f, 0.70f, 0.34f);

        private readonly List<GameObject> dayLife = new List<GameObject>();
        private Material glowHalo;
        private Material glowGround;
        private Material glowSoft;
        private Material[] bulbs;

        /// <summary>Tek mesh'te birçok ışık lekesi. uv0 köşe, uv1 (yarıçap, kameraya yaklaşma).</summary>
        private sealed class GlowKit
        {
            private readonly List<Vector3> points = new List<Vector3>();
            private readonly List<Vector2> corners = new List<Vector2>();
            private readonly List<Vector2> sizes = new List<Vector2>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> triangles = new List<int>();
            private float reach;

            public bool Empty => points.Count == 0;

            /// <summary>Kameraya dönük yuvarlak parıltı.</summary>
            public void Halo(Vector3 at, float radius, Color color, float pull = 0.4f)
            {
                reach = Mathf.Max(reach, radius);
                Quad(new[] { at, at, at, at }, new Vector2(radius, pull), color);
            }

            /// <summary>Yatay ışık gölü.</summary>
            public void Pool(Vector3 at, float radiusX, float radiusZ, Color color) => Quad(new[]
            {
                at + new Vector3(-radiusX, 0f, -radiusZ), at + new Vector3(-radiusX, 0f, radiusZ),
                at + new Vector3(radiusX, 0f, radiusZ), at + new Vector3(radiusX, 0f, -radiusZ)
            }, Vector2.zero, color);

            /// <summary>Verilen dört köşeli dikdörtgen ışık (cam yüzü, led şeridi). Köşeler: sol alt, sol üst, sağ üst, sağ alt.</summary>
            public void Rect(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) => Quad(new[] { a, b, c, d }, Vector2.zero, color);

            private void Quad(Vector3[] quad, Vector2 size, Color color)
            {
                int start = points.Count;
                points.AddRange(quad);
                corners.AddRange(new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) });
                for (int i = 0; i < 4; i++)
                {
                    sizes.Add(size);
                    colors.Add(color);
                }

                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            public Mesh Save(string name) => HarborAssets.Fill(name, mesh =>
            {
                mesh.SetVertices(points);
                mesh.SetUVs(0, corners);
                mesh.SetUVs(1, sizes);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                Bounds bounds = mesh.bounds;
                bounds.Expand(reach * 2f);
                mesh.bounds = bounds;
            });
        }

        /// <summary>Bir yerdeki ışıklar: parıltılar, zemini aydınlatan göller ve hafif renkli göller.</summary>
        private sealed class Lights
        {
            public readonly GlowKit Halo = new GlowKit();
            public readonly GlowKit Ground = new GlowKit();
            public readonly GlowKit Soft = new GlowKit();

            public void Lamp(Vector3 head, float floor)
            {
                Halo.Halo(head, 0.95f, Warm * 0.36f);
                Halo.Halo(head, 0.34f, new Color(1f, 0.9f, 0.66f) * 0.85f);
                var below = new Vector3(head.x, floor, head.z);
                // İki kat: altındaki rengi dört kata kadar parlatır.
                Ground.Pool(below, 3.2f, 3.2f, new Color(1f, 0.76f, 0.46f));
                Ground.Pool(below + Vector3.up * 0.002f, 2.1f, 2.1f, new Color(1f, 0.72f, 0.4f));
                Soft.Pool(below + Vector3.up * 0.004f, 1.7f, 1.7f, Warm * 0.22f);
            }
        }

        private void NightMaterials()
        {
            if (glowHalo != null) return;
            glowHalo = HarborAssets.Glow("GlowHalo", true, BlendMode.One);
            glowGround = HarborAssets.Glow("GlowGround", false, BlendMode.DstColor);
            glowSoft = HarborAssets.Glow("GlowSoft", false, BlendMode.One);
            bulbs = new[]
            {
                HarborAssets.Unlit("BulbYellow", new Color(1f, 0.86f, 0.42f)),
                HarborAssets.Unlit("BulbPink", new Color(1f, 0.48f, 0.52f)),
                HarborAssets.Unlit("BulbBlue", new Color(0.42f, 0.78f, 1f)),
                HarborAssets.Unlit("BulbGreen", new Color(0.56f, 0.94f, 0.52f))
            };
        }

        private void PlaceLights(string name, Transform parent, Lights lights)
        {
            Place(name + "Parilti", lights.Halo, glowHalo);
            Place(name + "Zemin", lights.Ground, glowGround);
            Place(name + "Yumusak", lights.Soft, glowSoft);

            void Place(string part, GlowKit kit, Material material)
            {
                if (kit.Empty) return;
                GameObject go = Instance(part, parent, kit.Save(part), new[] { material }, Vector3.zero, false);
                go.GetComponent<MeshRenderer>().receiveShadows = false;
            }
        }

        /// <summary>İki nokta arasında sarkan renkli ampuller; gündüz süs, gece ışık.</summary>
        private void Garland(MeshKit wire, Lights lights, Vector3 from, Vector3 to, int count, float sag)
        {
            Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * sag);

            for (int i = 0; i <= count; i++) wire.Beam(p.WoodDark, At(i / (count + 1f)), At((i + 1) / (count + 1f)), 0.022f);
            for (int i = 1; i <= count; i++)
            {
                Material bulb = bulbs[i % bulbs.Length];
                Vector3 at = At(i / (count + 1f)) + Vector3.down * 0.07f;
                wire.Ball(bulb, at, new Vector3(0.062f, 0.08f, 0.062f));
                Color color = bulb.GetColor("_BaseColor");
                lights.Halo.Halo(at, 0.25f, color * 0.7f, 0.2f);
                // Her ampulün altında güverteye hafif renk düşer.
                if (i % 2 == 0) lights.Soft.Pool(new Vector3(at.x, 0.664f, at.z), 0.75f, 0.75f, color * 0.12f);
            }
        }

        /// <summary>Levrek Koyu'nun ışıkları; iskele süsleriyle birlikte belirir.</summary>
        private void BayLights(Transform decorations)
        {
            NightMaterials();
            var lights = new Lights();
            var wire = new MeshKit();
            var west = new Vector3(-8.52f, 2.52f, -9.68f);
            var corner = new Vector3(-8.52f, 2.52f, -5.7f);
            lights.Lamp(west, 0.64f);
            lights.Lamp(corner, 0.64f);
            lights.Lamp(new Vector3(-1.38f, 2.52f, -12.25f), 0.64f);
            Garland(wire, lights, west + Vector3.down * 0.1f, corner + Vector3.down * 0.1f, 10, 0.35f);
            Garland(wire, lights, corner + Vector3.down * 0.1f, new Vector3(-5.25f, 2.95f, -5.6f), 8, 0.3f);
            lights.Soft.Pool(new Vector3(-9.4f, 0.12f, -11f), 1.8f, 1.4f, Warm * 0.17f);
            lights.Soft.Pool(new Vector3(0.1f, 0.12f, -12.4f), 1.7f, 1.2f, Warm * 0.17f);
            Part("KoyAmpulleri", decorations, wire, default, false, "BayGarland");
            PlaceLights("KoyIsik", decorations, lights);
        }

        /// <summary>Yengeç Koyu'nun ışıkları; iskele süsleriyle birlikte belirir.</summary>
        private void CrabLights(Transform decorations)
        {
            NightMaterials();
            var lights = new Lights();
            var wire = new MeshKit();
            var northWest = new Vector3(-22.75f, 2.52f, 7.25f);
            var northEast = new Vector3(-16.95f, 2.52f, 7.25f);
            var southWest = new Vector3(-22.75f, 2.52f, -0.25f);
            lights.Lamp(northWest, 0.64f);
            lights.Lamp(northEast, 0.64f);
            lights.Lamp(southWest, 0.64f);
            Garland(wire, lights, northWest + Vector3.down * 0.1f, northEast + Vector3.down * 0.1f, 12, 0.36f);
            Garland(wire, lights, northWest + Vector3.down * 0.1f, southWest + Vector3.down * 0.1f, 14, 0.42f);
            lights.Soft.Pool(new Vector3(-24.4f, 0.12f, 3.4f), 1.8f, 2.6f, Warm * 0.15f);
            lights.Soft.Pool(new Vector3(-19.5f, 0.12f, -2.2f), 2.2f, 1.4f, Warm * 0.15f);
            Part("YengecAmpulleri", decorations, wire, default, false, "CrabGarland");
            PlaceLights("YengecIsik", decorations, lights);
        }

        /// <summary>Squid Dock'un ışıkları; iskele süsleriyle birlikte belirir.</summary>
        private void SquidLights(Transform decorations)
        {
            NightMaterials();
            var lights = new Lights();
            var wire = new MeshKit();
            var west = new Vector3(-8.65f, 2.52f, 13.05f);
            var east = new Vector3(-2.95f, 2.52f, 13.05f);
            var back = new Vector3(-8.65f, 2.52f, 8.8f);
            lights.Lamp(west, 0.64f);
            lights.Lamp(east, 0.64f);
            lights.Lamp(back, 0.64f);
            Garland(wire, lights, west + Vector3.down * 0.1f, back + Vector3.down * 0.1f, 9, 0.32f);
            lights.Soft.Pool(new Vector3(-6.2f, 0.12f, 14.3f), 2.4f, 1.3f, Warm * 0.14f);
            Part("KalamarAmpulleri", decorations, wire, default, false, "SquidGarland");
            PlaceLights("KalamarIsik", decorations, lights);
        }

        /// <summary>Restoran terasının ışıkları; teras süsleriyle birlikte belirir.</summary>
        private void RestaurantLights(Transform decorations)
        {
            NightMaterials();
            var lights = new Lights();
            var wire = new MeshKit();
            var southWest = new Vector3(-12.2f, 2.52f, -4.68f);
            var southEast = new Vector3(-5.2f, 2.52f, -4.68f);
            lights.Lamp(southWest, 0.64f);
            lights.Lamp(southEast, 0.64f);
            var hut = new Vector3(-9.1f, 0.6f, 4.45f);
            Quaternion turn = Quaternion.Euler(0f, 14f, 0f);
            Vector3 H(float x, float y, float z) => hut + turn * new Vector3(x, y, z);
            Garland(wire, lights, H(-1.7f, 1.52f, -1.96f), H(1.7f, 1.52f, -1.96f), 11, 0.1f);
            lights.Halo.Halo(H(0f, 2.85f, -1.5f), 1.1f, Warm * 0.4f);
            lights.Ground.Pool(new Vector3(-7f, 0.66f, 1.9f), 2f, 1.6f, new Color(1f, 0.76f, 0.46f));
            lights.Soft.Pool(new Vector3(-8.7f, 0.12f, -5.8f), 3.6f, 1.1f, Warm * 0.15f);
            Part("RestoranAmpulleri", decorations, wire, default, false, "RestaurantGarland");
            PlaceLights("RestoranIsik", decorations, lights);
        }

        private void BuildNight(GameObject systems, Transform player)
        {
            NightMaterials();
            Transform night = Empty("Gece", world).transform;
            var lights = new Lights();
            var wire = new MeshKit();

            // İskele ve ada fenerleri.
            var left = new Vector3(-5f, 2.92f, 3.05f);
            var right = new Vector3(5.8f, 2.52f, 3.02f);
            lights.Lamp(left, 0.64f);
            lights.Lamp(right, 0.64f);
            lights.Lamp(new Vector3(5.2f, 2.32f, -6.35f), 0.64f);
            lights.Lamp(new Vector3(-5.35f, 2.4f, 3.5f), 0.665f);
            var middle = new Vector3(1.1f, 2.9f, 3.32f);
            wire.Beam(p.WoodDark, new Vector3(middle.x, 0.7f, middle.z), middle, 0.09f);
            Garland(wire, lights, left + Vector3.down * 0.1f, middle, 13, 0.3f);
            Garland(wire, lights, middle, right + Vector3.down * 0.1f, 11, 0.34f);

            // Kulübe: pencere ışığı ve saçak ampulleri.
            var hut = new Vector3(-9.1f, 0.6f, 4.45f);
            Quaternion turn = Quaternion.Euler(0f, 14f, 0f);
            Vector3 Hut(float x, float y, float z) => hut + turn * new Vector3(x, y, z);
            lights.Halo.Halo(Hut(0.7f, 1.12f, -1.3f), 1.1f, Warm * 0.7f);
            lights.Ground.Pool(Hut(0.6f, 0.07f, -2.2f), 2.2f, 1.7f, new Color(1f, 0.76f, 0.46f));
            lights.Soft.Pool(Hut(0.65f, 0.075f, -1.9f), 1.1f, 0.9f, Warm * 0.35f);
            Garland(wire, lights, Hut(-1.9f, 2f, -1.56f), Hut(1.9f, 2f, -1.56f), 10, 0.16f);

            // Fenerlerin sudaki yansımaları.
            foreach (Vector3 water in new[] { new Vector3(6.3f, 0.12f, -6.7f), new Vector3(6.9f, 0.12f, 3.3f), new Vector3(-4.1f, 0.12f, 4.6f) })
                lights.Soft.Pool(water, 1.7f, 1.2f, Warm * 0.17f);

            // Şamandıralar kırmızı yanar.
            foreach (Transform buoy in buoyVoices)
            {
                lights.Halo.Halo(buoy.position + Vector3.up * 0.85f, 0.55f, new Color(1f, 0.25f, 0.18f) * 0.9f);
                lights.Soft.Pool(new Vector3(buoy.position.x, 0.11f, buoy.position.z), 0.9f, 0.9f, new Color(0.35f, 0.05f, 0.04f));
            }

            // Ufuktaki fener: lamba parıltısı ve dönen hüzme.
            var lamp = new Vector3(HorizonLighthouse.x, 1.1f + 4.4f * LighthouseScale, HorizonLighthouse.y);
            if (HorizonLighthouseLit)
            {
                lights.Halo.Halo(lamp, 3.4f, new Color(1f, 0.84f, 0.5f) * 0.8f, 1.2f);
                lights.Halo.Halo(lamp, 1f, new Color(1f, 0.96f, 0.8f), 1.3f);
            }

            Part("Ampuller", night, wire, default, false, "NightGarland");
            PlaceLights("LimanIsik", night, lights);
            Transform beam = HorizonLighthouseLit ? LighthouseBeam(night, lamp) : null;

            BoatLights();
            GameObject fireflies = Fireflies(night, player);

            var glow = Empty("OyuncuIsigi", player, new Vector3(-0.6f, 2.3f, -1.3f)).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.82f, 0.56f);
            glow.range = 6.5f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;

            cycle = systems.AddComponent<DayNightCycle>();
            Set(cycle, "sun", sunLight);
            Set(cycle, "view", camera);
            Set(cycle, "playerLight", glow);
            Set(cycle, "nightOnly", fireflies);
            Set(cycle, "dayOnly", dayLife.ToArray());
            if (beam != null) Set(cycle, "beam", beam);
            BuildNightSky(night);
        }

        private Transform LighthouseBeam(Transform parent, Vector3 lamp)
        {
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            const float length = 17f;
            for (int side = -1; side <= 1; side += 2)
            foreach (Vector3 across in new[] { Vector3.forward, Vector3.up })
            {
                int start = points.Count;
                for (int row = 0; row < 2; row++)
                for (int column = -1; column <= 1; column++)
                {
                    float width = row == 0 ? 0.35f : across == Vector3.up ? 1.3f : 2.4f;
                    points.Add(new Vector3(side * (0.4f + row * length), 0f, 0f) + across * (column * width));
                    colors.Add(new Color(1f, 0.9f, 0.62f, column == 0 && row == 0 ? 0.55f : 0f));
                }

                for (int c = 0; c < 2; c++)
                {
                    int a = start + c;
                    triangles.AddRange(new[] { a, a + 3, a + 4, a, a + 4, a + 1 });
                }
            }

            Mesh mesh = HarborAssets.Fill("LighthouseBeam", m =>
            {
                m.SetVertices(points);
                m.SetUVs(0, new Vector2[points.Count]);
                m.SetUVs(1, new Vector2[points.Count]);
                m.SetColors(colors);
                m.SetTriangles(triangles, 0);
                m.RecalculateBounds();
            });
            GameObject beam = Instance("FenerHuzmesi", parent, mesh, new[] { glowSoft }, lamp, false);
            beam.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            return beam.transform;
        }

        /// <summary>Her teknenin lambası ve suya vuran ışığı; tekneyle birlikte hareket eder.</summary>
        private void BoatLights()
        {
            foreach (BoatMotion boat in boatMotions)
            {
                bool fishing = boat.name == "OtomatikTekne" || boat.name == "LevrekOtoTekne";
                Transform hull = boat.transform.Find("Govde");
                var lamps = new Lights();
                var water = new Lights();
                if (fishing)
                {
                    lamps.Halo.Halo(new Vector3(0f, 1.6f, -1.25f), 1.1f, Warm * 0.75f, 0.9f);
                    lamps.Halo.Halo(new Vector3(0f, 2.95f, 0.05f), 0.5f, new Color(0.7f, 0.9f, 1f) * 0.9f);
                    water.Soft.Pool(new Vector3(0f, 0.13f, -0.2f), 3f, 3.8f, Warm * 0.14f);
                }
                else
                {
                    lamps.Halo.Halo(new Vector3(0f, 1.75f, -0.85f), 0.95f, Warm * 0.75f, 0.8f);
                    water.Soft.Pool(new Vector3(0f, 0.13f, 0f), 2.3f, 3.1f, Warm * 0.14f);
                }

                string name = fishing ? "BalikciTekneIsik" : "AliciTekneIsik";
                PlaceLights(name, hull, lamps);
                PlaceLights(name + "Su", boat.transform, water);
            }
        }

        private GameObject Fireflies(Transform parent, Transform player)
        {
            var kit = new GlowKit();
            kit.Halo(Vector3.zero, 0.24f, new Color(0.62f, 0.95f, 0.3f) * 0.7f, 0.1f);
            kit.Halo(Vector3.zero, 0.07f, new Color(1f, 1f, 0.7f), 0.15f);
            Mesh mesh = kit.Save("Firefly");

            Transform root = Empty("AtesBocekleri", parent).transform;
            Vector2[] homes =
            {
                new Vector2(-10.6f, 2.4f), new Vector2(-8f, 5.2f), new Vector2(-11.5f, 0.4f), new Vector2(-6.5f, 3.4f),
                new Vector2(-9.4f, -1.1f), new Vector2(-12.2f, 3.9f), new Vector2(-7f, 5.9f), new Vector2(-10.8f, 5.4f),
                new Vector2(-6.1f, 1.1f), new Vector2(-8.6f, 1.2f), new Vector2(-12.6f, 1.8f), new Vector2(-5.8f, -2.2f)
            };
            for (int i = 0; i < homes.Length; i++)
            {
                GameObject fly = Instance("AtesBocegi" + i, root, mesh, new[] { glowHalo },
                    new Vector3(homes[i].x, 0.85f, homes[i].y), false);
                Wander(fly, player, 1.2f, 0.35f, new Vector2(0f, 0.8f), 0.8f, 0f, 0f);
            }

            root.gameObject.SetActive(false);
            return root.gameObject;
        }
    }
}
