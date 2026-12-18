using System;

namespace Tidebound
{
    /// <summary>
    /// Oyunun konduğu sitenin köprüsü: ödüllü reklam, oynanış bildirimi, sitenin ses kapatması ve kayıt. Gerçek
    /// karşılığı Platform/CrazyGamesPlatform.cs'dedir (SDK bu derleme biriminden görülemez). Masaüstü sürümünde köprü
    /// yoktur: reklam yerine yer tutucu ekran çıkar, kayıt yalnız bilgisayarda kalır.
    /// </summary>
    public interface IPlatform
    {
        /// <summary>Site hazır (ya da beklemekten vazgeçildi): kayıt okunabilir.</summary>
        bool Ready { get; }
        /// <summary>Site oyunun sesini kapatmak istiyor.</summary>
        bool Muted { get; }
        void Init();
        /// <summary>Ödüllü reklam: sonuna kadar izlenince <paramref name="earned"/>, gösterilemezse <paramref name="failed"/>.</summary>
        void Rewarded(Action earned, Action failed);
        void Gameplay(bool playing);
        string Load(string key);
        void Store(string key, string value);
    }

    public static class Platform
    {
        public static IPlatform Current { get; set; }
        public static bool Muted => Current != null && Current.Muted;
        public static float Volume => Muted ? 0f : GameSettings.Master;
    }
}
