using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>
    /// Denizaltıyla derin denize iniş. Denizaltı iskelesinin ucundaki halkada E'ye basınca ekran kararır ve oyuncu karanlık
    /// derin bölgeye geçer: fare bakışı döndürür, kamera arkadan izler; W baktığı yöne gider, S geri, A/D yan, Space yukarı,
    /// Shift aşağı. Denizaltının burnu ve farı bakılan yöne döner, sol tık ekranın ortasına zıpkın atar, F farı açıp kapatır. Bölge kuzeye doğru üç katman derinleşir; her yerden E basılı tutularak
    /// yüzeye çıkılır. Balıklar yalnız far ışığında seçilir; fener balığı karanlıkta yalnız fenerinden belli olur. Hasar,
    /// yakıt ya da oksijen yoktur.
    /// </summary>
    [DefaultExecutionOrder(190)]
    public sealed class SubZone : MonoBehaviour
    {
        private enum Phase
        {
            Surface,
            GoingDown,
            Diving,
            ComingUp
        }

        private const float RingRadius = 1.0f;
        private const float PromptReach = 2.6f;
        private const float FadeSeconds = 0.8f;
        // Denizaltının kayaya en çok yaklaşabileceği mesafe (m).
        private const float CraftReach = 1.5f;
        private const float SurfaceHold = 1.2f;
        private const float SurfaceBarWidth = 286f;
        // Kamera denizaltının bu kadar üstüne bakar; nişan böylece teknenin üstünde kalır.
        private const float CameraHeight = 2.8f;

        // Katmanların su rengi: alacakaranlık, gece yarısı, dip.
        private static readonly Color Twilight = new Color(0.022f, 0.115f, 0.205f);
        private static readonly Color Midnight = new Color(0.006f, 0.032f, 0.068f);
        private static readonly Color Abyss = new Color(0.002f, 0.012f, 0.028f);
        private static readonly string[] LayerNames = { "Twilight Zone", "Midnight Zone", "The Abyss" };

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
        [SerializeField] private Light sun;
        [SerializeField] private DiveSound diveSound;
        [Header("İskele")]
        [SerializeField] private Transform entry;
        [SerializeField] private Transform entryMarker;
        [SerializeField] private GameObject entryPrompt;
        [SerializeField] private RectTransform entryKeyCap;
        [Header("Derin bölge")]
        [Tooltip("Derin bölgenin kökü; yüzeyin yüksekliği buranın y değeridir.")]
        [SerializeField] private Transform zone;
        [SerializeField] private Transform craft;
        [Tooltip("Oyuncunun modeli denizaltıda buraya oturur.")]
        [SerializeField] private Transform seat;
        [SerializeField] private Transform start;
        [SerializeField] private Transform exit;
        [SerializeField] private GameObject exitPrompt;
        [SerializeField] private RectTransform exitKeyCap;
        [SerializeField] private ParticleSystem snow;
        [SerializeField] private ParticleSystem bubbles;
        [SerializeField] private Transform propeller;
        [Tooltip("Gezilebilen alan (bölgenin yerel x ve z'sinde en az ve en çok).")]
        [SerializeField] private Vector2 areaMin = new Vector2(-106f, -206f);
        [SerializeField] private Vector2 areaMax = new Vector2(106f, 216f);
        [SerializeField, Min(0.5f)] private float driveSpeed = 12f;
        [SerializeField] private float cameraDistance = 10f;
        [SerializeField] private float cameraPitch = 10f;
        [Header("Far")]
        [SerializeField] private Light headlight;
        [Tooltip("Işık huzmeleri ve haleler.")]
        [SerializeField] private GameObject glare;
        [SerializeField] private Renderer lamps;
        [SerializeField] private Material lampOn;
        [SerializeField] private Material lampOff;
        [Header("Zıpkın")]
        [SerializeField] private Harpoon harpoon;
        [Tooltip("Zıpkının gücü, motor, far ve sonar buradan okunur.")]
        [SerializeField] private DiveShop shop;
        [Header("Sonar")]
        [SerializeField] private GameObject sonar;
        [SerializeField] private RectTransform sonarArrow;
        [SerializeField] private TMP_Text sonarText;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GameObject controls;
        [Tooltip("Ekranın ortasındaki nişan noktası.")]
        [SerializeField] private RectTransform crosshair;
        [Tooltip("Ekranın altındaki derinlik ve yön yazısı.")]
        [SerializeField] private TMP_Text readout;
        [Tooltip("E basılı tutulurken dolan şerit.")]
        [SerializeField] private RectTransform surfaceFill;
        [Header("Pilot")]
        [SerializeField] private Transform upperArmRight;
        [SerializeField] private Transform lowerArmRight;
        [SerializeField] private Transform wristRight;
        [SerializeField] private Transform upperArmLeft;
        [SerializeField] private Transform lowerArmLeft;
        [SerializeField] private Transform wristLeft;
        [Header("Balık ve ekran")]
        [SerializeField] private GameObject healthBar;
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private CanvasGroup fade;
        [Header("Kayalar")]
        [SerializeField] private Vector3[] rockCenters = new Vector3[0];
        [SerializeField] private Vector3[] rockRadii = new Vector3[0];

        private Phase phase = Phase.Surface;
        private float fadeAlpha;
        private bool underwater;
        private bool lit = true;
        private Vector3 velocity;
        private float yaw;
        private float pitch;
        private ChaseLook look;
        private float bubbleIn;
        private float spin;
        private float baseRange, baseAngle, baseInner, basePower;
        private bool readySeen;
        private bool readyTold;
        private bool lureTold;
        private DiveFish barFish;
        private float barUntil;
        private bool holding;
        private float held;
        private int layer;
        private int shownDepth = -1;
        private int shownHeading = -1;
        private static readonly string[] Headings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        // Binmeden önceki durum.
        private Transform modelParent;
        private Vector3 modelPosition;
        private Quaternion modelRotation;
        private Vector3 modelScale;
        private readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
        private FogMode fogMode;
        private float fogDensity;
        private float fogStart;
        private float fogEnd;
        private bool fogOn;

        private float SurfaceY => zone.position.y;

        /// <summary>Oyuncu şu an derin denizde mi (ya da geçiş yapıyor mu).</summary>
        public bool Diving => phase != Phase.Surface;

        /// <summary>Derin denizde üstteki görev satırında yazan şey.</summary>
        public string Goal
        {
            get
            {
                string wanted = orders.Wanted(true);
                if (wanted.Length > 0) return $"Mission: catch {wanted}";
                if (orders.Ready) return "Mission complete! Surface and claim it at the Dive Missions board";

                bool lurking = false;
                foreach (DiveFish fish in DiveFish.All)
                {
                    if (fish.Species < 0 || journal.IsDiscovered(fish.Species)) continue;
                    if (fish.Lurker) lurking = true;
                    else return lit ? "Search the dark with your headlight" : "Press F to turn the headlight on";
                }

                if (lurking) return lit ? "Press F to switch the headlight off and look for a glow" : "Get close to the glow, then press F and shoot fast";
                return "You found every fish in the deep! Go up to the ring to surface";
            }
        }

        private void Awake()
        {
            look = new ChaseLook(FloorAt);
            baseRange = headlight.range;
            baseAngle = headlight.spotAngle;
            baseInner = headlight.innerSpotAngle;
            basePower = headlight.intensity;
            sonar.SetActive(false);
            zone.gameObject.SetActive(false);
            entryMarker.gameObject.SetActive(false);
            entryPrompt.SetActive(false);
            exitPrompt.SetActive(false);
            controls.SetActive(false);
            healthBar.SetActive(false);
            harpoon.Hit += OnHit;
            harpoon.Fired += OnFired;
            harpoon.Missed += OnMissed;
        }

        private void OnDisable()
        {
            if (!underwater) return;
            look.End();
            DiveFish.Diver = null;
            DiveFish.Lit = true;
            diveSound.Active = false;
            sounds.Surface = 1f;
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
                    Drive(Time.deltaTime);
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
            Pose();
            ShowHealth();
            ShowSonar();
        }

        // ---------------------------------------------------------------- İskele

        private void AtPier()
        {
            bool open = aquarium.SubReady;
            if (!readySeen)
            {
                // Kayıttan hazır gelen denizaltı için "hazır" duyurusu yapılmaz.
                if (Time.timeSinceLevelLoad < 1.5f) return;
                readySeen = true;
                readyTold = open;
            }
            else if (open && !readyTold)
            {
                readyTold = true;
                hud.Toast("Your submarine is ready! Step into the ring at the end of its pier and press E", 7f);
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
            diveSound.Deep = true;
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
            var worldCenters = new Vector3[rockCenters.Length];
            for (int i = 0; i < worldCenters.Length; i++) worldCenters[i] = zone.TransformPoint(rockCenters[i]);
            DiveRocks.Set(worldCenters, rockRadii);
            DiveFish.SetBasin(Vector3.zero, 0f);

            Transform model = player.Model;
            modelParent = model.parent;
            modelPosition = model.localPosition;
            modelRotation = model.localRotation;
            modelScale = model.localScale;
            model.SetParent(seat, false);
            model.localScale = Vector3.one;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;

            // Sırttaki sepet, olta ve bacaklar gövdenin içinde kalır: gizlenir.
            hidden.Clear();
            foreach (Renderer item in model.GetComponentsInChildren<Renderer>(true))
                if (item.enabled && (item is MeshRenderer || item.name.StartsWith("Rogue_Leg")))
                {
                    item.enabled = false;
                    hidden.Add(item);
                }

            fogMode = RenderSettings.fogMode;
            fogDensity = RenderSettings.fogDensity;
            fogStart = RenderSettings.fogStartDistance;
            fogEnd = RenderSettings.fogEndDistance;
            fogOn = RenderSettings.fog;
            underwater = true;

            craft.position = start.position;
            yaw = 0f;
            pitch = 8f;
            velocity = Vector3.zero;
            craft.rotation = Quaternion.Euler(pitch, yaw, 0f);
            look.Begin(yaw, cameraPitch, craft.position, cameraDistance);
            holding = false;
            held = 0f;
            layer = 0;
            SurfaceBar(0f);
            DiveFish.Diver = craft;
            DiveFish.DiverSpeed = 0f;
            DiveFish.Night = 0f;
            SetHeadlight(true);
            FitHeadlight();
            harpoon.Clear();
            harpoon.Reload = Harpoon.BaseReload;
            DiveFish.Stealth = 1f;
            controls.SetActive(true);
            bubbleIn = 2f;
            snow.Clear();
            snow.Play();
            diveSound.Burst();
            hud.Toast("Move the mouse to look around and W goes where you look. Click to fire the harpoon", 7f);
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
            player.Striding = false;
            player.Dismount(entry.position);
            RestoreScene();
            underwater = false;
            zone.gameObject.SetActive(false);
            DiveFish.Diver = null;
            DiveFish.Lit = true;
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
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        // ---------------------------------------------------------------- Sürüş

        private void Drive(float deltaTime)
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
                if (keys.fKey.wasPressedThisFrame)
                {
                    SetHeadlight(!lit);
                    sounds.PlayKnock(craft.position, lit ? 1.8f : 1.4f);
                }
            }

            // İleri-geri bakılan yöne (yukarı-aşağı dahil), yanlar yataydır.
            Vector3 along = look.Rotation * new Vector3(0f, 0f, want.z) + Quaternion.Euler(0f, look.Yaw, 0f) * new Vector3(want.x, 0f, 0f);
            float fastest = driveSpeed * shop.SubSpeed;
            Vector3 goal = Vector3.ClampMagnitude(along, 1f) * fastest + Vector3.up * (want.y * fastest * 0.65f);
            // Denizaltı ağırdır: yavaş hızlanır, süzülerek durur.
            float response = goal.sqrMagnitude > 0.01f ? 2.6f : 2.4f;
            velocity = Vector3.Lerp(velocity, goal, 1f - Mathf.Exp(-response * deltaTime));
            Vector3 position = craft.position + velocity * deltaTime;

            if (DiveRocks.Push(ref position, CraftReach, out Vector3 rockNormal))
            {
                float into = Vector3.Dot(velocity, rockNormal);
                if (into < 0f) velocity -= rockNormal * into;
            }

            // Kanyon duvarları: görünmez sınıra dayanınca yumuşakça geri itilir.
            Vector3 local = position - zone.position;
            Vector3 inside = new Vector3(Mathf.Clamp(local.x, areaMin.x, areaMax.x), local.y, Mathf.Clamp(local.z, areaMin.y, areaMax.y));
            position += (inside - local) * Mathf.Min(1f, deltaTime * 6f);

            float floor = FloorAt(position) + 1.8f;
            if (floor - position.y > 0.6f)
            {
                // Uçuruma dayandı: yüzüne çarpıp fırlamaz, yavaşlayarak tırmanır.
                position.x = Mathf.Lerp(craft.position.x, position.x, 0.35f);
                position.z = Mathf.Lerp(craft.position.z, position.z, 0.35f);
                position.y += Mathf.Min(floor - position.y, 15f * deltaTime);
            }
            else position.y = Mathf.Max(position.y, floor);

            position.y = Mathf.Min(position.y, SurfaceY - 1.8f);
            craft.position = position;

            float speed = velocity.magnitude;
            DiveFish.DiverSpeed = speed;
            harpoon.Tick(deltaTime, craft.position, muzzle, aiming, WantsSpearing);
            crosshair.localScale = Vector3.one * (harpoon.Locked ? 1.8f : 1f);
            Steer(deltaTime, speed);
            Layer();
            Readout();
            Exit();
            HoldToSurface(deltaTime);
        }

        // Dünya küçük tutulur ama gösterilen derinlik gerçek denizlere yakındır: sahne metresi DepthScale kat gösterilir (10 m'ye yuvarlanır).
        private const float DepthScale = 8f;

        // Derinlik ve bakılan yön. Yalnız değişince yazılır.
        private void Readout()
        {
            int depth = Mathf.RoundToInt((SurfaceY - craft.position.y) * DepthScale / 10f) * 10;
            int heading = Mathf.RoundToInt(look.Yaw / 45f) % 8;
            if (depth == shownDepth && heading == shownHeading) return;
            shownDepth = depth;
            shownHeading = heading;
            readout.text = $"Depth {depth} m    Facing {Headings[heading]}";
        }

        // Yeni katmana inince adı bir kez yazılır.
        private void Layer()
        {
            float depth = SurfaceY - craft.position.y;
            int now = depth < 62f ? 0 : depth < 118f ? 1 : 2;
            if (now == layer) return;
            if (now > layer) hud.Toast(LayerNames[now], 2.5f);
            layer = now;
        }

        // E her yerden basılı tutulunca yüzeye çıkılır; iskelede basılan E sayılmaz (basış dipteyken başlamalı).
        private void HoldToSurface(float deltaTime)
        {
            if (phase != Phase.Diving) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || HarborPlayer.InputBlocked || !keys.eKey.isPressed) holding = false;
            else if (keys.eKey.wasPressedThisFrame) holding = true;

            held = holding ? held + deltaTime : 0f;
            SurfaceBar(held / SurfaceHold);
            if (held >= SurfaceHold) Ascend();
        }

        private void SurfaceBar(float amount)
        {
            surfaceFill.sizeDelta = new Vector2(SurfaceBarWidth * Mathf.Clamp01(amount), surfaceFill.sizeDelta.y);
        }

        private void Ascend()
        {
            holding = false;
            held = 0f;
            exitPrompt.SetActive(false);
            sounds.PlayDive(entry.position);
            phase = Phase.ComingUp;
        }

        // Burun (ve far) bakılan yöne döner; denizaltı ağır olduğundan biraz geriden gelir.
        private void Steer(float deltaTime, float speed)
        {
            float ease = 1f - Mathf.Exp(-4f * deltaTime);
            yaw = Mathf.LerpAngle(yaw, look.Yaw, ease);
            pitch = Mathf.LerpAngle(pitch, Mathf.Clamp(look.Pitch, -40f, 40f), ease);
            float sideways = Vector3.Dot(velocity, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
            craft.rotation = Quaternion.Euler(pitch, yaw, -sideways * 1.8f);

            float drive = Mathf.Clamp01(speed / (driveSpeed * shop.SubSpeed));
            spin = Mathf.Repeat(spin + Mathf.Lerp(90f, 900f, drive) * deltaTime, 360f);
            propeller.localRotation = Quaternion.Euler(0f, 0f, spin);

            bubbleIn -= deltaTime * (1f + drive * 9f);
            if (bubbleIn > 0f) return;
            bubbleIn = 1.2f;
            bubbles.transform.position = propeller.position - craft.forward * 0.3f;
            bubbles.Emit(2 + Mathf.RoundToInt(drive * 3f));
        }

        // Far yükseltmesi: daha uzağa, daha geniş.
        private void FitHeadlight()
        {
            headlight.range = baseRange * shop.LampReach;
            headlight.spotAngle = baseAngle + shop.LampWiden;
            headlight.innerSpotAngle = baseInner + shop.LampWiden * 0.5f;
            headlight.intensity = basePower * shop.LampStrength;
        }

        // Sonar: aranan en yakın balığın yönünü (bakışa göre) ve uzaklığını gösterir. Fener balığı gibi saklananları göstermez.
        private void ShowSonar()
        {
            DiveFish pick = null;
            float best = float.MaxValue;
            if (shop.HasSonar && !journal.IsOpen)
                foreach (DiveFish fish in DiveFish.All)
                {
                    if (fish.Species < 0 || fish.Hidden || fish.Lurker) continue;
                    if (journal.IsDiscovered(fish.Species) && !orders.Wants(fish.Species)) continue;
                    float away = (fish.transform.position - craft.position).sqrMagnitude;
                    if (away >= best) continue;
                    best = away;
                    pick = fish;
                }

            sonar.SetActive(pick != null);
            if (pick == null) return;
            Vector3 to = pick.transform.position - craft.position;
            float bearing = Mathf.DeltaAngle(look.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            sonarArrow.localRotation = Quaternion.Euler(0f, 0f, -bearing);
            string height = to.y > 6f ? "above" : to.y < -6f ? "below" : "level";
            sonarText.text = $"SONAR  {Mathf.RoundToInt(to.magnitude)} m  {height}";
        }

        private void SetHeadlight(bool on)
        {
            lit = on;
            DiveFish.Lit = on;
            headlight.enabled = on;
            glare.SetActive(on);
            lamps.sharedMaterial = on ? lampOn : lampOff;
        }

        private float FloorAt(Vector3 at)
        {
            Vector3 origin = new Vector3(at.x, SurfaceY + 4f, at.z);
            return Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 260f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : SurfaceY - 200f;
        }

        // ---------------------------------------------------------------- Zıpkın

        // Karanlıkta görünmeyen balığa nişan alınamaz.
        private bool WantsSpearing(DiveFish fish) => lit && fish.Species >= 0 && (!journal.IsDiscovered(fish.Species) || orders.Wants(fish.Species));

        private void OnFired(Vector3 at)
        {
            diveSound.Shoot();
            bubbles.transform.position = at;
            bubbles.Emit(Random.Range(5, 9));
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

            if (!fish.Damage(shop.SubDamage))
            {
                barFish = fish;
                barUntil = Time.time + 3f;
                effects.Sparkle(at, 8);
                return;
            }

            barFish = null;
            fish.Catch(45f);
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

        private void ShowHealth()
        {
            bool show = barFish != null && !barFish.Hidden && lit && Time.time < barUntil;
            healthBar.SetActive(show);
            if (!show) return;
            healthBar.transform.position = barFish.transform.position + Vector3.up * (barFish.HitRadius + 0.9f);
            healthFill.sizeDelta = new Vector2(Mathf.Max(6f, 140f * barFish.HealthFraction), healthFill.sizeDelta.y);
        }

        // ---------------------------------------------------------------- Pilot

        // Kollar dümene uzanır (model uzayında); animasyondan sonra her karede yazılır.
        private void Pose()
        {
            Transform model = player.Model;
            Turn(upperArmRight, lowerArmRight, model.TransformDirection(new Vector3(0.4f, -0.8f, 0.45f)));
            Turn(lowerArmRight, wristRight, model.TransformDirection(new Vector3(-0.3f, -0.15f, 1f)));
            Turn(upperArmLeft, lowerArmLeft, model.TransformDirection(new Vector3(-0.4f, -0.8f, 0.45f)));
            Turn(lowerArmLeft, wristLeft, model.TransformDirection(new Vector3(0.3f, -0.15f, 1f)));
        }

        private static void Turn(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude < 0.000001f) return;
            bone.rotation = Quaternion.FromToRotation(current.normalized, direction.normalized) * bone.rotation;
        }

        // ---------------------------------------------------------------- Çıkış

        private void Exit()
        {
            Vector3 offset = craft.position - exit.position;
            offset.y = 0f;
            bool near = offset.sqrMagnitude <= 25f && craft.position.y > SurfaceY - 6f;
            bool inside = offset.sqrMagnitude <= 9f && craft.position.y > SurfaceY - 5f;
            exitPrompt.SetActive(near);
            if (near) exitKeyCap.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.07f * (inside ? 1.6f : 1f));

            if (!inside || HarborPlayer.InputBlocked) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || !keys.eKey.wasPressedThisFrame) return;

            Ascend();
        }

        // ---------------------------------------------------------------- Görünüm

        private void Look()
        {
            // Derinlikle iki yumuşak geçiş: alacakaranlıktan gece yarısına, oradan dibe.
            float depth = SurfaceY - craft.position.y;
            float middle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(45f, 78f, depth));
            float bottom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(100f, 135f, depth));
            Color water = Color.Lerp(Color.Lerp(Twilight, Midnight, middle), Abyss, bottom);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Lerp(Mathf.Lerp(0.019f, 0.025f, middle), 0.026f, bottom);
            RenderSettings.fogDensity = lit ? RenderSettings.fogDensity * shop.LampClear : RenderSettings.fogDensity + 0.009f;
            RenderSettings.fogColor = water;
            view.backgroundColor = water;
            // Far kapalıyken çevre belirgin biçimde kararır.
            float dim = lit ? 1f : 0.5f;
            Color Shade(Color upper, Color usual) => Color.Lerp(Color.Lerp(upper, usual, middle), usual * 0.75f, bottom) * dim;
            RenderSettings.ambientSkyColor = Shade(new Color(0.32f, 0.50f, 0.66f), new Color(0.16f, 0.24f, 0.36f));
            RenderSettings.ambientEquatorColor = Shade(new Color(0.22f, 0.38f, 0.52f), new Color(0.12f, 0.18f, 0.28f));
            RenderSettings.ambientGroundColor = Shade(new Color(0.11f, 0.21f, 0.30f), new Color(0.06f, 0.10f, 0.17f));
            if (sun != null)
            {
                sun.color = new Color(0.60f, 0.74f, 1f);
                sun.intensity = Mathf.Lerp(Mathf.Lerp(0.55f, 0.2f, middle), 0.1f, bottom);
                sun.transform.rotation = Quaternion.Euler(72f, 28f, 0f);
            }

            snow.transform.position = craft.position;
            if (!lureTold && lit && Time.frameCount % 30 == 0) TellLure();
        }

        // Geriye yalnız fener balığı kalınca bir kez ipucu verilir.
        private void TellLure()
        {
            bool lurking = false;
            foreach (DiveFish fish in DiveFish.All)
            {
                if (fish.Species < 0 || journal.IsDiscovered(fish.Species)) continue;
                if (!fish.Lurker) return;
                lurking = true;
            }

            if (!lurking) return;
            lureTold = true;
            hud.Toast("Something is glowing down here. Press F to switch the headlight off", 6f);
        }

        // Derin bölgenin üstünde çizilen bir yüzey yok: kamera serbestçe yükselir.
        private void Follow(float deltaTime) =>
            look.Place(cameraRig, craft.position, CameraHeight, cameraDistance, float.PositiveInfinity, deltaTime);
    }
}
