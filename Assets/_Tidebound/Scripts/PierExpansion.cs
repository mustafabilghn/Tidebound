using UnityEngine;

namespace Tidebound
{
    /// <summary>Yeni koy iskelesi: satın alınınca iskelet sudan yükselir, tahtalar tek tek döşenir.</summary>
    public sealed class PierExpansion : MonoBehaviour
    {
        private const float RiseSeconds = 1.3f;
        private const float RiseDepth = 2.2f;
        private const float PlankInterval = 0.11f;

        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Satın alınmadan önce suda duran eski kazıklar; ne olacağını söyleyen yazı yoktur.")]
        [SerializeField] private GameObject teaser;
        [SerializeField] private Transform frame;
        [SerializeField] private Transform[] planks = new Transform[0];
        [SerializeField] private GameObject decorations;

        private float time = -1f;
        private int laid;
        private float[] drop;
        private Vector3[] rest;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            drop = new float[planks.Length];
            rest = new Vector3[planks.Length];
            for (int i = 0; i < planks.Length; i++)
            {
                rest[i] = planks[i].localPosition;
                planks[i].gameObject.SetActive(false);
            }

            frame.gameObject.SetActive(false);
            decorations.SetActive(false);
            teaser.SetActive(true);
        }

        /// <summary>İnşaatı başlatır; bitince <see cref="IsOpen"/> true olur.</summary>
        public void Build()
        {
            if (time >= 0f) return;
            time = 0f;
            teaser.SetActive(false);
            frame.gameObject.SetActive(true);
            frame.localPosition = Vector3.down * RiseDepth;
        }

        /// <summary>Kayıttan yüklerken: iskele animasyonsuz, bitmiş olarak gelir.</summary>
        public void BuildNow()
        {
            if (IsOpen) return;
            time = 0f;
            teaser.SetActive(false);
            frame.gameObject.SetActive(true);
            frame.localPosition = Vector3.zero;
            for (int i = 0; i < planks.Length; i++)
            {
                planks[i].gameObject.SetActive(true);
                planks[i].localPosition = rest[i];
                drop[i] = 0f;
            }

            laid = planks.Length;
            decorations.SetActive(true);
            IsOpen = true;
        }

        private void Update()
        {
            if (time < 0f || IsOpen) return;
            time += Time.deltaTime;

            float rise = Mathf.SmoothStep(0f, 1f, time / RiseSeconds);
            frame.localPosition = Vector3.down * (RiseDepth * (1f - rise));
            if (time < RiseSeconds && Random.value < Time.deltaTime * 16f && planks.Length > 0)
            {
                Vector3 at = rest[Random.Range(0, rest.Length)];
                at.y = 0.05f;
                effects.Splash(at, 8);
            }

            int wanted = Mathf.Min(planks.Length, Mathf.FloorToInt((time - RiseSeconds) / PlankInterval) + 1);
            while (time >= RiseSeconds && laid < wanted)
            {
                planks[laid].gameObject.SetActive(true);
                drop[laid] = 1f;
                sounds.PlayTransfer(laid);
                laid++;
            }

            bool settled = laid == planks.Length;
            for (int i = 0; i < laid; i++)
            {
                drop[i] = Mathf.MoveTowards(drop[i], 0f, Time.deltaTime * 2.8f);
                planks[i].localPosition = rest[i] + Vector3.up * (drop[i] * drop[i] * 1.6f);
                if (drop[i] > 0f) settled = false;
            }

            if (!settled) return;
            IsOpen = true;
            decorations.SetActive(true);
        }
    }
}
