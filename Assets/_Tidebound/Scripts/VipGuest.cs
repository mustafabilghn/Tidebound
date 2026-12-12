using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// VIP konuk (varlıklı iş adamı): boş bir masaya o oturur, yemeğini yalnız oyuncu pişirip götürür. Başının
    /// üstündeki altın yıldız döner; masayı <see cref="RestaurantTable"/> yönetir.
    /// </summary>
    public sealed class VipGuest : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform badge;

        private float badgeHeight;

        public Transform Model => model;
        public Animator Animator => animator;

        private void Awake() => badgeHeight = badge.localPosition.y;

        private void Update()
        {
            badge.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
            Vector3 at = badge.localPosition;
            at.y = badgeHeight + Mathf.Sin(Time.time * 3f) * 0.08f;
            badge.localPosition = at;
        }
    }
}
