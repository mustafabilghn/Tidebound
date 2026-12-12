using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Akvaryum salonundayken gece ufukta görünen gök, yıldızlar, ay ve yakamoz. Salon kamerası aşağı baktığı için gerçek
    /// ufuk görünmez; gök perdesi ekranın üst şeridine denk gelecek uzaklığa konur ve ay kamerayla birlikte gider.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class NightSky : MonoBehaviour
    {
        private static readonly int FadeId = Shader.PropertyToID("_SkyFade");

        [SerializeField] private HarborCamera rig;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private Transform sky;
        [SerializeField] private Transform stars;
        [SerializeField] private Transform moon;
        [SerializeField] private Transform halo;
        [SerializeField] private Transform glade;
        [Tooltip("Gök perdesinin gelebileceği en güneydeki yer (adanın arkasında kalmalı).")]
        [SerializeField] private float nearestZ = 75f;
        [Tooltip("Ekranın üstünde göğün kapladığı açı (derece).")]
        [SerializeField] private float band = 9f;

        private Camera view;
        private MaterialPropertyBlock block;

        private void LateUpdate()
        {
            if (view == null) view = rig.GetComponent<Camera>();
            Arrange(view, rig.HallBlend, cycle.Night);
        }

        /// <summary>Parçaları verilen kameraya göre yerleştirir. hall: salon görünümünün, night: gecenin ağırlığı (0..1).</summary>
        public void Arrange(Camera cam, float hall, float night)
        {
            Vector3 eye = cam.transform.position;
            float pitch = Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x);
            float top = (pitch - cam.fieldOfView * 0.5f) * Mathf.Deg2Rad;
            float horizon = top + band * Mathf.Deg2Rad;
            Vector3 forward = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f) * Vector3.forward;

            float distance = 0f, height = 0f;
            bool show = hall > 0.02f && night > 0.02f && eye.y > 2f && horizon > 0.05f && forward.z > 0.5f;
            if (show)
            {
                distance = Mathf.Max(eye.y / Mathf.Tan(horizon), (nearestZ - eye.z) / forward.z);
                height = eye.y - distance * Mathf.Tan(top);
                show = height > 0.6f;
            }

            bool lit = show && hall > 0.6f && night > 0.5f;
            Toggle(sky, show);
            Toggle(glade, show);
            Toggle(stars, lit);
            Toggle(moon, lit);
            Toggle(halo, lit);
            if (!show) return;

            Vector3 foot = new Vector3(eye.x, 0f, eye.z) + forward * distance;
            Quaternion turn = Quaternion.LookRotation(forward);
            float halfWidth = distance / Mathf.Cos(horizon) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            transform.SetPositionAndRotation(foot, turn);

            sky.SetPositionAndRotation(foot, turn);
            sky.localScale = new Vector3(halfWidth * 1.6f, height * 1.25f + 0.5f, 1f);
            stars.SetPositionAndRotation(foot, turn);
            stars.localScale = new Vector3(halfWidth * 1.4f, height * 1.05f, 1f);

            // Ay sağ üstte: göğün ortasında, ekranın sağ kenarına yakın.
            Vector3 right = turn * Vector3.right;
            float radius = distance * 0.028f;
            Vector3 moonFoot = foot + right * (halfWidth * 0.66f);
            Vector3 moonAt = moonFoot - forward * 0.8f + Vector3.up * (height * 0.56f);
            moon.SetPositionAndRotation(moonAt, turn);
            moon.localScale = Vector3.one * (radius * 2f);
            halo.position = moonAt;

            Vector3 toward = moonFoot - new Vector3(eye.x, 0f, eye.z);
            glade.SetPositionAndRotation(moonFoot + Vector3.up * 0.14f - forward * 0.3f, Quaternion.LookRotation(toward.normalized));
            glade.localScale = new Vector3(radius * 10f, 1f, 30f);

            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat(FadeId, Mathf.Clamp01(hall));
            sky.GetComponent<Renderer>().SetPropertyBlock(block);
            glade.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        private static void Toggle(Transform part, bool on)
        {
            if (part.gameObject.activeSelf != on) part.gameObject.SetActive(on);
        }
    }
}
