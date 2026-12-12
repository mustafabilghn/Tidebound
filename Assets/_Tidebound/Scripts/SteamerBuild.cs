using UnityEngine;

namespace Tidebound
{
    public enum SteamerPart
    {
        Ribs,
        Hull,
        Cabin,
        Funnel
    }

    /// <summary>
    /// Tersanedeki vapur gözün önünde kurulur: kaburgalar, gövde tahtaları, kamara duvarları ve baca plakaları
    /// tek tek gelip yerine oturur. Her aşama tek bir meshtir; yapım sırasında yalnız parçalarının köşeleri oynatılır.
    /// Baca bitince ışıklar yanar, duman çıkar ve düdük çalar.
    /// </summary>
    public sealed class SteamerBuild : MonoBehaviour
    {
        private const float FlySeconds = 0.4f;
        private const float PuffSeconds = 3.2f;
        // Kaburgalar, gövde, kamara, baca.
        private static readonly float[] BuildSeconds = { 2.4f, 9f, 6.5f, 4.5f };

        [SerializeField] private PierExpansion yard;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [Tooltip("Geminin sallanan kökü.")]
        [SerializeField] private Transform ship;
        [Tooltip("Kaburgalar, gövde, kamara, baca (SteamerPart sırasıyla).")]
        [SerializeField] private MeshFilter[] models = new MeshFilter[0];
        [Tooltip("Her aşamada parçaların bittiği köşe numaraları, yapım sırasıyla.")]
        [SerializeField] private int[] ribEnds = new int[0];
        [SerializeField] private int[] hullEnds = new int[0];
        [SerializeField] private int[] cabinEnds = new int[0];
        [SerializeField] private int[] funnelEnds = new int[0];
        [SerializeField] private GameObject lights;
        [Tooltip("Bacadan çıkan duman topakları; ilk konumları baca ağzıdır.")]
        [SerializeField] private Transform[] puffs = new Transform[0];

        private readonly bool[] done = new bool[4];

        /// <summary>Baca bitti: gemi yola çıkmaya hazır.</summary>
        public bool Sailable => done[(int)SteamerPart.Funnel];
        private Vector3 funnelMouth;
        private int building = -1;
        private int landed;
        private float time;
        private float jolt;
        private float joltAt = -100f;
        private int[] ends;
        private Mesh finished;
        private Mesh working;
        private Vector3[] rest;
        private Vector3[] shape;
        private Vector3[] centres;

        private void Awake()
        {
            foreach (MeshFilter model in models) model.gameObject.SetActive(false);
            lights.SetActive(false);
            funnelMouth = puffs.Length > 0 ? puffs[0].localPosition : Vector3.zero;
            foreach (Transform puff in puffs) puff.gameObject.SetActive(false);
        }

        /// <summary>Aşamayı parça parça kurmaya başlar; yapımın kaç saniye süreceğini döndürür.</summary>
        public float Place(SteamerPart part)
        {
            Complete();
            if (part == SteamerPart.Hull && !done[(int)SteamerPart.Ribs]) Show(SteamerPart.Ribs);
            Begin(part);
            return BuildSeconds[(int)part];
        }

        /// <summary>Kayıttan yüklerken: aşama animasyonsuz, bitmiş gelir.</summary>
        public void PlaceNow(SteamerPart part)
        {
            Complete();
            Show(part);
        }

        private void Show(SteamerPart part)
        {
            done[(int)part] = true;
            bool covered = part == SteamerPart.Ribs && done[(int)SteamerPart.Hull];
            models[(int)part].gameObject.SetActive(!covered);
            if (part == SteamerPart.Hull) models[(int)SteamerPart.Ribs].gameObject.SetActive(false);
            if (part == SteamerPart.Funnel) lights.SetActive(true);
        }

        private void Begin(SteamerPart part)
        {
            building = (int)part;
            time = 0f;
            landed = 0;
            ends = part == SteamerPart.Ribs ? ribEnds
                : part == SteamerPart.Hull ? hullEnds
                : part == SteamerPart.Cabin ? cabinEnds
                : funnelEnds;

            finished = models[building].sharedMesh;
            working = Instantiate(finished);
            working.MarkDynamic();
            rest = finished.vertices;
            shape = new Vector3[rest.Length];
            centres = new Vector3[ends.Length];
            for (int i = 0; i < ends.Length; i++)
            {
                int from = i == 0 ? 0 : ends[i - 1];
                var box = new Bounds(rest[from], Vector3.zero);
                for (int v = from + 1; v < ends[i]; v++) box.Encapsulate(rest[v]);
                centres[i] = box.center;
                // Sırası gelmeyen parça tek noktaya toplanır, görünmez.
                for (int v = from; v < ends[i]; v++) shape[v] = box.center;
            }

            working.vertices = shape;
            models[building].sharedMesh = working;
            models[building].gameObject.SetActive(true);
        }

        // Yapımdaki aşamayı hemen bitmiş hâline getirir.
        private void Complete()
        {
            if (building < 0) return;
            var part = (SteamerPart)building;
            models[building].sharedMesh = finished;
            Destroy(working);
            building = -1;
            Show(part);
        }

        private void Update()
        {
            if (building < 0 && yard.IsOpen && !done[(int)SteamerPart.Ribs] && !done[(int)SteamerPart.Hull])
                Begin(SteamerPart.Ribs);
            if (building >= 0) Assemble();
            if (done[(int)SteamerPart.Hull]) Float();
            if (lights.activeSelf) Smoke();
        }

        private void Assemble()
        {
            time += Time.deltaTime;
            int count = ends.Length;
            float step = (BuildSeconds[building] - FlySeconds) / Mathf.Max(1, count - 1);

            for (int i = landed; i < count; i++)
            {
                float t = (time - i * step) / FlySeconds;
                if (t <= 0f) break;
                t = Mathf.Min(t, 1f);
                // Parça dışarıdan ve yukarıdan gelir, hızlanarak yerine oturur.
                Vector3 centre = centres[i];
                float side = Mathf.Abs(centre.x) > 0.25f ? Mathf.Sign(centre.x) : 0f;
                Vector3 offset = new Vector3(side * 1.1f, 1.4f, 0f) * (1f - t * t);
                float scale = Mathf.Lerp(0.4f, 1f, t * 2f);
                for (int v = i == 0 ? 0 : ends[i - 1]; v < ends[i]; v++)
                    shape[v] = t >= 1f ? rest[v] : centre + offset + (rest[v] - centre) * scale;
            }

            working.vertices = shape;

            while (landed < count && time >= landed * step + FlySeconds)
            {
                Vector3 at = models[building].transform.TransformPoint(centres[landed]);
                sounds.PlayKnock(at, Mathf.Lerp(0.85f, 1.3f, landed / (float)count));
                if (landed % 7 == 3) effects.Sparkle(at, 4);
                landed++;
            }

            if (landed < count) return;
            var part = (SteamerPart)building;
            Complete();
            Celebrate(part);
        }

        private void Celebrate(SteamerPart part)
        {
            if (part == SteamerPart.Ribs) return;
            jolt = part == SteamerPart.Hull ? 1f : 0.45f;
            joltAt = Time.time;

            if (part == SteamerPart.Hull)
            {
                for (int i = 0; i < 8; i++)
                {
                    float side = i % 2 == 0 ? -1.9f : 1.9f;
                    effects.Splash(ship.TransformPoint(new Vector3(side, 0.05f, -3f + i / 2 * 2f)), 14);
                }

                sounds.PlaySplash(ship.position);
            }

            for (int i = 0; i < 4; i++)
                effects.Sparkle(ship.TransformPoint(new Vector3(0f, part == SteamerPart.Hull ? 1.6f : 3.6f, -3f + i * 2f)), 14);

            if (part == SteamerPart.Funnel) sounds.PlayHorn();
            else sounds.PlayGoal();
        }

        // Suda hafifçe sallanır; yeni bir aşama bitince ağırlığıyla bir kez yaylanır.
        private void Float()
        {
            float since = Time.time - joltAt;
            float shake = since < 4f ? jolt * Mathf.Exp(-since * 1.4f) : 0f;
            ship.localPosition = Vector3.up * (Mathf.Sin(Time.time * 1.3f) * 0.05f - shake * Mathf.Sin(since * 7f) * 0.18f);
            ship.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.9f) * 1.1f + shake * Mathf.Sin(since * 5f) * 4f);
        }

        private void Smoke()
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                float t = Mathf.Repeat(Time.time / PuffSeconds + i / (float)puffs.Length, 1f);
                puffs[i].gameObject.SetActive(true);
                puffs[i].localPosition = funnelMouth + new Vector3(Mathf.Sin(t * 5f + i) * 0.15f, t * 2.4f, -t * 2f);
                puffs[i].localScale = Vector3.one * (Mathf.Sin(t * Mathf.PI) * (0.5f + t * 0.8f) + 0.01f);
            }
        }
    }
}
