using System;
using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Local presentation only. A witness never creates a duplicate dispatch incident.</summary>
    [DisallowMultipleComponent]
    public sealed class CampTourists : MonoBehaviour
    {
        private readonly List<Camp> camps = new();
        private GameCompositionRoot root;
        private Terrain terrain;
        private ReserveWildlifeHabitat habitat;
        private IncidentEffects effects;
        private Material fabric;
        private Texture2D palette;
        public event Action<string> HelpRequested;

        private sealed class Camp
        {
            public string Sector;
            public Tourist[] People;
            public bool Alarm, Called;
            public float Conversation;
        }

        private void Start()
        {
            root = GetComponent<GameCompositionRoot>();
            terrain = Terrain.activeTerrain;
            habitat = FindAnyObjectByType<ReserveWildlifeHabitat>();
            effects = GetComponent<IncidentEffects>();
            var sites = GameObject.Find("Campsites");
            if (!sites) return;
            fabric = TouristRig.CreateMaterial(out palette);
            Populate(sites.transform, "Camp_LakesideCamp", ReserveSectors.EastCampground, 13);
            Populate(sites.transform, "Camp_RiverValleyCamp", ReserveSectors.RiverValley, 47);
            Populate(sites.transform, "Camp_ForestLakeCamp", ReserveSectors.ForestLake, 81);
        }

        private void Populate(Transform sites, string id, string sector, int seed)
        {
            var site = sites.Find(id);
            if (!site) return;
            Transform bench = null;
            foreach (Transform child in site)
                if (child.name == "LogBench" && (!bench || child.localPosition.z < bench.localPosition.z))
                    bench = child;
            if (!bench) return;

            var group = new GameObject("Tourists " + sector).transform;
            group.SetParent(transform, false);
            group.position = site.position;
            var camp = new Camp { Sector = sector, People = new Tourist[5], Conversation = seed % 9 };
            camps.Add(camp);
            for (int i = 0; i < camp.People.Length; i++)
                camp.People[i] = new Tourist(group, bench.position, terrain, fabric, i, seed + i * 17);
            if (sector == ReserveSectors.ForestLake)
                foreach (var part in group.GetComponentsInChildren<Renderer>(true))
                    part.gameObject.layer = site.gameObject.layer;
        }

#if UNITY_EDITOR
        private bool preview;
        [ContextMenu("Tourists/Toggle danger at East Camp")]
        private void ToggleDanger() => preview = !preview;
#endif

        private bool Danger(string sector)
        {
#if UNITY_EDITOR
            if (preview && sector == ReserveSectors.EastCampground) return true;
            if (effects && effects.Previewing(sector)) return true;
#endif
            if (root.Session.State != GameSessionState.Running) return false;
            foreach (var incident in root.Incidents.Incidents)
                if (incident.SectorId == sector && IncidentEffects.Supported(incident.Type) &&
                    incident.Status != IncidentStatus.Resolved) return true;
            return false;
        }

        private void Update() => Advance(Mathf.Min(Time.deltaTime, .08f));

        private void Advance(float dt)
        {
            if (dt <= 0) return;
            foreach (var camp in camps)
            {
                bool alarm = Danger(camp.Sector);
                if (alarm && !camp.Alarm) camp.Called = false;
                camp.Alarm = alarm;
                camp.Conversation += dt;
                Vector3? focus = alarm && effects && effects.TryGetFocus(camp.Sector, out var origin) ? origin : null;
                var people = camp.People;
                bool paired = people[0].AtMeeting && people[1].AtMeeting;
                for (int i = 0; i < people.Length; i++)
                {
                    bool speaking = paired && (int)(camp.Conversation / 3.2f) % 2 == i;
                    if (people[i].Tick(dt, alarm, paired, speaking, focus, habitat) && !camp.Called)
                    {
                        camp.Called = true;
                        HelpRequested?.Invoke(camp.Sector);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var camp in camps)
                foreach (var person in camp.People) person.Dispose();
            if (fabric) Destroy(fabric);
            if (palette) Destroy(palette);
        }
    }
}
