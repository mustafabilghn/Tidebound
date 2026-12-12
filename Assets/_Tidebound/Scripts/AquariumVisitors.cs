using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumun ziyaretçileri. Kumsaldan gelir, bilet kulübesinde parasını öder (para yığına uçar), kapıdan girer,
    /// birkaç tankın önünde durup bakar, sonra çıkıp gider. Kaç kişi geldiği ve biletin tutarı <see cref="Aquarium"/> belirler.
    /// Yollar salonun yerel koordinatlarında sabit noktalardır; kimse havuza ya da saksıya girmez.
    /// </summary>
    public sealed class AquariumVisitors : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private const float WalkSpeed = 1.9f;
        private const float SurfaceY = 1.12f;
        private const float FloorY = 1.16f;

        private struct Step
        {
            public Vector3 Point;
            public float Wait;
            public bool Pay;
            public bool Look;
        }

        private sealed class Walker
        {
            public Transform Body;
            public Animator Animator;
            public readonly List<Step> Steps = new List<Step>();
            public int Index;
            public float Wait;
            public int Gold;
            public bool Active;
            public float Vanish;
        }

        [SerializeField] private HarborEffects effects;
        [SerializeField] private Transform pile;
        [SerializeField] private Transform[] bodies = new Transform[0];
        [SerializeField] private Animator[] animators = new Animator[0];
        [SerializeField] private Vector3 hallCenter;
        [SerializeField] private float[] tankX = new float[0];
        // Salonun ölçüleri: ön duvar (pozitif z), yan koridorun x'i, ön şeridin z'si, tankların önünde durulan z.
        [SerializeField] private float wallZ = 7f;
        [SerializeField] private float laneX = 10.1f;
        [SerializeField] private float laneZ = -6.1f;
        [SerializeField] private float standZ = -2.75f;

        private readonly List<Walker> walkers = new List<Walker>();
        private Vector3 spawn;

        /// <summary>Bir ziyaretçi bileti ödedi (altın tutarı).</summary>
        public event Action<int> Paid;

        public int Busy
        {
            get
            {
                int count = 0;
                foreach (Walker walker in walkers) if (walker.Active) count++;
                return count;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                walkers.Add(new Walker { Body = bodies[i], Animator = animators[i] });
                bodies[i].gameObject.SetActive(false);
            }
        }

        private Vector3 Local(float x, float z) => hallCenter + new Vector3(x, z > -wallZ ? FloorY : SurfaceY, z);

        /// <summary>Boştaki bir ziyaretçiyi yola çıkarır; hepsi meşgulse false.</summary>
        public bool Send(int gold, bool[] ownedTanks)
        {
            Walker walker = null;
            foreach (Walker candidate in walkers)
                if (!candidate.Active)
                {
                    walker = candidate;
                    break;
                }

            if (walker == null) return false;

            var owned = new List<int>();
            for (int t = 0; t < ownedTanks.Length; t++) if (ownedTanks[t]) owned.Add(t);
            if (owned.Count == 0) return false;

            walker.Steps.Clear();
            void Go(float x, float z, float wait = 0f, bool pay = false, bool look = false) =>
                walker.Steps.Add(new Step { Point = Local(x, z), Wait = wait, Pay = pay, Look = look });

            // Kumsaldan bilet kulübesine; tezgâhın önünde öder.
            float jitter = UnityEngine.Random.Range(-0.4f, 0.4f);
            float outer = wallZ - 7f; // ön duvar eskisinden ne kadar öne gittiyse dış noktalar da o kadar gider
            Go(-4.6f + jitter, -10.5f - outer, 1.0f, true);
            Go(-1.4f, -10.2f - outer);
            Go(0f, -8.6f - outer);
            Go(0f, -wallZ + 0.2f);
            Go(0f, laneZ);

            // Birkaç tankın önünde durur.
            int visits = Mathf.Min(owned.Count, UnityEngine.Random.Range(1, 4));
            float side = 0f;
            int previous = -1;
            for (int v = 0; v < visits; v++)
            {
                int tank = owned[UnityEngine.Random.Range(0, owned.Count)];
                if (tank == previous && owned.Count > 1) tank = owned[(owned.IndexOf(tank) + 1) % owned.Count];
                previous = tank;
                float stand = tankX[tank] - 1.3f + UnityEngine.Random.Range(-0.3f, 0.5f);
                if (v == 0)
                {
                    side = stand < 0f ? -1f : 1f;
                    // Resif yatağının önünden yan koridora, oradan tankların önündeki geçide.
                    Go(side * laneX, laneZ);
                    Go(side * laneX, standZ);
                }

                Go(stand, standZ, UnityEngine.Random.Range(2.8f, 4.6f), false, true);
            }

            // Çıkış: yakın taraftaki koridordan kapıya.
            Go(side * laneX, standZ);
            Go(side * laneX, laneZ);
            Go(0f, laneZ);
            Go(0f, -wallZ + 0.2f);
            Go(0f, -9.0f - outer);
            Go(0f, -11.8f - outer);

            walker.Index = 0;
            walker.Wait = 0f;
            walker.Gold = gold;
            walker.Active = true;
            walker.Vanish = 0f;
            walker.Body.position = Local(0f, -11.8f - outer);
            walker.Body.localScale = Vector3.one;
            walker.Body.gameObject.SetActive(true);
            return true;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            foreach (Walker walker in walkers)
                if (walker.Active) Move(walker, deltaTime);
        }

        private void Move(Walker walker, float deltaTime)
        {
            if (walker.Vanish > 0f)
            {
                // Kumsalda küçülüp kaybolur.
                walker.Vanish -= deltaTime;
                walker.Body.localScale = Vector3.one * Mathf.Clamp01(walker.Vanish / 0.35f);
                if (walker.Vanish <= 0f)
                {
                    walker.Active = false;
                    walker.Body.gameObject.SetActive(false);
                }

                return;
            }

            if (walker.Index >= walker.Steps.Count)
            {
                walker.Vanish = 0.35f;
                walker.Animator.SetFloat(SpeedId, 0f, 0.05f, deltaTime);
                return;
            }

            Step step = walker.Steps[walker.Index];
            Vector3 position = walker.Body.position;
            Vector3 toward = step.Point - position;
            toward.y = 0f;

            if (walker.Wait > 0f)
            {
                walker.Wait -= deltaTime;
                walker.Animator.SetFloat(SpeedId, 0f, 0.05f, deltaTime);
                Face(walker, step.Look ? Vector3.forward : walker.Body.forward, deltaTime);
                if (walker.Wait <= 0f) walker.Index++;
                return;
            }

            if (toward.sqrMagnitude < 0.02f)
            {
                walker.Body.position = new Vector3(step.Point.x, step.Point.y, step.Point.z);
                if (step.Pay)
                {
                    effects.FlyCoin(walker.Body.position + Vector3.up * 1.1f, pile, 0.55f, 1.2f);
                    Paid?.Invoke(walker.Gold);
                    Face(walker, Vector3.forward, deltaTime * 10f);
                }

                if (step.Wait > 0f) walker.Wait = step.Wait;
                else walker.Index++;
                return;
            }

            Vector3 direction = toward.normalized;
            Vector3 next = Vector3.MoveTowards(position, new Vector3(step.Point.x, position.y, step.Point.z), WalkSpeed * deltaTime);
            next.y = Mathf.MoveTowards(position.y, step.Point.y, 0.5f * deltaTime);
            walker.Body.position = next;
            Face(walker, direction, deltaTime);
            walker.Animator.SetFloat(SpeedId, 1f, 0.05f, deltaTime);
        }

        private static void Face(Walker walker, Vector3 direction, float deltaTime)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
            walker.Body.rotation = Quaternion.RotateTowards(walker.Body.rotation, look, 540f * deltaTime);
        }
    }
}
