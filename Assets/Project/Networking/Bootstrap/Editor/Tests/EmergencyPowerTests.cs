using NUnit.Framework;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap.Editor.Tests
{
    /// <summary>Emergency power: the tower power rules, the outage schedule, the lever's motion and its clearances.</summary>
    public sealed class EmergencyPowerTests
    {
        [Test]
        public void PowerState_BreakerWorksOnlyInAnOutage_AndLightsTheEmergencyLampsOnlyThen()
        {
            var power = new TowerPowerState();
            Assert.IsTrue(power.MainPower);
            Assert.IsFalse(power.BreakerOn);
            Assert.IsFalse(power.CanOperateBreaker, "no panel interaction while the mains are on");
            Assert.IsFalse(power.SetBreaker(true));

            Assert.IsTrue(power.CutMainPower());
            Assert.IsFalse(power.CutMainPower(), "a second cut changes nothing");
            Assert.IsTrue(power.CanOperateBreaker);
            Assert.IsFalse(power.EmergencyLit, "switch still off");

            Assert.IsTrue(power.SetBreaker(true));
            Assert.IsTrue(power.EmergencyLit);
            Assert.IsFalse(power.SetBreaker(true), "already on");
            Assert.IsTrue(power.SetBreaker(false));
            Assert.IsFalse(power.EmergencyLit);
            Assert.IsTrue(power.SetBreaker(true));

            Assert.IsTrue(power.RestoreMainPower());
            Assert.IsTrue(power.BreakerOn, "the lever stays where it was thrown");
            Assert.IsFalse(power.EmergencyLit, "emergency lamps burn only without mains");

            power.Reset();
            Assert.IsTrue(power.MainPower);
            Assert.IsFalse(power.BreakerOn);
        }

        [Test]
        public void PowerState_RaisesChangedOncePerRealChange()
        {
            var power = new TowerPowerState();
            var changes = 0;
            power.Changed += () => changes++;
            power.CutMainPower();
            power.CutMainPower();
            power.SetBreaker(true);
            power.SetBreaker(true);
            power.Reset();
            power.Reset();
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void Schedule_FiresTheOutageOnceAtItsShiftTime()
        {
            var schedule = new BlackoutSchedule(10f, 0f);
            Assert.AreEqual(BlackoutEvent.None, schedule.Advance(9.9f));
            Assert.AreEqual(BlackoutEvent.Blackout, schedule.Advance(.2f));
            for (var i = 0; i < 100; i++) Assert.AreEqual(BlackoutEvent.None, schedule.Advance(1f), "restore disabled, no repeat");

            schedule.Reset();
            Assert.AreEqual(BlackoutEvent.Blackout, schedule.Advance(10f), "a new shift can black out again");
        }

        [Test]
        public void Schedule_RestoresAfterItsDelay_AndZeroDisablesIt()
        {
            var schedule = new BlackoutSchedule(5f, 3f);
            Assert.AreEqual(BlackoutEvent.Blackout, schedule.Advance(6f));
            Assert.AreEqual(BlackoutEvent.None, schedule.Advance(1.5f));
            Assert.AreEqual(BlackoutEvent.Restore, schedule.Advance(.6f), "1 s overshoot + 1.5 s + .6 s ≥ 3 s");
            Assert.AreEqual(BlackoutEvent.None, schedule.Advance(10f));

            var disabled = new BlackoutSchedule(0f, 0f);
            Assert.AreEqual(BlackoutEvent.None, disabled.Advance(1000f));
            Assert.AreEqual(BlackoutEvent.None, new BlackoutSchedule(1f, 0f).Advance(0f), "no time, no event");
        }

        [Test]
        public void ThrowCurve_BreaksAwaySlowly_AcceleratesIntoTheStop_AndSettlesWithoutJumps()
        {
            Assert.AreEqual(0f, EmergencyPowerPanel.ThrowCurve(0f), 1e-5f);
            Assert.AreEqual(1f, EmergencyPowerPanel.ThrowCurve(1f), 1e-5f);
            Assert.AreEqual(1f, EmergencyPowerPanel.ThrowCurve(.82f), 1e-4f, "blades seat at the stop");
            Assert.Less(EmergencyPowerPanel.ThrowCurve(.2f), .08f, "break-away against the jaw springs is slow");

            var previous = 0f;
            var minimum = 1f;
            for (var i = 1; i <= 1000; i++)
            {
                var u = i / 1000f;
                var p = EmergencyPowerPanel.ThrowCurve(u);
                Assert.Less(Mathf.Abs(p - previous), .005f, $"continuous at u={u}");
                if (u <= .82f) Assert.GreaterOrEqual(p, previous - 1e-6f, $"monotonic until the stop at u={u}");
                else minimum = Mathf.Min(minimum, p);
                previous = p;
            }
            Assert.Greater(minimum, .96f, "the recoil off the stop is small");
        }

        [Test]
        public void LightCurves_EndInTheRightPlace()
        {
            Assert.AreEqual(1f, EmergencyPowerPanel.FlickerOut(-1f));
            Assert.AreEqual(0f, EmergencyPowerPanel.FlickerOut(1f));
            Assert.AreEqual(1f, EmergencyPowerPanel.FlickerIn(1f));
            Assert.AreEqual(0f, EmergencyPowerPanel.EmergencyStart(.2f), "ballast stutter goes dark once");
            Assert.AreEqual(1f, EmergencyPowerPanel.EmergencyStart(5f), 1e-4f);
        }

        [Test]
        public void Settings_LoadTheTuningFile()
        {
            var file = Resources.Load<TextAsset>(EmergencyPowerSettings.ResourcePath);
            Assert.IsNotNull(file, "Resources/Gameplay/EmergencyPower.json is missing");
            var settings = EmergencyPowerSettings.Load();
            Assert.Greater(settings.blackoutAtShiftSeconds, 0f);
            Assert.That(settings.leverOffAngle, Is.InRange(45f, 85f));
            Assert.That(settings.TotalSeconds, Is.InRange(1f, 3f), "the move is quick but not a snap");
            Assert.Greater(settings.ThrowStart, settings.approachSeconds * .5f, "the hand reaches while the body settles");
        }

        [Test]
        public void Lever_KeepsTheGripOutsideTheHousingOverItsWholeArc()
        {
            // The hand only ever touches the T-grip, so a grip that never enters the box means a hand that never does.
            var settings = new EmergencyPowerSettings();
            var hinge = PowerPanelModel.Pivot;
            for (var angle = 0f; angle <= settings.leverOffAngle; angle += 1f)
            {
                var rotation = Quaternion.Euler(angle, 0f, 0f);
                foreach (var x in new[] { -PowerPanelModel.GripLength * .5f, 0f, PowerPanelModel.GripLength * .5f })
                {
                    var grip = hinge + rotation * new Vector3(x, PowerPanelModel.CrossbarAt, PowerPanelModel.GripForward);
                    Assert.Greater(grip.z - PowerPanelModel.GripRadius, PowerPanelModel.Depth, $"grip clear of the front at {angle}°");
                    Assert.Greater(grip.y - PowerPanelModel.GripRadius, PowerPanelModel.Bottom, $"grip above the box floor at {angle}°");
                }
                var tip = hinge + rotation * new Vector3(0f, PowerPanelModel.BladeLength, 0f);
                Assert.Greater(tip.y, PowerPanelModel.Bottom + .05f, $"blade tip clear of the box floor at {angle}°");
                // The crossbar passes in front of the arc barriers (plate + .045 at most).
                var crossbar = hinge + rotation * new Vector3(0f, PowerPanelModel.CrossbarAt, 0f);
                Assert.Greater(crossbar.z - .015f, .02f + .045f, $"crossbar clear of the arc barriers at {angle}°");
            }
        }

        [Test]
        public void Model_BuildsALeverWithItsGripAndALightProofHousing()
        {
            var host = new GameObject("Panel test");
            try
            {
                var parts = PowerPanelModel.Build(host.transform, null);
                Assert.IsNotNull(parts.Lever);
                Assert.AreEqual(PowerPanelModel.Pivot, parts.Lever.localPosition);
                Assert.IsTrue(parts.Lever.GetComponentsInChildren<Renderer>().Length >= 8, "blades, crossbar, stem and grip");
                Assert.IsNotNull(host.transform.Find("Panel body/Housing").GetComponent<BoxCollider>(), "the player cannot walk into the box");
                Assert.IsNotNull(parts.Needle);
                Assert.AreEqual(3, parts.ArcGlow.Length);
                foreach (var owned in parts.Owned) Object.DestroyImmediate(owned);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
