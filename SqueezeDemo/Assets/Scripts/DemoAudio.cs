using System;
using System.Collections.Generic;
using UnityEngine;

namespace SqueezeDemo
{
    /// <summary>
    /// 两周 Demo 的程序化占位音效。
    /// 正式版会替换为录制/委托制作的素材，这里先保证不同手感有明显可辨的声音。
    /// </summary>
    public static class DemoAudio
    {
        private const int SampleRate = 48000;

        public static Dictionary<string, AudioClip[]> BuildLibrary()
        {
            var library = new Dictionary<string, AudioClip[]>();
            library["bag_crisp"] = MakeVariants("bag_crisp", 3, rng => Bag(rng, true));
            library["bag_muffled"] = MakeVariants("bag_muffled", 3, rng => Bag(rng, false));
            library["脆"] = MakeVariants("crunch", 3, Crunch);
            library["爆浆"] = MakeVariants("burst", 3, Burst);
            library["拉丝"] = MakeVariants("stretch", 3, Stretch);
            library["软糯"] = MakeVariants("soft", 3, Soft);
            library["闪"] = MakeVariants("sparkle", 3, Sparkle);
            library["miss"] = MakeVariants("miss", 2, Miss);
            return library;
        }

        private static AudioClip[] MakeVariants(string prefix, int count, Func<System.Random, float[]> generator)
        {
            var clips = new AudioClip[count];
            for (var i = 0; i < count; i++)
            {
                var seed = 7919 * (i + 1) + prefix.Length * 131;
                clips[i] = FromData(prefix + "_" + i, generator(new System.Random(seed)));
            }
            return clips;
        }

        private static float[] NewBuffer(float seconds)
        {
            return new float[Mathf.CeilToInt(seconds * SampleRate)];
        }

        private static AudioClip FromData(string name, float[] data)
        {
            var peak = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            if (peak > 0.0001f)
            {
                var gain = 0.8f / peak;
                for (var i = 0; i < data.Length; i++)
                {
                    data[i] *= gain;
                }
            }

            var fade = Mathf.Min(data.Length / 4, SampleRate / 200);
            for (var i = 0; i < fade; i++)
            {
                var k = i / (float)fade;
                data[i] *= k;
                data[data.Length - 1 - i] *= k;
            }

            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Noise(System.Random rng)
        {
            return (float)(rng.NextDouble() * 2.0 - 1.0);
        }

        private static float[] Bag(System.Random rng, bool crisp)
        {
            var data = NewBuffer(0.4f);
            float lp = 0f;
            float prev = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                var n = Noise(rng);
                lp += (n - lp) * 0.06f;
                var hp = n - prev * 0.92f;
                prev = n;

                var flutter = 0.55f + 0.45f * (float)Math.Abs(Math.Sin(t * 160f + rng.NextDouble() * 0.4f));
                var env = Mathf.Exp(-t * 6.5f);
                data[i] = (crisp ? hp : lp) * env * flutter * 0.55f;
            }
            return data;
        }

        private static float[] Crunch(System.Random rng)
        {
            var data = NewBuffer(0.5f);
            var bursts = 5;
            for (var b = 0; b < bursts; b++)
            {
                var start = (float)rng.NextDouble() * 0.28f;
                var length = 0.025f + (float)rng.NextDouble() * 0.05f;
                var startSample = (int)(start * SampleRate);
                var endSample = Mathf.Min(data.Length, startSample + (int)(length * SampleRate));
                for (var i = startSample; i < endSample; i++)
                {
                    var t = (i - startSample) / (float)SampleRate;
                    var env = Mathf.Exp(-t * 75f);
                    data[i] += Noise(rng) * env * 0.65f;
                }

                if (startSample < data.Length)
                {
                    data[startSample] += (float)(rng.NextDouble() * 0.7f + 0.3f);
                }
            }

            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                data[i] += Noise(rng) * Mathf.Exp(-t * 22f) * 0.12f;
            }
            return data;
        }

        private static float[] Burst(System.Random rng)
        {
            var data = NewBuffer(0.55f);
            var phase = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                var freq = Mathf.Lerp(180f, 52f, Mathf.Clamp01(t / 0.55f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                var thump = Mathf.Sin(phase) * Mathf.Exp(-t * 10f) * 0.7f;
                var splat = Noise(rng) * Mathf.Exp(-t * 15f) * 0.5f;
                data[i] = thump + splat;
            }
            return data;
        }

        private static float[] Stretch(System.Random rng)
        {
            var data = NewBuffer(0.55f);
            var phase = 0f;
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                var freq = Mathf.Lerp(140f, 430f, Mathf.Clamp01(t / 0.55f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                var env = Mathf.Clamp01(t * 18f) * Mathf.Exp(-t * 3.2f);
                var body = Mathf.Sin(phase) * 0.35f + Noise(rng) * 0.18f;
                data[i] = body * env;
            }
            return data;
        }

        private static float[] Soft(System.Random rng)
        {
            var data = NewBuffer(0.35f);
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                var low = Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-t * 16f);
                var air = Noise(rng) * Mathf.Exp(-t * 45f) * 0.25f;
                data[i] = low * 0.8f + air;
            }
            return data;
        }

        private static float[] Sparkle(System.Random rng)
        {
            var data = NewBuffer(0.45f);
            var notes = new[] { 1680f, 2340f, 3120f, 3960f };
            for (var n = 0; n < notes.Length; n++)
            {
                var start = n * 0.035f;
                var startSample = (int)(start * SampleRate);
                for (var i = startSample; i < data.Length; i++)
                {
                    var t = (i - startSample) / (float)SampleRate;
                    var env = Mathf.Exp(-t * 18f);
                    data[i] += Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * 0.22f;
                }
            }
            return data;
        }

        private static float[] Miss(System.Random rng)
        {
            var data = NewBuffer(0.3f);
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)SampleRate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 18f) * 0.6f
                          + Noise(rng) * Mathf.Exp(-t * 55f) * 0.18f;
            }
            return data;
        }
    }
}
