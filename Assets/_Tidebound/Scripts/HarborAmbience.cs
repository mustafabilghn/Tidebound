using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Limanın ortam sesleri: dalga, martı, kuş cıvıltısı, cırcır böcekleri, tekne motorları, uzaktaki gemi düdüğü,
    /// şamandıra çanı ve oyuncunun adımları.
    /// </summary>
    public sealed class HarborAmbience : MonoBehaviour
    {
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Gece kuşlar susar, cırcır böcekleri başlar.")]
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private Transform player;
        [Tooltip("Ötüşlerin geldiği martılar.")]
        [SerializeField] private Transform[] gulls = new Transform[0];
        [Tooltip("Küçük kuşların öttüğü ağaçlar.")]
        [SerializeField] private Transform[] trees = new Transform[0];
        [SerializeField] private Transform[] buoys = new Transform[0];
        [Tooltip("Hareket ederken motor sesi duyulan tekneler.")]
        [SerializeField] private BoatMotion[] boats = new BoatMotion[0];
        [Tooltip("Adada, bu x değerinin batısında ve z değerinin kuzeyinde zemin kumdur.")]
        [SerializeField] private Vector2 sandCorner = new Vector2(-5.15f, -0.4f);
        [Tooltip("Bunun batısında Yengeç Koyu'na giden tahta yol başlar.")]
        [SerializeField] private float sandWest = -10.5f;
        [Tooltip("Bunun kuzeyinde Squid Dock'un tahtaları vardır.")]
        [SerializeField] private float sandNorth = 8f;
        private HarborPlayer walker;

        private AudioSource waves;
        private AudioSource crickets;
        private AudioSource[] engines;
        private AudioClip[] gullClips;
        private AudioClip[] chirpClips;
        private AudioClip[] woodSteps;
        private AudioClip[] sandSteps;
        private AudioClip distantHorn;
        private AudioClip bell;
        private float gullIn = 4f;
        private float chirpIn = 0.8f;
        private float hornIn = 22f;
        private float bellIn = 9f;
        private float walked;
        private Vector3 lastPosition;

        private void Start()
        {
            gullClips = new[] { SoundSynth.Gull(0), SoundSynth.Gull(1), SoundSynth.Gull(2) };
            chirpClips = new[] { SoundSynth.Chirp(0), SoundSynth.Chirp(1), SoundSynth.Chirp(2), SoundSynth.Chirp(3) };
            woodSteps = new[] { SoundSynth.Step(false, 0), SoundSynth.Step(false, 1), SoundSynth.Step(false, 2) };
            sandSteps = new[] { SoundSynth.Step(true, 0), SoundSynth.Step(true, 1), SoundSynth.Step(true, 2) };
            distantHorn = SoundSynth.ShipHorn();
            bell = SoundSynth.Bell();

            waves = Loop(SoundSynth.Waves(11f), SoundMix.Waves * sounds.Atmosphere);
            crickets = Loop(SoundSynth.Crickets(), 0f);
            AudioClip engine = SoundSynth.Engine();
            engines = new AudioSource[boats.Length];
            for (int i = 0; i < boats.Length; i++) engines[i] = Loop(engine, 0f);
            lastPosition = player.position;
            walker = player.GetComponent<HarborPlayer>();
        }

        private AudioSource Loop(AudioClip clip, float level)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = level;
            source.Play();
            return source;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            float level = sounds.Atmosphere * sounds.Ambient * sounds.Surface;
            waves.volume = SoundMix.Waves * level;
            float night = cycle.Night;
            crickets.volume = SoundMix.Crickets * night * level * sounds.Home;

            if (Due(ref gullIn, deltaTime, SoundMix.GullEvery) && gulls.Length > 0 && night < 0.5f)
                sounds.PlayAt(Pick(gullClips), Pick(gulls).position, SoundMix.Gull, Random.Range(0.88f, 1.14f),
                    SoundMix.GullFloor, ambient: true);

            if (Due(ref chirpIn, deltaTime, SoundMix.ChirpEvery) && trees.Length > 0 && night < 0.4f)
                sounds.PlayAt(Pick(chirpClips), Pick(trees).position, SoundMix.Chirp, Random.Range(0.9f, 1.15f),
                    SoundMix.ChirpFloor, ambient: true);

            if (Due(ref hornIn, deltaTime, SoundMix.HornEvery))
                sounds.PlayAt(distantHorn, new Vector3(Random.Range(-25f, 30f), 0f, 35f), SoundMix.DistantHorn,
                    Random.Range(0.75f, 0.95f), 1f, ambient: true);

            if (Due(ref bellIn, deltaTime, SoundMix.BellEvery) && buoys.Length > 0)
                sounds.PlayAt(bell, Pick(buoys).position, SoundMix.Bell, Random.Range(0.92f, 1.06f), SoundMix.BellFloor, ambient: true);

            for (int i = 0; i < boats.Length; i++)
            {
                BoatMotion boat = boats[i];
                bool running = boat.gameObject.activeInHierarchy && boat.Sailing;
                Vector3 at = boat.transform.position;
                float goal = running
                    ? SoundMix.Engine * Mathf.Max(SoundMix.EngineFloor, sounds.Nearness(at)) * boat.transform.localScale.x * level * sounds.Home
                    : 0f;
                engines[i].volume = Mathf.MoveTowards(engines[i].volume, goal, deltaTime * 0.35f);
                engines[i].pitch = Mathf.MoveTowards(engines[i].pitch, running ? 1.05f + i * 0.08f : 0.75f, deltaTime * 0.5f);
                engines[i].panStereo = sounds.Pan(at);
            }

            Footsteps();
        }

        private void Footsteps()
        {
            Vector3 position = player.position;
            float moved = Vector3.Distance(position, lastPosition);
            lastPosition = position;
            // Kayıkta adım sesi olmaz.
            if (moved < 0.001f || walker != null && walker.Aboard)
            {
                walked = SoundMix.Stride * 0.7f; // Yürümeye başlar başlamaz ilk adım duyulsun.
                return;
            }

            walked += moved;
            if (walked < SoundMix.Stride) return;
            walked = 0f;
            bool sand = position.x < sandCorner.x && position.x > sandWest && position.z > sandCorner.y &&
                        position.z < sandNorth;
            sounds.PlayAt(Pick(sand ? sandSteps : woodSteps), position, sand ? SoundMix.SandStep : SoundMix.WoodStep,
                Random.Range(0.9f, 1.12f));
        }

        private static bool Due(ref float timer, float deltaTime, Vector2 every)
        {
            timer -= deltaTime;
            if (timer > 0f) return false;
            timer = Random.Range(every.x, every.y);
            return true;
        }

        private static T Pick<T>(T[] items) => items[Random.Range(0, items.Length)];
    }
}
