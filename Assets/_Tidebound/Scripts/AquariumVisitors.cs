using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Akvaryumun ziyaretçileri. Kumsaldan gelir, kapının önünde parasını öder (para yığına uçar), içeri girer,
    /// birkaç tankın önünde durup bakar, sonra çıkıp gider. Kaç kişi geldiği ve biletin tutarı <see cref="Aquarium"/> belirler.
    /// Yollar sahne kurulurken denetlenmiş noktalar arasındaki bağlantılardır; yükseklik yürüme alanından okunur.
    /// </summary>
    public sealed class AquariumVisitors : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private const float WalkSpeed = 2.6f;

        private struct Step
        {
            public Vector3 Point;
            public float Wait;
            public bool Pay;
            public bool Look;
            public Vector3 At;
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
        [SerializeField] private WalkArea walkArea;
        [Tooltip("Yürüme alanı yüksekliğinin eklendiği taban seviyesi.")]
        [SerializeField] private float baseY = 0.6f;
        [Header("Yollar")]
        [SerializeField] private Vector3[] nodes = new Vector3[0];
        [Tooltip("İkişer ikişer: birbirine düz yürünebilen noktalar.")]
        [SerializeField] private int[] links = new int[0];
        [SerializeField] private int spawnNode;
        [SerializeField] private int payNode;
        [Tooltip("Her tankın önünde durulan nokta (yoksa -1) ve bakılan yer.")]
        [SerializeField] private int[] viewNodes = new int[0];
        [SerializeField] private Vector3[] viewLooks = new Vector3[0];

        private readonly List<Walker> walkers = new List<Walker>();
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

        private Vector3 Ground(Vector3 point) => new Vector3(point.x, baseY + walkArea.Rise(point), point.z);

        // En kısa yol (Dijkstra); bağlantı az olduğu için her seferinde hesaplanır.
        private List<int> Path(int from, int to)
        {
            var distance = new float[nodes.Length];
            var previous = new int[nodes.Length];
            var done = new bool[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                distance[i] = float.MaxValue;
                previous[i] = -1;
            }

            distance[from] = 0f;
            for (int round = 0; round < nodes.Length; round++)
            {
                int best = -1;
                for (int i = 0; i < nodes.Length; i++)
                    if (!done[i] && distance[i] < float.MaxValue && (best < 0 || distance[i] < distance[best])) best = i;
                if (best < 0 || best == to) break;
                done[best] = true;
                for (int i = 0; i + 1 < links.Length; i += 2)
                {
                    int other = links[i] == best ? links[i + 1] : links[i + 1] == best ? links[i] : -1;
                    if (other < 0) continue;
                    float next = distance[best] + Vector3.Distance(nodes[best], nodes[other]);
                    if (next >= distance[other]) continue;
                    distance[other] = next;
                    previous[other] = best;
                }
            }

            if (from != to && previous[to] < 0) return null;
            var path = new List<int>();
            for (int at = to; at != from; at = previous[at]) path.Insert(0, at);
            return path;
        }

        /// <summary>Boştaki bir ziyaretçiyi yola çıkarır; hepsi meşgulse false.</summary>
        public bool Send(int gold, bool[] openSpots)
        {
            Walker walker = null;
            foreach (Walker candidate in walkers)
                if (!candidate.Active)
                {
                    walker = candidate;
                    break;
                }

            if (walker == null) return false;

            var choices = new List<int>();
            for (int s = 0; s < openSpots.Length && s < viewNodes.Length; s++)
                if (openSpots[s] && viewNodes[s] >= 0) choices.Add(s);
            if (choices.Count == 0) return false;

            walker.Steps.Clear();
            int here = spawnNode;
            var side = new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), 0f, UnityEngine.Random.Range(-0.2f, 0.2f));

            bool Walk(int to)
            {
                List<int> path = Path(here, to);
                if (path == null) return false;
                foreach (int node in path) walker.Steps.Add(new Step { Point = nodes[node] + side });
                here = to;
                return true;
            }

            void Stop(float wait, bool pay, bool look, Vector3 at)
            {
                Step step = walker.Steps[walker.Steps.Count - 1];
                step.Wait = wait;
                step.Pay = pay;
                step.Look = look;
                step.At = at;
                walker.Steps[walker.Steps.Count - 1] = step;
            }

            // Kapının önünde öder.
            if (!Walk(payNode)) return false;
            Stop(1f, true, true, nodes[payNode] + Vector3.forward);

            // Birkaç tankın önünde durur.
            int visits = Mathf.Min(choices.Count, UnityEngine.Random.Range(2, 4));
            for (int v = 0; v < visits; v++)
            {
                int pick = UnityEngine.Random.Range(0, choices.Count);
                int spot = choices[pick];
                choices.RemoveAt(pick);
                if (viewNodes[spot] != here && Walk(viewNodes[spot]))
                    Stop(UnityEngine.Random.Range(2.6f, 4.4f), false, true, viewLooks[spot]);
            }

            Walk(spawnNode);

            walker.Index = 0;
            walker.Wait = 0f;
            walker.Gold = gold;
            walker.Active = true;
            walker.Vanish = 0f;
            walker.Body.position = Ground(nodes[spawnNode]);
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
                Face(walker, step.Look ? step.At - position : walker.Body.forward, deltaTime);
                if (walker.Wait <= 0f) walker.Index++;
                return;
            }

            if (toward.sqrMagnitude < 0.02f)
            {
                walker.Body.position = Ground(step.Point);
                if (step.Pay)
                {
                    effects.FlyCoin(walker.Body.position + Vector3.up * 1.1f, pile, 0.55f, 1.2f);
                    Paid?.Invoke(walker.Gold);
                    Face(walker, step.At - position, deltaTime * 10f);
                }

                if (step.Wait > 0f) walker.Wait = step.Wait;
                else walker.Index++;
                return;
            }

            Vector3 direction = toward.normalized;
            Vector3 next = Vector3.MoveTowards(position, new Vector3(step.Point.x, position.y, step.Point.z), WalkSpeed * deltaTime);
            walker.Body.position = Ground(next);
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
