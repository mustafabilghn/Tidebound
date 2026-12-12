using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Dalış bölgesindeki bir balık. Kutu biçimli bir alanda rastgele noktalara yüzer; yüzerken gövdesi kuyruk sallar gibi kıvrılır.
    /// Sürü üyeleri liderlerini yerinde tutarak izler. Ürkek türler dalıcı yaklaşınca kaçar; dalıcı yavaş ve sessiz yaklaşırsa
    /// daha geç ürker. Bir türün balığıysa <see cref="Species"/> doludur ve zıpkınla vurulunca günlüğe işlenir.
    /// </summary>
    public sealed class DiveFish : MonoBehaviour
    {
        /// <summary>Sahnedeki bütün dalış balıkları (zıpkın bunların arasından hedef arar).</summary>
        public static readonly List<DiveFish> All = new List<DiveFish>();

        /// <summary>Dalıcı: ürkek balıklar buna göre kaçar. DiveZone doldurur.</summary>
        public static Transform Diver;
        /// <summary>Dalıcının anlık hızı (m/sn).</summary>
        public static float DiverSpeed;
        /// <summary>Gecelik değeri (0 gündüz, 1 gece); yalnızca geceleri görünen balıklar buna bakar. DiveZone doldurur.</summary>
        public static float Night;

        [Tooltip("SpeciesId; küçük süs balıklarında -1.")]
        [SerializeField] private int species = -1;
        [SerializeField, Min(0.1f)] private float speed = 2f;
        [Tooltip("Saniyede en çok dönüş derecesi.")]
        [SerializeField, Min(10f)] private float turnRate = 80f;
        [Tooltip("Dolaşılan kutunun merkezi ve yarı boyutu (dünya).")]
        [SerializeField] private Vector3 areaCenter;
        [SerializeField] private Vector3 areaHalf = new Vector3(30f, 5f, 30f);
        [Tooltip("Sürüyü yöneten balık; doluysa bu balık onu izler.")]
        [SerializeField] private DiveFish leader;
        [Tooltip("Liderin yerel ekseninde yeri.")]
        [SerializeField] private Vector3 follow;
        [Tooltip("Dalıcı bu kadar yaklaşırsa kaçar (yavaş yaklaşana yarısı kadar); 0 ise hiç kaçmaz.")]
        [SerializeField, Min(0f)] private float fleeRadius;
        [Tooltip("Kaçma hızı çarpanı.")]
        [SerializeField, Min(1f)] private float fleeBoost = 2.2f;
        [Tooltip("Gövdenin kuyruğa doğru kıvrılan parçası; yoksa kendisi.")]
        [SerializeField] private Transform body;
        [Tooltip("Kuyruk sallama genliği (derece).")]
        [SerializeField, Min(0f)] private float wiggle = 9f;
        [Tooltip("Kaç vuruşta düşer; açık deniz balıkları dayanıklıdır.")]
        [SerializeField, Min(1)] private int health = 3;
        [Tooltip("Yalnızca gece görünür (köpekbalığı).")]
        [SerializeField] private bool nightOnly;
        [Tooltip("Zıpkının bu balığa değdiği sayılan yarıçap (m).")]
        [SerializeField, Min(0.2f)] private float hitRadius = 1f;

        private Vector3 target;
        private float cruise;
        private float phase;
        private float retarget;
        private bool placed;
        private float hiddenUntil;
        private int life;
        private float hurt;

        public int Species => species;
        public float HitRadius => hitRadius;
        /// <summary>Balığın olağan yüzme hızı (m/sn); zıpkın bunu önden hesaplar.</summary>
        public float Cruise => cruise;
        /// <summary>Vurulmuş balık bir süre ortadan kalkar; sonra denizin başka yerinde yeniden belirir.</summary>
        public bool NightOnly => nightOnly;
        public bool Hidden => hiddenUntil > Time.time || nightOnly && Night < 0.45f;
        /// <summary>Kalan can, 0 ile 1 arası.</summary>
        public float HealthFraction => life / (float)health;

        /// <summary>Zıpkın değdi: can azalır ve balık bir süre çok daha ürkek kaçar. Can bitince true döner.</summary>
        public bool Damage(int amount)
        {
            life = Mathf.Max(0, life - amount);
            hurt = 5f;
            return life <= 0;
        }

        /// <summary>Zıpkın değdi: balık gizlenir ve <paramref name="seconds"/> sonra başka yerde döner.</summary>
        public void Catch(float seconds)
        {
            hiddenUntil = Time.time + seconds;
            body.gameObject.SetActive(false);
            life = health;
        }

        private void OnEnable()
        {
            All.Add(this);
        }

        private void OnDisable()
        {
            All.Remove(this);
        }

        private void Start()
        {
            phase = Random.value * 20f;
            life = health;
            cruise = speed * Random.Range(0.85f, 1.15f);
            if (body == null) body = transform;
            PickTarget();
            if (leader == null)
            {
                // Her balık alanın başka yerinde doğar; yön de rastgele.
                transform.position = RandomPoint();
                transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            }
        }

        private Vector3 RandomPoint() => areaCenter + new Vector3(Random.Range(-areaHalf.x, areaHalf.x),
            Random.Range(-areaHalf.y, areaHalf.y), Random.Range(-areaHalf.z, areaHalf.z));

        private void PickTarget()
        {
            target = RandomPoint();
            retarget = Random.Range(7f, 16f);
        }

        /// <summary>Sürü üyelerini alanın içine, liderin yanına koyar (sahne kurarken ve açılışta).</summary>
        public void Gather()
        {
            if (leader != null)
            {
                transform.position = leader.transform.TransformPoint(follow);
                transform.rotation = leader.transform.rotation;
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;
            if (!placed)
            {
                placed = true;
                Gather();
            }

            if (hiddenUntil > 0f && Time.time >= hiddenUntil)
            {
                hiddenUntil = 0f;
                transform.position = RandomPoint();
                life = health;
            }

            bool show = !Hidden;
            if (body.gameObject.activeSelf != show) body.gameObject.SetActive(show);
            hurt = Mathf.Max(0f, hurt - deltaTime);

            Vector3 position = transform.position;
            Vector3 aim;
            float pace = cruise;

            if (leader != null)
            {
                Vector3 slot = leader.transform.TransformPoint(follow);
                aim = slot - position + leader.transform.forward * 2f;
                // Yerinden uzaksa hızlanır, yakınsa lidere uyar.
                float away = (slot - position).magnitude;
                pace = leader.cruise * Mathf.Clamp(0.55f + away * 0.55f, 0.55f, 1.8f);
            }
            else
            {
                retarget -= deltaTime;
                aim = target - position;
                if (aim.sqrMagnitude < 9f || retarget <= 0f) PickTarget();
                aim = target - position;
            }

            bool frightened = false;
            if (fleeRadius > 0f && Diver != null)
            {
                Vector3 offset = position - Diver.position;
                float distance = offset.magnitude;
                // Sessiz ve yavaş yaklaşan balığı geç ürkütür; hızlı gelen uzaktan fark edilir.
                float noise = Mathf.Clamp01((DiverSpeed - 0.8f) / 2.4f);
                float scare = fleeRadius * Mathf.Lerp(0.5f, 1f, noise) * (hurt > 0f ? 1.5f : 1f);
                if (distance < scare)
                {
                    frightened = true;
                    aim = offset.normalized * 6f + aim.normalized * 2f;
                    pace *= fleeBoost * (hurt > 0f ? 1.4f : 1f);
                }
            }

            // Kayaya yaklaşan balık yönünü kayadan uzağa kırar (zıpkın korkusuyla kaçarken de).
            float bodyReach = hitRadius * 0.45f + 0.25f;
            Vector3 around = DiveRocks.Avoid(position, transform.forward, pace * 0.8f + bodyReach * 2f, bodyReach);
            if (around.sqrMagnitude > 0f) aim = (aim.sqrMagnitude > 0.0001f ? aim.normalized : transform.forward) + around * 2.5f;

            // Kuyruk sallayıp yüzer: hız arttıkça sallama hızlanır.
            Vector3 direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : transform.forward;
            direction.y = Mathf.Clamp(direction.y, -0.55f, 0.55f);
            direction = direction.normalized;
            float turn = turnRate * (frightened ? 2f : 1f);
            Quaternion want = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turn * deltaTime);

            Vector3 moved = position + transform.forward * pace * deltaTime;
            // Katı kaya: içine giremez, yüzeyinde kayar; sürekli takılıyorsa yeni bir yere yönelir.
            if (DiveRocks.Push(ref moved, bodyReach * 0.6f, out _) && leader == null) retarget = Mathf.Min(retarget, 0.6f);
            transform.position = moved;
            Keep();

            float beat = Time.time * (3.2f + pace * 1.1f) + phase;
            body.localRotation = Quaternion.Euler(0f, Mathf.Sin(beat) * wiggle, Mathf.Sin(beat * 0.5f) * 3f);
        }

        // Kutunun dışına çıkarsa içeri döner.
        private void Keep()
        {
            Vector3 local = transform.position - areaCenter;
            if (Mathf.Abs(local.x) > areaHalf.x * 1.15f || Mathf.Abs(local.y) > areaHalf.y * 1.2f || Mathf.Abs(local.z) > areaHalf.z * 1.15f)
            {
                Vector3 clamped = new Vector3(Mathf.Clamp(local.x, -areaHalf.x * 1.15f, areaHalf.x * 1.15f),
                    Mathf.Clamp(local.y, -areaHalf.y * 1.2f, areaHalf.y * 1.2f), Mathf.Clamp(local.z, -areaHalf.z * 1.15f, areaHalf.z * 1.15f));
                transform.position = areaCenter + clamped;
                if (leader == null) PickTarget();
            }
        }
    }
}
