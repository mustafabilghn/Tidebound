using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumdaki bir canlının hareketi. Hiçbir canlı yerinde durmaz:
    /// yüzenler tanklarının içinde bir eksen boyunca gidip gelir, uçlarda dönerler (gövdeleri yüzerken kuyruk sallar gibi kıvrılır);
    /// yengeçler yan yan yürür, ıstakoz ve dip canlıları ağır ağır dolaşır; denizyıldızı yavaşça döner;
    /// denizanaları kabarıp büzülür; havuzdakiler (kaplumbağa, süs balıkları) havuzda elips çizerek tur atar, bazıları sıçrar.
    /// Eksen, canlının başının baktığı yöndür (yengeçte yan yön); eski tanklarda +X'tir.
    /// </summary>
    public sealed class AquariumFish : MonoBehaviour
    {
        private const float IdleSpeed = 0.01f;

        [Tooltip("Başlangıç yerinin çevresinde yarım genişlik: x gidiş yönü, y kabarma, z yanal salınım.")]
        [SerializeField] private Vector3 range = new Vector3(0.6f, 0.1f, 0.1f);
        [SerializeField, Min(0f)] private float speed = 0.35f;
        [Tooltip("Dönüşün süresi (sn).")]
        [SerializeField, Min(0.1f)] private float turnSeconds = 1.1f;
        [Tooltip("Kabarma hızı.")]
        [SerializeField] private float bobSpeed = 1.3f;
        [Tooltip("Açıksa yerinde süzülen canlı bu yöne (yunuslama, sapma) bakar; yüzen canlı bu sapmayla başlar.")]
        [SerializeField] private bool posed;
        [SerializeField] private Vector2 pose;
        [Tooltip("Gidiş yönünün yatay açısı (derece, +Z'den +X'e). 90: tankın uzun kenarı.")]
        [SerializeField] private float axis = 90f;
        [Tooltip("Yengeç gibi yan yürür: bakış yönü sabit kalır, yalnız yürür; yürürken durup bekler.")]
        [SerializeField] private bool scuttle;
        [Tooltip("Dipte yürüyen canlı: kuyruk sallamaz, bacakları titrer.")]
        [SerializeField] private bool crawl;
        [Tooltip("Sıfır değilse gövde bu oranda kabarıp büzülür (denizanası, ahtapot).")]
        [SerializeField, Min(0f)] private float pulse;
        [Tooltip("Yerinde duranların süzülme genliği (x, y, z); sıfırsa küçük bir varsayılan.")]
        [SerializeField] private Vector3 drift;
        [Tooltip("Yerinde duranın kendi çevresinde dönüş hızı (derece/sn): denizyıldızı.")]
        [SerializeField] private float spin;
        [Tooltip("Sıfır değilse sıçrar: sıçrama yüksekliği ve süresi.")]
        [SerializeField, Min(0f)] private float hop;
        [SerializeField, Min(1f)] private float hopSeconds = 7f;
        [Tooltip("Sıfır değilse canlı gidip gelmez, bu noktanın çevresinde döner (derece/saniye): havuzlar.")]
        [SerializeField] private float orbitSpeed;
        [SerializeField] private Vector3 orbitCentre;
        [Tooltip("Dönüşün x ve z yarıçapı (elips); sıfırsa başlangıç yerinin uzaklığı.")]
        [SerializeField] private Vector2 orbitRadii;

        private Vector3 home;
        private float along;
        private float heading = 1f;
        private float yaw;
        private float phase;
        private Transform body;
        private Vector3 bodyScale;

        private void Awake()
        {
            home = transform.localPosition;
            phase = Random.value * 10f;
            if (pulse > 0f && transform.childCount > 0)
            {
                body = transform.GetChild(0);
                bodyScale = body.localScale;
            }

            // Her canlı yolun farklı yerinden başlar; hepsi aynı anda aynı uçta olmasın.
            along = Mathf.Lerp(-range.x, range.x, Random.value);
            heading = Random.value < 0.5f ? 1f : -1f;
            yaw = axis + (heading < 0f ? 180f : 0f);
            if (orbitSpeed != 0f)
            {
                Vector3 offset = home - orbitCentre;
                Vector2 radii = OrbitRadii();
                along = Mathf.Atan2(offset.x / radii.x, offset.z / radii.y) * Mathf.Rad2Deg;
                return;
            }

            if (!posed) return;
            bool swims = speed >= IdleSpeed && range.x > 0.001f;
            heading = Mathf.Abs(Mathf.DeltaAngle(pose.y, axis)) <= 90f ? 1f : -1f;
            yaw = swims && !scuttle ? axis + (heading < 0f ? 180f : 0f) : pose.y;
        }

        private Vector2 OrbitRadii()
        {
            Vector3 offset = home - orbitCentre;
            float flat = Mathf.Max(0.05f, new Vector2(offset.x, offset.z).magnitude);
            return new Vector2(orbitRadii.x > 0.01f ? orbitRadii.x : flat, orbitRadii.y > 0.01f ? orbitRadii.y : flat);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (orbitSpeed != 0f)
            {
                Orbit(deltaTime);
                return;
            }

            bool swimming = speed >= IdleSpeed && range.x > 0.001f;
            float time = Time.time * bobSpeed + phase;
            float gait = 1f;
            if (swimming)
            {
                // Yengeç gibi yürüyenler durup kalkar.
                if (scuttle) gait = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.5f + 1.4f * Mathf.Sin(Time.time * 0.7f + phase)));
                along += heading * speed * gait * deltaTime;
                if (Mathf.Abs(along) >= range.x)
                {
                    along = Mathf.Sign(along) * range.x;
                    heading = -heading;
                }

                // Dönüş yumuşak; ucu geçince yüz kendi yönüne çevrilir. Yan yürüyenler dönmez.
                if (!scuttle) yaw = Mathf.MoveTowardsAngle(yaw, axis + (heading < 0f ? 180f : 0f), 180f / turnSeconds * deltaTime);
            }

            Vector3 direction = new Vector3(Mathf.Sin(axis * Mathf.Deg2Rad), 0f, Mathf.Cos(axis * Mathf.Deg2Rad));
            Vector3 side = new Vector3(direction.z, 0f, -direction.x);
            Vector3 position = home + direction * along + Vector3.up * (Mathf.Sin(time) * range.y) + side * (Mathf.Sin(time * 0.37f) * range.z);
            float pitch = Mathf.Sin(time) * 3f;
            float roll = 0f;
            float sway;

            if (!swimming)
            {
                // Yerinde duranlar: süzülür, kendi çevresinde döner, nefes alır gibi yalpalar.
                float t = Time.time * 0.55f + phase;
                Vector3 amount = drift == Vector3.zero ? new Vector3(0.1f, 0.03f, 0.07f) : drift;
                position += new Vector3(Mathf.Sin(t) * amount.x, Mathf.Sin(t * 1.7f) * amount.y, Mathf.Cos(t * 0.8f) * amount.z);
                if (spin != 0f) yaw += spin * deltaTime;
                sway = Mathf.Sin(t * 1.3f) * 14f;
                roll = Mathf.Sin(t * 2.1f) * 4f;
                pitch += Mathf.Sin(t * 1.6f) * 3f;
            }
            else if (crawl)
            {
                // Dipte yürüyenler: gövde kıpırdamaz, bacaklar titrer.
                float step = Time.time * 6f + phase * 2f;
                sway = Mathf.Sin(step * 0.5f) * 2.5f * gait;
                roll = Mathf.Sin(step) * 3.2f * gait;
                pitch = Mathf.Sin(step * 0.5f) * 1.4f * gait;
            }
            else
            {
                // Yüzenler: kuyruk sallar gibi gövde yana kıvrılır; hızlı olan daha çabuk sallanır.
                float beat = Time.time * (4.5f + speed * 7f) + phase * 3f;
                sway = Mathf.Sin(beat) * Mathf.Lerp(5f, 9f, Mathf.Clamp01(speed));
                roll = Mathf.Sin(beat + 1.2f) * 3f;
            }

            transform.localPosition = position;
            if (posed) pitch += pose.x;
            transform.localRotation = Quaternion.Euler(pitch, yaw + sway, roll);
            Breathe();
        }

        // Denizanası ve ahtapot: gövde kabarıp büzülür (genişlerken kısalır).
        private void Breathe()
        {
            if (body == null) return;
            float beat = Mathf.Sin(Time.time * 2.4f + phase * 2f);
            body.localScale = new Vector3(bodyScale.x * (1f + beat * pulse * 0.6f), bodyScale.y * (1f - beat * pulse), bodyScale.z * (1f + beat * pulse * 0.6f));
        }

        // Havuzda tur: yol teğetine bakar, gövdesi iki yana yatar; sıçrayanlar zaman zaman sudan çıkıp düşer.
        private void Orbit(float deltaTime)
        {
            along += orbitSpeed * deltaTime;
            float angle = along * Mathf.Deg2Rad;
            Vector2 radii = OrbitRadii() * (1f + 0.05f * Mathf.Sin(Time.time * 0.6f + phase));
            float beat = Time.time * 3.2f + phase;
            float lift = Mathf.Sin(Time.time * bobSpeed + phase) * range.y;
            float tilt = 0f;
            if (hop > 0f)
            {
                float cycle = Mathf.Repeat(Time.time / hopSeconds + phase * 0.13f, 1f);
                if (cycle < 0.12f)
                {
                    float u = cycle / 0.12f;
                    lift += hop * 4f * u * (1f - u);
                    tilt = Mathf.Cos(u * Mathf.PI) * -38f;
                }
            }

            transform.localPosition = new Vector3(orbitCentre.x + Mathf.Sin(angle) * radii.x, home.y + lift, orbitCentre.z + Mathf.Cos(angle) * radii.y);
            float sign = Mathf.Sign(orbitSpeed);
            float heading = Mathf.Atan2(Mathf.Cos(angle) * radii.x * sign, -Mathf.Sin(angle) * radii.y * sign) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler(tilt, heading + Mathf.Sin(beat) * 5f, Mathf.Sin(beat + 1.2f) * 6f);
        }
    }
}
