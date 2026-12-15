using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    /// <summary>Walking HUD (UI task 4): an empty screen, a key prompt only next to something usable, radio lines as toasts.</summary>
    public sealed class WalkingHudPlayTests
    {
        [UnityTest]
        public IEnumerator WalkingShift_ShowsPromptsOnlyInContextAndRadioAsToast()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            // Search only this scene: a failed earlier test can leave its own copy of the scene loaded.
            T[] InScene<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            RectTransform Hud(string name) => InScene<RectTransform>().Single(r => r.name == name);
            bool Shown(string name) => Hud(name).gameObject.activeInHierarchy;
            string Action(string prompt) => Hud(prompt).Find("Action").GetComponent<Text>().SourceText();
            try
            {
                yield return null;
                // Arrange: a solo shift, walking in tower A.
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                InScene<Button>().First(b => b.GetComponentInChildren<Text>(true)?.SourceText() == "⟦lobby.start_shift⟧")
                    .onClick.Invoke();
                yield return null;
                yield return null;
                var player = InScene<TowerPlayerController>().Single();
                var radio = InScene<DispatcherRadio>().Single();
                var session = InScene<GameCompositionRoot>().Single().Session.State;
                Assert.That(session, Is.EqualTo(GameSessionState.Running), "shift starts");
                Assert.That(player.IsWalking, Is.True,
                    $"walking after start (binoculars {player.IsUsingBinoculars}, interface open {player.IsInterfaceOpen})");

                // Shift start: the controls reminder fades in; no radio toast yet, since nothing was said.
                Assert.IsTrue(Shown("Walking hints"), "controls reminder at shift start");
                Assert.IsFalse(Shown("Сообщение рации"), "no toast before the first radio line");

                // Next to the desk: one prompt that names its action.
                var motor = player.GetComponent<CharacterController>();
                motor.enabled = false;
                player.transform.position = stations.ActiveTowerTransform.Find("Desk interaction point").position;
                motor.enabled = true;
                yield return null;
                Assert.IsTrue(player.CanUseDesk);
                Assert.IsTrue(Shown("Desk interaction prompt"));
                Assert.AreEqual("⟦hud.sit_at_desk⟧", Action("Desk interaction prompt"));

                // A radio line becomes a toast with the speaker on top and the words below.
                Assert.IsTrue(radio.SendCall(0));
                yield return null;
                Assert.IsTrue(Shown("Сообщение рации"));
                var toast = Hud("Сообщение рации");
                Assert.AreEqual(radio.LatestBody, toast.Find("Body").GetComponent<Text>().SourceText());
                StringAssert.EndsWith(radio.LatestFrom, toast.Find("From").GetComponent<Text>().SourceText());

                // Seated: the reminder and the walking prompt are gone; the monitor shows its own key legend.
                Assert.IsTrue(player.TryUseDesk());
                yield return null;
                Assert.IsFalse(Shown("Walking hints"));
                Assert.IsFalse(Shown("Desk interaction prompt"), "the monitor legend says how to stand up");
                Assert.IsTrue(InScene<RectTransform>().Any(r => r.name == "Monitor keys" && r.gameObject.activeInHierarchy));

                // The toast leaves on its own.
                yield return new WaitForSecondsRealtime(6.5f);
                Assert.IsFalse(Shown("Сообщение рации"), "toast hides after a few seconds");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
