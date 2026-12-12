using UnityEngine;

namespace Tidebound
{
    /// <summary>Müşteri teknesi döngüsü: gel, yanaş, tezgâhtan balık al, parasını bırak, ayrıl.</summary>
    public sealed class CustomerBoatDirector : MonoBehaviour
    {
        private enum State
        {
            Away,
            Arriving,
            Settling,
            Buying,
            Paying,
            Waiting,
            Goodbye,
            Leaving
        }

        private const float FishInterval = 0.08f;
        private const float FishFlight = 0.35f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private FishKind kind;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private FishStack counter;
        [SerializeField] private MoneyPile money;
        [SerializeField] private BoatMotion boat;
        [SerializeField] private Transform cargo;
        [SerializeField] private Renderer hullRenderer;
        [SerializeField] private Material[] hullColors = new Material[0];
        [Tooltip("Uzaktan iskeleye; son nokta yanaşma yeri.")]
        [SerializeField] private Vector3[] arrivalPath = new Vector3[0];
        [Tooltip("İskeleden uzağa; ilk nokta yanaşma yeri.")]
        [SerializeField] private Vector3[] departurePath = new Vector3[0];
        [SerializeField] private Vector3 dockHeading = Vector3.forward;

        private State state = State.Away;
        private bool paused;
        private float elapsed;
        private float nextArrival;
        private float timer;
        private int bought;
        private int order;
        private int owed;
        private int visits;

        /// <summary>
        /// Vapur yolculuğa çıkarken true: tekne olduğu yerde saklanır, süre ve alış veriş donar; yolculuk bitince kaldığı yerden sürer.
        /// </summary>
        public bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                if (state != State.Away) boat.gameObject.SetActive(!value);
            }
        }

        private void Start()
        {
            nextArrival = harbor.FirstCustomer(kind);
            boat.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (paused) return;
            elapsed += Time.deltaTime;
            timer -= Time.deltaTime;
            HarborConfig config = harbor.Config;

            switch (state)
            {
                case State.Away:
                    if (elapsed >= nextArrival - config.customerArriveSeconds) Arrive();
                    break;

                case State.Arriving:
                    if (boat.Sailing) break;
                    nextArrival = elapsed + harbor.NextCustomerInterval(kind);
                    bought = 0;
                    owed = 0;
                    timer = config.customerSettleSeconds;
                    sounds.PlayVoice(boat.transform.position);
                    state = State.Settling;
                    break;

                case State.Settling:
                    if (timer <= 0f) state = State.Buying;
                    break;

                case State.Buying:
                    if (timer > 0f) break;
                    Buy();
                    break;

                case State.Paying:
                    if (timer <= 0f) Pay();
                    break;

                case State.Waiting:
                    if (harbor.CounterOf(kind) > 0)
                    {
                        timer = 0.5f; // Birkaç balık daha gelsin.
                        state = State.Buying;
                    }
                    else if (timer <= 0f)
                    {
                        timer = 0.8f;
                        state = State.Goodbye;
                    }

                    break;

                case State.Goodbye:
                    if (timer <= 0f) Leave();
                    break;

                case State.Leaving:
                    if (boat.Sailing) break;
                    boat.gameObject.SetActive(false);
                    state = State.Away;
                    break;
            }
        }

        private void Arrive()
        {
            if (hullColors.Length > 0) hullRenderer.sharedMaterial = hullColors[visits % hullColors.Length];
            visits++;
            boat.gameObject.SetActive(true);
            boat.Sail(arrivalPath, harbor.Config.customerArriveSeconds, SailEase.Arrive, dockHeading, appear: true);
            sounds.PlayToot(arrivalPath[arrivalPath.Length - 1]);
            state = State.Arriving;
        }

        private void Buy()
        {
            // Sipariş, alışveriş başlarken tezgâhtaki stoka göre belirlenir.
            if (bought == 0) order = harbor.CustomerOrderSize(kind);

            if (bought < order && harbor.TrySellFish(kind, out int price))
            {
                bought++;
                owed += price;
                effects.FlyFish(kind, counter.Mouth.position, cargo, FishFlight, 1.6f, null);
                sounds.PlayTransfer(bought);
                timer = FishInterval;
            }
            else if (bought > 0)
            {
                timer = FishFlight;
                state = State.Paying;
            }
            else
            {
                sounds.PlayVoice(boat.transform.position);
                timer = harbor.Config.emptyCounterWaitSeconds;
                state = State.Waiting;
            }
        }

        private void Pay()
        {
            harbor.LeavePayment(kind, owed);
            sounds.PlayVoice(boat.transform.position);
            for (int i = 0; i < Mathf.Min(bought, 6); i++)
                effects.FlyCoin(cargo.position + Vector3.up * 0.4f, money.Target, 0.35f + i * 0.05f, 1.5f);
            sounds.PlayCoins();
            timer = 0.5f;
            state = State.Goodbye;
        }

        private void Leave()
        {
            boat.Sail(departurePath, harbor.Config.customerLeaveSeconds, SailEase.Leave, Vector3.zero, vanish: true);
            state = State.Leaving;
        }
    }
}
