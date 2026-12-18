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
        /// <summary>Denizaltının farı açık mı; karanlıkta saklanan balıklar buna bakar.</summary>
        public static bool Lit = true;
        // Far üstüne tutulan saklı balık bu kadar saniye donakalır, sonra kaçar: atış penceresi.
        private const float Startle = 1.6f;
        // Zıpkın yemiş balık dalıcı bu kadar yakında ya da uzakta olsun, ondan kaçar (zıpkın menzili 28 m).
        private const float HurtFlee = 26f;

        // Yüzülen havzanın yatay sınırı: dışında deniz tabanı duvar gibi yükselir, balık oraya giremez. Yarıçap 0 ise sınır yok.
        private static Vector3 basinCenter;
        private static float basinRadius;

        /// <summary>
        /// Zıpkın bir yere saplandı ya da bir balığı vurdu: yakındaki ürkek balıklar kısa süre oradan kaçar. Ne kadar yakındakilerin
        /// ürkeceği balığın kendi ürkekliğine bağlıdır (sakin türler hiç ürkmez).
        /// </summary>
        public static void Alarm(Vector3 at, DiveFish except = null)
        {
            foreach (DiveFish fish in All)
            {
                if (fish == except || fish.calm || fish.lurker || fish.fleeRadius <= 0f || fish.Hidden) continue;
                if ((fish.transform.position - at).magnitude > fish.fleeRadius * 1.8f + 3f) continue;
                fish.alarm = 2.5f;
                fish.alarmFrom = at;
            }
        }

        /// <summary>Balıkların yüzebileceği dairesel alan (dalış bölgesi açılınca verilir, kapanınca yarıçap 0).</summary>
        public static void SetBasin(Vector3 center, float radius)
        {
            basinCenter = center;
            basinRadius = radius;
        }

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
        [Tooltip("Karanlıkta yalnız feneri görünür; far açılınca gövdesi belirir (fener balığı).")]
        [SerializeField] private bool lurker;
        [Tooltip("Saklı balığın karanlıkta parlayan feneri.")]
        [SerializeField] private Transform lure;
        [Tooltip("Sakin ya da cesur tür: yakındaki bir atış ya da vuruş onu ürkütmez (manta, kaplumbağa, denizanası, aslan balığı...).")]
        [SerializeField] private bool calm;
        [Tooltip("Dipte oturan canlı: zemine yaslanır, uzun uzun durup ara sıra ağır ağır yer değiştirir.")]
        [SerializeField] private bool grounded;
        [Tooltip("Dipte oturanın gövde merkezinin zeminden yüksekliği (m).")]
        [SerializeField, Min(0f)] private float rest;

        private Vector3 target;
        private float cruise;
        private float phase;
        private float retarget;
        private bool placed;
        private float hiddenUntil;
        private float life;
        private float hurt;
        private float litFor;
        private float pause;
        private float alarm;
        private Vector3 alarmFrom;

        /// <summary>Balıkların dalıcıyı fark etme mesafesinin çarpanı ("Silent Diver"); denizaltıda 1.</summary>
        public static float Stealth = 1f;

        public int Species => species;
        public float HitRadius => hitRadius;
        /// <summary>Balığın olağan yüzme hızı (m/sn); zıpkın bunu önden hesaplar.</summary>
        public float Cruise => cruise;
        /// <summary>Vurulmuş balık bir süre ortadan kalkar; sonra denizin başka yerinde yeniden belirir.</summary>
        public bool NightOnly => nightOnly;
        public bool Lurker => lurker;
        public bool Hidden => hiddenUntil > Time.time || nightOnly && Night < 0.45f;
        /// <summary>Kalan can, 0 ile 1 arası.</summary>
        public float HealthFraction => life / health;

        /// <summary>Zıpkın değdi: can azalır ve balık bir süre çok daha ürkek kaçar. Can bitince true döner.</summary>
        public bool Damage(float amount)
        {
            life = Mathf.Max(0f, life - amount);
            hurt = 5f;
            return life <= 0.001f;
        }

        /// <summary>Zıpkın değdi: balık gizlenir ve <paramref name="seconds"/> sonra başka yerde döner.</summary>
        public void Catch(float seconds)
        {
            hiddenUntil = Time.time + seconds;
            body.gameObject.SetActive(false);
            if (lure != null) lure.gameObject.SetActive(false);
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

            if (grounded)
            {
                pause = Random.Range(2f, 8f);
                transform.position = Settle(transform.position);
            }
        }

        // Kayanın dışına çıkarır ve zemine oturtur (derin bölgede çarpıştırıcısı olan yalnız tabandır).
        private Vector3 Settle(Vector3 at)
        {
            // Kayadan itip yeniden zemine oturtmak birkaç turda yana doğru dışarı çıkarır.
            for (int i = 0; ; i++)
            {
                if (Physics.Raycast(new Vector3(at.x, areaCenter.y + 14f, at.z), Vector3.down, out RaycastHit floor, 40f, ~0, QueryTriggerInteraction.Ignore))
                    at.y = floor.point.y + rest;
                if (i == 4 || !DiveRocks.Push(ref at, hitRadius * 0.45f, out _)) return at;
            }
        }

        private void Crawl(float deltaTime)
        {
            Vector3 position = transform.position;
            Vector3 aim = Vector3.zero;
            float pace = 0f;
            float turn = turnRate;
            float distance = Diver != null ? (position - Diver.position).magnitude : float.MaxValue;
            float noise = Mathf.Clamp01((DiverSpeed - 0.8f) / 2.4f);
            alarm = Mathf.Max(0f, alarm - deltaTime);
            float scareAt = fleeRadius * Stealth * Mathf.Lerp(0.5f, 1f, noise) * (hurt > 0f ? 1.8f : 1f);
            if (hurt > 0f && fleeRadius > 0f) scareAt = Mathf.Max(scareAt, HurtFlee);
            if (alarm > 0f || distance < scareAt)
            {
                // Ürktü: dalıcıdan (ya da atışın düştüğü yerden) uzağa kaçışır.
                aim = alarm > 0f ? position - alarmFrom : position - Diver.position;
                pace = cruise * fleeBoost;
                turn *= 4f;
            }
            else
            {
                pause -= deltaTime;
                if (pause <= 0f)
                {
                    aim = target - position;
                    pace = cruise;
                    // Vardı ya da yeterince yürüdü: yine uzun uzun durur.
                    if (new Vector2(aim.x, aim.z).sqrMagnitude < 0.5f || pause < -6f)
                    {
                        pause = Random.Range(5f, 12f);
                        PickTarget();
                    }
                }
            }

            aim.y = 0f;
            if (pace > 0f && aim.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aim), turn * deltaTime);
                Vector3 moved = position + transform.forward * pace * deltaTime;
                moved.x = Mathf.Clamp(moved.x, areaCenter.x - areaHalf.x, areaCenter.x + areaHalf.x);
                moved.z = Mathf.Clamp(moved.z, areaCenter.z - areaHalf.z, areaCenter.z + areaHalf.z);
                if (basinRadius > 0f)
                {
                    Vector3 flat = new Vector3(moved.x - basinCenter.x, 0f, moved.z - basinCenter.z);
                    if (flat.magnitude > basinRadius)
                    {
                        moved.x = basinCenter.x + flat.normalized.x * basinRadius;
                        moved.z = basinCenter.z + flat.normalized.z * basinRadius;
                    }
                }

                transform.position = Settle(moved);
            }

            body.localRotation = Quaternion.Euler(0f, pace > 0f ? Mathf.Sin(Time.time * 7f + phase) * wiggle : 0f, 0f);
        }

        private Vector3 RandomPoint()
        {
            Vector3 point = Vector3.zero;
            // Havzanın dışına düşen noktalar atılır (dar bir alanda birkaç denemeden sonra son nokta alınır).
            for (int i = 0; i < 8; i++)
            {
                point = areaCenter + new Vector3(Random.Range(-areaHalf.x, areaHalf.x),
                    Random.Range(-areaHalf.y, areaHalf.y), Random.Range(-areaHalf.z, areaHalf.z));
                if (basinRadius <= 0f || new Vector2(point.x - basinCenter.x, point.z - basinCenter.z).sqrMagnitude <= basinRadius * basinRadius) break;
            }

            return point;
        }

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
                transform.position = grounded ? Settle(RandomPoint()) : RandomPoint();
                life = health;
            }

            bool show = !Hidden;
            bool seen = show && (!lurker || Lit);
            if (body.gameObject.activeSelf != seen) body.gameObject.SetActive(seen);
            if (lure != null && lure.gameObject.activeSelf != show) lure.gameObject.SetActive(show);
            hurt = Mathf.Max(0f, hurt - deltaTime);
            if (!grounded) alarm = Mathf.Max(0f, alarm - deltaTime);
            if (grounded)
            {
                Crawl(deltaTime);
                return;
            }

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
                float scare = fleeRadius * Stealth * Mathf.Lerp(0.5f, 1f, noise) * (hurt > 0f ? 1.5f : 1f);
                if (lurker)
                {
                    // Karanlıkta hiç ürkmez; far tutulunca bir an donakalır, sonra kaçar.
                    bool caught = Lit && distance < scare * 1.6f;
                    litFor = caught ? litFor + deltaTime : 0f;
                    if (caught && litFor < Startle && hurt <= 0f) pace *= 0.25f;
                    if (!caught || litFor < Startle && hurt <= 0f) scare = 0f;
                }

                // Zıpkın yemiş balık, dalıcı nerede olursa olsun (menzil içinde) hemen kaçar.
                if (hurt > 0f) scare = Mathf.Max(scare, HurtFlee);
                if (distance < scare)
                {
                    frightened = true;
                    aim = offset.normalized * 6f + aim.normalized * 2f;
                    pace *= fleeBoost * (hurt > 0f ? 1.4f : 1f);
                }
                else if (alarm > 0f)
                {
                    // Yakında bir atış düştü: oradan fırlayıp kaçar.
                    frightened = true;
                    aim = (position - alarmFrom).normalized * 6f + aim.normalized * 2f;
                    pace *= fleeBoost;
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
            Contain();

            float beat = Time.time * (3.2f + pace * 1.1f) + phase;
            body.localRotation = Quaternion.Euler(0f, Mathf.Sin(beat) * wiggle, Mathf.Sin(beat * 0.5f) * 3f);
            if (lure != null) lure.localRotation = body.localRotation;
        }

        // Havzanın kıyı duvarına ve deniz tabanının içine giremez: dışa çıkan balık içeri döner, tabana gömülen yukarı çıkar.
        private void Contain()
        {
            Vector3 at = transform.position;
            bool moved = false;
            if (basinRadius > 0f)
            {
                Vector3 flat = new Vector3(at.x - basinCenter.x, 0f, at.z - basinCenter.z);
                float distance = flat.magnitude;
                if (distance > basinRadius)
                {
                    Vector3 edge = basinCenter + flat / distance * basinRadius;
                    at.x = edge.x;
                    at.z = edge.z;
                    moved = true;
                    if (leader == null) PickTarget();
                }
            }

            if (!Hidden && Physics.Raycast(new Vector3(at.x, at.y + 30f, at.z), Vector3.down, out RaycastHit floor, 90f, ~0, QueryTriggerInteraction.Ignore))
            {
                float least = floor.point.y + Mathf.Max(0.5f, hitRadius * 0.5f);
                if (at.y < least)
                {
                    at.y = least;
                    moved = true;
                }
            }

            if (moved) transform.position = at;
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
