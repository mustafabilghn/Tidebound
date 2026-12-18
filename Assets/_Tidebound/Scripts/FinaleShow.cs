using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Oyunun finali: akvaryum ve fener tamamlanınca bir kez oynar. Akşam olur, havai fişekler patlar, kamera adayı
    /// dolaşır; sonunda kutlama kartı gelir. "Keep Playing" ile oyun kaldığı yerden sürer.
    /// </summary>
    // Oyun kamerasından sonra, gece göğünden (100) önce.
    [DefaultExecutionOrder(50)]
    public sealed class FinaleShow : MonoBehaviour
    {
        private const float StartDelay = 4f;
        private const float DuskSeconds = 5f;
        // Döngünün gecesi (bkz. DayNightCycle).
        private const float NightFraction = 0.76f;
        private const float SkipReady = 2f;
        private const float Fov = 48f;

        [SerializeField] private Aquarium aquarium;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborCamera rig;
        [SerializeField] private Camera view;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private Fireworks fireworks;
        [SerializeField] private Canvas hud;
        [Header("Arayüz")]
        [SerializeField] private GameObject overlay;
        [SerializeField] private CanvasGroup card;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private Button continueButton;
        [SerializeField] private GameObject skipHint;
        [Header("Kamera turu")]
        [Tooltip("Sırayla: kameranın yeri, baktığı nokta ve o noktaya varış anı (sn).")]
        [SerializeField] private Vector3[] eyes = new Vector3[0];
        [SerializeField] private Vector3[] looks = new Vector3[0];
        [SerializeField] private float[] times = new float[0];

        private float time;
        private float wait;
        private float fromFraction;
        private Vector2 fogBefore;
        private float farBefore;
        private bool cardShown;

        public bool Playing { get; private set; }
        /// <summary>Turun sonu: kutlama kartı bu anda gelir.</summary>
        private float End => times[times.Length - 1];

        private void Awake()
        {
            overlay.SetActive(false);
            continueButton.onClick.AddListener(Finish);
        }

        private void Update()
        {
            if (Playing) return;
            // Hak edildiyse, oyuncu adada ve elinde başka pencere yokken birkaç saniye sonra başlar.
            bool ready = !aquarium.FinaleSeen && aquarium.Complete && DiveFish.Diver == null && !journal.IsOpen
                && !player.Riding && aquarium.Near(player.transform.position);
            wait = ready ? wait + Time.deltaTime : 0f;
            if (wait >= StartDelay) Play();
        }

        public void Play()
        {
            if (Playing) return;
            Playing = true;
            wait = 0f;
            time = 0f;
            cardShown = false;
            // Deneme menüsünden erken oynatılırsa asıl final yine gelir.
            if (aquarium.Complete) aquarium.MarkFinaleSeen();
            HarborPlayer.InputBlocked = true;
            hud.enabled = false;
            overlay.SetActive(true);
            card.gameObject.SetActive(false);
            skipHint.SetActive(true);
            fromFraction = cycle.Fraction;
            fogBefore = new Vector2(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance);
            farBefore = view.farClipPlane;
            fireworks.Begin();
            sounds.PlayFanfare();
        }

        private void LateUpdate()
        {
            if (!Playing) return;
            float deltaTime = Time.deltaTime;
            time += deltaTime;

            // Gün batımından geçerek geceye yürür ve gecede kalır.
            float ahead = Mathf.Repeat(NightFraction - fromFraction, 1f);
            if (ahead > 0.85f) ahead = 0f;
            cycle.Show(fromFraction + ahead * Mathf.SmoothStep(0f, 1f, time / DuskSeconds));

            Sample(time, out Vector3 eye, out Vector3 look);
            rig.Control(eye, Quaternion.LookRotation(look - eye), Fov);
            RenderSettings.fogStartDistance = 110f;
            RenderSettings.fogEndDistance = 340f;
            view.farClipPlane = 460f;

            Keyboard keys = Keyboard.current;
            bool pressed = keys != null && !SettingsMenu.Blocking && (keys.spaceKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame);
            if (!cardShown)
            {
                if (pressed && time > SkipReady) time = End;
                if (time >= End) ShowCard();
                return;
            }

            card.alpha = Mathf.MoveTowards(card.alpha, 1f, deltaTime * 1.4f);
            if (pressed && card.alpha >= 1f) Finish();
        }

        private void ShowCard()
        {
            cardShown = true;
            card.alpha = 0f;
            card.gameObject.SetActive(true);
            skipHint.SetActive(false);
            int found = 0;
            for (int slot = 0; slot < FishSpecies.Count; slot++)
                if (journal.IsDiscovered(slot)) found++;
            statsText.text = $"Species discovered  {found} / {FishSpecies.Count}\n"
                + $"Visitors per minute  {Mathf.RoundToInt(aquarium.VisitorsPerMinute)}\n"
                + $"Gold per minute  {GoldText.Short(Mathf.RoundToInt(aquarium.IncomePerMinute))}";
            sounds.PlayFanfare();
        }

        private void Finish()
        {
            if (!Playing) return;
            Playing = false;
            fireworks.End();
            overlay.SetActive(false);
            hud.enabled = true;
            HarborPlayer.InputBlocked = false;
            RenderSettings.fogStartDistance = fogBefore.x;
            RenderSettings.fogEndDistance = fogBefore.y;
            view.farClipPlane = farBefore;
            rig.Release();
        }

        // Kilit noktaların arasından yumuşak geçen eğri (Catmull-Rom); son noktadan sonra ağır ağır yaklaşır.
        private void Sample(float at, out Vector3 eye, out Vector3 look)
        {
            int last = times.Length - 1;
            if (at >= times[last])
            {
                float drift = Mathf.Sin((at - times[last]) * 0.12f);
                eye = eyes[last] + new Vector3(drift * 6f, 0f, 0f);
                look = looks[last];
                return;
            }

            int i = 0;
            while (i < last - 1 && at > times[i + 1]) i++;
            float t = Mathf.InverseLerp(times[i], times[i + 1], at);
            eye = Curve(eyes, i, t);
            look = Curve(looks, i, t);
        }

        private static Vector3 Curve(Vector3[] p, int i, float t)
        {
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }
    }
}
