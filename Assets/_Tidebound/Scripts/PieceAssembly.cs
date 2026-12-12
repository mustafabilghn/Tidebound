using System;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Tek mesh olarak çizilmiş bir yapıyı parça parça kurar. Her parça yukarıdan, yana savrulmuş ve dönerek gelir,
    /// Parçalar giderek hızlanan bir ritimle üst üste gelir.
    /// Parçaların köşe sınırları (ends) sahne kurulurken not edilir; yapım sırasında yalnız köşeler oynatılır.
    /// </summary>
    public sealed class PieceAssembly
    {
        private const float FlySeconds = 0.42f;
        // Ritim: 1'den küçük değer başta seyrek, sonda sık parça getirir.
        private const float Rhythm = 0.85f;

        private readonly MeshFilter model;
        private readonly int[] ends;
        private readonly float drop;
        private readonly float seconds;
        private readonly Mesh finished;
        private readonly Mesh working;
        private readonly Vector3[] rest;
        private readonly Vector3[] shape;
        private readonly Vector3[] centres;
        private readonly float[] starts;
        private readonly Vector3[] scatter;
        private readonly Vector3[] axes;
        private float time;
        private int landed;
        private int settled;

        public int Count => ends.Length;
        public float Seconds => seconds;

        public PieceAssembly(MeshFilter model, int[] ends, float drop, float seconds)
        {
            this.model = model;
            this.ends = ends;
            this.drop = drop;
            this.seconds = seconds;
            finished = model.sharedMesh;
            working = UnityEngine.Object.Instantiate(finished);
            working.MarkDynamic();
            rest = finished.vertices;
            shape = new Vector3[rest.Length];
            centres = new Vector3[ends.Length];
            starts = new float[ends.Length];
            scatter = new Vector3[ends.Length];
            axes = new Vector3[ends.Length];
            var random = new System.Random(7 + ends.Length);
            for (int i = 0; i < ends.Length; i++)
            {
                int from = i == 0 ? 0 : ends[i - 1];
                var box = new Bounds(rest[from], Vector3.zero);
                for (int v = from + 1; v < ends[i]; v++) box.Encapsulate(rest[v]);
                centres[i] = box.center;
                for (int v = from; v < ends[i]; v++) shape[v] = box.center;

                float x = ends.Length > 1 ? i / (float)(ends.Length - 1) : 0f;
                starts[i] = Mathf.Max(0f, seconds - FlySeconds) * Mathf.Pow(x, Rhythm);
                scatter[i] = new Vector3((float)random.NextDouble() * 2f - 1f, 0f, (float)random.NextDouble() * 2f - 1f) * 2.2f;
                axes[i] = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() + 0.3f, (float)random.NextDouble() - 0.5f)
                    .normalized;
            }

            working.vertices = shape;
            model.sharedMesh = working;
        }

        /// <summary>
        /// İlerletir. Bir parça yerine çakılınca <paramref name="landedAt"/> (dünya konumu, sıra, parça büyüklüğü) çağrılır.
        /// Bütün parçalar oturunca true.
        /// </summary>
        public bool Tick(float deltaTime, Action<Vector3, int, float> landedAt)
        {
            time += deltaTime;
            for (int i = settled; i < ends.Length; i++)
            {
                float t = (time - starts[i]) / FlySeconds;
                if (t <= 0f) break;
                Vector3 centre = centres[i];
                int from = i == 0 ? 0 : ends[i - 1];
                if (t < 1f)
                {
                    // Düşüş hızlanır; yana ve dönerek gelir, yaklaştıkça düzelir.
                    float fall = (1f - t) * (1f - t);
                    Vector3 offset = Vector3.up * (drop * fall) + scatter[i] * fall;
                    Quaternion spin = Quaternion.AngleAxis(fall * 25f, axes[i]);
                    float scale = Mathf.Lerp(0.4f, 1f, Mathf.Min(1f, t * 1.6f));
                    for (int v = from; v < ends[i]; v++)
                        shape[v] = centre + offset + spin * ((rest[v] - centre) * scale);
                    continue;
                }

                for (int v = from; v < ends[i]; v++) shape[v] = rest[v];
                if (i == settled) settled++;
            }

            working.vertices = shape;
            working.RecalculateBounds();

            while (landed < ends.Length && time >= starts[landed] + FlySeconds)
            {
                int from = landed == 0 ? 0 : ends[landed - 1];
                var box = new Bounds(rest[from], Vector3.zero);
                for (int v = from + 1; v < ends[landed]; v++) box.Encapsulate(rest[v]);
                landedAt?.Invoke(model.transform.TransformPoint(centres[landed]),
                    landed, box.size.magnitude);
                landed++;
            }

            if (settled < ends.Length) return false;
            Finish();
            return true;
        }

        /// <summary>Hemen bitmiş hâle getirir (kayıttan yükleme ya da yapımın kesilmesi).</summary>
        public void Finish()
        {
            if (model != null) model.sharedMesh = finished;
            if (working != null) UnityEngine.Object.Destroy(working);
        }
    }
}
