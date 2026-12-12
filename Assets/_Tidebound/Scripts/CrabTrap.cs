using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Yengeç tuzağı. Oyuncu halkada durunca tuzağı suya bırakır; tuzak dolarken başka iş yapılır; dolunca yine
    /// halkada durup çekilir ve yengeçler sepete girer. Sepete sığmayan tuzakta kalır. Yardımcı da aynı tuzağı
    /// çekip yeniden bırakabilir. Nokta açıldığında (nesne etkinleştiğinde) tuzak güvertede boş durur.
    /// </summary>
    public sealed class CrabTrap : MonoBehaviour
    {
        private enum State
        {
            Empty,
            Throwing,
            Soaking,
            Ready
        }

        private const float ThrowSeconds = 0.55f;
        private const float BigScale = 1.3f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private FishStack basket;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private Transform water;
        [SerializeField] private Transform marker;
        [SerializeField, Min(0.3f)] private float radius = 1f;
        [Tooltip("Güvertede bekleyen, sonra suya atılan kafes.")]
        [SerializeField] private Transform cage;
        [Tooltip("Tuzak sudayken görünen şamandıra.")]
        [SerializeField] private Transform buoy;
        [Tooltip("Tuzak dolunca şamandıranın üstünde zıplayan yengeç.")]
        [SerializeField] private Transform readyCrab;
        [SerializeField] private GameObject handRoot;
        [SerializeField] private Image handFill;
        [SerializeField] private GameObject soakRoot;
        [SerializeField] private Image soakFill;

        private State state;
        private float progress;
        private float timer;
        private float soakTotal;
        private int left;
        private bool warnedFull;
        private Vector3 cageRest;
        private Vector3 crabRest;
        private bool ready;

        public bool IsEmpty => state == State.Empty;
        public bool IsReady => state == State.Ready;
        public bool IsSoaking => state == State.Soaking || state == State.Throwing;

        private void Awake() => Remember();

        private void OnEnable()
        {
            Remember();
            state = State.Empty;
            progress = 0f;
            cage.localPosition = cageRest;
            cage.gameObject.SetActive(true);
            buoy.gameObject.SetActive(false);
            readyCrab.gameObject.SetActive(false);
            handRoot.SetActive(false);
            soakRoot.SetActive(false);
        }

        private void Remember()
        {
            if (ready) return;
            ready = true;
            cageRest = cage.localPosition;
            crabRest = readyCrab.localPosition;
        }

        /// <summary>Güvertedeki boş tuzağı suya atar.</summary>
        public bool Drop()
        {
            if (state != State.Empty) return false;
            state = State.Throwing;
            timer = 0f;
            sounds.PlayTransfer(0);
            return true;
        }

        /// <summary>Dolu tuzaktan en çok <paramref name="room"/> yengeç alır; boşalan tuzak güverteye döner.</summary>
        public int Take(int room)
        {
            if (state != State.Ready) return 0;
            int taken = Mathf.Clamp(room, 0, left);
            if (taken == 0) return 0;

            left -= taken;
            effects.Splash(water.position, 16);
            effects.Sparkle(water.position + Vector3.up * 0.5f, 8);
            if (left > 0) return taken;

            state = State.Empty;
            buoy.gameObject.SetActive(false);
            readyCrab.gameObject.SetActive(false);
            cage.localPosition = cageRest;
            cage.gameObject.SetActive(true);
            return taken;
        }

        private void Update()
        {
            float size = harbor.Owns(UpgradeId.BiggerTraps) ? BigScale : 1f;
            cage.localScale = Vector3.one * size;
            buoy.localScale = Vector3.one * size;

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= radius * radius;
            HandWork(inside);

            switch (state)
            {
                case State.Throwing:
                    Fly();
                    break;

                case State.Soaking:
                    timer -= Time.deltaTime;
                    soakFill.fillAmount = 1f - Mathf.Clamp01(timer / soakTotal);
                    if (timer <= 0f) Fill();
                    break;

                case State.Ready:
                    float hop = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.35f;
                    readyCrab.localPosition = crabRest + Vector3.up * hop;
                    break;
            }

            soakRoot.SetActive(state == State.Soaking);
            bool waiting = !inside && (state == State.Empty || state == State.Ready);
            float pulse = waiting ? 1f + Mathf.Sin(Time.time * 4f) * 0.06f : 1f;
            marker.localScale = new Vector3(pulse, 1f, pulse);
        }

        /// <summary>Oyuncu halkada dururken bırakma veya çekme.</summary>
        private void HandWork(bool inside)
        {
            bool haul = state == State.Ready;
            bool working = inside && !player.IsMoving && (state == State.Empty || haul && !harbor.BasketFull);

            if (!harbor.BasketFull) warnedFull = false;
            else if (inside && haul && !warnedFull)
            {
                warnedFull = true;
                hud.Popup(player.transform.position + Vector3.up * 3f, "Basket full!", HarborHud.GoldColor, 1.3f);
                sounds.PlayGoal();
            }

            handRoot.SetActive(working);
            if (!working)
            {
                progress = 0f;
                return;
            }

            player.FaceToward(water.position);
            progress += Time.deltaTime / (haul ? harbor.Config.trapHaulSeconds : harbor.Config.trapDropSeconds);
            handFill.fillAmount = Mathf.Clamp01(progress);
            if (progress < 1f) return;

            progress = 0f;
            if (haul) Haul();
            else Drop();
        }

        private void Haul()
        {
            int taken = Take(harbor.Capacity - harbor.Carried);
            for (int i = 0; i < taken; i++)
            {
                if (!harbor.TryCatchFish(FishKind.Crab, water.position)) break;
                basket.Receive(FishKind.Crab, water.position + Vector3.up * 0.3f, 0.45f + i * 0.09f, 1.8f);
            }

            if (taken > 0) sounds.PlayCatch();
        }

        private void Fly()
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / ThrowSeconds);
            Vector3 end = transform.InverseTransformPoint(water.position);
            cage.localPosition = Vector3.Lerp(cageRest, end, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.3f);
            if (t < 1f) return;

            cage.gameObject.SetActive(false);
            cage.localPosition = cageRest;
            buoy.gameObject.SetActive(true);
            effects.Splash(water.position, 18);
            sounds.PlaySplash(water.position);
            soakTotal = harbor.TrapSoakSeconds;
            timer = soakTotal;
            state = State.Soaking;
        }

        private void Fill()
        {
            state = State.Ready;
            left = harbor.TrapCatch;
            readyCrab.localPosition = crabRest;
            readyCrab.gameObject.SetActive(true);
            effects.Splash(water.position, 10);
            sounds.PlayJump(water.position);
        }
    }
}
