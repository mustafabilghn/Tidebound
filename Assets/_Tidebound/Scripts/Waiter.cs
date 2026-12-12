using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Garson: servis rafından tabak alır, masalar arasından yürüyüp götürür ve yerine döner. Bigger Tray ile iki
    /// tabak alıp iki masaya sırayla uğrar.
    /// </summary>
    public sealed class Waiter : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        /// <summary>Yürüme animasyonunun adımının uyduğu hız.</summary>
        private const float StrideSpeed = 3.4f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private Restaurant restaurant;
        [SerializeField] private Transform model;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform home;
        [Tooltip("Mutfaktan terasa inen koridorun x değeri.")]
        [SerializeField] private float corridorX;
        [Tooltip("Masa sıraları arasındaki koridorun z değeri.")]
        [SerializeField] private float aisleZ;
        [Tooltip("Taşıdığı tabaklar: yuva*4 + balık türü.")]
        [SerializeField] private GameObject[] dishes = new GameObject[0];
        [SerializeField] private CarryPose pose;

        private readonly Queue<Vector3> path = new Queue<Vector3>();
        private readonly List<RestaurantTable> plates = new List<RestaurantTable>();
        private bool returning;

        private void OnEnable()
        {
            path.Clear();
            plates.Clear();
            returning = false;
            transform.position = home.position;
            ShowPlates();
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (path.Count > 0)
            {
                Walk(deltaTime);
                return;
            }

            animator.SetFloat(SpeedId, 0f, 0.08f, deltaTime);
            animator.speed = 1f;
            if (plates.Count > 0)
            {
                Deliver();
                return;
            }

            returning = false;
            Load();
        }

        /// <summary>Raftaki tabaklardan taşıyabildiği kadarını alıp ilk masaya yola çıkar.</summary>
        private void Load()
        {
            while (plates.Count < harbor.WaiterPlates)
            {
                RestaurantTable table = restaurant.TakeReady();
                if (table == null) break;
                plates.Add(table);
            }

            if (plates.Count == 0) return;
            ShowPlates();
            // Mutfaktan terasa koridordan inilir.
            Enqueue(corridorX, home.position.z);
            Enqueue(corridorX, aisleZ);
            WalkTo(plates[0]);
        }

        private void Deliver()
        {
            RestaurantTable table = plates[0];
            if (!table.Serve()) table.Release();
            plates.RemoveAt(0);
            ShowPlates();

            Enqueue(transform.position.x, aisleZ);
            if (plates.Count > 0)
            {
                WalkTo(plates[0]);
                return;
            }

            Enqueue(corridorX, aisleZ);
            Enqueue(corridorX, home.position.z);
            Enqueue(home.position.x, home.position.z);
            returning = true;
        }

        /// <summary>Koridordan masanın hizasına gelip masanın koridora bakan yanında durur.</summary>
        private void WalkTo(RestaurantTable table)
        {
            Vector3 at = table.transform.position;
            Enqueue(at.x, aisleZ);
            Enqueue(at.x, Mathf.MoveTowards(at.z, aisleZ, 0.55f));
        }

        private void Enqueue(float x, float z) => path.Enqueue(new Vector3(x, home.position.y, z));

        private void Walk(float deltaTime)
        {
            Vector3 offset = path.Peek() - transform.position;
            offset.y = 0f;
            float speed = harbor.WaiterSpeed * (returning ? 1.15f : 1f);
            float step = speed * deltaTime;
            if (offset.magnitude <= step)
            {
                transform.position = path.Dequeue();
                return;
            }

            transform.position += offset.normalized * step;
            model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(offset), 720f * deltaTime);
            animator.SetFloat(SpeedId, 1f, 0.08f, deltaTime);
            animator.speed = Mathf.Max(0.45f, speed / StrideSpeed);
        }

        private void ShowPlates()
        {
            for (int i = 0; i < dishes.Length; i++)
            {
                int slot = i / 4;
                dishes[i].SetActive(slot < plates.Count && (int)plates[slot].Kind == i % 4);
            }

            pose.Hold(plates.Count);
        }
    }
}
