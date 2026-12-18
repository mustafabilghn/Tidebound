using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>
    /// Dalıcının zıpkını. Nişan neresiyse (kamera fareyle dönerken ekranın ortası) zıpkın oraya fırlar: nişan bir balığın yakınındaysa zıpkın o balığın
    /// gidiş yönünü biraz önceden hesaplayıp ona doğru uçar (hafif nişan yardımı), ama balıklar ürkek ve hızlıdır; yakından
    /// ya da dikkatsizce ateş edilirse kaçarlar. Zıpkın vuruş, kaçırış ve dolum olaylarını yukarıdakine bildirir.
    /// </summary>
    public sealed class Harpoon : MonoBehaviour
    {
        private const float Speed = 34f;
        private const float Range = 28f;
        /// <summary>Yükseltmesiz dolum süresi (sn).</summary>
        public const float BaseReload = 1.4f;
        // İmleç bir balığa bu kadar (metre) yakınsa zıpkın ona yönelir.
        private const float Assist = 2.2f;
        // Nişan yardımı balığın gidişini bu oranda önceden hesaplar; gerisi oyuncunun işi.
        private const float Lead = 0.7f;

        [SerializeField] private Camera view;
        [Tooltip("Zıpkının görseli; atılınca uçar, değince ya da menzil bitince kaybolur.")]
        [SerializeField] private Transform spear;

        private Vector3 position;
        private Vector3 direction;
        private float travelled;
        private float cooldown;
        private bool flying;
        private System.Predicate<DiveFish> wanted;

        /// <summary>Zıpkın bir balığa değdi.</summary>
        public event System.Action<DiveFish> Hit;
        /// <summary>Zıpkın atıldı (ses ve baloncuk için).</summary>
        public event System.Action<Vector3> Fired;
        /// <summary>Zıpkın bir şeye saplanıp ya da menzil bitince durdu (kaçırma).</summary>
        public event System.Action<Vector3> Missed;

        /// <summary>0 dolmakta, 1 hazır.</summary>
        public float Ready => Mathf.Clamp01(1f - cooldown / Reload);
        /// <summary>Atıştan sonraki dolum süresi (sn); dalış bölgesi yükseltmeye göre verir.</summary>
        public float Reload { get; set; } = BaseReload;
        public bool Flying => flying;
        /// <summary>Şu an nişan alınan nokta (dünya); tabanca buna doğru çevrilir.</summary>
        public Vector3 AimPoint { get; private set; }
        /// <summary>İmleç bir balığın üzerinde mi (nişan yardımı devrede).</summary>
        public bool Locked { get; private set; }

        private void Awake() => spear.gameObject.SetActive(false);

        /// <summary>Dalış bitince havadaki zıpkını ve dolumu sıfırlar.</summary>
        public void Clear()
        {
            flying = false;
            cooldown = 0f;
            spear.gameObject.SetActive(false);
        }

        /// <param name="from">Dalıcının yeri; menzil buna göre hesaplanır.</param>
        /// <param name="muzzle">Tabancanın ucu: zıpkın buradan çıkar.</param>
        /// <param name="canFire">Tuş girdisi şu an geçerli mi.</param>
        /// <param name="isWanted">Vurulunca günlüğe işlenecek balık mı.</param>
        public void Tick(float deltaTime, Vector3 from, Transform muzzle, bool canFire, System.Predicate<DiveFish> isWanted)
        {
            wanted = isWanted;
            cooldown = Mathf.Max(0f, cooldown - deltaTime);

            if (flying) Fly(deltaTime);

            Mouse mouse = Mouse.current;
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (Cursor.lockState == CursorLockMode.Locked) pointer = view.pixelRect.center;
            Locate(from, pointer);
            if (!canFire || flying || cooldown > 0f || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Fire(muzzle.position);
        }

        // İmlecin gösterdiği yeri bulur: yakındaki vurulabilir bir balık varsa ona (gidiş yönü hesaba katılarak), yoksa uzağa.
        private void Locate(Vector3 from, Vector2 pointer)
        {
            Ray ray = view.ScreenPointToRay(pointer);

            // İmlece en yakın, menzildeki, vurulabilir balık.
            DiveFish pick = null;
            float best = Assist;
            foreach (DiveFish fish in DiveFish.All)
            {
                if (fish.Hidden || fish.Species < 0 || !wanted(fish)) continue;
                Vector3 at = fish.transform.position;
                if ((at - from).sqrMagnitude > Range * Range) continue;
                float along = Vector3.Dot(at - ray.origin, ray.direction);
                // Kamerayla dalıcının arasında ya da arkada kalan balığa nişan alınmaz.
                if (along <= 0f || Vector3.Dot(at - from, ray.direction) <= 0f) continue;
                float off = Vector3.Distance(at, ray.origin + ray.direction * along) - fish.HitRadius * 0.5f;
                if (off >= best) continue;
                best = off;
                pick = fish;
            }

            Locked = pick != null;
            if (pick != null)
            {
                float time = Vector3.Distance(pick.transform.position, from) / Speed;
                AimPoint = pick.transform.position + pick.transform.forward * (pick.Cruise * time * Lead);
            }
            else
            {
                // Hedef yoksa imlecin gösterdiği doğrultuda, dalıcının biraz ötesindeki nokta.
                float along = Mathf.Max(10f, Vector3.Dot(from - ray.origin, ray.direction) + 14f);
                AimPoint = ray.origin + ray.direction * along;
            }
        }

        private void Fire(Vector3 from)
        {
            direction = (AimPoint - from).normalized;
            if (direction.sqrMagnitude < 0.5f) return;
            position = from;
            travelled = 0f;
            flying = true;
            cooldown = Reload;
            spear.gameObject.SetActive(true);
            Place();
            Fired?.Invoke(from);
        }

        private void Fly(float deltaTime)
        {
            float step = Speed * Mathf.Min(deltaTime, 0.05f);
            Vector3 next = position + direction * step;

            // Kayaya saplanır (balık kayanın arkasındaysa ona değmez).
            if (DiveRocks.Blocks(position, next, out Vector3 rockHit))
            {
                Stop(rockHit);
                Missed?.Invoke(rockHit);
                return;
            }

            foreach (DiveFish fish in DiveFish.All)
            {
                if (fish.Hidden || fish.Species < 0 || !wanted(fish)) continue;
                if (DistanceToSegment(fish.transform.position, position, next) > fish.HitRadius) continue;
                Stop(fish.transform.position);
                Hit?.Invoke(fish);
                return;
            }

            // Zemine ya da kayaya saplanır.
            if (Physics.Raycast(position, direction, out RaycastHit wall, step, ~0, QueryTriggerInteraction.Ignore))
            {
                Stop(wall.point);
                Missed?.Invoke(wall.point);
                return;
            }

            position = next;
            travelled += step;
            Place();
            if (travelled < Range) return;
            Stop(position);
            Missed?.Invoke(position);
        }

        private void Stop(Vector3 at)
        {
            flying = false;
            spear.gameObject.SetActive(false);
        }

        private void Place()
        {
            spear.position = position;
            spear.rotation = Quaternion.LookRotation(direction);
        }

        private static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 line = b - a;
            float length = line.sqrMagnitude;
            float t = length < 0.0001f ? 0f : Mathf.Clamp01(Vector3.Dot(point - a, line) / length);
            return Vector3.Distance(point, a + line * t);
        }
    }
}
