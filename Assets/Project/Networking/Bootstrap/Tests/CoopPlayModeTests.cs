using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class CoopPlayModeTests
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [UnityTest]
        public IEnumerator GuestOccupiesSouthTowerAndUsesTheSharedShift()
        {
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, ScenePath);
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            AsyncOperation unloading = null;
            var server = new TcpListener(IPAddress.Loopback, 47777);
            try
            {
                server.Start();
                var accept = server.AcceptTcpClientAsync();
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                root.IncidentService.ReportFromTower(TowerId.South, "co-op-fire", "sector-south", IncidentType.Fire);
                var snapshot = new WorldSnapshotBinarySerializer().Serialize(root.WorldSnapshots.Capture());
                GameObject.Find("Co-op button").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Host IPv4 address").GetComponent<InputField>().text = "127.0.0.1";
                GameObject.Find("Invite code").GetComponent<InputField>().text = "123456";
                GameObject.Find("Join button").GetComponent<Button>().onClick.Invoke();
                yield return Until(() => accept.IsCompleted);
                using var peer = accept.GetAwaiter().GetResult();
                using var stream = peer.GetStream();
                var hello = Read(stream);
                yield return Until(() => hello.IsCompleted);
                Assert.That(hello.GetAwaiter().GetResult(), Does.Contain("\"code\":\"123456\""));
                Write(stream, "{\"version\":6,\"kind\":\"welcome\"}");
                Write(stream, "{\"version\":6,\"kind\":\"world\",\"state\":1,\"spotlights\":33,\"requests\":[],\"world\":\"" +
                    System.Convert.ToBase64String(snapshot) + "\"}");
                yield return Until(() => root.Session.State == GameSessionState.Running);
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                var south = GameObject.Find("South watchtower").transform;
                Assert.That(player.transform.position, Is.EqualTo(south.Find("Desk interaction point").position));
                Assert.That(south.Find("Tower corner floodlights/North-east").GetComponentInChildren<Light>().enabled, Is.True);
                Assert.That(south.Find("Tower corner floodlights/North-west").GetComponentInChildren<Light>().enabled, Is.False);
                var north = GameObject.Find("Prototype-Tower-Room").transform;
                Assert.That(north.Find("Tower corner floodlights/North-west").GetComponentInChildren<Light>().enabled, Is.True);
                Assert.That(root.Incidents.GetIncident("co-op-fire").Status, Is.EqualTo(IncidentStatus.Reported));
                GameObject.Find("Dispatch Next-Button").GetComponent<Button>().onClick.Invoke();
                var dispatch = ReadUntilKind(stream, "command");
                yield return Until(() => dispatch.IsCompleted);
                var command = dispatch.GetAwaiter().GetResult();
                Assert.That(command, Does.Contain("\"incident\":\"co-op-fire\""));
                Assert.That(command, Does.Contain("\"unit\":\"south-fire-01\""));
                Assert.That(root.Incidents.GetIncident("co-op-fire").Status, Is.EqualTo(IncidentStatus.Reported));
            }
            finally
            {
                server.Stop();
                unloading = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unloading;
        }

        [UnityTest]
        public IEnumerator HostAcceptsPartnerAndDispatchesTheSouthPatrol()
        {
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, ScenePath);
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            AsyncOperation unloading = null;
            using var peer = new TcpClient(AddressFamily.InterNetwork);
            try
            {
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var session = root.GetComponent<ReserveCoopSession>();
                var south = GameObject.Find("South watchtower").transform;
                Assert.That(south.Find("Desk interaction point"), Is.Not.Null);
                Assert.That(south.Find("Watch-Terminal/Desk feeds").gameObject.activeSelf, Is.False);
                var southStairs = GameObject.Find("South tower stairs").transform;
                for (var flight = 1; flight <= 4; flight++)
                    Assert.That(southStairs.Find($"Flight {flight}").GetComponent<BoxCollider>(), Is.Not.Null);

                GameObject.Find("Co-op button").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Host button").GetComponent<Button>().onClick.Invoke();
                var invite = (string)typeof(ReserveCoopSession).GetField("invite", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(session);
                Assert.That(invite, Has.Length.EqualTo(6));
                var connect = peer.ConnectAsync(IPAddress.Loopback, 47777);
                yield return Until(() => connect.IsCompleted);
                Assert.That(connect.IsCompletedSuccessfully, Is.True);
                using var stream = peer.GetStream();
                Write(stream, "{\"version\":6,\"kind\":\"hello\",\"code\":\"" + invite + "\"}");
                var reply = Read(stream);
                yield return Until(() => reply.IsCompleted);
                Assert.That(reply.GetAwaiter().GetResult(), Does.Contain("\"kind\":\"welcome\""));
                var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
                Write(stream, "{\"version\":6,\"kind\":\"camera-power\",\"cameraPower\":false}");
                Assert.That(monitor.HasCameraAccess, Is.True);
                var radio = root.GetComponent<DispatcherRadio>();
                Assert.That(root.GetComponent<DispatcherStations>().TrySwitch(TowerId.South), Is.False);
                Write(stream, "{\"version\":6,\"kind\":\"radio\",\"radio\":1}");
                yield return Until(() => radio.LatestMessage.Contains("Report station status"));
                Assert.That(monitor.CamerasPowered, Is.True);
                Assert.That(radio.SendCall(2), Is.True);
                var response = ReadUntilKind(stream, "radio");
                yield return Until(() => response.IsCompleted);
                Assert.That(response.GetAwaiter().GetResult(), Does.Contain("\"radio\":2"));

                var southPosition = south.Find("Desk interaction point").position;
                var pose = System.FormattableString.Invariant(
                    $"{{\"version\":6,\"kind\":\"pose\",\"position\":{{\"x\":{southPosition.x},\"y\":{southPosition.y},\"z\":{southPosition.z}}},\"yaw\":90}}");
                Write(stream, pose);
                yield return Until(() => GameObject.Find("Partner ranger") != null);
                Assert.That(Vector3.Distance(GameObject.Find("Partner ranger").transform.position, southPosition), Is.LessThan(.01f));


                Write(stream, "{\"version\":6,\"kind\":\"command\",\"action\":0}");
                yield return Until(() => root.Session.State == GameSessionState.Running);
                Write(stream, "{\"version\":6,\"kind\":\"command\",\"action\":10,\"incident\":\"1\"}");
                var northeast = south.Find("Tower corner floodlights/North-east").GetComponentInChildren<Light>();
                yield return Until(() => northeast.enabled);
                Assert.That(south.Find("Tower corner floodlights/North-west").GetComponentInChildren<Light>().enabled, Is.False);
                Assert.Throws<System.InvalidOperationException>(() =>
                    root.Incidents.SetPriority(TowerId.North, "demo-fire", IncidentPriority.Low));
                Write(stream, "{\"version\":6,\"kind\":\"command\",\"action\":9,\"incident\":\"demo-fire\",\"unit\":\"Low\"}");
                yield return Until(() => root.Incidents.GetIncident("demo-fire").Priority == IncidentPriority.Low);
                Write(stream, "{\"version\":6,\"kind\":\"command\",\"action\":2,\"incident\":\"demo-fire\",\"unit\":\"south-ranger-01\"}");
                var rejection = ReadUntilKind(stream, "rejected");
                yield return Until(() => rejection.IsCompleted);
                Assert.That(rejection.IsCompletedSuccessfully, Is.True);
                Assert.That(root.Incidents.GetIncident("demo-fire").Status, Is.EqualTo(IncidentStatus.Reported));
                Write(stream, "{\"version\":6,\"kind\":\"command\",\"action\":2,\"incident\":\"demo-fire\",\"unit\":\"south-fire-02\"}");
                yield return Until(() => root.Incidents.GetIncident("demo-fire").Status == IncidentStatus.Assigned);
                Assert.That(root.Incidents.GetIncident("demo-fire").AssignedUnitId, Is.EqualTo("south-fire-02"));
            }
            finally
            {
                unloading = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unloading;
        }

        private static IEnumerator Until(System.Func<bool> check)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (!check() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(check(), Is.True, "The co-op exchange timed out.");
        }

        private static void Write(NetworkStream stream, string json)
        {
            var buffer = Encoding.UTF8.GetBytes(json);
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
            writer.Write(buffer.Length);
            writer.Write(buffer, 0, buffer.Length);
        }

        private static async Task<string> Read(NetworkStream stream)
        {
            var header = new byte[4];
            await ReadExactly(stream, header).ConfigureAwait(false);
            var data = new byte[System.BitConverter.ToInt32(header, 0)];
            await ReadExactly(stream, data).ConfigureAwait(false);
            return Encoding.UTF8.GetString(data);
        }

        private static async Task<string> ReadUntilKind(NetworkStream stream, string kind)
        {
            while (true)
            {
                var packet = await Read(stream).ConfigureAwait(false);
                if (packet.Contains("\"kind\":\"" + kind + "\"")) return packet;
            }
        }

        private static async Task ReadExactly(NetworkStream stream, byte[] data)
        {
            var offset = 0;
            while (offset < data.Length)
            {
                var read = await stream.ReadAsync(data, offset, data.Length - offset).ConfigureAwait(false);
                if (read == 0) throw new EndOfStreamException();
                offset += read;
            }
        }
    }
}
