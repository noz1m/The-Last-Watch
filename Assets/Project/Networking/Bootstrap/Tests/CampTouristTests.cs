#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.TestTools;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class CampTouristTests
    {
        [UnityTest]
        public IEnumerator CampEvacuatesOnceAndReturnsToBench()
        {
            var sites = new GameObject("Campsites");
            var site = new GameObject("Camp_LakesideCamp");
            site.transform.SetParent(sites.transform);
            var log = new GameObject("LogBench");
            log.transform.SetParent(site.transform);
            log.transform.localPosition = new Vector3(0, .21f, -3.4f);
            var host = new GameObject("Test root");
            try
            {
                var root = host.AddComponent<GameCompositionRoot>();
                var sim = root.GetComponent<CampTourists>();
                int calls = 0;
                sim.HelpRequested += sector => { Assert.AreEqual("east-camp", sector); calls++; };
                yield return null;
                var group = host.transform.Find("Tourists east-camp");
                Assert.AreEqual(5, group.childCount);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var advance = typeof(CampTourists).GetMethod("Advance", flags);
                root.Session.Start();
                var fire = new Incident("camp-test", ReserveSectors.EastCampground, IncidentType.Fire);
                void Run(int frames)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        var before = group.GetChild(2).position;
                        advance.Invoke(sim, new object[] { .05f });
                        Assert.Less(Vector3.Distance(before, group.GetChild(2).position), .21f);
                    }
                }
                Run(40);
                StringAssert.Contains("Sit", group.GetChild(2).name);
                root.Incidents.Report(fire);
                Run(300);
                Assert.AreEqual(1, calls);
                foreach (Transform visitor in group)
                {
                    StringAssert.Contains("Watch", visitor.name);
                    Assert.Greater(visitor.localPosition.magnitude, 7f);
                }
                fire.Assign("test-crew");
                fire.Resolve();
                Run(280);
                StringAssert.Contains("Sit", group.GetChild(2).name);
                Assert.AreEqual(1, calls);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(sites);
            }
        }
    }
}
#endif
