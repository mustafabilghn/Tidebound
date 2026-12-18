using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tidebound.EditorTools
{
    /// <summary>Dalış dükkânı menüsünün görselleri: yükseltme simgeleri, su zemini ve dalgıçla denizaltının resimleri.</summary>
    internal static class DiveShopArt
    {
        private const int IconSize = 160;
        private const int PortraitSize = 720;

        // ---------------------------------------------------------------- Simgeler (p: -1..1, y yukarı)

        /// <summary>Yükseltme sırasıyla (bkz. DiveUpgrade) beyaz simgeler.</summary>
        public static Sprite[] Icons() => new[]
        {
            White("shop_harpoon", Harpoon), White("shop_reload", Reload), White("shop_flipper", Flipper), White("shop_silent", Silent),
            White("shop_torpedo", Torpedo), White("shop_engine", Engine), White("shop_lamp", Lamp), White("shop_sonar", Sonar)
        };

        public static Sprite Check() => White("shop_check", p => Segment(p, new Vector2(-0.6f, 0.02f), new Vector2(-0.18f, -0.42f)) < 0.17f ||
                                                              Segment(p, new Vector2(-0.18f, -0.42f), new Vector2(0.64f, 0.44f)) < 0.17f);

        /// <summary>Dibi koyu, üstü açık su.</summary>
        public static Sprite Water() => HarborAssets.Icon("shop_water", 128,
            p => Color.Lerp(new Color(0.02f, 0.10f, 0.20f), new Color(0.14f, 0.55f, 0.68f), (p.y + 1f) * 0.5f));

        private static Sprite White(string name, Func<Vector2, bool> inside) =>
            HarborAssets.Icon(name, IconSize, p => inside(p) ? Color.white : new Color(1f, 1f, 1f, 0f));

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            return (p - a - along * Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude)).magnitude;
        }

        private static bool Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Side(Vector2 u, Vector2 v) => (v.x - u.x) * (p.y - u.y) - (v.y - u.y) * (p.x - u.x);
            float x = Side(a, b), y = Side(b, c), z = Side(c, a);
            return (x >= 0f && y >= 0f && z >= 0f) || (x <= 0f && y <= 0f && z <= 0f);
        }

        private static Vector2 Turn(Vector2 p, float degrees) => Quaternion.Euler(0f, 0f, degrees) * p;

        // Çapraz mil, uçta dikencikli ok, arkada kabza.
        private static bool Harpoon(Vector2 q)
        {
            Vector2 p = Turn(q, -45f);
            bool shaft = Segment(p, new Vector2(-0.82f, 0f), new Vector2(0.5f, 0f)) < 0.075f;
            bool head = Triangle(p, new Vector2(0.95f, 0f), new Vector2(0.46f, 0.27f), new Vector2(0.56f, 0f)) ||
                        Triangle(p, new Vector2(0.95f, 0f), new Vector2(0.56f, 0f), new Vector2(0.46f, -0.27f));
            bool grip = Segment(p, new Vector2(-0.5f, -0.02f), new Vector2(-0.62f, -0.34f)) < 0.11f ||
                        Segment(p, new Vector2(-0.72f, 0f), new Vector2(-0.3f, 0f)) < 0.14f;
            return shaft || head || grip;
        }

        // Dönen ok.
        private static bool Reload(Vector2 q)
        {
            float r = q.magnitude, angle = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
            bool ring = r > 0.48f && r < 0.72f && !(angle > 15f && angle < 80f);
            Vector2 tip = Turn(new Vector2(0.60f, 0f), 15f);
            return ring || Triangle(q, tip + new Vector2(-0.30f, -0.02f), tip + new Vector2(0.30f, -0.10f), tip + new Vector2(0.02f, 0.40f));
        }

        // Ayak cebi ve genişleyen, yarıklı kanat.
        private static bool Flipper(Vector2 q)
        {
            Vector2 p = Turn(q, -35f);
            float width = Mathf.Lerp(0.56f, 0.20f, Mathf.InverseLerp(-0.85f, 0.2f, p.y));
            bool blade = p.y > -0.85f && p.y < 0.22f && Mathf.Abs(p.x) < width &&
                         !(p.y < -0.25f && Mathf.Abs(Mathf.Abs(p.x) - width * 0.36f) < 0.045f);
            bool notch = Triangle(p, new Vector2(-0.22f, -0.86f), new Vector2(0.22f, -0.86f), new Vector2(0f, -0.58f));
            bool foot = Segment(p, new Vector2(0f, 0.28f), new Vector2(0f, 0.66f)) < 0.27f &&
                        Segment(p, new Vector2(0f, 0.52f), new Vector2(0f, 0.75f)) > 0.13f;
            return (blade && !notch) || foot;
        }

        // Kapalı göz: balık fark etmez.
        private static bool Silent(Vector2 q)
        {
            bool lid = Mathf.Abs((q - new Vector2(0f, 0.72f)).magnitude - 0.90f) < 0.085f && q.y < 0.22f && Mathf.Abs(q.x) < 0.76f;
            return lid || Segment(q, new Vector2(-0.52f, -0.08f), new Vector2(-0.70f, -0.36f)) < 0.07f ||
                   Segment(q, new Vector2(-0.19f, -0.19f), new Vector2(-0.26f, -0.53f)) < 0.07f ||
                   Segment(q, new Vector2(0.19f, -0.19f), new Vector2(0.26f, -0.53f)) < 0.07f ||
                   Segment(q, new Vector2(0.52f, -0.08f), new Vector2(0.70f, -0.36f)) < 0.07f;
        }

        private static bool Torpedo(Vector2 q)
        {
            Vector2 p = Turn(q, -40f);
            bool body = Segment(p, new Vector2(-0.4f, 0f), new Vector2(0.45f, 0f)) < 0.27f && Mathf.Abs(p.x - 0.24f) >= 0.05f;
            return body || Triangle(p, new Vector2(-0.42f, 0.10f), new Vector2(-0.92f, 0.52f), new Vector2(-0.66f, 0.04f)) ||
                   Triangle(p, new Vector2(-0.42f, -0.10f), new Vector2(-0.92f, -0.52f), new Vector2(-0.66f, -0.04f));
        }

        // Üç kanatlı pervane.
        private static bool Engine(Vector2 q)
        {
            for (int k = 0; k < 3; k++)
            {
                Vector2 p = Turn(q, -k * 120f);
                var blade = new Vector2((p.x - 0.12f * p.y) / 0.27f, (p.y - 0.50f) / 0.40f);
                if (blade.sqrMagnitude < 1f) return q.magnitude > 0.17f || q.magnitude < 0.09f;
            }

            return q.magnitude < 0.24f && q.magnitude > 0.09f;
        }

        private static bool Lamp(Vector2 q)
        {
            bool head = (q - new Vector2(-0.34f, 0f)).magnitude < 0.46f && q.x < -0.26f;
            bool glass = q.x >= -0.22f && q.x < -0.08f && Mathf.Abs(q.y) < 0.46f;
            return head || glass || Segment(q, new Vector2(0.14f, 0f), new Vector2(0.82f, 0f)) < 0.075f ||
                   Segment(q, new Vector2(0.12f, 0.28f), new Vector2(0.74f, 0.55f)) < 0.075f ||
                   Segment(q, new Vector2(0.12f, -0.28f), new Vector2(0.74f, -0.55f)) < 0.075f;
        }

        private static bool Sonar(Vector2 q)
        {
            float r = q.magnitude;
            return Mathf.Abs(r - 0.80f) < 0.06f || Mathf.Abs(r - 0.46f) < 0.055f || r < 0.13f ||
                   Segment(q, Vector2.zero, new Vector2(0.56f, 0.56f)) < 0.07f || (q - new Vector2(-0.36f, 0.48f)).magnitude < 0.12f;
        }

        // ---------------------------------------------------------------- Resimler

        /// <summary>Dalış kıyafetli balıkçının resmi (önden, hafif yandan).</summary>
        public static Sprite DiverPortrait(HarborPlayer player, DiveZone dive)
        {
            GameObject clone = Object.Instantiate(player.Model.gameObject);
            Material lens = null;
            try
            {
                Stage(clone);
                // Kurulum anında model T duruşundadır; bekleme duruşuna getirilir.
                Animator animator = clone.GetComponentInChildren<Animator>() ?? player.Model.GetComponentInParent<Animator>();
                if (animator != null && animator.runtimeAnimatorController != null)
                    foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                    {
                        if (!clip.name.Contains("Idle")) continue;
                        clip.SampleAnimation(animator.transform.IsChildOf(clone.transform) ? animator.gameObject : clone, 0.2f);
                        break;
                    }

                var outfit = new SerializedObject(new SerializedObject(dive).FindProperty("outfit").objectReferenceValue);
                SerializedProperty parts = outfit.FindProperty("parts"), meshes = outfit.FindProperty("meshes");
                var suit = (Material)outfit.FindProperty("suit").objectReferenceValue;
                // Çizim, malzemenin ayarlarını değiştirebiliyor; cam bu yüzden kopyasıyla çizilir.
                Material glass = lens = new Material((Material)outfit.FindProperty("glass").objectReferenceValue);
                foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
                {
                    // Eldeki eşyalar (olta, kova) resme girmez.
                    if (renderer is MeshRenderer) renderer.enabled = false;
                    if (!(renderer is SkinnedMeshRenderer skin)) continue;
                    for (int i = 0; i < parts.arraySize; i++)
                    {
                        if (parts.GetArrayElementAtIndex(i).objectReferenceValue.name != skin.name) continue;
                        var mesh = (Mesh)meshes.GetArrayElementAtIndex(i).objectReferenceValue;
                        skin.sharedMesh = mesh;
                        skin.sharedMaterials = mesh.subMeshCount > 1 ? new[] { suit, glass } : new[] { suit };
                        Bounds bounds = skin.localBounds;
                        bounds.Expand(1.2f);
                        skin.localBounds = bounds;
                    }
                }

                return Portrait("shop_diver", clone, 155f, 6f, 0.92f);
            }
            finally
            {
                Object.DestroyImmediate(clone);
                if (lens != null) Object.DestroyImmediate(lens);
            }
        }

        public static Sprite SubPortrait(SubZone deep)
        {
            var craft = (Transform)new SerializedObject(deep).FindProperty("craft").objectReferenceValue;
            GameObject clone = Object.Instantiate(craft.gameObject);
            try
            {
                Stage(clone);
                foreach (Light light in clone.GetComponentsInChildren<Light>(true)) light.enabled = false;
                // Far huzmesi ve parıltısı resimde leke gibi durur.
                foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
                    if (renderer.sharedMaterial != null && renderer.sharedMaterial.renderQueue >= 3000 &&
                        (renderer.name == "Hale" || renderer.name == "Koniler"))
                        renderer.enabled = false;
                return Portrait("shop_sub", clone, 225f, 10f, 0.98f);
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }
        }

        // Sahnedeki her şeyden uzakta, kendi başına.
        private static void Stage(GameObject model)
        {
            model.SetActive(true);
            model.transform.SetParent(null);
            model.transform.SetPositionAndRotation(new Vector3(0f, 3000f, 0f), Quaternion.identity);
        }

        // Saydam zeminli resim: siyah ve beyaz zeminde iki çekimin farkı saydamlığı verir.
        private static Sprite Portrait(string name, GameObject model, float yaw, float pitch, float fill)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer) continue;
                Bounds b = renderer.bounds;
                if (renderer is SkinnedMeshRenderer skin)
                {
                    var baked = new Mesh();
                    skin.BakeMesh(baked, true);
                    baked.RecalculateBounds();
                    b = new Bounds(skin.transform.TransformPoint(baked.bounds.center), baked.bounds.size * skin.transform.lossyScale.x);
                    Object.DestroyImmediate(baked);
                }

                if (first) bounds = b;
                else bounds.Encapsulate(b);
                first = false;
            }

            var temporary = new List<Object>();
            bool fog = RenderSettings.fog, async = ShaderUtil.allowAsyncCompilation;
            try
            {
                RenderSettings.fog = false;
                ShaderUtil.allowAsyncCompilation = false;
                var cameraObject = new GameObject("TmpCam");
                temporary.Add(cameraObject);
                var camera = cameraObject.AddComponent<Camera>();
                float size = Mathf.Max(bounds.size.y, bounds.size.x * 0.9f, bounds.size.z * 0.9f);
                Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
                camera.fieldOfView = 20f;
                float away = size / fill * 0.5f / Mathf.Tan(10f * Mathf.Deg2Rad);
                camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * away, rotation);
                camera.farClipPlane = away + 60f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                var target = new RenderTexture(PortraitSize, PortraitSize, 24);
                temporary.Add(target);
                camera.targetTexture = target;
                var read = new Texture2D(PortraitSize, PortraitSize, TextureFormat.RGBA32, false);
                temporary.Add(read);

                Color[] Shot(Color back)
                {
                    camera.backgroundColor = back;
                    camera.Render();
                    camera.Render();
                    RenderTexture.active = target;
                    read.ReadPixels(new Rect(0, 0, PortraitSize, PortraitSize), 0, 0);
                    read.Apply();
                    RenderTexture.active = null;
                    return read.GetPixels();
                }

                // İlk çekimde mesh'ler hazır olmayabilir; biri atılır.
                Shot(Color.black);
                Color[] black = Shot(Color.black), white = Shot(Color.white);
                var result = new Color[black.Length];
                for (int i = 0; i < black.Length; i++)
                {
                    float alpha = 1f - Mathf.Clamp01((white[i].r - black[i].r + white[i].g - black[i].g + white[i].b - black[i].b) / 3f);
                    result[i] = alpha < 0.01f ? Color.clear : new Color(black[i].r / alpha, black[i].g / alpha, black[i].b / alpha, alpha);
                }

                camera.targetTexture = null;
                read.SetPixels(result);
                read.Apply();
                return Save(name, read);
            }
            finally
            {
                RenderSettings.fog = fog;
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = null;
                foreach (Object item in temporary) Object.DestroyImmediate(item);
            }
        }

        private static Sprite Save(string name, Texture2D texture)
        {
            string path = $"{HarborAssets.Root}/Textures/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return HarborAssets.Load<Sprite>(path);
        }
    }
}
