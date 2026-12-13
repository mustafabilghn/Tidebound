using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ufuk adasındaki denizaltı alanı: önce iskele kurulur, sonra denizaltı suyun üstünde üç aşamada parça parça yükselir
    /// (gövde, cam kubbe, motor ve farlar). Satın almayı <see cref="Aquarium"/> yapar; burası yalnız görünümü kurar.
    /// </summary>
    public sealed class SubmarineYard : MonoBehaviour
    {
        /// <summary>İskele, gövde, cam kubbe, motor ve farlar.</summary>
        public const int Stages = 4;

        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private WalkArea walkArea;
        [Tooltip("Aşamaların tek meshleri sırasıyla: iskele, gövde, cam kubbe, motor.")]
        [SerializeField] private MeshFilter[] models = new MeshFilter[0];
        [SerializeField] private int[] dockEnds = new int[0];
        [SerializeField] private int[] hullEnds = new int[0];
        [SerializeField] private int[] domeEnds = new int[0];
        [SerializeField] private int[] engineEnds = new int[0];
        [Tooltip("Motor oturunca beliren pervane ve far camları.")]
        [SerializeField] private GameObject[] finishing = new GameObject[0];
        [Tooltip("Suda hafifçe sallanan denizaltı.")]
        [SerializeField] private Transform craft;

        [Tooltip("İskele kurulurken kameranın baktığı yer.")]
        [SerializeField] private Transform dockView;

        private PieceAssembly assembly;
        private int owned;
        private int shown;
        private float pause;
        private Vector3 rest;
        private Quaternion restRotation;

        /// <summary>Alınan her aşama yerine oturdu.</summary>
        public bool Settled => assembly == null && shown >= owned;

        private void Awake()
        {
            foreach (MeshFilter model in models) model.gameObject.SetActive(false);
            foreach (GameObject item in finishing) item.SetActive(false);
            rest = craft.localPosition;
            restRotation = craft.localRotation;
        }

        /// <summary>Alınan aşama sayısını bildirir; <paramref name="animate"/> yeni alımda, kayıttan yüklerken kapalıdır.</summary>
        public void Show(int stages, bool animate)
        {
            owned = stages;
            walkArea.SubOpen = stages > 0;
            if (animate)
            {
                pause = 0.3f;
                return;
            }

            for (int i = 0; i < stages; i++) models[i].gameObject.SetActive(true);
            shown = stages;
            if (stages >= Stages)
                foreach (GameObject item in finishing) item.SetActive(true);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            craft.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * 0.06f);
            craft.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(Time.time * 0.9f) * 1.2f, 0f, Mathf.Sin(Time.time * 1.1f) * 1.8f);

            if (assembly == null)
            {
                if (shown >= owned) return;
                pause -= deltaTime;
                if (pause > 0f) return;
                int[] ends = shown == 0 ? dockEnds : shown == 1 ? hullEnds : shown == 2 ? domeEnds : engineEnds;
                models[shown].gameObject.SetActive(true);
                assembly = new PieceAssembly(models[shown], ends, shown == 0 ? 4f : 5f, shown == 1 ? 3.2f : 2.2f);
            }

            // Kamera yapılana bakar: ilk aşamada iskele, sonra denizaltı.
            Vector3 look = shown == 0 ? dockView.position : craft.position + Vector3.up * 0.5f;
            cameraRig.Peek(look, 0.8f, 1.15f);
            if (!assembly.Tick(deltaTime, Landed)) return;
            assembly = null;
            shown++;
            pause = 0.25f;
            if (shown < Stages) return;
            foreach (GameObject item in finishing) item.SetActive(true);
            effects.Sparkle(craft.position + Vector3.up, 30);
            sounds.PlayGoal();
        }

        private void Landed(Vector3 at, int index, float size)
        {
            float progress = assembly == null ? 1f : index / (float)Mathf.Max(1, assembly.Count - 1);
            float weight = size > 3f ? 0.65f : size > 1.5f ? 0.8f : 1f;
            sounds.PlayKnock(at, Mathf.Lerp(0.85f, 1.3f, progress) * weight);
        }
    }
}
