using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Oyuncunun ayarları. PlayerPrefs'te oyun kaydından ayrı durur: kayıt silinse de ses ve ekran tercihleri kalır.
    /// </summary>
    public static class GameSettings
    {
        private const string Prefix = "Tidebound.Settings.";
        public const float SlowestLook = 0.25f;
        public const float FastestLook = 2f;

        public static float Master { get; set; } = 1f;
        public static float Effects { get; set; } = 1f;
        public static float Ambience { get; set; } = 1f;
        /// <summary>Dalışta ve denizaltıda fare hassasiyeti çarpanı.</summary>
        public static float LookSensitivity { get; set; } = 1f;
        public static bool InvertLook { get; set; }
        public static bool Shadows { get; set; } = true;

        public static void Load()
        {
            Master = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", 1f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", 1f));
            Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Ambience", 1f));
            LookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Look", 1f), SlowestLook, FastestLook);
            InvertLook = PlayerPrefs.GetInt(Prefix + "Invert", 0) != 0;
            Shadows = PlayerPrefs.GetInt(Prefix + "Shadows", 1) != 0;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "Master", Master);
            PlayerPrefs.SetFloat(Prefix + "Effects", Effects);
            PlayerPrefs.SetFloat(Prefix + "Ambience", Ambience);
            PlayerPrefs.SetFloat(Prefix + "Look", LookSensitivity);
            PlayerPrefs.SetInt(Prefix + "Invert", InvertLook ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Shadows", Shadows ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
