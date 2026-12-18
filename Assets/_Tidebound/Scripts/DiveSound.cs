using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Dalışın ses dünyası: sürekli derin su uğultusu, ara sıra yükselen baloncuklar, uzaktan balina şarkısı, kulaç sesleri,
    /// zıpkın atışı ve yeni tür bulunca çalan çan. Dalış bitince hepsi yavaşça kısılır.
    /// </summary>
    public sealed class DiveSound : MonoBehaviour
    {
        [SerializeField] private HarborAudio sounds;

        private AudioSource hum;
        private AudioSource effects;
        private AudioClip[] bubbles;
        private AudioClip breath;
        private AudioClip[] whales;
        private AudioClip[] strokes;
        private AudioClip shot;
        private AudioClip thunk;
        private AudioClip chime;
        private float level;
        private float goal;
        private float bubbleIn = 2f;
        private float whaleIn = 14f;
        private float strokeIn;

        /// <summary>Açıkken dalış sesleri duyulur; HarborAudio.Surface ters yönde yürür.</summary>
        public bool Active { get; set; }

        /// <summary>Balina şarkısı yalnızca denizaltıyla inilen derinlikte duyulur; yüzeye yakın dalışta çalmaz.</summary>
        public bool Deep { get; set; }

        private void Awake()
        {
            bubbles = new[] { DiveSynth.Bubble(0), DiveSynth.Bubble(1), DiveSynth.Bubble(2) };
            breath = DiveSynth.Breath();
            whales = new[] { DiveSynth.Whale(0), DiveSynth.Whale(1) };
            strokes = new[] { DiveSynth.Stroke(0), DiveSynth.Stroke(1), DiveSynth.Stroke(2) };
            shot = DiveSynth.Shot();
            thunk = DiveSynth.Thunk();
            chime = DiveSynth.Chime();

            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = DiveSynth.Deep(12f);
            hum.loop = true;
            hum.spatialBlend = 0f;
            hum.volume = 0f;
            hum.Play();

            effects = gameObject.AddComponent<AudioSource>();
            effects.spatialBlend = 0f;
            effects.playOnAwake = false;
        }

        private void Update()
        {
            goal = Active ? 1f : 0f;
            level = Mathf.MoveTowards(level, goal, Time.deltaTime * (Active ? 0.8f : 0.5f));
            // Yüzeyin sesleri dalışta kısılır, çıkışta geri gelir.
            sounds.Surface = 1f - level;
            hum.volume = sounds.Atmosphere * 0.4f * level;
            if (!Active) return;

            float deltaTime = Time.deltaTime;
            bubbleIn -= deltaTime;
            if (bubbleIn <= 0f)
            {
                bubbleIn = Random.Range(2.2f, 5.5f);
                Play(Random.value < 0.35f ? breath : bubbles[Random.Range(0, bubbles.Length)], 0.28f, Random.Range(0.9f, 1.15f));
            }

            if (!Deep) return;
            whaleIn -= deltaTime;
            if (whaleIn <= 0f)
            {
                whaleIn = Random.Range(38f, 70f);
                Play(whales[Random.Range(0, whales.Length)], 0.42f, Random.Range(0.92f, 1.06f));
            }
        }

        private void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            effects.pitch = pitch;
            effects.panStereo = Random.Range(-0.4f, 0.4f);
            effects.PlayOneShot(clip, sounds.Effects * volume * level);
        }

        /// <summary>Dalıcı hareket ederken kulaç sesi; sıklığı hıza bağlıdır.</summary>
        public void Swim(float speed)
        {
            if (!Active || speed < 0.6f) return;
            strokeIn -= Time.deltaTime * Mathf.Clamp(speed / 3f, 0.5f, 2f);
            if (strokeIn > 0f) return;
            strokeIn = 0.7f;
            Play(strokes[Random.Range(0, strokes.Length)], 0.22f, Random.Range(0.9f, 1.1f));
        }

        /// <summary>Zıpkın atıldı.</summary>
        public void Shoot() => Play(shot, 0.5f, Random.Range(0.95f, 1.08f));

        /// <summary>Zıpkın bir balığa saplandı.</summary>
        public void Strike() => Play(thunk, 0.6f, Random.Range(0.95f, 1.05f));

        /// <summary>Zıpkın boşa gitti: zemine ya da kayaya çarptı.</summary>
        public void Miss() => Play(thunk, 0.25f, Random.Range(1.3f, 1.5f));

        /// <summary>Yeni tür bulundu.</summary>
        public void Discovered()
        {
            effects.pitch = 1f;
            effects.panStereo = 0f;
            effects.PlayOneShot(chime, sounds.Effects * 0.7f);
        }

        /// <summary>Bir an için baloncuk salvosu (suya girerken).</summary>
        public void Burst()
        {
            effects.pitch = 0.9f;
            effects.panStereo = 0f;
            effects.PlayOneShot(breath, sounds.Effects * 0.5f);
        }
    }
}
