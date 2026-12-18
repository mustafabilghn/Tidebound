using System.Collections.Generic;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Yeni bir satın alma noktası belirince kamera ona bir an bakar: oyuncu sırada neyi nereden alacağını görür. Oyun
    /// durmaz, kontrol oyuncuda kalır. Nokta zaten dibindeyse kamera oynamaz, yalnız adı yazılır. Kayıttan gelen noktalar
    /// gösterilmez. Menü, dalış, sefer ya da başka bir kamera gösterimi sürerken sıra bekler; uzak bölgedeki (ada / ana
    /// liman) nokta oyuncu oraya gelince gösterilir.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public sealed class PadSpotlight : MonoBehaviour
    {
        // Yüklemeden hemen sonra görünen noktalar yeni sayılmaz.
        private const float SettleSeconds = 1f;
        // Satın almanın ve tanka dökülen balıkların görülmesi için bekleme.
        private const float WaitSeconds = 1f;
        // Kameranın noktada kaldığı süre (gidişi dahil) ve oraya ne kadar çabuk vardığı.
        private const float GlanceSeconds = 1.5f;
        private const float GlanceEase = 0.3f;
        private const float ToastSeconds = 2f;
        private const float RestSeconds = 0.8f;
        // Bu kadar yakındaki nokta zaten ekrandadır (çoğu yükseltme az önce alınanın yerinde belirir).
        private const float Beside = 3f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private HarborHud hud;
        [SerializeField] private Aquarium aquarium;
        [SerializeField] private DiveShop shop;

        // Dükkânın iki haberi: tezgâhın kurulması ve denizaltı sekmesinin açılması.
        private const int ShopNews = 2000;
        private const int SubShopNews = 2001;

        private struct News
        {
            public int key;
            public Transform pad;
            public string title;
            public float after;
        }

        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly List<News> waiting = new List<News>();
        private UpgradePad[] upgradePads;
        private AquariumPad[] aquariumPads;
        private float rest;
        private float age;

        private void Start()
        {
            upgradePads = FindObjectsByType<UpgradePad>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            aquariumPads = FindObjectsByType<AquariumPad>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>Bir adım (editörde deneme de bunu çağırır).</summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f || harbor.Restoring) return;
            age += deltaTime;
            Look();
            Next(deltaTime);
        }

        private void Look()
        {
            foreach (UpgradePad pad in upgradePads)
                if (pad.Offering) Notice((int)pad.Upgrade, pad.transform, pad.Title);
            foreach (AquariumPad pad in aquariumPads)
                // Salon, hazine bulunmadan alınamaz: o zamana kadar haber verilmez.
                if (pad.Item >= 0 && (pad.Pad != Aquarium.HallPad || aquarium.TreasureFound))
                    Notice(1000 + pad.Item, pad.transform, pad.Title);
            if (!shop.Available) return;
            Notice(ShopNews, shop.Spot, "Dive Shop");
            if (aquarium.SubReady) Notice(SubShopNews, shop.Spot, "Submarine upgrades at the Dive Shop");
        }

        private void Notice(int key, Transform pad, string title)
        {
            if (seen.Contains(key)) return;
            if (age < SettleSeconds)
            {
                seen.Add(key);
                return;
            }

            foreach (News news in waiting)
                if (news.key == key) return;
            waiting.Add(new News { key = key, pad = pad, title = title, after = age + WaitSeconds });
        }

        private void Next(float deltaTime)
        {
            rest -= deltaTime;
            if (rest > 0f || HarborPlayer.InputBlocked || RewardedAd.Showing || SettingsMenu.Blocking) return;
            if (player.Riding || DiveFish.Diver != null || cameraRig.Busy) return;

            bool onIsland = aquarium.Near(player.transform.position);
            for (int i = 0; i < waiting.Count; i++)
            {
                News news = waiting[i];
                if (news.after > age || aquarium.Near(news.pad.position) != onIsland) continue;
                waiting.RemoveAt(i);
                // Sırasını beklerken alınmış olabilir.
                if (!Offered(news.key)) return;
                seen.Add(news.key);
                hud.Toast($"New: {news.title}", ToastSeconds);
                rest = RestSeconds;
                Vector3 gap = news.pad.position - player.transform.position;
                gap.y = 0f;
                if (gap.magnitude < Beside) return;
                cameraRig.Peek(news.pad.position, GlanceSeconds, 1f, GlanceEase);
                rest += GlanceSeconds;
                return;
            }
        }

        private bool Offered(int key)
        {
            foreach (UpgradePad pad in upgradePads)
                if (pad.Offering && (int)pad.Upgrade == key) return true;
            foreach (AquariumPad pad in aquariumPads)
                if (pad.Item >= 0 && 1000 + pad.Item == key) return true;
            return (key == ShopNews || key == SubShopNews) && shop.Available;
        }
    }
}
