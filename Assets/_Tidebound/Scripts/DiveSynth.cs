using UnityEngine;

namespace Tidebound
{
    /// <summary>Dalışın sesleri: su altı uğultusu, baloncuklar, balina şarkısı, zıpkın sesleri ve bulunma çanı. Dosya gerekmez.</summary>
    internal static class DiveSynth
    {
        private const int Rate = 22050;
        private const float Tau = Mathf.PI * 2f;

        private static float Noise(System.Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>Kendi başına döngüye giren, yavaşça kabarıp inen derin su uğultusu.</summary>
        public static AudioClip Deep(float seconds)
        {
            var random = new System.Random(77);
            int length = (int)(seconds * Rate);
            int blend = Rate;
            var raw = new float[length + blend];
            float low = 0f, mid = 0f, drone = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.8f + 0.08f * Mathf.Sin(Tau * t / 12f) + 0.04f * Mathf.Sin(Tau * t / 6f + 0.8f);
                float white = Noise(random);
                low += (white - low) * 0.004f;
                mid += (white - mid) * 0.02f;
                // Çok alçak, neredeyse hissedilen iki ton.
                drone = Mathf.Sin(Tau * 58f * t) * 0.35f + Mathf.Sin(Tau * 87.5f * t + 1f) * 0.2f;
                raw[i] = low * 5f * swell + mid * 0.25f + drone * (0.45f + 0.15f * swell);
            }

            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float w = i < blend ? i / (float)blend : 1f;
                data[i] = i < blend ? raw[i] * w + raw[length + i] * (1f - w) : raw[i];
            }

            return Make("DiveDeep", data, 0.7f);
        }

        /// <summary>Tek bir baloncuğun "blup"ı: 0 küçük ve tiz, 2 büyük ve kalın.</summary>
        public static AudioClip Bubble(int variant)
        {
            float start = 420f - variant * 90f;
            float end = start * 2.6f;
            float seconds = 0.07f + variant * 0.03f;
            var data = new float[(int)((seconds + 0.04f) * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float u = Mathf.Clamp01(t / seconds);
                phase += Tau * Mathf.Lerp(start, end, u * u) / Rate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t / (seconds * 0.55f)) * Mathf.Clamp01(t / 0.004f);
            }

            return Make("DiveBubble" + variant, data, 0.5f);
        }

        /// <summary>Peş peşe gelen küçük baloncuklar (dalıcının soluğu).</summary>
        public static AudioClip Breath()
        {
            var random = new System.Random(5);
            var data = new float[(int)(1.1f * Rate)];
            for (int b = 0; b < 7; b++)
            {
                int at = (int)((0.04f + b * 0.12f + (float)random.NextDouble() * 0.06f) * Rate);
                float start = 380f + (float)random.NextDouble() * 520f;
                float seconds = 0.05f + (float)random.NextDouble() * 0.05f;
                float level = 0.45f + (float)random.NextDouble() * 0.5f;
                float phase = 0f;
                for (int i = 0; i < (int)(seconds * 2f * Rate) && at + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    phase += Tau * Mathf.Lerp(start, start * 2.4f, Mathf.Clamp01(t / seconds)) / Rate;
                    data[at + i] += Mathf.Sin(phase) * Mathf.Exp(-t / (seconds * 0.5f)) * level;
                }
            }

            return Make("DiveBreath", data, 0.45f);
        }

        /// <summary>Uzaktan gelen balina şarkısı: yavaş kayan, titreşimli, yankılı iki ses.</summary>
        public static AudioClip Whale(int variant)
        {
            float seconds = 6.5f + variant * 1.5f;
            float tail = 2.2f;
            var data = new float[(int)((seconds + tail) * Rate)];
            float phase = 0f, phase2 = 0f;
            float baseHz = variant == 0 ? 138f : 112f;
            for (int i = 0; i < (int)(seconds * Rate); i++)
            {
                float t = i / (float)Rate;
                float u = t / seconds;
                // Önce yükselir, sonra uzun bir inişle kapanır.
                float glide = variant == 0
                    ? Mathf.Lerp(0.85f, 1.45f, Mathf.SmoothStep(0f, 1f, u * 2f)) * Mathf.Lerp(1f, 0.62f, Mathf.SmoothStep(0f, 1f, (u - 0.5f) * 2f))
                    : 1f + 0.55f * Mathf.Sin(u * Mathf.PI) - 0.3f * u;
                float vibrato = 1f + 0.012f * Mathf.Sin(Tau * 4.6f * t);
                phase += Tau * baseHz * glide * vibrato / Rate;
                phase2 += Tau * baseHz * 1.5f * glide * vibrato * 1.003f / Rate;
                float envelope = Mathf.SmoothStep(0f, 1f, u * 6f) * Mathf.SmoothStep(0f, 1f, (1f - u) * 4f);
                data[i] = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase2) * 0.35f + Mathf.Sin(phase * 2f) * 0.12f) * envelope;
            }

            Echo(data, 0.31f, 0.38f);
            Echo(data, 0.57f, 0.26f);
            Echo(data, 0.93f, 0.17f);
            return Make("DiveWhale" + variant, data, 0.6f);
        }

        /// <summary>Zıpkın atışı: yay gibi bir "tınn" ve ardından suyu yaran kısa bir vuş.</summary>
        public static AudioClip Shot()
        {
            var random = new System.Random(31);
            var data = new float[(int)(0.5f * Rate)];
            float low = 0f, phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += (Noise(random) - low) * 0.22f;
                phase += Tau * Mathf.Lerp(310f, 130f, Mathf.Clamp01(t / 0.18f)) / Rate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t / 0.07f) * 0.8f + low * Mathf.Exp(-t / 0.12f) * 0.9f;
            }

            return Make("DiveShot", data, 0.55f);
        }

        /// <summary>Zıpkın hedefe saplandı: kısa, tok bir "tok".</summary>
        public static AudioClip Thunk()
        {
            var random = new System.Random(32);
            var data = new float[(int)(0.35f * Rate)];
            float low = 0f, phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += (Noise(random) - low) * 0.1f;
                phase += Tau * Mathf.Lerp(190f, 70f, Mathf.Clamp01(t / 0.12f)) / Rate;
                data[i] = (Mathf.Sin(phase) * 0.9f + low * 0.6f) * Mathf.Exp(-t / 0.07f) * Mathf.Clamp01(t / 0.002f);
            }

            return Make("DiveThunk", data, 0.6f);
        }

        /// <summary>Yeni tür bulununca: dört notalı parlak çan, yankıyla.</summary>
        public static AudioClip Chime()
        {
            float[] notes = { 659f, 784f, 988f, 1319f };
            var data = new float[(int)(2.4f * Rate)];
            for (int n = 0; n < notes.Length; n++)
            {
                int at = (int)(n * 0.11f * Rate);
                for (int i = 0; at + i < data.Length && i < (int)(1.4f * Rate); i++)
                {
                    float t = i / (float)Rate;
                    float body = Mathf.Sin(Tau * notes[n] * t) + Mathf.Sin(Tau * notes[n] * 2.01f * t) * 0.3f
                                 + Mathf.Sin(Tau * notes[n] * 3.97f * t) * 0.12f;
                    data[at + i] += body * Mathf.Exp(-t / 0.35f) * Mathf.Clamp01(t / 0.004f);
                }
            }

            Echo(data, 0.23f, 0.35f);
            Echo(data, 0.47f, 0.22f);
            return Make("DiveChime", data, 0.55f);
        }

        /// <summary>Kulaç: kısa, yumuşak bir su "vuş"u.</summary>
        public static AudioClip Stroke(int variant)
        {
            var random = new System.Random(900 + variant);
            var data = new float[(int)(0.42f * Rate)];
            float low = 0f, smooth = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float white = Noise(random);
                low += (white - low) * 0.05f;
                smooth += (low - smooth) * 0.3f;
                float u = t / 0.42f;
                data[i] = smooth * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * Mathf.PI);
            }

            return Make("DiveStroke" + variant, data, 0.5f);
        }

        // Sese gecikmeli, kısılmış bir kopyasını ekler.
        private static void Echo(float[] data, float seconds, float level)
        {
            int delay = (int)(seconds * Rate);
            for (int i = data.Length - 1; i >= delay; i--) data[i] += data[i - delay] * level;
        }

        private static AudioClip Make(string name, float[] data, float peak)
        {
            float highest = 0.0001f;
            foreach (float sample in data) highest = Mathf.Max(highest, Mathf.Abs(sample));
            float gain = peak / highest;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
