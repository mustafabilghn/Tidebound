using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumdaki bir türün yüzüşü: tankın uzun kenarı boyunca gidip gelir, uçlarda yavaşça döner, yavaşça
    /// kabarıp alçalır. Gövdesi yüzerken kuyruk sallar gibi kıvrılır. Hızı çok düşük ya da sıfır olanlar (denizyıldızı,
    /// yengeç, deniz atı) yerinde durmaz: küçük dairelerle süzülür, salınır ve nefes alır gibi yalpalar.
    /// Yön +Z başlı modelin +X ya da -X'e bakmasıdır; yani tank salonla aynı yöne bakar.
    /// </summary>
    public sealed class AquariumFish : MonoBehaviour
    {
        private const float IdleSpeed = 0.1f;

        [Tooltip("Başlangıç yerinin çevresinde yarım genişlik: x gidiş yönü, y kabarma, z yanal salınım.")]
        [SerializeField] private Vector3 range = new Vector3(0.6f, 0.1f, 0.1f);
        [SerializeField, Min(0f)] private float speed = 0.35f;
        [Tooltip("Dönüşün süresi (sn).")]
        [SerializeField, Min(0.1f)] private float turnSeconds = 1.1f;
        [Tooltip("Kabarma hızı.")]
        [SerializeField, Min(0f)] private float bobSpeed = 1.3f;
        [Tooltip("Açıksa yerinde süzülen canlı bu yöne (yunuslama, sapma) bakar; yüzen canlı bu sapmayla başlar.")]
        [SerializeField] private bool posed;
        [SerializeField] private Vector2 pose;
        [Tooltip("Sıfır değilse canlı gidip gelmez, bu noktanın çevresinde döner (derece/saniye): çeşme havuzundakiler.")]
        [SerializeField] private float orbitSpeed;
        [SerializeField] private Vector3 orbitCentre;

        private Vector3 home;
        private float along;
        private float heading = 1f;
        private float yaw;
        private float phase;

        private void Awake()
        {
            home = transform.localPosition;
            phase = Random.value * 10f;
            // Her tür yolun farklı yerinden başlar; hepsi aynı anda aynı uçta olmasın.
            along = Mathf.Lerp(-range.x, range.x, Random.value);
            heading = Random.value < 0.5f ? 1f : -1f;
            yaw = heading * 90f;
            if (orbitSpeed != 0f)
            {
                Vector3 offset = home - orbitCentre;
                along = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                return;
            }

            if (!posed) return;
            bool swims = speed >= IdleSpeed && range.x > 0.001f;
            heading = Mathf.DeltaAngle(0f, pose.y) < 0f ? -1f : 1f;
            yaw = swims ? heading * 90f : pose.y;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (orbitSpeed != 0f)
            {
                Orbit(deltaTime);
                return;
            }

            bool swimming = speed > 0f && range.x > 0.001f;
            if (swimming)
            {
                along += heading * speed * deltaTime;
                if (Mathf.Abs(along) >= range.x)
                {
                    along = Mathf.Sign(along) * range.x;
                    heading = -heading;
                }

                // Dönüş yumuşak; ucu geçince yüz kendi yönüne çevrilir.
                yaw = Mathf.MoveTowardsAngle(yaw, heading * 90f, 180f / turnSeconds * deltaTime);
            }

            float time = Time.time * bobSpeed + phase;
            Vector3 position = home + new Vector3(along, Mathf.Sin(time) * range.y, Mathf.Sin(time * 0.37f) * range.z);
            float pitch = Mathf.Sin(time) * 3f;
            float roll = 0f;
            float sway;

            if (speed < IdleSpeed)
            {
                // Dipte duranlar: küçük bir daire çizer, salınır ve hafifçe yalpalar.
                float t = Time.time * 0.55f + phase;
                position += new Vector3(Mathf.Sin(t) * 0.1f, Mathf.Sin(t * 1.7f) * 0.03f, Mathf.Cos(t * 0.8f) * 0.07f);
                sway = Mathf.Sin(t * 1.3f) * 14f;
                roll = Mathf.Sin(t * 2.1f) * 4f;
                pitch += Mathf.Sin(t * 1.6f) * 3f;
            }
            else
            {
                // Yüzenler: kuyruk sallar gibi gövde yana kıvrılır; hızlı olan daha çabuk sallanır.
                float beat = Time.time * (4.5f + speed * 7f) + phase * 3f;
                sway = Mathf.Sin(beat) * Mathf.Lerp(5f, 9f, Mathf.Clamp01(speed));
                roll = Mathf.Sin(beat + 1.2f) * 3f;
            }

            transform.localPosition = position;
            if (posed && speed < IdleSpeed) pitch += pose.x;
            transform.localRotation = Quaternion.Euler(pitch, yaw + sway, roll);
        }

        // Havuzda tur: yol teğetine bakar, gövdesi kanat çırpar gibi iki yana yatar.
        private void Orbit(float deltaTime)
        {
            along += orbitSpeed * deltaTime;
            float angle = along * Mathf.Deg2Rad;
            float radius = new Vector2(home.x - orbitCentre.x, home.z - orbitCentre.z).magnitude
                + Mathf.Sin(Time.time * 0.6f + phase) * 0.25f;
            float beat = Time.time * 3.2f + phase;
            transform.localPosition = new Vector3(orbitCentre.x + Mathf.Sin(angle) * radius,
                home.y + Mathf.Sin(Time.time * bobSpeed + phase) * range.y, orbitCentre.z + Mathf.Cos(angle) * radius);
            transform.localRotation = Quaternion.Euler(0f, along + Mathf.Sign(orbitSpeed) * 90f + Mathf.Sin(beat) * 5f,
                Mathf.Sin(beat + 1.2f) * 6f);
        }
    }
}
