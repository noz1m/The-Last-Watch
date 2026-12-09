using NUnit.Framework;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap.Editor.Tests
{
    public sealed class CompositionRootEditModeTests
    {
        [Test]
        public void CompositionRootIsMonoBehaviour()
        {
            Assert.That(
                typeof(MonoBehaviour).IsAssignableFrom(typeof(GameCompositionRoot)),
                Is.True
            );
        }

        [Test]
        public void SessionControllerRequiresCompositionRoot()
        {
            var requiredComponent = typeof(SessionController)
                .GetCustomAttributes(typeof(RequireComponent), false);

            Assert.That(requiredComponent, Is.Not.Empty);
        }
    }
}
