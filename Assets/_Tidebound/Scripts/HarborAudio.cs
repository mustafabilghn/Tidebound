using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Oyun sesleri. Balık yakalama ve su sesi dosyalardan, diğerleri çalışma anında üretilir. Dünyadaki sesler
    /// oyuncuya uzaklığa göre kısılır ve ekrandaki yerine göre sağa veya sola kayar. Düzeyler <see cref="SoundMix"/>
    /// içindedir.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class HarborAudio : MonoBehaviour
    {
        private const int Voices = 12;

        [Tooltip("Bütün oyunun ses düzeyi.")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [Tooltip("Uzaklık bu nesneye göre ölçülür (oyuncu).")]
        [SerializeField] private Transform ear;
        [SerializeField] private Camera view;
        [Tooltip("Balık yakalanınca.")]
        [SerializeField] private AudioClip catchClip;
        [Tooltip("Balık sudan zıplarken ve sürü yer değiştirirken.")]
        [SerializeField] private AudioClip splashClip;
        [Tooltip("Restoranda tabak masaya konunca.")]
        [SerializeField] private AudioClip plateClip;
        [Tooltip("Balık günlüğünün sayfası çevrilince.")]
        [SerializeField] private AudioClip pageClip;
        [Tooltip("Hazine kazılırken kürek toprağa her girişinde; biri rastgele seçilir.")]
        [SerializeField] private AudioClip[] digClips = new AudioClip[0];
        [Tooltip("Bu uzaklığa kadar sesler tam duyulur.")]
        [SerializeField, Min(0f)] private float fullRange = 5f;
        [Tooltip("Bu uzaklıktan sonra sesler en kısık hâlindedir.")]
        [SerializeField, Min(1f)] private float farRange = 28f;

        private AudioSource source;
        private AudioSource[] world;
        private int next;
        private AudioClip transferClip;
        private AudioClip knockClip;
        private AudioSource hammer;
        private float nextKnock;
        private AudioClip coinClip;
        private AudioClip purchaseClip;
        private AudioClip goalClip;
        private AudioClip fanfareClip;
        private AudioClip hornClip;
        private AudioClip tootClip;
        private AudioClip[] voiceClips;
        private AudioClip gullClip;
        private float duckUntil;
        private float nextSquawk;
        private float nextToot;
        private float nextVoice;

        public float Volume => volume;
        /// <summary>Eylem ve ödül seslerinin yüksekliği (ayarlardaki Effects ile).</summary>
        public float Effects => volume * GameSettings.Effects;
        /// <summary>Ortam seslerinin yüksekliği: dalga, martı, kuş, çan, tekne motoru, çeşme, derin deniz (Ambience ile).</summary>
        public float Atmosphere => volume * GameSettings.Ambience;
        /// <summary>Yükseltme ve görev sesleri duyulsun diye ortam sesleri kısa süre kısılır.</summary>
        public float Ambient { get; private set; } = 1f;

        /// <summary>
        /// Evin sesleri ne kadar duyulur: 1 evde, 0 ufuk adasında. Vapur yolculuğunda ShipVoyage ayarlar; sesler yavaşça kısılır ve
        /// eve yaklaşırken yavaşça geri gelir. Yalnız dalga sesi, para sesi ve yolculuğun kendi sesleri bundan etkilenmez.
        /// </summary>
        public float Home { get; private set; } = 1f;

        /// <summary>Home'un ulaşmaya çalıştığı değer.</summary>
        public float HomeGoal { get; set; } = 1f;

        /// <summary>Su altındayken sudan dışarıdaki seslerin (dalga, martı, kuş, tekne) duyulma oranı: 1 yüzeyde, 0 dalışta.</summary>
        public float Surface { get; set; } = 1f;

        public void PlayCatch() => Play(catchClip, SoundMix.Catch * Home);
        public void PlayTransfer(int index) => Play(transferClip, SoundMix.Transfer * Home);
        public void PlayCoins() => Play(coinClip, SoundMix.Coins);
        /// <summary>Final kutlamasının kısa borusu.</summary>
        public void PlayFanfare() => Play(fanfareClip, SoundMix.Purchase);

        /// <summary>Tersanede yerine oturan parçanın tak sesi; art arda gelenler seyreltilir.</summary>
        public void PlayKnock(Vector3 at, float pitch)
        {
            if (knockClip == null || !Ready(ref nextKnock, SoundMix.KnockGap)) return;
            hammer.pitch = pitch * Random.Range(0.94f, 1.06f);
            hammer.panStereo = Pan(at);
            hammer.PlayOneShot(knockClip, Effects * SoundMix.Knock * Mathf.Max(SoundMix.KnockFloor, Nearness(at)));
        }

        /// <summary>Hazine kazılırken kürek toprağa girer; adada da duyulur.</summary>
        public void PlayDig(Vector3 at)
        {
            if (digClips.Length > 0)
                PlayAt(digClips[Random.Range(0, digClips.Length)], at, SoundMix.Dig, Random.Range(0.95f, 1.05f), SoundMix.DigFloor, true);
        }

        /// <summary>Tabak masaya konur; garson uzaktaki masaya koyduysa daha kısık duyulur.</summary>
        public void PlayPlate(Vector3 at) => PlayAt(plateClip, at, SoundMix.Plate, Random.Range(0.96f, 1.05f));
        /// <summary>Limandaki teknelerin düdüğü; evden uzakta duyulmaz.</summary>
        public void PlayHorn() => Play(hornClip, SoundMix.ShipHorn * Home);

        /// <summary>Oyuncunun kendi vapurunun düdüğü; nerede olursa olsun duyulur.</summary>
        public void PlayShipHorn() => Play(hornClip, SoundMix.ShipHorn);
        /// <summary>Günlükte sayfa çevrilir.</summary>
        public void PlayPage() => Play(pageClip, SoundMix.Page);

        public void PlayPurchase()
        {
            duckUntil = Time.time + 2f;
            Play(purchaseClip, SoundMix.Purchase);
        }

        public void PlayGoal()
        {
            duckUntil = Mathf.Max(duckUntil, Time.time + 0.8f);
            Play(goalClip, SoundMix.Goal);
        }

        /// <summary>Balık her sudan çıkışında ve suya düşüşünde çalar; uzaktakiler daha kısıktır.</summary>
        public void PlayJump(Vector3 at) =>
            PlayAt(splashClip, at, SoundMix.JumpSplash, Random.Range(0.92f, 1.08f), SoundMix.JumpFloor);

        /// <summary>Dalıcı suya girerken ve sudan çıkarken; ufuk adasında ve su altında da duyulur.</summary>
        public void PlayDive(Vector3 at) =>
            PlayAt(splashClip, at, SoundMix.JumpSplash * 1.2f, Random.Range(0.85f, 0.95f), 1f, true);

        /// <summary>Levrek sürüsü yer değiştirirken.</summary>
        public void PlaySplash(Vector3 at) => PlayAt(splashClip, at, SoundMix.SchoolSplash, Random.Range(0.92f, 1.08f));

        public void PlayToot(Vector3 at)
        {
            if (Ready(ref nextToot, SoundMix.TootGap))
                PlayAt(tootClip, at, SoundMix.Toot, Random.Range(0.9f, 1.1f), SoundMix.TootFloor);
        }

        /// <summary>Havalanan martının sesi.</summary>
        public void PlayGull(Vector3 at)
        {
            if (Ready(ref nextSquawk, SoundMix.SquawkGap))
                PlayAt(gullClip, at, SoundMix.Squawk, Random.Range(0.95f, 1.2f), SoundMix.SquawkFloor);
        }

        /// <summary>Müşterinin sevimli, anlaşılmaz konuşması.</summary>
        public void PlayVoice(Vector3 at)
        {
            if (Ready(ref nextVoice, SoundMix.VoiceGap))
                PlayAt(voiceClips[Random.Range(0, voiceClips.Length)], at, SoundMix.Voice, Random.Range(0.9f, 1.15f),
                    SoundMix.VoiceFloor);
        }

        /// <param name="floor">Çok uzakta bile duyulan en küçük oran.</param>
        /// <param name="anywhere">Evin sesleri kısılsa bile (ufuk adasında) duyulur; adadaki işlerin sesleri için.</param>
        /// <param name="ambient">Ortam sesi: ayarlardaki Ambience ile kısılır.</param>
        public void PlayAt(AudioClip clip, Vector3 position, float level, float pitch = 1f, float floor = 0f, bool anywhere = false,
            bool ambient = false)
        {
            if (clip == null || world == null) return;
            float loudness = level * (ambient ? Atmosphere : Effects) * Mathf.Max(floor, Nearness(position)) * Ambient * (anywhere ? 1f : Surface * Home);
            if (loudness < 0.003f) return;

            AudioSource voice = world[next];
            next = (next + 1) % world.Length;
            voice.Stop();
            voice.clip = clip;
            voice.volume = loudness;
            voice.pitch = pitch;
            voice.panStereo = Pan(position);
            voice.Play();
        }

        /// <summary>Yakınlık: oyuncunun yanında 1, uzakta 0.</summary>
        public float Nearness(Vector3 position)
        {
            Vector3 offset = position - ear.position;
            offset.y = 0f;
            float t = Mathf.InverseLerp(farRange, fullRange, offset.magnitude);
            return t * t;
        }

        /// <summary>Ekranın solunda -, sağında + değer.</summary>
        public float Pan(Vector3 position) =>
            Mathf.Clamp((view.WorldToViewportPoint(position).x - 0.5f) * 1.2f, -0.75f, 0.75f);

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            world = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                world[i] = gameObject.AddComponent<AudioSource>();
                world[i].playOnAwake = false;
                world[i].spatialBlend = 0f;
            }

            hammer = gameObject.AddComponent<AudioSource>();
            hammer.playOnAwake = false;
            hammer.spatialBlend = 0f;

            knockClip = SoundSynth.Knock();
            transferClip = Tones("Transfer", new[] { 520f }, 0.07f, 0.5f);
            coinClip = Tones("Coins", new[] { 988f, 1319f, 1568f }, 0.08f, 0.5f);
            purchaseClip = Tones("Purchase", new[] { 523f, 659f, 784f, 1047f }, 0.11f, 0.55f);
            goalClip = Tones("Goal", new[] { 659f, 880f }, 0.13f, 0.45f);
            fanfareClip = Tones("Fanfare", new[] { 523f, 523f, 523f, 659f, 784f, 659f, 784f, 1047f }, 0.16f, 0.55f);
            hornClip = SoundSynth.ShipHorn();
            tootClip = SoundSynth.Toot();
            voiceClips = new[] { SoundSynth.Voice(0), SoundSynth.Voice(1), SoundSynth.Voice(2), SoundSynth.Voice(3) };
            gullClip = SoundSynth.Gull(2);
        }

        private void Update()
        {
            Ambient = Mathf.MoveTowards(Ambient, Time.time < duckUntil ? SoundMix.Ducked : 1f, Time.deltaTime * 3f);
            // Rota zaten yumuşak değişir; bu yalnız ani sıçramaları (örneğin kayıt yükleme) yumuşatır.
            Home = Mathf.MoveTowards(Home, HomeGoal, Time.deltaTime * 0.5f);
        }

        private static bool Ready(ref float next, float gap)
        {
            if (Time.time < next) return false;
            next = Time.time + gap;
            return true;
        }

        private void Play(AudioClip clip, float level)
        {
            // Su altında para, satın alma ve görev sesleri de susar: orada yalnız su sesleri vardır.
            if (clip != null) source.PlayOneShot(clip, Effects * level * Surface);
        }

        private static AudioClip Tones(string name, float[] notes, float noteSeconds, float level)
        {
            int perNote = Mathf.CeilToInt(noteSeconds * SoundSynth.Rate);
            int tail = perNote * 2;
            float[] data = new float[perNote * notes.Length + tail];

            for (int n = 0; n < notes.Length; n++)
            {
                int start = n * perNote;
                int length = perNote + tail;
                for (int i = 0; i < length && start + i < data.Length; i++)
                {
                    float t = i / (float)SoundSynth.Rate;
                    float envelope = Mathf.Clamp01(i / (SoundSynth.Rate * 0.006f)) * Mathf.Exp(-t / (noteSeconds * 0.75f));
                    envelope *= 1f - i / (float)length;
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * notes[n] * t);
                    data[start + i] += wave * envelope * level * 0.6f;
                }
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
