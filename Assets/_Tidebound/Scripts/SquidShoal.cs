using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Açık sudaki kalamar sürüsü. Gündüz koyu bir gölge, gece parlar ve kalabalıklaşır. Bitince dalar ve bir süre
    /// sonra başka yerde belirir.
    /// </summary>
    public sealed class SquidShoal : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private SquidWaters waters;
        [SerializeField] private HarborEffects effects;
        [Tooltip("Daire çizerek yüzen kalamarların kökü.")]
        [SerializeField] private Transform swimmers;
        [SerializeField] private Renderer[] bodies = new Renderer[0];
        [SerializeField] private Material[] dayLook = new Material[0];
        [SerializeField] private Material[] nightLook = new Material[0];
        [Tooltip("Gece ışığı; gündüz görünmeyen toplamalı gölgelendiriciyle çizilir.")]
        [SerializeField] private GameObject glow;
        [Tooltip("Okun işaret ettiği nokta.")]
        [SerializeField] private Transform marker;

        private int left;
        private float hidden;
        private bool night;
        private float spin;

        public bool Available => isActiveAndEnabled && hidden <= 0f && left > 0;
        public Transform Marker => marker;

        private int Size => night ? harbor.Config.nightShoalSize : harbor.Config.shoalSize;

        private void OnEnable()
        {
            night = waters.IsNight;
            spin = Random.Range(18f, 34f) * (Random.value < 0.5f ? -1f : 1f);
            Surface();
        }

        /// <summary>Sürüden bir kalamar alır; sürü boşsa false.</summary>
        public bool Take()
        {
            if (!Available) return false;
            left--;
            if (left <= 0)
            {
                hidden = harbor.Config.shoalReturnSeconds;
                effects.Splash(transform.position + Vector3.up * 0.1f, 14);
            }

            Show();
            return true;
        }

        private void Surface()
        {
            hidden = 0f;
            left = Size;
            Paint();
            Show();
        }

        private void Update()
        {
            if (waters.IsNight != night)
            {
                night = waters.IsNight;
                // Gece sürü kalabalıklaşır, sabah seyrelir.
                if (hidden <= 0f) left = night ? Size : Mathf.Min(left, Size);
                Paint();
                Show();
            }

            if (hidden > 0f)
            {
                hidden -= Time.deltaTime;
                if (hidden > 0f) return;
                transform.position = waters.FreeSpot(transform);
                Surface();
                effects.Splash(transform.position + Vector3.up * 0.1f, 10);
                return;
            }

            swimmers.Rotate(0f, spin * Time.deltaTime, 0f, Space.World);
        }

        private void Paint()
        {
            foreach (Renderer body in bodies) body.sharedMaterials = night ? nightLook : dayLook;
        }

        private void Show()
        {
            bool visible = hidden <= 0f;
            for (int i = 0; i < bodies.Length; i++) bodies[i].gameObject.SetActive(visible && i < left);
            glow.SetActive(visible);
        }
    }
}
