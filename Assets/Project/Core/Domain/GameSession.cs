using System;

namespace TheLastWatch.Core.Domain
{
    public enum GameSessionState
    {
        NotStarted,
        Running,
        Finished
    }

    public sealed class GameSession
    {
        public GameSessionState State { get; private set; }

        public event EventHandler<GameSessionStateChangedEventArgs> StateChanged;

        public GameSession()
        {
            State = GameSessionState.NotStarted;
        }

        public GameSessionSnapshot CreateSnapshot()
        {
            return new GameSessionSnapshot(State);
        }

        public static GameSession FromSnapshot(GameSessionSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (!Enum.IsDefined(typeof(GameSessionState), snapshot.State))
            {
                throw new InvalidOperationException(
                    "Snapshot contains an invalid game session state."
                );
            }

            return new GameSession(snapshot.State, true);
        }

        private GameSession(GameSessionState state, bool restored)
        {
            State = state;
        }

        public void Start()
        {
            if (State != GameSessionState.NotStarted)
            {
                throw new InvalidOperationException(
                    "Game session can only start once."
                );
            }

            ChangeState(GameSessionState.Running);
        }

        public void Finish()
        {
            if (State != GameSessionState.Running)
            {
                throw new InvalidOperationException(
                    "Only a running game session can finish."
                );
            }

            ChangeState(GameSessionState.Finished);
        }

        public void ApplyReplicatedState(GameSessionState state)
        {
            if (!Enum.IsDefined(typeof(GameSessionState), state)) throw new ArgumentOutOfRangeException(nameof(state));
            if (State != state) ChangeState(state);
        }

        private void ChangeState(GameSessionState nextState)
        {
            var previousState = State;
            State = nextState;
            StateChanged?.Invoke(
                this,
                new GameSessionStateChangedEventArgs(previousState, nextState)
            );
        }
    }

}
