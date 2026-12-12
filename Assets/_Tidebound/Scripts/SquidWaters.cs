using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Kayıkla gezilen açık su: sınırları, sürülerin yerleri, gece gelen ek sürüler ve ara sıra beliren dev kalamar.
    /// </summary>
    public sealed class SquidWaters : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Suyun XZ sınırları (en küçük köşe).")]
        [SerializeField] private Vector2 min;
        [SerializeField] private Vector2 max;
        [Tooltip("Kayığın bağlandığı yer; sürüler buraya yakın belirmez.")]
        [SerializeField] private Transform mooring;
        [SerializeField] private SquidShoal[] shoals = new SquidShoal[0];
        [Tooltip("Gündüz de duran sürü sayısı; kalanları yalnızca gece gelir.")]
        [SerializeField, Min(1)] private int daytimeShoals = 3;
        [Header("Dev kalamar")]
        [SerializeField] private Transform giant;
        [SerializeField] private Transform giantMarker;
        [Tooltip("Dev kalamar yakalanınca paraların uçtuğu yer.")]
        [SerializeField] private Transform playerPocket;

        private float giantTimer;
        private bool giantOut;
        private bool nightSeen;

        public bool IsNight => cycle.Night > 0.5f;
        public bool GiantAvailable => giantOut;
        public Vector3 GiantPosition => giant.position;
        public Transform GiantMarker => giantMarker;

        private void OnEnable()
        {
            nightSeen = false;
            giantOut = false;
            giant.gameObject.SetActive(false);
            for (int i = 0; i < shoals.Length; i++)
            {
                bool day = i < daytimeShoals;
                shoals[i].gameObject.SetActive(false);
                if (day || IsNight) shoals[i].gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            bool night = IsNight;
            if (night != nightSeen)
            {
                nightSeen = night;
                for (int i = daytimeShoals; i < shoals.Length; i++) shoals[i].gameObject.SetActive(night);
                if (night)
                {
                    giantTimer = harbor.Config.giantFirstDelay;
                    sounds.PlayGoal();
                }
                else HideGiant();
            }

            if (!night) return;
            giantTimer -= Time.deltaTime;
            if (giantOut)
            {
                float wobble = Mathf.Sin(Time.time * 1.7f);
                giant.rotation = Quaternion.Euler(0f, Time.time * 14f % 360f, wobble * 5f);
                if (giantTimer <= 0f) HideGiant();
            }
            else if (giantTimer <= 0f) ShowGiant();
        }

        private void ShowGiant()
        {
            giantOut = true;
            giantTimer = harbor.Config.giantStaySeconds;
            giant.position = FreeSpot(giant);
            giant.gameObject.SetActive(true);
            effects.Splash(giant.position + Vector3.up * 0.2f, 26);
            sounds.PlayGoal();
        }

        private void HideGiant()
        {
            if (giantOut) effects.Splash(giant.position + Vector3.up * 0.2f, 18);
            giantOut = false;
            giant.gameObject.SetActive(false);
            giantTimer = Random.Range(harbor.Config.giantMinWait,
                Mathf.Max(harbor.Config.giantMinWait, harbor.Config.giantMaxWait));
        }

        /// <summary>Oyuncu dev kalamarı yakaladı: doğrudan ek altın.</summary>
        public void CatchGiant()
        {
            if (!giantOut) return;
            int gold = harbor.Config.giantSquidGold;
            Vector3 from = giant.position + Vector3.up * 0.5f;
            harbor.AddBonus(gold);
            harbor.FoundSpecial(SpeciesId.GiantSquid, from);
            for (int i = 0; i < 8; i++) effects.FlyCoin(from, playerPocket, 0.45f + i * 0.07f, 1.4f + i % 3 * 0.5f);
            effects.Sparkle(from, 40);
            sounds.PlayCoins();
            HideGiant();
        }

        /// <summary>Verilen noktaya en yakın, <paramref name="reach"/> içindeki sürü.</summary>
        public SquidShoal Nearest(Vector3 point, float reach = float.MaxValue)
        {
            SquidShoal best = null;
            float closest = reach >= float.MaxValue ? float.MaxValue : reach * reach;
            foreach (SquidShoal shoal in shoals)
            {
                if (!shoal.Available) continue;
                Vector3 offset = shoal.transform.position - point;
                offset.y = 0f;
                if (offset.sqrMagnitude > closest) continue;
                closest = offset.sqrMagnitude;
                best = shoal;
            }

            return best;
        }

        /// <summary>Bağlama yerinden ve diğer sürülerden uzakça rastgele bir nokta.</summary>
        public Vector3 FreeSpot(Transform self)
        {
            Vector3 best = new Vector3((min.x + max.x) * 0.5f, 0f, (min.y + max.y) * 0.5f);
            float bestRoom = -1f;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                var spot = new Vector3(Random.Range(min.x + 1.4f, max.x - 1.4f), 0f, Random.Range(min.y + 1.4f, max.y - 1.4f));
                float room = Flat(spot, mooring.position) - 2f;
                foreach (SquidShoal other in shoals)
                    if (other.transform != self && other.isActiveAndEnabled)
                        room = Mathf.Min(room, Flat(spot, other.transform.position));
                if (giantOut && giant != self) room = Mathf.Min(room, Flat(spot, giant.position));
                if (room <= bestRoom) continue;
                bestRoom = room;
                best = spot;
                if (room > 5f) break;
            }

            return best;
        }

        /// <summary>Noktayı suyun içinde tutar.</summary>
        public Vector3 Clamp(Vector3 point, float inset)
        {
            point.x = Mathf.Clamp(point.x, min.x + inset, max.x - inset);
            point.z = Mathf.Clamp(point.z, min.y + inset, max.y - inset);
            return point;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
