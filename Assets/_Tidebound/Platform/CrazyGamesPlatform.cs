using System;
using CrazyGames;
using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// CrazyGames SDK'sı (Assets/CrazySDK). Tarayıcı sürümünde ve editörde kullanılır; editörde SDK reklamı 3 saniyelik
    /// bir denemeyle, kaydı PlayerPrefs ile taklit eder.
    /// </summary>
    internal sealed class CrazyGamesPlatform : IPlatform
    {
        // Site bu sürede cevap vermezse (engelleyici, bağlantı) oyun onsuz açılır.
        private const float GiveUpSeconds = 8f;

        private float asked = -1f;
        private bool started;
        private bool muted;
        // Kayıt ilk okumada nereden geldiyse oturum boyunca oraya yazılır; geç açılan site kaydı ezilmesin.
        private bool? siteData;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            bool supported = Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer;
            Platform.Current = supported ? new CrazyGamesPlatform() : null;
        }

        public bool Ready => started || asked >= 0f && Time.realtimeSinceStartup - asked > GiveUpSeconds;
        public bool Muted => muted;

        public void Init()
        {
            if (asked >= 0f) return;
            asked = Time.realtimeSinceStartup;
            CrazySDK.Init(() =>
            {
                started = true;
                muted = CrazySDK.Game.Settings.muteAudio;
                CrazySDK.Game.AddSettingsChangeListener(settings => muted = settings.muteAudio);
            });
        }

        public void Rewarded(Action earned, Action failed)
        {
            if (!started)
            {
                failed();
                return;
            }

            CrazySDK.Ad.RequestAd(CrazyAdType.Rewarded, null, error =>
            {
                Debug.Log("Tidebound: reklam gösterilemedi: " + error);
                failed();
            }, earned);
        }

        public void Gameplay(bool playing)
        {
            if (!started) return;
            if (playing) CrazySDK.Game.GameplayStart();
            else CrazySDK.Game.GameplayStop();
        }

        public string Load(string key)
        {
            siteData ??= started;
            // Sitede kayıt yoksa bu tarayıcıdaki eski kayıt okunur.
            if (siteData.Value && CrazySDK.Data.HasKey(key)) return CrazySDK.Data.GetString(key);
            return PlayerPrefs.GetString(key, string.Empty);
        }

        public void Store(string key, string value)
        {
            if (siteData == true) CrazySDK.Data.SetString(key, value);
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }
}
