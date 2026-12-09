using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class GameSessionSnapshotTests
    {
        [Test]
        public void SnapshotPreservesFinishedSessionState()
        {
            var session = new GameSession();
            session.Start();
            session.Finish();

            var restored = GameSession.FromSnapshot(session.CreateSnapshot());

            Assert.That(restored.State, Is.EqualTo(GameSessionState.Finished));
        }

        [Test]
        public void SnapshotServiceCanRestoreSession()
        {
            var service = new SessionSnapshotService(new GameSession());
            service.Restore(new GameSessionSnapshot(GameSessionState.Running));

            Assert.That(service.State, Is.EqualTo(GameSessionState.Running));
        }

        [Test]
        public void InvalidSessionStateSnapshotIsRejected()
        {
            var snapshot = new GameSessionSnapshot((GameSessionState)99);

            Assert.That(
                () => GameSession.FromSnapshot(snapshot),
                Throws.InvalidOperationException
            );
        }
    }
}
