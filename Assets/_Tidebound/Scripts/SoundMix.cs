using UnityEngine;

namespace Tidebound
{
    /// <summary>
    /// Ses karışımı: bütün yükseklikler ve sıklıklar buradadır.
    /// Kazanç = duyulması istenen güç (dB) eksi sesin ölçülen gücü (dB); dosya değişirse ikinci sayı yeniden
    /// ölçülmelidir. Sıralama: ödüller, oyuncunun eylemleri, yakındaki olaylar, canlılar, fon. 6 dB yaklaşık iki
    /// kat yüksekliktir.
    /// </summary>
    internal static class SoundMix
    {
        // Ödüller ve görev sesleri: her şeyin önünde.
        public static readonly float Purchase = Gain(-21f, -18.4f);
        public static readonly float Coins = Gain(-26f, -19.6f);
        public static readonly float Goal = Gain(-27f, -20.3f);
        public static readonly float ShipHorn = Gain(-25f, -11.8f);

        // Oyuncunun eylemleri.
        public static readonly float Catch = Gain(-25f, -24.4f);
        public static readonly float Transfer = Gain(-32f, -20f);
        public static readonly float Knock = Gain(-28f, -15f);
        public const float KnockGap = 0.09f;
        public const float KnockFloor = 0.5f;
        public static readonly float Plate = Gain(-24f, -23.4f);
        public static readonly float Dig = Gain(-22f, -15f);
        public const float DigFloor = 0.6f;
        public static readonly float Page = Gain(-27f, -28.2f);
        public static readonly float WoodStep = Gain(-34f, -14.9f);
        public static readonly float SandStep = Gain(-35f, -21.5f);

        // Yakındaki olaylar (oyuncu uzaklaştıkça kısılır).
        public static readonly float Voice = Gain(-28f, -15.7f);
        public static readonly float JumpSplash = Gain(-26f, -15f);
        public static readonly float SchoolSplash = Gain(-27f, -15f);
        public static readonly float Toot = Gain(-30f, -10.7f);
        public static readonly float Engine = Gain(-33f, -15.2f);

        // Canlılar.
        public static readonly float Gull = Gain(-27f, -10.7f);
        public static readonly float Squawk = Gain(-28f, -10.4f);
        public static readonly float Chirp = Gain(-31f, -10.6f);
        public static readonly float Bell = Gain(-32f, -16.9f);
        public static readonly float DistantHorn = Gain(-35f, -11.8f);

        // Fon.
        public static readonly float Waves = Gain(-33f, -18.9f);
        public static readonly float Crickets = Gain(-37f, -16.5f);
        // Çeşmenin dibinde duyulan yükseklik; uzaklaştıkça FountainWater kısar.
        public static readonly float Fountain = Gain(-30f, -24.4f);

        // Ne kadar uzaktan da duyulsun (yakındaki yüksekliğin oranı).
        public const float GullFloor = 0.55f;
        public const float SquawkFloor = 0.55f;
        public const float VoiceFloor = 0.4f;
        public const float TootFloor = 0.35f;
        public const float ChirpFloor = 0.3f;
        public const float BellFloor = 0.4f;
        public const float EngineFloor = 0.15f;
        // Ekrandaki her zıplayan balık duyulsun: en uzaktakinin bile sesi bu orandan kısılmaz.
        public const float JumpFloor = 0.4f;

        // Sıklık: rastgele aralıklar (sn).
        public static readonly Vector2 GullEvery = new Vector2(7f, 13f);
        public static readonly Vector2 ChirpEvery = new Vector2(2.5f, 6f);
        public static readonly Vector2 BellEvery = new Vector2(20f, 36f);
        public static readonly Vector2 HornEvery = new Vector2(50f, 85f);

        // Sıklık: aynı sesin iki çalışı arasındaki en kısa süre (sn). Zıplayan balık sesi sınırlanmaz (her zıplamada çalar).
        public const float TootGap = 9f;
        public const float VoiceGap = 1.2f;
        public const float SquawkGap = 9f;

        /// <summary>Bu kadar yol yürüyünce bir adım sesi.</summary>
        public const float Stride = 1.35f;

        /// <summary>Ödül sesi çalarken ortam bu orana iner.</summary>
        public const float Ducked = 0.4f;

        private static float Gain(float wanted, float measured) => Mathf.Pow(10f, (wanted - measured) / 20f);
    }
}
