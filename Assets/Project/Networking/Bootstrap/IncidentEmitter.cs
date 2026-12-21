using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>One spatial source. Emission stops before the last particles disperse.</summary>
    internal sealed class IncidentEmitter
    {
        private readonly GameObject source;
        private readonly ParticleSystem plume, flame, embers;
        private readonly ParticleSystemRenderer smokeRenderer;
        private readonly Light glow;
        private readonly AudioSource sound;
        private readonly bool fire;
        private float level, age, cooling;

        public IncidentEmitter(Transform parent, Vector3 origin, bool burning, Material[] materials, AudioClip clip, int layer, bool secondary)
        {
            fire = burning;
            source = new GameObject(fire ? "Wildfire" : "Steam vent");
            source.layer = layer;
            source.transform.SetParent(parent, false);
            source.transform.position = origin;
            plume = Layer("Plume", materials[0], fire ? .94f : .14f, fire ? 1.7f : .65f,
                fire ? 6.5f : 3.2f, fire ? 2.15f : 2.8f, fire ? .87f : .69f);
            smokeRenderer = plume.GetComponent<ParticleSystemRenderer>();
            if (fire)
            {
                flame = Layer("Flames", materials[1], 1.16f, 1.87f, 1.25f, 2.68f, 1);
                embers = Layer("Embers", materials[2], 1.1f, .078f, 2.1f, 4.7f, 1);
                if (secondary) return; // Share the main fire’s light and audio.
                glow = source.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.range = 14;
                glow.color = new Color(1,.38f,.09f);
                glow.shadows = LightShadows.None;
                glow.intensity = 0;
            }
            sound = source.AddComponent<AudioSource>();
            WatchAudio.Route(sound, Bus.SFX);
            sound.spatialBlend = 1;
            sound.rolloffMode = AudioRolloffMode.Linear;
            sound.minDistance = 3;
            sound.maxDistance = fire ? 46 : 27;
            sound.dopplerLevel = 0;
            sound.loop = true;
            sound.volume = 0;
            sound.clip = clip;
            sound.Play();
        }

        private ParticleSystem Layer(string label, Material material, float radius, float size,
            float lifetime, float speed, float opacity)
        {
            bool smoke = label == "Plume", spark = label == "Embers";
            var node = new GameObject(label);
            node.layer = source.layer;
            node.transform.SetParent(source.transform, false);
            node.transform.localPosition = Vector3.up * (smoke && fire ? .72f : -.55f);
            node.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = node.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.maxParticles = smoke ? 80 : spark ? 40 : 56;
            // A newly selected CCTV feed needs a developed plume on its first frame.
            main.cullingMode = smoke ? ParticleSystemCullingMode.AlwaysSimulate : ParticleSystemCullingMode.Pause;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime*.72f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed*.76f, speed*1.23f);
            main.startSize = new ParticleSystem.MinMaxCurve(size*.72f, size*1.25f);
            main.startRotation = new ParticleSystem.MinMaxCurve(smoke ? -3f : -.22f, smoke ? 3f : .22f);
            var tint = !smoke ? (spark ? new Color(1,.43f,.045f) : Color.white) :
                fire ? new Color(.105f,.094f,.087f) : new Color(.81f,.88f,.93f);
            main.startColor = new ParticleSystem.MinMaxGradient(tint*.78f, tint);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = radius;
            shape.angle = spark ? 27 : smoke && !fire ? 13 : 7;
            var wind = ps.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = fire ? (smoke ? .72f : .24f) : -1.42f;
            wind.z = .15f;
            var noise = ps.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Medium;
            noise.strength = spark ? .83f : smoke ? .44f : .22f;
            noise.frequency = .55f;
            noise.scrollSpeed = .48f;
            var growth = ps.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1, smoke ?
                AnimationCurve.EaseInOut(0,.55f,1,fire ? 3.6f : 5.4f) :
                AnimationCurve.EaseInOut(0,1,1,.17f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(opacity,.09f),
                    new GradientAlphaKey(opacity*.8f,.48f), new GradientAlphaKey(0,1) });
            fade.color = gradient;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            // Keep embers visible in 320px CCTV thumbnails without enlarging the plume.
            renderer.minParticleSize = spark ? .004f : 0;
            renderer.maxParticleSize = 1;
            renderer.sortingFudge = smoke ? 1 : 0;
            SetRate(ps, 0);
            ps.Play();
            return ps;
        }

        private static void SetRate(ParticleSystem ps, float rate)
        {
            var emission = ps.emission;
            emission.rateOverTime = rate;
        }

        public bool Advance(float dt, float target)
        {
            age += dt;
            cooling = target > 0 ? 0 : cooling + dt;
            if (cooling > 8) return true;
            level = Mathf.MoveTowards(level, target, dt * (target > level ? .55f : .85f));
            float flicker = Mathf.PerlinNoise(age*7, 3.31f);
            SetRate(plume, level * (fire ? 13 : 24));
            if (fire)
            {
                var main = flame.main;
                float scale = .45f + .55f * level;
                main.startSize = new ParticleSystem.MinMaxCurve(1.35f * scale, 2.34f * scale);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.04f * scale, 3.3f * scale);
                SetRate(flame, level * (34 + 18*flicker));
                SetRate(embers, level * (10 + 24*Mathf.Pow(flicker, 3)));
                if (glow) glow.intensity = level * (7 + 10*flicker);
            }
            if (sound) sound.volume = level * .72f;
            // Paused offscreen systems cannot drain by themselves.
            if (level == 0 && !smokeRenderer.isVisible) return true;
            return level == 0 && plume.particleCount == 0 &&
                   (!fire || (flame.particleCount == 0 && embers.particleCount == 0));
        }

        public void Dispose() => Object.Destroy(source);
    }
}
