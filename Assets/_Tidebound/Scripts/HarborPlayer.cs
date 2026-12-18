using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>WASD / yön tuşlarıyla kameraya göre yürüme ve Idle/Walk animasyonu.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class HarborPlayer : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        [SerializeField] private Harbor harbor;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private Transform model;
        [SerializeField] private Animator animator;

        private Vector3? lookTarget;
        private Rowboat boat;
        private float rise;

        public bool IsMoving { get; private set; }
        public Transform Model => model;
        public bool Aboard => boat != null;
        public bool Riding { get; private set; }

        /// <summary>Gemideyken yürüyüş animasyonu oynasın (gemiye atlarken ve inerken).</summary>
        public bool Striding { get; set; }

        /// <summary>Oyuncu dururken bu noktaya döner.</summary>
        public void FaceToward(Vector3 point) => lookTarget = point;

        /// <summary>Kayığa biner: yürüme girdisi artık kayığı sürer.</summary>
        public void Board(Rowboat vehicle)
        {
            boat = vehicle;
            transform.position = vehicle.SeatPosition;
        }

        public void Disembark(Vector3 at)
        {
            boat = null;
            rise = 0f;
            transform.position = at;
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (deltaTime <= 0f) return;

            if (Riding)
            {
                // Gemideyken yürüme girdisi yok; ShipVoyage oyuncuyu taşır.
                IsMoving = false;
                animator.SetFloat(SpeedId, Striding ? 1f : 0f, 0.05f, deltaTime);
                animator.speed = 1f;
                lookTarget = null;
                return;
            }

            Vector2 input = ReadInput();
            Vector3 direction = Quaternion.Euler(0f, cameraRig.Yaw, 0f) * new Vector3(input.x, 0f, input.y);

            if (boat != null)
            {
                boat.Drive(direction, deltaTime);
                transform.position = boat.SeatPosition;
                model.rotation = boat.Heading;
                IsMoving = input.sqrMagnitude > 0.01f;
                animator.SetFloat(SpeedId, 0f);
                animator.speed = 1f;
                lookTarget = null;
                return;
            }

            float walkSpeed = harbor.MoveSpeed;
            Vector3 before = transform.position;
            Vector3 after = walkArea.Move(before, direction * (walkSpeed * deltaTime), harbor.Config.playerRadius);
            // Ufuk adasının tepesi sahilden yüksektir; ayaklar yere basar.
            float lift = walkArea.Rise(after);
            after.y += lift - rise;
            rise = lift;
            transform.position = after;

            float speed = (after - before).magnitude / Mathf.Max(deltaTime, 0.0001f) / walkSpeed;
            IsMoving = input.sqrMagnitude > 0.01f;
            animator.SetFloat(SpeedId, Mathf.Clamp01(speed), 0.05f, deltaTime);
            // Adımlar hıza uysun: yavaşken ayaklar kaymaz.
            animator.speed = IsMoving ? walkSpeed / harbor.Config.moveSpeed : 1f;

            Vector3 facing = direction;
            if (!IsMoving && lookTarget.HasValue)
            {
                facing = lookTarget.Value - after;
                facing.y = 0f;
            }

            lookTarget = null;
            if (facing.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(facing, Vector3.up);
                model.rotation = Quaternion.RotateTowards(model.rotation, look, harbor.Config.turnSpeed * deltaTime);
            }
        }

        /// <summary>Gemiye biner: oyuncuyu gemi taşır, yürüme girdisi yok sayılır.</summary>
        public void Ride() => Riding = true;

        /// <summary>Gemiden iner ve verilen noktada yürümeye başlar.</summary>
        public void Dismount(Vector3 at)
        {
            Riding = false;
            Striding = false;
            rise = walkArea.Rise(at);
            transform.position = at + Vector3.up * rise;
        }

        /// <summary>Balık günlüğü açıkken yürüme girdisi yok sayılır.</summary>
        public static bool InputBlocked;

        private static Vector2 ReadInput()
        {
            if (InputBlocked) return Vector2.zero;
            Keyboard keys = Keyboard.current;
            if (keys == null) return Vector2.zero;

            Vector2 move = Vector2.zero;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
            return Vector2.ClampMagnitude(move, 1f);
        }
    }
}
