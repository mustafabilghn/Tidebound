using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Restoran masası ve konuğu: tekneden yürüyüp oturur, başının üstünde istediği yemek döner, yemeği gelince yer,
    /// hesabı bırakıp gider. Siparişi uzun süre pişirilmezse cezasız ayrılır.
    /// </summary>
    public sealed class RestaurantTable : MonoBehaviour
    {
        private enum State
        {
            Empty,
            Arriving,
            Ordering,
            Eating,
            Leaving
        }

        private static readonly int SpeedId = Animator.StringToHash("Speed");

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private Transform guest;
        [SerializeField] private Transform guestModel;
        [SerializeField] private Animator guestAnimator;
        [Tooltip("Konuğun tekneden terasa bastığı yer.")]
        [SerializeField] private Transform entry;
        [Tooltip("Masalar arasındaki yürüme koridorunun z değeri.")]
        [SerializeField] private float aisleZ;
        [SerializeField] private Transform seat;
        [Tooltip("İstenen yemeğin dönen örneği.")]
        [SerializeField] private Transform wish;
        [Tooltip("FishKind sırasıyla: sardalya, levrek, yengeç, kalamar.")]
        [SerializeField] private GameObject[] wishDishes = new GameObject[0];
        [SerializeField] private GameObject[] tableDishes = new GameObject[0];
        [SerializeField] private Transform moneyPoint;
        [SerializeField] private Transform marker;

        private State state;
        private float timer;
        private float waited;
        private bool claimed;
        private int leg;
        private VipGuest vip;
        private Transform regular;
        private Transform regularModel;
        private Animator regularAnimator;
        private Vector3 wishRest;

        public FishKind Kind { get; private set; }
        /// <summary>Masa boş ve yeni konuğa hazır.</summary>
        public bool IsFree => isActiveAndEnabled && state == State.Empty && timer <= 0f;
        public Transform Marker => marker;
        public float Waited => waited;
        /// <summary>Konuk bekliyor ve yemeğini henüz kimse hazırlamıyor.</summary>
        public bool IsOpenOrder => isActiveAndEnabled && state == State.Ordering && !claimed;
        public bool IsExpecting => isActiveAndEnabled && state == State.Ordering;
        /// <summary>Bu masada (ya da yolda) VIP konuk var.</summary>
        public bool IsVip => vip != null;

        private void Awake()
        {
            regular = guest;
            regularModel = guestModel;
            regularAnimator = guestAnimator;
            wishRest = wish.localPosition;
        }

        private void OnEnable()
        {
            state = State.Empty;
            claimed = false;
            timer = 0f;
            Seat(null);
            guest.gameObject.SetActive(false);
            wish.gameObject.SetActive(false);
            Show(tableDishes, -1);
        }

        /// <summary>Mutfak bu siparişi üstlenir; konuk artık sabırsızlanmaz.</summary>
        public void Claim() => claimed = true;

        public void Release() => claimed = false;

        /// <summary>Yemek masaya geldi; konuk yoksa false.</summary>
        public bool Serve()
        {
            if (state != State.Ordering) return false;
            state = State.Eating;
            timer = harbor.Config.eatSeconds;
            wish.gameObject.SetActive(false);
            Show(tableDishes, (int)Kind);
            effects.Sparkle(transform.position + Vector3.up * 1.2f, 10);
            sounds.PlayPlate(transform.position);
            return true;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            switch (state)
            {
                case State.Arriving:
                    if (!Walk(leg == 0 ? new Vector3(seat.position.x, entry.position.y, aisleZ) : seat.position)) break;
                    if (leg++ == 0) break;
                    Order();
                    break;

                case State.Ordering:
                    wish.Rotate(0f, 55f * Time.deltaTime, 0f, Space.World);
                    wish.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * 0.06f) * (IsVip ? 1.35f : 1f);
                    if (claimed) break;
                    waited += Time.deltaTime;
                    if (waited < (IsVip ? harbor.Config.vipPatienceSeconds : harbor.Config.guestPatienceSeconds)) break;
                    Leave();
                    break;

                case State.Eating:
                    if (timer <= 0f) PayAndLeave();
                    break;

                case State.Leaving:
                    if (!Walk(leg == 0 ? new Vector3(seat.position.x, entry.position.y, aisleZ) : entry.position)) break;
                    if (leg++ == 0) break;
                    guest.gameObject.SetActive(false);
                    Seat(null);
                    state = State.Empty;
                    timer = harbor.Config.tableClearSeconds;
                    break;
            }

            if (state == State.Ordering || state == State.Eating) guestAnimator.SetFloat(SpeedId, 0f);
        }

        /// <summary>Mutfak sırası gelen konuğu bu masaya gönderir.</summary>
        public void Welcome(VipGuest special = null)
        {
            Seat(special);
            Kind = Choose();
            guest.position = entry.position;
            guest.gameObject.SetActive(true);
            leg = 0;
            state = State.Arriving;
        }

        /// <summary>Masaya kimin geleceği: masanın kendi konuğu ya da VIP.</summary>
        private void Seat(VipGuest special)
        {
            if (vip != null && vip != special) vip.gameObject.SetActive(false);
            vip = special;
            guest = special != null ? special.transform : regular;
            guestModel = special != null ? special.Model : regularModel;
            guestAnimator = special != null ? special.Animator : regularAnimator;
        }

        /// <summary>Konuk dört yemekten birini rastgele ister.</summary>
        private static FishKind Choose() => (FishKind)Random.Range(0, 4);

        private void Order()
        {
            state = State.Ordering;
            claimed = false;
            waited = 0f;
            Face(transform.position);
            // VIP'nin başında yıldız döner; yemeği onun üstünde durur.
            wish.localPosition = wishRest + (IsVip ? Vector3.up * 0.75f : Vector3.zero);
            wish.gameObject.SetActive(true);
            Show(wishDishes, (int)Kind);
            sounds.PlayVoice(transform.position);
        }

        private void PayAndLeave()
        {
            int gold = IsVip ? harbor.Config.vipGold : harbor.DishGold(Kind);
            harbor.LeaveBill(gold);
            for (int i = 0; i < (IsVip ? 14 : 5); i++) effects.FlyCoin(seat.position + Vector3.up * 1.2f, moneyPoint, 0.4f + i * 0.06f, 1.4f);
            if (IsVip) effects.Sparkle(seat.position + Vector3.up * 1.4f, 30);
            sounds.PlayCoins();
            Show(tableDishes, -1);
            Leave();
        }

        private void Leave()
        {
            claimed = false;
            leg = 0;
            state = State.Leaving;
            wish.gameObject.SetActive(false);
        }

        private bool Walk(Vector3 target)
        {
            Vector3 offset = target - guest.position;
            offset.y = 0f;
            float step = harbor.Config.guestWalkSpeed * Mathf.Min(Time.deltaTime, 0.05f);
            if (offset.magnitude <= step)
            {
                guest.position = new Vector3(target.x, guest.position.y, target.z);
                return true;
            }

            guest.position += offset.normalized * step;
            Face(guest.position + offset);
            guestAnimator.SetFloat(SpeedId, 0.8f);
            return false;
        }

        private void Face(Vector3 point)
        {
            Vector3 way = point - guest.position;
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f) guestModel.rotation = Quaternion.LookRotation(way);
        }

        private static void Show(GameObject[] items, int index)
        {
            for (int i = 0; i < items.Length; i++) items[i].SetActive(i == index);
        }
    }
}
