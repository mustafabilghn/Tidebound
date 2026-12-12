using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Tersane ve vapur: balık iskelesinden güneye uzanan güverte, vinç ve yanında parça parça kurulan gemi.
    /// Gemi parçaları kendi uzayında modellenir (baş +Z, su yüzeyi y = 0).
    /// </summary>
    public sealed partial class TideboundSceneBuilder
    {
        private static readonly Vector3 ShipyardPadPosition = new Vector3(3.9f, DeckY, -2.3f);
        private static readonly Vector3 SteamerPadPosition = new Vector3(9.4f, DeckY, -9.3f);
        // Gemi güvertenin güneyinde, başı doğuya; sardalya alıcısının yolunun altında kalır.
        private static readonly Vector3 SteamerBerth = new Vector3(11f, 0f, -12.4f);
        private static readonly Vector3 FunnelMouth = new Vector3(0f, 4.75f, -2.5f);

        private struct HullSection
        {
            public float z, w, deck, keel;

            public HullSection(float z, float w, float deck, float keel)
            {
                this.z = z;
                this.w = w;
                this.deck = deck;
                this.keel = keel;
            }
        }

        private static readonly HullSection[] SteamerSections =
        {
            new HullSection(-4.0f, 1.2f, 1.05f, -0.1f), new HullSection(-3.1f, 1.6f, 0.95f, -0.4f),
            new HullSection(-1.5f, 1.72f, 0.9f, -0.5f), new HullSection(1.3f, 1.72f, 0.9f, -0.5f),
            new HullSection(2.8f, 1.4f, 0.98f, -0.42f), new HullSection(3.8f, 0.75f, 1.15f, -0.2f),
            new HullSection(4.35f, 0.12f, 1.35f, 0.25f)
        };

        // ---------------------------------------------------------------- Tersane

        private PierExpansion BuildShipyard()
        {
            var root = Empty("Tersane", world);

            var teaser = Empty("Hazirlik", root.transform);
            var old = new MeshKit();
            Vector2[] stubs =
            {
                new Vector2(6.8f, -4.2f), new Vector2(6.7f, -8.1f), new Vector2(8.9f, -10.1f), new Vector2(12.8f, -8.5f),
                new Vector2(12.9f, -10.1f)
            };
            for (int i = 0; i < stubs.Length; i++)
                old.Cylinder(p.WoodOld, new Vector3(stubs[i].x, -1.3f, stubs[i].y), 0.17f, 1.6f + (i * 7 % 4) * 0.12f, 7, p.PlankB);
            Part("EskiKaziklar", teaser.transform, old, default, true, "ShipyardOld");

            var frame = new MeshKit();
            Vector2[] posts =
            {
                new Vector2(5.45f, -5.6f), new Vector2(6.85f, -3.2f), new Vector2(6.85f, -5.6f), new Vector2(6.85f, -8.2f),
                new Vector2(5.45f, -8.2f), new Vector2(5.45f, -10.25f), new Vector2(7.9f, -10.25f), new Vector2(10.4f, -10.25f),
                new Vector2(12.95f, -10.25f), new Vector2(12.95f, -8.35f), new Vector2(10.4f, -8.35f), new Vector2(7.9f, -8.35f)
            };
            foreach (Vector2 post in posts)
            {
                frame.Cylinder(p.WoodDark, new Vector3(post.x, -1.3f, post.y), 0.16f, 2.04f, 8, p.PlankC);
                frame.Cylinder(p.Rope, new Vector3(post.x, 0.5f, post.y), 0.19f, 0.09f, 8);
            }

            frame.Box(p.WoodDark, new Vector3(5.55f, 0.4f, -6.7f), new Vector3(0.2f, 0.2f, 7.1f));
            frame.Box(p.WoodDark, new Vector3(6.7f, 0.4f, -5.7f), new Vector3(0.2f, 0.2f, 5.1f));
            frame.Box(p.WoodDark, new Vector3(9.2f, 0.4f, -8.45f), new Vector3(7.5f, 0.2f, 0.2f));
            frame.Box(p.WoodDark, new Vector3(9.2f, 0.4f, -10.15f), new Vector3(7.5f, 0.2f, 0.2f));
            Transform frameRoot = Empty("Iskelet", root.transform).transform;
            Part("IskeletGovdesi", frameRoot, frame, default, true, "ShipyardFrame");

            Mesh PlankMesh(string name, Material material, Vector3 size, out Material[] materials)
            {
                var kit = new MeshKit();
                kit.Box(material, Vector3.zero, size);
                materials = kit.Materials;
                return HarborAssets.Save(name, kit.ToMesh(name));
            }

            Mesh walkA = PlankMesh("ShipyardWalkA", p.PlankC, new Vector3(1.6f, 0.14f, 0.475f), out Material[] walkAMaterials);
            Mesh walkB = PlankMesh("ShipyardWalkB", p.PlankA, new Vector3(1.68f, 0.14f, 0.475f), out Material[] walkBMaterials);
            Mesh deckA = PlankMesh("ShipyardDeckA", p.PlankC, new Vector3(0.47f, 0.14f, 2f), out Material[] deckAMaterials);
            Mesh deckB = PlankMesh("ShipyardDeckB", p.PlankA, new Vector3(0.47f, 0.14f, 2.08f), out Material[] deckBMaterials);

            // Döşeme sırası: balık iskelesinden güneye, sonra güverte batıdan doğuya.
            const int walk = 10, deckCount = 15;
            var planks = new Transform[walk + deckCount];
            Transform boards = Empty("Tahtalar", root.transform).transform;
            for (int i = 0; i < walk; i++)
            {
                bool odd = i % 2 == 1;
                planks[i] = Instance("Tahta" + i, boards, odd ? walkB : walkA, odd ? walkBMaterials : walkAMaterials,
                    new Vector3(6.1f, DeckY - 0.072f, -3.36f - i * 0.52f)).transform;
            }

            for (int i = 0; i < deckCount; i++)
            {
                bool odd = i % 2 == 1;
                planks[walk + i] = Instance("Tahta" + (walk + i), boards, odd ? deckB : deckA, odd ? deckBMaterials : deckAMaterials,
                    new Vector3(5.57f + i * 0.513f, DeckY - 0.07f, -9.3f)).transform;
            }

            var extras = new MeshKit();
            Lantern(extras, p, new Vector3(12.85f, DeckY, -8.45f), 1.7f);
            Lantern(extras, p, new Vector3(5.55f, DeckY, -10.15f), 1.7f);
            // Kereste yığını ve fıçı.
            for (int i = 0; i < 7; i++)
                extras.Box(i % 2 == 0 ? p.PlankC : p.PlankB,
                    new Vector3(7.7f, DeckY + 0.07f + (i / 3) * 0.13f, -8.68f + (i % 3) * 0.17f + (i / 3) * 0.06f),
                    new Vector3(1.1f, 0.12f, 0.15f));
            Barrel(extras, p, new Vector3(11.4f, DeckY, -8.62f), 0.75f);
            GameObject decorations = Part("TersaneSusleri", root.transform, extras, default, true, "ShipyardDecor");
            NightMaterials();
            var lamps = new Lights();
            lamps.Lamp(new Vector3(12.85f, 2.52f, -8.45f), 0.64f);
            lamps.Lamp(new Vector3(5.55f, 2.52f, -10.15f), 0.64f);
            PlaceLights("TersaneIsik", decorations.transform, lamps);
            Block(12.85f, -8.45f, 0.12f);
            Block(5.55f, -10.15f, 0.12f);
            Block(7.7f, -8.55f, 0.45f);
            Block(11.4f, -8.62f, 0.28f);

            // Editörde başlangıç görünümü; Play modunda PierExpansion yönetir.
            frameRoot.gameObject.SetActive(false);
            foreach (Transform plank in planks) plank.gameObject.SetActive(false);
            decorations.SetActive(false);

            var component = root.AddComponent<PierExpansion>();
            Set(component, "effects", effects);
            Set(component, "sounds", sounds);
            Set(component, "teaser", teaser);
            Set(component, "frame", frameRoot);
            Set(component, "planks", planks);
            Set(component, "decorations", decorations);
            return component;
        }

        /// <summary>Tersane noktasının üstünde dönen örnek: tahtalar üstünde küçük bir vinç.</summary>
        private void ShipyardSample(MeshKit kit)
        {
            for (int i = 0; i < 4; i++)
                kit.Box(i % 2 == 0 ? p.PlankA : p.PlankC, new Vector3(-0.33f + i * 0.22f, 0f, 0f), new Vector3(0.2f, 0.09f, 0.75f));
            kit.Beam(p.WoodDark, new Vector3(-0.25f, 0f, 0f), new Vector3(-0.25f, 0.85f, 0f), 0.11f);
            kit.Beam(p.PlankB, new Vector3(-0.25f, 0.78f, 0f), new Vector3(0.42f, 0.88f, 0f), 0.08f);
            kit.Beam(p.Rope, new Vector3(0.4f, 0.86f, 0f), new Vector3(0.4f, 0.45f, 0f), 0.03f);
            kit.Box(p.Coral, new Vector3(0.4f, 0.34f, 0f), new Vector3(0.28f, 0.22f, 0.24f));
        }

        // ---------------------------------------------------------------- Vapur

        private SteamerBuild BuildSteamer(PierExpansion yard)
        {
            var root = Empty("Vapur", world, SteamerBerth);
            root.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            MeshFilter ribs = SteamerStage("Kaburgalar", root.transform, "SteamerRibs", SteamerRibs, out int[] ribEnds);
            Transform ship = Empty("Govde", root.transform).transform;
            MeshFilter hull = SteamerStage("Tekne", ship, "SteamerHull", SteamerHull, out int[] hullEnds);
            MeshFilter cabin = SteamerStage("Kamara", ship, "SteamerCabin", SteamerCabin, out int[] cabinEnds);
            MeshFilter funnel = SteamerStage("Baca", ship, "SteamerFunnel", SteamerFunnel, out int[] funnelEnds);

            GameObject lights = Empty("Isiklar", ship);
            SteamerLights(lights.transform);

            var puffKit = new MeshKit();
            puffKit.Ball(p.White, Vector3.zero, Vector3.one * 0.42f, 0.15f, 3);
            Mesh puffMesh = HarborAssets.Save("SteamerPuff", puffKit.ToMesh("SteamerPuff"));
            var puffs = new Transform[4];
            for (int i = 0; i < puffs.Length; i++)
                puffs[i] = Instance("Duman" + i, ship, puffMesh, puffKit.Materials, FunnelMouth, false).transform;

            // Editörde başlangıç görünümü; Play modunda SteamerBuild yönetir.
            MeshFilter[] models = { ribs, hull, cabin, funnel };
            foreach (MeshFilter model in models) model.gameObject.SetActive(false);
            lights.SetActive(false);
            foreach (Transform puff in puffs) puff.gameObject.SetActive(false);

            var build = root.AddComponent<SteamerBuild>();
            Set(build, "yard", yard);
            Set(build, "effects", effects);
            Set(build, "sounds", sounds);
            Set(build, "ship", ship);
            Set(build, "models", models);
            Set(build, "ribEnds", ribEnds);
            Set(build, "hullEnds", hullEnds);
            Set(build, "cabinEnds", cabinEnds);
            Set(build, "funnelEnds", funnelEnds);
            Set(build, "lights", lights);
            Set(build, "puffs", puffs);
            return build;
        }

        // Bir yapım aşaması: tek mesh; her "sıradaki parça" isteğinde önceki parçanın bittiği köşe not edilir.
        private MeshFilter SteamerStage(string name, Transform parent, string meshName, Action<Func<MeshKit>> model,
            out int[] ends)
        {
            var kit = new MeshKit();
            var marks = new List<int>();

            void Mark()
            {
                if (kit.VertexCount > (marks.Count > 0 ? marks[marks.Count - 1] : 0)) marks.Add(kit.VertexCount);
            }

            model(() =>
            {
                Mark();
                return kit;
            });
            Mark();
            ends = marks.ToArray();
            return Part(name, parent, kit, default, true, meshName).GetComponent<MeshFilter>();
        }

        /// <summary>Gövde gelmeden önce suda duran omurga ve kaburgalar.</summary>
        private void SteamerRibs(Func<MeshKit> next)
        {
            for (int i = 0; i < 4; i++)
                next().Beam(p.WoodDark, new Vector3(0f, 0.18f, -3.9f + i * 1.9f), new Vector3(0f, 0.18f, -2f + i * 1.9f), 0.26f);
            next().Beam(p.WoodDark, new Vector3(0f, 0.18f, -3.9f), new Vector3(0f, 1.45f, -4.05f), 0.2f);
            foreach (HullSection s in new[] { SteamerSections[1], SteamerSections[2], new HullSection(0f, 1.72f, 0.9f, 0f),
                         SteamerSections[3], SteamerSections[4], SteamerSections[5] })
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    MeshKit kit = next();
                    var bilge = new Vector3(side * s.w * 0.78f, 0.2f, s.z);
                    var top = new Vector3(side * s.w, s.deck + 0.3f, s.z);
                    kit.Beam(p.PlankA, new Vector3(0f, 0.12f, s.z), bilge, 0.13f);
                    kit.Beam(p.PlankA, bilge, top, 0.13f);
                    kit.Box(p.PlankC, top, new Vector3(0.17f, 0.09f, 0.17f));
                }
            }

            next().Beam(p.WoodDark, new Vector3(0f, 0.18f, 3.7f), new Vector3(0f, 1.6f, 4.35f), 0.2f);
        }

        private void SteamerHull(Func<MeshKit> next)
        {
            const float wall = 0.38f;
            Material[] bands = { p.CoralDark, p.CoralDark, p.Teal, p.Yellow, p.White };
            HullSection[] s = SteamerSections;

            Vector3[] Ring(HullSection c, float x)
            {
                float water = Mathf.Max(0.18f, c.keel + 0.22f);
                float low = Mathf.Max(c.deck - 0.34f, water + 0.08f);
                return new[]
                {
                    new Vector3(0f, c.keel, c.z), new Vector3(x * c.w * 0.68f, c.keel + 0.14f, c.z),
                    new Vector3(x * c.w * 0.93f, water, c.z), new Vector3(x * c.w, low, c.z),
                    new Vector3(x * c.w * 1.04f, low + 0.2f, c.z), new Vector3(x * c.w, c.deck + wall, c.z)
                };
            }

            float Inner(float w) => Mathf.Max(w - 0.14f, 0f);

            Vector3 Middle(int i) => new Vector3(0f, (s[i].deck + s[i].keel + s[i + 1].deck + s[i + 1].keel) * 0.25f,
                (s[i].z + s[i + 1].z) * 0.5f);

            void End(int end, int k)
            {
                HullSection c = s[end];
                var inside = new Vector3(0f, (c.deck + c.keel) * 0.5f, c.z + (end == 0 ? 0.3f : -0.3f));
                Vector3[] left = Ring(c, -1f);
                Vector3[] right = Ring(c, 1f);
                next().Panel(bands[k], p.PlankB, inside, left[k], right[k], right[k + 1], left[k + 1]);
            }

            // Dış kaplama: alttan üste, kıçtan başa. İç yüzleri de boyalıdır ki yarım gövde boş görünmesin.
            for (int k = 0; k < 5; k++)
            {
                End(0, k);
                for (int i = 0; i + 1 < s.Length; i++)
                    foreach (float x in new[] { 1f, -1f })
                    {
                        Vector3[] ra = Ring(s[i], x);
                        Vector3[] rb = Ring(s[i + 1], x);
                        next().Panel(bands[k], p.PlankB, Middle(i), ra[k], ra[k + 1], rb[k + 1], rb[k]);
                    }

                End(s.Length - 1, k);
            }

            // Güverte tahtaları.
            for (int i = 0; i + 1 < s.Length; i++)
            {
                HullSection a = s[i];
                HullSection b = s[i + 1];
                float middle = (Inner(a.w) + Inner(b.w)) * 0.5f;
                for (int j = 0; j < 4; j++)
                {
                    float from = -1f + j * 0.5f;
                    float to = from + 0.5f;
                    MeshKit kit = next();
                    kit.Face(p.PlankA, Middle(i), new Vector3(from * Inner(a.w), a.deck, a.z), new Vector3(to * Inner(a.w), a.deck, a.z),
                        new Vector3(to * Inner(b.w), b.deck, b.z), new Vector3(from * Inner(b.w), b.deck, b.z));
                    for (float x = -1.2f; x <= 1.21f; x += 0.4f)
                        if (x / middle >= from && x / middle < to && Mathf.Abs(x) < Inner(a.w) - 0.08f &&
                            Mathf.Abs(x) < Inner(b.w) - 0.08f)
                            kit.Beam(p.PlankB, new Vector3(x, a.deck + 0.004f, a.z), new Vector3(x, b.deck + 0.004f, b.z), 0.03f);
                }
            }

            // Küpeştenin iç yüzü ve tırabzanı.
            foreach (int end in new[] { 0, s.Length - 1 }) next().Beam(p.WoodDark, Ring(s[end], -1f)[5], Ring(s[end], 1f)[5], 0.17f);
            for (int i = 0; i + 1 < s.Length; i++)
            {
                HullSection a = s[i];
                HullSection b = s[i + 1];
                foreach (float x in new[] { 1f, -1f })
                {
                    MeshKit kit = next();
                    kit.Face(p.PlankB, new Vector3(x * 20f, a.deck, Middle(i).z), new Vector3(x * Inner(a.w), a.deck, a.z),
                        new Vector3(x * Inner(a.w), a.deck + wall, a.z), new Vector3(x * Inner(b.w), b.deck + wall, b.z),
                        new Vector3(x * Inner(b.w), b.deck, b.z));
                    kit.Beam(p.WoodDark, Ring(a, x)[5], Ring(b, x)[5], 0.17f);
                }
            }

            SteamerPortholes(next, p.Navy, 0f, true);

            foreach (float x in new[] { -1f, 1f })
            {
                // Can simitleri.
                foreach (float z in new[] { -2.3f, 0.5f })
                {
                    MeshKit kit = next();
                    var center = new Vector3(x * 1.86f, 0.98f, z);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        float b = (i + 1) * Mathf.PI / 4f;
                        kit.Beam(i % 4 < 2 ? p.Red : p.White, center + new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.29f,
                            center + new Vector3(0f, Mathf.Sin(b), Mathf.Cos(b)) * 0.29f, 0.13f);
                    }
                }

                // Baş taraftaki çapa.
                MeshKit metal = next();
                var anchor = new Vector3(x * 1.13f, 0.75f, 3.3f);
                Vector3 hook = anchor + new Vector3(x * 0.05f, -0.3f, 0f);
                metal.Beam(p.Metal, anchor + new Vector3(0f, 0.28f, 0f), hook, 0.09f);
                metal.Beam(p.Metal, anchor + new Vector3(0f, 0.18f, -0.17f), anchor + new Vector3(0f, 0.18f, 0.17f), 0.08f);
                metal.Beam(p.Metal, hook, anchor + new Vector3(x * 0.03f, -0.1f, -0.25f), 0.09f);
                metal.Beam(p.Metal, hook, anchor + new Vector3(x * 0.03f, -0.1f, 0.25f), 0.09f);
            }

            // Güverte yükü, baş feneri, ön direk ve flama.
            Barrel(next(), p, new Vector3(-1.0f, 0.92f, 2.2f), 0.75f);
            Crate(next(), p, new Vector3(0.9f, 0.94f, 2.3f), 0.5f, 14f);
            MeshKit lamp = next();
            lamp.Box(p.WoodDark, new Vector3(0f, 1.5f, 4.1f), new Vector3(0.1f, 0.4f, 0.1f));
            lamp.Box(p.Cream, new Vector3(0f, 1.8f, 4.1f), new Vector3(0.22f, 0.26f, 0.22f));
            lamp.Frustum(p.WoodDark, new Vector3(0f, 1.93f, 4.1f), 0.2f, 0.02f, 0.16f, 4, Quaternion.identity);
            next().Beam(p.WoodDark, new Vector3(0f, 0.9f, 2.9f), new Vector3(0f, 4.9f, 2.9f), 0.14f);
            next().Sheet(p.Red, new Vector3(0f, 4.95f, 2.9f), new Vector3(0f, 4.61f, 2.9f), new Vector3(0.05f, 4.78f, 1.95f));
        }

        /// <summary>Gövdedeki yuvarlak lombozlar; ışıklar için aynı camlar biraz öne çizilir.</summary>
        private void SteamerPortholes(Func<MeshKit> next, Material glass, float lift, bool rims)
        {
            Vector2[] ports =
            {
                new Vector2(-2.5f, 1.65f), new Vector2(-1.45f, 1.72f), new Vector2(-0.4f, 1.72f), new Vector2(0.65f, 1.72f),
                new Vector2(1.7f, 1.64f)
            };
            foreach (Vector2 port in ports)
            foreach (float x in new[] { 1f, -1f })
            {
                MeshKit kit = next();
                var at = new Vector3(x * port.y * 0.975f, 0.37f, port.x);
                Quaternion side = Quaternion.Euler(0f, 0f, -90f * x);
                if (rims) kit.Frustum(p.Yellow, at - new Vector3(x * 0.03f, 0f, 0f), 0.17f, 0.17f, 0.07f, 12, side);
                kit.Frustum(glass, at + new Vector3(x * lift, 0f, 0f), 0.11f, 0.11f, 0.06f, 12, side);
            }
        }

        private void SteamerCabin(Func<MeshKit> next)
        {
            // Salon.
            CabinWalls(next, p.Cream, -1.8f, 2.3f, 2.9f, 0.9f, 1.3f, 4, 2);
            next().Box(p.WoodDark, new Vector3(0f, 1.4f, -0.33f), new Vector3(0.65f, 1.0f, 0.06f));
            SalonWindows(next, p.Navy, 0f, true);
            for (int i = 0; i < 5; i++)
                next().Box(p.Teal, new Vector3(-1.06f + i * 0.53f, 2.27f, -1.8f), new Vector3(0.53f, 0.16f, 3.3f));
            // Kaptan köşkü.
            CabinWalls(next, p.White, -0.95f, 1.65f, 1.25f, 2.35f, 1.1f, 4, 1);
            BridgeWindows(next, p.Navy, 0f, true);
            for (int i = 0; i < 3; i++)
                next().Box(p.Navy, new Vector3(-0.65f + i * 0.65f, 3.53f, -0.95f), new Vector3(0.65f, 0.17f, 1.55f));
            next().Box(p.Coral, new Vector3(0f, 3.68f, -0.95f), new Vector3(1.35f, 0.13f, 1.05f));
        }

        // Dört duvar, sıra sıra tahta.
        private void CabinWalls(Func<MeshKit> next, Material material, float z, float width, float depth, float bottom,
            float height, int rows, int halves)
        {
            const float thick = 0.1f;
            float row = height / rows;
            float length = depth / halves;
            for (int r = 0; r < rows; r++)
            {
                float y = bottom + row * (r + 0.5f);
                next().Box(material, new Vector3(0f, y, z - (depth - thick) * 0.5f), new Vector3(width - 2f * thick, row, thick));
                foreach (float x in new[] { -1f, 1f })
                    for (int i = 0; i < halves; i++)
                        next().Box(material, new Vector3(x * (width - thick) * 0.5f, y, z - depth * 0.5f + length * (i + 0.5f)),
                            new Vector3(thick, row, length));
                next().Box(material, new Vector3(0f, y, z + (depth - thick) * 0.5f), new Vector3(width - 2f * thick, row, thick));
            }
        }

        /// <summary>Salon pencereleri; ışıklar için aynı camlar biraz kalın çizilir.</summary>
        private void SalonWindows(Func<MeshKit> next, Material glass, float lift, bool frames)
        {
            foreach (float x in new[] { -1.16f, 1.16f })
            foreach (float z in new[] { -2.8f, -1.8f, -0.8f })
                SideWindow(next(), glass, lift, frames, new Vector3(x, 1.65f, z), 0.55f, 0.55f);
            foreach (float x in new[] { -0.55f, 0.55f })
                EndWindow(next(), glass, lift, frames, new Vector3(x, 1.65f, -3.26f), 0.6f, 0.55f);
        }

        private void BridgeWindows(Func<MeshKit> next, Material glass, float lift, bool frames)
        {
            foreach (float x in new[] { -0.4f, 0.4f })
                EndWindow(next(), glass, lift, frames, new Vector3(x, 3.0f, -0.31f), 0.6f, 0.52f);
            foreach (float x in new[] { -0.83f, 0.83f })
                SideWindow(next(), glass, lift, frames, new Vector3(x, 3.0f, -0.95f), 0.52f, 0.8f);
        }

        private void SideWindow(MeshKit kit, Material glass, float lift, bool frame, Vector3 at, float height, float width)
        {
            if (frame) kit.Box(p.WoodDark, at, new Vector3(0.04f, height + 0.1f, width + 0.1f));
            kit.Box(glass, at, new Vector3(0.07f + lift, height, width));
        }

        private void EndWindow(MeshKit kit, Material glass, float lift, bool frame, Vector3 at, float width, float height)
        {
            if (frame) kit.Box(p.WoodDark, at, new Vector3(width + 0.1f, height + 0.1f, 0.04f));
            kit.Box(glass, at, new Vector3(width, height, 0.07f + lift));
        }

        private void SteamerFunnel(Func<MeshKit> next)
        {
            // Kızıl gövde halka halka, her halka plaka plaka; sonra krem kuşak ve lacivert başlık.
            const int rings = 4;
            for (int i = 0; i < rings; i++)
                FunnelRing(next, p.Red, null, 2.3f + i * 1.9f / rings, 1.9f / rings,
                    Mathf.Lerp(0.55f, 0.48f, i / (float)rings), Mathf.Lerp(0.55f, 0.48f, (i + 1) / (float)rings));
            FunnelRing(next, p.Cream, p.Cream, 3.55f, 0.2f, 0.53f, 0.53f);
            FunnelRing(next, p.Navy, p.WoodDark, 4.2f, 0.4f, 0.58f, 0.56f);
        }

        private void FunnelRing(Func<MeshKit> next, Material side, Material cap, float y, float height, float bottom, float top)
        {
            const int sides = 10;
            var low = new Vector3(0f, y, -2.5f);
            Vector3 high = low + Vector3.up * height;
            Vector3 middle = low + Vector3.up * (height * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                var ra = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rb = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                MeshKit kit = next();
                kit.Panel(side, p.WoodDark, middle, low + ra * bottom, high + ra * top, high + rb * top, low + rb * bottom);
                if (cap != null) kit.Triangle(cap, middle, high, high + ra * top, high + rb * top);
            }
        }

        /// <summary>Yanan camlar, ampul dizileri ve gece parıltıları; baca gelince belirir.</summary>
        private void SteamerLights(Transform parent)
        {
            NightMaterials();
            var glass = new MeshKit();
            SteamerPortholes(() => glass, p.Glow, 0.012f, false);
            SalonWindows(() => glass, p.Glow, 0.025f, false);
            BridgeWindows(() => glass, p.Glow, 0.025f, false);
            glass.Box(p.Glow, new Vector3(0f, 1.8f, 4.1f), new Vector3(0.24f, 0.24f, 0.24f));
            Part("YananCamlar", parent, glass, default, false, "SteamerGlow");

            var wire = new MeshKit();
            var lamps = new Lights();
            var mast = new Vector3(0f, 4.82f, 2.9f);
            Garland(wire, lamps, mast, new Vector3(0f, 3.8f, -0.4f), 9, 0.35f);
            Garland(wire, lamps, mast, new Vector3(0f, 1.92f, 4.2f), 6, 0.2f);
            Part("VapurAmpulleri", parent, wire, default, false, "SteamerGarland");

            lamps.Halo.Halo(new Vector3(0f, 1.8f, 4.1f), 0.8f, Warm * 0.7f, 0.5f);
            lamps.Halo.Halo(new Vector3(0f, 3f, -0.9f), 1.5f, Warm * 0.4f, 1.1f);
            lamps.Halo.Halo(new Vector3(0f, 1.7f, -2.2f), 1.9f, Warm * 0.35f, 1.4f);
            lamps.Soft.Pool(new Vector3(0f, 0.13f, 0f), 3.4f, 5.2f, Warm * 0.14f);
            PlaceLights("VapurIsik", parent, lamps);
        }
    }
}
