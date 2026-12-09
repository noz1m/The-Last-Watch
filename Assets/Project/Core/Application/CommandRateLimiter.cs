using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class CommandRateLimiter
    {
        private readonly int maxCommands;
        private readonly TimeSpan window;
        private readonly Dictionary<TowerId, Queue<TimeSpan>> commandTimes =
            new Dictionary<TowerId, Queue<TimeSpan>>();
        private readonly Dictionary<TowerId, TimeSpan> lastTimes =
            new Dictionary<TowerId, TimeSpan>();

        public CommandRateLimiter(int maxCommands, TimeSpan window)
        {
            if (maxCommands <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCommands));
            }

            if (window <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(window));
            }

            this.maxCommands = maxCommands;
            this.window = window;
        }

        public bool TryConsume(TowerId tower, TimeSpan serverTime)
        {
            if (serverTime < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(serverTime));
            }

            if (lastTimes.TryGetValue(tower, out var lastTime) && serverTime < lastTime)
            {
                return false;
            }

            lastTimes[tower] = serverTime;

            if (!commandTimes.TryGetValue(tower, out var times))
            {
                times = new Queue<TimeSpan>();
                commandTimes.Add(tower, times);
            }

            while (times.Count > 0 && serverTime - times.Peek() >= window)
            {
                times.Dequeue();
            }

            if (times.Count >= maxCommands)
            {
                return false;
            }

            times.Enqueue(serverTime);
            return true;
        }
    }
}
