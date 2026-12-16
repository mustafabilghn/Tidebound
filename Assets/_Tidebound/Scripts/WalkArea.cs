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
            /// <summary>Akvaryum engelleri için: hangi bölümle gelir.</summary>
            public int room;

            public Blocker(float x, float z, float radius, int room = 0)
            {
                this.room = room;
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
        [Tooltip("Yalnızca denizaltı iskelesi kurulduktan sonra yürünebilir.")]
        [SerializeField] private Zone[] subZones = new Zone[0];
        [SerializeField] private Blocker[] blockers = new Blocker[0];

        /// <summary>İnce duvar parçası (korkuluk, tank camı): a-b doğrusu ve yarım kalınlık.</summary>
        [Serializable]
        public struct Wall
        {
            public Vector2 a;
            public Vector2 b;
            public float half;
            public int room;

            public Wall(Vector2 a, Vector2 b, float half, int room = 0)
            {
                this.room = room;
                this.a = a;
                this.b = b;
                this.half = half;
            }
        }

        /// <summary>
        /// Yüksek döşeme, merdiven ya da köprü: from-to ekseni boyunca yarım genişliği half olan şerit. Yükseklik
        /// (ada zemininin üstünde) low'dan high'a gider; hump ortada kambur yapar.
        /// </summary>
        [Serializable]
        public struct Slope
        {
            public Vector2 from;
            public Vector2 to;
            public float half;
            public float low;
            public float high;
            public float hump;
            public int room;

            public Slope(Vector2 from, Vector2 to, float half, float low, float high, float hump, int room = 0)
            {
                this.room = room;
                this.from = from;
                this.to = to;
                this.half = half;
                this.low = low;
                this.high = high;
                this.hump = hump;
            }
        }

        [Header("Akvaryum (salon kurulunca devreye girer)")]
        [SerializeField] private Wall[] hallWalls = new Wall[0];
        [SerializeField] private Blocker[] hallCircles = new Blocker[0];
        [SerializeField] private Slope[] hallSlopes = new Slope[0];
        [Tooltip("İnşaat ipleri: akvaryum açıkken, bölümü henüz kurulmamış olanlar kapalıdır.")]
        [SerializeField] private Wall[] hallClosed = new Wall[0];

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

        // Üst yüzeyin kenarından bu kadar dışarıda yamaç deniz seviyesine iner.
        private const float HillSkirt = 1.6f;

        public bool ExpansionOpen { get; set; }
        public bool CrabOpen { get; set; }
        public bool SquidOpen { get; set; }
        public bool RestaurantOpen { get; set; }
        public bool ShipyardOpen { get; set; }
        public bool SubOpen { get; set; }

        /// <summary>
        /// Akvaryumun kurulmuş bölüm sayısı (0: salon yok). Duvarlar, tanklar ve yükselen zemin yalnız kurulan bölümlerle
        /// gelir; kurulmamış bölümler inşaat ipiyle kapalıdır.
        /// </summary>
        public int HallRooms { get; set; }
        public bool HallOpen => HallRooms > 0;

        /// <summary>Verilen noktada zeminin ana seviyeden ne kadar yüksek olduğu (ada kıyısı ve akvaryumun döşemeleri).</summary>
        public float Rise(Vector3 point)
        {
            if (hillOutline.Length < 3) return 0f;
            var at = new Vector2(point.x, point.z);
            Vector2 offset = at - hillCenter;
            float distance = offset.magnitude;
            float hill = hillRise;
            if (distance >= 0.0001f)
                hill = hillRise * Mathf.Clamp01((EdgeDistance(offset / distance) + HillSkirt - distance) / HillSkirt);

            return hill + ExtraRise(at);
        }

        // Akvaryumun zemini, kanatları, merdivenleri ve köprüleri adanın üstünden yüksektir.
        private float ExtraRise(Vector2 point)
        {
            float extra = 0f;
            if (!HallOpen) return extra;
            foreach (Slope slope in hallSlopes)
            {
                if (slope.room >= HallRooms) continue;
                Vector2 along = slope.to - slope.from;
                float length = along.magnitude;
                if (length < 0.001f) continue;
                along /= length;
                Vector2 offset = point - slope.from;
                float t = Vector2.Dot(offset, along) / length;
                if (t < 0f || t > 1f || Mathf.Abs(offset.y * along.x - offset.x * along.y) > slope.half) continue;
                extra = Mathf.Max(extra, Mathf.Lerp(slope.low, slope.high, t) + Mathf.Sin(t * Mathf.PI) * slope.hump);
            }

            return extra;
        }

        public void ConfigureHall(Wall[] walls, Blocker[] circles, Slope[] slopes, Wall[] closed)
        {
            hallClosed = closed;
            hallWalls = walls;
            hallCircles = circles;
            hallSlopes = slopes;
        }

        /// <summary>Oyuncu bu noktada itilmeden durabilir mi (sahne kurulurken yollar ve noktalar bununla denetlenir).</summary>
        public bool Clear(Vector2 point, float radius) => TryStep(point, radius, out Vector2 result) && (result - point).sqrMagnitude < 0.00001f;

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

        public void ConfigureSub(Zone[] dock) => subZones = dock;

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
            if (HallOpen)
            {
                foreach (Blocker blocker in hallCircles)
                    if (blocker.room < HallRooms) point = PushOut(point, blocker, radius);
                foreach (Wall wall in hallWalls)
                    if (wall.room < HallRooms) point = PushOutWall(point, wall, radius);
                foreach (Wall wall in hallClosed)
                    if (wall.room >= HallRooms) point = PushOutWall(point, wall, radius);
            }

            result = point;
            return Inside(point, radius);
        }

        private static Vector2 PushOutWall(Vector2 point, Wall wall, float radius)
        {
            Vector2 edge = wall.b - wall.a;
            float t = Mathf.Clamp01(Vector2.Dot(point - wall.a, edge) / Mathf.Max(0.0001f, edge.sqrMagnitude));
            Vector2 near = wall.a + edge * t;
            Vector2 away = point - near;
            float reach = wall.half + radius;
            if (away.sqrMagnitude >= reach * reach) return point;
            Vector2 normal = away.sqrMagnitude > 0.000001f ? away.normalized : new Vector2(-edge.y, edge.x).normalized;
            return near + normal * reach;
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
            if (SubOpen)
                foreach (Zone zone in subZones)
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
