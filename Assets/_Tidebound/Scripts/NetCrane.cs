using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Tersanenin ağlı vinci. Halkada durunca ağ suya dalar; dolunca E'ye art arda basılarak çekilir. Basış yavaş kalır
    /// ya da kesilirse balıklar kaçar. Başarılı çekişte dört tür birden sepete akar.
    /// </summary>
    public sealed class NetCrane : MonoBehaviour
    {
        private enum State
        {
            Rest,
            Lower,
            Soak,
            Haul,
            Swing,
            Dump,
            Escape,
            Return
        }

        private const float StartSeconds = 0.25f;
        private const float LowerSeconds = 0.8f;
        private const float SoakSeconds = 1.2f;
        private const float SwingSeconds = 0.9f;
        private const float DumpGap = 0.09f;
        private const float EscapeSeconds = 1.1f;
        private const float ReturnSeconds = 0.8f;
        private const float LostMessageSeconds = 3f;
        // Her basış çarkı bu kadar döndürür; daha seyrek basılırsa ağ geri kayar.
        private const float TapSeconds = 0.3f;
        private const float SlipPerSecond = 0.35f;
        private const float StartSlack = 0.8f;
        private const float GiveUpSeconds = 1f;
        // Süre sınırı: çekiş süresinin bu katı.
        private const float LimitFactor = 2f;
        private const int Kinds = 4;

        private const float RestHeight = 3.9f;
        private const float WetHeight = 0.7f;
        private const float StrainHeight = 2.1f;
        private const float DumpHeight = 4.95f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private FishStack basket;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborCamera cameraRig;

        [Tooltip("Oyuncunun durduğu halka.")]
        [SerializeField] private Transform spot;
        [SerializeField, Min(0.3f)] private float radius = 0.85f;
        [SerializeField] private Transform marker;
        [Tooltip("Dikmenin tepesinde dönen kol (+X yönüne uzanır).")]
        [SerializeField] private Transform arm;
        [SerializeField] private Transform tip;
        [SerializeField] private Transform rope;
        [SerializeField] private Transform net;
        [SerializeField] private Transform bag;
        [Tooltip("Ağın içindeki balıklar, sepete dökülme sırasıyla.")]
        [SerializeField] private GameObject[] fish = new GameObject[0];
        [SerializeField] private Transform wheel;
        [Tooltip("Ağın daldığı yer.")]
        [SerializeField] private Transform water;
        [Tooltip("Kaçan balıkların düştüğü yerler.")]
        [SerializeField] private Transform[] splashes = new Transform[0];
        [SerializeField] private Transform view;
        [SerializeField] private float restYaw;
        [SerializeField] private float dumpYaw;

        [SerializeField] private GameObject prompt;
        [SerializeField] private RectTransform keyCap;
        [SerializeField] private GameObject fishIcon;
        [SerializeField] private Image fill;

        private State state;
        private float time;
        private float ready;
        private float progress;
        private float lastPress;
        private float lostLeft;
        private float turnLeft;
        private float punch;
        private float spin;
        private float height = RestHeight;
        private float yaw;
        private float fromHeight;
        private float fromYaw;
        private int poured;
        private int pouring;
        private bool warnedFull;
        private readonly int[] share = new int[Kinds];

        /// <summary>Ağ iş görürken ok gösterilmez.</summary>
        public bool Busy => state != State.Rest;

        /// <summary>Ekrandaki yol gösterici satır için vincin o anki işi; söylenecek bir şey yoksa null.</summary>
        public string Hint
        {
            get
            {
                if (lostLeft > 0f) return "The fish got away! Tap E faster next time";
                switch (state)
                {
                    case State.Lower:
                    case State.Soak: return "Stay in the ring while the net fills";
                    case State.Haul: return "Tap E fast to lift the net! Slow taps lose the fish";
                    case State.Swing:
                    case State.Dump: return "Great haul! The fish are going into your basket";
                    default: return null;
                }
            }
        }

        private int Free => harbor.Capacity - harbor.Carried;

        private void Awake()
        {
            yaw = restYaw;
            height = RestHeight;
            ShowFish(0);
            prompt.SetActive(false);
            Pose();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            Vector3 offset = player.transform.position - spot.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= radius * radius;
            time += deltaTime;
            lostLeft -= deltaTime;

            switch (state)
            {
                case State.Rest:
                    Wait(inside, deltaTime);
                    break;
                case State.Lower:
                case State.Soak:
                    Dip(inside);
                    break;
                case State.Haul:
                    Haul(inside, deltaTime);
                    break;
                case State.Swing:
                    Swing();
                    break;
                case State.Dump:
                    Dump();
                    break;
                case State.Escape:
                    height = Mathf.Lerp(fromHeight, RestHeight, Smooth(time / EscapeSeconds));
                    if (time >= EscapeSeconds) Enter(State.Return);
                    break;
                case State.Return:
                    float back = Smooth(time / ReturnSeconds);
                    height = Mathf.Lerp(fromHeight, RestHeight, back);
                    yaw = Mathf.Lerp(fromYaw, restYaw, back);
                    if (time >= ReturnSeconds) Enter(State.Rest);
                    break;
            }

            if (state != State.Rest && state != State.Return && state != State.Escape)
            {
                cameraRig.Peek(view.position, 0.15f, 0.72f);
                if (inside && !player.IsMoving) player.FaceToward(water.position);
            }

            Pose();
            ShowPrompt(deltaTime);
        }

        private void Wait(bool inside, float deltaTime)
        {
            bool full = Free < Kinds;
            float pulse = inside || full ? 1f : 1f + Mathf.Sin(Time.time * 3.5f) * 0.05f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            if (!full) warnedFull = false;
            else if (inside && !warnedFull)
            {
                warnedFull = true;
                hud.Popup(player.transform.position + Vector3.up * 3f, "Basket full!", HarborHud.GoldColor, 1.3f);
                sounds.PlayGoal();
            }

            // Yoldan geçerken ağ inmesin diye kısa bir bekleyiş.
            ready = inside && !full && !player.IsMoving ? ready + deltaTime : 0f;
            if (ready < StartSeconds) return;
            lostLeft = 0f;
            Enter(State.Lower);
        }

        private void Dip(bool inside)
        {
            if (!inside || player.IsMoving)
            {
                Enter(State.Return);
                return;
            }

            if (state == State.Lower)
            {
                height = Mathf.Lerp(RestHeight, WetHeight, Smooth(time / LowerSeconds));
                if (time < LowerSeconds) return;
                effects.Splash(water.position, 30);
                sounds.PlaySplash(water.position);
                Enter(State.Soak);
                return;
            }

            Boil(7f);
            if (time < SoakSeconds) return;
            ShowFish(fish.Length);
            progress = 0f;
            lastPress = StartSlack;
            turnLeft = 0f;
            sounds.PlayCatch();
            Enter(State.Haul);
        }

        private void Haul(bool inside, float deltaTime)
        {
            // Günlük açıkken tuşlar oyuna gitmez; çekiş de bekler.
            if (HarborPlayer.InputBlocked)
            {
                time -= deltaTime;
                return;
            }

            Keyboard keys = Keyboard.current;
            if (keys != null && keys.eKey.wasPressedThisFrame)
            {
                lastPress = time;
                turnLeft = TapSeconds;
                punch = 1f;
                sounds.PlayKnock(wheel.position, Mathf.Lerp(0.8f, 1.35f, progress));
                effects.Splash(water.position, 5);
            }

            float seconds = harbor.Config.craneHaulSeconds;
            if (turnLeft > 0f)
            {
                turnLeft -= deltaTime;
                progress += deltaTime / seconds;
                spin += deltaTime * 420f;
            }
            else if (progress > 0f)
            {
                progress = Mathf.Max(0f, progress - deltaTime * SlipPerSecond);
                spin -= deltaTime * 160f;
            }

            height = Mathf.Lerp(WetHeight, StrainHeight, progress);
            Boil(12f);

            if (progress >= 1f) Succeed();
            else if (!inside || time - lastPress > GiveUpSeconds || time > seconds * LimitFactor) Lose();
        }

        private void Succeed()
        {
            // Sepetteki boş yer dört türe eşit paylaştırılır.
            int room = Mathf.Min(Free, fish.Length);
            for (int i = 0; i < Kinds; i++) share[i] = room / Kinds + (i < room % Kinds ? 1 : 0);
            pouring = room;
            poured = 0;
            // Sepet şimdi dolacak; oyuncu zaten görüyor, ayrıca uyarılmaz.
            warnedFull = true;
            effects.Splash(water.position, 40);
            effects.Sparkle(net.position + Vector3.down, 24);
            sounds.PlaySplash(water.position);
            sounds.PlayCatch();
            Enter(State.Swing);
        }

        private void Lose()
        {
            lostLeft = LostMessageSeconds;
            ShowFish(0);
            Vector3 from = net.position + Vector3.down * 0.8f;
            for (int i = 0; i < splashes.Length * 2; i++)
            {
                Transform into = splashes[i % splashes.Length];
                effects.FlyFish((FishKind)(i % Kinds), from, into, 0.45f + i * 0.07f, 1.1f,
                    () => effects.Splash(into.position, 8));
            }

            effects.Splash(water.position, 30);
            sounds.PlaySplash(water.position);
            Enter(State.Escape);
        }

        private void Swing()
        {
            float t = time / SwingSeconds;
            height = Mathf.Lerp(fromHeight, DumpHeight, Smooth(t * 1.6f));
            yaw = Mathf.Lerp(restYaw, dumpYaw, Smooth((t - 0.25f) / 0.75f));
            if (t >= 1f) Enter(State.Dump);
        }

        private void Dump()
        {
            while (poured < pouring && time >= poured * DumpGap)
            {
                int kind = 0;
                for (int before = poured; before >= share[kind]; kind++) before -= share[kind];
                if (harbor.TryTakeFromCrane((FishKind)kind, water.position))
                {
                    basket.Receive((FishKind)kind, net.position + Vector3.down * 1.5f, 0.4f, 0.5f);
                    sounds.PlayTransfer(poured);
                }

                if (poured < fish.Length) fish[poured].SetActive(false);
                poured++;
            }

            bag.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.65f, poured / (float)Mathf.Max(1, pouring)), 1f);
            if (time < pouring * DumpGap + 0.5f) return;
            effects.Sparkle(basket.Mouth.position + Vector3.up * 0.3f, 30);
            Enter(State.Return);
        }

        private void Enter(State next)
        {
            state = next;
            time = 0f;
            ready = 0f;
            fromHeight = height;
            fromYaw = yaw;
            if (next == State.Return || next == State.Rest)
            {
                ShowFish(0);
                bag.localScale = Vector3.one;
            }
        }

        // Ağ sudayken balıkların köpürttüğü yer.
        private void Boil(float perSecond)
        {
            if (Random.value >= Time.deltaTime * perSecond) return;
            Vector2 around = Random.insideUnitCircle * 0.8f;
            effects.Splash(water.position + new Vector3(around.x, 0f, around.y), 4);
        }

        private void Pose()
        {
            arm.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 top = tip.position;
            Vector3 hook = new Vector3(top.x, height, top.z);
            if (state == State.Haul && turnLeft > 0f)
                hook += new Vector3(Mathf.Sin(Time.time * 47f), 0f, Mathf.Cos(Time.time * 39f)) * 0.05f;
            net.position = hook;
            rope.position = top;
            rope.localScale = new Vector3(1f, Mathf.Max(0.05f, top.y - hook.y), 1f);
            wheel.localRotation = Quaternion.Euler(spin, 0f, 0f);

            for (int i = 0; i < fish.Length; i++)
                if (fish[i].activeSelf)
                    fish[i].transform.localRotation =
                        Quaternion.Euler(Mathf.Sin(Time.time * 17f + i * 2.3f) * 14f, i * 71f, i / Kinds == 2 ? 0f : 70f);
        }

        // Beklerken balık halkası dolar; ağ dolunca E tuşu belirir ve halka çekişi gösterir.
        private void ShowPrompt(float deltaTime)
        {
            bool waiting = state == State.Lower || state == State.Soak;
            bool hauling = state == State.Haul;
            if (prompt.activeSelf != (waiting || hauling)) prompt.SetActive(waiting || hauling);
            if (!waiting && !hauling) return;

            fishIcon.SetActive(waiting);
            keyCap.gameObject.SetActive(hauling);
            if (waiting)
            {
                float done = state == State.Lower ? time : LowerSeconds + time;
                fill.fillAmount = done / (LowerSeconds + SoakSeconds);
                fill.color = HarborHud.GoldColor;
                return;
            }

            punch = Mathf.MoveTowards(punch, 0f, deltaTime * 7f);
            keyCap.localScale = Vector3.one * (1f - punch * 0.22f + Mathf.Sin(Time.time * 14f) * 0.05f);
            fill.fillAmount = progress;
            // Basış kesildikçe halka kızarır: balıklar kaçmak üzere.
            float danger = Mathf.InverseLerp(TapSeconds, GiveUpSeconds, time - lastPress);
            fill.color = Color.Lerp(HarborHud.GoldColor, new Color(1f, 0.28f, 0.2f), danger);
        }

        private void ShowFish(int count)
        {
            for (int i = 0; i < fish.Length; i++) fish[i].SetActive(i < count);
        }

        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    }
}
