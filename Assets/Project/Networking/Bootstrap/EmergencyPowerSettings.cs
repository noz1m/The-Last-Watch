using System;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Tuning of the tower outage and the emergency power panel, read from
    /// <c>Resources/Gameplay/EmergencyPower.json</c>; the defaults below apply to any value the file leaves out.
    /// </summary>
    [Serializable]
    public sealed class EmergencyPowerSettings
    {
        internal const string ResourcePath = "Gameplay/EmergencyPower";

        [Tooltip("Seconds of running shift before the mains fail; 0 disables the story beat.")]
        public float blackoutAtShiftSeconds = 180f;
        [Tooltip("Seconds of outage before the mains come back; 0 keeps them off for the rest of the shift.")]
        public float restoreMainAfterSeconds = 0f;

        [Header("Lights")]
        public float mainFlickerOutSeconds = 1.7f;
        public float mainFlickerInSeconds = .6f;
        public Color emergencyColor = new Color(1f, .36f, .19f);
        public float emergencyIntensity = 3.4f;
        public float emergencyRange = 7.5f;
        public float emergencyStartSeconds = .55f;
        [Tooltip("Ambient multiplier while the camera is inside a tower without mains (night ambient otherwise lights the room).")]
        public float roomAmbientScale = .3f;

        [Header("Switch animation (seconds)")]
        public float approachSeconds = .42f;
        public float reachStartSeconds = .16f;
        public float reachSeconds = .42f;
        public float throwSeconds = .72f;
        public float holdSeconds = .1f;
        public float releaseSeconds = .36f;
        [Tooltip("Lever angle about the hinge; 0 is on (blades in the jaws), this is off (swung out and down).")]
        public float leverOffAngle = 60f;

        [Header("Audio")]
        public float volume = .8f;

        /// <summary>Second at which the hand starts to throw the lever.</summary>
        public float ThrowStart => reachStartSeconds + reachSeconds;

        /// <summary>Length of the whole interaction, approach to release.</summary>
        public float TotalSeconds => ThrowStart + throwSeconds + holdSeconds + releaseSeconds;

        /// <summary>Reads the JSON tuning file; missing or broken files fall back to the defaults.</summary>
        public static EmergencyPowerSettings Load()
        {
            var settings = new EmergencyPowerSettings();
            var file = Resources.Load<TextAsset>(ResourcePath);
            if (!file) return settings;
            try
            {
                JsonUtility.FromJsonOverwrite(file.text, settings);
            }
            catch (ArgumentException error)
            {
                Debug.LogWarning($"EmergencyPower.json ignored: {error.Message}");
            }
            return settings;
        }
    }
}
