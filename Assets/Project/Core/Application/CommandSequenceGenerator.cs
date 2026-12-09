using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class CommandSequenceGenerator
    {
        private readonly Dictionary<TowerId, long> sequences =
            new Dictionary<TowerId, long>();

        public long Next(TowerId tower)
        {
            sequences.TryGetValue(tower, out var sequence);
            sequence++;
            sequences[tower] = sequence;
            return sequence;
        }
    }
}
