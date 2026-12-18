using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Tidebound
{
    /// <summary>
    /// Akan çeşme suyu: her kol bir su yayıdır (ince saydam hortum ve üstünde akan damlalar), düştüğü yerde halkalar
    /// açılır ve damlacıklar sıçrar. Tek mesh her karede yeniden hesaplanır; yalnız görünürken çalışır. Açıldığında su
    /// ağızlardan başlayıp yayılır.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FountainWater : MonoBehaviour
    {
        /// <summary>Bir kol: ağızdan düştüğü yere; lift yayın düz çizginin üstüne ne kadar çıktığı.</summary>
        [Serializable]
        public struct Jet
        {
            public Vector3 from;
            public Vector3 to;
            public float lift;
            [Min(1)] public int drops;
            public float size;
        }

        private const int Segments = 10;
        private const int TubeSides = 4;
        private const int RingSides = 12;
        private const int Rings = 2;
        private const int Splashes = 4;
        private const float Gravity = 7f;

        [SerializeField] private Jet[] jets = new Jet[0];
        [Tooltip("Su açılırken ağızdan en uca varma süresi (saniye).")]
        [SerializeField, Min(0.1f)] private float riseSeconds = 1.6f;
        [Header("Şırıltı")]
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Başı sonuna eklenerek döndürülmüş çeşme kaydı.")]
        [SerializeField] private AudioClip trickle;
        [Tooltip("Ses oyuncunun çeşmeye uzaklığına göre kısılır.")]
        [SerializeField] private Transform listener;
        [SerializeField, Range(0f, 1f)] private float loudness = 1f;
        [SerializeField, Min(0.1f)] private float pitch = 1f;

        private const float FullRange = 6f;
        private const float SilentRange = 26f;
        private AudioSource voice;

        private Mesh mesh;
        private MeshRenderer view;
        private Vector3[] points;
        private Vector3[] normals;
        private float age;

        public void Configure(Jet[] streams, HarborAudio audio, AudioClip recording, Transform player, float volume, float tone)
        {
            jets = streams;
            sounds = audio;
            trickle = recording;
            listener = player;
            loudness = volume;
            pitch = tone;
        }

        private void OnEnable()
        {
            age = 0f;
            Prepare();
            Draw(0f, 0f);
            StartSound();
        }

        private void StartSound()
        {
            if (sounds == null || trickle == null || !Application.isPlaying) return;
            if (voice == null) voice = gameObject.AddComponent<AudioSource>();
            voice.clip = trickle;
            voice.loop = true;
            voice.spatialBlend = 0f;
            voice.pitch = pitch;
            voice.volume = 0f;
            // Aynı klibi çalan iki çeşme üst üste binmesin.
            voice.time = Random.value * (trickle.length - 0.1f);
            voice.Play();
        }

        private void Update()
        {
            age += Time.deltaTime;
            float strength = Mathf.SmoothStep(0f, 1f, age / riseSeconds);
            if (view.isVisible) Draw(age, strength);
            if (voice == null) return;
            Vector3 centre = transform.TransformPoint(mesh.bounds.center);
            Vector3 away = listener.position - centre;
            away.y = 0f;
            float near = Mathf.InverseLerp(SilentRange, FullRange, away.magnitude);
            voice.volume = SoundMix.Fountain * sounds.Atmosphere * sounds.Ambient * sounds.Surface * loudness * strength * near * near;
            voice.panStereo = sounds.Pan(centre) * 0.6f;
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        private static int TubeVerts => (Segments + 1) * TubeSides;
        private static int RingVerts => Rings * RingSides * 2;

        // Üçgenler bir kez kurulur; her karede yalnız köşeler oynar. Alt mesh 0 damlalar, 1 saydam su.
        private void Prepare()
        {
            if (mesh != null) return;
            view = GetComponent<MeshRenderer>();
            var solid = new System.Collections.Generic.List<int>();
            var sheer = new System.Collections.Generic.List<int>();
            var bounds = new Bounds(jets.Length > 0 ? jets[0].from : Vector3.zero, Vector3.zero);
            int count = 0;

            void Face(System.Collections.Generic.List<int> list, int a, int b, int c)
            {
                // İki yüzü de çizilir: ince su her yandan görünür.
                list.Add(a); list.Add(b); list.Add(c);
                list.Add(a); list.Add(c); list.Add(b);
            }

            void Octahedron()
            {
                int s = count;
                for (int k = 0; k < 4; k++)
                {
                    int p = s + 1 + k, q = s + 1 + (k + 1) % 4;
                    Face(solid, s, p, q);
                    Face(solid, s + 5, q, p);
                }

                count += 6;
            }

            foreach (Jet jet in jets)
            {
                bounds.Encapsulate(jet.from + Vector3.up * jet.lift);
                bounds.Encapsulate(jet.to);
                int tube = count;
                for (int i = 0; i < Segments; i++)
                for (int k = 0; k < TubeSides; k++)
                {
                    int a = tube + i * TubeSides + k, b = tube + i * TubeSides + (k + 1) % TubeSides;
                    Face(sheer, a, a + TubeSides, b);
                    Face(sheer, b, a + TubeSides, b + TubeSides);
                }

                count += TubeVerts;
                for (int ring = 0; ring < Rings; ring++)
                {
                    for (int k = 0; k < RingSides; k++)
                    {
                        int a = count + k * 2, b = count + (k + 1) % RingSides * 2;
                        Face(sheer, a, a + 1, b);
                        Face(sheer, b, a + 1, b + 1);
                    }

                    count += RingSides * 2;
                }

                for (int i = 0; i < jet.drops + Splashes; i++) Octahedron();
            }

            points = new Vector3[count];
            normals = new Vector3[count];
            mesh = new Mesh { name = "FountainWater", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(solid, 0, false);
            mesh.SetTriangles(sheer, 1, false);
            bounds.Expand(1.5f);
            mesh.bounds = bounds;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Suyun verilen andaki hali; strength 0..1 suyun yolun ne kadarına vardığıdır.</summary>
        public void Draw(float time, float strength)
        {
            Prepare();
            int at = 0;
            for (int j = 0; j < jets.Length; j++)
            {
                Jet jet = jets[j];
                float seed = j * 0.618f % 1f;

                // Uçuş süresi yayın yüksekliğinden: yukarı çıkış ve tepeden düşüş.
                float apex = Mathf.Max(jet.from.y, (jet.from.y + jet.to.y) * 0.5f + jet.lift);
                float seconds = Mathf.Sqrt(2f * (apex - jet.from.y) / Gravity) + Mathf.Sqrt(2f * Mathf.Max(0.01f, apex - jet.to.y) / Gravity);

                Vector3 Path(float t) => Vector3.LerpUnclamped(jet.from, jet.to, t) + Vector3.up * (4f * jet.lift * t * (1f - t));
                Vector3 flat = jet.to - jet.from;
                flat.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, flat.sqrMagnitude > 1e-4f ? flat.normalized : Vector3.forward);

                // Saydam hortum: yayın gövdesi, uca doğru yayılır.
                for (int i = 0; i <= Segments; i++)
                {
                    float t = strength * i / Segments;
                    Vector3 centre = Path(t);
                    Vector3 along = (Path(t + 0.02f) - Path(t - 0.02f)).normalized;
                    Vector3 other = Vector3.Cross(along, side).normalized;
                    float wobble = 1f + 0.22f * Mathf.Sin((t * 5f - time * 2.6f + seed) * Mathf.PI * 2f);
                    float radius = strength <= 0f ? 0f : jet.size * Mathf.Lerp(0.85f, 1.15f, t) * wobble;
                    for (int k = 0; k < TubeSides; k++)
                    {
                        float angle = k * Mathf.PI * 2f / TubeSides;
                        Vector3 normal = side * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                        points[at] = centre + normal * radius;
                        normals[at++] = normal;
                    }
                }

                // Düştüğü yerde açılıp incelen halkalar.
                Vector3 splash = jet.to + Vector3.up * 0.02f;
                float wet = Mathf.Clamp01((strength - 0.85f) / 0.15f);
                for (int ring = 0; ring < Rings; ring++)
                {
                    float phase = Mathf.Repeat(time * 1.1f + ring / (float)Rings + seed, 1f);
                    float radius = 0.1f + phase * 0.55f, width = 0.09f * (1f - phase) * wet;
                    for (int k = 0; k < RingSides; k++)
                    {
                        float angle = k * Mathf.PI * 2f / RingSides;
                        var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        points[at] = splash + dir * radius;
                        normals[at++] = Vector3.up;
                        points[at] = splash + dir * (radius + width);
                        normals[at++] = Vector3.up;
                    }
                }

                // Yayda akan damlalar: akış yönünde uzar.
                for (int i = 0; i < jet.drops; i++)
                {
                    float t = Mathf.Repeat(time / seconds + (i + seed) / jet.drops, 1f);
                    float size = t > strength || strength <= 0f ? 0f : jet.size * (0.85f + 0.2f * ((i * 7 + j) % 3));
                    Vector3 along = Path(t + 0.02f) - Path(t - 0.02f);
                    Drop(ref at, Path(t), along.normalized, size, size * 3.2f);
                }

                // Sıçrayan damlacıklar.
                for (int i = 0; i < Splashes; i++)
                {
                    float phase = Mathf.Repeat(time * 2.3f + i / (float)Splashes + seed, 1f);
                    float angle = (i * 2.399f + j) % (Mathf.PI * 2f);
                    var away = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 spot = splash + away * (0.08f + phase * 0.3f) + Vector3.up * (Mathf.Sin(phase * Mathf.PI) * 0.26f);
                    float size = jet.size * 0.8f * (1f - phase) * wet;
                    Drop(ref at, spot, Vector3.up, size, size);
                }
            }

            mesh.SetVertices(points);
            mesh.SetNormals(normals);
        }

        private void Drop(ref int at, Vector3 centre, Vector3 along, float width, float length)
        {
            Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.95f ? Vector3.right : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(along, u);
            points[at] = centre + along * length;
            normals[at++] = along;
            for (int k = 0; k < 4; k++)
            {
                Vector3 n = k == 0 ? u : k == 1 ? v : k == 2 ? -u : -v;
                points[at] = centre + n * width;
                normals[at++] = n;
            }

            points[at] = centre - along * length;
            normals[at++] = -along;
        }
    }
}
