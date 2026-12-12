using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Levrek sürüsü: birkaç balıktan sonra koydaki başka bir yere yüzer; balık halkası da onunla taşınır.
    /// </summary>
    public sealed class FishSchool : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private FishingSpot spot;
        [SerializeField] private Transform waterPoint;
        [Tooltip("Suda zıplayan balıkların toplandığı nesne.")]
        [SerializeField] private Transform school;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Halkanın güvertedeki yerleri.")]
        [SerializeField] private Vector3[] ringSpots = new Vector3[0];
        [Tooltip("Aynı sırayla sürünün sudaki yerleri.")]
        [SerializeField] private Vector3[] waterSpots = new Vector3[0];

        private int current;
        private int mark;
        private float travel = -1f;
        private float splashIn;
        private Vector3 from;

        private void Start() => Settle();

        private void Update()
        {
            if (travel < 0f)
            {
                if (spot.Catches - mark < harbor.CatchesPerSpot) return;
                Leave();
                return;
            }

            travel += Time.deltaTime / harbor.Config.schoolMoveSeconds;
            school.position = Vector3.Lerp(from, waterSpots[current], Mathf.SmoothStep(0f, 1f, travel));
            splashIn -= Time.deltaTime;
            if (splashIn <= 0f)
            {
                splashIn = 0.18f;
                effects.Splash(school.position + Vector3.up * 0.1f, 7);
            }

            if (travel < 1f) return;
            Settle();
            effects.Sparkle(ringSpots[current] + Vector3.up * 0.4f, 18);
            sounds.PlaySplash(waterSpots[current]);
        }

        private void Leave()
        {
            from = school.position;
            // Aynı yerde kalmasın: diğer noktalardan biri seçilir.
            current = (current + Random.Range(1, ringSpots.Length)) % ringSpots.Length;
            travel = 0f;
            spot.SetAvailable(false);
            sounds.PlaySplash(from);
        }

        private void Settle()
        {
            travel = -1f;
            mark = spot.Catches;
            school.position = waterSpots[current];
            spot.transform.position = ringSpots[current];
            waterPoint.position = waterSpots[current];
            spot.SetAvailable(true);
        }
    }
}
