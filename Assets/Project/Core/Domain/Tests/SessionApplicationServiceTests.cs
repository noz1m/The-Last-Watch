using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SessionApplicationServiceTests
    {
        [Test]
        public void ServiceStartsAndFinishesSession()
        {
            var service = new SessionApplicationService(new GameSession());

            service.Start();
            Assert.That(service.State, Is.EqualTo(GameSessionState.Running));

            service.Finish();
            Assert.That(service.State, Is.EqualTo(GameSessionState.Finished));
        }

        [Test]
        public void ServiceForwardsStateChangedEvent()
        {
            var service = new SessionApplicationService(new GameSession());
            var eventCount = 0;
            service.StateChanged += (_, _) => eventCount++;

            service.Start();
            service.Finish();

            Assert.That(eventCount, Is.EqualTo(2));
        }
    }
}
