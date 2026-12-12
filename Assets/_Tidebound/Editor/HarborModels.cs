using UnityEngine;
using Section = Tidebound.EditorTools.MeshKit.Section;

namespace Tidebound.EditorTools
{
    /// <summary>Projede hazır modeli olmayan nesnelerin basit low-poly modelleri.</summary>
    internal static class HarborModels
    {
        public static GameObject Empty(string name, Transform parent, Vector3 localPosition = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go;
        }

        /// <summary>Mesh'i asset olarak kaydedip sahneye yerleştirir.</summary>
        public static GameObject Part(string name, Transform parent, MeshKit kit, Vector3 localPosition = default,
            bool shadows = true, string meshName = null)
        {
            Mesh mesh = HarborAssets.Save(meshName ?? name, kit.ToMesh(meshName ?? name));
            return Instance(name, parent, mesh, kit.Materials, localPosition, shadows);
        }

        public static GameObject Instance(string name, Transform parent, Mesh mesh, Material[] materials,
            Vector3 localPosition, bool shadows = true)
        {
            GameObject go = Empty(name, parent, localPosition);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = shadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ---------------------------------------------------------------- Küçük parçalar

        public static void Fish(MeshKit kit, HarborPalette p, Vector3 at, Quaternion turn, float scale, Material skin = null)
        {
            if (skin == null) skin = p.FishBody;

            Vector3 V(float x, float y, float z) => at + turn * (new Vector3(x, y, z) * scale);

            Vector3 nose = V(0, 0, 0.32f);
            Vector3 end = V(0, 0, -0.2f);
            Vector3[] ring = { V(0, 0.14f, 0.05f), V(0.09f, 0, 0.05f), V(0, -0.12f, 0.05f), V(-0.09f, 0, 0.05f) };
            Vector3 inside = V(0, 0, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                kit.Triangle(skin, inside, nose, ring[i], ring[(i + 1) % 4]);
                kit.Triangle(skin, inside, end, ring[i], ring[(i + 1) % 4]);
            }

            kit.Sheet(p.FishFin, V(0, 0, -0.16f), V(0, 0.15f, -0.36f), V(0, -0.15f, -0.36f));
            kit.Sheet(p.FishFin, V(0, 0.12f, 0.1f), V(0, 0.22f, -0.06f), V(0, 0.08f, -0.08f));
        }

        /// <summary>Tutulan yengeç: gövdesi <paramref name="at"/> noktasında, kıskaçları +z yönünde.</summary>
        public static void CatchCrab(MeshKit kit, HarborPalette p, Vector3 at, float scale)
        {
            Vector3 V(float x, float y, float z) => at + new Vector3(x, y, z) * scale;

            kit.Ball(p.Orange, at, new Vector3(0.17f, 0.085f, 0.125f) * scale);
            for (int side = -1; side <= 1; side += 2)
            {
                kit.Beam(p.White, V(side * 0.05f, 0.05f, 0.09f), V(side * 0.06f, 0.13f, 0.11f), 0.028f * scale);
                kit.Ball(p.RockDark, V(side * 0.06f, 0.14f, 0.11f), Vector3.one * (0.026f * scale));
                kit.Beam(p.Coral, V(side * 0.12f, -0.01f, 0.07f), V(side * 0.2f, 0.02f, 0.17f), 0.045f * scale);
                kit.Ball(p.Red, V(side * 0.21f, 0.03f, 0.2f), new Vector3(0.07f, 0.05f, 0.08f) * scale);
                for (int leg = 0; leg < 3; leg++)
                    kit.Beam(p.Coral, V(side * 0.13f, -0.01f, 0.02f - leg * 0.06f),
                        V(side * 0.25f, -0.08f, 0.03f - leg * 0.08f), 0.032f * scale);
            }
        }

        /// <summary>Kalamar: gövdesi <paramref name="at"/> noktasında, sivri ucu +z, kolları -z yönünde.</summary>
        public static void CatchSquid(MeshKit kit, HarborPalette p, Vector3 at, float scale)
        {
            Vector3 V(float x, float y, float z) => at + new Vector3(x, y, z) * scale;

            kit.Frustum(p.Pink, V(0f, 0f, -0.04f), 0.1f * scale, 0.012f * scale, 0.34f * scale, 7, Quaternion.Euler(90f, 0f, 0f));
            kit.Ball(p.Pink, V(0f, 0f, -0.08f), new Vector3(0.088f, 0.07f, 0.075f) * scale);
            kit.Sheet(p.Coral, V(0f, 0f, 0.32f), V(-0.15f, 0f, 0.17f), V(0f, 0f, 0.14f));
            kit.Sheet(p.Coral, V(0f, 0f, 0.32f), V(0.15f, 0f, 0.17f), V(0f, 0f, 0.14f));
            for (int side = -1; side <= 1; side += 2)
                kit.Ball(p.RockDark, V(side * 0.075f, 0.03f, -0.09f), Vector3.one * (0.026f * scale));
            for (int arm = -2; arm <= 2; arm++)
            {
                Vector3 elbow = V(arm * 0.055f, -0.01f, -0.23f);
                kit.Beam(p.Coral, V(arm * 0.03f, 0f, -0.12f), elbow, 0.03f * scale);
                kit.Beam(p.Coral, elbow, V(arm * 0.085f + (arm % 2) * 0.03f, -0.01f, -0.34f), 0.022f * scale);
            }
        }

        /// <summary>Tahta çerçeveli, ağ örgülü yengeç kafesi; tabanı <paramref name="at"/> noktasında.</summary>
        public static void CrabCage(MeshKit kit, HarborPalette p, Vector3 at, float size)
        {
            Vector3 V(float x, float y, float z) => at + new Vector3(x * 0.34f, y * 0.34f, z * 0.28f) * size;

            for (int y = 0; y <= 1; y++)
            {
                kit.Beam(p.WoodDark, V(-1f, y, -1f), V(1f, y, -1f), 0.07f * size);
                kit.Beam(p.WoodDark, V(-1f, y, 1f), V(1f, y, 1f), 0.07f * size);
                kit.Beam(p.WoodDark, V(-1f, y, -1f), V(-1f, y, 1f), 0.07f * size);
                kit.Beam(p.WoodDark, V(1f, y, -1f), V(1f, y, 1f), 0.07f * size);
            }

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                kit.Beam(p.WoodDark, V(x, 0f, z), V(x, 1f, z), 0.07f * size);

            for (int i = -1; i <= 1; i++)
            {
                float t = i * 0.5f;
                kit.Beam(p.Net, V(t, 0f, -1f), V(t, 1f, -1f), 0.025f * size);
                kit.Beam(p.Net, V(t, 0f, 1f), V(t, 1f, 1f), 0.025f * size);
                kit.Beam(p.Net, V(t, 1f, -1f), V(t, 1f, 1f), 0.025f * size);
            }

            for (int x = -1; x <= 1; x += 2) kit.Beam(p.Net, V(x, 0.5f, -1f), V(x, 0.5f, 1f), 0.025f * size);
            kit.Ball(p.Orange, V(0f, 1.2f, 0f), Vector3.one * (0.07f * size));
        }

        public static void Barrel(MeshKit kit, HarborPalette p, Vector3 at, float scale = 1f)
        {
            kit.Frustum(p.PlankB, at, 0.28f * scale, 0.34f * scale, 0.4f * scale, 9, Quaternion.identity);
            kit.Frustum(p.PlankB, at + Vector3.up * 0.4f * scale, 0.34f * scale, 0.28f * scale, 0.4f * scale, 9,
                Quaternion.identity, p.PlankC);
            kit.Cylinder(p.Metal, at + Vector3.up * 0.18f * scale, 0.335f * scale, 0.06f * scale, 9);
            kit.Cylinder(p.Metal, at + Vector3.up * 0.58f * scale, 0.335f * scale, 0.06f * scale, 9);
        }

        public static void Crate(MeshKit kit, HarborPalette p, Vector3 at, float size, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = at + Vector3.up * size * 0.5f;
            kit.Box(p.PlankC, center, Vector3.one * size, turn);
            kit.Box(p.WoodDark, center + Vector3.up * (size * 0.5f), new Vector3(size * 1.04f, size * 0.08f, size * 0.18f), turn);
            kit.Box(p.WoodDark, center, new Vector3(size * 1.04f, size * 0.14f, size * 1.04f), turn);
        }

        public static void Lantern(MeshKit kit, HarborPalette p, Vector3 at, float height)
        {
            kit.Cylinder(p.WoodDark, at, 0.08f, height, 6);
            kit.Box(p.WoodDark, at + new Vector3(0f, height + 0.03f, 0f), new Vector3(0.34f, 0.06f, 0.34f));
            kit.Box(p.Glow, at + new Vector3(0f, height + 0.2f, 0f), new Vector3(0.22f, 0.28f, 0.22f));
            kit.Frustum(p.Teal, at + new Vector3(0f, height + 0.34f, 0f), 0.26f, 0.02f, 0.18f, 6, Quaternion.identity);
        }

        public static void Buoy(MeshKit kit, HarborPalette p, Vector3 at, float scale = 1f)
        {
            kit.Frustum(p.Red, at + Vector3.down * 0.15f * scale, 0.34f * scale, 0.24f * scale, 0.45f * scale, 8, Quaternion.identity);
            kit.Frustum(p.White, at + Vector3.up * 0.3f * scale, 0.24f * scale, 0.16f * scale, 0.28f * scale, 8, Quaternion.identity);
            kit.Frustum(p.Red, at + Vector3.up * 0.58f * scale, 0.16f * scale, 0.02f, 0.3f * scale, 8, Quaternion.identity);
        }

        /// <summary>Dikdörtgen ağ örgüsü: <paramref name="origin"/> köşesinden iki kenar boyunca.</summary>
        public static void NetGrid(MeshKit kit, Material rope, Vector3 origin, Vector3 across, Vector3 down, int columns, int rows,
            float sag)
        {
            Vector3 P(float u, float v) => origin + across * u + down * v + Vector3.down * (Mathf.Sin(u * Mathf.PI) * sag * v);

            for (int c = 0; c <= columns; c++)
            for (int r = 0; r < rows; r++)
                kit.Beam(rope, P(c / (float)columns, r / (float)rows), P(c / (float)columns, (r + 1) / (float)rows), 0.025f);

            for (int r = 1; r <= rows; r++)
            for (int c = 0; c < columns; c++)
                kit.Beam(rope, P(c / (float)columns, r / (float)rows), P((c + 1) / (float)columns, r / (float)rows), 0.025f);
        }

        // ---------------------------------------------------------------- Kulübe

        public static void Hut(MeshKit kit, HarborPalette p)
        {
            const float w = 3.2f;
            const float d = 2.3f;
            const float h = 1.9f;

            kit.Box(p.WoodDark, new Vector3(0f, 0.09f, 0f), new Vector3(w + 0.25f, 0.18f, d + 0.25f));
            kit.Box(p.Cream, new Vector3(0f, h * 0.5f + 0.1f, 0f), new Vector3(w, h, d));
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                kit.Box(p.Teal, new Vector3(x * w * 0.5f, h * 0.5f + 0.1f, z * d * 0.5f), new Vector3(0.2f, h + 0.04f, 0.2f));
            kit.Box(p.Teal, new Vector3(0f, h + 0.08f, 0f), new Vector3(w + 0.12f, 0.14f, d + 0.12f));

            // Çatı: kapalı üçgen prizma ve üzerinde kiremit şeritleri.
            const float ridge = 1.25f;
            const float over = 0.35f;
            float eave = h + 0.1f;
            float hx = w * 0.5f + over;
            float hz = d * 0.5f + over;
            Vector3 inside = new Vector3(0f, eave + 0.3f, 0f);
            var left = new Vector3(-hx, 0f, 0f);
            var right = new Vector3(hx, 0f, 0f);
            var top = new Vector3(0f, eave + ridge, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var edge = new Vector3(0f, eave, side * hz);
                kit.Face(p.Coral, inside, edge + left, top + left, top + right, edge + right);
                for (int row = 0; row < 4; row += 2)
                {
                    Vector3 lift = new Vector3(0f, 0.025f, side * 0.025f);
                    Vector3 low = Vector3.Lerp(edge, top, row / 4f) + lift;
                    Vector3 high = Vector3.Lerp(edge, top, (row + 1) / 4f) + lift;
                    kit.Face(p.CoralDark, inside, low + left, high + left, high + right, low + right);
                }

                float gx = side * hx;
                kit.Triangle(p.PlankC, inside, new Vector3(gx, eave, -hz), new Vector3(gx, eave + ridge, 0f),
                    new Vector3(gx, eave, hz));
            }

            kit.Face(p.PlankB, inside, new Vector3(-hx, eave, -hz), new Vector3(hx, eave, -hz), new Vector3(hx, eave, hz),
                new Vector3(-hx, eave, hz));

            kit.Beam(p.WoodDark, new Vector3(-hx - 0.05f, eave + ridge + 0.02f, 0f), new Vector3(hx + 0.05f, eave + ridge + 0.02f, 0f), 0.16f);
            kit.Box(p.RockLight, new Vector3(0.95f, eave + ridge * 0.85f, 0.35f), new Vector3(0.34f, 0.9f, 0.34f));

            float front = -d * 0.5f;
            kit.Box(p.WoodDark, new Vector3(-0.65f, 0.82f, front - 0.04f), new Vector3(0.8f, 1.42f, 0.08f));
            kit.Box(p.Straw, new Vector3(-0.4f, 0.8f, front - 0.1f), new Vector3(0.09f, 0.09f, 0.06f));
            kit.Box(p.Teal, new Vector3(0.7f, 1.12f, front - 0.04f), new Vector3(0.86f, 0.74f, 0.08f));
            kit.Box(p.Glow, new Vector3(0.7f, 1.12f, front - 0.08f), new Vector3(0.68f, 0.56f, 0.04f));
            kit.Box(p.Teal, new Vector3(0.7f, 1.12f, front - 0.11f), new Vector3(0.06f, 0.56f, 0.03f));
            kit.Box(p.Teal, new Vector3(0.7f, 1.12f, front - 0.11f), new Vector3(0.68f, 0.06f, 0.03f));
            kit.Box(p.PlankB, new Vector3(0.02f, 1.86f, front - 0.12f), new Vector3(1.1f, 0.46f, 0.08f));
            Fish(kit, p, new Vector3(0.0f, 1.86f, front - 0.2f), Quaternion.Euler(0f, 90f, 0f), 1.15f);

            // Sol duvarda asılı ağ ve can simidi.
            NetGrid(kit, p.Net, new Vector3(-w * 0.5f - 0.07f, 1.7f, -0.8f), new Vector3(0f, 0f, 1.5f), new Vector3(0f, -1.15f, 0f), 6, 5, 0.18f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                float b = (i + 1) / 12f * Mathf.PI * 2f;
                Vector3 c = new Vector3(w * 0.5f + 0.1f, 1.1f, -0.35f);
                kit.Beam(i % 3 == 0 ? p.White : p.Red, c + new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.34f,
                    c + new Vector3(0f, Mathf.Sin(b), Mathf.Cos(b)) * 0.34f, 0.12f);
            }
        }

        // ---------------------------------------------------------------- Tekneler

        public static readonly Section[] CustomerHull =
        {
            new Section(-1.7f, 0.66f, 0.62f, -0.12f),
            new Section(-1.0f, 0.88f, 0.55f, -0.28f),
            new Section(0.45f, 0.88f, 0.55f, -0.3f),
            new Section(1.35f, 0.62f, 0.64f, -0.2f),
            new Section(2.0f, 0.04f, 0.82f, 0.2f)
        };

        public static readonly Section[] FishingHull =
        {
            new Section(-2.15f, 0.86f, 0.82f, -0.2f),
            new Section(-1.4f, 1.05f, 0.72f, -0.34f),
            new Section(0.7f, 1.05f, 0.72f, -0.36f),
            new Section(1.75f, 0.74f, 0.86f, -0.24f),
            new Section(2.45f, 0.04f, 1.12f, 0.24f)
        };

        public static void Rim(MeshKit kit, Material material, Section[] hull, float lift, float thickness, float drop = 0f)
        {
            for (int i = 0; i + 1 < hull.Length; i++)
            {
                Vector3 up = Vector3.up * (lift - drop);
                kit.Beam(material, hull[i].TopLeft + up, hull[i + 1].TopLeft + up, thickness);
                kit.Beam(material, hull[i].TopRight + up, hull[i + 1].TopRight + up, thickness);
            }

            kit.Beam(material, hull[0].TopLeft + Vector3.up * (lift - drop), hull[0].TopRight + Vector3.up * (lift - drop), thickness);
        }

        /// <summary>
        /// Müşteri teknesinin gövde dışındaki parçaları: çizgili tente, müşteri, sepet, flama. Her teknenin müşterisi
        /// farklıdır (person: 0 hasır şapkalı, 1 kaptan şapkalı ak sakallı, 2 uzun saçlı, 3 kel bıyıklı, 4 turist).
        /// </summary>
        public static void CustomerDetails(MeshKit kit, HarborPalette p, int person = 0)
        {
            Rim(kit, p.White, CustomerHull, 0.07f, 0.13f);

            for (int x = -1; x <= 1; x += 2)
            {
                kit.Beam(p.WoodDark, new Vector3(x * 0.62f, 0.55f, -0.55f), new Vector3(x * 0.62f, 1.85f, -0.55f), 0.07f);
                kit.Beam(p.WoodDark, new Vector3(x * 0.62f, 0.55f, 0.45f), new Vector3(x * 0.62f, 1.85f, 0.45f), 0.07f);
            }

            for (int i = 0; i < 5; i++)
                kit.Box(i % 2 == 0 ? p.White : p.Coral, new Vector3(-0.6f + i * 0.3f, 1.9f, -0.05f), new Vector3(0.3f, 0.09f, 1.35f),
                    Quaternion.Euler(0f, 0f, (2 - i) * 3f));

            CustomerPerson(kit, p, person);

            kit.Frustum(p.PlankB, new Vector3(0f, 0.56f, 0.95f), 0.32f, 0.44f, 0.38f, 8, Quaternion.identity, p.WoodDark);
            kit.Cylinder(p.Rope, new Vector3(0f, 0.92f, 0.95f), 0.46f, 0.07f, 8, p.WoodDark);

            kit.Beam(p.WoodDark, new Vector3(0f, 0.6f, -1.62f), new Vector3(0f, 1.55f, -1.72f), 0.06f);
            kit.Sheet(p.Yellow, new Vector3(0f, 1.55f, -1.72f), new Vector3(0f, 1.2f, -1.69f), new Vector3(0f, 1.4f, -2.2f));
        }

        private static void CustomerPerson(MeshKit kit, HarborPalette p, int person)
        {
            Material[] shirts = { p.Blue, p.Green, p.Pink, p.Yellow, p.White };
            float wide = person == 3 ? 1.2f : 1f;
            var head = new Vector3(0f, 1.32f, -1.15f);
            kit.Frustum(shirts[person % shirts.Length], new Vector3(0f, 0.55f, -1.15f), 0.27f * wide, 0.2f * wide, 0.55f, 8,
                Quaternion.identity);
            kit.Ball(person == 2 ? p.PlankB : p.Skin, head, Vector3.one * 0.23f);
            switch (person)
            {
                case 1: // lacivert kaptan şapkası ve ak sakal (yüz teknenin burnuna bakar)
                    kit.Cylinder(p.Navy, head + new Vector3(0f, 0.15f, 0f), 0.25f, 0.14f, 10);
                    kit.Box(p.Navy, head + new Vector3(0f, 0.16f, 0.24f), new Vector3(0.26f, 0.04f, 0.14f));
                    kit.Ball(p.White, head + new Vector3(0f, -0.14f, 0.14f), new Vector3(0.17f, 0.14f, 0.12f));
                    break;
                case 2: // uzun kızıl saç
                    kit.Ball(p.CoralDark, head + new Vector3(0f, 0.08f, -0.05f), new Vector3(0.27f, 0.24f, 0.26f));
                    kit.Ball(p.CoralDark, head + new Vector3(0f, -0.18f, -0.17f), new Vector3(0.2f, 0.24f, 0.13f));
                    kit.Cylinder(p.Teal, head + new Vector3(0f, 0.2f, -0.04f), 0.2f, 0.05f, 10);
                    break;
                case 3: // kel, kara bıyıklı
                    kit.Box(p.WoodDark, head + new Vector3(0f, -0.07f, 0.22f), new Vector3(0.24f, 0.06f, 0.05f));
                    break;
                case 4: // kırmızı kasketli turist
                    kit.Cylinder(p.Red, head + new Vector3(0f, 0.13f, 0f), 0.24f, 0.12f, 10);
                    kit.Box(p.Red, head + new Vector3(0f, 0.15f, 0.26f), new Vector3(0.24f, 0.035f, 0.18f));
                    break;
                default:
                    kit.Cylinder(p.Straw, head + new Vector3(0f, 0.13f, 0f), 0.4f, 0.04f, 10);
                    kit.Frustum(p.Straw, head + new Vector3(0f, 0.17f, 0f), 0.23f, 0.12f, 0.18f, 10, Quaternion.identity);
                    break;
            }

            if (person != 1) kit.Ball(p.WoodDark, head + new Vector3(-0.08f, 0.02f, 0.21f), Vector3.one * 0.032f);
            if (person != 1) kit.Ball(p.WoodDark, head + new Vector3(0.08f, 0.02f, 0.21f), Vector3.one * 0.032f);
        }

        /// <summary>Otomatik balıkçı teknesi: lacivert gövde, turuncu şerit, kaptan köşkü, ağ direği.</summary>
        public static void FishingBoat(MeshKit kit, HarborPalette p)
        {
            kit.Hull(p.Navy, p.PlankC, FishingHull);
            Rim(kit, p.Orange, FishingHull, 0.1f, 0.18f);
            Rim(kit, p.White, FishingHull, 0f, 0.09f, 0.3f);

            // Kaptan köşkü.
            kit.Box(p.White, new Vector3(0f, 1.33f, -1.3f), new Vector3(1.35f, 1.15f, 1.15f));
            kit.Box(p.Marker, new Vector3(0f, 1.5f, -0.71f), new Vector3(1.05f, 0.45f, 0.05f));
            kit.Box(p.Marker, new Vector3(0.69f, 1.5f, -1.3f), new Vector3(0.05f, 0.45f, 0.75f));
            kit.Box(p.Marker, new Vector3(-0.69f, 1.5f, -1.3f), new Vector3(0.05f, 0.45f, 0.75f));
            kit.Box(p.Orange, new Vector3(0f, 1.98f, -1.3f), new Vector3(1.62f, 0.18f, 1.44f));
            kit.Cylinder(p.Red, new Vector3(-0.42f, 2.05f, -1.55f), 0.15f, 0.55f, 8, p.RockDark);
            kit.Beam(p.Metal, new Vector3(0.35f, 2.05f, -1.4f), new Vector3(0.35f, 3.05f, -1.4f), 0.05f);
            kit.Sheet(p.Red, new Vector3(0.35f, 3.05f, -1.4f), new Vector3(0.35f, 2.72f, -1.4f), new Vector3(0.35f, 2.88f, -2.0f));

            // Güvertede balık sandığı.
            kit.Box(p.WoodDark, new Vector3(0f, 0.78f, 1.05f), new Vector3(1.2f, 0.08f, 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                kit.Box(p.PlankB, new Vector3(s * 0.62f, 0.94f, 1.05f), new Vector3(0.08f, 0.34f, 0.98f));
                kit.Box(p.PlankB, new Vector3(0f, 0.94f, 1.05f + s * 0.46f), new Vector3(1.2f, 0.34f, 0.08f));
            }

            // Direk, can simidi ve usturmaçalar.
            kit.Cylinder(p.WoodDark, new Vector3(0f, 0.72f, 0.05f), 0.11f, 1.75f, 8, p.Orange);
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
                kit.Ball(p.RockDark, new Vector3(s * 1.12f, 0.35f, -1.2f + i * 0.95f), new Vector3(0.12f, 0.2f, 0.2f));
        }

        /// <summary>Bomun ucundan sarkan huni biçimli ağ; yerel orijin askı noktasıdır.</summary>
        public static void HangingNet(MeshKit kit, HarborPalette p)
        {
            const int sides = 8;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 bottom = Vector3.down * 2.35f;

                kit.Beam(p.Net, Vector3.zero, da * 0.5f + Vector3.down * 1.15f, 0.03f);
                kit.Beam(p.Net, da * 0.5f + Vector3.down * 1.15f, da * 0.62f + Vector3.down * 1.85f, 0.03f);
                kit.Beam(p.Net, da * 0.62f + Vector3.down * 1.85f, bottom, 0.03f);
                kit.Beam(p.Net, da * 0.25f + Vector3.down * 0.58f, db * 0.25f + Vector3.down * 0.58f, 0.025f);
                kit.Beam(p.Orange, da * 0.5f + Vector3.down * 1.15f, db * 0.5f + Vector3.down * 1.15f, 0.06f);
                kit.Beam(p.Net, da * 0.62f + Vector3.down * 1.85f, db * 0.62f + Vector3.down * 1.85f, 0.025f);
            }
        }
    }
}
