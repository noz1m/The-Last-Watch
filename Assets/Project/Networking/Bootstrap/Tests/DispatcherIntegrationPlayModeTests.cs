using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class DispatcherIntegrationPlayModeTests
    {
        [UnityTest]
        public IEnumerator DispatchersSwitchTowersAndAnimateActualMovement()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload = null;
            try
            {
                yield return null;
                var stations = Object.FindAnyObjectByType<DispatcherStations>();
                var radio = Object.FindAnyObjectByType<DispatcherRadio>();
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                var woman = GameObject.Find("North dispatcher").GetComponent<Animator>();
                var man = GameObject.Find("South dispatcher").GetComponent<Animator>();
                Assert.That(radio.SendCall(0), Is.True);
                Assert.That(radio.LatestMessage, Does.Contain("Башня Б • Принято"));
                Assert.That(radio.SendCall(-1), Is.False);
                Assert.That(woman.transform.IsChildOf(GameObject.Find("Prototype-Tower-Room").transform), Is.True);
                Assert.That(man.transform.IsChildOf(GameObject.Find("South watchtower").transform), Is.True);

                GameObject.Find("Башня Б · Координатор").GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.That(stations.ActiveTower, Is.EqualTo(TowerId.South));
                Assert.That(player.CurrentControlZone?.Tower, Is.EqualTo(TowerId.South));
                Assert.That(radio.SendCall(1), Is.True);
                Assert.That(radio.LatestMessage, Does.StartWith("Башня А •"));
                GameObject.Find("Начать смену").GetComponent<Button>().onClick.Invoke();
                Assert.That(player.IsWalking, Is.True);
                player.TogglePerspective();
                Assert.That(man.transform.parent, Is.SameAs(player.transform));
                Assert.That(man.gameObject.activeSelf, Is.True);
                Drive(player, man, Vector2.left, false, 13);
                Assert.That(man.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True);
                Drive(player, man, Vector2.down, true, 21);
                Assert.That(man.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True);
                Drive(player, man, Vector2.zero, false, 35);
                Assert.That(man.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);

                Assert.That(stations.TrySwitch(TowerId.North), Is.True);
                Assert.That(player.IsWalking, Is.True);
                Assert.That(player.CurrentControlZone?.Tower, Is.EqualTo(TowerId.North));
                Assert.That(woman.transform.parent, Is.SameAs(player.transform));
                Assert.That(man.transform.IsChildOf(GameObject.Find("South watchtower").transform), Is.True);
                // Give the controller room to measure gait away from the desk and its colliders.
                var terrain = Object.FindAnyObjectByType<Terrain>();
                var stairs = GameObject.Find("Tower approach").transform.position;
                var ground = stairs + Vector3.right * 14f;
                ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y + .12f;
                var motor = player.GetComponent<CharacterController>();
                motor.enabled = false;
                player.transform.position = ground;
                motor.enabled = true;
                // Start the gait check from standing regardless of the chair animation's elapsed time.
                woman.Play("Idle", 0, 0f);
                woman.Update(0f);
                Drive(player, woman, Vector2.left, false, 13);
                Assert.That(woman.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True,
                    $"North walk speed: {woman.GetFloat("Speed")}");
                Drive(player, woman, Vector2.down, true, 21);
                Assert.That(woman.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        private static void Drive(TowerPlayerController player, Animator animator, Vector2 input, bool sprint, int steps)
        {
            for (var step = 0; step < steps; step++)
            {
                player.Move(input, .02f, sprint);
                animator.Update(.02f);
            }
        }
    }
}
