using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki fenerin satın alınan ışığı, üç kademe: 1 lamba yanar; 2 mercek: büyük parıltı ve iki dönen hüzme;
    /// 3 büyük fener: daha geniş parıltı, galeride ampuller ve dört uzun hüzme. Hüzmeler gündüz soluk, gece belirgindir.
    /// Müşteri ve gelir artışını Aquarium uygular; bu bileşen yalnız görüntüdür.
    /// </summary>
    public sealed class LighthouseBeacon : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("1. kademeden itibaren: yanan lamba camı ve küçük parıltı.")]
        [SerializeField] private GameObject lamp;
        [Tooltip("2. kademeden itibaren: büyük parıltı.")]
        [SerializeField] private GameObject lens;
        [Tooltip("Yalnız 2. kademede: iki hüzme.")]
        [SerializeField] private GameObject lensBeams;
        [Tooltip("3. kademede: geniş parıltı ve galeri ampulleri.")]
        [SerializeField] private GameObject grand;
        [Tooltip("3. kademede: dört uzun hüzme.")]
        [SerializeField] private GameObject grandBeams;
        [Tooltip("Hüzmeleri taşıyan, dikey eksende dönen kök (lambanın ortasında).")]
        [SerializeField] private Transform spinner;
        [SerializeField] private Renderer[] beams = new Renderer[0];
        [SerializeField] private Color beamColor = new Color(1f, 0.9f, 0.62f, 1f);
        [SerializeField] private float dayAlpha = 0.04f;
        [SerializeField] private float nightAlpha = 0.095f;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborCamera cameraRig;

        private MaterialPropertyBlock block;

        /// <summary>Yanan kademe (0: sönük).</summary>
        public int Level { get; private set; }

        /// <summary>Kademeyi gösterir; yeni alındıysa kamera bir an fenere bakar.</summary>
        public void Show(int level, bool animate)
        {
            Level = level;
            lamp.SetActive(level >= 1);
            lens.SetActive(level >= 2);
            lensBeams.SetActive(level == 2);
            grand.SetActive(level >= 3);
            grandBeams.SetActive(level >= 3);
            if (!animate || level <= 0) return;
            Vector3 at = spinner.position;
            effects.Sparkle(at, 30);
            effects.Sparkle(at + Vector3.up * 2f, 20);
            cameraRig.Peek(at + Vector3.down * 5f, 2.6f, 1.9f);
        }

        private void Update()
        {
            if (Level < 2) return;
            spinner.Rotate(0f, (Level >= 3 ? 40f : 26f) * Time.deltaTime, 0f, Space.World);
            if (block == null) block = new MaterialPropertyBlock();
            Color color = beamColor;
            color.a = Mathf.Lerp(dayAlpha, nightAlpha, cycle != null ? cycle.Night : 0f);
            block.SetColor(ColorId, color);
            foreach (Renderer beam in beams) beam.SetPropertyBlock(block);
        }
    }
}
