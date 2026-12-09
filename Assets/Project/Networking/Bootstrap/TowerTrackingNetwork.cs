using System;
using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class TowerTrackingNetwork : MonoBehaviour
    {
        [Serializable]
        public struct Sensor
        {
            [SerializeField] private string id;
            [SerializeField] private TowerId tower;
            [SerializeField] private Transform origin;
            [SerializeField] private float radius;
            public string Id => id;
            public TowerId Tower => tower;
            public Vector3 Position => origin.position;
            public float Radius => radius;
        }

        public enum ContactPhase { Entered, Updated, Exited }
        public readonly struct Contact
        {
            public readonly string SensorId;
            public readonly string TargetId;
            public readonly Vector3 Position;
            public readonly double SampleTime;
            public readonly ContactPhase Phase;

            internal Contact(string sensorId, string targetId, Vector3 position, double sampleTime, ContactPhase phase)
            {
                SensorId = sensorId;
                TargetId = targetId;
                Position = position;
                SampleTime = sampleTime;
                Phase = phase;
            }
        }

        [SerializeField] private DispatcherStations stations;
        [SerializeField] private Transform localDispatcher;
        [SerializeField] private Transform remoteDispatcher;
        [SerializeField] private Sensor[] sensors;

        private readonly Dictionary<string, Transform> targets = new(StringComparer.Ordinal);
        private readonly Dictionary<(int sensor, string target), Contact> contacts = new();
        private readonly List<(int sensor, string target)> expired = new();
        private readonly List<Contact> events = new();
        private readonly List<string> missingTargets = new();
        private const double SampleInterval = .2;
        private double nextSample;
        public bool CanRead => stations && stations.ActiveTower == TowerId.South;

        internal void CopySensors(List<Sensor> destination)
        {
            destination.Clear();
            if (CanRead) destination.AddRange(sensors);
        }

        // Live role-filtered events. Call CopyContacts after gaining access for a snapshot.
        public event Action<Contact> ContactChanged;

        private void Awake()
        {
            RegisterTarget("local-dispatcher", localDispatcher);
            RegisterTarget("remote-dispatcher", remoteDispatcher);
        }

        /// <summary>Register a moving object under a unique, stable game ID.</summary>
        public bool RegisterTarget(string id, Transform target) =>
            !string.IsNullOrWhiteSpace(id) && target && targets.TryAdd(id, target);

        /// <summary>Unregister a target. The following sample emits its exit contacts.</summary>
        public bool UnregisterTarget(string id) => id != null && targets.Remove(id);

        public bool TryGetSensor(string id, out Sensor sensor)
        {
            foreach (var candidate in sensors)
                if (candidate.Id == id)
                {
                    sensor = candidate;
                    return true;
                }
            sensor = default;
            return false;
        }

        /// <summary>Replace the caller's buffer with current contacts for one sensor, or all sensors if ID is null.</summary>
        public int CopyContacts(List<Contact> destination, string sensorId = null)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (!CanRead) return 0;
            foreach (var contact in contacts.Values)
                if (sensorId == null || contact.SensorId == sensorId) destination.Add(contact);
            return destination.Count;
        }

        private void Update()
        {
            var now = Time.unscaledTimeAsDouble;
            if (now < nextSample) return;
            nextSample = now + SampleInterval;
            foreach (var target in targets)
                if (!target.Value) missingTargets.Add(target.Key);
            foreach (var id in missingTargets) targets.Remove(id);
            missingTargets.Clear();
            for (var index = 0; index < sensors.Length; index++)
            {
                var sensor = sensors[index];
                var position = sensor.Position;
                var radiusSquared = sensor.Radius * sensor.Radius;
                foreach (var (id, target) in targets)
                {
                    if (!target || !target.gameObject.activeInHierarchy) continue;
                    var offset = target.position - position;
                    if (Mathf.Abs(offset.y) > 25f || offset.x * offset.x + offset.z * offset.z > radiusSquared) continue;
                    var key = (index, id);
                    var known = contacts.TryGetValue(key, out var previous);
                    var contact = new Contact(sensor.Id, id, target.position, now,
                        known ? ContactPhase.Updated : ContactPhase.Entered);
                    contacts[key] = contact;
                    if (!known || (previous.Position - contact.Position).sqrMagnitude > .01f)
                        events.Add(contact);
                }
            }
            foreach (var entry in contacts)
            {
                var previous = entry.Value;
                if (previous.SampleTime == now) continue;
                expired.Add(entry.Key);
                events.Add(new Contact(previous.SensorId, previous.TargetId, previous.Position, now, ContactPhase.Exited));
            }
            foreach (var key in expired) contacts.Remove(key);
            expired.Clear();
            for (var i = 0; i < events.Count && CanRead; i++)
                ContactChanged?.Invoke(events[i]);
            events.Clear();
        }

        private void OnDisable()
        {
            contacts.Clear();
            expired.Clear();
            events.Clear();
            nextSample = 0;
        }
    }
}
