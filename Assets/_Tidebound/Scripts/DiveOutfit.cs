using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Dalış kıyafeti: oyuncunun karakter parçalarını dalarken dalış mesh'leriyle değiştirir, çıkınca üstündekini
    /// (hızlı çizmeler dahil) olduğu gibi geri verir.
    /// </summary>
    public sealed class DiveOutfit : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer[] parts = new SkinnedMeshRenderer[0];
        [Tooltip("Parçalarla aynı sırada dalış mesh'leri.")]
        [SerializeField] private Mesh[] meshes = new Mesh[0];
        [SerializeField] private Material suit;
        [Tooltip("Maskenin camı; mesh'in ikinci alt parçası.")]
        [SerializeField] private Material glass;

        private Mesh[] dryMeshes;
        private Material[][] dryMaterials;
        private Bounds[] dryBounds;
        private bool worn;

        public void Wear(bool wear)
        {
            if (wear == worn) return;
            worn = wear;
            if (wear)
            {
                dryMeshes = new Mesh[parts.Length];
                dryMaterials = new Material[parts.Length][];
                dryBounds = new Bounds[parts.Length];
            }

            for (int i = 0; i < parts.Length; i++)
            {
                SkinnedMeshRenderer part = parts[i];
                if (wear)
                {
                    dryMeshes[i] = part.sharedMesh;
                    dryMaterials[i] = part.sharedMaterials;
                    dryBounds[i] = part.localBounds;
                    part.sharedMesh = meshes[i];
                    part.sharedMaterials = meshes[i].subMeshCount > 1 ? new[] { suit, glass } : new[] { suit };
                    // Paletler ve tüp özgün sınırların dışına taşar.
                    Bounds bounds = dryBounds[i];
                    bounds.Expand(1.2f);
                    part.localBounds = bounds;
                }
                else
                {
                    part.sharedMesh = dryMeshes[i];
                    part.sharedMaterials = dryMaterials[i];
                    part.localBounds = dryBounds[i];
                }
            }
        }
    }
}
