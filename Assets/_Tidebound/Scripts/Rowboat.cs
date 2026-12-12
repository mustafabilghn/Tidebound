using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Oyuncunun fenerli kayığı. İskele halkasında durunca binilir; WASD ile açık suda sürülür; sürünün üstünde
    /// durunca kalamar ambara toplanır. Bağlama halkasında durunca inilir ve ambar kalamar tezgâhına boşalır.
    /// </summary>
    public sealed class Rowboat : MonoBehaviour
    {
        private const float BoardRadius = 0.9f;
        private const float MooringReach = 1.7f;
        private const float ShoalReach = 1.8f;
        private const float GiantReach = 2.2f;
        private const float Inset = 0.9f;
        private const float Acceleration = 9f;
        private const float TurnDegrees = 240f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private SquidWaters waters;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Dönen ve sallanan gövde.")]
        [SerializeField] private Transform hull;
        [SerializeField] private Transform seat;
        [SerializeField] private FishStack hold;
        [SerializeField] private FishStack counter;
        [SerializeField] private ParticleSystem wake;
        [Tooltip("İskeledeki binme halkası.")]
        [SerializeField] private Transform boardRing;
        [SerializeField] private Transform boardMarker;
        [SerializeField] private Transform mooring;
        [Tooltip("Denizdeyken bağlama yerini gösteren halka.")]
        [SerializeField] private GameObject mooringRing;
        [SerializeField] private GameObject boardDial;
        [SerializeField] private Image boardFill;
        [SerializeField] private GameObject boatDial;
        [SerializeField] private Image boatFill;
        [Tooltip("Bright Lantern ile beliren güçlü ışık.")]
        [SerializeField] private GameObject brightLantern;

        private Vector3 velocity;
        private float progress;
        private float scoop;
        private float unloadWait;
        private float rowSound;
        private int unloaded;
        private bool boardArmed = true;
        private bool leftMooring;
        private bool warnedFull;
        private bool input;

        public bool Aboard { get; private set; }
        public Vector3 SeatPosition => seat.position;
        public Quaternion Heading => hull.rotation;

        private void OnEnable()
        {
            Aboard = false;
            velocity = Vector3.zero;
            Moor();
            mooringRing.SetActive(false);
            boardDial.SetActive(false);
            boatDial.SetActive(false);
            Wake(false);
        }

        /// <summary>Oyuncu kayıktayken her karede yürüme girdisini buraya verir.</summary>
        public void Drive(Vector3 direction, float deltaTime)
        {
            input = direction.sqrMagnitude > 0.01f;
            velocity = Vector3.MoveTowards(velocity, direction * harbor.RowSpeed, Acceleration * deltaTime);
            Vector3 next = waters.Clamp(transform.position + velocity * deltaTime, Inset);
            next.y = 0f;
            transform.position = next;

            if (input)
            {
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                hull.rotation = Quaternion.RotateTowards(hull.rotation, look, TurnDegrees * deltaTime);
            }

            bool moving = velocity.magnitude > 0.5f;
            Wake(moving);
            if (!moving) return;
            rowSound -= deltaTime;
            if (rowSound > 0f) return;
            rowSound = 1.1f;
            sounds.PlaySplash(transform.position);
        }

        private void Update()
        {
            brightLantern.SetActive(harbor.Owns(UpgradeId.BrightLantern));
            // Hafif salınım; yön korunur.
            float yaw = hull.eulerAngles.y;
            hull.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.9f) * 1.6f, yaw, Mathf.Sin(Time.time * 1.4f) * 2.2f);
            hull.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2.1f) * 0.03f, 0f);

            if (Aboard) AtSea();
            else AtDock();
        }

        private void AtDock()
        {
            Vector3 offset = player.transform.position - boardRing.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= BoardRadius * BoardRadius;
            if (!inside) boardArmed = true;
            float pulse = boardArmed && !inside ? 1f + Mathf.Sin(Time.time * 4f) * 0.06f : 1f;
            boardMarker.localScale = new Vector3(pulse, 1f, pulse);

            bool boarding = inside && boardArmed && !player.IsMoving;
            progress = boarding ? progress + Time.deltaTime / harbor.Config.boardSeconds : 0f;
            boardDial.SetActive(boarding);
            boardFill.fillAmount = Mathf.Clamp01(progress);
            if (progress >= 1f)
            {
                Board();
                return;
            }

            Unload();
        }

        private void Board()
        {
            progress = 0f;
            scoop = 0f;
            Aboard = true;
            leftMooring = false;
            warnedFull = false;
            boardDial.SetActive(false);
            mooringRing.SetActive(true);
            player.Board(this);
            effects.Splash(transform.position + Vector3.up * 0.15f, 14);
            sounds.PlaySplash(transform.position);
        }

        private void AtSea()
        {
            Vector3 home = mooring.position - transform.position;
            home.y = 0f;
            bool docked = home.sqrMagnitude <= MooringReach * MooringReach;
            if (!docked) leftMooring = true;
            bool still = !input && velocity.magnitude < 1.2f;

            if (!harbor.HoldFull) warnedFull = false;

            if (docked && leftMooring && still)
            {
                Work(harbor.Config.boardSeconds);
                if (scoop >= 1f) Disembark();
                return;
            }

            if (still && waters.GiantAvailable && Near(waters.GiantPosition, GiantReach))
            {
                Work(harbor.Config.giantScoopSeconds);
                if (scoop >= 1f)
                {
                    scoop = 0f;
                    waters.CatchGiant();
                }

                return;
            }

            SquidShoal shoal = waters.Nearest(transform.position, ShoalReach);
            if (shoal != null && harbor.HoldFull && !warnedFull)
            {
                warnedFull = true;
                hud.Popup(transform.position + Vector3.up * 3.2f, "Hold full!", HarborHud.GoldColor, 1.2f);
                sounds.PlayGoal();
            }

            if (!still || shoal == null || harbor.HoldFull)
            {
                scoop = 0f;
                boatDial.SetActive(false);
                return;
            }

            Work(harbor.ScoopSeconds(waters.IsNight));
            if (scoop < 1f) return;
            scoop = 0f;
            Vector3 from = shoal.transform.position + Vector3.up * 0.2f;
            if (!shoal.Take() || !harbor.TryScoop(from)) return;
            hold.Receive(FishKind.Squid, from, 0.35f, 1.3f);
            effects.Splash(from, 12);
            sounds.PlayCatch();
        }

        private bool Near(Vector3 point, float reach)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= reach * reach;
        }

        private void Work(float seconds)
        {
            scoop += Time.deltaTime / seconds;
            boatDial.SetActive(true);
            boatFill.fillAmount = Mathf.Clamp01(scoop);
        }

        private void Disembark()
        {
            Aboard = false;
            scoop = 0f;
            progress = 0f;
            boardArmed = false;
            unloaded = 0;
            unloadWait = 0.3f;
            boatDial.SetActive(false);
            mooringRing.SetActive(false);
            Moor();
            Wake(false);
            player.Disembark(boardRing.position);
            effects.Splash(transform.position + Vector3.up * 0.15f, 12);
        }

        private void Moor()
        {
            velocity = Vector3.zero;
            input = false;
            transform.position = mooring.position;
            hull.rotation = mooring.rotation;
        }

        /// <summary>Bağlıyken ambardaki kalamar tek tek tezgâha uçar.</summary>
        private void Unload()
        {
            if (harbor.Hold <= 0) return;
            unloadWait -= Time.deltaTime;
            if (unloadWait > 0f) return;
            unloadWait = harbor.Config.transferSeconds * 1.5f;
            if (!harbor.TryUnloadHold()) return;
            counter.Receive(FishKind.Squid, hold.Mouth.position, 0.45f, 1.8f);
            sounds.PlayTransfer(++unloaded);
        }

        private void Wake(bool on)
        {
            ParticleSystem.EmissionModule emission = wake.emission;
            emission.enabled = on;
        }
    }
}
