using System;

namespace TheLastWatch.Core.Domain
{
    [Serializable]
    public sealed class GameSessionSnapshot
    {
        public const int CurrentVersion = 1;

        public int Version { get; }
        public GameSessionState State { get; }

        public GameSessionSnapshot(GameSessionState state, int version = CurrentVersion)
        {
            if (version != CurrentVersion)
            {
                throw new ArgumentOutOfRangeException(nameof(version));
            }

            Version = version;
            State = state;
        }
    }
}
