using System.Collections;
using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class ReserveForestRenderer
    {
        internal readonly struct GroveTree
        {
            internal readonly Vector3 Root, Scale;
            internal readonly int Kind;
            internal readonly Quaternion Rotation;
            internal GroveTree(Vector3 root, Vector3 scale, int kind, float yaw)
            {
                Root = root;
                Scale = scale;
                Kind = kind;
                Rotation = Quaternion.AngleAxis(yaw, Vector3.up);
            }
        }

        private readonly List<GroveTree> grove = new();
        internal IReadOnlyList<GroveTree> Grove => grove;

        private void RegisterTrunk(Vector3 root, float width)
        {
            var key = TrunkCell(root.x, root.z);
            if (!trunks.TryGetValue(key, out var nearby))
                trunks.Add(key, nearby = new List<(Vector2, float)>(2));
            nearby.Add((new Vector2(root.x, root.z), Mathf.Clamp(width * .46f, .45f, MaximumTrunkRadius)));
        }

        // Add a local, shorter age class without modifying the terrain asset or its adult tree inventory.
        private void BuildGroves(TreePrototype[] types, Bounds[] models)
        {
            grove.Clear();
            var stations = FindAnyObjectByType<DispatcherStations>();
            if (!stations) return;
            var north = stations.GetTower(TowerId.North);
            var south = stations.GetTower(TowerId.South);
            if (!north || !south) return;
            var spruce = System.Array.FindIndex(types, p => p.prefab.name == "Tree_DemoSpruce");
            var pine = System.Array.FindIndex(types, p => p.prefab.name == "Tree_Pine");
            var birch = System.Array.FindIndex(types, p => p.prefab.name == "Tree_Birch");
            if (spruce < 0 || pine < 0 || birch < 0) return;
            var hits = new Collider[32];
            var origin = terrain.GetPosition();
            var data = terrain.terrainData;
            var size = data.size;
            Plant(north, south, 71539, 90);
            Plant(south, north, 24761, 76);

            void Plant(Transform tower, Transform opposite, int seed, int countGoal)
            {
                // The room's origin is flush with the approach's balcony deck.
                var deck = tower.position;
                var eye = tower.GetComponentInChildren<TowerBinocularMount>().View.position;
                var sight = Vector3.ProjectOnPlane(opposite.position - eye, Vector3.up).normalized;
                var rng = new System.Random(seed);
                float Range(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                Vector3 Offset(float distance)
                {
                    float angle = Range(0, Mathf.PI * 2);
                    return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                }

                int start = grove.Count;
                for (int patch = 0; patch < 512 && grove.Count - start < countGoal; patch++)
                {
                    var center = deck + Offset(Range(14, patch < 32 ? 36 : 51));
                    var dominant = rng.Next(4) == 0 ? pine : spruce;
                    int target = rng.Next(2, 6);
                    for (int attempt = 0; attempt < 18 && target > 0 && grove.Count - start < countGoal; attempt++)
                    {
                        var point = center + Offset(Range(0, 9));
                        var delta = point - deck;
                        if (delta.sqrMagnitude > (patch < 32 ? 42 * 42 : 52 * 52) || delta.sqrMagnitude < 12 * 12) continue;
                        float u = (point.x - origin.x) / size.x, v = (point.z - origin.z) / size.z;
                        if (u <= 0 || v <= 0 || u >= 1 || v >= 1 || !IsLowland(u, v) ||
                            data.GetSteepness(u, v) > TreeSlopeLimit || TrunkBlocks(point, MinimumTrunkSpacing)) continue;
                        float ground = origin.y + data.GetInterpolatedHeight(u, v);
                        float top = deck.y + Range(-2.8f, 2.4f);
                        float height = top - ground;
                        if (height < 8 || height > 24) continue;

                        var kind = rng.Next(9) == 0 ? birch : dominant;
                        var model = models[kind];
                        float embed = Range(.32f, .52f);
                        float sy = (height + embed) / model.size.y;
                        float sx = sy * Range(.83f, 1.09f);
                        float radius = new Vector2(model.extents.x, model.extents.z).magnitude * sx + .35f;
                        var local = tower.InverseTransformPoint(point);
                        if (Mathf.Abs(local.x) < 7 + radius && Mathf.Abs(local.z) < 9 + radius) continue;

                        // Leave a widening opening toward the other balcony and protect the diagonal CCTV poles.
                        var relative = point - eye;
                        float along = Vector3.Dot(relative, sight);
                        float across = Mathf.Abs(relative.x * sight.z - relative.z * sight.x);
                        if (along > 0 && across < radius + 1.6f + along * .11f) continue;
                        if (Mathf.Abs(delta.x - delta.z) * .7071f < 4.5f + radius) continue;

                        var mid = new Vector3(point.x, ground + height * .5f, point.z);
                        int count = Physics.OverlapBoxNonAlloc(mid, new Vector3(radius, height * .5f + .3f, radius),
                            hits, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
                        bool blocked = count == hits.Length;
                        for (int i = 0; i < count; i++)
                            if (!(hits[i] is TerrainCollider) && !hits[i].attachedRigidbody) blocked = true;
                        if (blocked) continue;

                        point.y = ground - embed - model.min.y * sy;
                        grove.Add(new GroveTree(point, new Vector3(sx, sy, sx), kind, Range(0, 360)));
                        RegisterTrunk(point, sx);
                        target--;
                    }
                }
                Debug.Log($"TOWER GROVE {tower.name}: {grove.Count - start} stems, deck {deck.y:F2} m");
            }
        }

        private IEnumerator ReviewGroves(string prefix)
        {
            yield return new WaitForSecondsRealtime(.7f);
            FindAnyObjectByType<OperationsConsole>().CaptureStartShift();
            var player = FindAnyObjectByType<TowerPlayerController>();
            player.BeginWalking();
            player.enabled = false;
            var stations = FindAnyObjectByType<DispatcherStations>();
            FindAnyObjectByType<ReserveDayNight>().SetNight(false);
            foreach (var id in new[] { TowerId.North, TowerId.South })
            {
                var tower = stations.GetTower(id);
                var other = stations.GetTower(id == TowerId.North ? TowerId.South : TowerId.North);
                var eye = tower.GetComponentInChildren<TowerBinocularMount>().View.position;
                yield return CaptureRoadside(eye, other.position + Vector3.up * 2, TowerPlayerController.LookoutFov,
                    $"{prefix}-{id}.png");
                yield return CaptureRoadside(tower.position + new Vector3(29, 9, 30), tower.position - Vector3.up * 3,
                    53, $"{prefix}-{id}-side.png");
            }
            var camp = GameObject.Find("Camp_ForestLakeCamp").transform;
            var balcony = stations.GetTower(TowerId.South);
            yield return CaptureRoadside(balcony.position + Vector3.up * 2 + Vector3.back * 7.4f,
                camp.position, 53, $"{prefix}-south-to-camp.png");
            player.enabled = true;
            yield return CaptureForestCctv(prefix);
            yield return new WaitForSecondsRealtime(.6f);
            Application.Quit();
        }
    }
}
