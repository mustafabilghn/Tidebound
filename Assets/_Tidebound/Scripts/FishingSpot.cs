using UnityEngine;
using UnityEngine.UI;

namespace Tidebound
{
    /// <summary>Oyuncu bu noktada durunca otomatik balık tutar; sepet dolunca veya uzaklaşınca bırakır.</summary>
    public sealed class FishingSpot : MonoBehaviour
    {
        [SerializeField] private Harbor harbor;
        [SerializeField] private HarborPlayer player;
        [SerializeField] private FishingRig rig;
        [SerializeField] private Transform waterPoint;
        [SerializeField] private FishStack basket;
        [SerializeField] private HarborEffects effects;
        [SerializeField] private HarborHud hud;
        [SerializeField] private HarborAudio sounds;
        [SerializeField] private FishKind kind;
        [SerializeField, Min(0.3f)] private float radius = 1.1f;
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private Image progressFill;
        [SerializeField] private Transform marker;

        private float progress;
        private bool warnedFull;
        private bool available = true;

        public bool IsFishing { get; private set; }
        /// <summary>Bu noktada şimdiye kadar tutulan balık.</summary>
        public int Catches { get; private set; }

        /// <summary>Sürü başka yere yüzerken nokta kapanır.</summary>
        public void SetAvailable(bool value)
        {
            available = value;
            marker.gameObject.SetActive(value);
        }

        private void Update()
        {
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            bool inside = available && offset.sqrMagnitude <= radius * radius;
            bool wasFishing = IsFishing;
            IsFishing = inside && !player.IsMoving && !harbor.BasketFull;

            float pulse = IsFishing || harbor.BasketFull ? 1f : 1f + Mathf.Sin(Time.time * 3.5f) * 0.05f;
            marker.localScale = new Vector3(pulse, 1f, pulse);

            if (!harbor.BasketFull) warnedFull = false;
            else if (inside && !warnedFull)
            {
                warnedFull = true;
                hud.Popup(player.transform.position + Vector3.up * 3f, "Basket full!", HarborHud.GoldColor, 1.3f);
                sounds.PlayGoal();
            }

            if (!IsFishing)
            {
                progress = 0f;
                // Olta ortaktır: yalnızca balık tutmayı bırakan nokta onu toplar.
                if (wasFishing) rig.SetFishing(false, waterPoint.position, 0f);
                progressRoot.SetActive(false);
                return;
            }

            player.FaceToward(waterPoint.position);
            progress += Time.deltaTime / harbor.CatchSeconds(kind);
            if (progress >= 1f)
            {
                progress = 0f;
                CatchFish();
            }

            rig.SetFishing(true, waterPoint.position, Mathf.InverseLerp(0.7f, 0.95f, progress), kind == FishKind.Bass);
            progressRoot.SetActive(true);
            progressFill.fillAmount = progress;
        }

        private void OnDisable()
        {
            if (IsFishing) rig.SetFishing(false, waterPoint.position, 0f);
            IsFishing = false;
        }

        private void CatchFish()
        {
            if (!harbor.TryCatchFish(kind, waterPoint.position)) return;
            Catches++;
            Vector3 splashAt = waterPoint.position;
            rig.Catch();
            effects.Splash(splashAt, 18);
            effects.Sparkle(splashAt + Vector3.up * 0.4f, 6);
            sounds.PlayCatch();
            basket.Receive(kind, splashAt + Vector3.up * 0.2f, 0.45f, 1.6f);
        }
    }
}
