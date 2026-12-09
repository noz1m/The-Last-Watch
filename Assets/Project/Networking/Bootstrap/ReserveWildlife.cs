using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(450)]
    public sealed class ReserveWildlife : MonoBehaviour
    {
        public enum Species { Fox, Squirrel, Wolf, Bear, Crow, Owl, Tit, FlyingCrow, FlyingOwl, FlyingTit, Watcher }

        [SerializeField] private ReserveWildlifeHabitat habitat;
        [SerializeField] private Species species;
        [SerializeField] private int seed;
        [SerializeField] private Renderer[] bodyRenderers;
        private static readonly int PoseId = Shader.PropertyToID("_AnimalPose");
        private static readonly int MotionId = Shader.PropertyToID("_AnimalMotion");

        private enum Activity { Rest, Travel, Alert, Forage }
        private System.Random random;
        private MaterialPropertyBlock pose;
        private Vector3 home, target, lastTarget;
        private Activity activity;
        private float until, pace, yaw, wingClock, gait, bodyPace, glance, alert, bank, lastYaw;
        private float flightBase, pitch, preferredTurn;
        private bool outsideWasThreat;
        private bool Airborne => species is Species.FlyingCrow or Species.FlyingOwl or Species.FlyingTit;
        private bool Hopper => species is Species.Squirrel or Species.Tit;
        private bool Watcher => species == Species.Watcher;
        private float Clearance => species is Species.Bear or Species.Watcher ? .54f : .24f;

        public void Configure(ReserveWildlifeHabitat area, Species type, int routeSeed, Renderer[] renderers)
        {
            habitat = area;
            species = type;
            seed = routeSeed;
            bodyRenderers = renderers;
        }

        private void Awake()
        {
            if (!habitat) { enabled = false; return; }
            random = new System.Random(seed);
            pose = new MaterialPropertyBlock();
            home = target = lastTarget = transform.position;
            yaw = lastYaw = transform.eulerAngles.y;
            preferredTurn = Range(0f, 1f) < .5f ? -1f : 1f;
            wingClock = Range(0f, 8f);
            gait = Range(0f, 1f);
            flightBase = Airborne ? Range(17f, 23f) : 0f;
            until = Time.time + (Watcher ? Range(15f, 24f) : Range(.15f, 2.8f));
        }

        private void Start()
        {
            if (Airborne) return;
            home = target = lastTarget = habitat.UnobstructedSpawn(home, Clearance);
            transform.position = home;
        }

        private void Update()
        {
            float now = Time.time;
            float elapsed = Mathf.Min(Time.deltaTime, .085f);
            if (elapsed <= 0f) return;
            var position = transform.position;
            var away = position - habitat.ObserverPosition;
            away.y = 0f;
            float alarmRange = species switch
            {
                Species.Bear => 13f, Species.Wolf => 18f, Species.Watcher => 34f,
                Species.Fox => 17f, Species.Squirrel => 7.5f, _ => 9f
            };
            bool threatened = !Airborne && away.sqrMagnitude < alarmRange * alarmRange;
            if (threatened && !outsideWasThreat && activity != Activity.Alert)
            {
                activity = Activity.Alert;
                until = now + (Watcher ? .30f : Range(.45f, .92f));
            }
            outsideWasThreat = threatened;

            var difference = target - position;
            difference.y = 0f;
            bool moving = activity == Activity.Travel;
            if (now >= until || (moving && difference.sqrMagnitude < .22f * .22f))
            {
                ChooseNext(now, position, threatened, away);
                difference = target - position;
                difference.y = 0f;
                moving = activity == Activity.Travel;
            }

            float desiredPace = moving ? pace : 0f;
            bodyPace = Mathf.MoveTowards(bodyPace, desiredPace, elapsed * (threatened ? 6f : 2.8f));
            float traveled = 0f;
            if (moving && difference.sqrMagnitude > .008f)
            {
                float desiredYaw = Mathf.Atan2(difference.x, difference.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, desiredYaw, elapsed * (Airborne ? 65f : 220f));
                float alignment = Mathf.Clamp01((Vector3.Dot(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, difference.normalized) - .15f) * 1.18f);
                traveled = Mathf.Min(bodyPace * elapsed * alignment, difference.magnitude);
                var next = position + difference.normalized * traveled;
                if (Airborne ? habitat.IsFlyable(next) : habitat.IsWalkable(next))
                    position = next;
                else
                {
                    traveled = 0f;
                    until = now;
                }
            }
            else if (activity == Activity.Alert && !Watcher && away.sqrMagnitude > .01f)
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg, elapsed * 135f);

            float stride = species switch
            {
                Species.Fox => .58f, Species.Wolf => .78f, Species.Bear => 1.05f,
                Species.Watcher => 1.22f, Species.Squirrel => .23f, Species.Tit => .12f, _ => .27f
            };
            gait = Mathf.Repeat(gait + traveled / stride, 1f);
            float hop = Hopper && moving ? Mathf.Sin(gait * Mathf.PI) * Mathf.Min(bodyPace, 1f) * (species == Species.Squirrel ? .075f : .042f) : 0f;
            var surface = habitat.Height(position);
            if (Airborne)
            {
                wingClock += elapsed;
                var desiredAltitude = surface + flightBase + Mathf.Sin(wingClock * .47f) * 2f;
                var height = Mathf.Max(surface + 13.5f, Mathf.MoveTowards(position.y, desiredAltitude, elapsed * 4f));
                pitch = Mathf.Lerp(pitch, Mathf.Clamp((position.y - height) / elapsed * 2.5f, -16f, 16f), elapsed * 2.4f);
                position.y = height;
                var turn = Mathf.DeltaAngle(lastYaw, yaw);
                bank = Mathf.Lerp(bank, Mathf.Clamp(-turn / elapsed * .65f, -34f, 34f), elapsed * 3f);
            }
            else position.y = surface + hop;
            lastYaw = yaw;
            transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, bank));

            glance = Mathf.Lerp(glance, activity == Activity.Alert ? 0f : Mathf.Sin(now * (Watcher ? .64f : 1.1f) + seed) *
                (activity == Activity.Travel ? .16f : .62f), elapsed * 4f);
            alert = Mathf.MoveTowards(alert, activity == Activity.Forage ? 1f : activity == Activity.Alert ? -.55f : 0f, elapsed * 2f);
        }

        private void LateUpdate() => UpdatePose(Time.time, transform.position);

        private void ChooseNext(float now, Vector3 position, bool threatened, Vector3 away)
        {
            if (!Airborne && !threatened && activity == Activity.Travel && Range(0f, 1f) < .77f)
            {
                activity = !Watcher && Range(0f, 1f) < .62f ? Activity.Forage : Activity.Rest;
                until = now + (Watcher ? Range(3f, 8f) : Range(1.1f, 5.6f));
                return;
            }

            float roaming = species switch
            {
                Species.Bear => 90f, Species.Wolf => 110f, Species.Fox => 74f, Species.Squirrel => 37f,
                Species.Watcher => 39f, _ => Airborne ? 125f : 52f
            };
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction;
                if (threatened && i < 5)
                    direction = Quaternion.Euler(0f, Range(-59f, 59f), 0f) * (away.sqrMagnitude > .001f ? away.normalized : transform.forward);
                else if (Airborne || Watcher)
                    direction = Quaternion.Euler(0f, Range(24f, 87f) * preferredTurn + (i >= 5 ? 120f : 0f), 0f) * transform.forward;
                else direction = Quaternion.Euler(0f, yaw + Range(-135f, 135f) + (i >= 5 ? 115f : 0f), 0f) * Vector3.forward;

                float reach = Airborne ? Range(23f, 55f) : Watcher ? Range(8f, 16f) : Hopper ? Range(2.4f, 10f) : Range(7f, 27f);
                var next = position + direction * reach;
                var offset = Vector3.ProjectOnPlane(next - home, Vector3.up);
                if (offset.sqrMagnitude > roaming * roaming) next -= offset - offset.normalized * (roaming - 5f);
                var backtrack = next - lastTarget;
                backtrack.y = 0f;
                if (backtrack.sqrMagnitude < (Airborne ? 40f : 9f) || (next - position).sqrMagnitude < 3f || !habitat.IsInside(next))
                    continue;
                if (Airborne ? !habitat.FlightRouteClear(position, next) : !habitat.RouteClear(position, next, Clearance))
                    continue;
                lastTarget = target;
                target = next;
                activity = Activity.Travel;
                pace = SpeciesPace(threatened);
                until = now + (Airborne ? 20f : 32f);
                return;
            }
            preferredTurn = -preferredTurn;
            activity = Activity.Rest;
            until = now + Range(.4f, 1.1f);
        }

        private float SpeciesPace(bool alarm)
        {
            float normal = species switch
            {
                Species.Fox => 1.22f, Species.Wolf => 1.65f, Species.Bear => 1.07f, Species.Squirrel => .97f,
                Species.Crow => .70f, Species.Owl => .43f, Species.Tit => .71f, Species.Watcher => 1.13f,
                Species.FlyingCrow => 9.2f, Species.FlyingOwl => 7.4f, _ => 10.8f
            };
            return normal * Range(.86f, 1.15f) * (alarm ? Watcher ? 2.6f : 1.78f : 1f);
        }

        private void UpdatePose(float now, Vector3 position)
        {
            if (!habitat.PoseCanBeSeen(position, Watcher ? 3.2f : Airborne ? 1.6f : 1.5f)) return;
            float pulse = Mathf.Sin(now * (Hopper ? 9.4f : 2.1f) + seed);
            float flap = 0f;
            if (Airborne)
            {
                float beat = species == Species.FlyingOwl ? 3.6f : species == Species.FlyingCrow ? 4.9f : 9.7f;
                float burst = Mathf.SmoothStep(.04f, 1f, Mathf.Clamp01(.55f + Mathf.Sin(wingClock * (beat < 5f ? 2f : 4.4f))));
                flap = (Mathf.Sin(wingClock * beat * Mathf.PI * 2f) * .67f + .12f) * burst;
            }
            float effort = Mathf.Clamp(bodyPace / (species == Species.Bear ? 1.05f : 1.45f), 0f, 1.25f);
            pose.SetVector(PoseId, new Vector4(gait, effort, flap, glance));
            pose.SetVector(MotionId, new Vector4(alert, pulse, bank / 40f, (float)species));
            foreach (var renderer in bodyRenderers)
                if (renderer) renderer.SetPropertyBlock(pose);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
