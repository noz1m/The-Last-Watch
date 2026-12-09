using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class ObservationApplicationService
    {
        private readonly SectorRegistry sectors;
        private readonly PatrolRoster patrols;

        public ObservationApplicationService(
            SectorRegistry sectors,
            PatrolRoster patrols
        )
        {
            this.sectors = sectors ?? throw new ArgumentNullException(nameof(sectors));
            this.patrols = patrols ?? throw new ArgumentNullException(nameof(patrols));
        }

        public IReadOnlyCollection<Sector> Sectors => sectors.Sectors;

        public int CountAvailable(TowerId tower)
        {
            return patrols.CountAvailable(tower);
        }

        public IReadOnlyCollection<Sector> GetObservableSectors(TowerId tower)
        {
            var result = new List<Sector>();
            foreach (var sector in sectors.Sectors)
            {
                if (sector.CanBeObservedBy(tower))
                {
                    result.Add(sector);
                }
            }

            return result;
        }
    }
}
