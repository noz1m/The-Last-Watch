using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Projects the current incident roster into the world. No dispatch or save mutations.</summary>
    [DisallowMultipleComponent]
    public sealed class IncidentEffects : MonoBehaviour
    {
        private sealed class Source
        {
            public Incident Incident;
            public float Intensity = 1;
            public Vector3 Origin;
            public readonly List<Vector3> Front = new(2);
            public int Attempts;
        }

        // Several calls about the same site must not multiply its lights or sound.
        private readonly Dictionary<string, Source> sources = new();
        private readonly Dictionary<(string sector, IncidentType type, int index), IncidentEmitter> emitters = new();
        private readonly Dictionary<(string sector, IncidentType type, int index), float> targets = new();
        private readonly List<(string sector, IncidentType type, int index)> expired = new();
        private readonly List<string> obsolete = new();
        private GameCompositionRoot root;
        private Material[] materials;
        private AudioClip crackle, hiss;
        private float refresh;
        private ReserveWildlifeHabitat habitat;
        private WindZone wind;
        private double deadline;

        private void Start()
        {
            habitat = FindAnyObjectByType<ReserveWildlifeHabitat>();
            wind = FindAnyObjectByType<WindZone>();
            deadline = TryGetComponent<IncidentSimulationController>(out var clock)
                ? clock.IncidentDeadline.TotalSeconds : IncidentSimulationController.DefaultIncidentDeadline.TotalSeconds;
        }

        internal bool Extinguished(Incident incident) =>
            sources.TryGetValue(incident.Id, out var source) && source.Intensity <= 0;

        internal int BurningPoints(string sector)
        {
            int count = 0;
            foreach (var source in sources.Values)
                if (source.Incident.SectorId == sector && source.Incident.Type == IncidentType.Fire &&
                    source.Incident.Status != IncidentStatus.Resolved && source.Intensity > 0)
                    count = Mathf.Max(count, 1 + source.Front.Count);
            return count;
        }

        // Use the replicated incident clock. One response covers the entire local front.
        private void Spread(Source source)
        {
            var call = source.Incident;
            if (call.Type != IncidentType.Fire || !call.WasEscalated || source.Intensity < 1 ||
                source.Attempts >= 2 || call.Age.TotalSeconds < deadline + 15 * source.Attempts) return;
            var direction = wind && wind.windMain > 0 ? wind.transform.forward : new Vector3(.72f, 0, .15f);
            direction.y = 0;
            if (direction.sqrMagnitude < .01f) direction = Vector3.right;
            direction.Normalize();
            var from = source.Front.Count == 0 ? source.Origin : source.Front[0];
            var terrain = Terrain.activeTerrain;
            source.Attempts++;
            // Try nearby dry ground downwind, then either flank. Never jump a water cell.
            for (int i = 0; i < 7; i++)
            {
                var step = Quaternion.Euler(0, ((i+1)/2) * (i%2 == 0 ? -30 : 30), 0) * direction;
                var point = from + step * 4;
                if (habitat && (!habitat.IsWalkable(point) || !habitat.IsWalkable(from + step * 2))) continue;
                if (terrain) point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                if (Mathf.Abs(point.y - from.y) > 2 || (point - source.Origin).sqrMagnitude < 15) continue;
                source.Front.Add(point);
                break;
            }
        }

        private void Awake() => root = GetComponent<GameCompositionRoot>();

        /// <summary>Remaining severity in [0,1] and the intervention point for a reported incident.</summary>
        public bool TryGetHazard(string id, out Vector3 position, out float remaining)
        {
            position = default;
            remaining = 0;
            if (id == null || !sources.TryGetValue(id, out var source) ||
                source.Incident.Status == IncidentStatus.Resolved) return false;
            position = source.Origin;
            remaining = source.Intensity;
            return true;
        }

        /// <summary>Apply a fraction of total work. Resolution stays with the incident coordinator.</summary>
        public bool ApplyWork(string id, float fraction)
        {
            if (!float.IsFinite(fraction) || fraction <= 0 ||
                !TryGetHazard(id, out _, out float remaining) || remaining <= 0) return false;
            sources[id].Intensity = Mathf.Max(0, remaining - fraction);
            return true;
        }

        internal bool TryGetFocus(string sector, out Vector3 origin)
        {
            origin = default;
            float strongest = 0;
            foreach (var source in sources.Values)
            {
                if (source.Incident.SectorId != sector || source.Intensity <= strongest ||
                    source.Incident.Status == IncidentStatus.Resolved) continue;
                strongest = source.Intensity;
                origin = source.Origin;
            }
            return strongest > 0;
        }

        internal static bool Supported(IncidentType type) =>
            type == IncidentType.Fire || type == IncidentType.EquipmentFailure;

#if UNITY_EDITOR
        private Incident preview;
        internal bool Previewing(string sector) => preview != null && preview.SectorId == sector;
        private void Preview(IncidentType type)
        {
            preview = new Incident("preview-local", ReserveSectors.EastCampground, type);
            refresh = 0;
        }
        [ContextMenu("Preview/East Camp fire")]
        private void PreviewFire() => Preview(IncidentType.Fire);
        [ContextMenu("Preview/East Camp steam")]
        private void PreviewSteam() => Preview(IncidentType.EquipmentFailure);
        [ContextMenu("Preview/Reduce by 25 percent")]
        private void PreviewWork() => ApplyWork("preview-local", .25f);
        [ContextMenu("Preview/Clear")]
        private void ClearPreview() { preview = null; refresh = 0; }
#endif

        private void Register(Incident incident)
        {
            if (!Supported(incident.Type) || incident.Status == IncidentStatus.Resolved) return;
            if (sources.TryGetValue(incident.Id, out var previous) &&
                previous.Incident.Type == incident.Type && previous.Incident.SectorId == incident.SectorId)
            {
                // Co-op replaces the domain objects on every snapshot, not the physical source.
                previous.Incident = incident;
                return;
            }
            if (!TryLocate(incident, out var p)) return;
            sources[incident.Id] = new Source { Incident = incident, Origin = p };
        }

        internal static bool TryLocate(Incident incident, out Vector3 p)
        {
            p = default;
            string anchor = null;
            foreach (var site in SecurityDashboard.Sectors)
                if (site.Id == incident.SectorId) { anchor = site.Anchor; break; }
            if (anchor == null) return false;
            var landmark = GameObject.Find(anchor);
            if (!landmark) return false;
            bool fire = incident.Type == IncidentType.Fire;
            var point = landmark.transform.Find(fire ? "Campfire" : "Field supply station");
            p = point ? point.position : landmark.transform.position;
            // The vehicle pivot is underneath its chassis and the gate pivot inside the barrier.
            // Move the physical source and the crew's intervention point together.
            if (fire && (!point || Vector3.ProjectOnPlane(p - landmark.transform.position, Vector3.up).sqrMagnitude < 36))
            {
                // A campfire can share the beacon's XZ even when their heights differ.
                p = landmark.transform.position + new Vector3(7, 0, 4);
                point = null;
            }
            else if (!point && incident.SectorId == ReserveSectors.RangerBase)
                p += new Vector3(-3.55f,0,-1.2f);
            else if (!point && incident.SectorId == ReserveSectors.WestAccessRoad)
                p += Vector3.back*2.8f;
            if (incident.Type == IncidentType.LostTourist)
            {
                p = landmark.transform.position + new Vector3(-4.5f,0,-3.45f);
                point = null;
            }
            var terrain = Terrain.activeTerrain;
            if (!point && terrain) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return true;
        }

        internal bool Cleared(Incident incident)
        {
            bool active = false;
            foreach (var key in emitters.Keys)
                if (key.sector == incident.SectorId && key.type == incident.Type) active = true;
            if (!active) return true;
            // A separate call sharing the same plume must not block the completed crew.
            foreach (var source in sources.Values)
                if (source.Incident.Id != incident.Id && source.Incident.SectorId == incident.SectorId &&
                    source.Incident.Type == incident.Type && source.Intensity > 0) return true;
            return false;
        }

        private void Sync()
        {
            obsolete.Clear();
            foreach (var pair in sources) obsolete.Add(pair.Key);
            if (root.Session.State == GameSessionState.Running)
                foreach (var incident in root.Incidents.Incidents)
                {
                    if (incident.Status == IncidentStatus.Resolved || !Supported(incident.Type)) continue;
                    obsolete.Remove(incident.Id);
                    Register(incident);
                }
#if UNITY_EDITOR
            if (preview != null)
            {
                obsolete.Remove(preview.Id);
                Register(preview);
            }
#endif
            foreach (var id in obsolete) sources.Remove(id);
            foreach (var source in sources.Values) Spread(source);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            refresh -= dt;
            if (refresh <= 0) { Sync(); refresh = .5f; }
            targets.Clear();
            foreach (var source in sources.Values)
            {
                if (source.Intensity <= 0 || source.Incident.Status == IncidentStatus.Resolved) continue;
                Target(source, 0, source.Origin);
                for (int i = 0; i < source.Front.Count; i++) Target(source, i + 1, source.Front[i]);
            }
            expired.Clear();
            foreach (var pair in emitters)
            {
                targets.TryGetValue(pair.Key, out float target);
                if (pair.Value.Advance(dt, target)) expired.Add(pair.Key);
            }
            foreach (var key in expired)
            {
                emitters[key].Dispose();
                emitters.Remove(key);
            }
        }

        private void Target(Source source, int index, Vector3 point)
        {
            var key = (source.Incident.SectorId, source.Incident.Type, index);
            targets.TryGetValue(key, out float current);
            targets[key] = Mathf.Max(current, source.Intensity);
            if (emitters.ContainsKey(key)) return;
            bool fire = source.Incident.Type == IncidentType.Fire;
            if (materials == null)
            {
                var shader = Resources.Load<Shader>("IncidentPlume");
                materials = new Material[3];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = new Material(shader);
                    materials[i].SetFloat("_Mode", i);
                }
            }
            if (fire && !crackle) crackle = Synthesize(true);
            if (!fire && !hiss) hiss = Synthesize(false);
            var origin = point + Vector3.up * (fire ? .85f : 1.22f);
            int layer = source.Incident.SectorId == ReserveSectors.ForestLake ? LayerMask.NameToLayer("LakeCCTV") : 0;
            emitters.Add(key, new IncidentEmitter(transform, origin, fire, materials, fire ? crackle : hiss, layer, index != 0));
        }

        // Original mono loops: low rumble and short random transients, or modulated high-pass noise.
        private static AudioClip Synthesize(bool fire)
        {
            const int rate = 22050;
            var samples = new float[rate * 5];
            var random = new System.Random(fire ? 118 : 61);
            float low = 0, mid = 0, pop = 0, envelope = .6f;
            for (int i = 0; i < samples.Length; i++)
            {
                float white = (float)random.NextDouble() * 2 - 1;
                low += .034f * (white - low);
                mid += .38f * (white - mid);
                if (i % 1200 == 0) envelope = .52f + (float)random.NextDouble() * .43f;
                if (random.NextDouble() < .00088) pop = .85f;
                pop *= .982f;
                float edge = Mathf.Clamp01(Mathf.Min(i, samples.Length-1-i) / 160f);
                samples[i] = edge * Mathf.Clamp(fire ? low * 2.3f * envelope + pop * white :
                    (white - mid) * .43f * envelope, -1, 1);
            }
            var clip = AudioClip.Create(fire ? "Burning timber" : "Steam release", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (var emitter in emitters.Values) emitter.Dispose();
            if (materials != null) foreach (var material in materials) Destroy(material);
            if (crackle) Destroy(crackle);
            if (hiss) Destroy(hiss);
        }
    }
}
