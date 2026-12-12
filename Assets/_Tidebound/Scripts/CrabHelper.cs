using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Yengeç yardımcısı: dolan tuzağa yürür, yengeçleri alır, tuzağı yeniden bırakır ve yengeçleri tezgâha dizer.
    /// Boş kalan tuzakları da suya atar. Yengeçler oyuncunun sepetinden geçmez. Bigger Crate ile her tuzaktan daha
    /// çok yengeç getirir ve tezgâha dönmeden hazır ikinci tuzağa da uğrar.
    /// </summary>
    public sealed class CrabHelper : MonoBehaviour
    {
        private enum State
        {
            Deciding,
            Walking,
            Working,
            Delivering
        }

        private static readonly int SpeedId = Animator.StringToHash("Speed");

        /// <summary>Yürüme animasyonunun adımının uyduğu hız.</summary>
        private const float StrideSpeed = 3.4f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private CrabTrap[] traps = new CrabTrap[0];
        [SerializeField] private FishStack counter;
        [Tooltip("Tezgâhın önünde durduğu yer.")]
        [SerializeField] private Transform dropPoint;
        [Tooltip("İşi yokken beklediği yer.")]
        [SerializeField] private Transform restPoint;
        [SerializeField] private Transform model;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform hands;
        [Tooltip("Taşırken kucağında görünen yengeçler.")]
        [SerializeField] private GameObject[] carried = new GameObject[0];
        [SerializeField] private HarborAudio sounds;

        private State state;
        private CrabTrap target;
        private Vector3 destination;
        private float timer;
        private int load;
        private int hauls;
        private int delivered;

        private void OnEnable()
        {
            state = State.Deciding;
            target = null;
            timer = 0f;
            load = 0;
            hauls = 0;
            ShowLoad();
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            timer -= deltaTime;
            float speed = 0f;

            switch (state)
            {
                case State.Deciding:
                    if (timer <= 0f) Decide();
                    break;

                case State.Walking:
                    speed = Walk(deltaTime);
                    break;

                case State.Working:
                    Face(target.transform.position, deltaTime);
                    if (timer <= 0f) Work();
                    break;

                case State.Delivering:
                    Face(counter.transform.position, deltaTime);
                    if (timer <= 0f) Deliver();
                    break;
            }

            animator.SetFloat(SpeedId, speed, 0.08f, deltaTime);
            // Yavaş yürürken adımlar da yavaşlar; ayaklar kaymasın.
            animator.speed = speed > 0f ? Mathf.Max(0.6f, harbor.HelperSpeed / StrideSpeed) : 1f;
        }

        private void Decide()
        {
            // Kasada yer varsa tezgâha dönmeden hazır bir tuzağa daha uğranır.
            target = load > 0 && hauls < harbor.HelperHauls ? Nearest(true) : null;
            if (target != null) destination = target.transform.position;
            else if (load > 0) destination = dropPoint.position;
            else
            {
                target = Nearest(true) ?? Nearest(false);
                destination = target != null ? target.transform.position : restPoint.position;
            }

            state = State.Walking;
        }

        /// <summary>Dolu (ready) veya boş tuzakların en yakını.</summary>
        private CrabTrap Nearest(bool full)
        {
            CrabTrap best = null;
            float closest = float.MaxValue;
            foreach (CrabTrap trap in traps)
            {
                if (!trap.isActiveAndEnabled || !(full ? trap.IsReady : trap.IsEmpty)) continue;
                float distance = (trap.transform.position - transform.position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                best = trap;
            }

            return best;
        }

        private float Walk(float deltaTime)
        {
            // Oyuncu tuzağı önce davrandıysa yeni iş seçilir.
            if (target != null && target.IsSoaking)
            {
                state = State.Deciding;
                return 0f;
            }

            Vector3 offset = destination - transform.position;
            offset.y = 0f;
            float step = harbor.HelperSpeed * deltaTime;
            if (offset.magnitude > step)
            {
                transform.position += offset.normalized * step;
                Face(destination, deltaTime);
                return 1f;
            }

            transform.position = new Vector3(destination.x, transform.position.y, destination.z);
            if (target != null)
            {
                timer = harbor.HelperWorkSeconds;
                state = State.Working;
            }
            else if (load > 0)
            {
                delivered = 0;
                timer = 0.2f;
                state = State.Delivering;
            }
            else
            {
                // Dinlenirken ara sıra işe bakar.
                timer = 0.4f;
                state = State.Deciding;
            }

            return 0f;
        }

        private void Work()
        {
            if (target.IsReady)
            {
                load += harbor.HelperHaul(target.Take(int.MaxValue));
                hauls++;
                ShowLoad();
                sounds.PlaySplash(target.transform.position);
            }

            target.Drop();
            target = null;
            timer = 0.15f;
            state = State.Deciding;
        }

        private void Deliver()
        {
            if (load > 0)
            {
                load--;
                delivered++;
                harbor.AddToCounter(FishKind.Crab, 1, hands.position);
                counter.Receive(FishKind.Crab, hands.position, 0.3f, 1f);
                sounds.PlayTransfer(delivered);
                ShowLoad();
                timer = harbor.Config.transferSeconds;
                return;
            }

            hauls = 0;
            timer = 0.2f;
            state = State.Deciding;
        }

        private void ShowLoad()
        {
            for (int i = 0; i < carried.Length; i++) carried[i].SetActive(i < load);
        }

        private void Face(Vector3 point, float deltaTime)
        {
            Vector3 way = point - transform.position;
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f) return;
            Quaternion look = Quaternion.LookRotation(way, Vector3.up);
            model.rotation = Quaternion.RotateTowards(model.rotation, look, harbor.Config.turnSpeed * deltaTime);
        }
    }
}
