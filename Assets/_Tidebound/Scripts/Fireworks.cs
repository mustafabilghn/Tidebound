using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Havai fişekler: tek mesh'te ışık noktaları (Glow gölgelendiricisi kameraya döndürür; yalnız gece görünür).
    /// Roket iz bırakarak yükselir, tepede rengârenk kıvılcımlara patlar. Dünya koordinatında çalışır.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class Fireworks : MonoBehaviour
    {
        private const int Max = 2600;
        private const float Gravity = 4.2f;

        private struct Spark
        {
            public Vector3 position;
            public Vector3 velocity;
            public Color color;
            public float age;
            public float life;
            public float size;
            public float drag;
            public bool rocket;
            public bool twinkle;
        }

        private static readonly Color[] Colors =
        {
            new Color(1f, 0.78f, 0.25f), new Color(1f, 0.32f, 0.28f), new Color(0.30f, 0.90f, 1f), new Color(1f, 0.45f, 0.80f),
            new Color(0.45f, 1f, 0.50f), new Color(0.75f, 0.60f, 1f), new Color(1f, 0.95f, 0.85f)
        };

        [SerializeField] private HarborAudio sounds;
        [Tooltip("Roketlerin yükseldiği alanın ortası ve yarım genişliği ile derinliği.")]
        [SerializeField] private Vector3 center;
        [SerializeField] private Vector2 half = new Vector2(30f, 14f);
        [Tooltip("Patlama yüksekliği (en az, en çok).")]
        [SerializeField] private Vector2 height = new Vector2(17f, 30f);
        [Tooltip("İki roket arası süre (sn).")]
        [SerializeField] private Vector2 every = new Vector2(0.25f, 0.75f);

        private readonly Spark[] sparks = new Spark[Max];
        private readonly List<Vector3> points = new List<Vector3>(Max * 4);
        private readonly List<Vector2> sizes = new List<Vector2>(Max * 4);
        private readonly List<Color> tints = new List<Color>(Max * 4);
        private Mesh mesh;
        private int next;
        private int alive;
        private float launchIn;
        private AudioClip boom;
        private AudioClip crackle;
        private AudioClip whistle;

        /// <summary>Yeni roket atılıyor mu (durunca havadakiler söner).</summary>
        public bool Launching { get; private set; }

        public void Begin()
        {
            Launching = true;
            launchIn = 0.1f;
        }

        public void End() => Launching = false;

        private void Update() => Step(Time.deltaTime);

        /// <summary>Kıvılcımları ilerletir (editörde önizleme de bunu çağırır).</summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f || !Launching && alive == 0) return;
            if (Launching)
            {
                launchIn -= deltaTime;
                if (launchIn <= 0f)
                {
                    launchIn = Random.Range(every.x, every.y);
                    Launch();
                }
            }

            alive = 0;
            for (int i = 0; i < Max; i++)
            {
                Spark s = sparks[i];
                if (s.age >= s.life) continue;
                s.age += deltaTime;
                if (s.rocket)
                {
                    s.position += s.velocity * deltaTime;
                    // Kuyruk: roketin ardında kısa ömürlü kıvılcımlar.
                    Add(new Spark
                    {
                        position = s.position, velocity = Random.insideUnitSphere * 0.6f + Vector3.down * 1.5f,
                        color = new Color(1f, 0.75f, 0.4f, 0.8f), life = Random.Range(0.25f, 0.5f), size = 0.32f, drag = 2f
                    });
                    if (s.age >= s.life) Explode(s.position, s.color);
                }
                else
                {
                    s.velocity *= Mathf.Exp(-s.drag * deltaTime);
                    s.velocity.y -= Gravity * deltaTime;
                    s.position += s.velocity * deltaTime;
                }

                sparks[i] = s;
                if (s.age < s.life) alive++;
            }

            Draw();
        }

        private void Launch()
        {
            float x = center.x + Random.Range(-half.x, half.x);
            float z = center.z + Random.Range(-half.y, half.y);
            float top = Random.Range(height.x, height.y);
            float rise = Random.Range(0.8f, 1.15f);
            Color color = Colors[Random.Range(0, Colors.Length)];
            var from = new Vector3(x, 2f, z);
            Add(new Spark
            {
                position = from, velocity = new Vector3(Random.Range(-1.2f, 1.2f), (top - 2f) / rise, Random.Range(-1f, 1f)),
                color = color, life = rise, size = 0.6f, rocket = true
            });
            Sound(whistle, from, 0.10f, Random.Range(0.9f, 1.15f));
        }

        private void Explode(Vector3 at, Color color)
        {
            bool ring = Random.value < 0.25f;
            Color second = Random.value < 0.4f ? Colors[Random.Range(0, Colors.Length)] : color;
            int count = Random.Range(100, 160);
            float speed = Random.Range(9f, 15f);
            Quaternion tilt = Random.rotation;
            for (int i = 0; i < count; i++)
            {
                Vector3 way = ring
                    ? tilt * new Vector3(Mathf.Cos(i * Mathf.PI * 2f / count), Mathf.Sin(i * Mathf.PI * 2f / count), 0f)
                    : Random.onUnitSphere;
                bool inner = !ring && i % 3 == 0;
                Add(new Spark
                {
                    position = at, velocity = way * (speed * (inner ? 0.55f : Random.Range(0.85f, 1f))),
                    color = inner ? second : color, life = Random.Range(1.3f, 2.2f), size = Random.Range(0.55f, 0.8f), drag = 1.5f,
                    twinkle = i % 4 == 0
                });
            }

            // Patlamanın ortasında kısa bir parlama.
            Add(new Spark { position = at, color = color, life = 0.35f, size = 6f });
            Sound(boom, at, 0.5f, Random.Range(0.8f, 1.2f));
            if (Random.value < 0.5f) Sound(crackle, at, 0.22f, Random.Range(0.9f, 1.1f));
        }

        private void Sound(AudioClip clip, Vector3 at, float level, float pitch)
        {
            if (sounds != null && Application.isPlaying) sounds.PlayAt(clip, at, level, pitch, 1f, true);
        }

        private void Add(Spark spark)
        {
            if (spark.color.a <= 0f) spark.color.a = 1f;
            sparks[next] = spark;
            next = (next + 1) % Max;
            alive++;
        }

        private void Awake()
        {
            boom = SoundSynth.Boom();
            crackle = SoundSynth.Crackle();
            whistle = SoundSynth.Whistle();
        }

        private void Draw()
        {
            if (mesh == null) Create();
            points.Clear();
            sizes.Clear();
            tints.Clear();
            for (int i = 0; i < Max; i++)
            {
                Spark s = sparks[i];
                float size = 0f;
                Color color = Color.clear;
                if (s.age < s.life)
                {
                    float left = 1f - s.age / s.life;
                    size = s.size * (s.rocket ? 1f : 0.45f + 0.55f * left);
                    color = s.color;
                    color.a *= s.rocket ? 1f : Mathf.Min(1f, left * 2f);
                    if (s.twinkle && left < 0.6f) color.a *= Mathf.Sin(s.age * 45f + i) > 0f ? 1f : 0.15f;
                }

                for (int c = 0; c < 4; c++)
                {
                    points.Add(s.position);
                    sizes.Add(new Vector2(size, 0f));
                    tints.Add(color);
                }
            }

            mesh.SetVertices(points);
            mesh.SetUVs(1, sizes);
            mesh.SetColors(tints);
        }

        private void Create()
        {
            mesh = new Mesh { name = "Fireworks" };
            mesh.MarkDynamic();
            var vertices = new Vector3[Max * 4];
            var corners = new Vector2[Max * 4];
            var triangles = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                corners[i * 4] = new Vector2(-1f, -1f);
                corners[i * 4 + 1] = new Vector2(-1f, 1f);
                corners[i * 4 + 2] = new Vector2(1f, 1f);
                corners[i * 4 + 3] = new Vector2(1f, -1f);
                int t = i * 6, v = i * 4;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }

            mesh.vertices = vertices;
            mesh.uv = corners;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(center, new Vector3(400f, 200f, 400f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}
