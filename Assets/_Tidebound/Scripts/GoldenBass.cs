using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Altın Levrek: sürüde ara sıra parlayan bir levrek belirir. O sırada halkada tutulan ilk balık ek altın verir;
    /// yetişilmezse kaçar ve bir süre sonra yeniden gelir. Nesne yükseltme alınana kadar kapalı durur.
    /// </summary>
    public sealed class GoldenBass : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private FishingSpot spot;
        [Tooltip("Sürüyle birlikte zıplayan altın balık.")]
        [SerializeField] private GameObject jumper;
        [SerializeField] private Transform playerPocket;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;

        private const float SparkleSeconds = 0.45f;

        private bool present;
        private float timer;
        private float sparkle;
        private int catchesBefore;

        /// <summary>Altın balık şu an sürüde mi.</summary>
        public bool Present => present && isActiveAndEnabled;

        private void OnEnable()
        {
            present = false;
            timer = harbor.Config.goldenBassFirstDelay;
            jumper.SetActive(false);
        }

        private void Update()
        {
            timer -= Time.deltaTime;

            if (!present)
            {
                if (timer <= 0f) Appear();
                return;
            }

            if (spot.Catches > catchesBefore)
            {
                Reward();
                return;
            }

            sparkle -= Time.deltaTime;
            if (sparkle <= 0f)
            {
                sparkle = SparkleSeconds;
                Vector2 at = Random.insideUnitCircle * 0.9f;
                effects.Sparkle(jumper.transform.position + new Vector3(at.x, 0.2f, at.y), 4);
            }

            if (timer <= 0f) Leave();
        }

        private void Appear()
        {
            present = true;
            timer = harbor.Config.goldenBassStaySeconds;
            sparkle = 0f;
            catchesBefore = spot.Catches;
            jumper.SetActive(true);
            effects.Sparkle(jumper.transform.position + Vector3.up * 0.6f, 30);
            sounds.PlayGoal();
        }

        private void Reward()
        {
            int gold = harbor.Config.goldenBassGold;
            Vector3 from = spot.transform.position + Vector3.up * 0.6f;
            harbor.AddBonus(gold);
            harbor.FoundSpecial(SpeciesId.GoldenBass, from);
            for (int i = 0; i < 8; i++) effects.FlyCoin(from, playerPocket, 0.45f + i * 0.07f, 1.2f + i % 3 * 0.5f);
            effects.Sparkle(from, 40);
            sounds.PlayCoins();
            Leave();
        }

        private void Leave()
        {
            present = false;
            jumper.SetActive(false);
            timer = Random.Range(harbor.Config.goldenBassMinWait,
                Mathf.Max(harbor.Config.goldenBassMinWait, harbor.Config.goldenBassMaxWait));
        }
    }
}
