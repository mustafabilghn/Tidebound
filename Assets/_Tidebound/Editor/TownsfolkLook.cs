using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tidebound.EditorTools.FishermanLook;

namespace Tidebound.EditorTools
{
    internal enum NpcHair { Short, SidePart, Slick, Bald, Curly, Afro, Bun, Ponytail, Long, Bob, Spiky }
    internal enum NpcBeard { None, Mustache, Full, Goatee }
    internal enum NpcHat { None, Cap, SunHat, Beanie, Headband, Flower, Fedora, SailorCap }
    internal enum NpcOutfit { Shirt, Stripes, Apron, Vest, Suit, Dress, Waiter, Overalls, Chef }
    internal enum NpcGlasses { None, Round, Shades }

    /// <summary>Bir NPC'nin görünümü: ten, saç, sakal, şapka, kıyafet ve boy/en.</summary>
    internal sealed class NpcLook
    {
        public string Id;
        public bool Woman;
        public Color Skin, Hair, Top, Trim, Pants, Shoes, Accent, Hat;
        public NpcHair Style;
        public NpcBeard Beard;
        public NpcHat Wear;
        public NpcOutfit Outfit;
        public NpcGlasses Glasses;
        public bool ShortSleeves, Shorts;
        public float Height = 1f, Width = 1f;
    }

    /// <summary>
    /// KayKit Rogue iskeletinden birbirine benzemeyen kasaba halkı üretir. Balıkçıda olduğu gibi özgün FBX değişmez:
    /// özgün saç ve süsler atılır, saç, yüz, şapka ve kıyafet parçaları kodla eklenir, renkler kişiye özel paletten
    /// gelir. İskelet aynı kaldığı için animasyonlar ve tabak tutma pozu olduğu gibi çalışır.
    /// </summary>
    internal sealed class TownsfolkLook
    {
        private enum Slot { Skin, Top, Trim, Pants, Shoes, Hair, Eye, Accent, Hat, HatTrim, White, Gold, Lips, Dark }

        private const int Columns = 16;
        private static readonly Vector3 HeadCenter = new Vector3(0f, 1.62f, 0f);

        private readonly NpcLook look;
        private readonly List<Vector3> face = new List<Vector3>();
        private readonly List<Vector3> head = new List<Vector3>();
        private readonly List<Vector3> torso = new List<Vector3>();
        private readonly List<(Shape shape, Slot slot)> headParts = new List<(Shape, Slot)>();
        private readonly List<(Shape shape, Slot slot)> bodyParts = new List<(Shape, Slot)>();

        private TownsfolkLook(NpcLook look) => this.look = look;

        /// <summary>Yeni oluşturulmuş (henüz poz verilmemiş) karakter örneğine uygulanır.</summary>
        public static void Apply(GameObject character, NpcLook look, float scale)
        {
            new TownsfolkLook(look).Build(character.transform);
            character.transform.localScale = new Vector3(look.Width, look.Height, look.Width) * scale;
        }

        private void Build(Transform character)
        {
            Material material = PaletteMaterial();
            var kept = new List<(SkinnedMeshRenderer renderer, List<(int index, Slot slot)> corners)>();
            foreach (SkinnedMeshRenderer renderer in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.name == "Rogue_Cape")
                {
                    renderer.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.gameObject);
                    continue;
                }

                kept.Add((renderer, Classify(character, renderer)));
            }

            MakeFace();
            MakeBeard();
            MakeHair();
            MakeHat();
            MakeGlasses();
            MakeOutfit();

            foreach (var (renderer, corners) in kept)
            {
                List<(Shape, Slot)> parts = renderer.name == "Rogue_Head" ? headParts
                    : renderer.name == "Rogue_Body" ? bodyParts : null;
                Rebuild(character, renderer, corners, parts, renderer.name == "Rogue_Head");
                renderer.sharedMaterials = new[] { material };
                Bounds bounds = renderer.localBounds;
                bounds.Expand(0.6f); // saç ve şapka özgün sınırların dışına taşar
                renderer.localBounds = bounds;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        // ---------------------------------------------------------------- Özgün parçalar

        private Slot Sleeve => look.Outfit == NpcOutfit.Vest || look.Outfit == NpcOutfit.Waiter ? Slot.White
            : look.Outfit == NpcOutfit.Overalls ? Slot.Trim : Slot.Top;

        /// <summary>Boyundaki atkı parçası: aşçıda fular, takımlarda gömlek yakası, ötekilerde giysiyle aynı.</summary>
        private Slot Collar => look.Outfit == NpcOutfit.Chef ? Slot.Accent
            : look.Outfit == NpcOutfit.Suit || look.Outfit == NpcOutfit.Vest || look.Outfit == NpcOutfit.Waiter ? Slot.White
            : look.Outfit == NpcOutfit.Overalls ? Slot.Trim : Slot.Top;

        private List<(int, Slot)> Classify(Transform character, SkinnedMeshRenderer renderer)
        {
            Mesh mesh = renderer.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            Matrix4x4 map = character.worldToLocalMatrix * renderer.transform.localToWorldMatrix;

            float Bone(string name, System.Func<Vector3, float> axis)
            {
                Transform bone = renderer.bones.FirstOrDefault(b => b.name == name);
                return bone == null ? float.NaN : axis(character.InverseTransformPoint(bone.position));
            }

            float elbow = Bone("lowerarm.l", v => Mathf.Abs(v.x));
            if (float.IsNaN(elbow)) elbow = Bone("lowerarm.r", v => Mathf.Abs(v.x));
            float knee = Bone("lowerleg.l", v => v.y);
            if (float.IsNaN(knee)) knee = Bone("lowerleg.r", v => v.y);

            int count = triangles.Length / 3;
            var cell = new int[count];
            var parent = new int[count];
            var first = new Dictionary<(int, Vector3Int), int>();

            int Find(int i)
            {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }

            for (int t = 0; t < count; t++)
            {
                parent[t] = t;
                Vector2 centre = (uv[triangles[t * 3]] + uv[triangles[t * 3 + 1]] + uv[triangles[t * 3 + 2]]) / 3f;
                cell[t] = Mathf.Clamp((int)((1f - centre.y) * 4f), 0, 3) * 8 + Mathf.Clamp((int)(centre.x * 8f), 0, 7);
                for (int k = 0; k < 3; k++)
                {
                    var key = (cell[t], Vector3Int.RoundToInt(vertices[triangles[t * 3 + k]] * 1000f));
                    if (first.TryGetValue(key, out int other)) parent[Find(t)] = Find(other);
                    else first[key] = t;
                }
            }

            var islands = new Dictionary<int, (Bounds bounds, int size)>();
            for (int t = 0; t < count; t++)
            {
                int island = Find(t);
                Vector3 start = map.MultiplyPoint3x4(vertices[triangles[t * 3]]);
                if (!islands.TryGetValue(island, out var data)) data = (new Bounds(start, Vector3.zero), 0);
                for (int k = 0; k < 3; k++) data.bounds.Encapsulate(map.MultiplyPoint3x4(vertices[triangles[t * 3 + k]]));
                data.size++;
                islands[island] = data;
            }

            var corners = new List<(int, Slot)>();
            for (int t = 0; t < count; t++)
            {
                var (bounds, size) = islands[Find(t)];
                int c = cell[t];
                Vector3 a = map.MultiplyPoint3x4(vertices[triangles[t * 3]]);
                Vector3 b = map.MultiplyPoint3x4(vertices[triangles[t * 3 + 1]]);
                Vector3 d = map.MultiplyPoint3x4(vertices[triangles[t * 3 + 2]]);
                Vector3 middle = (a + b + d) / 3f;
                Slot? slot = null;

                if (renderer.name.StartsWith("Rogue_Arm"))
                {
                    bool bare = c == 0 || c == 23 || c == 3 || look.ShortSleeves && Mathf.Abs(middle.x) > elbow + 0.02f;
                    slot = bare ? Slot.Skin : c == 9 ? Slot.Trim : Sleeve;
                }
                else if (renderer.name.StartsWith("Rogue_Leg"))
                {
                    bool bare = look.Outfit == NpcOutfit.Dress || look.Shorts && middle.y < knee;
                    slot = c == 19 ? Slot.Shoes : bare ? Slot.Skin : Slot.Pants;
                }
                else if (renderer.name == "Rogue_Head")
                {
                    if (c == 0)
                    {
                        head.AddRange(new[] { a, b, d });
                        if (Mathf.Abs(bounds.center.x) < 0.35f) face.AddRange(new[] { a, b, d }); // kulaklar hariç
                        bool napeEdge = middle.z < -0.26f && middle.y < 1.42f && Mathf.Abs(middle.x) < 0.32f;
                        if (!napeEdge) slot = Slot.Skin;
                    }
                }
                else
                {
                    bool belt = c == 5 && size > 100;
                    if (c == 8) slot = look.Outfit == NpcOutfit.Overalls && middle.y > 0.7f ? Slot.Trim : Slot.Top;
                    else if (c == 9) slot = Collar;
                    else if (c == 15) slot = look.Outfit == NpcOutfit.Dress ? Slot.Top : Slot.Pants;
                    else if (belt) slot = look.Outfit == NpcOutfit.Dress ? Slot.Accent : Slot.Trim;
                    else if (c == 6 || c == 3) slot = Slot.Top; // keseler giysiye karışsın
                    if (c == 8 || c == 9 || belt) torso.AddRange(new[] { a, b, d });
                }

                if (slot.HasValue)
                    for (int k = 0; k < 3; k++) corners.Add((triangles[t * 3 + k], slot.Value));
            }

            return corners;
        }

        private void Rebuild(Transform character, SkinnedMeshRenderer renderer, List<(int index, Slot slot)> corners,
            List<(Shape shape, Slot slot)> parts, bool rigidToHead)
        {
            Mesh source = renderer.sharedMesh;
            Vector3[] vertices = source.vertices;
            Vector3[] normals = source.normals;
            Vector2[] uv = source.uv;
            BoneWeight[] weights = source.boneWeights;
            Matrix4x4 map = character.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            Matrix4x4 back = map.inverse;

            var newVertices = new List<Vector3>();
            var newNormals = new List<Vector3>();
            var newUv = new List<Vector2>();
            var newWeights = new List<BoneWeight>();
            var newTriangles = new List<int>();
            var lookup = new Dictionary<(int, Slot), int>();

            foreach (var (index, slot) in corners)
            {
                if (!lookup.TryGetValue((index, slot), out int at))
                {
                    at = newVertices.Count;
                    lookup[(index, slot)] = at;
                    float cellBottom = 1f - (Mathf.Clamp((int)((1f - uv[index].y) * 4f), 0, 3) + 1) / 4f;
                    newVertices.Add(vertices[index]);
                    newNormals.Add(normals[index]);
                    newUv.Add(PaletteUv(slot, (uv[index].y - cellBottom) * 4f));
                    newWeights.Add(weights[index]);
                }

                newTriangles.Add(at);
            }

            if (parts != null)
            {
                int headBone = System.Array.FindIndex(renderer.bones, bone => bone.name == "head");
                if (rigidToHead && headBone < 0) throw new System.InvalidOperationException("Baş kemiği bulunamadı.");
                Vector3[] posed = vertices.Select(v => map.MultiplyPoint3x4(v)).ToArray();

                foreach (var (shape, slot) in parts)
                {
                    var temporary = new Mesh();
                    temporary.SetVertices(shape.Vertices);
                    temporary.SetTriangles(shape.Triangles, 0);
                    temporary.RecalculateNormals();
                    temporary.RecalculateBounds();
                    Vector3[] shapeNormals = temporary.normals;
                    Bounds bounds = temporary.bounds;
                    Object.DestroyImmediate(temporary);

                    int start = newVertices.Count;
                    for (int i = 0; i < shape.Vertices.Count; i++)
                    {
                        Vector3 point = shape.Vertices[i];
                        newVertices.Add(back.MultiplyPoint3x4(point));
                        newNormals.Add(back.MultiplyVector(shapeNormals[i]).normalized);
                        float height = Mathf.InverseLerp(bounds.min.y, bounds.max.y, point.y);
                        newUv.Add(PaletteUv(slot, Mathf.Lerp(0.2f, 0.85f, height)));
                        newWeights.Add(rigidToHead
                            ? new BoneWeight { boneIndex0 = headBone, weight0 = 1f }
                            : weights[Nearest(posed, point)]);
                    }

                    newTriangles.AddRange(shape.Triangles.Select(t => start + t));
                }
            }

            string part = renderer.name.Replace("Rogue_", "");
            // Kollar ve bacaklar yalnız renk yerine göre değişir; aynı dağılım aynı mesh'i paylaşır.
            string key = parts != null ? look.Id + part
                : part.StartsWith("Arm") ? $"{part}{Sleeve}{(look.ShortSleeves ? "Short" : "")}"
                : $"{part}{(look.Outfit == NpcOutfit.Dress ? "Bare" : look.Shorts ? "Shorts" : "")}";
            Matrix4x4[] bindposes = source.bindposes;
            renderer.sharedMesh = HarborAssets.Fill("Npc" + key, mesh =>
            {
                mesh.SetVertices(newVertices);
                mesh.SetNormals(newNormals);
                mesh.SetUVs(0, newUv);
                mesh.boneWeights = newWeights.ToArray();
                mesh.bindposes = bindposes;
                mesh.SetTriangles(newTriangles, 0);
                mesh.RecalculateBounds();
            });
        }

        // ---------------------------------------------------------------- Renk paleti

        private static Vector2 PaletteUv(Slot slot, float height) =>
            new Vector2(((int)slot + 0.5f) / Columns, Mathf.Clamp(height, 0.02f, 0.98f));

        private Material PaletteMaterial()
        {
            // Slot sırasıyla.
            Color[] colors =
            {
                look.Skin, look.Top, look.Trim, look.Pants, look.Shoes, look.Hair, new Color(0.09f, 0.09f, 0.11f),
                look.Accent, look.Hat, look.Accent, new Color(0.95f, 0.94f, 0.91f), new Color(1f, 0.77f, 0.18f),
                look.Woman ? Color.Lerp(look.Skin, new Color(0.82f, 0.18f, 0.26f), 0.72f) : look.Skin * 0.62f,
                new Color(0.1f, 0.1f, 0.13f)
            };

            var palette = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            int width = palette.width / Columns;
            for (int column = 0; column < Columns; column++)
            for (int y = 0; y < palette.height; y++)
            {
                float height = (y + 0.5f) / palette.height;
                float shade = column == (int)Slot.Skin ? Mathf.Lerp(0.92f, 1.06f, height) : Mathf.Lerp(0.82f, 1.1f, height);
                Color color = column < colors.Length ? colors[column] * shade : Color.black;
                color.a = 1f;
                for (int x = 0; x < width; x++) palette.SetPixel(column * width + x, y, color);
            }

            HarborAssets.EnsureFolder(HarborAssets.Root + "/Textures");
            string path = $"{HarborAssets.Root}/Textures/npc_{look.Id.ToLowerInvariant()}.png";
            HarborAssets.WriteIfChanged(path, palette.EncodeToPNG());
            Object.DestroyImmediate(palette);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return HarborAssets.Textured("Npc" + look.Id, path);
        }

        // ---------------------------------------------------------------- Yüz ve sakal

        private float FaceDepth(float x, float y)
        {
            float distance = Hit(face, new Vector3(x, y, 2f), Vector3.back, false);
            return distance < 0f ? 0.40f : 2f - distance;
        }

        private Vector3 OnFace(float x, float y, float lift) => new Vector3(x, y, FaceDepth(x, y) + lift);

        private void HeadTube(Slot slot, float depth, int steps, Vector3[] keys, params float[] radii) =>
            headParts.Add((Tube(keys, radii, depth, p => p - HeadCenter, steps), slot));

        private void HeadBall(Slot slot, Vector3 at, Vector3 radius, Quaternion? turn = null) =>
            headParts.Add((Ellipsoid(at, radius, turn ?? Quaternion.identity), slot));

        private void MakeFace()
        {
            float brow = look.Woman ? 0.022f : 0.038f;
            foreach (float side in new[] { -1f, 1f })
            {
                HeadBall(Slot.Eye, new Vector3(side * 0.19f, 1.60f, 0.405f), new Vector3(0.052f, 0.064f, 0.034f),
                    Quaternion.Euler(0f, side * 17f, 0f));
                HeadTube(Slot.Hair, 0.7f, 8, new[]
                {
                    OnFace(side * 0.085f, 1.712f, 0.008f), OnFace(side * 0.180f, 1.742f, 0.014f),
                    OnFace(side * 0.290f, 1.700f, 0.004f)
                }, 0.012f, brow, 0.006f);
                if (look.Woman)
                    HeadTube(Slot.Dark, 0.8f, 6, new[]
                    {
                        OnFace(side * 0.185f, 1.665f, 0.03f), OnFace(side * 0.240f, 1.650f, 0.022f),
                        OnFace(side * 0.285f, 1.668f, 0.012f)
                    }, 0.016f, 0.018f, 0.004f);
            }

            if (look.Beard == NpcBeard.Mustache || look.Beard == NpcBeard.Full) return;
            float thick = look.Woman ? 0.024f : 0.014f;
            HeadTube(Slot.Lips, 0.8f, 8, new[]
            {
                OnFace(-0.085f, 1.418f, 0.004f), OnFace(0f, 1.398f, 0.018f), OnFace(0.085f, 1.418f, 0.004f)
            }, 0.006f, thick, 0.006f);
        }

        private void MakeBeard()
        {
            if (look.Beard == NpcBeard.None) return;
            if (look.Beard == NpcBeard.Goatee)
            {
                HeadBall(Slot.Hair, OnFace(0f, 1.31f, -0.01f), new Vector3(0.105f, 0.085f, 0.055f));
                return;
            }

            foreach (float side in new[] { -1f, 1f })
                HeadTube(Slot.Hair, 0.72f, 10, new[]
                {
                    OnFace(0f, 1.455f, 0.012f), OnFace(side * 0.072f, 1.450f, 0.026f),
                    OnFace(side * 0.140f, 1.415f, 0.022f), OnFace(side * 0.225f, 1.400f, 0.012f)
                }, 0.034f, 0.052f, 0.034f, 0.003f);
            if (look.Beard != NpcBeard.Full) return;

            const int rowCount = 9, columnCount = 25;
            var rows = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++) rows[i] = new Vector3[columnCount];

            float Jaw(float degrees, float y)
            {
                float radius = Hit(face, new Vector3(0f, y, 0.02f), Radial(degrees), true);
                return radius >= 0f ? radius : Hit(face, new Vector3(0f, 1.45f, 0.02f), Radial(degrees), true);
            }

            for (int j = 0; j < columnCount; j++)
            {
                float degrees = Mathf.Lerp(-83f, 83f, j / (columnCount - 1f));
                float side = Mathf.Abs(degrees);
                float top = Curve(side, 0f, 1.365f, 16f, 1.372f, 29f, 1.43f, 47f, 1.46f, 62f, 1.46f, 74f, 1.55f, 83f, 1.67f);
                float bottom = Curve(side, 0f, 1.21f, 25f, 1.225f, 45f, 1.27f, 65f, 1.37f, 83f, 1.52f);
                for (int i = 0; i < rowCount; i++)
                {
                    float s = i / (rowCount - 1f);
                    float y = Mathf.Lerp(top, bottom, s);
                    float radius = y >= 1.33f ? Jaw(degrees, y) : Jaw(degrees, 1.33f) * (1f - 0.45f * Mathf.Pow((1.33f - y) / 0.2f, 2f));
                    float bulge = 0.065f * Mathf.Sqrt(Mathf.Sin(Mathf.PI * (0.08f + 0.84f * s))) *
                                  Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(83f, 40f, side));
                    bool edge = i == 0 || j == 0 || j == columnCount - 1;
                    radius = i == rowCount - 1 ? radius * 0.72f : edge ? radius - 0.012f : radius + bulge;
                    rows[i][j] = new Vector3(0f, y, 0.02f) + Radial(degrees) * radius;
                }
            }

            var beard = new Shape();
            Grid(beard, rows, false);
            headParts.Add((beard, Slot.Hair));
        }

        // ---------------------------------------------------------------- Saç

        private static Vector3 Direction(float azimuth, float elevation) =>
            Quaternion.Euler(-elevation, azimuth, 0f) * Vector3.forward;

        private float SkullRadius(Vector3 d, float lift)
        {
            float depth = d.z > 0f ? 0.40f : 0.44f;
            float radius = 1f / Mathf.Sqrt(d.x * d.x / (0.462f * 0.462f) + d.y * d.y / (0.40f * 0.40f) +
                                           d.z * d.z / (depth * depth));
            float skull = Hit(face, HeadCenter, d, true);
            return skull > 0f ? Mathf.Max(radius * 0.96f, skull + lift) : radius;
        }

        /// <summary>
        /// Kafatasını örten başlık. Saç çizgisi (yön açısı, yükseklik açısı) çiftleriyle verilir; özgün saç atılınca
        /// açık kalan yerlerin altına iner, böylece içi görünmez. Kel kafada ten rengiyle kullanılır.
        /// </summary>
        private void Skullcap(Slot slot, float lift, float volume, bool ridges, params float[] hairline)
        {
            const int rowCount = 16, columnCount = 36;
            var raw = new float[columnCount];
            for (int j = 0; j < columnCount; j++)
            {
                float azimuth = j * 360f / columnCount;
                raw[j] = Curve(Mathf.Abs(Mathf.DeltaAngle(0f, azimuth)), hairline);
                for (float elevation = -36f; elevation < raw[j]; elevation += 3f)
                {
                    if (Hit(head, HeadCenter, Direction(azimuth, elevation), true) >= 0f) continue;
                    raw[j] = elevation - 7f;
                    break;
                }
            }

            var rows = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++)
            {
                rows[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    float low = Mathf.Min(raw[j], (raw[(j + columnCount - 1) % columnCount] + raw[(j + 1) % columnCount]) * 0.5f);
                    float elevation = Mathf.Lerp(90f, low, i / (rowCount - 1f));
                    Vector3 d = Direction(j * 360f / columnCount, elevation);
                    float radius = SkullRadius(d, lift) + volume * Mathf.Clamp01(d.y);
                    if (i == rowCount - 1)
                    {
                        float skull = Hit(face, HeadCenter, d, true);
                        radius = skull > 0f ? skull - 0.012f : radius * 0.84f;
                    }
                    else if (ridges && i > 1 && i < rowCount - 2) radius += j % 2 == 0 ? 0.008f : -0.006f;

                    rows[i][j] = HeadCenter + d * radius;
                }
            }

            var cap = new Shape();
            Grid(cap, rows, true);
            headParts.Add((cap, slot));
            HeadBall(Slot.Skin, new Vector3(0f, 1.62f, -0.01f), new Vector3(0.365f, 0.325f, 0.34f));
        }

        /// <summary>Yanlardan ve arkadan sarkan saç perdesi; iki yüzlüdür.</summary>
        private void Curtain(float from, float bottom, float flare)
        {
            const int rowCount = 9, columnCount = 25;
            var outer = new Vector3[rowCount][];
            var inner = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++) inner[i] = new Vector3[columnCount];
            for (int i = 0; i < rowCount; i++)
            {
                float s = i / (rowCount - 1f);
                float y = Mathf.Lerp(1.74f, bottom, s);
                outer[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    float azimuth = Mathf.Lerp(from, 360f - from, j / (columnCount - 1f));
                    float radius = Curve(s, 0f, 0.455f, 0.35f, 0.49f, 0.75f, 0.47f + flare, 1f, 0.40f + flare);
                    if (j % 3 == 0) radius += 0.012f;
                    var at = new Vector3(0f, y, -0.02f) + Radial(azimuth) * radius;
                    outer[i][j] = at;
                    inner[rowCount - 1 - i][j] = new Vector3(0f, y, -0.02f) + Radial(azimuth) * (radius - 0.05f);
                }
            }

            var shell = new Shape();
            Grid(shell, outer, false);
            Grid(shell, inner, false);
            headParts.Add((shell, Slot.Hair));
        }

        /// <summary>Kel kafada şakaklardan enseye inen saç: yanlarda dar, arkada geniş.</summary>
        private void Fringe()
        {
            const int rowCount = 7, columnCount = 25;
            var rows = new Vector3[rowCount][];
            for (int i = 0; i < rowCount; i++) rows[i] = new Vector3[columnCount];
            for (int j = 0; j < columnCount; j++)
            {
                float azimuth = Mathf.Lerp(76f, 284f, j / (columnCount - 1f));
                float side = Mathf.Abs(Mathf.DeltaAngle(0f, azimuth));
                float top = Curve(side, 76f, 14f, 100f, 17f, 140f, 12f, 180f, 10f);
                float bottom = Curve(side, 76f, 2f, 100f, -14f, 130f, -42f, 180f, -52f);
                for (int i = 0; i < rowCount; i++)
                {
                    Vector3 d = Direction(azimuth, Mathf.Lerp(top, bottom, i / (rowCount - 1f)));
                    bool edge = i == 0 || i == rowCount - 1 || j == 0 || j == columnCount - 1;
                    rows[i][j] = HeadCenter + d * (SkullRadius(d, 0.02f) + (edge ? 0f : 0.03f));
                }
            }

            var hair = new Shape();
            Grid(hair, rows, false);
            headParts.Add((hair, Slot.Hair));
        }

        private void MakeHair()
        {
            float[] shortLine = { 0f, 44f, 45f, 36f, 74f, 22f, 90f, 12f, 108f, -22f, 130f, -48f, 180f, -56f };
            float[] highLine = { 0f, 52f, 45f, 42f, 74f, 22f, 90f, 10f, 108f, -22f, 130f, -46f, 180f, -52f };
            float[] womanLine = { 0f, 38f, 45f, 28f, 74f, 6f, 90f, -6f, 108f, -28f, 130f, -48f, 180f, -56f };

            switch (look.Style)
            {
                case NpcHair.Short:
                    Skullcap(Slot.Hair, 0.022f, 0f, true, shortLine);
                    break;

                case NpcHair.SidePart:
                    Skullcap(Slot.Hair, 0.026f, 0.02f, true, shortLine);
                    HeadTube(Slot.Hair, 0.65f, 12, new[]
                    {
                        new Vector3(-0.27f, 1.86f, 0.30f), new Vector3(-0.02f, 1.93f, 0.40f),
                        new Vector3(0.22f, 1.88f, 0.38f), new Vector3(0.40f, 1.74f, 0.24f)
                    }, 0.03f, 0.11f, 0.095f, 0.03f);
                    break;

                case NpcHair.Slick:
                    Skullcap(Slot.Hair, 0.028f, 0.035f, false, highLine);
                    break;

                case NpcHair.Bald:
                    Skullcap(Slot.Skin, 0.002f, 0f, false, shortLine);
                    Fringe();
                    break;

                case NpcHair.Curly:
                    Skullcap(Slot.Hair, 0.02f, 0f, false, womanLine);
                    for (int ring = 0; ring < 5; ring++)
                    for (int i = 0; i < 14; i++)
                    {
                        float azimuth = i * 360f / 14f + ring * 13f;
                        float side = Mathf.Abs(Mathf.DeltaAngle(0f, azimuth));
                        float elevation = -26f + ring * 24f;
                        if (elevation < Curve(side, womanLine) + 8f) continue;
                        Vector3 d = Direction(azimuth, elevation);
                        HeadBall(Slot.Hair, HeadCenter + d * (SkullRadius(d, 0.02f) + 0.035f), Vector3.one * 0.092f);
                    }

                    break;

                case NpcHair.Afro:
                    Skullcap(Slot.Hair, 0.05f, 0.1f, false, womanLine);
                    for (int ring = 0; ring < 5; ring++)
                    for (int i = 0; i < 11; i++)
                    {
                        float azimuth = i * 360f / 11f + ring * 17f;
                        float side = Mathf.Abs(Mathf.DeltaAngle(0f, azimuth));
                        float elevation = -14f + ring * 22f;
                        if (elevation < Curve(side, womanLine) + 6f) continue;
                        Vector3 d = Direction(azimuth, elevation);
                        HeadBall(Slot.Hair, HeadCenter + d * (SkullRadius(d, 0.02f) + 0.11f), Vector3.one * 0.165f);
                    }

                    HeadBall(Slot.Hair, new Vector3(0f, 2.13f, -0.04f), new Vector3(0.27f, 0.17f, 0.26f));
                    break;

                case NpcHair.Bun:
                    Skullcap(Slot.Hair, 0.024f, 0.01f, true, womanLine);
                    HeadBall(Slot.Hair, HeadCenter + Direction(180f, 48f) * 0.5f, new Vector3(0.2f, 0.18f, 0.18f));
                    HeadBall(Slot.Accent, HeadCenter + Direction(180f, 43f) * 0.44f, new Vector3(0.17f, 0.06f, 0.15f),
                        Quaternion.Euler(-45f, 0f, 0f));
                    break;

                case NpcHair.Ponytail:
                    Skullcap(Slot.Hair, 0.024f, 0.012f, true, womanLine);
                    HeadTube(Slot.Hair, 0.8f, 14, new[]
                    {
                        new Vector3(0f, 1.83f, -0.38f), new Vector3(0f, 1.75f, -0.62f), new Vector3(0f, 1.45f, -0.62f),
                        new Vector3(0f, 1.15f, -0.52f)
                    }, 0.08f, 0.17f, 0.13f, 0.02f);
                    HeadBall(Slot.Accent, new Vector3(0f, 1.82f, -0.46f), new Vector3(0.1f, 0.1f, 0.07f));
                    break;

                case NpcHair.Long:
                    Skullcap(Slot.Hair, 0.026f, 0.02f, true, womanLine);
                    Curtain(72f, 1.10f, 0.05f);
                    break;

                case NpcHair.Bob:
                    Skullcap(Slot.Hair, 0.028f, 0.025f, true, womanLine);
                    Curtain(66f, 1.36f, 0.04f);
                    break;

                case NpcHair.Spiky:
                    Skullcap(Slot.Hair, 0.02f, 0f, true, highLine);
                    for (int i = 0; i < 11; i++)
                    {
                        Vector3 d = i == 0 ? Vector3.up
                            : Direction((i - 1) * 36f, (i % 2 == 0 ? 48f : 62f));
                        Vector3 root = HeadCenter + d * (SkullRadius(d, 0.02f) - 0.03f);
                        Vector3 tip = root + (d + new Vector3(0f, 0.3f, 0.35f)).normalized * 0.2f;
                        HeadTube(Slot.Hair, 1f, 3, new[] { root, tip }, 0.085f, 0.004f);
                    }

                    break;
            }
        }

        // ---------------------------------------------------------------- Şapka ve gözlük

        /// <summary>(yarıçap, yükseklik) kesitini baş çevresinde döndürür.</summary>
        private void Band(Slot slot, params Vector2[] section)
        {
            const int steps = 28;
            var rows = new Vector3[section.Length][];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = new Vector3[steps];
                for (int j = 0; j < steps; j++)
                {
                    Vector3 ring = Radial(j * 360f / steps) * section[i].x;
                    rows[i][j] = new Vector3(ring.x, section[i].y, ring.z - 0.01f);
                }
            }

            var shape = new Shape();
            Grid(shape, rows, true);
            headParts.Add((shape, slot));
        }

        private static Vector2 V(float radius, float y) => new Vector2(radius, y);

        private void MakeHat()
        {
            switch (look.Wear)
            {
                case NpcHat.Cap:
                    Band(Slot.Hat, V(0.001f, 2.17f), V(0.25f, 2.14f), V(0.41f, 2.05f), V(0.485f, 1.90f), V(0.49f, 1.82f),
                        V(0.45f, 1.82f));
                    HeadBall(Slot.Hat, new Vector3(0f, 1.845f, 0.50f), new Vector3(0.3f, 0.028f, 0.23f),
                        Quaternion.Euler(8f, 0f, 0f));
                    HeadBall(Slot.HatTrim, new Vector3(0f, 2.17f, 0f), new Vector3(0.055f, 0.03f, 0.055f));
                    break;

                case NpcHat.Beanie:
                    Band(Slot.Hat, V(0.001f, 2.25f), V(0.26f, 2.20f), V(0.44f, 2.06f), V(0.50f, 1.90f));
                    Band(Slot.HatTrim, V(0.50f, 1.92f), V(0.535f, 1.90f), V(0.535f, 1.80f), V(0.47f, 1.79f));
                    HeadBall(Slot.HatTrim, new Vector3(0f, 2.28f, 0f), Vector3.one * 0.085f);
                    break;

                case NpcHat.SunHat:
                    Band(Slot.Hat, V(0.001f, 2.20f), V(0.28f, 2.18f), V(0.42f, 2.07f), V(0.48f, 1.90f));
                    Band(Slot.HatTrim, V(0.485f, 1.98f), V(0.51f, 1.97f), V(0.52f, 1.90f), V(0.49f, 1.89f));
                    Band(Slot.Hat, V(0.46f, 1.915f), V(0.78f, 1.85f), V(0.77f, 1.82f), V(0.45f, 1.86f));
                    break;

                case NpcHat.Fedora:
                    Band(Slot.Hat, V(0.001f, 2.22f), V(0.20f, 2.27f), V(0.36f, 2.22f), V(0.45f, 1.93f));
                    Band(Slot.HatTrim, V(0.445f, 2.03f), V(0.475f, 2.02f), V(0.49f, 1.93f), V(0.45f, 1.925f));
                    Band(Slot.Hat, V(0.44f, 1.94f), V(0.66f, 1.915f), V(0.665f, 1.885f), V(0.43f, 1.89f));
                    break;

                case NpcHat.SailorCap:
                    Band(Slot.White, V(0.001f, 2.19f), V(0.34f, 2.18f), V(0.48f, 2.12f), V(0.47f, 2.02f));
                    Band(Slot.HatTrim, V(0.47f, 2.02f), V(0.45f, 1.94f), V(0.42f, 1.935f));
                    break;

                case NpcHat.Headband:
                    Band(Slot.Accent, V(0.46f, 1.96f), V(0.505f, 1.93f), V(0.505f, 1.86f), V(0.46f, 1.84f));
                    break;

                case NpcHat.Flower:
                    var centre = new Vector3(0.43f, 1.86f, 0.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        HeadBall(Slot.Accent, centre + new Vector3(0.02f, Mathf.Sin(a) * 0.085f, Mathf.Cos(a) * 0.085f),
                            new Vector3(0.05f, 0.07f, 0.07f));
                    }

                    HeadBall(Slot.Gold, centre + new Vector3(0.06f, 0f, 0f), Vector3.one * 0.05f);
                    break;
            }
        }

        private void MakeGlasses()
        {
            if (look.Glasses == NpcGlasses.None) return;
            Slot frame = look.Glasses == NpcGlasses.Shades ? Slot.Gold : Slot.Dark;
            foreach (float side in new[] { -1f, 1f })
            {
                var centre = new Vector3(side * 0.19f, 1.60f, 0.465f);
                Quaternion turn = Quaternion.Euler(0f, side * 15f, 0f);
                if (look.Glasses == NpcGlasses.Shades)
                    HeadBall(Slot.Dark, centre, new Vector3(0.125f, 0.088f, 0.024f), turn);

                var loop = new Vector3[13];
                for (int i = 0; i < loop.Length; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    loop[i] = centre + turn * new Vector3(Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.092f, 0.008f);
                }

                HeadTube(frame, 1f, 24, loop, 0.014f, 0.014f);
                HeadTube(frame, 1f, 8, new[]
                {
                    centre + turn * new Vector3(side * 0.12f, 0.02f, 0f), new Vector3(side * 0.44f, 1.63f, 0.22f),
                    new Vector3(side * 0.46f, 1.60f, 0.02f)
                }, 0.013f, 0.011f);
            }

            HeadTube(frame, 1f, 4, new[] { new Vector3(-0.075f, 1.62f, 0.48f), new Vector3(0.075f, 1.62f, 0.48f) },
                0.013f, 0.013f);
        }

        // ---------------------------------------------------------------- Kıyafet

        private Vector3 OnTorso(float degrees, float y, float lift)
        {
            float radius = 0.25f;
            for (int k = 0; k < 8; k++)
            {
                float hit = Hit(torso, new Vector3(0f, y - k * 0.02f, 0f), Radial(degrees), true);
                if (hit <= 0f) continue;
                radius = hit;
                break;
            }

            return new Vector3(0f, y, 0f) + Radial(degrees) * (radius + lift);
        }

        /// <summary>Gövdeye oturan yama: yükseklikler yukarıdan aşağıya, her birinde sol ve sağ açı.</summary>
        private void Patch(Slot slot, float lift, params (float y, float from, float to)[] edges)
        {
            const int columnCount = 7, per = 5;
            var rows = new List<Vector3[]>();
            for (int e = 0; e < edges.Length - 1; e++)
            for (int step = e == 0 ? 0 : 1; step <= per; step++)
            {
                float s = step / (float)per;
                float y = Mathf.Lerp(edges[e].y, edges[e + 1].y, s);
                float from = Mathf.Lerp(edges[e].from, edges[e + 1].from, s);
                float to = Mathf.Lerp(edges[e].to, edges[e + 1].to, s);
                var row = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                    row[j] = OnTorso(Mathf.Lerp(from, to, j / (columnCount - 1f)), y, lift);
                rows.Add(row);
            }

            var shape = new Shape();
            Grid(shape, rows.ToArray(), false);
            bodyParts.Add((shape, slot));
        }

        private void Belt(Slot slot, float y, float height, float lift)
        {
            const int columnCount = 28;
            var rows = new Vector3[3][];
            for (int i = 0; i < 3; i++)
            {
                rows[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                    rows[i][j] = OnTorso(j * 360f / columnCount, y - i * height * 0.5f, lift);
            }

            var shape = new Shape();
            Grid(shape, rows, true);
            bodyParts.Add((shape, slot));
        }

        private void Button(Slot slot, float degrees, float y, float lift = 0.036f) =>
            bodyParts.Add((Ellipsoid(OnTorso(degrees, y, lift), new Vector3(0.034f, 0.034f, 0.022f),
                Quaternion.Euler(0f, degrees, 0f)), slot));

        private void Straps(Slot slot, float from, float lift)
        {
            foreach (float side in new[] { -1f, 1f })
                Patch(slot, lift, (1.02f, side * 34f - 6f, side * 34f + 6f), (from, side * 24f - 6f, side * 24f + 6f));
        }

        private void MakeOutfit()
        {
            switch (look.Outfit)
            {
                case NpcOutfit.Shirt:
                    foreach (float side in new[] { -1f, 1f })
                        bodyParts.Add((Ellipsoid(OnTorso(side * 14f, 0.98f, 0.025f), new Vector3(0.085f, 0.04f, 0.025f),
                            Quaternion.Euler(0f, side * 14f, side * 28f)), Slot.Trim));
                    foreach (float y in new[] { 0.86f, 0.72f, 0.58f }) Button(Slot.Trim, 0f, y, 0.02f);
                    break;

                case NpcOutfit.Stripes:
                    foreach (float y in new[] { 0.96f, 0.82f, 0.68f }) Belt(Slot.White, y, 0.065f, 0.016f);
                    break;

                case NpcOutfit.Apron:
                    Patch(Slot.Accent, 0.045f, (0.88f, -28f, 28f), (0.66f, -40f, 40f), (0.40f, -46f, 46f));
                    Patch(Slot.Trim, 0.062f, (0.62f, -18f, 18f), (0.48f, -18f, 18f));
                    Straps(Slot.Accent, 0.86f, 0.04f);
                    Belt(Slot.Trim, 0.66f, 0.05f, 0.052f);
                    break;

                case NpcOutfit.Vest:
                case NpcOutfit.Waiter:
                    Patch(Slot.White, 0.022f, (1.03f, -30f, 30f), (0.86f, -17f, 17f), (0.68f, -4f, 4f));
                    foreach (float y in new[] { 0.62f, 0.52f }) Button(Slot.Gold, 0f, y);
                    if (look.Outfit == NpcOutfit.Waiter) BowTie(Slot.Accent);
                    else Button(Slot.Accent, 0f, 0.9f, 0.045f);
                    break;

                case NpcOutfit.Suit:
                    Patch(Slot.White, 0.022f, (1.03f, -28f, 28f), (0.84f, -16f, 16f), (0.64f, -3f, 3f));
                    Patch(Slot.Accent, 0.044f, (0.99f, -5f, 5f), (0.76f, -7f, 7f), (0.64f, -1f, 1f));
                    bodyParts.Add((Ellipsoid(OnTorso(0f, 0.985f, 0.05f), new Vector3(0.055f, 0.04f, 0.03f),
                        Quaternion.identity), Slot.Accent));
                    foreach (float side in new[] { -1f, 1f })
                        Patch(Slot.Trim, 0.05f, (1.03f, side * 28f - 6f, side * 28f + 6f),
                            (0.86f, side * 19f - 8f, side * 19f + 8f), (0.64f, side * 4f - 2f, side * 4f + 2f));
                    Button(Slot.Gold, 0f, 0.56f);
                    Button(Slot.Gold, 0f, 0.46f);
                    Patch(Slot.White, 0.04f, (0.86f, 36f, 50f), (0.81f, 36f, 50f)); // cep mendili
                    Button(Slot.Gold, 0f, 0.74f, 0.058f); // kravat iğnesi
                    break;

                case NpcOutfit.Dress:
                    MakeSkirt();
                    Belt(Slot.Accent, 0.66f, 0.075f, 0.026f);
                    Belt(Slot.Trim, 1.0f, 0.045f, 0.018f);
                    break;

                case NpcOutfit.Overalls:
                    Patch(Slot.Top, 0.032f, (0.88f, -28f, 28f), (0.68f, -34f, 34f));
                    Straps(Slot.Top, 0.86f, 0.036f);
                    foreach (float side in new[] { -1f, 1f }) Button(Slot.Gold, side * 22f, 0.85f, 0.045f);
                    Belt(Slot.Top, 0.70f, 0.08f, 0.024f);
                    break;

                case NpcOutfit.Chef:
                    foreach (float side in new[] { -1f, 1f })
                    foreach (float y in new[] { 0.84f, 0.70f, 0.56f })
                        Button(Slot.Dark, side * 17f, y, 0.022f);
                    Patch(Slot.Accent, 0.045f, (1.02f, -24f, 24f), (0.9f, -2f, 2f));
                    break;
            }
        }

        private void BowTie(Slot slot)
        {
            foreach (float side in new[] { -1f, 1f })
                bodyParts.Add((Ellipsoid(OnTorso(0f, 0.985f, 0.05f) + new Vector3(side * 0.062f, 0f, 0f),
                    new Vector3(0.062f, 0.042f, 0.025f), Quaternion.Euler(0f, 0f, side * 14f)), slot));
            bodyParts.Add((Ellipsoid(OnTorso(0f, 0.985f, 0.065f), Vector3.one * 0.03f, Quaternion.identity), slot));
        }

        /// <summary>Belden dize doğru açılan etek.</summary>
        private void MakeSkirt()
        {
            const int rowCount = 7, columnCount = 28;
            var rows = new Vector3[rowCount][];
            var waist = new float[columnCount];
            for (int j = 0; j < columnCount; j++)
            {
                Vector3 at = OnTorso(j * 360f / columnCount, 0.62f, 0.02f);
                waist[j] = new Vector2(at.x, at.z).magnitude;
            }

            for (int i = 0; i < rowCount; i++)
            {
                float s = i / (rowCount - 1f);
                rows[i] = new Vector3[columnCount];
                for (int j = 0; j < columnCount; j++)
                {
                    float radius = waist[j] + 0.17f * s + (j % 2 == 0 ? 0.018f * s : 0f);
                    rows[i][j] = new Vector3(0f, Mathf.Lerp(0.62f, 0.24f, s), 0f) + Radial(j * 360f / columnCount) * radius;
                }
            }

            var skirt = new Shape();
            Grid(skirt, rows, true);
            bodyParts.Add((skirt, Slot.Top));

            var hem = new Vector3[2][];
            hem[0] = rows[rowCount - 1];
            hem[1] = hem[0].Select(v => new Vector3(v.x * 0.99f, v.y - 0.04f, v.z * 0.99f)).ToArray();
            var edge = new Shape();
            Grid(edge, hem, true);
            bodyParts.Add((edge, Slot.Trim));
        }
    }
}
