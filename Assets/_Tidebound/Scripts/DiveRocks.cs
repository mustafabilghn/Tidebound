using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Su altındaki kayaların katı gövdeleri: her kaya bir elipsoit (merkez + yarıçaplar). Dalıcı, balıklar ve zıpkın
    /// bunların içinden geçemez. Fizik motoru gerekmez: yüz kadar elipsoite karşı basit hesap yeter.
    /// </summary>
    public static class DiveRocks
    {
        private static Vector3[] centers = new Vector3[0];
        private static Vector3[] radii = new Vector3[0];

        /// <summary>Kayaları (dünya konumlarıyla) yükler. Dalış bölgesi açılırken bir kez çağrılır.</summary>
        public static void Set(Vector3[] worldCenters, Vector3[] halfSizes)
        {
            centers = worldCenters ?? new Vector3[0];
            radii = halfSizes ?? new Vector3[0];
        }

        /// <summary>
        /// Noktayı bir kayanın içindeyse yüzeyine (artı <paramref name="margin"/>) iter. Kaçan yönü <paramref name="normal"/> verir.
        /// </summary>
        public static bool Push(ref Vector3 point, float margin, out Vector3 normal)
        {
            normal = Vector3.zero;
            bool moved = false;
            for (int i = 0; i < centers.Length; i++)
            {
                Vector3 r = radii[i] + Vector3.one * margin;
                Vector3 offset = point - centers[i];
                if (Mathf.Abs(offset.x) >= r.x || Mathf.Abs(offset.y) >= r.y || Mathf.Abs(offset.z) >= r.z) continue;

                Vector3 unit = new Vector3(offset.x / r.x, offset.y / r.y, offset.z / r.z);
                float length = unit.magnitude;
                if (length >= 1f) continue;
                // Tam merkezdeyse yukarı çık.
                unit = length < 0.001f ? Vector3.up : unit / length;
                point = centers[i] + new Vector3(unit.x * r.x, unit.y * r.y, unit.z * r.z);
                normal += new Vector3(unit.x / r.x, unit.y / r.y, unit.z / r.z).normalized;
                moved = true;
            }

            if (moved) normal.Normalize();
            return moved;
        }

        /// <summary>
        /// Gidilen yönün biraz ilerisi bir kayaya giriyorsa kayadan uzağa doğru bir yön verir; yoksa sıfır.
        /// Balıklar bununla kayanın çevresinden döner.
        /// </summary>
        public static Vector3 Avoid(Vector3 from, Vector3 heading, float lookAhead, float margin)
        {
            Vector3 ahead = from + heading.normalized * lookAhead;
            return Push(ref ahead, margin, out Vector3 normal) ? normal : Vector3.zero;
        }

        /// <summary>Doğru parçası bir kayaya çarpar mı; çarparsa ilk değme noktasını verir.</summary>
        public static bool Blocks(Vector3 from, Vector3 to, out Vector3 hit)
        {
            hit = to;
            float best = 2f;
            for (int i = 0; i < centers.Length; i++)
            {
                Vector3 r = radii[i];
                Vector3 a = from - centers[i];
                Vector3 b = to - centers[i];
                a = new Vector3(a.x / r.x, a.y / r.y, a.z / r.z);
                b = new Vector3(b.x / r.x, b.y / r.y, b.z / r.z);
                Vector3 d = b - a;
                float qa = d.sqrMagnitude;
                if (qa < 1e-8f) continue;
                float qb = 2f * Vector3.Dot(a, d);
                float qc = a.sqrMagnitude - 1f;
                float disc = qb * qb - 4f * qa * qc;
                if (disc < 0f) continue;
                float t = (-qb - Mathf.Sqrt(disc)) / (2f * qa);
                if (t < 0f || t > 1f || t >= best) continue;
                best = t;
            }

            if (best > 1f) return false;
            hit = Vector3.Lerp(from, to, best);
            return true;
        }
    }
}
