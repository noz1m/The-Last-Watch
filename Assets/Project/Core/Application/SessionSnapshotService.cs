using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class SessionSnapshotService
    {
        private GameSession session;

        public SessionSnapshotService(GameSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public GameSessionSnapshot Capture()
        {
            return session.CreateSnapshot();
        }

        public void Restore(GameSessionSnapshot snapshot)
        {
            session = GameSession.FromSnapshot(snapshot);
        }

        public GameSessionState State => session.State;
    }
}
