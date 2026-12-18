using System;
using TMPro;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ödüllü reklam. Sitede (<see cref="Platform"/>) gerçek reklam istenir; ödül yalnız sonuna kadar izlenince verilir.
    /// Masaüstü sürümünde reklam yoktur: birkaç saniyelik yer tutucu ekran gösterip ödülü verir.
    /// </summary>
    public sealed class RewardedAd : MonoBehaviour
    {
        private const float Seconds = 5f;

        [SerializeField] private GameObject screen;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private GameObject placeholder;
        [SerializeField] private HarborHud hud;

        private Action reward;
        private float left;
        private float scaleBefore = 1f;

        /// <summary>Reklam ekranı açık: pencereler tuşları yok sayar.</summary>
        public static bool Showing { get; private set; }

        private void Awake()
        {
            Showing = false;
            screen.SetActive(false);
        }

        private void OnDisable()
        {
            if (Showing) Resume();
        }

        /// <summary>Reklamı gösterir; sonuna kadar izlenince ödülü verir.</summary>
        public void Show(Action onReward)
        {
            if (Showing) return;
            reward = onReward;
            left = Seconds;
            Showing = true;
            // Reklam boyunca oyun durur ve oyunun sesi kesilir (platform kuralı).
            scaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            screen.SetActive(true);
            placeholder.SetActive(Platform.Current == null);
            if (Platform.Current == null)
            {
                Label();
                return;
            }

            countText.text = "Loading ad...";
            Platform.Current.Rewarded(() => Finish(true), () => Finish(false));
        }

        private void Update()
        {
            if (!Showing || Platform.Current != null) return;
            left -= Time.unscaledDeltaTime;
            Label();
            if (left <= 0f) Finish(true);
        }

        private void Finish(bool earned)
        {
            if (!Showing) return;
            Resume();
            screen.SetActive(false);
            Action done = reward;
            reward = null;
            if (earned) done?.Invoke();
            else hud.Toast("No ad available right now. Try again later.", 3f);
        }

        private void Resume()
        {
            Showing = false;
            Time.timeScale = scaleBefore;
            AudioListener.pause = false;
        }

        private void Label() => countText.text = $"Reward in {Mathf.Max(1, Mathf.CeilToInt(left))}";
    }
}
