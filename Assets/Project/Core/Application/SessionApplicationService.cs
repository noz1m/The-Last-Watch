using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class SessionApplicationService
    {
        private readonly GameSession session;

        public GameSessionState State => session.State;

        public event EventHandler<GameSessionStateChangedEventArgs> StateChanged
        {
            add => session.StateChanged += value;
            remove => session.StateChanged -= value;
        }

        public SessionApplicationService(GameSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public void Start()
        {
            session.Start();
        }

        public void Finish()
        {
            session.Finish();
        }
    }
}
