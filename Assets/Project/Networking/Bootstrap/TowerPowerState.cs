using System;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Power logic of one tower, free of Unity so it can be unit-tested: the mains feed, the emergency breaker
    /// (the knife switch on the wall panel) and which lights that leaves burning.
    /// </summary>
    public sealed class TowerPowerState
    {
        /// <summary>True while the tower is fed by the mains; the main lights burn only then.</summary>
        public bool MainPower { get; private set; } = true;

        /// <summary>Position of the emergency knife switch: true is "on" (blades in the jaws).</summary>
        public bool BreakerOn { get; private set; }

        /// <summary>The emergency lights burn only when the breaker is on and the mains are gone.</summary>
        public bool EmergencyLit => !MainPower && BreakerOn;

        /// <summary>The panel is offered to the player only during an outage.</summary>
        public bool CanOperateBreaker => !MainPower;

        /// <summary>Raised after any of the values above changed.</summary>
        public event Action Changed;

        /// <summary>Cuts the mains. Returns false when they were already gone.</summary>
        public bool CutMainPower()
        {
            if (!MainPower) return false;
            MainPower = false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Brings the mains back; the switch keeps its position. Returns false when they were already on.</summary>
        public bool RestoreMainPower()
        {
            if (MainPower) return false;
            MainPower = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Throws the knife switch. Refused while the mains are on or when it already is in that position.</summary>
        public bool SetBreaker(bool on)
        {
            if (!CanOperateBreaker || BreakerOn == on) return false;
            BreakerOn = on;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Start of a shift: mains on, switch off.</summary>
        public void Reset()
        {
            if (MainPower && !BreakerOn) return;
            MainPower = true;
            BreakerOn = false;
            Changed?.Invoke();
        }
    }

    /// <summary>What <see cref="BlackoutSchedule.Advance"/> asks the towers to do this frame.</summary>
    public enum BlackoutEvent
    {
        None,
        Blackout,
        Restore
    }

    /// <summary>
    /// The story beat in shift time: one outage <see cref="BlackoutAtSeconds"/> into the shift, and the mains
    /// back <see cref="RestoreAfterSeconds"/> later (never when that is 0). A value of 0 or less disables the beat.
    /// </summary>
    public sealed class BlackoutSchedule
    {
        private float elapsed, sinceBlackout;
        private bool blackedOut, restored;

        /// <summary>Creates a schedule; both times are seconds of running shift.</summary>
        public BlackoutSchedule(float blackoutAtSeconds, float restoreAfterSeconds)
        {
            BlackoutAtSeconds = blackoutAtSeconds;
            RestoreAfterSeconds = restoreAfterSeconds;
        }

        /// <summary>Seconds of shift before the outage; 0 or less: the schedule never fires.</summary>
        public float BlackoutAtSeconds { get; }

        /// <summary>Seconds of outage before the mains return; 0 or less: they stay off for the shift.</summary>
        public float RestoreAfterSeconds { get; }

        /// <summary>Shift seconds counted so far.</summary>
        public float Elapsed => elapsed;

        /// <summary>Counts shift time and reports the beat that falls in this step, at most one per call.</summary>
        public BlackoutEvent Advance(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || BlackoutAtSeconds <= 0f) return BlackoutEvent.None;
            elapsed += deltaSeconds;
            if (!blackedOut)
            {
                if (elapsed < BlackoutAtSeconds) return BlackoutEvent.None;
                blackedOut = true;
                sinceBlackout = elapsed - BlackoutAtSeconds;
                return BlackoutEvent.Blackout;
            }
            if (restored || RestoreAfterSeconds <= 0f) return BlackoutEvent.None;
            sinceBlackout += deltaSeconds;
            if (sinceBlackout < RestoreAfterSeconds) return BlackoutEvent.None;
            restored = true;
            return BlackoutEvent.Restore;
        }

        /// <summary>A new shift: the beat can fire again.</summary>
        public void Reset()
        {
            elapsed = sinceBlackout = 0f;
            blackedOut = restored = false;
        }
    }
}
