using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Last stretch of a dispatched patrol, from the edge of the clearing and back.</summary>
    internal sealed class RescueCrew
    {
        internal enum Phase { Standby, Approach, Assess, Work, Clear, Pack, Return, Home }
        private readonly GameObject group;
        private readonly Responder first, second, patient;
        private readonly ParticleSystem spray;
        private readonly Material mist, tubing;
        private readonly LineRenderer hose;
        private readonly Vector3 origin;
        private readonly Uniform uniform;
        private float elapsed, progress, clock;
        internal Phase State { get; private set; }
        internal string Unit { get; }
        internal string Sector { get; }
        internal string Caption => State switch
        {
            Phase.Approach => "⟦rescueCrew.approaching⟧",
            Phase.Assess => "⟦rescueCrew.inspecting⟧",
            Phase.Work => $"⟦rescueCrew.working¦{Mathf.FloorToInt(progress * 100)}⟧",
            Phase.Clear => uniform == Uniform.Fire ? "⟦rescueCrew.checking_fire⟧" : "⟦rescueCrew.checking⟧",
            Phase.Pack => "⟦rescueCrew.packing_gear⟧",
            Phase.Return => "⟦rescueCrew.returning⟧",
            _ => "⟦rescueCrew.en_route⟧"
        };

        internal RescueCrew(Transform parent, Incident call, Vector3 point, Material fabric, int lane)
        {
            Sector = call.SectorId;
            Unit = call.AssignedUnitId;
            origin = point;
            uniform = call.Type == IncidentType.Fire ? Uniform.Fire :
                call.Type == IncidentType.EquipmentFailure ? Uniform.Repair : Uniform.Medical;
            group = new GameObject("Crew " + Unit);
            group.transform.SetParent(parent, false);
            bool fire = uniform == Uniform.Fire, medic = uniform == Uniform.Medical;
            // Pass the south log on its east side, keeping the supply table clear.
            Vector3 a = fire ? new Vector3(1.95f,0,-2.65f) :
                medic ? new Vector3(.82f,0,-.26f) : new Vector3(-1.04f,0,-.18f);
            Vector3 b = fire ? new Vector3(3.28f,0,-2.18f) :
                medic ? new Vector3(-.84f,0,-.28f) : new Vector3(-.71f,0,1.08f);
            Vector3 route = fire ? Vector3.back : medic ? new Vector3(.26f,0,-1) : new Vector3(-.14f,0,-1);
            if (lane > 0)
            {
                var rotation = Quaternion.Euler(0, lane * 105, 0);
                a = rotation * a;
                b = rotation * b;
                route = rotation * route;
            }
            Vector3 entry = point + route.normalized * 21 + (a+b)*.5f;
            var side = Vector3.Cross(route.normalized, Vector3.up);
            if (Vector3.Dot(side, b-a) < 0) side = -side;
            first = new Responder(group.transform, fabric, uniform, 7, entry - side*.54f, point+a, point);
            second = new Responder(group.transform, fabric, uniform, 8, entry + side*.54f + route, point+b, point);
            if (medic) patient = new Responder(group.transform, fabric, Uniform.Visitor, 11,
                entry - route*1.35f, point, point+route);
            if (fire)
            {
                mist = new Material(Resources.Load<Shader>("IncidentPlume"));
                var jet = new GameObject("Water spray");
                jet.transform.SetParent(group.transform, false);
                jet.transform.position = point;
                spray = jet.AddComponent<ParticleSystem>();
                spray.Stop();
                var main = spray.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.gravityModifier = 1;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var emission = spray.emission;
                emission.enabled = false;
                var shape = spray.shape;
                shape.enabled = false;
                var size = spray.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,.29f,1,1));
                spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = mist;
                spray.Play();
                tubing = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                tubing.SetColor("_BaseColor",new Color(.12f,.14f,.16f));
                var line = new GameObject("Pack hose");
                line.transform.SetParent(group.transform, false);
                hose = line.AddComponent<LineRenderer>();
                hose.positionCount = 12;
                hose.widthMultiplier = .038f;
                hose.useWorldSpace = true;
                hose.sharedMaterial = tubing;
                hose.enabled = false;
            }
            if (Sector == ReserveSectors.ForestLake)
            {
                int layer = LayerMask.NameToLayer("LakeCCTV");
                foreach (var part in group.GetComponentsInChildren<Renderer>(true))
                    part.gameObject.layer = layer;
            }
        }

        private void Enter(Phase phase)
        {
            State = phase;
            elapsed = 0;
            group.name = $"Crew {Unit} · {phase}";
        }

        private float droplets;
        private void Water(float dt)
        {
            const float flight = .4f;
            droplets += 220 * dt;
            while (droplets >= 1)
            {
                droplets--;
                Vector3 hand = first.Hand;
                float t = clock - droplets / 220;
                var aim = origin + new Vector3(Mathf.Sin(t*3)*.72f,.48f + .19f*Mathf.Cos(t*4),.18f);
                var v = (aim - hand) / flight - Physics.gravity * (.5f * flight);
                spray.Emit(new ParticleSystem.EmitParams
                {
                    position = hand, velocity = v + new Vector3(Mathf.Sin(t*541),Mathf.Cos(t*303),0)*.35f,
                    startColor = new Color(.67f,.88f,1,.92f), startLifetime = flight+.065f, startSize = .29f
                }, 1);
            }
        }

        internal void Advance(float dt, Incident call, float travel, IncidentEffects effects)
        {
            clock += dt;
            elapsed += dt;
            bool medical = uniform == Uniform.Medical;
            if (State == Phase.Standby && travel <= 7) Enter(Phase.Approach);
            bool leaving = State == Phase.Return;
            bool working = State == Phase.Work;
            bool moving = leaving || State == Phase.Approach;
            bool visible = State != Phase.Standby && State != Phase.Home;
            float pace = leaving ? (medical ? 1.95f : 3.15f) : 3.65f;
            bool ready = first.Tick(dt, clock, visible, moving, leaving, working, pace);
            ready &= second.Tick(dt, clock+.42f, visible, moving, leaving,
                working && medical, pace*.98f);
            if (hose)
            {
                hose.enabled = visible;
                first.DrawHose(hose);
            }
            if (patient != null)
                ready &= patient.Tick(dt, clock, true, leaving, leaving, State < Phase.Pack, 1.92f);

            switch (State)
            {
                case Phase.Approach when ready && travel <= 0: Enter(Phase.Assess); break;
                case Phase.Assess when elapsed >= 1.15f: Enter(Phase.Work); break;
                case Phase.Work:
                    if (elapsed < .55f) break;
                    if (medical) progress = Mathf.Min(1, progress + dt/6);
                    else
                    {
                        if (spray) Water(dt);
                        effects.ApplyWork(call.Id, dt / (spray ? 7 : 5));
                        if (!effects.TryGetHazard(call.Id, out _, out float left)) break;
                        progress = 1 - left;
                    }
                    if (progress >= 1) Enter(Phase.Clear);
                    break;
                case Phase.Clear when elapsed >= .65f && (medical || effects.Cleared(call)):
                    Enter(Phase.Pack);
                    break;
                case Phase.Pack when elapsed >= 1.25f: Enter(Phase.Return); break;
                case Phase.Return when ready: Enter(Phase.Home); break;
            }
        }

        internal bool CanRemove(ReserveWildlifeHabitat area) =>
            first.Hidden(area) && second.Hidden(area) && (patient == null || patient.Hidden(area));

        internal void StandDown(float dt)
        {
            clock += dt;
            if (hose) hose.enabled = false;
            first.Return(dt, clock);
            second.Return(dt, clock);
            patient?.Return(dt, clock);
        }

        internal void Dispose()
        {
            first.Dispose();
            second.Dispose();
            patient?.Dispose();
            if (mist) Object.Destroy(mist);
            if (tubing) Object.Destroy(tubing);
            Object.Destroy(group);
        }

        private sealed class Responder
        {
            private readonly Transform body;
            private readonly Vector3 entry, station, face;
            private readonly Terrain terrain;
            private readonly TouristRig rig;
            private readonly Uniform uniform;
            private float speed, weight;
            public Vector3 Hand => rig.Hand;

            public bool Hidden(ReserveWildlifeHabitat area) =>
                !body.gameObject.activeSelf || area.SafeToRemove(body.GetComponent<SkinnedMeshRenderer>().bounds);

            public void Return(float dt, float time)
            {
                if (body.gameObject.activeSelf) Tick(dt, time, true, true, true, false, 1.95f);
            }

            public void DrawHose(LineRenderer line)
            {
                var from = rig.Tank;
                var to = rig.Grip;
                var offset = body.right*.31f - Vector3.up*.33f;
                for (int i = 0; i < line.positionCount; i++)
                {
                    float t = i / (line.positionCount-1f);
                    line.SetPosition(i, Vector3.Lerp(from,to,t) + offset*(4*t*(1-t)));
                }
            }

            public Responder(Transform parent, Material material, Uniform kind, int seed,
                Vector3 start, Vector3 stop, Vector3 focus)
            {
                terrain = Terrain.activeTerrain;
                uniform = kind;
                entry = OnGround(start);
                station = OnGround(stop);
                face = focus;
                body = new GameObject(kind.ToString()).transform;
                body.SetParent(parent,false);
                body.position = kind == Uniform.Visitor ? station : entry;
                rig = new TouristRig(body,material,seed,kind);
                body.rotation = Quaternion.LookRotation(Flat(kind == Uniform.Visitor ? face - station : station - entry));
                body.gameObject.SetActive(kind == Uniform.Visitor);
            }

            private static Vector3 Flat(Vector3 v) => new(v.x,0,v.z);
            private Vector3 OnGround(Vector3 p)
            {
                if (terrain) p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                return p;
            }

            public bool Tick(float dt, float time, bool visible, bool move, bool leaving, bool working, float pace)
            {
                if (body.gameObject.activeSelf != visible) body.gameObject.SetActive(visible);
                if (!visible) return false;
                Vector3 delta = Flat((leaving ? entry : station) - body.position);
                bool reached = delta.sqrMagnitude < .0025f;
                Vector3 look = move && !reached ? delta : Flat(face - body.position);
                if (look.sqrMagnitude > .001f)
                    body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(look), dt*315);
                float target = move && !reached && Vector3.Dot(body.forward, delta.normalized) > .85f
                    ? Mathf.Min(pace, Mathf.Sqrt(12*delta.magnitude)) : 0;
                speed = Mathf.MoveTowards(speed, target, dt*6);
                if (target > 0)
                    body.position = OnGround(body.position + Vector3.ClampMagnitude(delta, speed*dt));
                weight = Mathf.MoveTowards(weight, working ? 1 : 0, dt*1.85f);
                bool visitor = uniform == Uniform.Visitor;
                rig.Pose(dt, time, speed, visitor && working,.77f,false,false,false,false);
                if (visitor && working) rig.SitOnGround();
                if (!visitor && weight > 0) rig.WorkPose(weight,time,uniform != Uniform.Fire);
                return reached;
            }

            public void Dispose() => rig.Dispose();
        }
    }
}
