using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Siteyi oyuna bağlar: hazır olana kadar oyunu bekletir, oynanış başladı/durdu bilgisini ve sitenin sesi kapatma
    /// isteğini iletir. Köprü yoksa (masaüstü) hiçbir şey yapmaz.
    /// </summary>
    // Kayıt (HarborSave) yüklenmeden önce.
    [DefaultExecutionOrder(150)]
    public sealed class PlatformLink : MonoBehaviour
    {
        [SerializeField] private GameObject cover;

        private bool playing;
        private bool muted;
        private float scaleBefore = 1f;

        /// <summary>Site bekleniyor: pencereler açılmaz.</summary>
        public static bool Loading { get; private set; }

        private void Awake()
        {
            Loading = false;
            cover.SetActive(false);
        }

        private void Start()
        {
            IPlatform platform = Platform.Current;
            if (platform == null) return;
            platform.Init();
            if (platform.Ready) return;

            Loading = true;
            scaleBefore = Time.timeScale;
            Time.timeScale = 0f;
            HarborPlayer.InputBlocked = true;
            cover.SetActive(true);
        }

        private void Update()
        {
            IPlatform platform = Platform.Current;
            if (platform == null) return;

            if (Loading)
            {
                if (!platform.Ready) return;
                Loading = false;
                Time.timeScale = scaleBefore;
                HarborPlayer.InputBlocked = false;
                cover.SetActive(false);
            }

            // Reklam sırasında sesi SDK yönetir.
            if (platform.Muted != muted && !RewardedAd.Showing)
            {
                muted = platform.Muted;
                AudioListener.volume = Platform.Volume;
            }

            bool now = Time.timeScale > 0f && !HarborPlayer.InputBlocked;
            if (now == playing) return;
            playing = now;
            platform.Gameplay(now);
        }

        private void OnDisable()
        {
            Loading = false;
        }
    }
}
