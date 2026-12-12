using UnityEngine;

namespace Tidebound
{
    public enum FishSource
    {
        Basket,
        Counter,
        /// <summary>Oyuncunun kayığındaki kalamar ambarı.</summary>
        Hold
    }

    /// <summary>
    /// Balıkların görünür yığını: oyuncunun sepeti, kayığının ambarı veya bir satış tezgâhı. Sayı gösterilmez;
    /// miktar balıklardan anlaşılır.
    /// </summary>
    public sealed class FishStack : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private FishSource source;
        [Tooltip("Tezgâhın sattığı tür; sepette kullanılmaz (sepet hepsini taşır).")]
        [SerializeField] private FishKind kind;
        [SerializeField] private Transform body;
        [SerializeField] private Transform mouth;
        [SerializeField] private GameObject[] fishSlots = new GameObject[0];
        [Header("Yalnızca sepette: her tür kendi görünümüyle durur")]
        [SerializeField] private Mesh fishMesh;
        [SerializeField] private Material[] sardineLook = new Material[0];
        [SerializeField] private Material[] bassLook = new Material[0];
        [SerializeField] private Mesh crabMesh;
        [SerializeField] private Material[] crabLook = new Material[0];
        [SerializeField] private Mesh squidMesh;
        [SerializeField] private Material[] squidLook = new Material[0];
        [Tooltip("Pack Basket ile balıkların yeni yerleri.")]
        [SerializeField] private Vector3[] packPlaces = new Vector3[0];

        private Renderer[] slotRenderers;
        private MeshFilter[] slotMeshes;
        private Quaternion[] fishTurns;
        private int inFlight;
        private float bounce;
        private int painted = -1;
        private bool packed;

        public Transform Mouth => mouth;

        private int Count => source == FishSource.Basket ? harbor.Carried
            : source == FishSource.Hold ? harbor.Hold
            : harbor.CounterOf(kind);

        /// <summary>Stoğa zaten eklenmiş bir balığın buraya uçuşunu gösterir.</summary>
        public void Receive(FishKind fish, Vector3 from, float seconds, float height = 1.4f)
        {
            inFlight++;
            effects.FlyFish(fish, from, mouth, seconds, height, () =>
            {
                inFlight = Mathf.Max(0, inFlight - 1);
                bounce = 1f;
            });
        }

        private void Awake()
        {
            slotRenderers = new Renderer[fishSlots.Length];
            slotMeshes = new MeshFilter[fishSlots.Length];
            fishTurns = new Quaternion[fishSlots.Length];
            for (int i = 0; i < fishSlots.Length; i++)
            {
                slotRenderers[i] = fishSlots[i].GetComponent<Renderer>();
                slotMeshes[i] = fishSlots[i].GetComponent<MeshFilter>();
                fishTurns[i] = fishSlots[i].transform.localRotation;
            }
        }

        private void Update()
        {
            int shown = Mathf.Clamp(Count - inFlight, 0, fishSlots.Length);
            for (int i = 0; i < fishSlots.Length; i++)
                if (fishSlots[i].activeSelf != i < shown) fishSlots[i].SetActive(i < shown);

            if (source == FishSource.Basket)
            {
                if (!packed && harbor.Owns(UpgradeId.PackBasket)) Repack();
                PaintBasket();
            }

            bounce = Mathf.MoveTowards(bounce, 0f, Time.deltaTime * 5f);
            float squash = Mathf.Sin(bounce * Mathf.PI) * 0.1f;
            body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
        }

        /// <summary>Sırt küfesinde balıklar ağız hizasından başlayıp çift sıra dizilir.</summary>
        private void Repack()
        {
            packed = true;
            for (int i = 0; i < fishSlots.Length && i < packPlaces.Length; i++)
                fishSlots[i].transform.localPosition = packPlaces[i];
        }

        /// <summary>Altta sardalyalar, sonra levrekler, yengeçler ve (yalnız vinçten gelen) kalamarlar.</summary>
        private void PaintBasket()
        {
            int sardines = Both(FishKind.Sardine);
            int bass = Both(FishKind.Bass);
            int crabs = Both(FishKind.Crab);
            int squid = harbor.CraneCarried(FishKind.Squid);
            int state = ((sardines * 32 + bass) * 32 + crabs) * 32 + squid;
            if (state == painted) return;
            painted = state;

            for (int i = 0; i < slotRenderers.Length; i++)
            {
                bool inky = i >= sardines + bass + crabs && i < sardines + bass + crabs + squid;
                bool crab = !inky && i >= sardines + bass;
                slotMeshes[i].sharedMesh = inky ? squidMesh : crab ? crabMesh : fishMesh;
                slotRenderers[i].sharedMaterials = inky ? squidLook : crab ? crabLook : i < sardines ? sardineLook : bassLook;
                // Balık ve kalamar yan yatar, yengeç düz durur.
                fishSlots[i].transform.localRotation =
                    crab ? Quaternion.Euler(i % 2 == 0 ? 12f : -10f, i * 67f, 0f) : fishTurns[i];
            }
        }

        private int Both(FishKind fish) => harbor.CarriedOf(fish) + harbor.CraneCarried(fish);
    }
}
