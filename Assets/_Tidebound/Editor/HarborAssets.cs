using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Tidebound.EditorTools
{
    /// <summary>
    /// Tidebound'ın kendi assetlerini üretir. Yalnızca <see cref="Root"/> altına yazar ve her asseti tek tek
    /// kaydeder; AssetDatabase.SaveAssets bilerek kullanılmaz (projedeki başka kirli assetleri de yazardı).
    /// </summary>
    internal static class HarborAssets
    {
        public const string Root = "Assets/_Tidebound";
        private const string KayKit = "Assets/ThirdParty/KayKit";

        private const string FontCharacters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "çÇğĞıİöÖşŞüÜâÂîÎûÛ’‘“”–—…•·×°";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ---------------------------------------------------------------- Malzemeler

        public static Material Lit(string name, Color color, float smoothness = 0.08f, Color? emission = null)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            return Saved(material);
        }

        /// <summary>Yarı saydam Lit malzeme (cam, su, baloncuk); gölge düşürmez.</summary>
        public static Material Clear(string name, Color color, float smoothness = 0.6f)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", 5f);
            material.SetFloat("_DstBlend", 10f);
            material.SetFloat("_SrcBlendAlpha", 1f);
            material.SetFloat("_DstBlendAlpha", 10f);
            material.SetFloat("_ZWrite", 0f);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("ShadowCaster", false);
            return Saved(material);
        }

        public static Material Unlit(string name, Color color)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            return Saved(material);
        }

        public static Material Textured(string name, string texturePath)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", Load<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.05f);
            return Saved(material);
        }

        /// <summary>Gölgelendiricisinin kendi varsayılan değerleriyle bir materyal.</summary>
        public static Material Plain(string name, string shaderName) => Saved(MaterialAsset(name, shaderName));

        /// <summary>Gece ışık lekeleri; source DstColor ise altındaki rengi parlatır.</summary>
        public static Material Glow(string name, bool faceCamera, UnityEngine.Rendering.BlendMode source)
        {
            Material material = MaterialAsset(name, "Tidebound/Glow");
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Billboard", faceCamera ? 1f : 0f);
            material.SetFloat("_SrcBlend", (float)source);
            return Saved(material);
        }

        public static Material Forest() =>
            Textured("Nature", KayKit + "/ForestNaturePack/Textures/forest_texture.png");

        public static Material Ocean(Vector4 shoreA, Vector4 shoreB)
        {
            Material material = MaterialAsset("Ocean", "Tidebound/Ocean");
            material.SetVector("_ShoreA", shoreA);
            material.SetVector("_ShoreB", shoreB);
            return Saved(material);
        }

        private static Material MaterialAsset(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader bulunamadı: " + shaderName);

            EnsureFolder(Root + "/Materials");
            string path = $"{Root}/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            return material;
        }

        private static T Saved<T>(T asset) where T : UnityEngine.Object
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        // ---------------------------------------------------------------- Meshler

        public static Mesh Save(string name, Mesh mesh)
        {
            EnsureFolder(Root + "/Meshes");
            string path = $"{Root}/Meshes/{name}.asset";
            mesh.name = name;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return Saved(existing);
        }

        /// <summary>
        /// Mesh assetini yerinde doldurur (GUID korunur). Kemikli mesh'ler için: <see cref="Save"/> içindeki
        /// kopyalama, var olan assetin üzerine yazarken onların köşe verisini boş bırakıyor.
        /// </summary>
        public static Mesh Fill(string name, Action<Mesh> write)
        {
            EnsureFolder(Root + "/Meshes");
            string path = $"{Root}/Meshes/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            mesh.Clear(false);
            write(mesh);
            if (!isNew) return Saved(mesh);

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static Mesh OceanGrid(float size, int cells, Vector3 center)
        {
            var vertices = new Vector3[(cells + 1) * (cells + 1)];
            var triangles = new int[cells * cells * 6];
            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
                vertices[z * (cells + 1) + x] = center + new Vector3((x / (float)cells - 0.5f) * size, 0f,
                    (z / (float)cells - 0.5f) * size);

            int t = 0;
            for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x;
                int b = a + cells + 1;
                triangles[t++] = a;
                triangles[t++] = b;
                triangles[t++] = a + 1;
                triangles[t++] = a + 1;
                triangles[t++] = b;
                triangles[t++] = b + 1;
            }

            var mesh = new Mesh { name = "Ocean", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save("Ocean", mesh);
        }

        /// <summary>
        /// Aynı içeriği yeniden yazmaz: Unity bellekte tuttuğu dosyanın üstüne yazılmasına izin vermez (Win32 1224).
        /// </summary>
        public static void WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) return;
            File.WriteAllBytes(path, bytes);
        }

        // ---------------------------------------------------------------- Arayüz görselleri

        /// <summary>Piksel işlevi -1..1 koordinatlarında renk döndürür; kenarlar 4x4 örnekle yumuşatılır.</summary>
        public static Sprite Icon(string name, int size, Func<Vector2, Color> shade, float border = 0f)
        {
            EnsureFolder(Root + "/Textures");
            string path = $"{Root}/Textures/{name}.png";

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.clear;
                float alpha = 0f;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / 4f) / size * 2f - 1f, (y + (sy + 0.5f) / 4f) / size * 2f - 1f);
                    Color c = shade(p);
                    sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, 0f);
                    alpha += c.a;
                }

                pixels[y * size + x] = alpha > 0f
                    ? new Color(sum.r / alpha, sum.g / alpha, sum.b / alpha, alpha / 16f)
                    : new Color(1f, 1f, 1f, 0f);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            WriteIfChanged(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteBorder = Vector4.one * border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return Load<Sprite>(path);
        }

        public static Sprite Panel() => Icon("ui_panel", 64, p =>
        {
            const float radius = 0.7f;
            Vector2 corner = new Vector2(Mathf.Max(Mathf.Abs(p.x) - (1f - radius), 0f), Mathf.Max(Mathf.Abs(p.y) - (1f - radius), 0f));
            return corner.magnitude <= radius ? Color.white : Color.clear;
        }, 24f);

        public static Sprite RingSprite() => Icon("ui_ring", 128, p =>
        {
            float d = p.magnitude;
            return d <= 0.98f && d >= 0.66f ? Color.white : Color.clear;
        });

        public static Sprite Disc() => Icon("ui_disc", 128, p => p.magnitude <= 0.98f ? Color.white : Color.clear);

        public static Sprite Coin() => Icon("icon_coin", 128, p =>
        {
            float d = p.magnitude;
            if (d > 0.96f) return Color.clear;
            if (d > 0.76f) return new Color(0.85f, 0.55f, 0.1f);
            bool mark = Mathf.Abs(p.x) + Mathf.Abs(p.y) < 0.4f;
            return mark ? new Color(1f, 0.95f, 0.65f) : new Color(1f, 0.79f, 0.22f);
        });

        public static Sprite FishIcon() => Icon("icon_fish", 128, p =>
        {
            Vector2 body = new Vector2((p.x - 0.16f) / 0.74f, p.y / 0.5f);
            bool inBody = body.sqrMagnitude <= 1f;
            bool inTail = p.x < -0.45f && p.x > -0.96f && Mathf.Abs(p.y) < (-p.x - 0.4f) * 0.95f;
            if (!inBody && !inTail) return Color.clear;
            if ((p - new Vector2(0.56f, 0.12f)).magnitude < 0.1f) return new Color(0.08f, 0.16f, 0.26f);
            return inTail ? new Color(1f, 0.64f, 0.3f) : new Color(0.62f, 0.88f, 1f);
        });

        // ---------------------------------------------------------------- Yazı tipi

        /// <summary>
        /// Türkçe harfleri önceden içeren sabit (static) TMP fontu. Projedeki dinamik yedek font böylece hiç
        /// kullanılmaz ve değişmez.
        /// </summary>
        public static TMP_FontAsset Font()
        {
            EnsureFolder(Root + "/Fonts");
            string path = Root + "/Fonts/HarborFont SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            Font source = Load<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(FontCharacters, out string missing))
                Debug.LogWarning("[Tidebound] Fontta eksik karakterler: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = "HarborFont SDF";
            AssetDatabase.CreateAsset(font, path);

            font.atlasTexture.name = "HarborFont Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = "HarborFont Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            return Saved(font);
        }

        public static Material OutlineText(TMP_FontAsset font)
        {
            string path = Root + "/Fonts/HarborFont Outline.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = "HarborFont Outline" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.14f);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.05f, 0.1f, 0.18f, 1f));
            return Saved(material);
        }

        // ---------------------------------------------------------------- Animasyon

        public static RuntimeAnimatorController FisherAnimator()
        {
            EnsureFolder(Root + "/Animations");
            string path = Root + "/Animations/Fisher.controller";
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) return existing;

            AnimationClip idle = Clip("Rig_Medium_General.fbx", "Idle_A");
            AnimationClip walk = Clip("Rig_Medium_MovementBasic.fbx", "Walking_A");

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idleState = machine.AddState("Idle");
            idleState.motion = idle;
            AnimatorState walkState = machine.AddState("Walk");
            walkState.motion = walk;
            walkState.speed = 1.5f;
            machine.defaultState = idleState;
            Link(idleState, walkState, AnimatorConditionMode.Greater);
            Link(walkState, idleState, AnimatorConditionMode.Less);
            return Saved(controller);
        }

        private static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.12f;
            transition.AddCondition(mode, 0.1f, "Speed");
        }

        private static AnimationClip Clip(string file, string clip)
        {
            string path = $"{KayKit}/CharacterAnimations/Rig_Medium/{file}";
            AnimationClip found = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == clip);
            if (found == null) throw new InvalidOperationException($"{clip} animasyonu bulunamadı: {path}");
            return found;
        }

        public static HarborConfig Config()
        {
            EnsureFolder(Root + "/Data");
            string path = Root + "/Data/HarborConfig.asset";
            HarborConfig config = AssetDatabase.LoadAssetAtPath<HarborConfig>(path);
            if (config != null) return config; // Elle yapılan ayarlar korunur.

            config = ScriptableObject.CreateInstance<HarborConfig>();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        public static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Asset bulunamadı: " + path);
            return asset;
        }
    }
}
