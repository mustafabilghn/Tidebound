using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>
    /// Restoranın mutfağı. Oyuncu mutfak halkasında durunca bekleyen bir siparişi pişirir: malzeme beklenmez,
    /// tabak oyuncunun eline geçer ve masaya yaklaşınca servis edilir. Aşçı yemekleri kendi
    /// pişirip servis rafına koyar; oradan oyuncu ya da garson alır.
    /// </summary>
    public sealed class Restaurant : MonoBehaviour
    {
        private const float Radius = 0.85f;
        private const float ServeReach = 1.55f;
        private const float PickSeconds = 0.35f;
        private const int Kinds = 4;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private RestaurantTable[] tables = new RestaurantTable[0];
        [SerializeField] private Transform kitchen;
        [SerializeField] private Transform marker;
        [SerializeField] private GameObject dial;
        [SerializeField] private Image dialFill;
        [Tooltip("Oyuncunun taşıdığı tabaklar: her yuva için dört yemek (yuva*4 + balık türü).")]
        [SerializeField] private GameObject[] trayDishes = new GameObject[0];
        [SerializeField] private CarryPose pose;
        [Tooltip("Aşçının koyduğu servis rafı: aynı düzen.")]
        [SerializeField] private GameObject[] shelfDishes = new GameObject[0];
        [Tooltip("Sırayla gelen VIP konuklar.")]
        [SerializeField] private VipGuest[] vips = new VipGuest[0];

        private readonly List<RestaurantTable> held = new List<RestaurantTable>();
        private readonly List<RestaurantTable> ready = new List<RestaurantTable>();
        private RestaurantTable chefOrder;
        private float chefTimer;
        private float arrivalTimer;
        private int groupLeft;
        private float groupGap;
        private float progress;
        private RestaurantTable vipTable;
        private float vipTimer;
        private int vipTurn;

        public RestaurantTable HeldTable => held.Count > 0 ? held[0] : null;
        public int ReadyCount => ready.Count;
        /// <summary>VIP konuğun yemeğini beklediği masa; yoksa null.</summary>
        public RestaurantTable VipWaiting =>
            vipTable != null && vipTable.IsVip && vipTable.IsExpecting ? vipTable : null;
        public bool Holds(RestaurantTable table) => held.Contains(table);

        private int ShelfSlots => shelfDishes.Length / Kinds;

        private void OnEnable()
        {
            held.Clear();
            ready.Clear();
            chefOrder = null;
            progress = 0f;
            arrivalTimer = harbor.Config.firstGuestDelay;
            groupLeft = 0;
            vipTable = null;
            vipTimer = harbor.Config.vipFirstDelay;
            ShowTray();
            Show(shelfDishes, ready);
            dial.SetActive(false);
        }

        /// <summary>En uzun süredir bekleyen sıradan sipariş; yoksa null. VIP siparişi yalnız oyuncuya kalır.</summary>
        public RestaurantTable NextCookable()
        {
            RestaurantTable best = null;
            foreach (RestaurantTable table in tables)
                if (table.IsOpenOrder && !table.IsVip && (best == null || table.Waited > best.Waited))
                    best = table;
            return best;
        }

        /// <summary>Garson servis rafındaki en eski tabağı alır; yoksa null.</summary>
        public RestaurantTable TakeReady()
        {
            if (ready.Count == 0) return null;
            RestaurantTable table = ready[0];
            ready.RemoveAt(0);
            Show(shelfDishes, ready);
            return table;
        }

        private void ShowTray()
        {
            Show(trayDishes, held);
            pose.Hold(held.Count);
        }

        /// <summary>
        /// Turist teknesinden konuklar gelir: başta üç kişilik gruplar (birbirinin ardından), More Tables'tan sonra tek
        /// tek; sıklığı süsler ve masa sayısı belirler. Boş masa yoksa sıradaki konuk bir masa boşalınca gelir.
        /// </summary>
        private void WelcomeGuests()
        {
            float interval = harbor.GuestInterval;
            // Yeni yükseltme kalan beklemeyi de kısaltır.
            arrivalTimer = Mathf.Min(arrivalTimer, interval * 1.15f) - Time.deltaTime;

            if (groupLeft > 0)
            {
                groupGap -= Time.deltaTime;
                if (groupGap <= 0f && SeatGuest())
                {
                    groupLeft--;
                    groupGap = harbor.Config.groupGapSeconds;
                }

                return;
            }

            if (arrivalTimer > 0f || !SeatGuest()) return;
            groupLeft = harbor.GuestGroup - 1;
            groupGap = harbor.Config.groupGapSeconds;
            arrivalTimer = interval * Random.Range(0.85f, 1.15f);
        }

        /// <summary>VIP Guests alındıktan sonra ara sıra bir VIP gelir; boşalan ilk masa onundur.</summary>
        private void WelcomeVip()
        {
            if (vips.Length == 0 || !harbor.Owns(UpgradeId.VipGuests)) return;
            vipTimer -= Time.deltaTime;
            if (vipTimer > 0f || vipTable != null && vipTable.IsVip) return;

            RestaurantTable table = FreeTable();
            if (table == null) return;
            vipTable = table;
            table.Welcome(vips[vipTurn++ % vips.Length]);
            sounds.PlayGoal();
            vipTimer = harbor.Config.vipInterval;
        }

        private RestaurantTable FreeTable()
        {
            int free = 0;
            foreach (RestaurantTable table in tables)
                if (table.IsFree) free++;
            if (free == 0) return null;

            int pick = Random.Range(0, free);
            foreach (RestaurantTable table in tables)
                if (table.IsFree && pick-- == 0) return table;
            return null;
        }

        /// <summary>Boş bir masaya konuk gönderir; boş masa yoksa false.</summary>
        private bool SeatGuest()
        {
            RestaurantTable table = FreeTable();
            if (table == null) return false;
            table.Welcome();
            return true;
        }

        private void Update()
        {
            WelcomeVip();
            WelcomeGuests();
            ChefWork();
            PlayerWork();
            Serve();
        }

        private void ChefWork()
        {
            if (!harbor.Owns(UpgradeId.Chef)) return;
            if (chefOrder == null)
            {
                if (ready.Count >= ShelfSlots) return;
                chefOrder = NextCookable();
                if (chefOrder == null) return;
                chefOrder.Claim();
                chefTimer = harbor.Config.chefCookSeconds;
                return;
            }

            chefTimer -= Time.deltaTime;
            if (chefTimer > 0f) return;
            ready.Add(chefOrder);
            Show(shelfDishes, ready);
            effects.Sparkle(kitchen.position + new Vector3(0f, 1.4f, 0.8f), 8);
            chefOrder = null;
        }

        private void PlayerWork()
        {
            Vector3 offset = player.transform.position - kitchen.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= Radius * Radius;
            bool room = held.Count < harbor.Config.plateLimit;
            // Bekleyen VIP öne geçer: raftaki tabaklardan önce onun yemeği pişirilir.
            RestaurantTable special = VipWaiting != null && VipWaiting.IsOpenOrder ? VipWaiting : null;
            RestaurantTable order = special != null ? special : NextCookable();
            bool pick = special == null && ready.Count > 0;
            bool wanted = room && (pick || order != null);

            float pulse = wanted && !inside ? 1f + Mathf.Sin(Time.time * 5f) * 0.07f : 1f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            bool working = inside && wanted && !player.IsMoving;
            dial.SetActive(working);
            if (!working)
            {
                progress = 0f;
                return;
            }

            player.FaceToward(kitchen.position + Vector3.forward);
            progress += Time.deltaTime / (pick ? PickSeconds : harbor.Config.cookSeconds);
            dialFill.fillAmount = Mathf.Clamp01(progress);
            if (progress < 1f) return;

            progress = 0f;
            if (pick)
            {
                held.Add(ready[0]);
                ready.RemoveAt(0);
                Show(shelfDishes, ready);
            }
            else
            {
                order.Claim();
                held.Add(order);
                effects.Sparkle(kitchen.position + new Vector3(0f, 1.4f, 0.8f), 14);
            }

            ShowTray();
            sounds.PlayTransfer(held.Count);
        }

        private void Serve()
        {
            for (int i = held.Count - 1; i >= 0; i--)
            {
                RestaurantTable table = held[i];
                Vector3 offset = player.transform.position - table.transform.position;
                offset.y = 0f;
                if (offset.sqrMagnitude > ServeReach * ServeReach) continue;
                if (!table.Serve()) table.Release();
                held.RemoveAt(i);
                ShowTray();
            }
        }

        private static void Show(GameObject[] dishes, List<RestaurantTable> orders)
        {
            for (int i = 0; i < dishes.Length; i++)
            {
                int slot = i / Kinds;
                dishes[i].SetActive(slot < orders.Count && (int)orders[slot].Kind == i % Kinds);
            }
        }
    }
}
