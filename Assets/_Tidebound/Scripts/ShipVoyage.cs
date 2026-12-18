using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>
    /// Vapurla ufuk adasına yolculuk. Oyuncu güvertedeki halkada E'ye basınca gemiye biner; gemi kendi kendine rotayı
    /// izler, adanın iskelesine yanaşır ve oyuncu iner. Adadaki halkada yine E'ye basınca eve dönülür.
    /// Gemi sardalya alıcısının su yolundan geçtiği için yolculuk boyunca o yolun alıcı teknesi gelmez.
    /// </summary>
    public sealed class ShipVoyage : MonoBehaviour
    {
        public enum Place
        {
            Home,
            Island
        }

        private enum State
        {
            Docked,
            Embark,
            Sail,
            Disembark
        }

        private const float RingRadius = 0.95f;
        private const float PromptReach = 3.4f;
        private const float HopSeconds = 0.9f;
        private const float HopHeight = 0.3f;
        // Yön bu kadar saniyede rotaya yetişir; adım adım değil, yumuşak döner.
        private const float TurnSmoothing = 0.45f;
        // Yönü okumak için rotada bu kadar ileriye ve geriye bakılır.
        private const float LookAround = 1.6f;
        private const float TurnDistance = 6f;
        private const float CameraZoom = 1.3f;
        private const int Steps = 14;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private SteamerBuild steamer;
        [Tooltip("Sardalya alıcısı: gemi onun yolundan geçer.")]
        [SerializeField] private CustomerBoatDirector lane;
        [Tooltip("Geminin güvertesinde oyuncunun durduğu yer.")]
        [SerializeField] private Transform seat;
        [SerializeField] private ParticleSystem wake;
        [Tooltip("Evden adaya rota; geminin orta noktası, ilk nokta rıhtım, son nokta ada iskelesi.")]
        [SerializeField] private Vector3[] route = new Vector3[0];
        [SerializeField, Min(0.5f)] private float speed = 2.5f;
        [Tooltip("Binme halkaları: 0 ev, 1 ada.")]
        [SerializeField] private Transform[] rings = new Transform[2];
        [SerializeField] private Transform[] markers = new Transform[2];
        [Tooltip("İnilen yerler: 0 ev, 1 ada.")]
        [SerializeField] private Transform[] drops = new Transform[2];
        [SerializeField] private GameObject[] prompts = new GameObject[2];
        [SerializeField] private RectTransform[] keyCaps = new RectTransform[2];
        [Tooltip("Evdeki halkanın üstünde okun gösterdiği nokta.")]
        [SerializeField] private Transform arrow;

        private State state = State.Docked;
        private Place place = Place.Home;
        // Gidiş yönü mü (evden adaya).
        private bool outbound;
        private float time;
        private float duration;
        private Vector3 hopFrom;
        private Vector3[] points;
        private float[] lengths;
        private float length;
        // Rotada evden şu kadar uzaklaşıldı (gidişte ilerleme, dönüşte kalan değil).
        private float sailed;
        private float yawNow;
        private float yawSpeed;
        private float homeYaw;
        private float islandYaw;

        /// <summary>Yolculuk sürerken (binişten inişe) true.</summary>
        public bool Away => state != State.Docked;
        public Place Where => place;
        /// <summary>Evdeki halkayı gösteren ok hedefi; gemi hazır ve evdeyse, yoksa null.</summary>
        public Transform GuideTarget => state == State.Docked && place == Place.Home && steamer.Sailable ? arrow : null;

        /// <summary>Ekrandaki yol gösterici satır için yolculuğun o anki işi.</summary>
        public string Hint
        {
            get
            {
                switch (state)
                {
                    case State.Embark:
                        return "Hop aboard!";
                    case State.Sail:
                        return outbound ? "Sailing to the island on the horizon..." : "Sailing home...";
                    case State.Disembark:
                        return outbound ? "Welcome to the horizon island!" : "Welcome home!";
                }

                bool home = place == Place.Home;
                if (!InsideRing(home ? 0 : 1))
                    return home
                        ? "Your steamer is ready! Walk into the glowing ring on the deck, then press E to sail"
                        : "Explore the island, then walk into the ring on the pier and press E to sail home";
                return home ? "Press E to sail to the island on the horizon" : "Press E to sail home";
            }
        }

#if UNITY_EDITOR
        /// <summary>Yalnızca editörde, deneme için: gemiyi ve oyuncuyu ada iskelesine koyar.</summary>
        public void TestArriveOnIsland()
        {
            place = Place.Island;
            state = State.Docked;
            transform.SetPositionAndRotation(route[route.Length - 1], Quaternion.Euler(0f, islandYaw, 0f));
            player.transform.position = drops[1].position;
            lane.Paused = false;
        }
#endif

        private void Awake()
        {
            Bake();
            // Gemi gidişte doğuya bakar, adada kuzeye; dönüşte ikisi tersine.
            homeYaw = transform.eulerAngles.y;
            Vector3 end = route[route.Length - 1] - route[route.Length - 2];
            islandYaw = Mathf.Atan2(end.x, end.z) * Mathf.Rad2Deg;
            foreach (GameObject prompt in prompts) prompt.SetActive(false);
            SetWake(false);
        }

        private void Update()
        {
            // Evden uzaklaştıkça limanın sesleri kısılır, yaklaşırken yavaşça geri gelir.
            sounds.HomeGoal = Homeness();
            switch (state)
            {
                case State.Docked:
                    Dock();
                    break;
                case State.Embark:
                    Hop(seat.position, true);
                    break;
                case State.Sail:
                    Sail();
                    break;
                case State.Disembark:
                    Hop(drops[(int)place].position, false);
                    break;
            }
        }

        // 1 evde, 0 adada; yolda evden uzaklığa göre yumuşakça değişir (3 birimden yakın tam, 30 birimden uzak sessiz).
        private float Homeness()
        {
            switch (state)
            {
                case State.Docked:
                    return place == Place.Home ? 1f : 0f;
                case State.Embark:
                    return outbound ? 1f : 0f;
                case State.Disembark:
                    return outbound ? 0f : 1f;
            }

            float away = outbound ? sailed : length - sailed;
            float t = Mathf.InverseLerp(30f, 3f, away);
            return t * t * (3f - 2f * t);
        }

        private bool InsideRing(int side)
        {
            Vector3 offset = player.transform.position - rings[side].position;
            offset.y = 0f;
            return offset.sqrMagnitude <= RingRadius * RingRadius;
        }

        private void Dock()
        {
            int side = (int)place;
            // Eve dönmeden önce halka görünmez: gemi bitmeden binilmez.
            bool usable = side == 1 || steamer.Sailable;
            markers[side].gameObject.SetActive(usable);
            markers[1 - side].gameObject.SetActive(false);
            prompts[1 - side].SetActive(false);

            Vector3 offset = player.transform.position - rings[side].position;
            offset.y = 0f;
            bool near = usable && offset.sqrMagnitude <= PromptReach * PromptReach;
            prompts[side].SetActive(near);
            bool inside = usable && offset.sqrMagnitude <= RingRadius * RingRadius;

            float pulse = inside ? 1f : 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            markers[side].localScale = new Vector3(pulse, 1f, pulse);
            if (near)
                keyCaps[side].localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.07f * (inside ? 1.6f : 1f));

            if (!inside || HarborPlayer.InputBlocked) return;
            Keyboard keys = Keyboard.current;
            if (keys == null || !keys.eKey.wasPressedThisFrame) return;

            outbound = place == Place.Home;
            // Sardalya alıcısı yolumuzdaysa bizi bekler: tekne saklanır, yolculuk bitene kadar gelmez.
            lane.Paused = true;
            hopFrom = player.transform.position;
            player.Ride();
            player.Striding = true;
            prompts[side].SetActive(false);
            markers[side].gameObject.SetActive(false);
            sounds.PlayGoal();
            Enter(State.Embark);
        }

        // Oyuncu halkadan gemiye ya da gemiden iskeleye sıçrar.
        private void Hop(Vector3 to, bool boarding)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / HopSeconds);
            Vector3 at = Vector3.Lerp(hopFrom, to, Mathf.SmoothStep(0f, 1f, t));
            at.y += Mathf.Sin(t * Mathf.PI) * HopHeight;
            player.transform.position = at;
            Vector3 face = to - hopFrom;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f) player.Model.rotation = Quaternion.LookRotation(face, Vector3.up);
            if (boarding) cameraRig.Peek(transform.position + Vector3.up * 0.6f, 0.15f, CameraZoom);
            if (t < 1f) return;

            if (boarding)
            {
                duration = Mathf.Max(8f, length / speed);
                player.Striding = false;
                yawNow = transform.eulerAngles.y;
                yawSpeed = 0f;
                sounds.PlayShipHorn();
                SetWake(true);
                Enter(State.Sail);
                return;
            }

            lane.Paused = false;
            player.Dismount(to);
            place = outbound ? Place.Island : Place.Home;
            player.Striding = false;
            Enter(State.Docked);
        }

        private void Sail()
        {
            time += Mathf.Min(Time.deltaTime, 0.05f);
            float u = Mathf.Clamp01(time / duration);
            // Kalkışta ve yanaşırken yavaş, ortada sabit hız.
            float along = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.6f) * length;
            sailed = along;
            Pose(along);

            player.transform.position = seat.position;
            player.Model.rotation = transform.rotation;
            cameraRig.Peek(transform.position + Vector3.up * 0.6f, 0.15f, CameraZoom);
            if (u < 1f) return;

            SetWake(false);
            sounds.PlayShipHorn();
            transform.rotation = Quaternion.Euler(0f, outbound ? islandYaw : homeYaw, 0f);
            player.Striding = true;
            hopFrom = player.transform.position;
            // Eve varınca inilen yer, binilen yerin yanındadır.
            place = outbound ? Place.Island : Place.Home;
            Enter(State.Disembark);
        }

        private void Pose(float along)
        {
            float distance = outbound ? along : length - along;
            Sample(distance, out Vector3 at);
            // Yön, rotanın biraz ilerisine ve gerisine bakılarak okunur; parça parça değil sürekli değişir.
            Sample(distance + LookAround, out Vector3 ahead);
            Sample(distance - LookAround, out Vector3 behind);
            Vector3 direction = ahead - behind;
            if (!outbound) direction = -direction;
            float travel = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float yaw = travel;

            if (outbound)
            {
                // Rıhtımdan çıkarken ve adaya yanaşırken yön zaten rotanın yönüdür.
            }
            else if (along < TurnDistance)
            {
                // Adadan geri çıkarken kuzeye bakan gemi önce doğuya doğru yavaşça döner.
                float k = Mathf.SmoothStep(0f, 1f, along / TurnDistance);
                yaw = islandYaw + Mathf.Repeat(travel - islandYaw, 360f) * k;
            }
            else if (along > length - TurnDistance)
            {
                // Rıhtıma yaklaşırken batıya giden gemi güneyden dönüp doğuya bakar.
                Sample(TurnDistance - LookAround, out Vector3 near);
                Sample(TurnDistance + LookAround, out Vector3 far);
                Vector3 start = near - far;
                float from = Mathf.Repeat(Mathf.Atan2(start.x, start.z) * Mathf.Rad2Deg, 360f);
                float k = Mathf.SmoothStep(0f, 1f, (along - (length - TurnDistance)) / TurnDistance);
                yaw = from - Mathf.Repeat(from - homeYaw, 360f) * k;
            }

            // Varışa yakın yön hızla hedefe oturur, gemi tam rıhtım yönünde durur.
            float smoothing = Mathf.Lerp(TurnSmoothing, 0.05f, Mathf.InverseLerp(length - 5f, length, along));
            if (Time.deltaTime > 0f) yawNow = Mathf.SmoothDampAngle(yawNow, yaw, ref yawSpeed, smoothing);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yawNow, 0f));
        }

        // Rota üzerinde mesafedeki nokta ve ilerleme yönü.
        private Vector3 Sample(float distance, out Vector3 at)
        {
            distance = Mathf.Clamp(distance, 0f, length);
            int i = 1;
            while (i < lengths.Length - 1 && lengths[i] < distance) i++;
            float span = Mathf.Max(0.0001f, lengths[i] - lengths[i - 1]);
            float t = Mathf.Clamp01((distance - lengths[i - 1]) / span);
            at = Vector3.Lerp(points[i - 1], points[i], t);
            Vector3 direction = points[i] - points[i - 1];
            direction.y = 0f;
            return direction.normalized;
        }

        private void SetWake(bool on)
        {
            ParticleSystem.EmissionModule emission = wake.emission;
            emission.enabled = on;
            if (on && !wake.isPlaying) wake.Play();
        }

        private void Enter(State next)
        {
            state = next;
            time = 0f;
        }

        // Rota noktalarından düzgün bir eğri örnekler.
        private void Bake()
        {
            var list = new List<Vector3>();
            int last = route.Length - 1;
            for (int i = 0; i < last; i++)
            {
                Vector3 a = route[Mathf.Max(i - 1, 0)];
                Vector3 b = route[i];
                Vector3 c = route[i + 1];
                Vector3 d = route[Mathf.Min(i + 2, last)];
                for (int k = 0; k < Steps; k++) list.Add(Curve(a, b, c, d, k / (float)Steps));
            }

            list.Add(route[last]);
            points = list.ToArray();
            lengths = new float[points.Length];
            for (int i = 1; i < points.Length; i++) lengths[i] = lengths[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            length = lengths[lengths.Length - 1];
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }
    }
}
