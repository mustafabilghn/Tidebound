using UnityEngine;

namespace Tidebound
{
    /// <summary>Kaplumbağanın yüzgeci: omuz noktasında yukarı aşağı çırpar, hafifçe öne arkaya süpürür.</summary>
    public sealed class Flipper : MonoBehaviour
    {
        [Tooltip("Çırpma açısı (derece).")]
        [SerializeField] private float flap = 26f;
        [Tooltip("Öne arkaya süpürme açısı (derece).")]
        [SerializeField] private float sweep = 12f;
        [SerializeField] private float rate = 2.2f;
        [Tooltip("Sol yüzgeç +1, sağ -1: ikisi birlikte aşağı iner.")]
        [SerializeField] private float side = 1f;

        private Quaternion rest;
        private float phase;

        private void Awake()
        {
            rest = transform.localRotation;
            phase = Random.value * 0.6f;
        }

        private void Update()
        {
            float t = Time.time * rate + phase;
            transform.localRotation = rest * Quaternion.Euler(0f, side * Mathf.Sin(t - 1.2f) * sweep, side * Mathf.Sin(t) * flap);
        }
    }
}
