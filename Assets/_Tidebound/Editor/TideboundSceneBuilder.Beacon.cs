using System.Collections.Generic;
using UnityEngine;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Ufuk adasındaki fenerin satın alınan üç kademeli ışığı (bkz. LighthouseBeacon).</summary>
    public sealed partial class TideboundSceneBuilder
    {
        private LighthouseBeacon lighthouseBeacon;

        /// <summary>Fenerin satın alma noktası: kulenin sağında, açık çimende (önünde palmiyelerin altında kalıyordu).</summary>
        internal static Vector3 LighthousePadAt => new Vector3(HorizonLighthouse.x + 5f, AquariumPadY, HorizonLighthouse.y - 2.6f);

        private LighthouseBeacon BuildBeacon()
        {
            float k = LighthouseScale;
            var foot = new Vector3(HorizonLighthouse.x, 1.1f, HorizonLighthouse.y);
            Vector3 centre = foot + Vector3.up * 4.4f * k;
            Transform root = Empty("FenerIsigi", world, centre).transform;
            var beacon = root.gameObject.AddComponent<LighthouseBeacon>();

            Texture2D soft = HarborAssets.Icon("beacon_glow", 64, q => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - q.magnitude), 2f))).texture;
            Texture2D fade = HarborAssets.Icon("beacon_fade", 64, q => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01((1f - q.x) * 0.5f), 1.3f))).texture;
            Material beamMaterial = SubTransparent("BeaconBeam", new Color(1f, 0.9f, 0.62f, 0.2f), fade, true);
            // Koni içinden de görünür.
            beamMaterial.SetFloat("_Cull", 0f);
            SaveMaterial(beamMaterial);

            // Her zaman kameraya dönük parıltı; camın önünde dursun diye kameraya doğru çekilir.
            void Halo(Transform parent, string name, float radius, float alpha)
            {
                Transform turn = Empty(name, parent).transform;
                Set(turn.gameObject.AddComponent<Billboard>(), "viewer", camera.transform);
                Mesh quad = HarborAssets.Save("Beacon" + name, GlowQuad("Beacon" + name, radius));
                Material material = SubTransparent("Beacon" + name, new Color(1f, 0.86f, 0.5f, alpha), soft, true);
                Instance("Isik", turn, quad, new[] { material }, new Vector3(0f, 0f, -0.75f * k), false);
            }

            // 1: lamba camı yanar.
            Transform lamp = Empty("Lamba", root).transform;
            var glass = new MeshKit();
            glass.Cylinder(p.Glow, Vector3.down * 0.33f * k, 0.47f * k, 0.66f * k, 10);
            Instance("Cam", lamp, HarborAssets.Save("BeaconGlass", glass.ToMesh("BeaconGlass")), glass.Materials, Vector3.zero, false);
            Halo(lamp, "HaloKucuk", 0.9f * k, 0.55f);

            // 2: mercek.
            Transform lens = Empty("Mercek", root).transform;
            Halo(lens, "HaloOrta", 1.9f * k, 0.42f);

            // 3: büyük fener: galerinin korkuluğunda ampuller.
            Transform grand = Empty("BuyukFener", root).transform;
            Halo(grand, "HaloBuyuk", 3.1f * k, 0.30f);
            var bulbs = new MeshKit();
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8f;
                bulbs.Ball(p.Glow, new Vector3(Mathf.Cos(angle) * 0.9f * k, -0.34f * k, Mathf.Sin(angle) * 0.9f * k), Vector3.one * 0.07f * k);
            }

            Instance("Ampuller", grand, HarborAssets.Save("BeaconBulbs", bulbs.ToMesh("BeaconBulbs")), bulbs.Materials, Vector3.zero, false);

            Transform spinner = Empty("Donen", root).transform;
            var renderers = new List<Renderer>();
            GameObject Beams(string name, int count, float length, float width)
            {
                Transform group = Empty(name, spinner).transform;
                Mesh cone = HarborAssets.Save("Beacon" + name, BeamCone("Beacon" + name, 0.45f * k, length, 0.35f * k, width));
                for (int i = 0; i < count; i++)
                {
                    GameObject beam = Instance("Huzme" + i, group, cone, new[] { beamMaterial }, Vector3.zero, false);
                    beam.transform.localRotation = Quaternion.Euler(0f, i * 360f / count, 0f);
                    renderers.Add(beam.GetComponent<MeshRenderer>());
                }

                return group.gameObject;
            }

            GameObject lensBeams = Beams("HuzmeIki", 2, 20f, 2.2f);
            GameObject grandBeams = Beams("HuzmeDort", 4, 30f, 3.2f);

            Set(beacon, "lamp", lamp.gameObject);
            Set(beacon, "lens", lens.gameObject);
            Set(beacon, "lensBeams", lensBeams);
            Set(beacon, "grand", grand.gameObject);
            Set(beacon, "grandBeams", grandBeams);
            Set(beacon, "spinner", spinner);
            Set(beacon, "beams", renderers.ToArray());
            Set(beacon, "effects", effects);
            Set(beacon, "cameraRig", cameraRig);
            foreach (Transform part in new[] { lamp, lens, grand }) part.gameObject.SetActive(false);
            lensBeams.SetActive(false);
            grandBeams.SetActive(false);
            return beacon;
        }

        // +X'e uzanan iç içe üç açık koni (ortası dolgun, kenarı yumuşak); uv.x boyunca söner.
        private static Mesh BeamCone(string name, float from, float length, float nearRadius, float farRadius)
        {
            const int sides = 14, shells = 3;
            var points = new Vector3[(sides + 1) * 2 * shells];
            var uv = new Vector2[points.Length];
            var triangles = new int[sides * 6 * shells];
            for (int shell = 0; shell < shells; shell++)
            {
                float thick = 1f - shell * 0.3f;
                int first = shell * (sides + 1) * 2;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2f / sides, y = Mathf.Sin(angle), z = Mathf.Cos(angle);
                    int a = first + i * 2;
                    points[a] = new Vector3(from, y * nearRadius * thick, z * nearRadius * thick);
                    points[a + 1] = new Vector3(from + length, y * farRadius * thick, z * farRadius * thick);
                    uv[a] = new Vector2(0.02f, 0.5f);
                    uv[a + 1] = new Vector2(0.98f, 0.5f);
                    if (i == sides) continue;
                    int t = (shell * sides + i) * 6;
                    triangles[t] = a; triangles[t + 1] = a + 2; triangles[t + 2] = a + 3;
                    triangles[t + 3] = a; triangles[t + 4] = a + 3; triangles[t + 5] = a + 1;
                }
            }

            var mesh = new Mesh { name = name, vertices = points, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
