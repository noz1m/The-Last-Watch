using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Sounds of the outage and the knife switch, synthesised once like the radio tone (no audio assets to license).
    /// Every clip uses a fixed seed, so it sounds the same on every launch.
    /// </summary>
    internal static class PowerSounds
    {
        private const int Rate = 22050;
        private static AudioClip powerDown, clackOn, clackOff, hum, friction;

        /// <summary>Mains dying: a transformer hum sagging in pitch, relay ticks, then silence.</summary>
        internal static AudioClip PowerDown => powerDown ? powerDown : powerDown = Make("Mains failure", 1.9f, 11, (t, noise) =>
        {
            var sag = Mathf.Lerp(100f, 38f, Mathf.Pow(t / 1.9f, .6f));
            var envelope = Mathf.Clamp01(1f - t / 1.9f);
            var phase = 2 * Mathf.PI * sag * t;
            var hum = (Mathf.Sin(phase) * .5f + Mathf.Sin(phase * 2) * .3f + Mathf.Sin(phase * 3) * .12f) * envelope * envelope;
            var ticks = 0f;
            foreach (var at in new[] { .05f, .23f, .31f, .62f })
                ticks += Burst(t - at, .012f) * noise * .9f;
            var thump = Mathf.Sin(2 * Mathf.PI * 55f * t) * Burst(t, .18f) * .7f;
            return hum * .55f + ticks + thump;
        });

        /// <summary>Blades driven home: a heavy mechanical clunk with a short electric crackle.</summary>
        internal static AudioClip ClackOn => clackOn ? clackOn : clackOn = Make("Knife switch on", .75f, 23, (t, noise) =>
            Clunk(t, noise) + Crackle(t, noise, .25f) * .55f);

        /// <summary>Blades pulled out of the jaws: a lighter clank and a sharp break spark.</summary>
        internal static AudioClip ClackOff => clackOff ? clackOff : clackOff = Make("Knife switch off", .6f, 37, (t, noise) =>
            Clunk(t, noise) * .7f + Crackle(t, noise, .12f) * .7f);

        /// <summary>Looping 50 Hz buzz of the emergency supply.</summary>
        internal static AudioClip Hum => hum ? hum : hum = Make("Emergency hum", 1f, 5, loop: true, sample: (t, noise) =>
        {
            var phase = 2 * Mathf.PI * 100f * t;
            return Mathf.Sin(phase) * .35f + Mathf.Sin(phase * 2) * .15f + Mathf.Sin(phase * 3) * .08f + noise * .03f;
        });

        /// <summary>Looping metal-on-metal scrape, scaled by the lever's speed.</summary>
        internal static AudioClip Friction => friction ? friction : friction = Make("Lever friction", 1f, 51, loop: true, sample: (t, noise) =>
        {
            var grain = Mathf.Sin(2 * Mathf.PI * 1650f * t + Mathf.Sin(2 * Mathf.PI * 37f * t) * 3f) * .25f;
            return (noise * .5f + grain) * (.75f + .25f * Mathf.Sin(2 * Mathf.PI * 9f * t));
        });

        private static float Clunk(float t, float noise)
        {
            var body = Mathf.Sin(2 * Mathf.PI * 82f * t) * Burst(t, .16f) * .9f;
            var ring = (Mathf.Sin(2 * Mathf.PI * 1870f * t) * .5f + Mathf.Sin(2 * Mathf.PI * 3120f * t) * .35f) * Burst(t, .07f);
            var impact = noise * Burst(t, .015f);
            return body + ring * .6f + impact * .8f;
        }

        private static float Crackle(float t, float noise, float length)
        {
            if (t > length) return 0f;
            var spikes = Mathf.PerlinNoise(t * 900f, 3.1f) > .62f ? 1f : .15f;
            return noise * spikes * (1f - t / length);
        }

        private static float Burst(float t, float decay) => t < 0f ? 0f : Mathf.Exp(-t / decay);

        private static AudioClip Make(string name, float seconds, int seed, System.Func<float, float, float> sample = null, bool loop = false)
        {
            var random = new System.Random(seed);
            var data = new float[Mathf.CeilToInt(seconds * Rate)];
            var peak = .0001f;
            for (var i = 0; i < data.Length; i++)
            {
                var noise = (float)(random.NextDouble() * 2 - 1);
                data[i] = sample(i / (float)Rate, noise);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            // Normalise, and fade the last 10 ms so one-shots end without a click (loops are periodic already).
            var fade = loop ? 0 : Rate / 100;
            for (var i = 0; i < data.Length; i++)
                data[i] = data[i] / peak * .85f * (fade > 0 && i > data.Length - fade ? (data.Length - i) / (float)fade : 1f);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
