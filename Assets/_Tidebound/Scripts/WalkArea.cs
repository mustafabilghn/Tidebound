using System;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Basit yürüme alanı: XZ düzleminde dikdörtgenlerin birleşimi, eksi yuvarlak engeller.
    /// Komşu dikdörtgenler geçiş olabilmesi için en az bir oyuncu çapı kadar üst üste binmelidir.
    /// </summary>
    public sealed class WalkArea : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public Vector2 min;
            public Vector2 max;

            public Zone(float minX, float minZ, float maxX, float maxZ)
            {
                min = new Vector2(minX, minZ);
                max = new Vector2(maxX, maxZ);
            }

            public bool Contains(Vector2 p, float radius) =>
                p.x >= min.x + radius && p.x <= max.x - radius && p.y >= min.y + radius && p.y <= max.y - radius;
        }

        [Serializable]
        public struct Blocker
        {
            public Vector2 center;
            public float radius;

            public Blocker(float x, float z, float radius)
            {
                center = new Vector2(x, z);
                this.radius = radius;
            }
        }

        [SerializeField] private Zone[] zones = new Zone[0];
        [Tooltip("Yalnızca yeni iskele açıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] expansionZones = new Zone[0];
        [Tooltip("Yalnızca Yengeç Koyu açıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] crabZones = new Zone[0];
        [Tooltip("Yalnızca Squid Dock yapıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] squidZones = new Zone[0];
        [Tooltip("Yalnızca restoran terası yapıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] restaurantZones = new Zone[0];
        [Tooltip("Yalnızca tersane yapıldıktan sonra yürünebilir.")]
        [SerializeField] private Zone[] shipyardZones = new Zone[0];
        [SerializeField] private Blocker[] blockers = new Blocker[0];

        /// <summary>Zeminin belli bir dikdörtgende yükselmesi (akvaryum tüneli): x kenarlarında yokuşla çıkılır.</summary>
        [Serializable]
        public struct RiseZone
        {
            public Vector2 min;
            public Vector2 max;
            public float rise;
            [Tooltip("x kenarlarından bu kadar içeride yükseklik tamama ulaşır; 0 ise hemen.")]
            public float ramp;
            [Tooltip("Açıksa yükseklik z yönünde, yalnız min z kenarından max z'ye doğru ramp boyunca tamama ulaşır (merdiven).")]
            public bool zRamp;

            public RiseZone(float minX, float minZ, float maxX, float maxZ, float rise, float ramp, bool zRamp = false)
            {
                min = new Vector2(minX, minZ);
                max = new Vector2(maxX, maxZ);
                this.rise = rise;
                this.ramp = ramp;
                this.zRamp = zRamp;
            }
        }

        [Header("Akvaryum")]
        [Tooltip("Girilemeyen dikdörtgenler: havuz, duvarlar, tank sırası.")]
        [SerializeField] private Zone[] blockedRects = new Zone[0];
        [SerializeField] private RiseZone[] riseZones = new RiseZone[0];
        // Havuz sonradan acilir: havuzun kendisi ve tunel yolu, havuz gelince devreye girer.
        [SerializeField] private Zone[] poolRects = new Zone[0];
        [SerializeField] private RiseZone[] poolRises = new RiseZone[0];

        // Oyun sırasında beliren engeller (sandık, kasiyer).
        private readonly System.Collections.Generic.List<Blocker> added = new System.Collections.Generic.List<Blocker>();

        [Header("Ufuk adası")]
        [Tooltip("Adanın üst yüzeyinin köşeleri. Oyuncu yalnız bu çokgenin içinde yürür; kenarlara yaklaşamaz.")]
        [SerializeField] private Vector2[] hillOutline = new Vector2[0];
        [SerializeField] private Vector2 hillCenter;
        [Tooltip("Üst yüzeyin sahil seviyesinden yüksekliği.")]
        [SerializeField] private float hillRise;
        // Oyuncu kıyıdan bu kadar içeride durur.
        private const float HillMargin = 0.2f;

        public bool ExpansionOpen { get; set; }
        public bool CrabOpen { get; set; }
        public bool SquidOpen { get; set; }
        public bool RestaurantOpen { get; set; }
        public bool ShipyardOpen { get; set; }
        private bool poolOpen;
        private bool hallOpen;
        private RiseZone[] activeRises = new RiseZone[0];

        /// <summary>Salon kurulana kadar alan bostur: duvarlar, tank sirasi ve yukselen zemin ancak salonla gelir.</summary>
        public bool HallOpen
        {
            get => hallOpen;
            set
            {
                hallOpen = value;
                RefreshRises();
            }
        }

        public bool PoolOpen
        {
            get => poolOpen;
            set
            {
                poolOpen = value;
                RefreshRises();
            }
        }

        private void RefreshRises() =>
            activeRises = !hallOpen ? new RiseZone[0] : poolOpen ? Combine(riseZones, poolRises) : riseZones;

        /// <summary>Verilen noktada zeminin ana seviyeden ne kadar yüksek olduğu (ada kıyısından tepeye doğru yükselir).</summary>
        public float Rise(Vector3 point)
        {
            if (hillOutline.Length < 3) return 0f;
            Vector2 offset = new Vector2(point.x, point.z) - hillCenter;
            float distance = offset.magnitude;
            float hill = hillRise;
            if (distance >= 0.0001f)
            {
                // Yamaç, üst yüzeyin kenarından yüzde 12 dışına kadar iner.
                float edge = distance / Mathf.Max(0.1f, EdgeDistance(offset / distance));
                hill = hillRise * Mathf.Clamp01(Mathf.InverseLerp(1.12f, 1f, edge));
            }

            return hill + ExtraRise(new Vector2(point.x, point.z));
        }

        // Akvaryum salonunun zemini ve camlı tünel yolu adanın üstünden biraz yüksektir.
        private float ExtraRise(Vector2 point)
        {
            float extra = 0f;
            foreach (RiseZone zone in activeRises)
            {
                if (point.x < zone.min.x || point.x > zone.max.x || point.y < zone.min.y || point.y > zone.max.y) continue;
                float t = zone.ramp <= 0.001f
                    ? 1f
                    : zone.zRamp
                        ? Mathf.Clamp01((point.y - zone.min.y) / zone.ramp)
                        : Mathf.Clamp01(Mathf.Min(point.x - zone.min.x, zone.max.x - point.x) / zone.ramp);
                extra = Mathf.Max(extra, zone.rise * t);
            }

            return extra;
        }

        public void ConfigureHall(Zone[] blocked, RiseZone[] rises, Zone[] pool, RiseZone[] poolRise)
        {
            blockedRects = blocked;
            riseZones = rises;
            poolRects = pool;
            poolRises = poolRise;
            RefreshRises();
        }

        private static RiseZone[] Combine(RiseZone[] a, RiseZone[] b)
        {
            var all = new RiseZone[a.Length + b.Length];
            a.CopyTo(all, 0);
            b.CopyTo(all, a.Length);
            return all;
        }

        // Merkezden verilen yönde üst yüzeyin kenarına olan uzaklık.
        private float EdgeDistance(Vector2 direction)
        {
            for (int i = 0; i < hillOutline.Length; i++)
            {
                Vector2 a = hillOutline[i] - hillCenter;
                Vector2 e = hillOutline[(i + 1) % hillOutline.Length] - hillOutline[i];
                float den = direction.x * e.y - direction.y * e.x;
                if (Mathf.Abs(den) < 0.00001f) continue;
                float t = (a.x * e.y - a.y * e.x) / den;
                float u = (a.x * direction.y - a.y * direction.x) / den;
                if (t > 0f && u >= 0f && u <= 1f) return t;
            }

            return 1000f;
        }

        private bool HillContains(Vector2 point, float radius)
        {
            int count = hillOutline.Length;
            bool inside = false;
            float nearest = float.MaxValue;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = hillOutline[i];
                Vector2 b = hillOutline[j];
                if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                Vector2 edge = b - a;
                float along = Mathf.Clamp01(Vector2.Dot(point - a, edge) / Mathf.Max(0.0001f, edge.sqrMagnitude));
                nearest = Mathf.Min(nearest, Vector2.Distance(point, a + edge * along));
            }

            return inside && nearest >= radius + HillMargin;
        }

        public void AddBlocker(Vector3 position, float radius) => added.Add(new Blocker(position.x, position.z, radius));

        public void Configure(Zone[] open, Zone[] expansion, Zone[] crab, Zone[] squid, Zone[] terrace, Zone[] shipyard,
            Blocker[] obstacles)
        {
            zones = open;
            expansionZones = expansion;
            crabZones = crab;
            squidZones = squid;
            restaurantZones = terrace;
            shipyardZones = shipyard;
            blockers = obstacles;
        }

        /// <summary>İstenen hareketi uygular; kenarlarda ve engellerde kayarak ilerler.</summary>
        public Vector3 Move(Vector3 from, Vector3 delta, float radius)
        {
            Vector2 start = new Vector2(from.x, from.z);
            Vector2 wanted = start + new Vector2(delta.x, delta.z);

            if (TryStep(wanted, radius, out Vector2 result) ||
                TryStep(new Vector2(wanted.x, start.y), radius, out result) ||
                TryStep(new Vector2(start.x, wanted.y), radius, out result))
            {
                return new Vector3(result.x, from.y, result.y);
            }

            return from;
        }

        private bool TryStep(Vector2 point, float radius, out Vector2 result)
        {
            foreach (Blocker blocker in blockers) point = PushOut(point, blocker, radius);
            foreach (Blocker blocker in added) point = PushOut(point, blocker, radius);
            if (hallOpen) foreach (Zone rect in blockedRects) point = PushOutRect(point, rect, radius);
            if (PoolOpen) foreach (Zone rect in poolRects) point = PushOutRect(point, rect, radius);

            result = point;
            return Inside(point, radius);
        }

        private static Vector2 PushOutRect(Vector2 point, Zone rect, float radius)
        {
            Vector2 low = rect.min - Vector2.one * radius;
            Vector2 high = rect.max + Vector2.one * radius;
            if (point.x <= low.x || point.x >= high.x || point.y <= low.y || point.y >= high.y) return point;

            float left = point.x - low.x;
            float right = high.x - point.x;
            float down = point.y - low.y;
            float up = high.y - point.y;
            float nearest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
            if (nearest == left) point.x = low.x;
            else if (nearest == right) point.x = high.x;
            else if (nearest == down) point.y = low.y;
            else point.y = high.y;
            return point;
        }

        private static Vector2 PushOut(Vector2 point, Blocker blocker, float radius)
        {
            Vector2 away = point - blocker.center;
            float reach = blocker.radius + radius;
            if (away.sqrMagnitude >= reach * reach) return point;
            return blocker.center + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * reach;
        }

        private bool Inside(Vector2 point, float radius)
        {
            if (hillOutline.Length >= 3 && HillContains(point, radius)) return true;
            foreach (Zone zone in zones)
                if (zone.Contains(point, radius)) return true;

            if (ExpansionOpen)
                foreach (Zone zone in expansionZones)
                    if (zone.Contains(point, radius)) return true;
            if (CrabOpen)
                foreach (Zone zone in crabZones)
                    if (zone.Contains(point, radius)) return true;
            if (SquidOpen)
                foreach (Zone zone in squidZones)
                    if (zone.Contains(point, radius)) return true;
            if (RestaurantOpen)
                foreach (Zone zone in restaurantZones)
                    if (zone.Contains(point, radius)) return true;
            if (ShipyardOpen)
                foreach (Zone zone in shipyardZones)
                    if (zone.Contains(point, radius)) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Draw(zones, Color.green);
            Draw(expansionZones, Color.yellow);
            Draw(crabZones, Color.cyan);
            Draw(squidZones, Color.magenta);
            Draw(restaurantZones, Color.white);
            Draw(shipyardZones, Color.blue);
            Gizmos.color = Color.red;
            foreach (Blocker blocker in blockers)
                Gizmos.DrawWireSphere(new Vector3(blocker.center.x, 0.6f, blocker.center.y), blocker.radius);
        }

        private static void Draw(Zone[] list, Color color)
        {
            Gizmos.color = color;
            foreach (Zone zone in list)
            {
                Vector2 center = (zone.min + zone.max) * 0.5f;
                Vector2 size = zone.max - zone.min;
                Gizmos.DrawWireCube(new Vector3(center.x, 0.62f, center.y), new Vector3(size.x, 0.02f, size.y));
            }
        }
    }
}
