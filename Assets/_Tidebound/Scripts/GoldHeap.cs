using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidebound
{
    /// <summary>
    /// Akvaryum ziyaretçilerinin bıraktığı altın: biriktikçe büyüyen bir para tepesi. Oyuncu tepeye gelince paralar
    /// tepeden eksilip sepetine yağar; tepe ne kadar büyükse toplamak o kadar sürer. Yarıda ayrılırsa kalanı yerinde durur.
    /// </summary>
    public sealed class GoldHeap : MonoBehaviour
    {
        /// <summary>Tepedeki para sayısı, altının karekökü ile büyür: her bekleyiş görünür, büyük gelirde tepe dağ olur.</summary>
        private const float CoinsPerRootGold = 0.25f;
        private const int FewestCoins = 3;
        private const float ShortestCollect = 0.35f;
        private const float LongestCollect = 4.5f;
        private const float TickEvery = 0.05f;
        // Para sesinin üç notası 0,24 sn sürer: sonraki onlar bitince başlar.
        private const float SoundEvery = 0.24f;
        private const float Reach = 0.55f;

        [SerializeField] private Harbor harbor;
        [SerializeField] private FishKind kind;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborHud hud;
        [Tooltip("Paraların hepsi, tepeye eklendikleri sırayla tek mesh'te; çizilen kısım altınla büyür.")]
        [SerializeField] private MeshFilter coins;
        [SerializeField] private Transform marker;
        [Tooltip("Tepenin ucu: ziyaretçilerin attığı para buraya uçar.")]
        [SerializeField] private Transform top;
        [SerializeField] private Transform label;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Transform playerPocket;
        [Tooltip("İlk n para çizildiğinde tepenin yarıçapı.")]
        [SerializeField] private float[] radii = new float[0];
        [Tooltip("İlk n para çizildiğinde tepenin yüksekliği.")]
        [SerializeField] private float[] heights = new float[0];

        private Mesh mesh;
        private SubMeshDescriptor[] parts;
        private float soundIn;
        private int shown = -1;
        private int lastAmount = -1;
        private int written = -1;
        private float bounce;
        private float punch;
        // Dünya yazısının kurulumdaki küçük ölçeği: büyütmeler bunun üstüne uygulanır.
        private Vector3 labelScale;

        private bool collecting;
        private float progress;
        private float duration;
        private int startAmount;
        private float startRadius;
        private int left;
        private int collected;
        private float tickIn;
        private int ticks;

        public int Coins => radii.Length;

        private void Awake()
        {
            Prepare();
        }

        // Asıl mesh asset'i değişmesin diye kopyası çizilir.
        private void Prepare()
        {
            if (mesh != null) return;
            labelScale = label.localScale;
            mesh = Instantiate(coins.sharedMesh);
            coins.sharedMesh = mesh;
            parts = new SubMeshDescriptor[mesh.subMeshCount];
            for (int i = 0; i < parts.Length; i++) parts[i] = mesh.GetSubMesh(i);
        }

        /// <summary>Bu kadar altın kaç para olarak görünür.</summary>
        public int CoinsFor(int amount) => amount <= 0 ? 0
            : Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(amount) * CoinsPerRootGold), FewestCoins, Coins);

        /// <summary>Tepeyi verilen para sayısında çizer (editörde önizleme de bunu çağırır).</summary>
        public void Show(int count)
        {
            Prepare();
            count = Mathf.Clamp(count, 0, Coins);
            if (count == shown) return;
            shown = count;
            coins.gameObject.SetActive(count > 0);
            for (int i = 0; i < parts.Length; i++)
            {
                SubMeshDescriptor part = parts[i];
                part.indexCount = parts[i].indexCount / Coins * count;
                mesh.SetSubMesh(i, part, MeshUpdateFlags.DontRecalculateBounds);
            }

            float height = count > 0 ? heights[count - 1] : 0f;
            top.localPosition = new Vector3(0f, height, 0f);
            label.position = transform.position + Vector3.up * (height + 0.85f);
        }

        private float Radius => shown > 0 ? radii[shown - 1] : 0.5f;

        private void Update() => Step(Time.deltaTime);

        /// <summary>Tepeyi ve toplamayı ilerletir (editörde önizleme de bunu çağırır).</summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            int amount = harbor.MoneyOf(kind);
            if (collecting) Collect(deltaTime);
            else if (lastAmount >= 0 && amount > lastAmount) bounce = 1f;
            amount = harbor.MoneyOf(kind);
            lastAmount = amount;
            Show(CoinsFor(amount));

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (!collecting && amount > 0 && !player.Riding && !HarborPlayer.InputBlocked && distance <= Radius + Reach) Begin(amount);
            else if (collecting && (player.Riding || distance > startRadius + Reach + 0.3f)) End(false);

            // Para düşünce tepe hoplar, toplanırken titrer.
            bounce = Mathf.MoveTowards(bounce, 0f, deltaTime * 3.5f);
            punch = Mathf.MoveTowards(punch, 0f, deltaTime * 6f);
            float squash = Mathf.Sin(bounce * Mathf.PI) * 0.07f + (collecting ? Mathf.Sin(Time.time * 34f) * 0.025f : 0f);
            coins.transform.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f);
            float pulse = amount > 0 ? 1f + Mathf.Sin(Time.time * 5f) * 0.05f : 1f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            bool visible = amount > 0 || collecting;
            if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
            label.localScale = labelScale * (collecting ? 1.2f + punch * 0.25f : 1f);
            int number = collecting ? collected : amount;
            if (number != written)
            {
                written = number;
                labelText.text = collecting ? $"+{GoldText.Short(number)}" : $"{GoldText.Short(number)} Gold";
            }
        }

        private void Begin(int amount)
        {
            collecting = true;
            progress = 0f;
            startAmount = left = amount;
            startRadius = Radius;
            duration = Mathf.Lerp(ShortestCollect, LongestCollect, CoinsFor(amount) / (float)Coins);
            collected = 0;
            tickIn = 0f;
            soundIn = 0f;
            written = -1;
        }

        private void Collect(float deltaTime)
        {
            progress = Mathf.Min(1f, progress + deltaTime / duration);
            // Kalan altın karesel azalır: böylece tepedeki paralar (karekök) eşit hızla eksilir.
            int next = Mathf.CeilToInt(startAmount * (1f - progress) * (1f - progress));
            // Toplarken gelen ödemeler son adımda birlikte alınır.
            collected += harbor.CollectMoney(kind, progress >= 1f ? int.MaxValue : Mathf.Max(0, left - next));
            left = next;

            tickIn -= deltaTime;
            if (tickIn <= 0f)
            {
                tickIn = TickEvery;
                Tick();
            }

            soundIn -= deltaTime;
            if (soundIn <= 0f)
            {
                // Tezgâhlardaki para sesinin aynısı, toplama sürdükçe art arda.
                soundIn = SoundEvery;
                sounds.PlayCoins();
            }

            if (harbor.MoneyOf(kind) == 0) End(true);
        }

        // Bir adım: tepeden iki para sepete uçar.
        private void Tick()
        {
            ticks++;
            punch = 1f;
            for (int i = 0; i < 2; i++)
            {
                Vector2 at = Random.insideUnitCircle * Radius;
                float height = shown > 0 ? heights[shown - 1] * (1f - at.magnitude / Mathf.Max(0.1f, Radius)) : 0f;
                Vector3 from = transform.position + new Vector3(at.x, height + 0.1f, at.y);
                effects.FlyCoin(from, playerPocket, Random.Range(0.26f, 0.42f), Random.Range(0.7f, 1.6f));
            }

            if (ticks % 4 == 0) effects.Sparkle(top.position + Vector3.up * 0.15f, 7);
        }

        private void End(bool everything)
        {
            collecting = false;
            written = -1;
            if (collected <= 0) return;
            Vector3 above = player.transform.position + Vector3.up * 2.4f;
            hud.Popup(above, $"+{GoldText.Short(collected)} Gold", HarborHud.GoldColor, everything ? 1.8f : 1.25f);
            if (!everything) return;
            effects.Sparkle(player.transform.position + Vector3.up * 1.2f, 60);
        }
    }
}
