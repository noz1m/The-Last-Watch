using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class GameSessionTests
    {
        [Test]
        public void NewSessionStartsAsNotStarted()
        {
            var session = new GameSession();

            Assert.That(session.State, Is.EqualTo(GameSessionState.NotStarted));
        }

        [Test]
        public void StartRaisesStateChangedEvent()
        {
            var session = new GameSession();
            GameSessionStateChangedEventArgs receivedArgs = null;
            session.StateChanged += (_, args) => receivedArgs = args;

            session.Start();

            Assert.That(receivedArgs, Is.Not.Null);
            Assert.That(receivedArgs.PreviousState, Is.EqualTo(GameSessionState.NotStarted));
            Assert.That(receivedArgs.CurrentState, Is.EqualTo(GameSessionState.Running));
        }

        [Test]
        public void FinishedSessionRejectsFurtherTransitions()
        {
            var session = new GameSession();
            session.Start();
            session.Finish();

            Assert.That(session.State, Is.EqualTo(GameSessionState.Finished));
            Assert.That(() => session.Start(), Throws.InvalidOperationException);
            Assert.That(() => session.Finish(), Throws.InvalidOperationException);
        }
    }
}
