using System.Collections.Generic;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Düz gölgeli low-poly parçaları tek bir meshte, malzeme başına alt mesh olarak biriktirir.</summary>
    internal sealed class MeshKit
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<List<int>> triangles = new List<List<int>>();

        public Material[] Materials => materials.ToArray();
        public int VertexCount => vertices.Count;

        /// <summary>Üçgeni, görünen yüzü <paramref name="inside"/> noktasından uzağa bakacak şekilde ekler.</summary>
        public void Triangle(Material material, Vector3 inside, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f) (b, c) = (c, b);
            Add(material, a, b, c);
        }

        public void Face(Material material, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(material, inside, a, b, c);
            Triangle(material, inside, a, c, d);
        }

        /// <summary>İki yönden de görünen ince üçgen (yelken, kuyruk, kanat).</summary>
        public void Sheet(Material material, Vector3 a, Vector3 b, Vector3 c)
        {
            Add(material, a, b, c);
            Add(material, a, c, b);
        }

        /// <summary>İki yüzü de görünen dörtgen: ön yüz <paramref name="inside"/> noktasından uzağa bakar, arkası ayrı boyanır.</summary>
        public void Panel(Material front, Material back, Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Half(a, b, c);
            Half(a, c, d);

            void Half(Vector3 x, Vector3 y, Vector3 z)
            {
                Vector3 normal = Vector3.Cross(y - x, z - x);
                if (normal.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(normal, (x + y + z) / 3f - inside) < 0f) (y, z) = (z, y);
                Add(front, x, y, z);
                Add(back, x, z, y);
            }
        }

        public void Box(Material material, Vector3 center, Vector3 size) => Box(material, center, size, Quaternion.identity);

        public void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);

            Face(material, center, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Face(material, center, P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1));
            Face(material, center, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
            Face(material, center, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            Face(material, center, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Face(material, center, P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1));
        }

        /// <summary>İki nokta arasında kare kesitli çubuk (direk, halat, ağ ipi).</summary>
        public void Beam(Material material, Vector3 from, Vector3 to, float thickness)
        {
            Vector3 along = to - from;
            if (along.sqrMagnitude < 1e-8f) return;
            Vector3 up = Mathf.Abs(along.normalized.y) > 0.99f ? Vector3.forward : Vector3.up;
            Box(material, (from + to) * 0.5f, new Vector3(thickness, thickness, along.magnitude), Quaternion.LookRotation(along, up));
        }

        /// <summary>Tabanı verilen noktada duran silindir, kesik koni veya koni.</summary>
        public void Frustum(Material material, Vector3 baseCenter, float bottomRadius, float topRadius, float height, int sides,
            Quaternion rotation, Material cap = null)
        {
            Vector3 axis = rotation * Vector3.up;
            Vector3 topCenter = baseCenter + axis * height;
            Vector3 middle = baseCenter + axis * (height * 0.5f);

            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 ra = rotation * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 rb = rotation * new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));

                Vector3 a0 = baseCenter + ra * bottomRadius;
                Vector3 b0 = baseCenter + rb * bottomRadius;
                Vector3 a1 = topCenter + ra * topRadius;
                Vector3 b1 = topCenter + rb * topRadius;

                Face(material, middle, a0, a1, b1, b0);
                if (topRadius > 0.001f) Triangle(cap != null ? cap : material, middle, topCenter, a1, b1);
                if (bottomRadius > 0.001f) Triangle(material, middle, baseCenter, a0, b0);
            }
        }

        public void Cylinder(Material material, Vector3 baseCenter, float radius, float height, int sides = 8, Material cap = null) =>
            Frustum(material, baseCenter, radius, radius, height, sides, Quaternion.identity, cap);

        /// <summary>Yatay halka (satın alma ve balık noktası işaretleri).</summary>
        public void Ring(Material material, Vector3 center, float inner, float outer, int sides)
        {
            Vector3 below = center + Vector3.down;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                float b = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 ra = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 rb = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Face(material, below, center + ra * inner, center + ra * outer, center + rb * outer, center + rb * inner);
            }
        }

        /// <summary>Yirmi yüzlü; <paramref name="jitter"/> ile kaya olur.</summary>
        public void Ball(Material material, Vector3 center, Vector3 radius, float jitter = 0f, int seed = 0)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] p =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] f =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            var random = new System.Random(seed);
            for (int i = 0; i < p.Length; i++)
            {
                float scale = 1f + ((float)random.NextDouble() - 0.5f) * 2f * jitter;
                p[i] = center + Vector3.Scale(p[i].normalized * scale, radius);
            }

            for (int i = 0; i < f.Length; i += 3) Triangle(material, center, p[f[i]], p[f[i + 1]], p[f[i + 2]]);
        }

        /// <summary>Düzensiz çokgen katmanlardan oluşan ada: üstü <paramref name="top"/>, yamaçları sırayla boyanır.</summary>
        public void Island(Material top, Material[] sides, Vector2 center, Vector2 radius, float[] heights, float[] spread,
            int corners, float jitter, int seed)
        {
            var random = new System.Random(seed);
            float[] wobble = new float[corners];
            for (int i = 0; i < corners; i++) wobble[i] = 1f + (float)random.NextDouble() * jitter;

            Vector3 P(int corner, int layer)
            {
                float angle = corner % corners / (float)corners * Mathf.PI * 2f;
                float w = wobble[corner % corners] * spread[layer];
                return new Vector3(center.x + Mathf.Cos(angle) * radius.x * w, heights[layer],
                    center.y + Mathf.Sin(angle) * radius.y * w);
            }

            Vector3 crown = new Vector3(center.x, heights[0], center.y);
            for (int i = 0; i < corners; i++)
            {
                Triangle(top, crown + Vector3.down, crown, P(i, 0), P(i + 1, 0));
                for (int layer = 0; layer + 1 < heights.Length; layer++)
                {
                    Vector3 inside = new Vector3(center.x, (heights[layer] + heights[layer + 1]) * 0.5f, center.y);
                    Face(sides[Mathf.Min(layer, sides.Length - 1)], inside,
                        P(i, layer), P(i, layer + 1), P(i + 1, layer + 1), P(i + 1, layer));
                }
            }
        }

        public struct Section
        {
            public float z;
            public float halfWidth;
            public float deck;
            public float keel;

            public Section(float z, float halfWidth, float deck, float keel)
            {
                this.z = z;
                this.halfWidth = halfWidth;
                this.deck = deck;
                this.keel = keel;
            }

            public Vector3 TopLeft => new Vector3(-halfWidth, deck, z);
            public Vector3 TopRight => new Vector3(halfWidth, deck, z);
            public Vector3 LowLeft => new Vector3(-halfWidth * 0.62f, keel, z);
            public Vector3 LowRight => new Vector3(halfWidth * 0.62f, keel, z);
            public Vector3 Middle => new Vector3(0f, (deck + keel) * 0.5f, z);
        }

        /// <summary>Kesitlerden tekne gövdesi (baş +Z).</summary>
        public void Hull(Material sides, Material deck, Section[] sections)
        {
            for (int i = 0; i + 1 < sections.Length; i++)
            {
                Section a = sections[i];
                Section b = sections[i + 1];
                Vector3 inside = (a.Middle + b.Middle) * 0.5f;
                Face(sides, inside, a.TopLeft, a.LowLeft, b.LowLeft, b.TopLeft);
                Face(sides, inside, a.TopRight, a.LowRight, b.LowRight, b.TopRight);
                Face(sides, inside, a.LowLeft, a.LowRight, b.LowRight, b.LowLeft);
                Face(deck, inside, a.TopLeft, a.TopRight, b.TopRight, b.TopLeft);
            }

            Section stern = sections[0];
            Section bow = sections[sections.Length - 1];
            Face(sides, stern.Middle + Vector3.forward * 0.1f, stern.TopLeft, stern.LowLeft, stern.LowRight, stern.TopRight);
            Face(sides, bow.Middle + Vector3.back * 0.1f, bow.TopLeft, bow.LowLeft, bow.LowRight, bow.TopRight);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.subMeshCount = materials.Count;
            for (int i = 0; i < materials.Count; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Add(Material material, Vector3 a, Vector3 b, Vector3 c)
        {
            int slot = materials.IndexOf(material);
            if (slot < 0)
            {
                slot = materials.Count;
                materials.Add(material);
                triangles.Add(new List<int>());
            }

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles[slot].Add(start);
            triangles[slot].Add(start + 1);
            triangles[slot].Add(start + 2);
        }
    }
}
