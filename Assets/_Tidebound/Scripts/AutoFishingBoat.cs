using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Otomatik balıkçı teknesi: limana gelir, av alanına gider, ağ atar, döner, balığı doğrudan satış tezgâhına
    /// boşaltır; tekrarlar.
    /// </summary>
    public sealed class AutoFishingBoat : MonoBehaviour
    {
        private enum State
        {
            Locked,
            Delivering,
            Docked,
            GoingOut,
            Fishing,
            Returning,
            Unloading
        }

        private const float DeliverySeconds = 6f;

        [SerializeField] private Harbor harbor;
        [Tooltip("Hangi tezgâha balık getirir: sardalya teknesi veya Levrek Teknesi.")]
        [SerializeField] private FishKind kind;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private FishStack counter;
        [SerializeField] private BoatMotion boat;
        [SerializeField] private Transform boom;
        [SerializeField] private Transform net;
        [SerializeField] private Transform netSplashPoint;
        [SerializeField] private Transform cargo;
        [SerializeField] private GameObject[] deckFish = new GameObject[0];
        [SerializeField] private Vector3[] deliveryPath = new Vector3[0];
        [SerializeField] private Vector3[] outPath = new Vector3[0];
        [SerializeField] private Vector3[] returnPath = new Vector3[0];
        [SerializeField] private Vector3 dockHeading = Vector3.right;

        private State state = State.Locked;
        private float timer;
        private float splashTimer;
        private float deploy;
        private int unloaded;
        // Seferin başında belirlenir; yoldayken alınan yükseltme sonraki aşamada işler.
        private float fishSeconds;
        private int haul;

        private bool Bass => kind == FishKind.Bass;
        private float SailSeconds => Bass ? harbor.BassBoatSailSeconds : harbor.BoatSailSeconds;

        public Vector3 DockPosition => returnPath[returnPath.Length - 1];
        public Vector3 Position => boat.transform.position;

        /// <summary>Satın alındığında çağrılır: tekne uzaktan limana gelir.</summary>
        public void Activate()
        {
            if (state != State.Locked) return;
            boat.gameObject.SetActive(true);
            boat.Sail(deliveryPath, DeliverySeconds, SailEase.Arrive, dockHeading, appear: true);
            SetDeckFish(0);
            state = State.Delivering;
        }

        /// <summary>Kayıttan yüklerken: tekne limanda bağlı başlar.</summary>
        public void ActivateDocked()
        {
            if (state != State.Locked) return;
            boat.gameObject.SetActive(true);
            boat.Place(DockPosition, dockHeading);
            SetDeckFish(0);
            timer = 1.5f;
            state = State.Docked;
        }

        private void Start()
        {
            if (state != State.Locked) return;
            boat.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (state == State.Locked) return;

            HarborConfig config = harbor.Config;
            timer -= Time.deltaTime;
            AnimateNet();

            switch (state)
            {
                case State.Delivering:
                    if (boat.Sailing) break;
                    sounds.PlayHorn();
                    timer = 1.5f;
                    state = State.Docked;
                    break;

                case State.Docked:
                    if (timer > 0f) break;
                    boat.Sail(outPath, SailSeconds, SailEase.Both, Vector3.zero);
                    sounds.PlayToot(boat.transform.position);
                    state = State.GoingOut;
                    break;

                case State.GoingOut:
                    if (boat.Sailing) break;
                    fishSeconds = Bass ? harbor.BassBoatFishSeconds : harbor.BoatFishSeconds;
                    haul = Bass ? harbor.BassBoatCatch : harbor.BoatCatch;
                    timer = fishSeconds;
                    splashTimer = 0.6f;
                    state = State.Fishing;
                    break;

                case State.Fishing:
                    Fish();
                    break;

                case State.Returning:
                    if (boat.Sailing) break;
                    unloaded = 0;
                    timer = 0.3f;
                    state = State.Unloading;
                    break;

                case State.Unloading:
                    Unload(config);
                    break;
            }
        }

        private void Fish()
        {
            splashTimer -= Time.deltaTime;
            if (splashTimer <= 0f && deploy > 0.8f)
            {
                splashTimer = 0.55f;
                Vector2 jitter = Random.insideUnitCircle * 0.7f;
                Vector3 at = netSplashPoint.position + new Vector3(jitter.x, 0f, jitter.y);
                at.y = 0.05f;
                effects.Splash(at, 12);
            }

            float done = 1f - Mathf.Clamp01(timer / fishSeconds);
            SetDeckFish(Mathf.FloorToInt(Mathf.InverseLerp(0.35f, 0.95f, done) * haul));

            if (timer > 0f) return;
            SetDeckFish(haul);
            boat.Sail(returnPath, SailSeconds, SailEase.Arrive, dockHeading);
            state = State.Returning;
        }

        private void Unload(HarborConfig config)
        {
            if (timer > 0f) return;

            if (unloaded < haul)
            {
                unloaded++;
                harbor.AddToCounter(kind, 1, cargo.position);
                counter.Receive(kind, cargo.position + Vector3.up * 0.3f, 0.65f, 2.2f);
                sounds.PlayTransfer(unloaded);
                SetDeckFish(haul - unloaded);
                timer = config.boatUnloadSeconds / haul;
                return;
            }

            timer = 0.6f;
            state = State.Docked;
        }

        private void AnimateNet()
        {
            deploy = Mathf.MoveTowards(deploy, state == State.Fishing ? 1f : 0f, Time.deltaTime * 1.4f);
            float swing = Mathf.SmoothStep(0f, 1f, deploy);
            float sway = state == State.Fishing ? Mathf.Sin(Time.time * 2.4f) * 5f : 0f;
            boom.localRotation = Quaternion.Euler(0f, swing * 95f + sway, 0f);
            // Ağ, bom dışarı döndükçe suya iner.
            float width = harbor.Owns(Bass ? UpgradeId.BassBoatNet : UpgradeId.BoatNet) ? 1.5f : 1f;
            net.localScale = new Vector3(width, Mathf.Lerp(0.35f, 1f, swing), width);
        }

        private void SetDeckFish(int count)
        {
            for (int i = 0; i < deckFish.Length; i++)
                if (deckFish[i].activeSelf != i < count) deckFish[i].SetActive(i < count);
        }
    }
}
