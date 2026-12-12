using System;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Gündüz, gün batımı, gece ve şafak döngüsü: güneş (geceleri ay), ortam ışığı, gökyüzü, deniz rengi ve gece
    /// ışıkları. Play modundan çıkınca sahne ve gölgelendirici ayarları gündüze döner.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        private static readonly int GlowId = Shader.PropertyToID("_TideGlow");
        private static readonly int WaterTintId = Shader.PropertyToID("_TideWaterTint");

        /// <summary>Günün bir anının renkleri.</summary>
        [Serializable]
        public struct Mood
        {
            public Color sun;
            public float sunIntensity;
            [Tooltip("Güneşin (veya ayın) açısı.")]
            public Vector3 sunAngles;
            public Color sky;
            public Color ambientSky;
            public Color ambientHorizon;
            public Color ambientGround;
            [Tooltip("Denize uygulanan renk; saydamlık, etkinin gücüdür.")]
            public Color water;
        }

        [SerializeField] private Light sun;
        [SerializeField] private Camera view;
        [Tooltip("Gece oyuncunun çevresini aydınlatan ışık.")]
        [SerializeField] private Light playerLight;
        [Tooltip("Yalnızca gece görünenler (ateş böcekleri).")]
        [SerializeField] private GameObject nightOnly;
        [Tooltip("Yalnızca gündüz görünenler (kelebekler).")]
        [SerializeField] private GameObject[] dayOnly = new GameObject[0];
        [Tooltip("Ufuktaki fenerin dönen ışığı.")]
        [SerializeField] private Transform beam;

        [Header("Süreler (sn)")]
        [SerializeField, Min(1f)] private float daySeconds = 130f;
        [SerializeField, Min(1f)] private float duskSeconds = 24f;
        [SerializeField, Min(1f)] private float nightSeconds = 80f;
        [SerializeField, Min(1f)] private float dawnSeconds = 20f;
        [Tooltip("Oyun döngünün neresinden başlasın: 0 sabah, 0,7 civarı gece.")]
        [SerializeField, Range(0f, 1f)] private float startAt;

        [Header("Renkler")]
        [SerializeField] private Mood day = new Mood
        {
            sun = new Color(1f, 0.93f, 0.80f), sunIntensity = 1.2f, sunAngles = new Vector3(48f, 52f, 0f),
            sky = new Color(0.60f, 0.83f, 0.90f), ambientSky = new Color(0.66f, 0.77f, 0.90f),
            ambientHorizon = new Color(0.60f, 0.62f, 0.62f), ambientGround = new Color(0.44f, 0.36f, 0.30f),
            water = new Color(1f, 1f, 1f, 0f)
        };

        [SerializeField] private Mood sunset = new Mood
        {
            sun = new Color(1f, 0.56f, 0.28f), sunIntensity = 1.05f, sunAngles = new Vector3(19f, 68f, 0f),
            sky = new Color(0.96f, 0.62f, 0.45f), ambientSky = new Color(0.62f, 0.50f, 0.66f),
            ambientHorizon = new Color(0.70f, 0.47f, 0.40f), ambientGround = new Color(0.30f, 0.22f, 0.22f),
            water = new Color(1.5f, 0.74f, 0.64f, 0.9f)
        };

        [SerializeField] private Mood night = new Mood
        {
            sun = new Color(0.54f, 0.67f, 1f), sunIntensity = 0.55f, sunAngles = new Vector3(52f, -28f, 0f),
            sky = new Color(0.05f, 0.09f, 0.20f), ambientSky = new Color(0.27f, 0.35f, 0.62f),
            ambientHorizon = new Color(0.21f, 0.26f, 0.45f), ambientGround = new Color(0.13f, 0.14f, 0.23f),
            water = new Color(0.20f, 0.30f, 0.56f, 1f)
        };

        private float time;

        /// <summary>0 gündüz, 1 gece.</summary>
        public float Night { get; private set; }

        private float Total => daySeconds + duskSeconds + nightSeconds + dawnSeconds;

        /// <summary>Döngünün şu anki yeri (0..1).</summary>
        public float Fraction => time / Total;

        /// <summary>Döngünün verilen anını (0..1) hemen uygular.</summary>
        public void Show(float fraction)
        {
            time = Mathf.Repeat(fraction, 1f) * Total;
            Apply();
        }

        private void Start() => Show(startAt);

        private void Update()
        {
            time = Mathf.Repeat(time + Time.deltaTime, Total);
            Apply();
            if (beam != null) beam.Rotate(0f, 26f * Time.deltaTime, 0f, Space.World);
        }

        private void OnDisable()
        {
            // Gölgelendirici genel değerleri Play modundan sonra da kalır; gündüze döndürülür.
            Shader.SetGlobalFloat(GlowId, 0f);
            Shader.SetGlobalColor(WaterTintId, Color.clear);
        }

        private void Apply()
        {
            Mood mood;
            float dark;
            float t = time;
            if (t < daySeconds)
            {
                mood = day;
                dark = 0f;
            }
            else if ((t -= daySeconds) < duskSeconds)
            {
                float u = t / duskSeconds;
                mood = u < 0.5f ? Blend(day, sunset, u * 2f) : Blend(sunset, night, u * 2f - 1f);
                dark = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, u));
            }
            else if ((t -= duskSeconds) < nightSeconds)
            {
                mood = night;
                dark = 1f;
            }
            else
            {
                float u = (t - nightSeconds) / dawnSeconds;
                mood = u < 0.5f ? Blend(night, sunset, u * 2f) : Blend(sunset, day, u * 2f - 1f);
                dark = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.7f, u));
            }

            Night = dark;
            sun.color = mood.sun;
            sun.intensity = mood.sunIntensity;
            sun.transform.rotation = Quaternion.Euler(mood.sunAngles);
            RenderSettings.ambientSkyColor = mood.ambientSky;
            RenderSettings.ambientEquatorColor = mood.ambientHorizon;
            RenderSettings.ambientGroundColor = mood.ambientGround;
            RenderSettings.fogColor = mood.sky;
            view.backgroundColor = mood.sky;
            Shader.SetGlobalFloat(GlowId, dark);
            Shader.SetGlobalColor(WaterTintId, mood.water);

            playerLight.enabled = dark > 0.02f;
            playerLight.intensity = dark * 3.4f;
            bool fireflies = dark > 0.5f;
            if (nightOnly.activeSelf != fireflies) nightOnly.SetActive(fireflies);
            foreach (GameObject item in dayOnly)
                if (item.activeSelf == fireflies) item.SetActive(!fireflies);
        }

        private static Mood Blend(Mood a, Mood b, float t) => new Mood
        {
            sun = Color.Lerp(a.sun, b.sun, t),
            sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
            sunAngles = Quaternion.Slerp(Quaternion.Euler(a.sunAngles), Quaternion.Euler(b.sunAngles), t).eulerAngles,
            sky = Color.Lerp(a.sky, b.sky, t),
            ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
            ambientHorizon = Color.Lerp(a.ambientHorizon, b.ambientHorizon, t),
            ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t),
            water = Color.Lerp(a.water, b.water, t)
        };
    }
}
