using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>Su sıçraması, altın parıltısı ve havada uçan balık / para (havuzlanır).</summary>
    public sealed class HarborEffects : MonoBehaviour
    {
        private sealed class Flight
        {
            public Transform Item;
            public Stack<Transform> Pool;
            public Vector3 From;
            public Transform To;
            public float Duration;
            public float Height;
            public float Time;
            public Action Arrived;
        }

        [SerializeField] private ParticleSystem splash;
        [SerializeField] private ParticleSystem sparkle;
        [SerializeField] private Transform fishTemplate;
        [SerializeField] private Transform bassTemplate;
        [SerializeField] private Transform crabTemplate;
        [SerializeField] private Transform squidTemplate;
        [SerializeField] private Transform coinTemplate;

        private readonly List<Flight> flights = new List<Flight>();
        private readonly Stack<Transform> fishPool = new Stack<Transform>();
        private readonly Stack<Transform> bassPool = new Stack<Transform>();
        private readonly Stack<Transform> crabPool = new Stack<Transform>();
        private readonly Stack<Transform> squidPool = new Stack<Transform>();
        private readonly Stack<Transform> coinPool = new Stack<Transform>();

        public void Splash(Vector3 position, int count) => Burst(splash, position, count);

        public void Sparkle(Vector3 position, int count) => Burst(sparkle, position, count);

        /// <summary>Hedef hareket ediyorsa (oyuncunun sepeti gibi) balık onu takip eder.</summary>
        public void FlyFish(FishKind kind, Vector3 from, Transform to, float seconds, float height, Action arrived)
        {
            if (kind == FishKind.Squid) Fly(squidTemplate, squidPool, from, to, seconds, height, arrived);
            else if (kind == FishKind.Crab) Fly(crabTemplate, crabPool, from, to, seconds, height, arrived);
            else if (kind == FishKind.Bass) Fly(bassTemplate, bassPool, from, to, seconds, height, arrived);
            else Fly(fishTemplate, fishPool, from, to, seconds, height, arrived);
        }

        public void FlyCoin(Vector3 from, Transform to, float seconds, float height) =>
            Fly(coinTemplate, coinPool, from, to, seconds, height, null);

        private void Fly(Transform template, Stack<Transform> pool, Vector3 from, Transform to, float seconds, float height,
            Action arrived)
        {
            Transform item = pool.Count > 0 ? pool.Pop() : Instantiate(template, transform);
            item.position = from;
            item.gameObject.SetActive(true);
            flights.Add(new Flight
            {
                Item = item,
                Pool = pool,
                From = from,
                To = to,
                Duration = Mathf.Max(0.05f, seconds),
                Height = height,
                Arrived = arrived
            });
        }

        private void Awake()
        {
            fishTemplate.gameObject.SetActive(false);
            bassTemplate.gameObject.SetActive(false);
            crabTemplate.gameObject.SetActive(false);
            squidTemplate.gameObject.SetActive(false);
            coinTemplate.gameObject.SetActive(false);
        }

        private static void Burst(ParticleSystem system, Vector3 position, int count)
        {
            system.transform.position = position;
            system.Emit(count);
        }

        private void LateUpdate()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                flight.Time += Time.deltaTime;
                float t = Mathf.Clamp01(flight.Time / flight.Duration);
                Vector3 position = Vector3.Lerp(flight.From, flight.To.position, t);
                position.y += Mathf.Sin(t * Mathf.PI) * flight.Height;

                Vector3 step = position - flight.Item.position;
                if (step.sqrMagnitude > 0.00001f)
                    flight.Item.rotation = Quaternion.LookRotation(step) * Quaternion.Euler(0f, 0f, t * 360f);
                flight.Item.position = position;

                if (t < 1f) continue;
                flight.Item.gameObject.SetActive(false);
                flight.Pool.Push(flight.Item);
                flights.RemoveAt(i);
                flight.Arrived?.Invoke();
            }
        }
    }
}
