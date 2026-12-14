using System;
using System.IO;
using System.Linq;
using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    internal sealed class FloodDirector
    {
        [Serializable]
        private sealed class Help
        {
            public string id, incident, unit;
            public TowerId requester;
        }

        [Serializable]
        private sealed class Checkpoint
        {
            public FloodCampaign progress;
            public string world;
            public Help[] requests;
        }

        private readonly GameCompositionRoot root;
        private readonly WorldSnapshot clean;
        private readonly WorldSnapshotBinarySerializer serializer = new();
        private string path;
#if UNITY_EDITOR
        internal void UseTestDirectory(string directory) => path = Path.Combine(directory, "high-water-v1.json");
#endif
        private float saveIn;
        private bool replica;
        internal FloodCampaign Game { get; private set; }
        internal bool Active => Game != null;
        internal string Error { get; private set; }
        internal bool HasSave => File.Exists(path);

        internal FloodDirector(GameCompositionRoot root, string directory)
        {
            this.root = root;
            clean = root.WorldSnapshots.Capture();
            path = Path.Combine(directory, "high-water-v1.json");
        }

        internal void Replicate(string json)
        {
            replica = true;
            Game = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<FloodCampaign>(json);
            if (Game != null && !Game.Valid) throw new ArgumentException("Invalid campaign");
        }

        internal bool Begin(bool resume)
        {
            if (root.Session.State != GameSessionState.NotStarted || Active) return false;
            var before = root.WorldSnapshots.Capture();
            try
            {
                replica = false;
                if (!resume)
                {
                    root.RestoreWorld(clean);
                    Game = new FloodCampaign();
                }
                else
                {
                    var data = JsonUtility.FromJson<Checkpoint>(File.ReadAllText(path));
                    if (data?.progress == null || !data.progress.Valid || data.requests == null)
                        throw new InvalidDataException();
                    var snapshot = serializer.Deserialize(Convert.FromBase64String(data.world));
                    var expected = data.progress.Finished ? 0 :
                        data.progress.chapter % FloodCampaign.ChaptersPerDay * FloodCampaign.CallsPerChapter + data.progress.issued;
                    if (snapshot.Incidents.Count(i => i.Id.StartsWith("D", StringComparison.Ordinal)) != expected) throw new InvalidDataException();
                    root.RestoreWorld(snapshot);
                    foreach (var item in data.requests)
                        root.Assistance.RestoreActiveRequest(item.id,item.requester,item.incident,item.unit);
                    Game = data.progress;
                }
                Error = "";
                return true;
            }
            catch (Exception ex)
            {
                root.RestoreWorld(before);
                Game = null;
                Error = "⟦floodDirector.could_not_read_save_file⟧";
                Debug.LogWarning("Campaign load: " + ex);
                return false;
            }
        }

        internal void Save()
        {
            if (!Active || replica || Game.chapter == 0 && Game.Briefing) return;
            try
            {
                var data = new Checkpoint {
                    progress = Game,
                    world = Convert.ToBase64String(serializer.Serialize(root.WorldSnapshots.Capture())),
                    requests = root.Assistance.Requests.Where(r => r.Status == AssistanceRequestStatus.Accepted ||
                        r.Status == AssistanceRequestStatus.Requested && root.Incidents.GetIncident(r.IncidentId).IsAwaitingDispatch)
                        .Select(r => new Help {id=r.Id, requester=r.RequestingTower, incident=r.IncidentId, unit=r.AssignedUnitId}).ToArray()
                };
                new AtomicFileStore().WriteText(path, JsonUtility.ToJson(data));
                Error = "";
            }
            catch (Exception ex)
            {
                Error = "⟦floodDirector.save_failed_check_free_space⟧";
                Debug.LogWarning("Campaign save: " + ex);
            }
            saveIn = 15;
        }

        internal void Choose(int side)
        {
            if (replica || Game?.Briefing != true) return;
            Game.Choose(side);
            Save();
        }

        internal void Advance(float seconds)
        {
            if (replica || !Active || root.Session.State != GameSessionState.Running || seconds <= 0) return;
            if (Game.Finished) { root.SessionService.Finish(); return; }
            if (Game.Briefing) return;
            Game.elapsed += seconds;
            saveIn -= seconds;
            var calls = root.IncidentService.Incidents;
            if (Game.Due && calls.Count(i => i.Status != IncidentStatus.Resolved) < 4)
            {
                var area = ReserveSectors.All[Game.SectorIndex];
                root.IncidentService.ReportFromTower(area.ObservingTowers.First(), Game.CallId, area.Id, Game.CallType, true);
                Game.RecordCall();
                Save();
            }
            else if (Game.issued == FloodCampaign.CallsPerChapter && calls.All(i => i.Status == IncidentStatus.Resolved))
            {
                var prefix = $"D{Game.Day:00}-{Game.Part}-";
                var group = calls.Where(i => i.Id.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
                var first = group.Single(i => i.Id == prefix + "1");
                Game.Debrief(group.Count(i => i.WasEscalated),
                    group.Count(i => i.Priority == Game.TargetPriority(i)),
                    !first.WasEscalated && first.Priority == Game.TargetPriority(first));
                if (Game.Finished || Game.Part == 1) root.RestoreWorld(clean);
                Save();
                if (Game.Finished) root.SessionService.Finish();
            }
            else if (saveIn <= 0) Save();
        }
    }
}
