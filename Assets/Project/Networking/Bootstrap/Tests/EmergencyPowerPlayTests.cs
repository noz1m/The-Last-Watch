using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    /// <summary>
    /// Emergency power in the real tower: the outage, the Z prompt at the panel, the first-person throw (hand on the
    /// grip, never inside the box, smooth view), the emergency lamps, and the third-person throw back.
    /// </summary>
    public sealed class EmergencyPowerPlayTests
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [UnityTest]
        public IEnumerator Outage_SwitchThrownInBothViews_LightsFollowAndHandStaysOnTheGrip()
        {
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, ScenePath);
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            T[] InScene<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            try
            {
                // Arrange: a solo shift in tower A, standing at the panel.
                yield return null;
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                InScene<Button>().First(b => b.GetComponentInChildren<Text>(true)?.SourceText() == "⟦lobby.start_shift⟧").onClick.Invoke();
                yield return null;
                yield return null;
                var player = InScene<TowerPlayerController>().Single();
                var power = InScene<EmergencyPower>().Single();
                var panel = power.PanelOf(TowerId.North);
                Assert.IsNotNull(panel, "panel installed in tower A");
                Assert.IsNotNull(power.PanelOf(TowerId.South), "and in tower B");
                foreach (var tower in new[] { TowerId.South, TowerId.North })
                {
                    // The view optimizer deliberately culls a remote tower outside the frustum.
                    Assert.IsTrue(stations.TrySwitch(tower));
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return null;
                    var lamps = power.PanelOf(tower).MainLights.Where(entry => entry.Light.name == "Pendant warm pool").ToArray();
                    Assert.AreEqual(4, lamps.Length);
                    foreach (var a in lamps)
                        foreach (var b in lamps)
                            if (a.Light != b.Light)
                                Assert.Greater(Vector3.Distance(a.Light.transform.position, b.Light.transform.position), 3.8f);
                    foreach (var entry in lamps)
                    {
                        Assert.IsTrue(entry.Light.isActiveAndEnabled && entry.Light.intensity > 0);
                        var glass = entry.Light.transform.parent.Find("Pendant diffuser").GetComponent<Renderer>();
                        Assert.IsTrue(glass.enabled && glass.sharedMaterial.IsKeywordEnabled("_EMISSION"));
                    }
                }
                Assert.That(panel.MainLights.Count, Is.GreaterThanOrEqualTo(3), "pendants, bounce and desk lamp are the main lights");
                Assert.IsTrue(panel.MainLights.All(entry => entry.Light.intensity > 0f), "lit before the outage");
                Assert.IsTrue(panel.EmergencyLights.All(entry => !entry.Light.enabled));

                var motor = player.GetComponent<CharacterController>();
                var heading = Quaternion.LookRotation(-panel.Forward).eulerAngles.y;
                player.Teleport(panel.StandPoint(motor.radius) + panel.Forward * .35f, heading, 10f);
                yield return null;
                Assert.IsNull(player.NearbyInteraction(), "no panel prompt while the mains are on");

                // Act 1: the outage.
                power.TriggerBlackout();
                yield return new WaitForSeconds(2.2f);
                Assert.IsFalse(panel.State.MainPower);
                Assert.IsTrue(panel.MainLights.All(entry => entry.Light.intensity == 0f), "main lights out");
                var zone = player.NearbyInteraction();
                Assert.IsNotNull(zone, "the panel is offered in the dark");
                var prompt = InScene<RectTransform>().Single(r => r.name == "⟦operationsConsole.device_hint⟧" || r.name == "Подсказка устройства" || r.name == "Device hint");
                Assert.IsTrue(prompt.gameObject.activeInHierarchy);
                Assert.AreEqual("⟦power.switch_on⟧", prompt.Find("Action").GetComponent<Text>().SourceText());
                Assert.AreEqual("Z", prompt.Find("Key").GetComponentInChildren<Text>().SourceText());

                // Act 2: first-person throw to on.
                Assert.IsTrue(player.TryOperatePowerSwitch());
                Assert.IsFalse(player.TryOperatePowerSwitch(), "one throw at a time");
                var view = player.ViewCamera.transform;
                var lastForward = view.forward;
                var maxTurnRate = 0f;
                var maxGripGap = 0f;
                var handSeenOnGrip = false;
                string clipping = null;
                // Measure each frame as it is drawn: lever moved in Update, hand placed in LateUpdate, probe after both.
                var probe = new GameObject("Late frame probe").AddComponent<LateFrameProbe>();
                probe.Late = () =>
                {
                    if (Time.deltaTime > 0f)
                        maxTurnRate = Mathf.Max(maxTurnRate, Vector3.Angle(lastForward, view.forward) / Time.deltaTime);
                    lastForward = view.forward;
                    var hand = player.SwitchHand;
                    if (hand == null || !hand.Visible) return;
                    clipping ??= HandInsideHousing(panel, hand.Root);
                    if (player.SwitchHandWeight < .999f) return;
                    handSeenOnGrip = true;
                    maxGripGap = Mathf.Max(maxGripGap, Vector3.Distance(hand.Root.position, panel.GripPosition));
                };
                while (player.IsOperatingSwitch) yield return null;
                Object.Destroy(probe.gameObject);
                Assert.IsNull(clipping, "hand clipped into the housing");
                Assert.IsTrue(handSeenOnGrip, "the hand held the grip during the throw");
                Assert.Less(maxGripGap, .001f, "hand and lever move as one");
                Assert.Less(maxTurnRate, 420f, "the view eases onto the lever, no snap");
                Assert.IsTrue(panel.State.BreakerOn);
                Assert.AreEqual(0f, panel.LeverAngle, .01f, "blades seated in the jaws");
                yield return new WaitForSeconds(1.2f);
                Assert.IsTrue(panel.EmergencyLights.All(entry => entry.Light.enabled && entry.Light.intensity > 0f), "emergency lamps on");
                Assert.IsTrue(panel.MainLights.All(entry => entry.Light.intensity == 0f), "main lights stay out");
                Assert.AreEqual("⟦power.switch_off⟧", prompt.Find("Action").GetComponent<Text>().SourceText());

                // Act 3: third-person throw back to off; the avatar's IK hand tracks the grip.
                player.TogglePerspective();
                Assert.IsTrue(player.IsThirdPerson);
                Assert.IsTrue(player.TryOperatePowerSwitch());
                var pose = stations.ActiveSwitchPose;
                var maxGoalGap = 0f;
                while (player.IsOperatingSwitch)
                {
                    yield return null;
                    Assert.IsFalse(player.SwitchHand != null && player.SwitchHand.Visible, "no first-person hand in third person");
                    if (pose.Weight >= .999f) maxGoalGap = Mathf.Max(maxGoalGap, Vector3.Distance(pose.HandGoal, panel.GripPosition));
                }
                Assert.Greater(maxGoalGap, 0f, "the IK hand was used");
                Assert.Less(maxGoalGap, .12f, "IK wrist goal stays a palm's length from the grip");
                Assert.IsFalse(panel.State.BreakerOn);
                Assert.AreEqual(panel.OffAngle, panel.LeverAngle, .01f);
                yield return new WaitForSeconds(.4f);
                Assert.IsTrue(panel.EmergencyLights.All(entry => !entry.Light.enabled), "emergency lamps off again");
                player.TogglePerspective();

                // Act 4: mains back.
                power.RestoreMainPower();
                yield return new WaitForSeconds(1f);
                Assert.IsTrue(panel.MainLights.All(entry => entry.Light.intensity > 0f), "main lights back");
                Assert.IsNull(player.NearbyInteraction(), "panel not offered with mains on");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
            }
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        /// <summary>Name and position of a first-person hand piece inside the panel box, or null when none is.</summary>
        private static string HandInsideHousing(EmergencyPowerPanel panel, Transform hand)
        {
            foreach (var piece in hand.GetComponentsInChildren<Renderer>())
            {
                var local = panel.transform.InverseTransformPoint(piece.bounds.center);
                if (local.z < PowerPanelModel.Depth - .004f && Mathf.Abs(local.x) < PowerPanelModel.Width * .5f &&
                    local.y > PowerPanelModel.Bottom + PowerPanelModel.Lift && local.y < PowerPanelModel.Top + PowerPanelModel.Lift)
                    return $"{piece.name} at {local}";
            }
            return null;
        }
    }

    /// <summary>Runs a check after every other LateUpdate of the frame.</summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class LateFrameProbe : MonoBehaviour
    {
        internal System.Action Late;
        private void LateUpdate() => Late?.Invoke();
    }
}
