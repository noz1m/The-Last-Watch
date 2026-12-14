using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>One visitor, with a reserved path through the gaps between the three log benches.
    /// Coordinates are in metres relative to the hearth. Only the seated visitor needs a detour.</summary>
    internal sealed class Tourist
    {
        private enum Response { None, Notice, Withdraw, Wait, Return }
        private Response response;
        private Vector3 departure, destination;
        private float pause, hurry;
        private enum State { Walk, Look, Meet, Sit, Startle, Escape, Call, Watch, Recover }
        private readonly Transform body;
        private readonly Terrain terrain;
        private readonly TouristRig rig;
        private readonly System.Random random;
        private readonly Vector3 home, view, refuge, corner;
        private readonly int role;
        private readonly float seatDrop, pace;
        private State state;
        private Vector3 target;
        private float remaining, speed, clock;
        private bool alerted, goingHome, viaCorner;
        public bool AtMeeting => state == State.Meet && response == Response.None;

        public Tourist(Transform group, Vector3 bench, Terrain ground, Material material, int index, int seed)
        {
            role = index;
            random = new System.Random(seed);
            terrain = ground;
            clock = Range(0, 6);
            pace = Range(1.05f, 1.45f);
            body = new GameObject("Visitor " + (role + 1)).transform;
            body.SetParent(group, false);
            rig = new TouristRig(body, material, seed);
            float side = index % 2 == 0 ? -1 : 1;
            if (role < 2)
            {
                home = new Vector3(side * .77f, 0, 3.65f);
                view = new Vector3(side * 1.95f, 0, 5.6f);
                refuge = new Vector3(side * 1.5f, 0, 7.15f);
            }
            else if (role == 2)
            {
                home = Flat(bench - group.position) + Vector3.forward * .44f;
                corner = home + Vector3.left * 1.85f + Vector3.forward * .25f;
                view = new Vector3(-2.1f, 0, -5.2f);
                refuge = new Vector3(-2.65f, 0, -6.8f);
                seatDrop = Mathf.Clamp(Ground(home).y + .92f - (bench.y + .31f), .33f, .52f);
            }
            else
            {
                home = new Vector3(side * 4.55f, 0, -2.15f);
                view = new Vector3(side * 5.15f, 0, 2.8f);
                refuge = new Vector3(side * 7.25f, 0, -.35f);
            }
            body.localPosition = Ground(role == 4 ? view : home);
            body.localRotation = Quaternion.LookRotation(role < 2 ? Vector3.left * side : -Flat(body.localPosition));
            if (role < 3) Rest(true);
            else Walk(role == 4);
        }

        private float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        private static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
        private Vector3 Ground(Vector3 local)
        {
            if (terrain)
                local.y = terrain.SampleHeight(body.parent.position + local) + terrain.transform.position.y - body.parent.position.y;
            return local;
        }

        private void Enter(State next, float duration = 0)
        {
            state = next;
            remaining = duration;
            body.name = $"Visitor {role + 1} · {state}";
        }

        private void Rest(bool atHome)
        {
            goingHome = atHome;
            if (atHome && role < 2) Enter(State.Meet, 12);
            else if (atHome && role == 2) Enter(State.Sit, Range(14, 25));
            else Enter(State.Look, Range(3, 8));
        }

        private void Walk(bool toHome)
        {
            goingHome = toHome;
            viaCorner = role == 2;
            target = viaCorner ? corner : toHome ? home : view;
            Enter(State.Walk);
        }

        // Pause the scripted routine and retrace the checked leg before resuming it.
        private bool React(float dt, ReserveWildlifeHabitat area, bool alarm)
        {
            var offset = area.ObserverPosition - body.position;
            float distance = offset.magnitude;
            var pos = Flat(body.localPosition);
            if (response == Response.None)
            {
                if (alarm || alerted || distance > 7) return false;
                departure = pos;
                response = Response.Notice;
                pause = area.Running ? .18f : .65f;
            }
            pause -= dt;
            hurry = area.Running || distance < 2.6f ? 1.6f : hurry - dt;
            if (alarm || distance > 10)
            {
                response = Response.Return;
                destination = departure;
            }
            else if ((response == Response.Notice || response == Response.Wait) && pause <= 0 &&
                (response == Response.Notice || distance < 4))
            {
                var away = -Flat(offset);
                if (away.sqrMagnitude < .001f) away = pos;
                if (area.TryRetreat(body.position, away, .3f, hurry > 0 ? 5 : 3,
                    role % 2 == 0 ? -1 : 1, false, out var point) &&
                    (Flat(point - body.parent.position) - departure).sqrMagnitude <= 36 &&
                    area.RouteClear(point, body.parent.position + departure, .3f))
                {
                    destination = Flat(point - body.parent.position);
                    response = Response.Withdraw;
                }
                else response = Response.Wait;
                pause = .6f;
            }
            bool travel = response is Response.Return or Response.Withdraw;
            var facing = travel ? destination - pos : Flat(offset);
            bool fast = alarm || hurry > 0;
            if (rig.Seated < .08f && facing.sqrMagnitude > .0001f)
                body.localRotation = Quaternion.RotateTowards(body.localRotation, Quaternion.LookRotation(facing),
                    (fast ? 360 : 210) * dt);
            float desired = travel && rig.Seated < .08f && Vector3.Dot(body.forward, facing.normalized) > .85f
                ? Mathf.Min(pace * (fast ? 2.65f : 1), Mathf.Sqrt(10 * facing.magnitude)) : 0;
            speed = Mathf.MoveTowards(speed, desired, dt * (fast ? 8 : 4));
            if (desired > 0)
            {
                var step = Vector3.MoveTowards(pos, destination, speed * dt);
                if (area.RouteClear(body.position, body.parent.position + step, .3f))
                    body.localPosition = Ground(step);
                else if (response == Response.Withdraw) response = Response.Wait;
            }
            if (travel && Flat(body.localPosition) == destination)
            {
                response = response == Response.Return ? Response.None : Response.Wait;
                pause = .9f;
            }
            rig.Pose(dt, clock, speed, false, seatDrop, false, fast && !travel, false, false);
            return true;
        }

        /// <returns>True on the first frame of the witness's call.</returns>
        public bool Tick(float dt, bool alarm, bool paired, bool speaking, Vector3? focus, ReserveWildlifeHabitat area = null)
        {
            clock += dt;
            if (area && React(dt, area, alarm)) return false;
            if (alarm && !alerted)
            {
                alerted = true;
                Enter(State.Startle, Range(.55f, 1.35f));
            }
            remaining -= dt;
            bool call = false;
            switch (state)
            {
                case State.Startle when remaining <= 0:
                    viaCorner = role == 2 && body.localPosition.z > -3.75f;
                    target = viaCorner ? corner : refuge;
                    Enter(State.Escape);
                    break;
                case State.Call when remaining <= 0: Enter(State.Watch); break;
                case State.Watch when !alarm: Enter(State.Recover, Range(2, 6)); break;
                case State.Recover:
                    if (alarm) Enter(State.Watch);
                    else if (remaining <= 0) { alerted = false; Walk(true); }
                    break;
                case State.Meet when !paired && remaining > 1: remaining = 12; break;
                case State.Meet or State.Look or State.Sit when remaining <= 0:
                    Walk(!goingHome);
                    break;
            }

            var pos = Flat(body.localPosition);
            bool moving = state is State.Walk or State.Escape;
            var facing = moving ? target - pos : state switch
            {
                State.Meet when paired => Vector3.right * (role == 0 ? 1 : -1),
                State.Look => pos,
                State.Sit => Vector3.forward,
                _ => focus.HasValue ? Flat(focus.Value - body.position) : -pos
            };
            if (rig.Seated < .08f && facing.sqrMagnitude > .0001f)
                body.localRotation = Quaternion.RotateTowards(body.localRotation,
                    Quaternion.LookRotation(facing), (alerted ? 390 : 170) * dt);

            float desired = moving && rig.Seated < .08f &&
                Vector3.Angle(body.localRotation * Vector3.forward, facing) < 40 ? pace * (alerted ? 2.65f : 1) : 0;
            speed = Mathf.MoveTowards(speed, desired, (alerted ? 8 : 4) * dt);
            if (moving && speed > 0 && desired > 0)
            {
                pos = Vector3.MoveTowards(pos, target, speed * dt);
                body.localPosition = Ground(pos);
                if (pos == target)
                {
                    if (viaCorner)
                    {
                        viaCorner = false;
                        target = alerted ? refuge : goingHome ? home : view;
                    }
                    else if (!alerted) Rest(goingHome);
                    else if (role == 0) { Enter(State.Call, 6); call = true; }
                    else Enter(State.Watch);
                }
            }
            rig.Pose(dt, clock, speed, state == State.Sit &&
                Vector3.Angle(body.localRotation * Vector3.forward, Vector3.forward) < 5, seatDrop, state == State.Meet && speaking,
                state == State.Startle, state == State.Call, state == State.Look);
            return call;
        }

        public void Dispose() => rig.Dispose();
    }
}
