using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// The emergency power panel of one tower: the wall box with its knife switch, the tower's main lights (dimmed
    /// through intensity, because <see cref="ReserveViewOptimizer"/> owns <c>Light.enabled</c>), the caged emergency
    /// lamps, pilot lamps, voltmeter and sounds. The player drives the lever through <see cref="BeginThrow"/>,
    /// <see cref="SetThrowProgress"/> and <see cref="EndThrow"/>; the hand follows <see cref="GripPosition"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EmergencyPowerPanel : MonoBehaviour
    {
        /// <summary>Panel placement in tower space: the solid stretch of the east wall right of the entrance.</summary>
        internal static readonly Vector3 TowerPosition = new(4.898f, 0f, -3.85f);
        internal static readonly Quaternion TowerRotation = Quaternion.Euler(0f, -90f, 0f);

        /// <summary>Caged emergency lamps in tower space: over the panel, by the desk and over the bunks.</summary>
        private static readonly (Vector3 Position, float Yaw)[] Fixtures =
        {
            (new Vector3(4.895f, 2.45f, -3.85f), -90f), (new Vector3(3.6f, 2.85f, 4.895f), 180f), (new Vector3(-4.895f, 2.85f, -3.6f), 90f)
        };

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private const float SeatAt = .82f, BreakAt = .12f;

        private EmergencyPowerSettings settings;
        private PowerPanelParts parts;
        private TowerInteractionZone zone;
        private readonly List<(Light Light, float Intensity)> mainLights = new();
        private readonly List<(Renderer Renderer, Color Emission)> mainGlow = new();
        private readonly List<(Light Light, Renderer Lens, Material Material)> emergency = new();
        private MaterialPropertyBlock block;
        private Light faultLight, sparkLight;
        private AudioSource panelAudio, humAudio, frictionAudio, roomAudio;

        private float leverAngle, leverVelocity, needleAngle = 26.7f, needleVelocity;
        private bool hasApplied, appliedBlink;
        private float appliedMainFactor, appliedEmergencyFactor, appliedArc;
        private float mainFactor = 1f, mainChangeTime = -10f, emergencyFactor, emergencyChangeTime = -10f, arcTime = -10f;
        private bool held, throwTargetOn, throwCommitted, appliedMain = true, appliedEmergency;
        private float throwFromAngle, lastProgress;

        /// <summary>Mains, switch position and what is lit in this tower.</summary>
        public TowerPowerState State { get; } = new();

        /// <summary>True while a hand is on the lever.</summary>
        internal bool IsHeld => held;

        /// <summary>The player may throw the switch: there is an outage and nobody is already doing it.</summary>
        internal bool CanOperate => State.CanOperateBreaker && !held;

        /// <summary>Current lever angle about the hinge: 0 is on, <see cref="EmergencyPowerSettings.leverOffAngle"/> is off.</summary>
        internal float LeverAngle => leverAngle;

        internal float OffAngle => settings.leverOffAngle;

        /// <summary>The tuning this panel was built with; the player's switch animation reads its timings.</summary>
        internal EmergencyPowerSettings Settings => settings;
        internal Transform Lever => parts.Lever;

        /// <summary>World point where the left hand closes on the T-grip.</summary>
        internal Vector3 GripPosition => parts.Lever.TransformPoint(PowerPanelModel.GripPoint);

        /// <summary>World direction of the T-grip bar (the hinge axis).</summary>
        internal Vector3 GripAxis => parts.Lever.right;

        /// <summary>Out of the wall, into the room.</summary>
        internal Vector3 Forward => transform.forward;

        /// <summary>Middle of the lever's arc: where the eye rests while working the switch.</summary>
        internal Vector3 FocusPoint => transform.TransformPoint(new Vector3(.03f, 1.12f + PowerPanelModel.Lift, .26f));

        /// <summary>Where the player stands to work the switch, a little to the right so the left hand meets the grip.</summary>
        internal Vector3 StandPoint(float bodyRadius) =>
            transform.TransformPoint(new Vector3(-.15f, 0f, PowerPanelModel.Depth + bodyRadius + .2f));

        /// <summary>A matte runtime material of <paramref name="colour"/> that is safe in a player build (hands, props).</summary>
        internal Material Finish(Color colour, float smoothness) => parts.Kit.Lit(colour, smoothness);

        /// <summary>Built panel parts (tests and the capture tool inspect them).</summary>
        internal PowerPanelParts Parts => parts;
        internal IReadOnlyList<(Light Light, float Intensity)> MainLights => mainLights;
        internal IReadOnlyList<(Light Light, Renderer Lens, Material Material)> EmergencyLights => emergency;

        /// <summary>Builds the panel, its lamps and its interaction zone in <paramref name="tower"/>.</summary>
        internal static EmergencyPowerPanel Install(Transform tower, EmergencyPowerSettings settings)
        {
            var existing = tower.GetComponentInChildren<EmergencyPowerPanel>(true);
            if (existing) return existing;
            var root = new GameObject("Emergency power panel");
            root.transform.SetParent(tower, false);
            root.transform.SetLocalPositionAndRotation(TowerPosition, TowerRotation);
            var panel = root.AddComponent<EmergencyPowerPanel>();
            panel.Build(tower, settings);
            return panel;
        }

        private void Build(Transform tower, EmergencyPowerSettings tuning)
        {
            settings = tuning;
            block = new MaterialPropertyBlock();
            CollectMainLights(tower);
            var template = FindTemplate(tower);
            parts = PowerPanelModel.Build(transform, template);
            var kit = new PowerPanelModel.Kit(template, parts.Owned);
            foreach (var (position, yaw) in Fixtures)
            {
                var fixture = PowerPanelModel.Group(tower, "Emergency lamp");
                fixture.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                var material = kit.Glow(settings.emergencyColor, 0f);
                var lens = PowerPanelModel.BuildEmergencyFixture(fixture, kit, material);
                var lamp = new GameObject("Emergency light", typeof(Light)).GetComponent<Light>();
                lamp.transform.SetParent(fixture, false);
                lamp.transform.SetLocalPositionAndRotation(new Vector3(0, -.02f, .12f), Quaternion.LookRotation(new Vector3(0, -.75f, 1f)));
                lamp.type = LightType.Spot;
                lamp.spotAngle = 150f;
                lamp.innerSpotAngle = 70f;
                lamp.range = settings.emergencyRange;
                lamp.color = settings.emergencyColor;
                lamp.shadows = LightShadows.None;
                lamp.intensity = 0f;
                lamp.enabled = false;
                emergency.Add((lamp, lens, material));
            }

            // A faint red blink on the panel itself, so it can be found in the dark.
            faultLight = SmallLight("Fault blink", new Vector3(.12f, 1.73f + PowerPanelModel.Lift, .32f), new Color(1f, .1f, .05f), .9f);
            sparkLight = SmallLight("Contact spark", transform.InverseTransformPoint(parts.ArcPoint.position), new Color(.6f, .8f, 1f), 1.4f);

            var zoneObject = new GameObject("Emergency power interaction", typeof(BoxCollider));
            zoneObject.transform.SetParent(transform, false);
            var box = zoneObject.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(-.1f, .95f, .86f);
            box.size = new Vector3(1.3f, 1.9f, 1.05f);
            zone = zoneObject.AddComponent<TowerInteractionZone>();
            zone.Configure(TowerInteractionZone.DeviceType.PowerPanel);
            zone.enabled = false;

            panelAudio = Speaker(gameObject, .5f, 14f);
            humAudio = Speaker(gameObject, .4f, 8f);
            humAudio.clip = PowerSounds.Hum;
            humAudio.loop = true;
            frictionAudio = Speaker(parts.Lever.gameObject, .4f, 8f);
            frictionAudio.clip = PowerSounds.Friction;
            frictionAudio.loop = true;
            var ceiling = new GameObject("Mains failure sound");
            ceiling.transform.SetParent(tower, false);
            ceiling.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            roomAudio = Speaker(ceiling, 2.5f, 26f);

            leverAngle = settings.leverOffAngle;
            ApplyLever();
            Apply(force: true);
        }

        private void CollectMainLights(Transform tower)
        {
            foreach (var light in tower.GetComponentsInChildren<Light>(true))
            {
                if (light.type is not (LightType.Point or LightType.Spot) || light.range > 20f) continue;
                var local = tower.InverseTransformPoint(light.transform.position);
                if (Mathf.Abs(local.x) > 5.2f || Mathf.Abs(local.z) > 5.2f || local.y < 0f || local.y > 4.2f) continue;
                mainLights.Add((light, light.intensity));
            }
            foreach (var renderer in tower.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name is not ("Pendant diffuser" or "Desk lamp")) continue;
                var material = renderer.sharedMaterial;
                if (material && material.HasProperty(EmissionId)) mainGlow.Add((renderer, material.GetColor(EmissionId)));
            }
        }

        /// <summary>A URP Lit material already in the tower: its clones keep the player build's shader variants.</summary>
        private static Material FindTemplate(Transform tower)
        {
            foreach (var renderer in tower.GetComponentsInChildren<Renderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (renderer.name == "Pendant diffuser" && material && material.shader.name == "Universal Render Pipeline/Lit") return material;
            }
            foreach (var renderer in tower.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (material && material.shader.name == "Universal Render Pipeline/Lit") return material;
            }
            return null;
        }

        private Light SmallLight(string name, Vector3 localPosition, Color colour, float range)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = localPosition;
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.shadows = LightShadows.None;
            light.intensity = 0f;
            light.enabled = false;
            return light;
        }

        private AudioSource Speaker(GameObject host, float near, float far)
        {
            var source = host.AddComponent<AudioSource>();
            WatchAudio.Route(source, Bus.SFX);
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            source.dopplerLevel = 0f;
            return source;
        }

        private void OnDestroy()
        {
            if (parts == null) return;
            foreach (var owned in parts.Owned)
                if (owned) Destroy(owned);
        }

        // ---------- power ----------

        /// <summary>The mains fail: the main lights stutter out and the panel starts blinking.</summary>
        internal void CutMainPower()
        {
            if (!State.CutMainPower()) return;
            mainChangeTime = Time.time;
            roomAudio.PlayOneShot(PowerSounds.PowerDown, settings.volume);
        }

        /// <summary>The mains come back: the main lights flicker on; the emergency lamps go out.</summary>
        internal void RestoreMainPower()
        {
            if (State.RestoreMainPower()) mainChangeTime = Time.time;
        }

        /// <summary>A new shift: mains on, switch off, every lamp at rest at once.</summary>
        internal void ResetForShift()
        {
            if (held) EndThrow();
            State.Reset();
            leverAngle = settings.leverOffAngle;
            leverVelocity = 0f;
            mainChangeTime = emergencyChangeTime = arcTime = -10f;
            ApplyLever();
            Apply(force: true);
        }

        // ---------- lever ----------

        /// <summary>A hand takes the lever to throw it to the other position.</summary>
        internal bool BeginThrow()
        {
            if (!CanOperate) return false;
            held = true;
            throwTargetOn = !State.BreakerOn;
            throwCommitted = false;
            throwFromAngle = leverAngle;
            lastProgress = 0f;
            return true;
        }

        /// <summary>True when the current throw closes the switch.</summary>
        internal bool ThrowTargetOn => throwTargetOn;

        /// <summary>
        /// Moves the held lever to <paramref name="u"/> (0..1) of the throw's time, along <see cref="ThrowCurve"/>.
        /// The switch changes state where real blades would: on seating in the jaws, or as they leave them.
        /// </summary>
        internal void SetThrowProgress(float u)
        {
            if (!held) return;
            u = Mathf.Clamp01(u);
            var target = throwTargetOn ? 0f : settings.leverOffAngle;
            var previous = leverAngle;
            var progress = ThrowCurve(u);
            leverAngle = Mathf.LerpUnclamped(throwFromAngle, target, progress);
            var travel = Mathf.Abs(leverAngle - previous);
            if (Time.deltaTime > 0f)
                frictionAudio.volume = Mathf.Clamp01(travel / Time.deltaTime / 220f) * settings.volume * .35f;
            if (!frictionAudio.isPlaying && progress < .99f) frictionAudio.Play();

            if (!throwCommitted && (throwTargetOn ? u >= SeatAt : progress >= BreakAt)) Commit();
            if (lastProgress < SeatAt && u >= SeatAt && !throwTargetOn) panelAudio.PlayOneShot(PowerSounds.ClackOn, settings.volume * .45f);
            lastProgress = u;
            ApplyLever();
        }

        /// <summary>The hand lets go; the lever rests at its end stop and the state is final.</summary>
        internal void EndThrow()
        {
            if (!held) return;
            if (!throwCommitted) Commit();
            held = false;
            leverAngle = State.BreakerOn ? 0f : settings.leverOffAngle;
            frictionAudio.Stop();
            ApplyLever();
        }

        private void Commit()
        {
            throwCommitted = true;
            if (!State.SetBreaker(throwTargetOn)) return;
            emergencyChangeTime = arcTime = Time.time;
            panelAudio.PlayOneShot(throwTargetOn ? PowerSounds.ClackOn : PowerSounds.ClackOff, settings.volume);
        }

        /// <summary>
        /// Share of the lever's travel at share <paramref name="u"/> of the throw: a slow break-away against the jaw
        /// springs, an accelerating swing, the hard stop at <see cref="SeatAt"/> and a small recoil that settles.
        /// </summary>
        internal static float ThrowCurve(float u)
        {
            u = Mathf.Clamp01(u);
            if (u < .22f) return .07f * Mathf.SmoothStep(0f, 1f, u / .22f);
            if (u < SeatAt)
            {
                var v = (u - .22f) / (SeatAt - .22f);
                return .07f + .93f * v * v;
            }
            var w = (u - SeatAt) / (1f - SeatAt);
            return 1f - .03f * Mathf.Sin(w * Mathf.PI) * (1f - w);
        }

        private void ApplyLever() => parts.Lever.localRotation = Quaternion.Euler(leverAngle, 0f, 0f);

        // ---------- presentation ----------

        private void Update()
        {
            zone.enabled = CanOperate;
            if (!held)
            {
                // Resting lever: a damped spring to its end stop (only moves after a reset or a cancelled throw).
                var rest = State.BreakerOn ? 0f : settings.leverOffAngle;
                leverAngle = Mathf.SmoothDamp(leverAngle, rest, ref leverVelocity, .08f);
                ApplyLever();
            }
            Apply(force: false);
        }

        private void Apply(bool force)
        {
            var now = Time.time;
            if (force)
            {
                appliedMain = State.MainPower;
                appliedEmergency = State.EmergencyLit;
                mainFactor = State.MainPower ? 1f : 0f;
                emergencyFactor = State.EmergencyLit ? 1f : 0f;
            }
            else
            {
                if (appliedMain != State.MainPower) { appliedMain = State.MainPower; mainChangeTime = now; }
                if (appliedEmergency != State.EmergencyLit) { appliedEmergency = State.EmergencyLit; emergencyChangeTime = now; }
                var sinceMain = now - mainChangeTime;
                mainFactor = State.MainPower
                    ? FlickerIn(sinceMain / Mathf.Max(.01f, settings.mainFlickerInSeconds))
                    : FlickerOut(sinceMain / Mathf.Max(.01f, settings.mainFlickerOutSeconds));
                var sinceEmergency = now - emergencyChangeTime;
                emergencyFactor = State.EmergencyLit
                    ? EmergencyStart(sinceEmergency / Mathf.Max(.01f, settings.emergencyStartSeconds)) *
                      (1f - .035f * Mathf.PerlinNoise(now * 6f, transform.position.x))
                    : Mathf.Clamp01(1f - sinceEmergency / .2f) * (emergencyFactor > 0f ? 1f : 0f);
            }

            var blinkOn = !State.MainPower && !State.BreakerOn && Mathf.Repeat(now, 1.1f) < .45f;
            var volts = State.MainPower ? 230f * Mathf.Ceil(mainFactor) : State.EmergencyLit ? 215f * Mathf.Ceil(emergencyFactor) : 0f;
            var target = Mathf.Lerp(-50f, 50f, volts / 300f);
            var sinceArc = now - arcTime;
            var arc = sinceArc < .14f ? (1f - sinceArc / .14f) * (Mathf.PerlinNoise(now * 80f, 1.3f) * .8f + .4f) : 0f;
            // Steady state (mains on or fully dark, needle at rest, no arc): every light, glow and sound already
            // holds these values, so skip re-applying them each frame.
            var needleSettled = Mathf.Abs(needleAngle - target) < .01f && Mathf.Abs(needleVelocity) < .01f;
            if (!force && hasApplied && needleSettled && arc <= 0f && appliedArc <= 0f && blinkOn == appliedBlink &&
                mainFactor == appliedMainFactor && emergencyFactor == appliedEmergencyFactor)
                return;
            hasApplied = true;
            appliedMainFactor = mainFactor;
            appliedEmergencyFactor = emergencyFactor;
            appliedBlink = blinkOn;
            appliedArc = arc;

            foreach (var (light, intensity) in mainLights)
                if (light) light.intensity = intensity * mainFactor;
            foreach (var (renderer, colour) in mainGlow)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(EmissionId, colour * mainFactor);
                renderer.SetPropertyBlock(block);
            }
            foreach (var (light, lens, material) in emergency)
            {
                light.intensity = settings.emergencyIntensity * emergencyFactor;
                light.enabled = emergencyFactor > .001f;
                PowerPanelModel.Kit.SetGlow(material, settings.emergencyColor, 2.6f * emergencyFactor);
            }

            PowerPanelModel.Kit.SetGlow(parts.MainLampMaterial, new Color(.25f, 1f, .35f), State.MainPower ? 2.2f * mainFactor : 0f);
            PowerPanelModel.Kit.SetGlow(parts.FaultLampMaterial, new Color(1f, .12f, .06f), blinkOn ? 3f : 0f);
            PowerPanelModel.Kit.SetGlow(parts.ReserveLampMaterial, new Color(1f, .55f, .1f), 2.4f * emergencyFactor);
            faultLight.intensity = blinkOn ? .12f : 0f;
            faultLight.enabled = blinkOn;

            // Voltmeter: ~230 V on mains, ~215 V on the emergency supply, 0 in the dark.
            needleAngle = Mathf.SmoothDamp(needleAngle, target, ref needleVelocity, .12f, 900f, force ? 1f : Time.deltaTime);
            if (force) needleAngle = target;
            parts.Needle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle);

            foreach (var glow in parts.ArcGlow) glow.enabled = arc > 0f;
            PowerPanelModel.Kit.SetGlow(parts.ArcMaterial, new Color(.55f, .75f, 1f), 9f * arc);
            sparkLight.intensity = 2.2f * arc;
            sparkLight.enabled = arc > 0f;

            humAudio.volume = settings.volume * .22f * emergencyFactor;
            if (emergencyFactor > 0f && !humAudio.isPlaying) humAudio.Play();
            else if (emergencyFactor <= 0f && humAudio.isPlaying) humAudio.Stop();
        }

        /// <summary>Main lights dying over 0..1: a few hard stutters, a brown-out sag, then dark.</summary>
        internal static float FlickerOut(float x)
        {
            if (x < 0f) return 1f;
            if (x >= .72f) return 0f;
            if (x < .03f) return .35f;
            if (x < .07f) return 1f;
            if (x < .11f) return .15f;
            if (x < .16f) return .85f;
            if (x < .22f) return .05f;
            if (x < .27f) return .6f;
            if (x < .32f) return 0f;
            if (x < .36f) return .4f;
            return Mathf.Lerp(.25f, 0f, (x - .36f) / .36f) * (.75f + .25f * Mathf.Sin(x * 160f));
        }

        /// <summary>Main lights coming back over 0..1.</summary>
        internal static float FlickerIn(float x)
        {
            if (x >= 1f) return 1f;
            if (x < .15f) return .6f;
            if (x < .25f) return 0f;
            if (x < .4f) return .9f;
            if (x < .5f) return .3f;
            return 1f;
        }

        /// <summary>Emergency lamps striking over 0..1: a ballast stutter, then warming to full.</summary>
        internal static float EmergencyStart(float x)
        {
            if (x < .1f) return .7f;
            if (x < .25f) return 0f;
            if (x < .4f) return 1f;
            if (x < .55f) return .25f;
            return Mathf.Lerp(.8f, 1f, Mathf.Clamp01((x - .55f) / 1.8f));
        }
    }
}
