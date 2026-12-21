using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Channel-local framing and notices. Only published incidents are shown to tower A.</summary>
    internal sealed class SurveillanceEvents
    {
        private sealed class View
        {
            internal readonly List<Incident> Calls = new();
            internal string Id, Title, Detail;
            internal bool Overview, Camp, Located, SideAngle, UsedSideAngle;
            internal Vector3 Centre, Point, Eye;
            internal float Zoom;
            internal Quaternion Rotation;
            internal float Field;
            internal double LastFrame;
        }

        private readonly View[] views;
        private readonly GameCompositionRoot root;
        private readonly Terrain terrain;
        private readonly ReserveForestRenderer forest;
        private double nextPoll;

        internal SurveillanceEvents(GameCompositionRoot game, Terrain ground, int count)
        {
            root = game;
            terrain = ground;
            forest = ground ? ground.GetComponent<ReserveForestRenderer>() : null;
            views = new View[count];
            for (int i = 0; i < count; i++) views[i] = new View();
            BindCamp(ReserveSectors.EastCampground, "Camp_LakesideCamp");
            BindCamp(ReserveSectors.ForestLake, "Camp_ForestLakeCamp");
            BindCamp(ReserveSectors.RiverValley, "Camp_RiverValleyCamp");
        }

        private void BindCamp(string sector, string label)
        {
            int index = SurveillanceMonitor.ChannelForSector(sector);
            if (index < 0 || index >= views.Length) return;
            var site = GameObject.Find(label);
            var hearth = site ? site.transform.Find("Campfire") : null;
            if (!hearth) return;
            views[index].Camp = true;
            views[index].Centre = hearth.position;
        }

        internal bool HasAlert(int channel) => views[channel].Id != null;
        internal string Title(int channel) => views[channel].Title;
        internal string Detail(int channel) => views[channel].Detail;
        internal string ActionLabel(int channel)
        {
            var view = views[channel];
            if (view.Overview) return "⟦surveillanceEvents.view_event⟧";
            return view.Calls.Count > 1 && view.Calls[view.Calls.Count-1].Id != view.Id
                ? "⟦surveillanceEvents.next_event⟧" : "⟦surveillanceEvents.overview⟧";
        }

        internal void Cycle(int channel)
        {
            var view = views[channel];
            if (view.Calls.Count == 0) return;
            int next = 0;
            if (!view.Overview)
            {
                while (next < view.Calls.Count && view.Calls[next].Id != view.Id) next++;
                next++;
            }
            view.Overview = next >= view.Calls.Count;
            if (!view.Overview) SetTarget(view,view.Calls[next]);
            nextPoll = 0;
        }

        internal bool Poll(double now, bool force = false)
        {
            if (!root || (!force && now < nextPoll)) return false;
            nextPoll = now + .2;
            foreach (var view in views) view.Calls.Clear();
            if (root.Session.State == GameSessionState.Running)
                foreach (var call in root.Incidents.Incidents)
                {
                    if (!call.IsPublished || call.Status == IncidentStatus.Resolved || !call.HasFieldResponse) continue;
                    int index = SurveillanceMonitor.ChannelForSector(call.SectorId);
                    if (index >= 0 && index < views.Length) views[index].Calls.Add(call);
                }
            bool changed = false;
            foreach (var view in views)
            {
                if (view.Calls.Count == 0)
                {
                    changed |= view.Id != null;
                    view.Id = view.Title = view.Detail = null;
                    view.Overview = false;
                    continue;
                }
                Incident current = null;
                foreach (var item in view.Calls)
                    if (item.Id == view.Id) current = item;
                if (current == null)
                {
                    current = view.Calls[0];
                    foreach (var item in view.Calls)
                        if (item.Priority > current.Priority) current = item;
                    SetTarget(view,current);
                    view.Overview = false;
                    changed = true;
                }
                string title = current.Type switch
                {
                    IncidentType.Fire => "⟦surveillanceEvents.fire⟧",
                    IncidentType.EquipmentFailure => "⟦surveillanceEvents.leak⟧",
                    _ => "⟦surveillanceEvents.search⟧"
                };
                if (view.Calls.Count > 1) title += " +" + (view.Calls.Count-1);
                string detail = current.IsAwaitingDispatch ? "⟦surveillanceEvents.unassigned⟧" :
                    root.Teams.Status(current.Id) ?? "⟦rescueCrew.en_route⟧";
                // Do not zoom into an empty location before searchers have found a visitor.
                view.Zoom = current.Type == IncidentType.LostTourist && current.IsAwaitingDispatch ? 0 :
                    root.Teams.Moving(current.Id) ? .3f : 1;
                changed |= view.Title != title || view.Detail != detail;
                view.Title = title;
                view.Detail = detail;
            }
            return changed;
        }

        private void SetTarget(View view, Incident call)
        {
            view.Id = call.Id;
            view.Located = IncidentEffects.TryLocate(call, out view.Point);
            view.SideAngle = false;
            if (!view.Located) return;
            if (view.Camp)
            {
                // The normal post looks along the hose at East Camp and lines up the two
                // technicians at Forest Lake. A second fixed angle separates the silhouettes.
                if (call.SectorId == ReserveSectors.EastCampground && call.Type == IncidentType.Fire)
                {
                    view.Eye = view.Point + new Vector3(-9,6,-11);
                    view.SideAngle = true;
                }
                if (call.SectorId == ReserveSectors.ForestLake && call.Type == IncidentType.EquipmentFailure)
                {
                    view.Eye = view.Point + new Vector3(-10,5.3f,-7);
                    view.SideAngle = true;
                }
                return;
            }
            // Several map anchors lie outside the original lens. Use a fixed secondary angle
            // for this incident, avoiding terrain, solid colliders and instanced forest trunks.
            float best = float.NegativeInfinity;
            for (int i = 0; i < 12; i++)
            {
                Vector3 offset = Quaternion.Euler(0, i*30, 0) * new Vector3(-8,7,-10);
                Vector3 eye = view.Point + offset;
                if (terrain) eye.y = Mathf.Max(eye.y,terrain.SampleHeight(eye)+terrain.transform.position.y+4);
                Vector3 target = view.Point + Vector3.up*1.25f;
                float score = -i*.005f;
                for (int side = -1; side <= 1; side++)
                {
                    var end = target + Vector3.right * (side * 2);
                    if (Physics.Linecast(eye,end,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        score -= side == 0 ? 8 : 2;
                }
                if (forest)
                    for (int step = 0; step < 12; step++)
                        if (forest.TrunkBlocks(Vector3.Lerp(eye,target,step/12f),1.25f)) score--;
                if (score <= best) continue;
                best = score;
                view.Eye = eye;
                if (score == 0) break;
            }
        }

        /// <summary>Lens state belongs to the channel, never to the camera shared by all feeds.</summary>
        internal void Frame(Camera camera, int channel, bool full, double now)
        {
            var view = views[channel];
            bool focus = view.Id != null && !view.Overview && view.Located && view.Zoom > 0;
            // Preserve the authored field of view for all posts outside incident tracking.
            if (!focus) { view.LastFrame = 0; return; }
            bool secondary = !view.Camp || (focus && view.SideAngle);
            if (secondary) camera.transform.position = view.Eye;
            if (view.UsedSideAngle != secondary) view.LastFrame = 0;
            view.UsedSideAngle = secondary;
            float zoom = focus ? view.Zoom : 0;
            Vector3 target = !secondary ? Vector3.Lerp(view.Centre,view.Point,zoom) : view.Point;
            target.y += Mathf.Lerp(1f,1.55f,zoom);
            var direction = target - camera.transform.position;
            if (direction.sqrMagnitude < 1) return;
            var rotation = Quaternion.LookRotation(direction);
            float field = Mathf.Clamp(2*Mathf.Atan(Mathf.Lerp(6.7f,4.45f,zoom)/direction.magnitude)
                * Mathf.Rad2Deg, 29, 62);
            // Smooth optical movement on the selected camp. Cut directly between different posts.
            float blend = !full || !view.Camp || view.LastFrame <= 0 || now-view.LastFrame > .4
                ? 1 : 1-Mathf.Exp(-5*(float)(now-view.LastFrame));
            // Stop sub-pixel drift so the fixed camera can reuse its culled instance list.
            if (Mathf.Abs(view.Field-field) < .008f && Quaternion.Angle(view.Rotation,rotation) < .04f) blend = 1;
            view.Rotation = blend == 1 ? rotation : Quaternion.Slerp(view.Rotation,rotation,blend);
            view.Field = Mathf.Lerp(view.Field,field,blend);
            view.LastFrame = full ? now : 0;
            camera.transform.rotation = view.Rotation;
            camera.fieldOfView = view.Field;
        }
    }
}
