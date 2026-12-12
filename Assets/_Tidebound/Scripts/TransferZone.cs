using UnityEngine;

namespace Tidebound
{
    /// <summary>Satış tezgâhının önü: yanından geçince sepetteki balıklar tek tek tezgâha dizilir.</summary>
    public sealed class TransferZone : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private HarborEffects effects;
        [Tooltip("Taşınan balık yokken halka gizlenir (kalamar tezgâhı yalnız vinç balığı alır).")]
        [SerializeField] private bool hideWhenEmpty;
        [SerializeField, Min(0.3f)] private float radius = 1.3f;
        [SerializeField] private FishStack from;
        [SerializeField] private FishStack to;
        [SerializeField] private FishKind kind;
        [SerializeField] private Transform marker;

        private float timer;
        private int streak;

        private void Update()
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool inside = offset.sqrMagnitude <= radius * radius;
            bool ordered = harbor.CraneCarried(kind) > 0;
            bool useful = ordered || harbor.CarriedOf(kind) > 0;
            if (hideWhenEmpty && marker.gameObject.activeSelf != useful) marker.gameObject.SetActive(useful);

            float pulse = useful && !inside ? 1f + Mathf.Sin(Time.time * 5f) * 0.07f : 1f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            timer -= Time.deltaTime;
            if (!inside || !useful)
            {
                streak = 0;
                return;
            }

            if (timer > 0f) return;
            // Vinç balığı önce dizilir; tezgâhta ayrıca işaretlenir ve alıcıya pahalı satılır.
            if (ordered ? !harbor.TryDeliverCraneFish(kind) : !harbor.TryDeliverToCounter(kind)) return;
            if (ordered) effects.Sparkle(to.Mouth.position + Vector3.up * 0.3f, 5);

            timer = harbor.Config.transferSeconds;
            to.Receive(kind, from.Mouth.position, 0.28f, 1.1f);
            sounds.PlayTransfer(++streak);
        }
    }
}
