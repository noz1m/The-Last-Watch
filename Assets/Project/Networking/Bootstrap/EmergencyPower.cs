using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// The tower outage story beat. Installs an <see cref="EmergencyPowerPanel"/> in both towers, cuts the mains at the
    /// shift time set in <c>EmergencyPower.json</c> (or whenever <see cref="TriggerBlackout"/> is called), tells the
    /// player over the radio where the panel is, darkens the room's ambient while its lights are out, and resets
    /// everything when a shift starts or ends. F9 toggles an outage in the editor and development builds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EmergencyPower : MonoBehaviour
    {
        private const string CaptureArgument = "-power-capture";

        private GameCompositionRoot root;
        private DispatcherStations stations;
        private TowerPlayerController player;
        private DispatcherRadio radio;
        private BlackoutSchedule schedule;
        private readonly Dictionary<TowerId, EmergencyPowerPanel> panels = new();
        private bool wasRunning;

        private float ambientScale = 1f;
        private bool ambientOverridden;
        private Color baseSky, baseEquator, baseGround, writtenSky, writtenEquator, writtenGround;

        /// <summary>Tuning in use.</summary>
        public EmergencyPowerSettings Settings { get; private set; }

        /// <summary>True while at least one tower runs without mains.</summary>
        public bool IsBlackout => panels.Values.Any(panel => panel && !panel.State.MainPower);

        /// <summary>The panel of <paramref name="tower"/>, or null before installation.</summary>
        public EmergencyPowerPanel PanelOf(TowerId tower) => panels.TryGetValue(tower, out var panel) ? panel : null;

        /// <summary>Shift seconds counted towards the scheduled outage.</summary>
        internal float ShiftSeconds => schedule?.Elapsed ?? 0f;

        private void Start()
        {
            root = GetComponent<GameCompositionRoot>();
            radio = GetComponent<DispatcherRadio>();
            stations = InScene<DispatcherStations>();
            player = InScene<TowerPlayerController>();
            Settings = EmergencyPowerSettings.Load();
            schedule = new BlackoutSchedule(Settings.blackoutAtShiftSeconds, Settings.restoreMainAfterSeconds);
            if (!stations || !player)
            {
                enabled = false;
                return;
            }
            foreach (var tower in new[] { TowerId.North, TowerId.South })
            {
                var transform = stations.GetTower(tower);
                if (transform) panels[tower] = EmergencyPowerPanel.Install(transform, Settings);
            }
            player.RefreshInteractions();

            var args = Environment.GetCommandLineArgs();
            var capture = Array.IndexOf(args, CaptureArgument);
            if (capture >= 0 && capture + 1 < args.Length) StartCoroutine(CaptureEvidence(args[capture + 1]));
        }

        private T InScene<T>() where T : Component =>
            gameObject.scene.GetRootGameObjects().Select(go => go.GetComponentInChildren<T>(true)).FirstOrDefault(found => found);

        private void Update()
        {
            var running = root && root.Session.State == GameSessionState.Running;
            if (running != wasRunning) ResetShift();
            wasRunning = running;
            if (running)
            {
                switch (schedule.Advance(Time.deltaTime))
                {
                    case BlackoutEvent.Blackout: TriggerBlackout(); break;
                    case BlackoutEvent.Restore: RestoreMainPower(); break;
                }
            }
            if ((!player || !player.Terminal || !player.Terminal.Blocks) && (Application.isEditor || Debug.isDebugBuild) && Keyboard.current?.f9Key.wasPressedThisFrame == true)
            {
                if (IsBlackout) RestoreMainPower();
                else TriggerBlackout();
            }
        }

        /// <summary>Cuts the mains in both towers now (story hook). The radio says where the emergency switch is.</summary>
        public void TriggerBlackout()
        {
            var any = false;
            foreach (var panel in panels.Values)
            {
                if (!panel || !panel.State.MainPower) continue;
                panel.CutMainPower();
                any = true;
            }
            if (any && radio) radio.Announce("⟦power.radio_blackout⟧");
        }

        /// <summary>Brings the mains back in both towers (story hook).</summary>
        public void RestoreMainPower()
        {
            foreach (var panel in panels.Values)
                if (panel) panel.RestoreMainPower();
        }

        private void ResetShift()
        {
            schedule.Reset();
            player.CancelPowerSwitch();
            foreach (var panel in panels.Values)
                if (panel) panel.ResetForShift();
        }

        // ---------- ambient ----------

        private void LateUpdate()
        {
            var target = 1f;
            var view = player ? player.ViewCamera : null;
            if (view && stations && panels.TryGetValue(stations.ActiveTower, out var panel) && panel && !panel.State.MainPower)
            {
                var local = stations.ActiveTowerTransform.InverseTransformPoint(view.transform.position);
                if (Mathf.Abs(local.x) < 5.1f && Mathf.Abs(local.z) < 5.1f && local.y > -.3f && local.y < 4.3f)
                    target = Mathf.Clamp01(Settings.roomAmbientScale);
            }
            ambientScale = Mathf.MoveTowards(ambientScale, target, Time.unscaledDeltaTime / 1.2f);
            ApplyAmbient(ambientScale);
        }

        private void ApplyAmbient(float scale)
        {
            if (!ambientOverridden && scale >= .999f) return;
            if (!ambientOverridden || RenderSettings.ambientSkyColor != writtenSky ||
                RenderSettings.ambientEquatorColor != writtenEquator || RenderSettings.ambientGroundColor != writtenGround)
            {
                // First override, or day/night changed the ambient meanwhile: that is the new base.
                baseSky = RenderSettings.ambientSkyColor;
                baseEquator = RenderSettings.ambientEquatorColor;
                baseGround = RenderSettings.ambientGroundColor;
                ambientOverridden = true;
            }
            if (scale >= .999f)
            {
                RestoreAmbient();
                return;
            }
            RenderSettings.ambientSkyColor = writtenSky = baseSky * scale;
            RenderSettings.ambientEquatorColor = writtenEquator = baseEquator * scale;
            RenderSettings.ambientGroundColor = writtenGround = baseGround * scale;
        }

        private void RestoreAmbient()
        {
            if (!ambientOverridden) return;
            RenderSettings.ambientSkyColor = baseSky;
            RenderSettings.ambientEquatorColor = baseEquator;
            RenderSettings.ambientGroundColor = baseGround;
            ambientOverridden = false;
        }

        private void OnDisable() => RestoreAmbient();

        // ---------- evidence capture: -power-capture <folder> ----------

        private IEnumerator CaptureEvidence(string folder)
        {
            Directory.CreateDirectory(folder);
            string Shot(string name) => Path.Combine(folder, name);
            var console = InScene<OperationsConsole>();
            yield return new WaitForSecondsRealtime(2.5f);
            console.CaptureStartShift();
            yield return new WaitForSecondsRealtime(2f);
            if (stations.ActiveTower != TowerId.North) stations.TrySwitch(TowerId.North);
            player.BeginWalking();
            yield return new WaitForSecondsRealtime(.5f);
            var panel = panels[TowerId.North];
            var stand = panel.StandPoint(.3f) + panel.Forward * .45f + panel.transform.right * .2f;
            player.Teleport(stand, Quaternion.LookRotation(-panel.Forward).eulerAngles.y, 12f);
            yield return new WaitForSecondsRealtime(1f);
            ScreenCapture.CaptureScreenshot(Shot("01-mains-on.png"));
            yield return new WaitForSecondsRealtime(.4f);
            TriggerBlackout();
            yield return new WaitForSecondsRealtime(.42f);
            ScreenCapture.CaptureScreenshot(Shot("02-blackout-flicker.png"));
            yield return new WaitForSecondsRealtime(3f);
            ScreenCapture.CaptureScreenshot(Shot("03-blackout-prompt.png"));
            yield return new WaitForSecondsRealtime(.4f);

            yield return CaptureThrow(Shot, "fp-on");
            yield return new WaitForSecondsRealtime(1.6f);
            ScreenCapture.CaptureScreenshot(Shot("07-fp-emergency-on.png"));
            yield return new WaitForSecondsRealtime(.4f);

            // Room overview and a close look at the panel, from a free camera.
            var view = player.ViewCamera.transform;
            var room = stations.ActiveTowerTransform;
            player.enabled = false;
            view.position = room.TransformPoint(new Vector3(-3.6f, 1.75f, 3.4f));
            view.rotation = Quaternion.LookRotation(room.TransformPoint(new Vector3(3.5f, 1.2f, -3.2f)) - view.position);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Shot("08-room-emergency.png"));
            yield return new WaitForSecondsRealtime(.3f);
            view.position = panel.transform.TransformPoint(new Vector3(.28f, 1.42f, .78f));
            view.rotation = Quaternion.LookRotation(panel.transform.TransformPoint(new Vector3(0f, 1.25f, .1f)) - view.position);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Shot("09-panel-closeup-on.png"));
            yield return new WaitForSecondsRealtime(.3f);
            view.position = panel.transform.TransformPoint(new Vector3(-.75f, 1.3f, .55f));
            view.rotation = Quaternion.LookRotation(panel.transform.TransformPoint(new Vector3(0f, 1.2f, .2f)) - view.position);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Shot("10-panel-side-on.png"));
            yield return new WaitForSecondsRealtime(.3f);
            player.enabled = true;

            // Third person: off, then on again.
            captureIndex = 10;
            sideCamera = new GameObject("Power capture side camera").AddComponent<Camera>();
            sideCamera.CopyFrom(player.ViewCamera);
            sideCamera.depth = player.ViewCamera.depth + 10f;
            sideCamera.fieldOfView = 50f;
            sideCamera.transform.position = panel.transform.TransformPoint(new Vector3(.95f, 1.45f, .95f));
            sideCamera.transform.rotation = Quaternion.LookRotation(panel.transform.TransformPoint(new Vector3(0f, 1.15f, .35f)) - sideCamera.transform.position);
            sideCamera.enabled = false;
            player.Teleport(stand, Quaternion.LookRotation(-panel.Forward).eulerAngles.y, 18f);
            player.TogglePerspective();
            yield return new WaitForSecondsRealtime(.8f);
            yield return CaptureThrow(Shot, "tp-off");
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(Shot("14-tp-off.png"));
            captureIndex = 14;
            yield return new WaitForSecondsRealtime(.6f);
            yield return CaptureThrow(Shot, "tp-on");
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(Shot("18-tp-on.png"));
            yield return new WaitForSecondsRealtime(.6f);
            Destroy(sideCamera.gameObject);
            sideCamera = null;
            // The existing first-person flashlight hand, in the same build, for comparison.
            player.TogglePerspective();
            player.ToggleFlashlight();
            yield return new WaitForSecondsRealtime(.8f);
            ScreenCapture.CaptureScreenshot(Shot("19-flashlight-hand.png"));
            yield return new WaitForSecondsRealtime(.4f);
            Application.Quit();
        }

        private int captureIndex = 3;
        private Camera sideCamera;

        private IEnumerator CaptureThrow(Func<string, string> shot, string label)
        {
            if (!player.TryOperatePowerSwitch())
            {
                Debug.LogError($"Power capture: could not operate the switch ({label}).");
                yield break;
            }
            var tuning = Settings;
            var start = Time.time;
            foreach (var (at, name) in new[]
                     {
                         (tuning.reachStartSeconds + tuning.reachSeconds * .55f, "reach"),
                         (tuning.ThrowStart + tuning.throwSeconds * .5f, "throw"),
                         (tuning.ThrowStart + tuning.throwSeconds * .9f, "seat")
                     })
            {
                while (Time.time - start < at) yield return null;
                captureIndex++;
                ScreenCapture.CaptureScreenshot(shot($"{captureIndex:00}-{label}-{name}.png"));
                yield return null;
                if (sideCamera != null && name != "reach")
                {
                    // Same moment from the side: the hand on the grip is hidden behind the head from the follow camera.
                    sideCamera.enabled = true;
                    yield return null;
                    ScreenCapture.CaptureScreenshot(shot($"{captureIndex:00}-{label}-{name}-side.png"));
                    yield return null;
                    sideCamera.enabled = false;
                }
            }
            while (player.IsOperatingSwitch) yield return null;
        }
    }
}
