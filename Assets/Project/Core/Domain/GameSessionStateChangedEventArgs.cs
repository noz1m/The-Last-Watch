using System;

namespace TheLastWatch.Core.Domain
{
    public sealed class GameSessionStateChangedEventArgs : EventArgs
    {
        public GameSessionState PreviousState { get; }
        public GameSessionState CurrentState { get; }

        public GameSessionStateChangedEventArgs(
            GameSessionState previousState,
            GameSessionState currentState
        )
        {
            PreviousState = previousState;
            CurrentState = currentState;
        }
    }
}
