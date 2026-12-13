using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Balık günlüğünün görselleri. Türler kodla kurulan düşük çokgenli (low poly) modellerden ve CC0 Quaternius
    /// modellerinden bir kez resme çekilir; oyunda 3B model yoktur, yalnızca bu şeffaf simgeler kullanılır.
    /// </summary>
    internal static class JournalArt
    {
        private const string Folder = HarborAssets.Root + "/Textures/Journal";
        private const string FishPack = "Assets/ThirdParty/Quaternius/FishPack/";
        private const int IconSize = 256;
        private const int Supersample = 2;

        private struct Tri
        {
            public Vector3 A, B, C;
            public Color Col;
            public bool Two;
        }

        private static List<Tri> cur = new List<Tri>();

        // ---------------------------------------------------------------- Dışarıya açık

        /// <summary>
        /// Tür simgeleri, <see cref="SpeciesId"/> sırasıyla; <paramref name="silhouettes"/> aynı şeklin düz beyaz gölgesidir
        /// (bulunmamış türde yalnızca renkli ayrıntı değil, şekil de belli olmasın diye ayrı resim kullanılır).
        /// </summary>
        public static Sprite[] SpeciesIcons(out Sprite[] silhouettes)
        {
            HarborAssets.EnsureFolder(Folder);
            // Tür sırası değiştiyse eski adlı dosyalar kalmasın.
            foreach (string prefix in new[] { "species_", "silhouette_" })
            foreach (string guid in AssetDatabase.FindAssets(prefix, new[] { Folder }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var icons = new Sprite[FishSpecies.Count];
            silhouettes = new Sprite[FishSpecies.Count];
            for (int slot = 0; slot < icons.Length; slot++)
            {
                Build(slot, out float yaw, out float pitch);
                Color[] pixels = Render(cur, yaw, pitch);
                icons[slot] = Save($"species_{slot:00}_{(SpeciesId)slot}", pixels);
                var flat = new Color[pixels.Length];
                for (int i = 0; i < flat.Length; i++) flat[i] = new Color(1f, 1f, 1f, pixels[i].a);
                silhouettes[slot] = Save($"silhouette_{slot:00}", flat);
            }

            return icons;
        }

        public static Sprite Hex() => HarborAssets.Icon("journal_hex", 128, p =>
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y);
            const float r = 0.96f;
            return x <= 0.866f * r && x * 0.5f + y * 0.866f <= 0.866f * r ? Color.white : Color.clear;
        });

        /// <summary>Uçları sivri uzun altıgen; ödül hapı.</summary>
        public static Sprite Pill() => HarborAssets.Icon("journal_pill", 128, p =>
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y);
            return y <= 0.94f && x <= 0.98f - 0.3f * (y / 0.94f) ? Color.white : Color.clear;
        });

        public static Sprite Check() => HarborAssets.Icon("journal_check", 128, p =>
        {
            float d = p.magnitude;
            if (d > 0.96f) return Color.clear;
            float line = Mathf.Min(Segment(p, new Vector2(-0.46f, 0.0f), new Vector2(-0.12f, -0.34f)),
                Segment(p, new Vector2(-0.12f, -0.34f), new Vector2(0.5f, 0.38f)));
            if (line < 0.11f) return Color.white;
            return d > 0.8f ? new Color(0.17f, 0.45f, 0.23f) : new Color(0.28f, 0.66f, 0.36f);
        });

        public static Sprite BookIcon() => HarborAssets.Icon("journal_book_icon", 128, p =>
        {
            // Kapak: yuvarlak köşeli kitap; sol tarafta sırt, sağ ve altta sayfa kenarı.
            var box = new Vector2(Mathf.Max(Mathf.Abs(p.x) - 0.52f, 0f), Mathf.Max(Mathf.Abs(p.y) - 0.62f, 0f));
            if (box.magnitude > 0.3f) return Color.clear;
            if (p.x > 0.7f || p.y < -0.78f) return new Color(0.96f, 0.91f, 0.78f);
            if (p.x < -0.5f) return new Color(0.36f, 0.20f, 0.09f);
            Vector2 mark = new Vector2((p.x - 0.1f) / 0.38f, (p.y - 0.12f) / 0.24f);
            if (mark.sqrMagnitude < 1f) return new Color(1f, 0.82f, 0.30f);
            if (p.x > -0.36f && p.x < -0.3f) return new Color(1f, 0.82f, 0.30f);
            return new Color(0.58f, 0.34f, 0.16f);
        });

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        // ---------------------------------------------------------------- Türler

        private static Color Hx(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color c);
            return c;
        }

        private static void Build(int slot, out float yaw, out float pitch)
        {
            cur = new List<Tri>();
            yaw = -115f;
            pitch = -18f;
            // Derin deniz türleri (köpekbalığı dışında) denizdeki modellerinden çizilir.
            if (slot > (int)SpeciesId.Shark && FishSpecies.PageOf(slot) >= FishSpecies.FirstDeepPage)
            {
                Deep((SpeciesId)slot, out yaw, out pitch);
                return;
            }

            switch ((SpeciesId)slot)
            {
                case SpeciesId.Sardine:
                    FishS(Sard, 1f, .13f, .15f, Hx("#5f87a6"), Hx("#e2ebf1"), Hx("#8aa2b6"), .13f, .17f, .16f, 0f);
                    break;
                case SpeciesId.SilverSardine:
                    FishS(Sard, 1f, .13f, .15f, Hx("#b9c9d6"), Hx("#f6f9fb"), Hx("#d9e2ea"), .13f, .17f, .16f, 0f);
                    break;
                case SpeciesId.Pufferfish:
                    pitch = -22f;
                    Puffer(Hx("#e6c24f"), Hx("#f6eed0"), Hx("#d8a63a"), Hx("#a8742a"));
                    break;
                case SpeciesId.Seahorse:
                    pitch = -12f;
                    Horse(Hx("#e8884a"), Hx("#f4c079"), Hx("#f7d38e"));
                    break;
                case SpeciesId.SeaBass:
                    FishS(Bass, 1f, .15f, .22f, Hx("#566f86"), Hx("#dfe4e6"), Hx("#7c8fa1"), .15f, .2f, .17f, 0f);
                    break;
                case SpeciesId.GoldenBass:
                    FishS(Bass, 1f, .15f, .22f, Hx("#e6a52b"), Hx("#fbe08c"), Hx("#d4891a"), .15f, .2f, .17f, 0f);
                    break;
                case SpeciesId.Ray:
                    Load("Manta ray");
                    yaw = 245f;
                    pitch = -20f;
                    break;
                case SpeciesId.SeaBream:
                    Load("Fish1");
                    yaw = 245f;
                    pitch = -20f;
                    break;
                case SpeciesId.Crab:
                    yaw = -140f;
                    pitch = -30f;
                    Crab(Hx("#d85a30"), Hx("#f08a5a"), Hx("#c13e22"), Hx("#a83018"));
                    break;
                case SpeciesId.BlueCrab:
                    yaw = -140f;
                    pitch = -30f;
                    Crab(Hx("#3f86d8"), Hx("#8fbdf0"), Hx("#2a63b0"), Hx("#1f4c8c"));
                    break;
                case SpeciesId.Lobster:
                    yaw = -125f;
                    pitch = -28f;
                    Lobster(Hx("#b83a30"), Hx("#e8836a"), Hx("#9a2a24"));
                    break;
                case SpeciesId.Starfish:
                    yaw = 0f;
                    pitch = -50f;
                    Star(Hx("#f0a030"), Hx("#e08a20"), Hx("#c97a10"));
                    break;
                case SpeciesId.Squid:
                    pitch = -22f;
                    Squid(Hx("#e39ab8"), Hx("#f6d3e0"), Hx("#d0708f"), Hx("#e8aac4"), 1f);
                    break;
                case SpeciesId.GiantSquid:
                    pitch = -22f;
                    Squid(Hx("#7b6fd8"), Hx("#b9b1ee"), Hx("#5a4fb8"), Hx("#8f84e0"), 1.25f);
                    break;
                case SpeciesId.GlowJelly:
                    pitch = -14f;
                    Jelly(Hx("#6fe0c2"), Hx("#b6f5e4"), Hx("#4cc7a4"), Hx("#fff08a"));
                    break;
                case SpeciesId.Anglerfish:
                    pitch = -20f;
                    Angler(Hx("#4b3f8f"), Hx("#8f86d0"), Hx("#6a5fb0"));
                    break;
                case SpeciesId.Swordfish:
                    FishS(Sword, 1.5f, .13f, .2f, Hx("#3c68a8"), Hx("#e8eef5"), Hx("#2d4e80"), .24f, .24f, .12f, .75f);
                    break;
                case SpeciesId.Shark:
                    Load("Shark");
                    yaw = 245f;
                    pitch = -20f;
                    break;
                case SpeciesId.SeaTurtle:
                    pitch = -32f;
                    Turtle(Hx("#6f9a4a"), Hx("#eadba8"), Hx("#a7bd6e"));
                    break;
                case SpeciesId.Mackerel:
                    FishS(Mack, 1.1f, .12f, .17f, Hx("#2f8f86"), Hx("#e9eef0"), Hx("#2a6f69"), .1f, .17f, .13f, 0f);
                    break;
                case SpeciesId.Tuna:
                    FishS(Bass, 1.3f, .17f, .27f, Hx("#1f4a8a"), Hx("#dfe6ee"), Hx("#e0b830"), .16f, .22f, .15f, 0f);
                    break;
                case SpeciesId.Octopus:
                    yaw = -30f;
                    pitch = -28f;
                    Octopus(Hx("#d2603f"), Hx("#f0a086"));
                    break;
                case SpeciesId.Sunfish:
                    pitch = -14f;
                    Sunfish(Hx("#9aa7b4"), Hx("#dde3e8"), Hx("#7f8c99"));
                    break;
                case SpeciesId.Barracuda:
                    FishS(Slim, 1.8f, .09f, .12f, Hx("#6b8396"), Hx("#e8eef2"), Hx("#33485c"), .1f, .2f, .09f, .24f);
                    break;
                case SpeciesId.MahiMahi:
                    FishS(Dorado, 1.4f, .13f, .24f, Hx("#2fae7a"), Hx("#f2d24a"), Hx("#2e7fd0"), .32f, .22f, .12f, 0f);
                    break;
                case SpeciesId.Moray:
                    yaw = -130f;
                    pitch = -35f;
                    Moray(Hx("#5d7a34"), Hx("#e8c840"));
                    break;
                case SpeciesId.Lionfish:
                    yaw = -125f;
                    pitch = -22f;
                    Lion(Hx("#c8442f"), Hx("#f6ece0"), Hx("#e8b98e"));
                    break;
                case SpeciesId.MoonJelly:
                    pitch = -16f;
                    MoonJelly(Hx("#eef2fb"), Hx("#c9d4ee"), Hx("#f3a1c0"), Hx("#b9a6e0"));
                    break;
                case SpeciesId.Dolphin:
                    Dolphin(Hx("#5f7a92"), Hx("#eef3f6"), Hx("#4a6178"));
                    break;
                default:
                    yaw = -120f;
                    pitch = -30f;
                    Oarfish(Hx("#c9d4de"), Hx("#e0384a"));
                    break;
            }
        }

        private static void Deep(SpeciesId id, out float yaw, out float pitch)
        {
            yaw = id == SpeciesId.SpiderCrab ? -150f : id == SpeciesId.GiantIsopod ? -130f : id == SpeciesId.DumboOctopus ? -155f : -112f;
            pitch = id == SpeciesId.SpiderCrab || id == SpeciesId.GiantIsopod ? -35f : -12f;
            Mesh mesh = DeepFishArt.Build(id.ToString());
            Texture2D palette = DeepFishArt.Palette();
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            // Alt mesh 2 saydam camdır; simgede çizilmez.
            for (int part = 0; part < Mathf.Min(2, mesh.subMeshCount); part++)
            {
                int[] indices = mesh.GetTriangles(part);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Color color = palette.GetPixelBilinear(uv[indices[i]].x, uv[indices[i]].y);
                    cur.Add(new Tri { A = vertices[indices[i]], B = vertices[indices[i + 1]], C = vertices[indices[i + 2]], Col = color });
                }
            }

            UnityEngine.Object.DestroyImmediate(mesh);
            UnityEngine.Object.DestroyImmediate(palette);
        }

        // ---------------------------------------------------------------- Çizim

        private static Sprite Save(string name, Color[] pixels)
        {
            string path = $"{Folder}/{name}.png";
            var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            HarborAssets.WriteIfChanged(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return HarborAssets.Load<Sprite>(path);
        }

        /// <summary>Düz gölgeli üçgenleri z-tamponuyla çizer; arka plan şeffaftır.</summary>
        private static Color[] Render(List<Tri> tris, float yaw, float pitch)
        {
            int size = IconSize * Supersample;
            var depth = new float[size * size];
            var color = new Color[size * size];
            for (int i = 0; i < depth.Length; i++) depth[i] = float.MaxValue;

            Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f) * Quaternion.Euler(0f, yaw, 0f);
            var turned = new List<Tri>(tris.Count);
            Vector3 low = new Vector3(1e9f, 1e9f, 1e9f), high = -low;
            foreach (Tri t in tris)
            {
                Tri r = t;
                r.A = rotation * t.A;
                r.B = rotation * t.B;
                r.C = rotation * t.C;
                low = Vector3.Min(low, Vector3.Min(r.A, Vector3.Min(r.B, r.C)));
                high = Vector3.Max(high, Vector3.Max(r.A, Vector3.Max(r.B, r.C)));
                turned.Add(r);
            }

            float scale = size * 0.9f / Mathf.Max(high.x - low.x, high.y - low.y);
            Vector3 middle = (low + high) / 2f;
            Vector3 light = new Vector3(-0.45f, 0.75f, -0.55f).normalized;

            foreach (Tri t in turned)
            {
                Vector3 normal = Vector3.Cross(t.B - t.A, t.C - t.A);
                float length = normal.magnitude;
                if (length < 1e-9f) continue;
                normal /= length;
                if (normal.z > 0f)
                {
                    if (!t.Two) continue;
                    normal = -normal;
                }

                float shade = 0.42f + 0.72f * Mathf.Max(0f, Vector3.Dot(normal, light));
                var col = new Color(Mathf.Min(1f, t.Col.r * shade), Mathf.Min(1f, t.Col.g * shade),
                    Mathf.Min(1f, t.Col.b * shade), 1f);
                float x0 = (t.A.x - middle.x) * scale + size / 2f, y0 = (t.A.y - middle.y) * scale + size / 2f;
                float x1 = (t.B.x - middle.x) * scale + size / 2f, y1 = (t.B.y - middle.y) * scale + size / 2f;
                float x2 = (t.C.x - middle.x) * scale + size / 2f, y2 = (t.C.y - middle.y) * scale + size / 2f;
                float den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
                if (Mathf.Abs(den) < 1e-6f) continue;

                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2))));
                int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2))));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2))));
                int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2))));
                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float l0 = ((y1 - y2) * (fx - x2) + (x2 - x1) * (fy - y2)) / den;
                    float l1 = ((y2 - y0) * (fx - x2) + (x0 - x2) * (fy - y2)) / den;
                    float l2 = 1f - l0 - l1;
                    if (l0 < -0.002f || l1 < -0.002f || l2 < -0.002f) continue;
                    float z = l0 * t.A.z + l1 * t.B.z + l2 * t.C.z;
                    int id = y * size + x;
                    if (z >= depth[id]) continue;
                    depth[id] = z;
                    color[id] = col;
                }
            }

            var result = new Color[IconSize * IconSize];
            for (int y = 0; y < IconSize; y++)
            for (int x = 0; x < IconSize; x++)
            {
                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int dy = 0; dy < Supersample; dy++)
                for (int dx = 0; dx < Supersample; dx++)
                {
                    int id = (y * Supersample + dy) * size + x * Supersample + dx;
                    if (depth[id] == float.MaxValue) continue;
                    r += color[id].r;
                    g += color[id].g;
                    b += color[id].b;
                    a += 1f;
                }

                result[y * IconSize + x] = a > 0f
                    ? new Color(r / a, g / a, b / a, a / (Supersample * Supersample))
                    : new Color(1f, 1f, 1f, 0f);
            }

            return result;
        }

        // ---------------------------------------------------------------- Quaternius modelleri

        private static void Load(string name)
        {
            var invariant = CultureInfo.InvariantCulture;
            var colors = new Dictionary<string, Color>();
            string material = "";
            foreach (string line in File.ReadAllLines(FishPack + name + ".mtl"))
            {
                string[] p = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 2 && p[0] == "newmtl") material = p[1];
                if (p.Length >= 4 && p[0] == "Kd")
                    colors[material] = new Color(float.Parse(p[1], invariant), float.Parse(p[2], invariant),
                        float.Parse(p[3], invariant)).gamma;
            }

            var vertices = new List<Vector3>();
            var found = new List<Tri>();
            Color current = Color.gray;
            foreach (string line in File.ReadAllLines(FishPack + name + ".obj"))
            {
                string[] p = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0] == "v")
                    vertices.Add(new Vector3(float.Parse(p[1], invariant), float.Parse(p[2], invariant),
                        float.Parse(p[3], invariant)));
                else if (p[0] == "usemtl" && colors.TryGetValue(p[1], out Color c)) current = c;
                else if (p[0] == "f")
                {
                    var index = new List<int>();
                    for (int i = 1; i < p.Length; i++) index.Add(int.Parse(p[i].Split('/')[0]) - 1);
                    for (int i = 1; i < index.Count - 1; i++)
                        found.Add(new Tri { A = vertices[index[0]], B = vertices[index[i]], C = vertices[index[i + 1]], Col = current });
                }
            }

            // Yüz yönleri dosyada tutarsız olabilir: modelin ortasından dışarı bakan yöne çevrilir.
            Vector3 low = new Vector3(1e9f, 1e9f, 1e9f), high = -low;
            foreach (Tri t in found)
            foreach (Vector3 v in new[] { t.A, t.B, t.C })
            {
                low = Vector3.Min(low, v);
                high = Vector3.Max(high, v);
            }

            Vector3 middle = (low + high) / 2f;
            float sign = 0f;
            foreach (Tri t in found)
                sign += Vector3.Dot(Vector3.Cross(t.B - t.A, t.C - t.A).normalized, (t.A + t.B + t.C) / 3f - middle);
            foreach (Tri t in found)
            {
                Tri r = t;
                r.A = t.A - middle;
                r.B = (sign >= 0f ? t.B : t.C) - middle;
                r.C = (sign >= 0f ? t.C : t.B) - middle;
                cur.Add(r);
            }
        }

        // ---------------------------------------------------------------- Model araçları

        private static float Fr(float v) => v - Mathf.Floor(v);

        private static Vector3 J(Vector3 p, float amount) => p + new Vector3(
            Fr(Mathf.Sin(p.x * 127.1f + p.y * 311.7f + p.z * 74.7f) * 43758.5f) - .5f,
            Fr(Mathf.Sin(p.x * 269.5f + p.y * 183.3f + p.z * 246.1f) * 43758.5f) - .5f,
            Fr(Mathf.Sin(p.x * 113.5f + p.y * 271.9f + p.z * 124.6f) * 43758.5f) - .5f) * amount;

        private static void Triangle(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Vector3 mid = (a + b + c) / 3f;
            if (Vector3.Dot(n, mid - inside) < 0f)
            {
                Vector3 t = b;
                b = c;
                c = t;
            }

            cur.Add(new Tri { A = a, B = b, C = c, Col = col });
        }

        private static void Sheet(Vector3 a, Vector3 b, Vector3 c, Color col) =>
            cur.Add(new Tri { A = a, B = b, C = c, Col = col, Two = true });

        private static void Ball(Vector3 center, Vector3 r, Color top, Color bottom, float jitter, int subdivisions, float cutY)
        {
            Vector3[] v = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[,] f = { { 2, 0, 4 }, { 2, 4, 1 }, { 2, 1, 5 }, { 2, 5, 0 }, { 3, 4, 0 }, { 3, 1, 4 }, { 3, 5, 1 }, { 3, 0, 5 } };
            var faces = new List<Vector3[]>();
            for (int i = 0; i < 8; i++) faces.Add(new[] { v[f[i, 0]], v[f[i, 1]], v[f[i, 2]] });
            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<Vector3[]>();
                foreach (Vector3[] face in faces)
                {
                    Vector3 ab = ((face[0] + face[1]) * .5f).normalized;
                    Vector3 bc = ((face[1] + face[2]) * .5f).normalized;
                    Vector3 ca = ((face[2] + face[0]) * .5f).normalized;
                    next.Add(new[] { face[0], ab, ca });
                    next.Add(new[] { ab, face[1], bc });
                    next.Add(new[] { ca, bc, face[2] });
                    next.Add(new[] { ab, bc, ca });
                }

                faces = next;
            }

            foreach (Vector3[] face in faces)
            {
                Vector3 p0 = J(center + Vector3.Scale(face[0], r), jitter);
                Vector3 p1 = J(center + Vector3.Scale(face[1], r), jitter);
                Vector3 p2 = J(center + Vector3.Scale(face[2], r), jitter);
                if ((p0.y + p1.y + p2.y) / 3f < cutY) continue;
                Color col = (face[0] + face[1] + face[2]).y / 3f > -0.02f ? top : bottom;
                Triangle(p0, p1, p2, col, center);
            }
        }

        private static void Tube(Vector3 a, Vector3 b, float r1, float r2, int sides, Color col)
        {
            Vector3 d = (b - a).normalized;
            Vector3 helper = Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(d, helper).normalized, v = Vector3.Cross(d, u).normalized;
            Vector3 inside = (a + b) * .5f;
            for (int i = 0; i < sides; i++)
            {
                float a1 = i * Mathf.PI * 2f / sides, a2 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 o1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1), o2 = u * Mathf.Cos(a2) + v * Mathf.Sin(a2);
                Vector3 p1 = a + o1 * r1, p2 = a + o2 * r1, q1 = b + o1 * r2, q2 = b + o2 * r2;
                Triangle(p1, p2, q2, col, inside);
                Triangle(p1, q2, q1, col, inside);
                Triangle(b, q1, q2, col, inside);
                Triangle(a, p1, p2, col, inside);
            }
        }

        /// <summary>Kesit halkalarından gövde: her halka 6 köşeli, burun ve kuyruk uçlarda toplanır.</summary>
        private static Vector3[][] Loft(float[][] profile, float length, float width, float height, Color top, Color bottom,
            float jitter, float tailExtra)
        {
            int n = profile.Length;
            var rings = new Vector3[n][];
            var centers = new Vector3[n];
            for (int k = 0; k < n; k++)
            {
                float z = length * .5f - profile[k][0] * length;
                float rx = profile[k][1] * width, up = profile[k][2] * height, down = profile[k][3] * height;
                float yc = profile[k].Length > 4 ? profile[k][4] * height : 0f;
                centers[k] = new Vector3(0, yc, z);
                rings[k] = new Vector3[6];
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f, s = Mathf.Sin(angle);
                    rings[k][i] = J(new Vector3(rx * Mathf.Cos(angle), yc + (s >= 0.001f ? up : down) * s, z), jitter);
                }
            }

            for (int k = 0; k < n - 1; k++)
            for (int i = 0; i < 6; i++)
            {
                Color col = i < 3 ? top : bottom;
                int j = (i + 1) % 6;
                Vector3 inside = (centers[k] + centers[k + 1]) * .5f;
                Triangle(rings[k][i], rings[k][j], rings[k + 1][j], col, inside);
                Triangle(rings[k][i], rings[k + 1][j], rings[k + 1][i], col, inside);
            }

            Vector3 nose = J(new Vector3(0, centers[0].y, length * .5f), jitter);
            Vector3 tail = J(new Vector3(0, centers[n - 1].y, -length * .5f - tailExtra), jitter);
            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Color col = i < 3 ? top : bottom;
                Triangle(nose, rings[0][i], rings[0][j], col, centers[0] - new Vector3(0, 0, 0.1f * length));
                Triangle(tail, rings[n - 1][i], rings[n - 1][j], col, centers[n - 1] + new Vector3(0, 0, 0.1f * length));
            }

            return rings;
        }

        private static readonly Color Dark = new Color(0.063f, 0.125f, 0.18f);

        private static void Eye(Vector3 p, float r) => Ball(p, new Vector3(r, r, r), Dark, Dark, 0f, 0, -99f);

        private static void FishS(float[][] profile, float length, float width, float height, Color top, Color bottom, Color fin,
            float dorsal, float tail, float pectoral, float bill)
        {
            Vector3[][] r = Loft(profile, length, width, height, top, bottom, 0.012f * length, 0f);
            int n = r.Length;
            Vector3 t2 = (r[2][1] + r[2][2]) / 2f, t3 = (r[3][1] + r[3][2]) / 2f, t4 = (r[4][1] + r[4][2]) / 2f;
            Sheet(t2, new Vector3(0, t3.y + dorsal * length, t3.z + .05f * length), t4, fin);
            Vector3 b3 = (r[3][4] + r[3][5]) / 2f, b4 = (r[4][4] + r[4][5]) / 2f;
            Sheet(b3, new Vector3(0, b4.y - dorsal * .5f * length, b4.z + .02f * length), b4, fin);
            float zTail = r[n - 1][0].z, yTail = (r[n - 1][1].y + r[n - 1][4].y) / 2f, endZ = zTail - 0.22f * length;
            var root = new Vector3(0, yTail, zTail);
            Sheet(root, new Vector3(0, yTail + tail * length, endZ), new Vector3(0, yTail, endZ + .07f * length), fin);
            Sheet(root, new Vector3(0, yTail, endZ + .07f * length), new Vector3(0, yTail - tail * length, endZ), fin);
            for (int s = -1; s <= 1; s += 2)
            {
                int idx = s > 0 ? 0 : 3;
                Vector3 p1 = r[2][idx], p0 = r[1][idx];
                Sheet(p0, p1, p1 + new Vector3(s * pectoral * length, -pectoral * .5f * length, -pectoral * 1.2f * length), fin);
                Eye(r[1][idx] + new Vector3(s * .003f * length, .02f * length, .02f * length), .026f * length);
            }

            if (bill > 0f)
                Tube(new Vector3(0, r[0][0].y, length * .5f - .02f * length), new Vector3(0, r[0][0].y, length * .5f + bill),
                    .03f * length, 0f, 4, bottom);
        }

        private static readonly float[][] Sard =
        {
            new[] { .08f, .35f, .45f, .45f }, new[] { .22f, .75f, .85f, .8f }, new[] { .42f, 1f, 1f, 1f },
            new[] { .62f, .85f, .8f, .75f }, new[] { .8f, .5f, .5f, .45f }, new[] { .93f, .25f, .28f, .28f }
        };

        private static readonly float[][] Bass =
        {
            new[] { .07f, .4f, .5f, .5f }, new[] { .2f, .8f, .95f, .9f }, new[] { .4f, 1f, 1f, 1f },
            new[] { .6f, .9f, .9f, .85f }, new[] { .78f, .55f, .55f, .5f }, new[] { .92f, .28f, .3f, .3f }
        };

        private static readonly float[][] Sword =
        {
            new[] { .06f, .4f, .5f, .5f }, new[] { .2f, .85f, .9f, .9f }, new[] { .4f, 1f, 1f, 1f },
            new[] { .6f, .8f, .85f, .8f }, new[] { .8f, .45f, .45f, .4f }, new[] { .94f, .2f, .22f, .22f }
        };

        private static readonly float[][] Mack =
        {
            new[] { .07f, .35f, .4f, .4f }, new[] { .2f, .7f, .75f, .7f }, new[] { .4f, .9f, .9f, .85f },
            new[] { .6f, .75f, .75f, .7f }, new[] { .8f, .4f, .42f, .4f }, new[] { .93f, .2f, .22f, .22f }
        };

        private static readonly float[][] Slim =
        {
            new[] { .06f, .3f, .4f, .4f }, new[] { .2f, .6f, .65f, .6f }, new[] { .4f, .8f, .8f, .75f },
            new[] { .6f, .7f, .7f, .65f }, new[] { .8f, .4f, .4f, .38f }, new[] { .93f, .2f, .22f, .22f }
        };

        private static readonly float[][] Dorado =
        {
            new[] { .06f, .3f, .6f, .55f }, new[] { .18f, .7f, 1f, .8f }, new[] { .4f, 1f, .95f, .85f },
            new[] { .6f, .85f, .75f, .7f }, new[] { .8f, .45f, .45f, .42f }, new[] { .93f, .2f, .25f, .25f }
        };

        private static readonly float[][] Dolph =
        {
            new[] { .1f, .35f, .4f, .4f }, new[] { .22f, .7f, .8f, .75f }, new[] { .42f, 1f, 1f, 1f },
            new[] { .62f, .85f, .85f, .8f }, new[] { .8f, .5f, .5f, .45f }, new[] { .93f, .22f, .25f, .25f }
        };

        private static void Moray(Color body, Color spot)
        {
            const int n = 12;
            var pts = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                pts[i] = new Vector3(Mathf.Sin(t * 6f) * .2f, Mathf.Sin(t * 3f + 1f) * .05f, .9f - t * 1.9f);
            }

            for (int i = 0; i < n; i++)
            {
                float r1 = Mathf.Lerp(.11f, .03f, i / (float)n), r2 = Mathf.Lerp(.11f, .03f, (i + 1f) / n);
                Tube(pts[i], pts[i + 1], r1, r2, 6, body);
                if (i % 3 == 1) Ball(pts[i] + new Vector3(0, r1 * .9f, 0), new Vector3(.05f, .035f, .05f), spot, spot, .01f, 1, -99f);
            }

            Vector3 head = pts[0];
            Ball(head + new Vector3(0, .01f, .05f), new Vector3(.13f, .11f, .17f), body, body, .015f, 1, -99f);
            Tube(head + new Vector3(0, .0f, .12f), head + new Vector3(0, -.005f, .42f), .08f, .055f, 5, body);
            Color jaw = Hx("#cdbf7a");
            Tube(head + new Vector3(0, -.05f, .1f), head + new Vector3(0, -.075f, .4f), .05f, .035f, 5, jaw);
            for (int k = -2; k <= 2; k++)
                Tube(head + new Vector3(k * .03f, -.03f, .38f), head + new Vector3(k * .03f, .02f, .38f), .012f, 0f, 3, Color.white);
            for (int s = -1; s <= 1; s += 2) Eye(head + new Vector3(s * .1f, .06f, .2f), .028f);
            Sheet(pts[2] + new Vector3(0, .1f, 0), pts[6] + new Vector3(0, .1f, 0), pts[10] + new Vector3(0, .06f, 0), spot);
        }

        private static void Oarfish(Color body, Color red)
        {
            const int n = 14;
            var pts = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                pts[i] = new Vector3(Mathf.Sin(t * 5f) * .13f, Mathf.Sin(t * 3f + 1f) * .04f, .95f - t * 1.9f);
            }

            for (int i = 0; i < n; i++)
            {
                float k1 = i / (float)n, k2 = (i + 1f) / n;
                float r1 = Mathf.Lerp(.11f, .025f, k1), r2 = Mathf.Lerp(.11f, .025f, k2);
                Tube(pts[i], pts[i + 1], r1, r2, 6, i % 4 == 2 ? Hx("#7d8fa0") : body);
                Sheet(pts[i] + new Vector3(0, r1, 0), pts[i] + new Vector3(0, r1 + .2f * (1f - k1 * .6f), 0), pts[i + 1] + new Vector3(0, r2 + .2f * (1f - k2 * .6f), 0), red);
            }

            Vector3 head = pts[0];
            for (int k = 0; k < 3; k++)
                Tube(head + new Vector3(0, .1f, -.02f * k), head + new Vector3(0, .34f, .1f - .03f * k), .015f, .006f, 4, red);
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(head + new Vector3(s * .095f, .04f, -.02f), .03f);
                Tube(pts[3] + new Vector3(s * .05f, -.08f, 0), pts[3] + new Vector3(s * .1f, -.4f, -.08f), .015f, .008f, 4, red);
            }
        }

        private static void Lion(Color body, Color stripe, Color fin)
        {
            Ball(Vector3.zero, new Vector3(.2f, .28f, .66f), body, stripe, .02f, 2, -99f);
            foreach (float z in new[] { .32f, .0f, -.32f })
            {
                float f = Mathf.Sqrt(1f - z * z / (.66f * .66f));
                Ball(new Vector3(0, 0, z), new Vector3(.2f * f + .012f, .28f * f + .012f, .06f), stripe, stripe, 0f, 1, -99f);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = new Vector3(s * .17f, -.02f, .2f), prev = Vector3.zero;
                for (int k = 0; k < 6; k++)
                {
                    float a = -.4f + k * .26f;
                    var tip = new Vector3(s * (.78f - Mathf.Abs(a) * .2f), -.04f + a * .55f, .12f - k * .17f);
                    Tube(root, tip, .022f, .006f, 3, k % 2 == 0 ? stripe : fin);
                    if (k > 0) Sheet(root, tip, prev, fin);
                    prev = tip;
                }

                Eye(new Vector3(s * .13f, .12f, .55f), .035f);
            }

            for (int k = 0; k < 7; k++)
                Tube(new Vector3(0, .24f, .32f - k * .12f), new Vector3(0, .6f - k * .02f, .22f - k * .17f), .02f, .004f, 3, k % 2 == 0 ? body : stripe);
            Sheet(new Vector3(0, 0, -.6f), new Vector3(0, .26f, -.98f), new Vector3(0, 0, -.88f), body);
            Sheet(new Vector3(0, 0, -.6f), new Vector3(0, 0, -.88f), new Vector3(0, -.26f, -.98f), body);
        }

        private static void MoonJelly(Color dome, Color rim, Color ring, Color arm)
        {
            Ball(new Vector3(0, .1f, 0), new Vector3(.62f, .27f, .62f), dome, rim, .02f, 2, .04f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * .5f + .4f;
                Ball(new Vector3(Mathf.Cos(a) * .2f, .3f, Mathf.Sin(a) * .2f), new Vector3(.1f, .04f, .1f), ring, ring, .01f, 1, -99f);
            }

            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI * 2f / 16f;
                var s0 = new Vector3(Mathf.Cos(a) * .6f, .08f, Mathf.Sin(a) * .6f);
                Tube(s0, s0 + new Vector3(0, -.3f - (k % 3) * .04f, 0), .02f, .006f, 3, rim);
            }

            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI * .5f;
                var s0 = new Vector3(Mathf.Cos(a) * .12f, .06f, Mathf.Sin(a) * .12f);
                Tube(s0, s0 + new Vector3(Mathf.Cos(a) * .08f, -.75f, Mathf.Sin(a) * .08f), .07f, .02f, 4, arm);
            }
        }

        private static void Dolphin(Color top, Color bottom, Color fin)
        {
            Vector3[][] r = Loft(Dolph, 2.2f, .26f, .28f, top, bottom, .01f, 0f);
            float zNose = 1.1f;
            Tube(new Vector3(0, r[0][0].y, zNose - .05f), new Vector3(0, r[0][0].y - .02f, zNose + .34f), .1f, .05f, 5, top);
            Tube(new Vector3(0, r[0][0].y - .06f, zNose - .02f), new Vector3(0, r[0][0].y - .06f, zNose + .3f), .06f, .035f, 5, bottom);
            Sheet(new Vector3(0, .26f, .15f), new Vector3(0, .72f, -.3f), new Vector3(0, .24f, -.42f), fin);
            for (int s = -1; s <= 1; s += 2)
            {
                Sheet(new Vector3(s * .22f, -.12f, .45f), new Vector3(s * .62f, -.38f, .12f), new Vector3(s * .2f, -.12f, .2f), fin);
                Eye(r[1][s > 0 ? 0 : 3] + new Vector3(s * .005f, .02f, .02f), .035f);
            }

            float zTail = r[5][0].z - .12f, yTail = r[5][0].y * .5f;
            Sheet(new Vector3(0, yTail, zTail), new Vector3(.55f, yTail + .05f, zTail - .38f), new Vector3(0, yTail, zTail - .26f), fin);
            Sheet(new Vector3(0, yTail, zTail), new Vector3(0, yTail, zTail - .26f), new Vector3(-.55f, yTail + .05f, zTail - .38f), fin);
        }

        private static void Octopus(Color top, Color bottom)
        {
            Ball(new Vector3(0, .3f, 0), new Vector3(.4f, .46f, .4f), top, bottom, .03f, 2, -99f);
            Ball(new Vector3(0, -.02f, 0), new Vector3(.36f, .2f, .36f), bottom, bottom, .02f, 1, -99f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(new Vector3(s * .27f, .12f, .26f), new Vector3(.1f, .1f, .1f), Color.white, Color.white, 0f, 1, -99f);
                Eye(new Vector3(s * .31f, .12f, .33f), .05f);
            }

            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2f / 8f + .2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var p0 = new Vector3(c * .22f, -.05f, s * .22f);
                var p1 = new Vector3(c * .6f, -.2f, s * .6f);
                // Uçlar yana kıvrılır.
                var p2 = new Vector3(c * .9f - s * .12f, -.3f, s * .9f + c * .12f);
                var p3 = new Vector3(c * 1.05f - s * .3f, -.24f + (k % 2) * .1f, s * 1.05f + c * .3f);
                Tube(p0, p1, .1f, .07f, 4, top);
                Tube(p1, p2, .07f, .04f, 4, top);
                Tube(p2, p3, .04f, .008f, 4, bottom);
            }
        }

        private static void Sunfish(Color body, Color belly, Color fin)
        {
            Ball(Vector3.zero, new Vector3(.2f, .55f, .6f), body, belly, .02f, 2, -99f);
            Sheet(new Vector3(0, .42f, -.28f), new Vector3(0, 1.05f, -.5f), new Vector3(0, .3f, -.52f), fin);
            Sheet(new Vector3(0, -.42f, -.28f), new Vector3(0, -1.0f, -.5f), new Vector3(0, -.3f, -.52f), fin);
            Sheet(new Vector3(0, .3f, -.55f), new Vector3(0, -.3f, -.55f), new Vector3(0, 0, -.82f), fin);
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(new Vector3(s * .17f, .12f, .46f), .05f);
                Sheet(new Vector3(s * .2f, -.05f, .2f), new Vector3(s * .2f, .1f, .05f), new Vector3(s * .46f, 0f, .05f), fin);
            }

            Color lip = Hx("#8a6f72");
            Ball(new Vector3(0, -.08f, .6f), new Vector3(.06f, .06f, .06f), lip, lip, 0f, 0, -99f);
        }

        private static void Crab(Color shellTop, Color shellBottom, Color claw, Color leg)
        {
            Ball(new Vector3(0, .12f, 0), new Vector3(.42f, .15f, .3f), shellTop, shellBottom, .025f, 1, -99f);
            for (int s = -1; s <= 1; s += 2)
            {
                Tube(new Vector3(s * .12f, .22f, .2f), new Vector3(s * .13f, .34f, .26f), .022f, .02f, 4, leg);
                Eye(new Vector3(s * .13f, .36f, .27f), .04f);
                Tube(new Vector3(s * .36f, .12f, .12f), new Vector3(s * .55f, .14f, .36f), .05f, .04f, 5, claw);
                Ball(new Vector3(s * .58f, .15f, .46f), new Vector3(.12f, .07f, .15f), claw, claw, .015f, 1, -99f);
                Tube(new Vector3(s * .58f - s * .05f, .15f, .58f), new Vector3(s * .54f, .15f, .78f), .05f, 0f, 4, claw);
                Tube(new Vector3(s * .58f + s * .05f, .15f, .58f), new Vector3(s * .64f, .15f, .76f), .05f, 0f, 4, claw);
                for (int k = 0; k < 3; k++)
                {
                    float z = .12f - k * .12f;
                    var mid = new Vector3(s * (.62f + k * .02f), .16f, z);
                    var end = new Vector3(s * (.78f + k * .02f), -.05f, z - .03f);
                    Tube(new Vector3(s * .38f, .09f, z * .6f), mid, .03f, .025f, 4, leg);
                    Tube(mid, end, .025f, .012f, 4, leg);
                }
            }
        }

        private static void Star(Color a, Color b, Color bottom)
        {
            var top = new Vector3(0, .16f, 0);
            var under = new Vector3(0, -.02f, 0);
            const float outer = .9f, inner = .26f;
            Color dot = Hx("#fff0c8");
            for (int k = 0; k < 5; k++)
            {
                float a0 = (k * 72f - 90f) * Mathf.Deg2Rad;
                float am = (k * 72f - 90f - 36f) * Mathf.Deg2Rad;
                float ap = (k * 72f - 90f + 36f) * Mathf.Deg2Rad;
                Vector3 tip = J(new Vector3(Mathf.Cos(a0) * outer, .03f, Mathf.Sin(a0) * outer), .02f);
                Vector3 im = J(new Vector3(Mathf.Cos(am) * inner, .06f, Mathf.Sin(am) * inner), .02f);
                Vector3 ip = J(new Vector3(Mathf.Cos(ap) * inner, .06f, Mathf.Sin(ap) * inner), .02f);
                Vector3 mm = J(new Vector3(Mathf.Cos(a0) * outer * .45f, .13f, Mathf.Sin(a0) * outer * .45f), .015f);
                Triangle(top, im, mm, a, under);
                Triangle(top, mm, ip, b, under);
                Triangle(im, tip, mm, b, under);
                Triangle(mm, tip, ip, a, under);
                Triangle(under, im, tip, bottom, top);
                Triangle(under, tip, ip, bottom, top);
                Ball(mm + new Vector3(0, .02f, 0), new Vector3(.035f, .025f, .035f), dot, dot, 0f, 0, -99f);
            }
        }

        private static void Squid(Color top, Color bottom, Color fin, Color arm, float thick)
        {
            float[][] profile =
            {
                new[] { .08f, .45f, .5f, .5f }, new[] { .22f, .8f, .85f, .85f }, new[] { .45f, .85f, .9f, .9f },
                new[] { .66f, .65f, .7f, .7f }, new[] { .84f, .4f, .42f, .42f }, new[] { .95f, .17f, .18f, .18f }
            };
            Vector3[][] r = Loft(profile, 1.1f, .15f * thick, .15f * thick, top, bottom, .012f, 0.02f);
            float zr = r[5][0].z;
            for (int s = -1; s <= 1; s += 2)
            {
                Sheet(new Vector3(s * .06f, 0, zr + .35f), new Vector3(s * .3f, 0, zr + .18f), new Vector3(s * .06f, 0, zr), fin);
                Sheet(new Vector3(s * .06f, 0, zr + .35f), new Vector3(s * .3f, 0, zr + .18f), new Vector3(s * .09f, 0, zr + .5f), fin);
                Eye(r[1][s > 0 ? 0 : 3] + new Vector3(s * .01f, .01f, .02f), .035f);
            }

            for (int k = -3; k <= 3; k++)
            {
                var a0 = new Vector3(k * .035f * thick, -.01f, .55f);
                var a1 = new Vector3(k * .08f * thick, -.08f - .02f * Mathf.Abs(k), .72f);
                var a2 = new Vector3(k * .1f * thick, -.05f - .03f * Mathf.Abs(k), .88f);
                Tube(a0, a1, .03f, .02f, 4, arm);
                Tube(a1, a2, .02f, .006f, 4, arm);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Tube(new Vector3(s * .03f, .04f, .55f), new Vector3(s * .05f, .08f, .95f), .018f, .012f, 4, arm);
                Ball(new Vector3(s * .05f, .08f, 1.0f), new Vector3(.04f, .03f, .06f), arm, arm, .01f, 0, -99f);
            }
        }

        private static void Jelly(Color dome, Color dome2, Color tentacle, Color core)
        {
            Ball(new Vector3(0, .1f, 0), new Vector3(.5f, .38f, .5f), dome, dome2, .02f, 2, .08f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2f / 8f, x = Mathf.Cos(a) * .42f, z = Mathf.Sin(a) * .42f;
                var s0 = new Vector3(x, .1f, z);
                var s1 = new Vector3(x * .9f, -.3f - (k % 3) * .08f, z * .9f);
                var s2 = new Vector3(x * 1.1f, -.7f - (k % 2) * .15f, z * 1.1f);
                Tube(s0, s1, .035f, .02f, 4, tentacle);
                Tube(s1, s2, .02f, .006f, 4, tentacle);
            }

            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI * 2f / 3f + .5f;
                var s0 = new Vector3(Mathf.Cos(a) * .12f, .08f, Mathf.Sin(a) * .12f);
                Tube(s0, s0 + new Vector3(Mathf.Cos(a) * .05f, -.6f, Mathf.Sin(a) * .05f), .06f, .015f, 4, dome2);
            }

            Ball(new Vector3(0, .22f, 0), new Vector3(.17f, .12f, .17f), core, core, .01f, 1, -99f);
        }

        private static void Angler(Color top, Color bottom, Color fin)
        {
            Ball(Vector3.zero, new Vector3(.45f, .38f, .5f), top, bottom, .03f, 1, -99f);
            Ball(new Vector3(0, -.2f, .34f), new Vector3(.3f, .09f, .3f), bottom, bottom, .015f, 1, -99f);
            for (int k = -2; k <= 2; k++)
            {
                Tube(new Vector3(k * .1f, -.13f, .5f), new Vector3(k * .1f, .03f, .5f), .028f, 0f, 3, Color.white);
                Tube(new Vector3(k * .11f, -.12f, .53f), new Vector3(k * .11f, -.27f, .5f), .022f, 0f, 3, Color.white);
            }

            Tube(new Vector3(0, .3f, .25f), new Vector3(0, .62f, .38f), .03f, .018f, 4, top);
            Tube(new Vector3(0, .62f, .38f), new Vector3(0, .6f, .62f), .018f, .014f, 4, top);
            Ball(new Vector3(0, .6f, .66f), new Vector3(.09f, .09f, .09f), Hx("#fff08a"), Hx("#ffe14a"), .01f, 1, -99f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(new Vector3(s * .28f, .14f, .32f), new Vector3(.09f, .09f, .09f), Color.white, Color.white, 0f, 0, -99f);
                Eye(new Vector3(s * .33f, .15f, .38f), .045f);
                Sheet(new Vector3(s * .42f, -.05f, .1f), new Vector3(s * .42f, -.05f, -.1f), new Vector3(s * .7f, -.2f, -.05f), fin);
            }

            Sheet(new Vector3(0, 0, -.45f), new Vector3(0, .38f, -.95f), new Vector3(0, 0, -.8f), fin);
            Sheet(new Vector3(0, 0, -.45f), new Vector3(0, 0, -.8f), new Vector3(0, -.38f, -.95f), fin);
            Sheet(new Vector3(0, .36f, .1f), new Vector3(0, .6f, -.15f), new Vector3(0, .25f, -.35f), fin);
        }

        private static void Puffer(Color top, Color bottom, Color fin, Color spike)
        {
            var radius = new Vector3(.42f, .38f, .45f);
            Ball(Vector3.zero, radius, top, bottom, .02f, 2, -99f);
            for (int k = 0; k < 26; k++)
            {
                float y = 1f - (k + .5f) / 26f * 1.7f;
                float ring = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                float theta = k * 2.399963f;
                var d = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring);
                if (d.z > .75f || d.z < -.7f) continue;
                Vector3 p = Vector3.Scale(d, radius);
                Tube(p * .98f, p * 1.16f, .035f, 0f, 3, spike);
            }

            Sheet(new Vector3(0, 0, -.42f), new Vector3(0, .22f, -.78f), new Vector3(0, 0, -.7f), fin);
            Sheet(new Vector3(0, 0, -.42f), new Vector3(0, 0, -.7f), new Vector3(0, -.22f, -.78f), fin);
            for (int s = -1; s <= 1; s += 2)
            {
                Sheet(new Vector3(s * .4f, -.02f, .1f), new Vector3(s * .4f, -.02f, -.08f), new Vector3(s * .62f, -.1f, -.04f), fin);
                Ball(new Vector3(s * .22f, .14f, .38f), new Vector3(.1f, .1f, .1f), Color.white, Color.white, 0f, 1, -99f);
                Eye(new Vector3(s * .26f, .15f, .44f), .05f);
            }

            Color lip = Hx("#c97a6a");
            Ball(new Vector3(0, -.08f, .46f), new Vector3(.07f, .05f, .05f), lip, lip, 0f, 0, -99f);
        }

        private static void Horse(Color a, Color b, Color fin)
        {
            Vector3[] points =
            {
                new Vector3(0, .95f, .2f), new Vector3(0, .8f, .06f), new Vector3(0, .6f, 0f), new Vector3(0, .36f, .03f),
                new Vector3(0, .13f, -.08f), new Vector3(0, -.05f, -.22f), new Vector3(0, -.1f, -.4f), new Vector3(0, 0f, -.52f),
                new Vector3(0, .12f, -.5f), new Vector3(0, .15f, -.4f)
            };
            float[] radii = { .12f, .1f, .15f, .16f, .11f, .08f, .06f, .045f, .035f, .025f };
            for (int i = 0; i < points.Length - 1; i++) Tube(points[i], points[i + 1], radii[i], radii[i + 1], 5, i % 2 == 0 ? a : b);
            Tube(points[0] + new Vector3(0, -.02f, .04f), new Vector3(0, .9f, .55f), .065f, .045f, 5, a);
            Ball(new Vector3(0, .42f, .14f), new Vector3(.17f, .2f, .15f), b, b, .02f, 1, -99f);
            Sheet(new Vector3(0, .62f, -.1f), new Vector3(0, .5f, -.38f), new Vector3(0, .3f, -.12f), fin);
            for (int s = -1; s <= 1; s += 2)
            {
                Eye(new Vector3(s * .09f, 1.0f, .24f), .035f);
                Sheet(new Vector3(s * .14f, .62f, .02f), new Vector3(s * .36f, .64f, -.08f), new Vector3(s * .14f, .5f, -.05f), fin);
            }

            for (int k = 0; k < 3; k++)
                Tube(new Vector3(0, 1.0f - k * .04f, .1f - k * .06f), new Vector3(0, 1.14f - k * .05f, .02f - k * .08f), .03f, 0f, 3, b);
        }

        private static void Turtle(Color top, Color bottom, Color skin)
        {
            Ball(Vector3.zero, new Vector3(.52f, .26f, .64f), top, bottom, .05f, 2, -99f);
            Ball(new Vector3(0, -.03f, .78f), new Vector3(.15f, .13f, .18f), skin, skin, .01f, 1, -99f);
            Tube(new Vector3(0, -.02f, .5f), new Vector3(0, -.03f, .72f), .1f, .09f, 5, skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Tube(new Vector3(s * .42f, -.08f, .3f), new Vector3(s * .92f, -.2f, .55f), .09f, .03f, 4, skin);
                Tube(new Vector3(s * .38f, -.08f, -.4f), new Vector3(s * .6f, -.12f, -.7f), .07f, .025f, 4, skin);
                Eye(new Vector3(s * .1f, .03f, .86f), .028f);
            }

            Tube(new Vector3(0, -.05f, -.6f), new Vector3(0, -.08f, -.85f), .05f, 0f, 4, skin);
        }

        private static void Lobster(Color top, Color bottom, Color claw)
        {
            float[][] profile =
            {
                new[] { .06f, .5f, .5f, .5f, 0f }, new[] { .18f, .9f, .9f, .9f, 0f }, new[] { .32f, 1f, 1f, 1f, 0f },
                new[] { .44f, .8f, .8f, .8f, -.05f }, new[] { .56f, .82f, .7f, .7f, -.1f }, new[] { .68f, .78f, .62f, .62f, -.15f },
                new[] { .8f, .7f, .55f, .55f, -.2f }, new[] { .9f, .5f, .4f, .4f, -.25f }
            };
            Vector3[][] r = Loft(profile, 1.3f, .24f, .2f, top, bottom, .008f, .02f);
            var tail = new Vector3(0, r[7][0].y, r[7][0].z);
            Sheet(tail, tail + new Vector3(0, -.02f, -.28f), tail + new Vector3(.22f, -.01f, -.2f), claw);
            Sheet(tail, tail + new Vector3(0, -.02f, -.28f), tail + new Vector3(-.22f, -.01f, -.2f), claw);
            Sheet(tail, tail + new Vector3(.22f, -.01f, -.2f), tail + new Vector3(.12f, 0, -.08f), claw);
            Sheet(tail, tail + new Vector3(-.22f, -.01f, -.2f), tail + new Vector3(-.12f, 0, -.08f), claw);
            for (int s = -1; s <= 1; s += 2)
            {
                Tube(new Vector3(s * .12f, 0f, .55f), new Vector3(s * .22f, .02f, .88f), .08f, .07f, 5, claw);
                Ball(new Vector3(s * .22f, .02f, 1.05f), new Vector3(.17f, .1f, .24f), claw, claw, .012f, 1, -99f);
                Tube(new Vector3(s * .18f, .02f, 1.15f), new Vector3(s * .12f, .02f, 1.36f), .1f, 0f, 4, claw);
                Tube(new Vector3(s * .27f, .02f, 1.15f), new Vector3(s * .32f, .02f, 1.34f), .08f, 0f, 4, claw);
                Tube(new Vector3(s * .04f, .08f, .62f), new Vector3(s * .22f, .22f, 1.25f), .012f, .006f, 3, bottom);
                Tube(new Vector3(s * .22f, .22f, 1.25f), new Vector3(s * .34f, .2f, 1.75f), .006f, .002f, 3, bottom);
                Eye(new Vector3(s * .08f, .1f, .66f), .028f);
                for (int k = 0; k < 4; k++)
                    Tube(new Vector3(s * .1f, -.08f, .4f - k * .14f), new Vector3(s * .28f, -.22f, .46f - k * .14f), .02f, .008f, 3, bottom);
            }
        }
    }
}
