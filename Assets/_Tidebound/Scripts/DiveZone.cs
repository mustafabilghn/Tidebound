using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasının iskelesinden yapılan dalış. İskele ucundaki halkada E'ye basınca ekran kararır, oyuncu çok uzakta üretilmiş su altı
    /// bölgesine geçer ve kendisi yüzer: fare bakışı döndürür, kamera arkadan izler; W baktığı yöne yüzer, S geri, A/D yan,
    /// Space yukarı, Shift aşağı. Sol tık ekranın ortasına zıpkın atar; ürkek balıklardan günlükte olmayan birine isabet ederse tür günlüğe işlenir.
    /// Suyun üstündeki dünya dalış boyunca akmaya devam eder (ziyaretçiler biletlerini ödemeyi sürdürür).
    /// Sahnenin sis, ışık ve renkleri dalışta bu bileşen tarafından yönetilir; çıkışta gün döngüsü bunları geri alır.
    /// </summary>
    [DefaultExecutionOrder(190)]
    public sealed class DiveZone : MonoBehaviour
    {
        private enum Phase
        {
            Surface,
            GoingDown,
            Diving,
            ComingUp
        }

        private const float RingRadius = 1.0f;
        // E bu kadar saniye basılı tutulursa dalıcı oradan yüzeye çıkar (halkaya dönmek gerekmez).
        private const float SurfaceHold = 1.2f;
        private const float SurfaceBarWidth = 286f;
        private const float PromptReach = 2.6f;
        private const float FadeSeconds = 0.7f;
        private const float ReadyBubbles = 4.5f;
        private const float DiverScale = 0.8f;
        // Dalıcının gövdesinin kayaya en çok yaklaşabileceği mesafe (m).
        private const float DiverReach = 0.65f;
        // Kamera dalıcının bu kadar üstüne bakar; nişan böylece dalıcının üstünde kalır.
        private const float CameraHeight = 1.4f;

        private static readonly Color Shallow = new Color(0.14f, 0.58f, 0.72f);
        private static readonly Color Deep = new Color(0.025f, 0.15f, 0.30f);

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborJournal journal;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private FishOrders orders;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private Camera view;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private Light sun;
        [SerializeField] private DiveSound diveSound;
        [Header("İskele")]
        [Tooltip("İskele ucundaki halka: burada E'ye basınca dalınır.")]
        [SerializeField] private Transform entry;
        [SerializeField] private Transform entryMarker;
        [SerializeField] private GameObject entryPrompt;
        [SerializeField] private RectTransform entryKeyCap;
        [Header("Su altı")]
        [Tooltip("Su altı bölgesinin kökü; yüzeyin yüksekliği buranın y değeridir.")]
        [SerializeField] private Transform zone;
        [Tooltip("Oyuncunun modeli dalarken buraya taşınır.")]
        [SerializeField] private Transform diver;
        [SerializeField] private Transform start;
        [Tooltip("Su yüzeyindeki çıkış halkası.")]
        [SerializeField] private Transform exit;
        [SerializeField] private GameObject exitPrompt;
        [SerializeField] private RectTransform exitKeyCap;
        [SerializeField] private ParticleSystem plankton;
        [SerializeField] private ParticleSystem bubbles;
        [SerializeField, Min(5f)] private float radius = 38f;
        [SerializeField, Min(0.5f)] private float swimSpeed = 4.2f;
        [SerializeField] private float cameraDistance = 6.5f;
        [SerializeField] private float cameraPitch = 10f;
        [Header("Zıpkın")]
        [SerializeField] private Harpoon harpoon;
        [Tooltip("Zıpkının gücü, dolumu, yüzme hızı ve sessizlik buradan okunur.")]
        [SerializeField] private DiveShop shop;
        [Tooltip("Dalış sürerken köşede duran kısa kontrol listesi.")]
        [SerializeField] private GameObject controls;
        [Tooltip("Ekranın ortasındaki nişan noktası.")]
        [SerializeField] private RectTransform crosshair;
        [Tooltip("E basılı tutuldukça dolan yüzeye çıkış şeridi.")]
        [SerializeField] private RectTransform surfaceFill;
        [Tooltip("Zıpkın tabancası: dalıcının elinde tutulur, imlecin gösterdiği yere döner.")]
        [SerializeField] private Transform gun;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform upperArmRight;
        [SerializeField] private Transform lowerArmRight;
        [SerializeField] private Transform handRight;
        [SerializeField] private Transform upperArmLeft;
        [SerializeField] private Transform lowerArmLeft;
        [SerializeField] private Transform handLeft;
        [Header("Dalış kıyafeti")]
        [SerializeField] private DiveOutfit outfit;
        [SerializeField] private Transform thighRight;
        [SerializeField] private Transform thighLeft;
        [SerializeField] private Transform shinRight;
        [SerializeField] private Transform footRight;
        [SerializeField] private Transform toesRight;
        [SerializeField] private Transform shinLeft;
        [SerializeField] private Transform footLeft;
        [SerializeField] private Transform toesLeft;
        [Header("Balık ve ekran")]
        [Tooltip("Vurulan balığın üstünde kalan canını gösteren çubuk.")]
        [SerializeField] private GameObject healthBar;
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private CanvasGroup fade;
        [Header("Kayalar")]
        [Tooltip("Kayaların merkezleri ve yarıçapları (bölgenin yerel ekseninde); dalıcı, balıklar ve zıpkın bunların içinden geçemez.")]
        [SerializeField] private Vector3[] rockCenters = new Vector3[0];
        [SerializeField] private Vector3[] rockRadii = new Vector3[0];

        private Phase phase = Phase.Surface;
        private float fadeAlpha;
        private bool underwater;
        private Vector3 velocity;
        private float yaw;
        private float tilt = 5f;
        private ChaseLook look;
        private float bubbleIn = ReadyBubbles;
        private bool holding;
        private float held;
        private int shots;
        private bool tipTold;
        private bool gearTold;
        private bool gearSeen;
        private Vector3 gunAxis = new Vector3(-0.62f, -0.12f, 0.78f).normalized;
        private float aimWeight;
        private float aimUntil;
        private float kickPhase;
        private float kickEffort;
        private DiveFish barFish;
        private float barUntil;

        // Dalıştan önceki durum.
        private Transform modelParent;
        private Vector3 modelPosition;
        private Quaternion modelRotation;
        private Vector3 modelScale;
        private readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
        private FogMode fogMode;
        private float fogStart;
        private float fogEnd;
        private bool fogOn;

        private float SurfaceY => zone.position.y;

        /// <summary>Oyuncu şu an su altında mı (ya da dalışa geçiş yapıyor mu).</summary>
        public bool Diving => phase != Phase.Surface;

        /// <summary>Dalışta üstteki görev satırında yazan şey.</summary>
        public string Goal
        {
            get
            {
                string wanted = orders.Wanted(false);
                if (wanted.Length > 0) return $"Mission: catch {wanted}";
                if (orders.Ready) return "Mission complete! Surface and claim it at the Dive Missions board";

                string nightName = null;
                bool night = DiveFish.Night >= 0.45f;
                foreach (DiveFish fish in DiveFish.All)
                {
                    if (fish.Species < 0 || journal.IsDiscovered(fish.Species)) continue;
                    if (fish.NightOnly && !night) nightName = FishSpecies.NameOf(fish.Species);
                    else return "Hunt new fish with your harpoon";
                }

                return nightName != null
                    ? $"The {nightName} only comes out at night. Come back after dark"
                    : "You found every fish here! Swim up to the ring to surface";
            }
        }

        private void Awake()
        {
            look = new ChaseLook(FloorAt);
            zone.gameObject.SetActive(false);
            entryMarker.gameObject.SetActive(false);
            entryPrompt.SetActive(false);
            exitPrompt.SetActive(false);
            controls.SetActive(false);
            healthBar.SetActive(false);
            harpoon.Hit += OnHit;
            harpoon.Fired += OnFired;
            harpoon.Missed += OnMissed;
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
            fade.interactable = false;
        }

        private void OnDisable()
        {
            DiveFish.Diver = null;
            diveSound.Active = false;
            sounds.Surface = 1f;
            if (!underwater) return;
            look.End();
            RestoreScene();
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.Surface:
                    AtPier();
                    break;
                case Phase.GoingDown:
                    Transition(true);
                    break;
                case Phase.Diving:
                    Swim(Time.deltaTime);
                    break;
                case Phase.ComingUp:
                    Transition(false);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (!underwater) return;
            // Su altı arayüzü günlüğün üstünde çizilir; kitap açıkken nişangahıyla birlikte gizlenir.
            controls.GetComponent<Canvas>().enabled = !journal.IsOpen;
            Look();
            Follow(Time.deltaTime);
            HoldGun(Time.deltaTime);
            Kick(Time.deltaTime);
            ShowHealth();
        }

        // Palet çırpışı. Su altında yürüme animasyonu oynamaz; bacaklar her karede animasyondan sonra buradan yazılır:
        // kalçadan küçük ve sırayla vuruş, iniş vuruşunda hafif diz kırılması, ucu geriden gelen palet. Dururken yavaşlar.
        private void Kick(float deltaTime)
        {
            float swimming = Mathf.Clamp01((tilt - 20f) / 50f);
            kickEffort = Mathf.MoveTowards(kickEffort, Mathf.Clamp01(velocity.magnitude / (swimSpeed * shop.DiverSpeed)), 1.6f * deltaTime);
            kickPhase = Mathf.Repeat(kickPhase + deltaTime * Mathf.PI * 2f * Mathf.Lerp(0.45f, 1.25f, kickEffort), Mathf.PI * 2f);
            float swing = Mathf.Lerp(5f, 16f, kickEffort);
            Leg(thighRight, shinRight, footRight, toesRight, kickPhase, swing, swimming);
            Leg(thighLeft, shinLeft, footLeft, toesLeft, kickPhase + Mathf.PI, swing, swimming);
        }

        // Açılar dikey aşağıdan ileriye doğrudur (model uzayında).
        private void Leg(Transform thigh, Transform shin, Transform foot, Transform toes, float phase, float swing, float swimming)
        {
            float forward = Mathf.Cos(phase); // bacak öne giderken (iniş vuruşu) artı
            float hip = swing * Mathf.Sin(phase);
            float knee = hip - (4f + swing * 0.8f * Mathf.Max(0f, forward));
            float toe = knee + Mathf.Lerp(5f, -32f, swimming) - swing * 0.5f * forward;
            Turn(thigh, shin, LegDirection(hip));
            Turn(shin, foot, LegDirection(knee));
            Turn(foot, toes, LegDirection(toe));
        }

        private Vector3 LegDirection(float degrees) => player.Model.TransformDirection(Quaternion.Euler(-degrees, 0f, 0f) * Vector3.down);

        // ---------------------------------------------------------------- İskele

        private void AtPier()
        {
            bool open = aquarium.DiveOwned;
            if (!gearSeen)
            {
                gearSeen = true;
                gearTold = open;
            }
            else if (open && !gearTold)
            {
                gearTold = true;
                hud.Toast("Dive Station ready! Step into the glowing ring at the end of the pier and press E to dive", 7f);
            }

            entryMarker.gameObject.SetActive(open);
            if (!open)
            {
                entryPrompt.SetActive(false);
                return;
            }

            Vector3 offset = player.transform.position - entry.position;
            offset.y = 0f;
            bool near = offset.sqrMagnitude <= PromptReach * PromptReach && !player.Riding;
            bool inside = offset.sqrMagnitude <= RingRadius * RingRadius && !player.Riding;
            entryPrompt.SetActive(near);
            float pulse = inside ? 1f : 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            entryMarker.localScale = new Vector3(pulse, 1f, pulse);
            if (near) entryKeyCap.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.07f * (inside ? 1.6f : 1f));

            if (!inside || HarborPlayer.InputBlocked) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || !keys.eKey.wasPressedThisFrame) return;

            entryPrompt.SetActive(false);
            entryMarker.gameObject.SetActive(false);
            player.Ride();
            player.Striding = false;
            sounds.PlayDive(entry.position);
            effects.Splash(entry.position, 16);
            diveSound.Deep = false;
            diveSound.Active = true;
            phase = Phase.GoingDown;
        }

        // Ekran kararır; kararınca sahne değişir; sonra yeniden açılır.
        private void Transition(bool down)
        {
            float step = Time.deltaTime / FadeSeconds;
            bool dark = fadeAlpha >= 1f;
            bool switched = down ? underwater : !underwater;
            if (!switched)
            {
                fadeAlpha = Mathf.MoveTowards(fadeAlpha, 1f, step);
                fade.alpha = fadeAlpha;
                if (fadeAlpha < 1f) return;
                if (down) Begin();
                else End();
                return;
            }

            fadeAlpha = Mathf.MoveTowards(fadeAlpha, 0f, step * 0.8f);
            fade.alpha = fadeAlpha;
            if (dark || fadeAlpha > 0f) return;
            phase = down ? Phase.Diving : Phase.Surface;
        }

        private void Begin()
        {
            zone.gameObject.SetActive(true);
            // Kayalar tektir: hangi bölgeye inildiyse onunkiler yüklenir.
            var worldCenters = new Vector3[rockCenters.Length];
            for (int i = 0; i < worldCenters.Length; i++) worldCenters[i] = zone.TransformPoint(rockCenters[i]);
            DiveRocks.Set(worldCenters, rockRadii);
            // Kıyıda deniz tabanı duvar gibi yükselir; balıklar dalıcının sınırının biraz içinde kalır.
            DiveFish.SetBasin(zone.position, radius - 4f);
            DiveFish.Lit = true;
            Transform model = player.Model;
            modelParent = model.parent;
            modelPosition = model.localPosition;
            modelRotation = model.localRotation;
            modelScale = model.localScale;
            model.SetParent(diver, false);
            // Dalıcı oyuncudan küçüktür: balıklar yanında devasa kalmasın. Gövdenin ortası dalıcının merkezidir.
            model.localScale = Vector3.one * DiverScale;
            model.localPosition = new Vector3(0f, -0.58f * DiverScale, 0f);
            model.localRotation = Quaternion.identity;

            // Sırttaki sepet ve el eşyaları (olta) suya inmez.
            hidden.Clear();
            foreach (MeshRenderer item in model.GetComponentsInChildren<MeshRenderer>(true))
                if (item.enabled)
                {
                    item.enabled = false;
                    hidden.Add(item);
                }

            outfit.Wear(true);

            fogMode = RenderSettings.fogMode;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
            fogOn = RenderSettings.fog;
            underwater = true;

            diver.position = start.position;
            yaw = 0f;
            tilt = 5f;
            velocity = Vector3.zero;
            diver.rotation = Quaternion.Euler(tilt, yaw, 0f);
            look.Begin(yaw, cameraPitch, diver.position, cameraDistance);
            DiveFish.Diver = diver;
            DiveFish.DiverSpeed = 0f;
            holding = false;
            held = 0f;
            SurfaceBar(0f);
            shots = 0;
            harpoon.Clear();
            harpoon.Reload = shop.DiverReload;
            DiveFish.Stealth = shop.DiverSpook;
            controls.SetActive(true);
            bubbleIn = ReadyBubbles;
            plankton.Clear();
            plankton.Play();
            diveSound.Burst();
            hud.Toast("Move the mouse to look around and W swims where you look. Click to throw your harpoon", 7f);
            Look();
            Follow(0f);
        }

        private void End()
        {
            Transform model = player.Model;
            model.SetParent(modelParent, false);
            model.localPosition = modelPosition;
            model.localRotation = modelRotation;
            model.localScale = modelScale;
            foreach (Renderer item in hidden) if (item != null) item.enabled = true;
            hidden.Clear();
            outfit.Wear(false);
            player.Striding = false;
            player.Dismount(entry.position);
            RestoreScene();
            underwater = false;
            zone.gameObject.SetActive(false);
            DiveFish.Diver = null;
            DiveFish.Stealth = 1f;
            DiveFish.SetBasin(Vector3.zero, 0f);
            diveSound.Active = false;
            look.End();
            cameraRig.Release();
            controls.SetActive(false);
            healthBar.SetActive(false);
            barFish = null;
            harpoon.Clear();
            exitPrompt.SetActive(false);
        }

        private void RestoreScene()
        {
            RenderSettings.fog = fogOn;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        // ---------------------------------------------------------------- Yüzme

        private void Swim(float deltaTime)
        {
            deltaTime = Mathf.Min(deltaTime, 0.05f);
            bool aiming = look.Turn(HarborPlayer.InputBlocked);
            Vector3 want = Vector3.zero;
            Keyboard keys = Keyboard.current;
            if (keys != null && !HarborPlayer.InputBlocked)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) want.z += 1f;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) want.z -= 1f;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) want.x += 1f;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) want.x -= 1f;
                if (keys.spaceKey.isPressed) want.y += 1f;
                if (keys.leftShiftKey.isPressed || keys.leftCtrlKey.isPressed || keys.cKey.isPressed) want.y -= 1f;
            }

            // İleri-geri bakılan yöne (yukarı-aşağı dahil), yanlar yataydır.
            Quaternion heading = Quaternion.Euler(0f, look.Yaw, 0f);
            Vector3 along = look.Rotation * new Vector3(0f, 0f, want.z) + heading * new Vector3(want.x, 0f, 0f);
            float fastest = swimSpeed * shop.DiverSpeed;
            Vector3 goal = Vector3.ClampMagnitude(along, 1f) * fastest + Vector3.up * (want.y * fastest * 0.7f);
            // Su yumuşak karşılık verir: hızlanma ve durma ağırdır.
            float response = goal.sqrMagnitude > 0.01f ? 3.6f : 2.2f;
            velocity = Vector3.Lerp(velocity, goal, 1f - Mathf.Exp(-response * deltaTime));
            Vector3 position = diver.position + velocity * deltaTime;

            // Kayalar katıdır: içinden geçilmez, üstünden ve yanından kayılır.
            if (DiveRocks.Push(ref position, DiverReach, out Vector3 rockNormal))
            {
                float into = Vector3.Dot(velocity, rockNormal);
                if (into < 0f) velocity -= rockNormal * into;
            }

            // Sınır: görünmez duvar yok; dışa doğru giderken yavaşça içeri itilir.
            Vector3 flat = position - zone.position;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (distance > radius)
            {
                Vector3 inward = -flat / distance;
                position += inward * (distance - radius) * Mathf.Min(1f, deltaTime * 2.5f);
                if (distance > radius + 3f) hud.Toast("The open water is too deep to go further", 1.5f);
            }

            float top = SurfaceY - 0.9f;
            float floor = FloorAt(position) + 1.0f;
            position.y = Mathf.Clamp(position.y, floor, Mathf.Max(floor, top));
            diver.position = position;

            float speed = velocity.magnitude;
            DiveFish.DiverSpeed = speed;
            // Gövde hep bakılan yöne döner; ileri (ya da yukarı-aşağı) giderken yüzüstü, geri, yana ve dururken dik süzülür.
            yaw = Mathf.MoveTowardsAngle(yaw, look.Yaw, 360f * deltaTime);
            float ahead = Vector3.Dot(velocity, heading * Vector3.forward);
            float elevation = Mathf.Atan2(velocity.y, Mathf.Max(0.01f, ahead)) * Mathf.Rad2Deg;
            float swim = ahead < -0.5f ? 0f : Mathf.Clamp01(Mathf.Max(ahead, Mathf.Abs(velocity.y)) / 2.2f);
            float tiltGoal = Mathf.Lerp(6f, Mathf.Clamp(90f - elevation, 12f, 150f), swim);
            tilt = Mathf.Lerp(tilt, tiltGoal, 1f - Mathf.Exp(-5f * deltaTime));
            float bob = Mathf.Sin(Time.time * 1.6f) * 0.06f * (1f - swim);
            diver.rotation = Quaternion.Euler(tilt, yaw, 0f);
            diver.position += Vector3.up * bob * deltaTime;
            diveSound.Swim(speed);

            Bubbles(deltaTime, speed);
            Hunt(deltaTime, aiming);
            Exit();
            HoldToSurface(deltaTime);
        }

        // Altına bakar: taban yoksa çok derin sayılır.
        private float FloorAt(Vector3 at)
        {
            Vector3 origin = new Vector3(at.x, SurfaceY + 4f, at.z);
            return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : SurfaceY - 40f;
        }

        private void Bubbles(float deltaTime, float speed)
        {
            bubbleIn -= deltaTime * (1f + speed * 0.2f);
            if (bubbleIn > 0f) return;
            bubbleIn = Random.Range(3.5f, 6f);
            bubbles.transform.position = diver.position + diver.up * 0.6f + diver.forward * 0.3f;
            bubbles.Emit(Random.Range(5, 9));
        }

        // ---------------------------------------------------------------- Zıpkın

        private void Hunt(float deltaTime, bool aiming)
        {
            harpoon.Tick(deltaTime, diver.position, muzzle, aiming, WantsSpearing);
            crosshair.localScale = Vector3.one * (harpoon.Locked ? 1.8f : 1f);
        }

        // Yalnızca günlükte henüz bulunmamış türler vurulabilir; bildik balıklar rahat yüzer.
        private bool WantsSpearing(DiveFish fish) => fish.Species >= 0 && (!journal.IsDiscovered(fish.Species) || orders.Wants(fish.Species));

        private void OnFired(Vector3 at)
        {
            shots++;
            aimUntil = Time.time + AimHoldTime;
            diveSound.Shoot();
            bubbles.transform.position = at + diver.forward * 0.4f;
            bubbles.Emit(Random.Range(6, 10));
            if (shots == 4 && !tipTold)
            {
                tipTold = true;
                hud.Toast("Tip: swim slowly and stay quiet, fish spook less. Aim just ahead of them", 6f);
            }
        }

        private void OnMissed(Vector3 at)
        {
            diveSound.Miss();
            bubbles.transform.position = at;
            bubbles.Emit(Random.Range(3, 6));
            DiveFish.Alarm(at);
        }

        private void OnHit(DiveFish fish)
        {
            int found = fish.Species;
            Vector3 at = fish.transform.position;
            if (found < 0) return;
            diveSound.Strike();
            bubbles.transform.position = at;
            bubbles.Emit(10);
            DiveFish.Alarm(at, fish);

            if (!fish.Damage(shop.DiverDamage))
            {
                // Hâlâ ayakta: canı kısa süre üstünde görünür, balık daha da ürker.
                barFish = fish;
                barUntil = Time.time + 3f;
                effects.Sparkle(at, 8);
                return;
            }

            barFish = null;
            fish.Catch(28f);
            bool known = journal.IsDiscovered(found);
            harbor.FoundSpecial((SpeciesId)found, at);
            diveSound.Discovered();
            effects.Sparkle(at, 30);
            bubbles.Emit(14);
            if (known)
            {
                // Bulunmuş tür yalnız sipariş için vurulur.
                hud.Toast(orders.Record(found) ?? $"Caught: {FishSpecies.NameOf(found)}!", 4f);
                return;
            }

            string tank = aquarium.OpenTankFor(found);
            hud.Toast(tank != null
                ? $"Caught: {FishSpecies.NameOf(found)}! It moves into the {tank}. Claim your reward in the journal (J)"
                : $"Discovered: {FishSpecies.NameOf(found)}! Open the journal (J) to claim your reward", 5f);
        }

        // Vurulan balığın üstündeki can çubuğu.
        private void ShowHealth()
        {
            bool show = barFish != null && !barFish.Hidden && Time.time < barUntil;
            healthBar.SetActive(show);
            if (!show) return;
            healthBar.transform.position = barFish.transform.position + Vector3.up * (barFish.HitRadius + 0.9f);
            healthFill.sizeDelta = new Vector2(Mathf.Max(6f, 140f * barFish.HealthFraction), healthFill.sizeDelta.y);
        }

        // ---------------------------------------------------------------- Tabanca tutma

        // Model uzayında tutuşlar. Dururken iki el göğüste çapraz (sağ el kabzada, sol el ön tutamakta), nişan alırken
        // tüfek ileri kalkar, yüzerken tek el ileri uzanır ve zıpkın düz ileri bakar; sol kol vücudun yanında kalır.
        private static readonly Vector3 ReadyGrip = new Vector3(0.15f, 0.74f, 0.20f);
        private static readonly Vector3 ReadyAxis = new Vector3(-0.62f, -0.12f, 0.78f);
        private static readonly Vector3 AimGrip = new Vector3(0.22f, 0.76f, 0.22f);
        private static readonly Vector3 SwimGrip = new Vector3(0.14f, 1.52f, 0.10f);
        private static readonly Vector3 SwimAxis = new Vector3(0f, 1f, 0.05f);
        private static readonly Vector3 SwimLeft = new Vector3(-0.25f, 0.42f, -0.06f);
        private const float AimHoldTime = 2.5f;
        private const float AimCone = 65f;

        // Fare oynayınca ya da ateş edince tüfek imlece döner; bir süre sonra yine göğse iner.
        private void HoldGun(float deltaTime)
        {
            Transform model = player.Model;
            float swimming = Mathf.Clamp01((tilt - 20f) / 50f);

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4f) aimUntil = Time.time + AimHoldTime;
            aimWeight = Mathf.MoveTowards(aimWeight, Time.time < aimUntil ? 1f : 0f, 4f * deltaTime);

            // Dururken hedef eksen: göğüs hâli ile imlecin gösterdiği yön arasında (imleç gövdeye göre sınırlı bir koni içinde kalır).
            Vector3 standGrip = Vector3.Lerp(ReadyGrip, AimGrip, aimWeight);
            Vector3 gripWorld = model.TransformPoint(Vector3.Lerp(standGrip, SwimGrip, swimming));
            Vector3 toAim = model.InverseTransformDirection(harpoon.AimPoint - gripWorld);
            if (toAim.sqrMagnitude < 0.01f) toAim = Vector3.forward;
            Vector3 aimAxis = Vector3.RotateTowards(Vector3.forward, toAim.normalized, AimCone * Mathf.Deg2Rad, 0f);
            Vector3 standAxis = Vector3.Slerp(ReadyAxis.normalized, aimAxis, aimWeight);
            Vector3 goalAxis = Vector3.Slerp(standAxis, SwimAxis.normalized, swimming);
            gunAxis = Vector3.Slerp(gunAxis, goalAxis, 1f - Mathf.Exp(-14f * deltaTime)).normalized;

            float leftAlong = Mathf.Lerp(0.40f, 0.13f, aimWeight);
            Vector3 gripLocal = model.InverseTransformPoint(gripWorld);
            Vector3 leftLocal = Vector3.Lerp(gripLocal + gunAxis * leftAlong, SwimLeft, swimming);
            Vector3 poleRight = Vector3.Lerp(new Vector3(0.8f, -0.6f, -0.35f), new Vector3(0.8f, 0f, -0.6f), swimming);
            Vector3 poleLeft = Vector3.Lerp(Vector3.Lerp(new Vector3(-0.8f, -0.6f, -0.35f), new Vector3(-0.3f, -0.8f, -0.5f), aimWeight),
                new Vector3(-0.8f, -0.1f, -0.5f), swimming);

            Reach(upperArmRight, lowerArmRight, handRight, gripWorld, poleRight);
            Reach(upperArmLeft, lowerArmLeft, handLeft, model.TransformPoint(leftLocal), poleLeft);

            Vector3 axisWorld = model.TransformDirection(gunAxis);
            Vector3 side = Vector3.ProjectOnPlane(model.forward, axisWorld);
            if (side.sqrMagnitude < 0.0001f) side = Vector3.ProjectOnPlane(model.right, axisWorld);
            gun.SetPositionAndRotation(handRight.position, Quaternion.LookRotation(side.normalized, axisWorld));
        }

        // İki kemikli kol: dirsek pole yönüne bükülür (model uzayında), el hedefe gider.
        private void Reach(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 poleLocal)
        {
            float first = Vector3.Distance(upper.position, lower.position);
            float second = Vector3.Distance(lower.position, hand.position);
            Vector3 toward = target - upper.position;
            float distance = Mathf.Clamp(toward.magnitude, Mathf.Abs(first - second) + 0.01f, first + second - 0.01f);
            toward.Normalize();
            float along = (first * first - second * second + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 pole = player.Model.TransformDirection(poleLocal);
            Vector3 bend = Vector3.ProjectOnPlane(pole, toward).normalized;

            Turn(upper, lower, toward * along + bend * aside);
            Turn(lower, hand, target - lower.position);
        }

        private static void Turn(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f) return;
            bone.rotation = Quaternion.FromToRotation(current.normalized, direction.normalized) * bone.rotation;
        }

        // ---------------------------------------------------------------- Çıkış

        // E her yerden basılı tutulunca yüzeye çıkılır; iskelede basılan E sayılmaz (basış dipteyken başlamalı).
        private void HoldToSurface(float deltaTime)
        {
            if (phase != Phase.Diving) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || HarborPlayer.InputBlocked || !keys.eKey.isPressed) holding = false;
            else if (keys.eKey.wasPressedThisFrame) holding = true;

            held = holding ? held + deltaTime : 0f;
            SurfaceBar(held / SurfaceHold);
            if (held < SurfaceHold) return;
            holding = false;
            held = 0f;
            SurfaceBar(0f);
            exitPrompt.SetActive(false);
            sounds.PlayDive(entry.position);
            phase = Phase.ComingUp;
        }

        private void SurfaceBar(float amount)
        {
            surfaceFill.sizeDelta = new Vector2(SurfaceBarWidth * Mathf.Clamp01(amount), surfaceFill.sizeDelta.y);
        }

        private void Exit()
        {
            Vector3 offset = diver.position - exit.position;
            offset.y = 0f;
            bool near = offset.sqrMagnitude <= PromptReach * PromptReach && diver.position.y > SurfaceY - 4.2f;
            bool inside = offset.sqrMagnitude <= RingRadius * RingRadius * 2.2f && diver.position.y > SurfaceY - 3.6f;
            exitPrompt.SetActive(near);
            if (near) exitKeyCap.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.07f * (inside ? 1.6f : 1f));

            if (!inside || HarborPlayer.InputBlocked) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || !keys.eKey.wasPressedThisFrame) return;

            exitPrompt.SetActive(false);
            sounds.PlayDive(entry.position);
            phase = Phase.ComingUp;
        }

        // ---------------------------------------------------------------- Görünüm

        // Sis, renkler ve ışık derinliğe göre değişir; kameranın arka planı sisin rengidir.
        private void Look()
        {
            float depth = Mathf.InverseLerp(SurfaceY - 1f, SurfaceY - 20f, diver.position.y);
            float night = cycle != null ? cycle.Night : 0f;
            DiveFish.Night = night;
            float dim = 1f - 0.5f * night;
            Color water = Color.Lerp(Shallow, Deep, depth) * dim;
            water.a = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = water;
            RenderSettings.fogStartDistance = Mathf.Lerp(5f, 2f, depth);
            RenderSettings.fogEndDistance = Mathf.Lerp(64f, 38f, depth);
            view.backgroundColor = water;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.40f, 0.78f, 0.88f), new Color(0.10f, 0.28f, 0.46f), depth) * dim;
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.22f, 0.55f, 0.66f), new Color(0.06f, 0.20f, 0.36f), depth) * dim;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.12f, 0.30f, 0.34f), new Color(0.03f, 0.10f, 0.20f), depth) * dim;

            if (sun != null)
            {
                sun.color = Color.Lerp(new Color(0.80f, 1f, 0.95f), new Color(0.35f, 0.65f, 0.95f), depth);
                sun.intensity = Mathf.Lerp(1.15f, 0.35f, depth) * dim;
                sun.transform.rotation = Quaternion.Euler(72f, 28f, 0f);
            }

            plankton.transform.position = diver.position;
        }

        private void Follow(float deltaTime) => look.Place(cameraRig, diver.position, CameraHeight, cameraDistance, SurfaceY, deltaTime);
    }
}
