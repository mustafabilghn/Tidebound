using UnityEngine;

namespace Tidebound
{
    /// <summary>Sabit açılı, izometriğe yakın kamera. Limanı çerçevede tutar, oyuncuyu hafifçe takip eder.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HarborCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 harborCenter = new Vector3(-1.1f, 0.6f, -0.5f);
        [Tooltip("0: hep liman merkezine bakar. 1: yalnızca oyuncuyu takip eder.")]
        [SerializeField, Range(0f, 1f)] private float followWeight = 0.45f;
        [Tooltip("Oyuncu limandan batıya uzaklaştıkça (bu iki x arasında) kamera onu daha çok takip eder.")]
        [SerializeField] private Vector2 farWest = new Vector2(-9f, -18f);
        [Tooltip("Aynı şey kuzey için (iki z): Kalamar Suları'nda kayık ekrandan çıkmaz.")]
        [SerializeField] private Vector2 farNorth = new Vector2(4f, 13f);
        [SerializeField, Range(0f, 1f)] private float farFollowWeight = 0.85f;
        [SerializeField, Range(20f, 80f)] private float pitch = 43f;
        [SerializeField] private float yaw = 24f;
        [SerializeField, Min(5f)] private float distance = 31f;
        [SerializeField, Min(0f)] private float smoothTime = 0.3f;
        [SerializeField, Min(0.1f)] private float referenceAspect = 16f / 9f;
        [SerializeField, Min(1f)] private float maxNarrowScale = 1.8f;

        private Camera cam;
        private Vector3 focus;
        private Vector3 focusVelocity;
        private float zoom = 1f;
        private float zoomVelocity;
        private Vector3 peekPoint;
        private float peekZoom = 1f;
        private float peekLeft;
        private float peekEase;
        // Akvaryumun içinde kamera alçalır, düz kuzeye bakar ve oyuncuyu izler: karşıdaki büyük tank görünür.
        private float hallBlend;
        private float hallVelocity;
        private bool inHall;
        private const float HallPitch = 32f;
        private const float HallZoom = 0.8f;
        private const float HallYaw = 0f;
        private const float HallFov = 48f;
        private const float HallLift = 2f;
        // İçeride sis ve görüş uzağa itilir: arka taraftaki büyük tank solmaz.
        private static readonly Vector2 HallFog = new Vector2(100f, 320f);
        private const float HallFar = 460f;
        private Vector2 openFog;
        private float openFar;
        private float baseFov;
        private bool controlled;

        /// <summary>Yürüme girdisinin dönüş açısı; salonda kamera aşağıdan bakar, o yüzden açı da yumuşakça değişir.</summary>
        public float Yaw => Mathf.LerpAngle(yaw, HallYaw, hallBlend);

        /// <summary>Oyuncu akvaryum salonundayken true: kamera yumuşakça yukarıdan bakar ve oyuncuyu izler.</summary>
        public void SetInHall(bool inside) => inHall = inside;

        /// <summary>Salon görünümünün ağırlığı (0 dışarıda, 1 salonda).</summary>
        public float HallBlend => hallBlend;

        /// <summary>Dalış gibi özel bir kamera: açık olduğu sürece kamerayı verilen konum, yön ve görüş açısı yönetir.</summary>
        public void Control(Vector3 position, Quaternion rotation, float fov)
        {
            if (cam == null) cam = GetComponent<Camera>();
            controlled = true;
            cam.fieldOfView = fov;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Özel kamerayı bırakır; kamera oyuncunun başına döner.</summary>
        public void Release()
        {
            if (!controlled) return;
            controlled = false;
            Snap();
        }

        /// <summary>Kamera başka bir yeri gösteriyor ya da başkasının elinde.</summary>
        public bool Busy => controlled || peekLeft > 0f;

        /// <summary>Bir süreliğine başka bir yeri gösterir, sonra oyuncuya döner.</summary>
        public void Peek(Vector3 point, float seconds, float zoomOut = 1f, float ease = 0.55f)
        {
            peekEase = ease;
            peekPoint = point;
            peekLeft = seconds;
            peekZoom = zoomOut;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView;
            openFar = cam.farClipPlane;
            openFog = new Vector2(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance);
        }

        private void Start()
        {
            focus = RestingFocus();
            Apply();
        }

        private void LateUpdate()
        {
            // Oyun duraklatılmışken SmoothDamp sıfır süreyle bozulur.
            if (controlled || Time.deltaTime <= 0f) return;
            bool peeking = peekLeft > 0f;
            if (peeking) peekLeft -= Time.deltaTime;

            float smoothing = peeking ? peekEase : smoothTime;
            focus = Vector3.SmoothDamp(focus, peeking ? peekPoint : RestingFocus(), ref focusVelocity, smoothing);
            zoom = Mathf.SmoothDamp(zoom, peeking ? peekZoom : 1f, ref zoomVelocity, 0.55f);
            float before = hallBlend;
            hallBlend = Mathf.SmoothDamp(hallBlend, inHall ? 1f : 0f, ref hallVelocity, 0.6f);
            Apply();
            if (before > 0.0005f || hallBlend > 0.0005f) Haze(hallBlend > 0.0005f ? hallBlend : 0f);
        }

        // Yalnız akvaryuma girip çıkarken yazılır; dalış kendi sisini kurup geri koyar.
        private void Haze(float blend)
        {
            cam.farClipPlane = Mathf.Lerp(openFar, HallFar, blend);
            RenderSettings.fogStartDistance = Mathf.Lerp(openFog.x, HallFog.x, blend);
            RenderSettings.fogEndDistance = Mathf.Lerp(openFog.y, HallFog.y, blend);
        }

        private Vector3 RestingFocus()
        {
            if (target == null) return harborCenter;
            float away = Mathf.Max(Mathf.InverseLerp(farWest.x, farWest.y, target.position.x),
                Mathf.InverseLerp(farNorth.x, farNorth.y, target.position.z));
            float weight = Mathf.Lerp(Mathf.Lerp(followWeight, farFollowWeight, away), 1f, hallBlend);
            return Vector3.Lerp(harborCenter, target.position, weight);
        }

        /// <summary>Kamerayı hemen dinlenme konumuna yerleştirir (editörde sahne kurarken de kullanılır).</summary>
        public void Snap()
        {
            focus = RestingFocus();
            zoom = 1f;
            Apply();
        }

        private void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            float narrow = Mathf.Clamp(referenceAspect / Mathf.Max(0.1f, cam.aspect), 1f, maxNarrowScale);
            Quaternion rotation = Quaternion.Euler(Mathf.Lerp(pitch, HallPitch, hallBlend), Yaw, 0f);
            float closer = Mathf.Lerp(1f, HallZoom, hallBlend);
            if (baseFov <= 0f) baseFov = cam.fieldOfView;
            cam.fieldOfView = Mathf.Lerp(baseFov, HallFov, hallBlend);
            Vector3 lifted = focus + Vector3.up * (HallLift * hallBlend);
            transform.SetPositionAndRotation(lifted - rotation * Vector3.forward * (distance * narrow * zoom * closer), rotation);
        }
    }
}
