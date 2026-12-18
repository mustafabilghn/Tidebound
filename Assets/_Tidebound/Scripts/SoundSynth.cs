using UnityEngine;

namespace Tidebound
{
    /// <summary>Liman seslerini çalışma anında üretir; ses dosyası gerekmez.</summary>
    internal static class SoundSynth
    {
        public const int Rate = 22050;
        private const float Tau = Mathf.PI * 2f;

        // Ünlülerin iki belirgin frekansı (müşterilerin anlaşılmaz konuşması için).
        private static readonly Vector2[] Vowels =
        {
            new Vector2(750f, 1250f), new Vector2(420f, 2000f), new Vector2(330f, 820f), new Vector2(520f, 1550f)
        };

        /// <summary>Kendi başına döngüye giren deniz sesi: kabaran dalga ve köpük.</summary>
        public static AudioClip Waves(float seconds)
        {
            var random = new System.Random(7);
            int length = (int)(seconds * Rate);
            int blend = Rate;
            var raw = new float[length + blend];
            float low = 0f, deep = 0f, soft = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.5f + 0.28f * Mathf.Sin(Tau * t / 4.3f) + 0.22f * Mathf.Sin(Tau * t / 2.9f + 1.7f);
                float white = Noise(random);
                low += (white - low) * (0.025f + 0.07f * swell);
                deep += (white - deep) * 0.008f;
                soft += (white - soft) * 0.45f;
                float foam = (white - soft) * swell * swell * swell;
                raw[i] = low * (0.35f + 0.9f * swell) + deep * 0.8f + foam * 0.12f;
            }

            // Sonun fazlası başa karıştırılır; döngü yerinde ek yeri duyulmaz.
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float w = i < blend ? i / (float)blend : 1f;
                data[i] = i < blend ? raw[i] * w + raw[length + i] * (1f - w) : raw[i];
            }

            return Make("Waves", data, 0.7f);
        }

        /// <summary>0: uzun çığlık, 1: kahkaha gibi seri ötüş, 2: iki kısa çağrı.</summary>
        public static AudioClip Gull(int variant)
        {
            var random = new System.Random(31 + variant);
            int notes = variant == 0 ? 1 : variant == 1 ? 6 : 2;
            float noteSeconds = variant == 0 ? 0.75f : variant == 1 ? 0.15f : 0.34f;
            float gap = variant == 1 ? 0.045f : 0.12f;
            var data = new float[(int)((notes * (noteSeconds + gap) + 0.1f) * Rate)];

            for (int n = 0; n < notes; n++)
            {
                float pitch = (variant == 1 ? 1320f - n * 55f : 1240f - n * 90f) * (1f + Noise(random) * 0.03f);
                int start = (int)(n * (noteSeconds + gap) * Rate);
                int count = (int)(noteSeconds * Rate);
                float phase = 0f;
                for (int i = 0; i < count; i++)
                {
                    float u = i / (float)count;
                    float t = i / (float)Rate;
                    float bend = u < 0.18f ? Mathf.Lerp(0.78f, 1.16f, u / 0.18f) : Mathf.Lerp(1.16f, 0.74f, (u - 0.18f) / 0.82f);
                    float frequency = pitch * bend * (1f + 0.018f * Mathf.Sin(Tau * 31f * t));
                    phase += Tau * frequency / Rate;
                    float wave = 0f;
                    for (int k = 1; k <= 5; k++)
                    {
                        float h = k * frequency;
                        if (h > Rate * 0.45f) break;
                        float formant = Mathf.Exp(-Mathf.Pow((h - 2600f) / 1300f, 2f));
                        wave += Mathf.Sin(phase * k) * (formant + 0.14f / k);
                    }

                    float envelope = Mathf.Clamp01(u / 0.07f) * Mathf.Clamp01((1f - u) / 0.32f);
                    data[start + i] += (wave + Noise(random) * 0.12f) * envelope * (1f - n * 0.07f);
                }
            }

            return Make("Gull" + variant, data, 0.8f);
        }

        /// <summary>Küçük kuş cıvıltısı.</summary>
        public static AudioClip Chirp(int variant)
        {
            var random = new System.Random(101 + variant * 13);
            int notes = 3 + variant % 3;
            var data = new float[(int)(notes * 0.17f * Rate)];
            float at = 0f;
            float centre = 3600f + variant * 420f;
            for (int n = 0; n < notes; n++)
            {
                float seconds = 0.045f + (float)random.NextDouble() * 0.06f;
                float from = centre + Noise(random) * 700f;
                float to = from + (variant % 2 == 0 ? 1300f : -900f) + Noise(random) * 400f;
                int start = (int)(at * Rate);
                int count = (int)(seconds * Rate);
                float phase = 0f;
                for (int i = 0; i < count && start + i < data.Length; i++)
                {
                    float u = i / (float)count;
                    phase += Tau * Mathf.Lerp(from, to, u) / Rate;
                    data[start + i] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * u);
                }

                at += seconds + 0.025f + (float)random.NextDouble() * 0.05f;
            }

            return Make("Chirp" + variant, data, 0.6f);
        }

        /// <summary>Gece cırcır böcekleri; dört saniyelik döngü.</summary>
        public static AudioClip Crickets()
        {
            var data = new float[Rate * 4];
            Cricket(data, 4100f, 0.5f, 0f, 1f);
            Cricket(data, 4650f, 0.8f, 0.23f, 0.6f);
            Cricket(data, 3750f, 1f, 0.61f, 0.45f);
            return Make("Crickets", data, 0.5f);
        }

        // Her ötüş üç kısa darbedir; aralık döngüyü tam böldüğü için ek yeri duyulmaz.
        private static void Cricket(float[] data, float frequency, float every, float offset, float level)
        {
            int count = (int)(0.028f * Rate);
            for (float at = offset; at < 4f; at += every)
            for (int pulse = 0; pulse < 3; pulse++)
            {
                int start = (int)((at + pulse * 0.042f) * Rate);
                for (int i = 0; i < count; i++)
                    data[(start + i) % data.Length] +=
                        Mathf.Sin(Tau * frequency * i / Rate) * Mathf.Sin(Mathf.PI * i / count) * level;
            }
        }

        /// <summary>Tekne motorunun "pat pat" sesi; bir saniyelik döngü.</summary>
        public static AudioClip Engine()
        {
            var random = new System.Random(5);
            var data = new float[Rate];
            for (int pulse = 0; pulse < 11; pulse++)
            {
                int start = pulse * data.Length / 11;
                float strength = pulse % 2 == 0 ? 1f : 0.68f;
                float low = 0f;
                for (int i = 0; i < Rate / 7; i++)
                {
                    float t = i / (float)Rate;
                    low += (Noise(random) - low) * 0.14f;
                    float thump = Mathf.Sin(Tau * 74f * t) * Mathf.Exp(-t / 0.028f);
                    float puff = low * Mathf.Exp(-t / 0.018f) * 1.4f;
                    data[(start + i) % data.Length] += (thump + puff) * strength * Mathf.Clamp01(t / 0.003f);
                }
            }

            return Make("Engine", data, 0.8f);
        }

        /// <summary>Kalın, uzun gemi düdüğü.</summary>
        public static AudioClip ShipHorn()
        {
            var data = new float[(int)(1.9f * Rate)];
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float envelope = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((1.9f - t) / 0.55f);
                float wave = 0f;
                float wobble = 1f + 0.004f * Mathf.Sin(Tau * 5f * t);
                for (int k = 1; k <= 7; k++)
                    wave += (Mathf.Sin(Tau * 104f * wobble * k * t) + Mathf.Sin(Tau * 131f * wobble * k * t)) / k;
                low += (wave - low) * 0.25f;
                data[i] = low * envelope;
            }

            return Make("ShipHorn", data, 0.75f);
        }

        /// <summary>Küçük teknenin neşeli "tuut tuut" kornası.</summary>
        public static AudioClip Toot()
        {
            var data = new float[(int)(0.55f * Rate)];
            for (int toot = 0; toot < 2; toot++)
            {
                int start = (int)(toot * 0.24f * Rate);
                float frequency = toot == 0 ? 392f : 523f;
                float seconds = toot == 0 ? 0.16f : 0.27f;
                int count = (int)(seconds * Rate);
                for (int i = 0; i < count && start + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float envelope = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((seconds - t) / 0.05f);
                    float wave = 0f;
                    for (int k = 1; k <= 5; k++) wave += Mathf.Sin(Tau * frequency * k * t) / (k * 1.3f);
                    data[start + i] += wave * envelope;
                }
            }

            return Make("Toot", data, 0.6f);
        }

        /// <summary>Şamandıra çanı.</summary>
        public static AudioClip Bell()
        {
            float[] ratios = { 1f, 2.0f, 2.76f, 5.4f };
            float[] levels = { 1f, 0.5f, 0.4f, 0.2f };
            float[] decays = { 0.9f, 0.65f, 0.45f, 0.2f };
            var data = new float[(int)(2.4f * Rate)];
            for (int ding = 0; ding < 2; ding++)
            {
                int start = (int)(ding * 0.42f * Rate);
                for (int i = 0; start + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float wave = 0f;
                    for (int k = 0; k < ratios.Length; k++)
                        wave += Mathf.Sin(Tau * 640f * ratios[k] * t) * levels[k] * Mathf.Exp(-t / decays[k]);
                    data[start + i] += wave * Mathf.Clamp01(t / 0.004f) * (ding == 0 ? 1f : 0.65f);
                }
            }

            // Son örnekte tık sesi olmasın.
            for (int i = 0; i < Rate / 5; i++) data[data.Length - 1 - i] *= i / (Rate / 5f);
            return Make("Bell", data, 0.55f);
        }

        /// <summary>Anlaşılmaz, sevimli bir konuşma.</summary>
        public static AudioClip Voice(int variant)
        {
            var random = new System.Random(401 + variant * 7);
            int syllables = 4 + random.Next(3);
            var data = new float[(int)(syllables * 0.13f * Rate)];
            float basePitch = 175f + variant * 55f;
            for (int s = 0; s < syllables; s++)
            {
                Vector2 vowel = Vowels[random.Next(Vowels.Length)];
                float pitch = basePitch * (1f + Noise(random) * 0.22f);
                int start = (int)(s * 0.12f * Rate);
                int count = (int)((0.075f + (float)random.NextDouble() * 0.035f) * Rate);
                float phase = 0f;
                for (int i = 0; i < count && start + i < data.Length; i++)
                {
                    float u = i / (float)count;
                    float frequency = pitch * (1f + 0.12f * (u - 0.5f));
                    phase += Tau * frequency / Rate;
                    float wave = 0f;
                    for (int k = 1; k <= 14; k++)
                    {
                        float h = k * frequency;
                        float shape = Mathf.Exp(-Mathf.Pow((h - vowel.x) / 190f, 2f)) +
                                      0.6f * Mathf.Exp(-Mathf.Pow((h - vowel.y) / 260f, 2f)) + 0.08f / k;
                        wave += Mathf.Sin(phase * k) * shape;
                    }

                    data[start + i] += wave * Mathf.Sin(Mathf.PI * u);
                }
            }

            return Make("Voice" + variant, data, 0.6f);
        }

        public static AudioClip Step(bool sand, int variant)
        {
            var random = new System.Random((sand ? 601 : 701) + variant);
            var data = new float[(int)(0.13f * Rate)];
            float low = 0f;
            float pitch = 150f + variant * 24f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += (Noise(random) - low) * (sand ? 0.28f : 0.18f);
                data[i] = sand
                    ? low * Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t / 0.035f)
                    : Mathf.Sin(Tau * pitch * t) * Mathf.Exp(-t / 0.018f) + low * Mathf.Exp(-t / 0.007f);
                data[i] *= Mathf.Clamp01((data.Length - i) / (Rate * 0.01f));
            }

            return Make((sand ? "Sand" : "Wood") + variant, data, sand ? 0.45f : 0.6f);
        }

        private static float Noise(System.Random random) => (float)(random.NextDouble() * 2.0 - 1.0);

        /// <summary>Tersanede tahta veya plaka çakılınca duyulan kısa tak.</summary>
        public static AudioClip Knock()
        {
            var random = new System.Random(811);
            var data = new float[(int)(0.11f * Rate)];
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += (Noise(random) - low) * 0.5f;
                data[i] = Mathf.Sin(Tau * 235f * t) * Mathf.Exp(-t / 0.022f)
                          + Mathf.Sin(Tau * 610f * t) * Mathf.Exp(-t / 0.011f) * 0.5f
                          + low * Mathf.Exp(-t / 0.004f) * 0.8f;
                data[i] *= Mathf.Clamp01((data.Length - i) / (Rate * 0.01f));
            }

            return Make("Knock", data, 0.6f);
        }

        /// <summary>Havai fişeğin patlaması: tok bir gümleme ve sönen hışırtı.</summary>
        public static AudioClip Boom()
        {
            var data = new float[(int)(1.3f * Rate)];
            var random = new System.Random(71);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.06f;
                data[i] = low * Mathf.Exp(-t / 0.28f) * 2.4f + Mathf.Sin(Tau * (70f - 30f * t) * t) * Mathf.Exp(-t / 0.2f) * 0.8f;
                data[i] *= Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((data.Length - i) / (Rate * 0.05f));
            }

            return Make("Boom", data, 0.7f);
        }

        /// <summary>Patlamadan sonraki çıtırtı.</summary>
        public static AudioClip Crackle()
        {
            var data = new float[(int)(1.1f * Rate)];
            var random = new System.Random(19);
            for (int pop = 0; pop < 70; pop++)
            {
                int start = (int)((0.15f + (float)random.NextDouble() * 0.85f) * Rate);
                float level = 0.3f + (float)random.NextDouble() * 0.7f;
                for (int i = 0; i < Rate / 300 && start + i < data.Length; i++)
                    data[start + i] += ((float)random.NextDouble() * 2f - 1f) * level * (1f - i / (Rate / 300f));
            }

            return Make("Crackle", data, 0.5f);
        }

        /// <summary>Roket yükselirkenki ıslık.</summary>
        public static AudioClip Whistle()
        {
            var data = new float[(int)(0.8f * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += Tau * Mathf.Lerp(700f, 1500f, t) / Rate;
                data[i] = Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI);
            }

            return Make("Whistle", data, 0.4f);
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
